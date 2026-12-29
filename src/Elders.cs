using System.Collections.Generic;
using BeaverKit;
using Timberborn.BaseComponentSystem;
using Timberborn.BehaviorSystem;
using Timberborn.Beavers;
using Timberborn.BlockSystem;
using Timberborn.Characters;
using Timberborn.EnterableSystem;
using Timberborn.EntitySystem;
using Timberborn.GameDistricts;
using Timberborn.MortalSystem;
using Timberborn.SingletonSystem;
using Timberborn.TimeSystem;
using Timberborn.WalkingSystem;
using Timberborn.WorkSystem;
using UnityEngine;

namespace LastFarewell
{
    /// <summary>
    /// Who has retired, and to which place. Worked out at dawn, when the game checks old age, and once after loading. Each place saves its own elders, because
    /// more well-being gives them more days, so the days alone would send some of them back to work after loading. What an elder does
    /// goes through Beaver Kit, so that other mods can change beavers too.
    /// </summary>
    public sealed class Elders : ILoadableSingleton, IUpdatableSingleton, IUnloadableSingleton
    {
        private const string Key = "LastFarewell.Retired";

        private readonly EventBus _eventBus;
        private readonly EntityComponentRegistry _entities;
        private readonly List<ElderPlace> _places = new List<ElderPlace>();
        private readonly Dictionary<BaseComponent, ElderPlace> _retired = new Dictionary<BaseComponent, ElderPlace>();

        public Elders(EventBus eventBus, EntityComponentRegistry entities)
        {
            _eventBus = eventBus;
            _entities = entities;
        }

        private bool _checkSoon;

        internal static Elders Current { get; private set; }

        public void Load()
        {
            Current = this;
            _eventBus.Register(this);
            _checkSoon = true;
            // During working hours, sitting with the others is what a retired elder does instead of a job. The game asks for work before leisure, so
            // otherwise an elder would spend the last days on every other pastime first. The evening stays free, as for any worker.
            Habits.Add("LastFarewell.Day", Habits.BeforeWork, IsRetired,
                agent => agent.GetComponent<WorkerWorkingHours>().AreWorkingHours ? Sit(agent) : Decision.ReleaseNow());
            Habits.Add("LastFarewell.Evening", Habits.FreeTime, IsRetired, Sit, priority: 1);
            Life.AddLastPlace("LastFarewell", LastPlaceFor);
        }

        /// <summary>Asked for while the game is still sorting out its districts, so the work waits for the next frame.</summary>
        public void CheckSoon() => _checkSoon = true;

        public void UpdateSingleton()
        {
            if (!_checkSoon) return;
            _checkSoon = false;
            Update();
        }

        public void Unload()
        {
            Current = null;
            ElderPlace.Attractions.Clear();
            GroveVisits.Open.Clear();
        }

        [OnEvent]
        public void OnDaytimeStart(DaytimeStartEvent started) => Update();

        public void Add(ElderPlace place)
        {
            if (!_places.Contains(place)) _places.Add(place);
        }

        public void Remove(ElderPlace place)
        {
            if (!_places.Remove(place)) return;
            var guests = new List<BaseComponent>();
            foreach (var pair in _retired)
            {
                if (pair.Value == place) guests.Add(pair.Key);
            }

            SendBackToWork(guests); // until another place is free
        }

        private void SendBackToWork(List<BaseComponent> elders)
        {
            foreach (var elder in elders)
            {
                _retired.Remove(elder);
                if (elder) Work.Allow(elder, Key);
            }
        }

        public bool IsRetired(BaseComponent beaver) => PlaceOf(beaver);

        public ElderPlace PlaceOf(BaseComponent character) => _retired.Count > 0 && character.GetComponent<Worker>() is { } worker && _retired.TryGetValue(worker, out var place) && place ? place : null;

        public IEnumerable<BaseComponent> EldersOf(ElderPlace place)
        {
            foreach (var pair in _retired)
            {
                if (pair.Value == place && pair.Key && !pair.Key.GetComponent<Mortal>().Dead) yield return pair.Key;
            }
        }

        public void Update()
        {
            var gone = new List<BaseComponent>();
            foreach (var elder in _retired.Keys)
            {
                if (!elder || elder.GetComponent<Mortal>().Dead) gone.Add(elder);
            }

            foreach (var elder in gone) _retired.Remove(elder);
            if (!FarewellSettings.EldersRetire)
            {
                SendBackToWork(new List<BaseComponent>(_retired.Keys));
                foreach (var place in _places) place.ForgetEldersBefore();
                return;
            }

            if (_places.Count == 0) return;
            var retiring = new List<(BaseComponent Worker, ElderPlace Place)>();
            var workers = new List<BaseComponent>();
            foreach (var worker in _entities.GetAll<Worker>())
            {
                if (worker.GetComponent<Beaver>() && !_retired.ContainsKey(worker) && !worker.GetComponent<Mortal>().Dead) workers.Add(worker);
            }

            // Those who had retired before the town was saved keep their seats, so they come first.
            foreach (var worker in workers)
            {
                foreach (var place in _places)
                {
                    if (!place.HadElder(worker)) continue;
                    _retired.Add(worker, place);
                    retiring.Add((worker, place));
                    break;
                }
            }

            foreach (var place in _places) place.ForgetEldersBefore();
            foreach (var worker in workers)
            {
                if (_retired.ContainsKey(worker)) continue;
                var place = FreePlaceFor(worker);
                if (place) _retired.Add(worker, place);
                if (place) retiring.Add((worker, place));
            }

            foreach (var (worker, place) in retiring)
            {
                place.Reseat(); // after loading, an elder is inside before anyone knows that they have retired
                Work.Refuse(worker, Key);
                Debug.Log($"{ModStarter.Mark}{worker.GetComponent<Character>().FirstName} retires with {Life.DaysLeft(worker):0.0} days left, to {place.Name}");
            }
        }

        private ElderPlace FreePlaceFor(BaseComponent worker)
        {
            var daysLeft = Life.DaysLeft(worker);
            foreach (var place in _places)
            {
                if (daysLeft > place.Spec.LastDays) continue;
                if (!place.District || place.District != worker.GetComponent<Citizen>().AssignedDistrict) continue;
                var taken = 0;
                foreach (var other in _retired.Values)
                {
                    if (other == place) taken++;
                }

                if (taken < place.Spec.ElderSeats) return place;
            }

            return null;
        }

        private Decision Sit(BehaviorAgent agent)
        {
            var decision = Decision.ReleaseNow();
            var place = PlaceOf(agent);
            if (place) Sitting.TryDecide(agent, place, ref decision);
            return decision;
        }

        /// <summary>On the last morning an elder walks to the grove, or stays seated among friends, instead of going to a random spot.</summary>
        private DeathPlace? LastPlaceFor(BaseComponent beaver)
        {
            var name = beaver.GetComponent<Character>().FirstName;
            var grove = GroveFor(beaver);
            if (grove)
            {
                Debug.Log($"{ModStarter.Mark}{name} walks to the grove");
                return DeathPlace.At(grove.Access.Value);
            }

            var building = beaver.GetComponent<Enterer>().CurrentBuilding;
            if (!building || !building.GetComponent<ElderPlace>()) return null;
            Debug.Log($"{ModStarter.Mark}{name} stays among friends");
            return DeathPlace.Here;
        }

        /// <summary>The nearest staffed grove with a free hollow in the elder's district, or none.</summary>
        private BodyCare GroveFor(BaseComponent elder)
        {
            BodyCare nearest = null;
            var best = float.MaxValue;
            var district = elder.GetComponent<Citizen>().AssignedDistrict;
            foreach (var workplace in _entities.GetEnabled<Workplace>())
            {
                var grove = workplace.GetComponent<BodyCare>();
                if (!grove || !grove.WelcomesElders || grove.Access == null || grove.District != district) continue;
                var distance = (grove.Access.Value - elder.Transform.position).sqrMagnitude;
                if (distance >= best) continue;
                best = distance;
                nearest = grove;
            }

            return nearest;
        }
    }

    internal static class Sitting
    {
        private const float HoursSeated = .5f;

        /// <summary>Walks to the place, or stays seated for a while. False when the place can't be reached or entered.</summary>
        public static bool TryDecide(BaseComponent elder, ElderPlace place, ref Decision decision)
        {
            var walk = elder.GetComponent<WalkInsideExecutor>();
            switch (walk.Launch(place.Enterable))
            {
                case ExecutorStatus.Running:
                    decision = Decision.ReleaseWhenFinished(walk);
                    return true;
                case ExecutorStatus.Success:
                    var wait = elder.GetComponent<WaitExecutor>();
                    wait.LaunchForSpecifiedTime(HoursSeated);
                    decision = Decision.ReleaseWhenFinished(wait);
                    return true;
                default:
                    return false;
            }
        }
    }
}
