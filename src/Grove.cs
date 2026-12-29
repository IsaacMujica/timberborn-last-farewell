using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Timberborn.BaseComponentSystem;
using Timberborn.BehaviorSystem;
using Timberborn.BlockSystem;
using Timberborn.CharacterModelSystem;
using Timberborn.EntitySystem;
using Timberborn.Goods;
using Timberborn.MortalSystem;
using Timberborn.Navigation;
using Timberborn.Persistence;
using Timberborn.SimpleOutputBuildings;
using Timberborn.SoilMoistureSystem;
using Timberborn.TickSystem;
using Timberborn.TimeSystem;
using Timberborn.WalkingSystem;
using Timberborn.WorldPersistence;
using UnityEngine;

namespace LastFarewell
{
    /// <summary>
    /// The hollows of the Farewell Grove. A hollow is free, holds a body for the hour of the burial, or has a birch: over someone, or an ordinary
    /// one that the keeper planted. Cutting the birch frees the hollow. The trees are the stock birch pictures, not trees of the game's own forest.
    /// </summary>
    public sealed class Grove : RestingPlace, IAwakableComponent, IPersistentEntity, IInitializableEntity, IAllowedGoodProvider
    {
        private const string Log = "Log";
        private const string Dirt = "Dirt";
        private const float ShareWhenDug = .5f;
        private const float StepBetweenGuests = .75f;

        public enum Use { Free, Burial, Birch, FarewellBirch }

        private static readonly ComponentKey SaveKey = new ComponentKey("LastFarewell.Grove");
        private static readonly ListKey<int> UsesKey = new ListKey<int>("Uses");
        private static readonly ListKey<float> GrownKey = new ListKey<float>("Grown");
        private static readonly ListKey<float> DryKey = new ListKey<float>("Dry");
        private static readonly ListKey<int> LogsOwedKey = new ListKey<int>("LogsOwed");
        private static readonly ListKey<int> DugKey = new ListKey<int>("Dug");
        private static readonly ListKey<string> NamesKey = new ListKey<string>("Names");
        private static readonly ListKey<int> SledsKey = new ListKey<int>("Sleds");

        private readonly ISoilMoistureService _soil;
        private readonly List<Hollow> _hollows = new List<Hollow>();
        private LastFarewellGroveSpec _spec;
        private SimpleOutputInventory _stock;

        public Grove(ISoilMoistureService soil) => _soil = soil;

        public IReadOnlyList<Hollow> Hollows => _hollows;

        public LastFarewellGroveSpec Spec => _spec;

        public override bool IsReadyFor(CareJob job) => PlaceFor(job) != null;

        public override bool EldersWalkHere => FarewellSettings.EldersWalkToTheGrove;

        public override Vector3? DestinationOf(CareJob job) => PlaceFor(job)?.Stand.position;

        public override float Pace => 1;

        public override float CareShare(CareJob job) => Burial(job)?.Dug == true ? ShareWhenDug : 1;

        public bool HasRoomForDirt => _stock.Inventory.HasUnreservedCapacity(new GoodAmount(Dirt, 1));

        /// <summary>The hollow of the burial that is going on or about to begin.</summary>
        public Vector3 BurialPlace(CareJob job) => (PlaceFor(job) ?? _hollows[0]).Place.position;

        /// <summary>Where others can stand at a burial: on the walk beside the hollow, left and right of the keeper, nearest first.</summary>
        public List<Vector3> PlacesAround(CareJob job, int most)
        {
            var places = new List<Vector3>();
            var hollow = PlaceFor(job);
            if (hollow == null) return places;
            var middle = hollow.Stand.localPosition;
            var first = _hollows.Min(other => other.Stand.localPosition.z);
            var last = _hollows.Max(other => other.Stand.localPosition.z);
            for (var step = 1; places.Count < most && step * StepBetweenGuests < last - first + StepBetweenGuests; step++)
            {
                foreach (var side in new[] { 1, -1 })
                {
                    var z = middle.z + side * step * StepBetweenGuests;
                    if (z < first - .2f || z > last + .2f || places.Count == most) continue;
                    places.Add(hollow.Stand.parent.TransformPoint(new Vector3(middle.x, middle.y, z)));
                }
            }

            return places;
        }

        public void Awake()
        {
            _spec = GetComponent<LastFarewellGroveSpec>();
            _stock = GetComponent<SimpleOutputInventory>();
            var children = GameObject.GetComponentsInChildren<Transform>(true);
            for (var number = 1; ; number++)
            {
                var place = children.FirstOrDefault(child => child.name == "#Hollow" + number);
                if (!place) break;
                _hollows.Add(new Hollow(number, place, children.First(child => child.name == "#Stand" + number)));
            }

            foreach (var hollow in _hollows) Draw(hollow);
        }

        public void InitializeEntity()
        {
            foreach (var hollow in _hollows) Draw(hollow);
        }

        /// <summary>Read by the stock inventory, before this component wakes up.</summary>
        public IEnumerable<string> GetAllowedGoods() => GetComponent<LastFarewellDiggerSpec>() == null ? ImmutableArray.Create(Log) : ImmutableArray.Create(Log, Dirt);

        public override void Expect(CareJob job)
        {
            if (PlaceFor(job) is { } hollow) hollow.KeptFor = job.Number;
        }

        public override void Receive(CareJob job, Mortal body)
        {
            var hollow = Burial(job);
            if (hollow == null)
            {
                hollow = PlaceFor(job);
                hollow.Use = Use.Burial;
                hollow.KeptFor = job.Number;
                // A log for the cradle, from the grove's own wood. A grove without wood owes it, and gets it back from the birch.
                var cradle = new GoodAmount(Log, _spec.CradleLogs);
                hollow.LogsOwed = 0;
                if (_stock.Inventory.HasUnreservedStock(cradle)) _stock.Inventory.TakeConsumed(cradle);
                else hollow.LogsOwed = _spec.CradleLogs;
                Draw(hollow);
            }

            body.GetComponent<NavMeshObserver>().Disable(); // it would put the body back on the path
            var bed = hollow.Place.position + Vector3.down * _spec.HollowDepth;
            body.Transform.position = bed;
            var model = body.GetComponent<CharacterModel>();
            model.Position = bed;
            model.Rotation = hollow.Place.rotation * Quaternion.Euler(0, 90, 0);
        }

        public override bool TryCare(BehaviorAgent agent, float hours, out Decision decision, out bool working)
        {
            var wait = agent.GetComponent<WaitExecutor>();
            wait.LaunchForSpecifiedTime(hours);
            decision = Decision.ReturnWhenFinished(wait);
            working = true;
            return true;
        }

        public override int LayToRest(CareJob job, string name)
        {
            var hollow = PlaceFor(job);
            if (hollow == null) return 0;
            hollow.Name = name;
            Plant(hollow, Use.FarewellBirch);
            Debug.Log($"{ModStarter.Mark}grove: hollow {hollow.Number} shows {hollow.WhatShows()}");
            return hollow.Number;
        }

        public override void Cancel(CareJob job)
        {
            if (Burial(job) is { } hollow) Clear(hollow);
            foreach (var kept in _hollows) if (kept.KeptFor == job.Number) kept.KeptFor = 0;
        }

        // --- a digger's work

        /// <summary>Only the places that are kept free are worth digging ahead of time.</summary>
        public Hollow NextToDig()
        {
            var free = _hollows.Where(hollow => hollow.Use == Use.Free).ToList();
            return free.Count(hollow => hollow.Dug) < _spec.HollowsKeptFree ? free.FirstOrDefault(hollow => !hollow.Dug) : null;
        }

        public void Dig(Hollow hollow)
        {
            hollow.Dug = true;
            Draw(hollow);
        }

        public void StoreDirt() => _stock.Inventory.GiveProduced(new GoodAmount(Dirt, 1));

        // --- the keeper's second job

        public Hollow NextToCut()
        {
            Hollow ordinary = null;
            foreach (var hollow in _hollows)
            {
                if (!IsGrown(hollow) || !HasRoomFor(LogsFrom(hollow))) continue;
                if (hollow.Use == Use.FarewellBirch) return hollow;
                ordinary ??= hollow;
            }

            return ordinary;
        }

        public Hollow NextToClear() => _hollows.FirstOrDefault(hollow => HasTree(hollow) && !IsGrown(hollow) && hollow.DryDays >= _spec.DryDays);

        public Hollow NextToPlant() =>
            _hollows.Count(hollow => hollow.Use == Use.Free) > _spec.HollowsKeptFree ? _hollows.LastOrDefault(hollow => hollow.Use == Use.Free && hollow.KeptFor == 0 && IsMoist(hollow)) : null;

        public void Plant(Hollow hollow, Use use)
        {
            hollow.Use = use;
            hollow.KeptFor = 0;
            hollow.Dug = false;
            hollow.GrownDays = 0;
            hollow.DryDays = 0;
            Draw(hollow);
        }

        public int Cut(Hollow hollow)
        {
            var logs = LogsFrom(hollow);
            if (logs > 0) _stock.Inventory.GiveProduced(new GoodAmount(Log, logs));
            Clear(hollow);
            return logs;
        }

        public void Clear(Hollow hollow)
        {
            hollow.Use = Use.Free;
            hollow.KeptFor = 0;
            hollow.Dug = false;
            hollow.Name = "";
            hollow.LogsOwed = 0;
            hollow.GrownDays = 0;
            hollow.DryDays = 0;
            Draw(hollow);
        }

        public void Grow(float days)
        {
            foreach (var hollow in _hollows)
            {
                if (!HasTree(hollow) || IsGrown(hollow)) continue;
                if (IsMoist(hollow))
                {
                    hollow.GrownDays += days;
                    hollow.DryDays = 0;
                }
                else hollow.DryDays += days;

                Draw(hollow);
            }
        }

        public static bool HasTree(Hollow hollow) => hollow.Use == Use.Birch || hollow.Use == Use.FarewellBirch;

        public float DaysToGrow(Hollow hollow) => hollow.Use == Use.FarewellBirch ? _spec.FarewellBirchDays : _spec.BirchDays;

        public bool IsGrown(Hollow hollow) => HasTree(hollow) && hollow.GrownDays >= DaysToGrow(hollow);

        public void Save(IEntitySaver entitySaver)
        {
            if (_hollows.All(hollow => hollow.Use == Use.Free && !hollow.Dug)) return;
            var saver = entitySaver.GetComponent(SaveKey);
            saver.Set(UsesKey, _hollows.Select(hollow => (int)hollow.Use).ToList());
            saver.Set(GrownKey, _hollows.Select(hollow => hollow.GrownDays).ToList());
            saver.Set(DryKey, _hollows.Select(hollow => hollow.DryDays).ToList());
            saver.Set(LogsOwedKey, _hollows.Select(hollow => hollow.LogsOwed).ToList());
            saver.Set(DugKey, _hollows.Select(hollow => hollow.Dug ? 1 : 0).ToList());
            saver.Set(NamesKey, _hollows.Select(hollow => hollow.Name).ToList());
            saver.Set(SledsKey, _hollows.Select(hollow => hollow.Use == Use.Burial ? hollow.KeptFor : 0).ToList());
        }

        public void Load(IEntityLoader entityLoader)
        {
            if (!entityLoader.TryGetComponent(SaveKey, out var loader)) return;
            var uses = loader.Get(UsesKey);
            var grown = loader.Get(GrownKey);
            var dry = loader.Get(DryKey);
            var owed = loader.Get(LogsOwedKey);
            var names = loader.Get(NamesKey);
            var dug = loader.Has(DugKey) ? loader.Get(DugKey) : new List<int>(); // new in 0.3.0.0
            var sleds = loader.Has(SledsKey) ? loader.Get(SledsKey) : new List<int>(); // new in 0.6.0.0
            for (var k = 0; k < _hollows.Count && k < uses.Count; k++)
            {
                _hollows[k].Use = (Use)uses[k];
                _hollows[k].GrownDays = grown[k];
                _hollows[k].DryDays = dry[k];
                _hollows[k].LogsOwed = owed[k];
                _hollows[k].Name = names[k];
                _hollows[k].Dug = k < dug.Count && dug[k] == 1;
                if (_hollows[k].Use == Use.Burial) _hollows[k].KeptFor = k < sleds.Count ? sleds[k] : 1;
            }
        }

        private int LogsFrom(Hollow hollow) =>
            hollow.Use == Use.FarewellBirch ? _spec.FarewellBirchLogs - hollow.LogsOwed : _spec.BirchLogs;

        private bool HasRoomFor(int logs) => logs == 0 || _stock.Inventory.HasUnreservedCapacity(new GoodAmount(Log, logs));

        private bool IsMoist(Hollow hollow) =>
            _soil.SoilIsMoist(NavigationCoordinateSystem.WorldToGridInt(hollow.Place.position + Vector3.up * .1f));

        /// <summary>Where this sled brings someone: the burial that goes on, the hollow kept for it, or a free one, dug ones first.</summary>
        private Hollow PlaceFor(CareJob job)
        {
            Hollow best = null;
            foreach (var hollow in _hollows)
            {
                if (hollow.KeptFor == job.Number && (hollow.Use == Use.Burial || hollow.Use == Use.Free)) return hollow;
                if (hollow.Use == Use.Free && hollow.KeptFor == 0 && (best == null || hollow.Dug && !best.Dug)) best = hollow;
            }

            return best;
        }

        private Hollow Burial(CareJob job) => _hollows.FirstOrDefault(hollow => hollow.Use == Use.Burial && hollow.KeptFor == job.Number);

        private void Draw(Hollow hollow)
        {
            var tree = HasTree(hollow);
            var share = tree ? Mathf.Clamp01(hollow.GrownDays / DaysToGrow(hollow)) : 0;
            var bed = hollow.Use == Use.Free && !hollow.Dug;
            hollow.Show("#Open", bed);
            hollow.Show("#Dug", !tree && !bed);
            hollow.Show("#Mound", tree);
            hollow.Show("#Marker", hollow.Use == Use.FarewellBirch);
            hollow.Show("#Seedling", tree && share < .4f, 1.3f + 1.5f * share);
            hollow.Show("#Birch", tree && share >= .4f, .45f + .4f * share);
        }

        /// <summary>One place, with the models that show its state.</summary>
        public sealed class Hollow
        {
            public Hollow(int number, Transform place, Transform stand)
            {
                Number = number;
                Place = place;
                Stand = stand;
            }

            public int Number { get; }
            public Transform Place { get; }
            public Transform Stand { get; }
            public Use Use { get; set; }

            /// <summary>Dug deeper ahead of time by a digger, so a burial here takes half as long.</summary>
            public bool Dug { get; set; }

            /// <summary>The number of the sled that brings someone here, or that the burial belongs to. 0: none.</summary>
            public int KeptFor { get; set; }

            public float GrownDays { get; set; }
            public float DryDays { get; set; }
            public int LogsOwed { get; set; }

            /// <summary>Who rests under the birch, or nothing.</summary>
            public string Name { get; set; } = "";

            public void Show(string part, bool visible, float size = 1)
            {
                var child = Place.Find(part);
                if (!child) return;
                child.gameObject.SetActive(visible);
                if (visible) child.localScale = Vector3.one * size;
            }

            /// <summary>For the log: what the game really draws here.</summary>
            public string WhatShows()
            {
                var parts = new List<string>();
                foreach (Transform child in Place)
                {
                    var picture = child.GetComponentInChildren<MeshRenderer>(true);
                    var mesh = picture ? picture.GetComponent<MeshFilter>().sharedMesh : null;
                    parts.Add($"{child.name} {(child.gameObject.activeInHierarchy ? "on" : "off")}" + (child.gameObject.activeSelf
                        ? $" ({(mesh ? mesh.vertexCount : 0)} corners, drawn {picture && picture.enabled}, {(picture && picture.sharedMaterial ? picture.sharedMaterial.name : "no material")}, "
                          + $"{(picture ? picture.bounds.ToString() : "no size")})" : ""));
                }

                return string.Join("; ", parts);
            }
        }
    }

    /// <summary>Lets the birches grow, once an hour.</summary>
    public sealed class GroveGrowth : TickableComponent, IAwakableComponent, IFinishedStateListener
    {
        private readonly IDayNightCycle _time;
        private Grove _grove;
        private float _lastDay;

        public GroveGrowth(IDayNightCycle time) => _time = time;

        public void Awake()
        {
            _grove = GetComponent<Grove>();
            DisableComponent();
        }

        public void OnEnterFinishedState()
        {
            _lastDay = _time.PartialDayNumber;
            EnableComponent();
        }

        public void OnExitFinishedState() => DisableComponent();

        public override void Tick()
        {
            var passed = _time.PartialDayNumber - _lastDay;
            if (passed < 1 / 24f) return;
            _lastDay += passed;
            _grove.Grow(passed);
        }
    }
}
