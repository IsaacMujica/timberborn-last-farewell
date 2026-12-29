using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Timberborn.Attractions;
using Timberborn.BaseComponentSystem;
using Timberborn.BlockingSystem;
using Timberborn.BlockSystem;
using Timberborn.Buildings;
using Timberborn.EnterableSystem;
using Timberborn.EntitySystem;
using Timberborn.WorkSystem;
using UnityEngine;

namespace LastFarewell
{
    /// <summary>
    /// Folktails: beavers visit the grove in their free time, as they visit a stock Contemplation Spot. Only once somebody rests there, and never
    /// more than there are seats, so that the keepers always find room.
    /// </summary>
    public sealed class GroveVisits : BaseComponent, IAwakableComponent, IFinishedStateListener, IDeletableEntity, IBuildingEfficiencyProvider
    {
        internal static readonly Dictionary<BaseComponent, GroveVisits> Open = new Dictionary<BaseComponent, GroveVisits>();

        private static readonly AccessTools.FieldRef<Enterable, int> OnTheWay = AccessTools.FieldRefAccess<Enterable, int>("_numberOfIncomingVisitors");

        private Enterable _enterable;
        private Workplace _workplace;
        private FarewellBook _book;
        private AttractionNeedBehavior _visit;

        public bool CanUse => FarewellSettings.Remembering && _book.Count > 0;

        public float Efficiency => 1;

        public bool HasSeats => _visit;

        public void Awake()
        {
            _enterable = GetComponent<Enterable>();
            _workplace = GetComponent<Workplace>();
            _book = GetComponent<FarewellBook>();
            _visit = GetComponent<AttractionNeedBehavior>();
        }

        public void OnEnterFinishedState()
        {
            if (HasSeats) Open[_visit] = this;
        }

        public void OnExitFinishedState() => Close();

        public void DeleteEntity() => Close();

        internal bool HasRoomFor(BaseComponent beaver)
        {
            if (beaver.GetComponent<Enterer>().CurrentBuilding == _enterable) return true;
            var keepers = _enterable.EnterersInside.Count(inside => IsKeeper(inside));
            return _enterable.NumberOfEnterersInside - keepers + OnTheWay(_enterable) < _enterable.Capacity - _workplace.MaxWorkers;
        }

        private bool IsKeeper(BaseComponent beaver)
        {
            var worker = beaver.GetComponent<Worker>();
            return worker && worker.Workplace == _workplace;
        }

        private void Close()
        {
            if (HasSeats) Open.Remove(_visit);
        }
    }

    /// <summary>
    /// Iron Teeth: a post with name plates. Whoever passes it remembers. The stock ranged effect does the work; this only holds it back until a
    /// forge has a name to show.
    /// </summary>
    public sealed class NamePost : BaseComponent, IAwakableComponent, IFinishedStateListener, IDeletableEntity
    {
        private readonly OpenPlaces _open;
        private readonly List<GameObject> _plates = new List<GameObject>();
        private BlockableObject _blockable;
        private bool _finished;
        private bool _blocked;

        public NamePost(OpenPlaces open) => _open = open;

        public bool Finished => _finished;

        public void Awake()
        {
            _blockable = GetComponent<BlockableObject>();
            var children = GameObject.GetComponentsInChildren<Transform>(true).ToLookup(child => child.name);
            for (var number = 1; children.Contains("#Plate" + number); number++) _plates.Add(children["#Plate" + number].First().gameObject);
        }

        public void OnEnterFinishedState()
        {
            if (_finished) return;
            _finished = true;
            _open.Changed += OnChanged;
            Refresh();
        }

        public void OnExitFinishedState() => Close();

        public void DeleteEntity() => Close();

        private void OnChanged(object sender, EventArgs e) => Refresh();

        private void Refresh()
        {
            var names = _open.ForgeNames().Take(_plates.Count).Count();
            for (var k = 0; k < _plates.Count; k++) _plates[k].SetActive(k < names);
            Block(names == 0 || !FarewellSettings.Remembering);
        }

        private void Close()
        {
            if (!_finished) return;
            _finished = false;
            _open.Changed -= OnChanged;
            Block(false);
        }

        private void Block(bool block)
        {
            if (_blocked == block) return;
            _blocked = block;
            if (block) _blockable.Block(this);
            else _blockable.Unblock(this);
        }
    }
}
