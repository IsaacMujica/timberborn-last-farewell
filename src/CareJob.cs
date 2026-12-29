using System;
using System.Collections.Generic;
using System.Linq;
using BeaverKit;
using Timberborn.BaseComponentSystem;
using Timberborn.BehaviorSystem;
using Timberborn.BlockSystem;
using Timberborn.Buildings;
using Timberborn.BuildingsNavigation;
using Timberborn.CharacterModelSystem;
using Timberborn.Characters;
using Timberborn.EnterableSystem;
using Timberborn.EntitySystem;
using Timberborn.GameDistricts;
using Timberborn.MortalSystem;
using Timberborn.Persistence;
using Timberborn.TimeSystem;
using Timberborn.WorkSystem;
using Timberborn.WorldPersistence;
using UnityEngine;

namespace LastFarewell
{
    /// <summary>
    /// The first job of a worker: walk to a dead beaver, bring it here, care for it. Only stock movements are used, so a save made in the
    /// middle still opens without the mod. The errand belongs to the building; if the worker is lost on the way, the body stays where it is and is
    /// fetched again. Care that has begun is finished by the next worker. One such job is one sled, so a building with two sleds has two.
    /// </summary>
    public abstract class CareJob : WalkingJob, IAwakableComponent, IFinishedStateListener, IPersistentEntity, IPostInitializableEntity,
        IDeletableEntity
    {
        public enum Stage { None, Fetching, Returning, Caring }

        private const string SpeedBonus = "MovementSpeed";
        private const float HoursKept = 24;
        private const float CareStep = .25f;

        private static readonly PropertyKey<Mortal> BodyKey = new PropertyKey<Mortal>("Body");
        private static readonly PropertyKey<Worker> CarrierKey = new PropertyKey<Worker>("Carrier");
        private static readonly PropertyKey<string> StageKey = new PropertyKey<string>("Stage");
        private static readonly PropertyKey<string> WhoKey = new PropertyKey<string>("Who");
        private static readonly PropertyKey<float> CareLeftKey = new PropertyKey<float>("CareLeft");
        private static readonly PropertyKey<bool> StepRunningKey = new PropertyKey<bool>("StepRunning");
        private static readonly ListKey<string> BroughtKey = new ListKey<string>("Brought");

        private readonly BodyRegistry _registry;
        private readonly CarriedBodies _carriedBodies;
        private readonly ReferenceSerializer _references;
        private readonly IDayNightCycle _dayNightCycle;
        private readonly OpenPlaces _open;
        private readonly List<Farewell> _brought = new List<Farewell>(); // by a second cart, and not cared for yet

        private LastFarewellBodyCareSpec _spec;
        private RestingPlace _place;
        private FarewellBook _book;
        private BuildingAccessible _accessible;
        private Transform _sled;
        private GameObject _ropes;
        private Vector3 _sledHome;
        private Quaternion _sledHomeRotation;
        private Transform _onSled; // where the body lies
        private bool _placed;

        private Mortal _body;
        private Worker _carrier;
        private Farewell _who;
        private float _careLeft;
        private bool _stepRunning;
        private float _startedDay;
        private bool _slowed;

        protected CareJob(BodyRegistry registry, CarriedBodies carriedBodies, ReferenceSerializer references, IDayNightCycle dayNightCycle,
            OpenPlaces open)
        {
            _registry = registry;
            _carriedBodies = carriedBodies;
            _references = references;
            _dayNightCycle = dayNightCycle;
            _open = open;
        }

        /// <summary>1 for the first sled of the building, 2 for the second.</summary>
        public abstract int Number { get; }

        /// <summary>Under this name Beaver Kit knows what this sled does to a beaver.</summary>
        protected abstract string Key { get; }

        protected abstract ComponentKey SaveKey { get; }

        protected abstract string SledName { get; }

        protected abstract bool HasThisErrand(Worker worker);

        /// <summary>The job of the other sled, or none.</summary>
        protected abstract CareJob Other { get; }

        /// <summary>False for the second job of a building with one sled.</summary>
        public bool HasSled => _sled;

        public Stage Now { get; private set; }

        /// <summary>Whom the errand is for.</summary>
        public string ForWhom => _who.Name;

        /// <summary>Someone is on the way here, or being laid to rest.</summary>
        public bool IsBurying => Now == Stage.Returning || Now == Stage.Caring;

        /// <summary>A new number for each errand.</summary>
        public int Errand { get; private set; }

        /// <summary>Those who wait beside the fire, brought by a second cart.</summary>
        public int NumberBrought => _brought.Count;

        public bool WelcomesElders => Enabled && _place.EldersWalkHere && _place.IsReadyFor(this) && GetComponent<Workplace>().NumberOfAssignedWorkers > 0;

        public Vector3? Access => _place.DestinationOf(this) ?? _accessible.Accessible.UnblockedSingleAccess;

        public DistrictCenter District => GetComponent<DistrictBuilding>().District;

        public void Awake()
        {
            _spec = GetComponent<LastFarewellBodyCareSpec>();
            _place = GetComponent<RestingPlace>();
            _book = GetComponent<FarewellBook>();
            _accessible = GetComponent<BuildingAccessible>();
            _sled = GameObject.GetComponentsInChildren<Transform>(true).FirstOrDefault(child => child.name == SledName);
            DisableComponent();
            if (!_sled) return;
            _ropes = _sled.Find("#Ropes").gameObject;
            _ropes.SetActive(false);
            _sledHome = _sled.localPosition;
            _sledHomeRotation = _sled.localRotation;
            _onSled = new GameObject("#Body").transform;
            _onSled.SetParent(_sled, false);
            _onSled.localPosition = new Vector3(0, _spec.BodyHeight, _spec.BodyForward);
            _onSled.localRotation = Quaternion.Euler(0, _spec.BodyTurn, 0);
        }

        public void OnEnterFinishedState()
        {
            if (!HasSled) return;
            _open.Add(this);
            EnableComponent();
        }

        public void OnExitFinishedState()
        {
            _open.Remove(this);
            Abandon("the building is gone");
            DisableComponent();
        }

        public void DeleteEntity()
        {
            _open.Remove(this);
            Abandon("the building is gone");
            _carriedBodies.Remove(this);
        }

        public override Decision Decide(BehaviorAgent agent)
        {
            if (!HasSled) return Decision.ReleaseNow();
            var worker = agent.GetComponent<Worker>();
            // Whoever has begun something with the other sled finishes that first.
            if ((Now == Stage.None || _carrier != worker) && Other is { } other && other.Now != Stage.None && other._carrier == worker) return Decision.ReleaseNow();

            if ((Now == Stage.Fetching || Now == Stage.Returning) && !_body) End("the body is gone");
            else if ((Now == Stage.Fetching || Now == Stage.Returning) && !_registry.IsTakenBy(_body, this)) End("cared for elsewhere");
            if (Now != Stage.None && _carrier != worker)
            {
                // Someone else holds the errand. Leave it to them while they are at it, take over if they are not.
                if (HasThisErrand(_carrier)) return Decision.ReleaseNow();
                if (Now == Stage.Caring) TakeOver(worker);
                else Abandon("its worker is gone");
            }

            if (Now == Stage.None && !Begin(worker)) return Decision.ReleaseNow();
            switch (Now)
            {
                case Stage.Fetching: return Fetch(agent);
                case Stage.Returning: return Return(agent);
                default: return Care(agent);
            }
        }

        /// <summary>A second cart leaves someone here. Our own worker does the rest.</summary>
        public void Bring(Farewell who) => _brought.Add(who);

        public void Save(IEntitySaver entitySaver)
        {
            if (!HasSled) return;
            if (_brought.Count > 0) entitySaver.GetComponent(SaveKey).Set(BroughtKey, _brought.Select(who => who.ToText()).ToList());
            if (Now == Stage.None || Now != Stage.Caring && (!_body || !_carrier)) return;
            var saver = entitySaver.GetComponent(SaveKey);
            saver.Set(StageKey, Now.ToString());
            saver.Set(WhoKey, _who.ToText());
            saver.Set(CareLeftKey, _careLeft);
            saver.Set(StepRunningKey, _stepRunning);
            if (_body) saver.Set(BodyKey, _body, _references.Of<Mortal>());
            if (_carrier) saver.Set(CarrierKey, _carrier, _references.Of<Worker>());
        }

        public void Load(IEntityLoader entityLoader)
        {
            if (!HasSled || !entityLoader.TryGetComponent(SaveKey, out var loader)) return;
            if (loader.Has(BroughtKey))
            {
                foreach (var text in loader.Get(BroughtKey))
                {
                    if (Farewell.TryRead(text, out var who)) _brought.Add(who);
                }
            }

            if (!loader.Has(StageKey)) return;
            if (!Enum.TryParse(loader.Get(StageKey), out Stage stage) || !Farewell.TryRead(loader.Get(WhoKey), out _who)) return;
            if (loader.Has(BodyKey)) loader.GetObsoletable(BodyKey, _references.Of<Mortal>(), out _body);
            if (loader.Has(CarrierKey)) loader.GetObsoletable(CarrierKey, _references.Of<Worker>(), out _carrier);
            _careLeft = loader.Get(CareLeftKey);
            _stepRunning = loader.Get(StepRunningKey);
            Now = stage;
        }

        /// <summary>
        /// After every entity of the save has been set up. The bodies are put on the waiting list later still, so the one we hold is named here.
        /// </summary>
        public void PostInitializeEntity()
        {
            // Saves from before 0.4.0.1 can hold someone twice: in our care or book, and brought once more by the second cart.
            _brought.RemoveAll(who => _book.Has(who) || Now == Stage.Caring && who.IsSameBeaver(_who));
            if (Now == Stage.None) return;
            if (Now != Stage.Caring && (!_body || !_carrier || !_body.Dead))
            {
                Now = Stage.None;
                _place.Cancel(this);
                return;
            }

            NewWalk(alreadyWalking: true); // the game goes on with the walk it saved
            _startedDay = _dayNightCycle.PartialDayNumber;
            // In such an old save two buildings can hold the same body. The care that has begun goes first.
            if (_body && (Now == Stage.Caring || !_registry.IsTaken(_body))) _registry.Take(_body, this);
            Watch(_carrier);
            if (Now == Stage.Caring)
            {
                if (_body) _place.Receive(this, _body);
                if (_stepRunning) Animate(_carrier, Animation);
            }
            else
            {
                _place.Expect(this);
                if (Now == Stage.Returning) SlowDown();
                TakeSledOut();
            }

            Report($"loaded in the middle: {Now}");
        }

        /// <summary>
        /// Beaver Kit moves the sled and lets the worker lean into the ropes. If it can't, because the player switched that part off, the sled still
        /// hangs on a rope behind the worker's visible model.
        /// </summary>
        public void MoveSled()
        {
            if (!_carrier || !_body) return;
            if (Moves.PullsFor(_carrier) != Key && !Moves.Pull(_carrier, Key, _sled, _spec.RopeLength)) FollowOnRope();

            if (Now != Stage.Returning) return;
            _body.Transform.position = _sled.position; // what the save keeps
            if (!_placed) _placed = Moves.Place(_body, Key, _onSled);
            if (_placed) return;
            // The player switched this part of Beaver Kit off, or another mod shows the body somewhere.
            var model = _body.GetComponent<CharacterModel>();
            model.Position = _onSled.position;
            model.Rotation = _onSled.rotation;
        }

        private void FollowOnRope()
        {
            var puller = _carrier.GetComponent<CharacterModel>();
            var rope = puller.Position - _sled.position;
            var length = rope.magnitude;
            if (length > _spec.RopeLength * 4) PlaceSledBehind(puller);
            else if (length > _spec.RopeLength)
            {
                _sled.SetPositionAndRotation(puller.Position - rope / length * _spec.RopeLength, Quaternion.LookRotation(rope));
            }
        }

        private string Animation => _place is Grove ? "Planting" : null; // the forge's worker stands in a stock slot, which has its own

        private bool Begin(Worker worker)
        {
            if (!Enabled || _brought.Count == 0 && !_registry.AnyWaiting || !_place.IsReadyFor(this)) return false;
            if (_brought.Count > 0) return BeginWithBrought(worker);
            _body = _registry.TakeNearest(Transform.position, District, this);
            if (!_body) return false;
            Now = Stage.Fetching;
            Errand++;
            NewWalk();
            _who = _registry.Describe(_body);
            _startedDay = _dayNightCycle.PartialDayNumber;
            _registry.KeepFor(_body, HoursKept);
            Watch(worker);
            _place.Expect(this);
            TakeSledOut();
            Report("on the way");
            return true;
        }

        private bool BeginWithBrought(Worker worker)
        {
            _who = _brought[0];
            _brought.RemoveAt(0);
            _startedDay = _dayNightCycle.PartialDayNumber;
            _careLeft = _spec.HoursOfCare;
            _stepRunning = false;
            Now = Stage.Caring;
            Watch(worker);
            _place.ReceiveBrought();
            Report("was brought by the second cart");
            return true;
        }

        private Decision Fetch(BehaviorAgent agent)
        {
            switch (WalkTo(agent, _body.Transform.position, out var decision))
            {
                case Walk.Going: return decision;
                case Walk.Impossible:
                    Abandon("nobody can get there");
                    return Decision.ReleaseNextTick();
            }

            PickUp();
            return Return(agent);
        }

        private void PickUp()
        {
            Now = Stage.Returning;
            NewWalk();
            var enterer = _body.GetComponent<Enterer>();
            var wasInside = enterer.IsInside;
            enterer.UnreserveSlotAndExit(); // a seat or bed would otherwise stay taken until the body is deleted
            _body.GetComponent<CharacterModel>().Show(); // whoever dies at home is hidden
            if (wasInside) _body.GetComponent<CharacterAnimator>().SetBool("Dead", true); // leaving a seat stops its animation
            _registry.KeepFor(_body, HoursKept);
            SlowDown();
            Report("picked up" + (wasInside ? " inside a building" : ""));
        }

        private Decision Return(BehaviorAgent agent)
        {
            var destination = _place.DestinationOf(this);
            if (_place is SecondCart && !destination.HasValue)
            {
                Abandon("no forge to go to");
                return Decision.ReleaseNextTick();
            }

            var walk = destination.HasValue ? WalkTo(agent, destination.Value, out var decision) : WalkTo(agent, _accessible.Accessible, out decision);
            switch (walk)
            {
                case Walk.Going: return decision;
                case Walk.Impossible:
                    Abandon("no way back");
                    return Decision.ReleaseNextTick();
            }

            if (_place is SecondCart cart) return HandOver(cart);
            Now = Stage.Caring;
            _stepRunning = false;
            SpeedUp();
            PutSledAway();
            _registry.KeepFor(_body, HoursKept);
            _place.Receive(this, _body);
            _careLeft = _spec.HoursOfCare * _place.CareShare(this);
            Report("brought here");
            return Care(agent);
        }

        private Decision HandOver(SecondCart cart)
        {
            TakeOffSled(); // or it would be shown again at the end
            cart.HandOver(_who);
            cart.Receive(this, _body);
            _registry.LetGo(_body);
            End("handed over at the forge");
            return Decision.ReleaseNextTick();
        }

        /// <summary>In steps of a quarter of an hour, so that a stop in the power supply or a lost worker only costs the step.</summary>
        private Decision Care(BehaviorAgent agent)
        {
            if (_stepRunning) _careLeft -= CareStep * _place.Pace * agent.GetComponent<Worker>().WorkingSpeedMultiplier;
            _stepRunning = false;
            if (_careLeft > .01f)
            {
                if (_body) _registry.KeepFor(_body, HoursKept);
                if (!_place.TryCare(agent, CareStep, out var decision, out _stepRunning))
                {
                    Animate(null, null);
                    return Decision.ReleaseNow();
                }

                Animate(_carrier, Animation);
                return decision;
            }

            var resting = _who.RestingAt(_dayNightCycle.DayNumber, _place.LayToRest(this, _who.Name));
            _book.Write(resting);
            if (_body) _registry.LetGo(_body);
            End("laid to rest");
            return Decision.ReleaseNextTick();
        }

        private void TakeOver(Worker worker)
        {
            Animate(null, null);
            _stepRunning = false;
            Watch(worker);
            Report("cared for by the next worker");
        }

        /// <summary>The body stays where it is and goes back on the list.</summary>
        private void Abandon(string reason)
        {
            if (Now == Stage.None) return;
            var body = _body;
            End(reason);
            _registry.GiveBack(body, this);
        }

        private void End(string reason)
        {
            Report(reason);
            _place.Cancel(this); // nothing is left to cancel once the farewell is over
            SpeedUp();
            Animate(null, null);
            PutSledAway();
            Watch(null);
            Now = Stage.None;
            _body = null;
        }

        private void TakeSledOut()
        {
            PlaceSledBehind(_carrier.GetComponent<CharacterModel>());
            _ropes.SetActive(true);
            _carriedBodies.Add(this);
        }

        private void PutSledAway()
        {
            if (_carrier) Moves.StopPulling(_carrier, Key);
            _carriedBodies.Remove(this);
            TakeOffSled();
            if (!_sled) return;
            _ropes.SetActive(false);
            _sled.localPosition = _sledHome;
            _sled.localRotation = _sledHomeRotation;
        }

        private void TakeOffSled()
        {
            if (!_placed) return;
            _placed = false;
            if (_body) Moves.Free(_body, Key);
        }

        private void PlaceSledBehind(CharacterModel puller) =>
            _sled.SetPositionAndRotation(puller.Position - puller.Rotation * Vector3.forward * _spec.RopeLength, puller.Rotation);

        private void Watch(Worker worker)
        {
            if (_carrier) _carrier.GetComponent<Character>().Died -= OnCarrierDied;
            _carrier = worker;
            if (_carrier) _carrier.GetComponent<Character>().Died += OnCarrierDied;
        }

        private void OnCarrierDied(object sender, EventArgs e)
        {
            if (Now == Stage.Caring) TakeOver(null);
            else Abandon("its worker died");
        }

        private void SlowDown()
        {
            if (_slowed || _spec.SpeedWhileCarrying == 0) return;
            _slowed = true;
            Bonuses.Set(_carrier, Key, SpeedBonus, _spec.SpeedWhileCarrying);
        }

        private void SpeedUp()
        {
            if (!_slowed) return;
            _slowed = false;
            if (_carrier) Bonuses.Set(_carrier, Key, SpeedBonus, 0);
        }

        private void Report(string what)
        {
            var hours = (_dayNightCycle.PartialDayNumber - _startedDay) * 24;
            Debug.Log($"{ModStarter.Mark}sled {Number}: {_who.Name} {what}, {hours:0.00} h into the errand, at {_sled.position}");
        }
    }

    /// <summary>The first sled, or the cart, of every building of ours that cares for the dead.</summary>
    public sealed class BodyCare : CareJob
    {
        private static readonly ComponentKey Saved = new ComponentKey("LastFarewell.BodyCare");

        public BodyCare(BodyRegistry registry, CarriedBodies carriedBodies, ReferenceSerializer references, IDayNightCycle dayNightCycle, OpenPlaces open)
            : base(registry, carriedBodies, references, dayNightCycle, open)
        {
        }

        public override int Number => 1;

        protected override string Key => "LastFarewell.Sled";

        protected override ComponentKey SaveKey => Saved;

        protected override string SledName => "#Sled";

        protected override CareJob Other => GetComponent<SecondCare>() is { HasSled: true } second ? second : null;

        protected override bool HasThisErrand(Worker worker) => IsAtIt<BodyCare>(worker);
    }

    /// <summary>The second sled of the Farewell Grove, for its second keeper. Every grove has this job, but it does nothing without the sled.</summary>
    public sealed class SecondCare : CareJob
    {
        private static readonly ComponentKey Saved = new ComponentKey("LastFarewell.SecondCare");

        public SecondCare(BodyRegistry registry, CarriedBodies carriedBodies, ReferenceSerializer references, IDayNightCycle dayNightCycle, OpenPlaces open)
            : base(registry, carriedBodies, references, dayNightCycle, open)
        {
        }

        public override int Number => 2;

        protected override string Key => "LastFarewell.Sled2";

        protected override ComponentKey SaveKey => Saved;

        protected override string SledName => "#Sled2";

        protected override CareJob Other => GetComponent<BodyCare>();

        protected override bool HasThisErrand(Worker worker) => IsAtIt<SecondCare>(worker);
    }
}
