using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Timberborn.Attractions;
using Timberborn.BaseComponentSystem;
using Timberborn.Beavers;
using Timberborn.BlockSystem;
using Timberborn.BlockingSystem;
using Timberborn.Buildings;
using Timberborn.CharacterModelSystem;
using Timberborn.Effects;
using Timberborn.EnterableSystem;
using Timberborn.EntitySystem;
using Timberborn.GameDistricts;
using Timberborn.MechanicalSystem;
using Timberborn.MortalSystem;
using Timberborn.NeedSystem;
using Timberborn.Persistence;
using Timberborn.ScienceSystem;
using Timberborn.TickSystem;
using Timberborn.TimeSystem;
using Timberborn.WorkSystem;
using Timberborn.WorldPersistence;
using UnityEngine;

namespace LastFarewell
{
    /// <summary>
    /// A finished building where retired elders sit. They tell stories to kits (Folktails) or work out science (Iron Teeth).
    /// Nobody else comes in. With Beaver Library they also teach the kits: the Library adds its schooling need to this building's blueprint, reads
    /// <see cref="TeachersPresent"/> and does the rest. Without it, nothing here depends on it.
    /// </summary>
    public sealed class ElderPlace : TickableComponent, IAwakableComponent, IFinishedStateListener, IDeletableEntity, IPersistentEntity,
        IBuildingEfficiencyProvider
    {
        private const string SchoolNeed = "BL_Schooling";
        private const string Pose = "Sitting";
        private static readonly ComponentKey SaveKey = new ComponentKey("LastFarewell.ElderPlace");
        private static readonly PropertyKey<float> ScienceKey = new PropertyKey<float>("Science");
        private static readonly ListKey<string> EldersKey = new ListKey<string>("Elders");

        /// <summary>Lets the two patches below pass over every other attraction at once.</summary>
        internal static readonly Dictionary<BaseComponent, ElderPlace> Attractions = new Dictionary<BaseComponent, ElderPlace>();

        private readonly Elders _elders;
        private readonly ScienceService _scienceService;
        private readonly IDayNightCycle _dayNightCycle;
        private readonly List<Seat> _seats = new List<Seat>();
        private readonly List<GameObject> _mats = new List<GameObject>();
        private MechanicalBuilding _power;
        private BlockableObject _blockable;
        private readonly HashSet<Guid> _eldersBefore = new HashSet<Guid>();
        private float _science;
        private int _lastTeachers;

        public ElderPlace(Elders elders, ScienceService scienceService, IDayNightCycle dayNightCycle)
        {
            _elders = elders;
            _scienceService = scienceService;
            _dayNightCycle = dayNightCycle;
        }

        /// <summary>For Beaver Library: <see cref="TeachersPresent"/> has a new value.</summary>
        public event EventHandler TeachersChanged;

        private enum For
        {
            Elder,
            Kit
        }

        public LastFarewellElderPlaceSpec Spec { get; private set; }

        public Enterable Enterable { get; private set; }

        public DistrictCenter District => GetComponent<DistrictBuilding>().District;

        /// <summary>True when Beaver Library has made this building a school.</summary>
        public bool IsSchool { get; private set; }

        /// <summary>For Beaver Library: how many elders can teach right now.</summary>
        public int TeachersPresent => IsSchool && FarewellSettings.EldersTeach && IsRunning ? EldersSeated : 0;

        public int EldersSeated => _seats.Count(seat => IsElder(seat.Occupant));

        public int KitsInside => Enterable.EnterersInside.Count(enterer => enterer.GetComponent<Child>());

        /// <summary>The fewest elders who can teach the kits that are here.</summary>
        public int EldersTeaching => TeachersPresent == 0 ? 0 : Mathf.Min(TeachersPresent, Mathf.CeilToInt((float)KitsInside / Spec.KitsPerElder));

        public float SciencePerHour => IsRunning ? Spec.SciencePerHour * (EldersSeated - EldersTeaching) * (_power ? _power.Efficiency : 1) : 0;

        /// <summary>Nobody comes to an empty porch.</summary>
        public bool CanUse => EldersSeated > 0;

        public float Efficiency => 1;

        private bool IsRunning => Enabled && _blockable.IsUnblocked && (!_power || _power.ActiveAndPowered);

        public void Awake()
        {
            Spec = GetComponent<LastFarewellElderPlaceSpec>();
            Enterable = GetComponent<Enterable>();
            _power = GetComponent<MechanicalBuilding>();
            _blockable = GetComponent<BlockableObject>();
            FindSeats();
            Enterable.EntererAdded += (_, added) => Sit(added.Enterer);
            Enterable.EntererRemoved += (_, removed) => StandUp(removed.Enterer);
            GetComponent<DistrictBuilding>().ReassignedDistrict += (_, _) => _elders.CheckSoon(); // also raised after loading
            DisableComponent();
        }

        public void OnEnterFinishedState()
        {
            IsSchool = GetComponent<Attraction>().Effects.Any(effect => effect.NeedId == SchoolNeed);
            foreach (var mat in _mats) mat.SetActive(IsSchool || !string.IsNullOrEmpty(Spec.StoriesNeed));
            Attractions[GetComponent<Attraction>()] = this;
            Attractions[GetComponent<AttractionNeedBehavior>()] = this;
            _elders.Add(this);
            EnableComponent();
        }

        public void OnExitFinishedState()
        {
            Leave();
            DisableComponent();
        }

        public void DeleteEntity() => Leave();

        public override void Tick()
        {
            if (Spec.SciencePerHour > 0) GiveScience();
            // Seats, power, a pause and the switch all count, so this compares instead of listening to four events.
            var teachers = TeachersPresent;
            if (teachers == _lastTeachers) return;
            _lastTeachers = teachers;
            TeachersChanged?.Invoke(this, EventArgs.Empty);
        }

        public void Save(IEntitySaver entitySaver)
        {
            var elders = _elders.EldersOf(this).Select(elder => elder.GetComponent<EntityComponent>().EntityId.ToString()).ToList();
            if (_science <= 0 && elders.Count == 0) return;
            var saver = entitySaver.GetComponent(SaveKey);
            saver.Set(ScienceKey, _science);
            saver.Set(EldersKey, elders);
        }

        public void Load(IEntityLoader entityLoader)
        {
            if (!entityLoader.TryGetComponent(SaveKey, out var loader)) return;
            _science = loader.Get(ScienceKey);
            if (!loader.Has(EldersKey)) return; // saved before 0.6.1.2
            foreach (var elder in loader.Get(EldersKey))
            {
                if (Guid.TryParse(elder, out var id)) _eldersBefore.Add(id);
            }
        }

        /// <summary>True for an elder who had retired to this place when the town was saved.</summary>
        internal bool HadElder(BaseComponent beaver) => _eldersBefore.Count > 0 && _eldersBefore.Contains(beaver.GetComponent<EntityComponent>().EntityId);

        internal void ForgetEldersBefore() => _eldersBefore.Clear();

        /// <summary>Gives everyone inside the right seat again.</summary>
        public void Reseat()
        {
            foreach (var enterer in Enterable.EnterersInside) StandUp(enterer);
            foreach (var enterer in Enterable.EnterersInside) Sit(enterer);
        }

        /// <summary>Whether this beaver may come in, beyond the stock check for a free place: retired elders of this place, and kits.</summary>
        internal bool Welcomes(BaseComponent beaver)
        {
            if (IsElder(beaver) || beaver.GetComponent<Enterer>().CurrentBuilding == Enterable) return true;
            return beaver.GetComponent<Child>() && KitsInside < Spec.KitSeats && (TeachersPresent > 0 || TellsStories);
        }

        internal void LeaveOutStories(List<ContinuousEffect> effects)
        {
            if (!TellsStories) effects.RemoveAll(effect => effect.NeedId == Spec.StoriesNeed);
        }

        private bool TellsStories => FarewellSettings.OldStories && !string.IsNullOrEmpty(Spec.StoriesNeed);

        private void Leave()
        {
            Attractions.Remove(GetComponent<Attraction>());
            Attractions.Remove(GetComponent<AttractionNeedBehavior>());
            _elders.Remove(this);
        }

        private void GiveScience()
        {
            _science += SciencePerHour * _dayNightCycle.FixedDeltaTimeInHours;
            var points = Mathf.FloorToInt(_science);
            if (points == 0) return;
            _science -= points;
            _scienceService.AddPoints(points);
        }

        private bool IsElder(BaseComponent beaver)
        {
            var worker = beaver ? beaver.GetComponent<Worker>() : null;
            return worker && _elders.PlaceOf(worker) == this && !worker.GetComponent<Mortal>().Dead;
        }

        private void FindSeats()
        {
            var children = GameObject.GetComponentsInChildren<Transform>(true).ToLookup(child => child.name);
            foreach (var (use, count) in new[] { (For.Elder, Spec.ElderSeats), (For.Kit, Spec.KitSeats) })
            {
                for (var number = 1; number <= count; number++) _seats.Add(new Seat(use, children[$"#{use}{number}"].First()));
            }

            _mats.AddRange(children["#KitMats"].Select(mats => mats.gameObject));
        }

        private void Sit(Enterer enterer)
        {
            var use = IsElder(enterer) ? For.Elder : For.Kit;
            // When more come than there are seats of their kind, they take any other.
            var seat = _seats.Find(free => !free.Occupant && free.Use == use) ?? _seats.FindLast(free => !free.Occupant);
            if (seat == null) return; // stays hidden, as in a stock building without slots
            seat.Occupant = enterer;
            enterer.GetComponent<CharacterModel>().AnimateFollowingTarget(seat.Place, Pose);
        }

        private void StandUp(Enterer enterer)
        {
            var seat = _seats.Find(taken => taken.Occupant == enterer);
            if (seat == null) return;
            seat.Occupant = null;
            if (enterer) enterer.GetComponent<CharacterModel>().StopAnimating();
        }

        private sealed class Seat
        {
            public Seat(For use, Transform place)
            {
                Use = use;
                Place = place;
            }

            public For Use { get; }

            public Transform Place { get; }

            public Enterer Occupant { get; set; }
        }
    }

    /// <summary>The stock game lets anyone in while there is a place. Here only elders and kits may join the elders, and visitors must not take the seats of the grove's keepers.</summary>
    [HarmonyPatch(typeof(AttractionNeedBehavior), nameof(AttractionNeedBehavior.ActionPosition))]
    internal static class SeatsAreKept
    {
        private static void Postfix(AttractionNeedBehavior __instance, NeedManager needManager, ref Vector3? __result)
        {
            if (!__result.HasValue) return;
            if (ElderPlace.Attractions.TryGetValue(__instance, out var place) && !place.Welcomes(needManager)) __result = null;
            else if (GroveVisits.Open.TryGetValue(__instance, out var grove) && !grove.HasRoomFor(needManager)) __result = null;
        }
    }

    /// <summary>With the stories switched off, kits still come for lessons, but nobody gets stories.</summary>
    [HarmonyPatch(typeof(Attraction), nameof(Attraction.GetEfficiencyAdjustedEffects))]
    internal static class StoriesCanBeOff
    {
        private static void Postfix(Attraction __instance, List<ContinuousEffect> continuousEffects)
        {
            if (ElderPlace.Attractions.TryGetValue(__instance, out var place)) place.LeaveOutStories(continuousEffects);
        }
    }
}
