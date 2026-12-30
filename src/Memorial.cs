using System;
using System.Collections.Generic;
using System.Linq;
using Timberborn.BaseComponentSystem;
using Timberborn.BlockingSystem;
using Timberborn.BlockSystem;
using Timberborn.EntitySystem;
using Timberborn.GameDistricts;
using Timberborn.Illumination;
using Timberborn.MechanicalSystem;
using Timberborn.Persistence;
using Timberborn.WorldPersistence;
using UnityEngine;

namespace LastFarewell
{
    /// <summary>
    /// The memorial of the town, one per district. It has every name, and grows a ring with each step of names. The stock ranged effect gives the
    /// well-being, and it is the same with one name and with a thousand: nobody should gain from a death.
    /// </summary>
    public sealed class Memorial : BaseComponent, IAwakableComponent, IFinishedStateListener, IDeletableEntity, IPersistentEntity
    {
        private static readonly ComponentKey SaveKey = new ComponentKey("LastFarewell.Memorial");
        private static readonly PropertyKey<int> NumberKey = new PropertyKey<int>("Number");

        private readonly TownNames _names;
        private readonly Memorials _memorials;
        private readonly OpenPlaces _open;
        private readonly List<GameObject> _rings = new List<GameObject>();
        private BlockableObject _blockable;
        private DistrictBuilding _district;
        private IlluminatorToggle _light;
        private bool _blocked;

        public Memorial(TownNames names, Memorials memorials, OpenPlaces open)
        {
            _names = names;
            _memorials = memorials;
            _open = open;
        }

        public LastFarewellMemorialSpec Spec { get; private set; }

        public bool Finished { get; private set; }

        /// <summary>In the order in which they were finished, from 1. 0: not finished yet.</summary>
        public int Number { get; private set; }

        public DistrictCenter District => _district.District;

        /// <summary>Another one in the district was here first.</summary>
        public bool IsSecond => _memorials.FirstOf(District) != this;

        public int Rings => Spec.RingsAt.Count(names => _names.All.Count >= names);

        /// <summary>The number of names that brings the next ring, or 0 when all are there.</summary>
        public int NextRing => Spec.RingsAt.FirstOrDefault(names => _names.All.Count < names);

        public void Awake()
        {
            Spec = GetComponent<LastFarewellMemorialSpec>();
            _blockable = GetComponent<BlockableObject>();
            _district = GetComponent<DistrictBuilding>();
            _light = GetComponent<Illuminator>().CreateToggle();
            var children = GameObject.GetComponentsInChildren<Transform>(true).ToLookup(child => child.name);
            for (var number = 1; children.Contains("#Ring" + number); number++)
            {
                _rings.Add(children["#Ring" + number].First().gameObject);
                _rings[number - 1].SetActive(false);
            }
        }

        public void OnEnterFinishedState()
        {
            if (Finished) return;
            Finished = true;
            if (Number == 0) Number = _memorials.NextNumber;
            _memorials.Add(this);
            _district.ReassignedDistrict += OnChanged;
            _open.Changed += OnChanged;
            _light.TurnOn();
            _open.Tell();
        }

        public void OnExitFinishedState() => Close();

        public void DeleteEntity() => Close();

        public void Save(IEntitySaver entitySaver)
        {
            if (Number == 0) return;
            var saver = entitySaver.GetComponent(SaveKey);
            saver.Set(NumberKey, Number);
            saver.Set(TownNames.NamesKey, _names.ToTexts());
        }

        public void Load(IEntityLoader entityLoader)
        {
            if (!entityLoader.TryGetComponent(SaveKey, out var loader)) return;
            Number = loader.Get(NumberKey);
            foreach (var name in TownNames.Read(loader.Get(TownNames.NamesKey))) _names.Find(name);
        }

        private void OnChanged(object sender, EventArgs e)
        {
            // With a new district the first one of the old district may be another one now.
            if (sender is DistrictBuilding) _open.Tell();
            else Refresh();
        }

        private void Refresh()
        {
            var rings = Rings;
            for (var k = 0; k < _rings.Count; k++) _rings[k].SetActive(k < rings);
            Block(!District || IsSecond || !FarewellSettings.Remembering);
        }

        private void Close()
        {
            if (!Finished) return;
            Finished = false;
            _memorials.Remove(this);
            _district.ReassignedDistrict -= OnChanged;
            _open.Changed -= OnChanged;
            _light.TurnOff();
            Block(false);
            _open.Tell();
        }

        private void Block(bool block)
        {
            if (_blocked == block) return;
            _blocked = block;
            if (block) _blockable.Block(this);
            else _blockable.Unblock(this);
        }
    }

    /// <summary>The finished memorials.</summary>
    public sealed class Memorials
    {
        private readonly List<Memorial> _all = new List<Memorial>();

        internal int NextNumber => _all.Count == 0 ? 1 : _all.Max(memorial => memorial.Number) + 1;

        internal void Add(Memorial memorial) => _all.Add(memorial);

        internal void Remove(Memorial memorial) => _all.Remove(memorial);

        /// <summary>The one that counts in the district.</summary>
        internal Memorial FirstOf(DistrictCenter district)
        {
            Memorial first = null;
            foreach (var memorial in _all)
            {
                if (memorial.District == district && (first == null || memorial.Number < first.Number)) first = memorial;
            }

            return first;
        }
    }

    /// <summary>Iron Teeth: the drum with the names turns while there is power.</summary>
    public sealed class DrumTurner : BaseComponent, IAwakableComponent, IUpdatableComponent
    {
        private MechanicalBuilding _power;
        private BlockableObject _blockable;
        private Transform _drum;
        private float _speed;

        public void Awake()
        {
            _power = GetComponent<MechanicalBuilding>();
            _blockable = GetComponent<BlockableObject>();
            _speed = GetComponent<LastFarewellMemorialSpec>().TurnSpeed;
            _drum = GameObject.GetComponentsInChildren<Transform>(true).FirstOrDefault(child => child.name == "#Drum");
        }

        public void Update()
        {
            if (_drum && _power && _power.Enabled && _blockable.IsUnblocked && _power.ActiveAndPowered)
                _drum.Rotate(0, _speed * _power.Efficiency * Time.deltaTime, 0, Space.Self);
        }
    }
}
