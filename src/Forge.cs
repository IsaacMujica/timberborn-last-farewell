using System.Collections.Generic;
using System.Linq;
using Timberborn.BaseComponentSystem;
using Timberborn.BehaviorSystem;
using Timberborn.BlockSystem;
using Timberborn.BlockingSystem;
using Timberborn.CharacterModelSystem;
using Timberborn.EnterableSystem;
using Timberborn.EntitySystem;
using Timberborn.Goods;
using Timberborn.MechanicalSystem;
using Timberborn.MortalSystem;
using Timberborn.Persistence;
using Timberborn.SoundSystem;
using Timberborn.WalkingSystem;
using Timberborn.WorkSystem;
using Timberborn.Workshops;
using Timberborn.WorldPersistence;
using UnityEngine;

namespace LastFarewell
{
    /// <summary>
    /// The Farewell Forge is a stock workshop that melts scrap metal. For a farewell it takes logs and scrap metal from the same stock, burns for an
    /// hour of powered work, and hangs a plate with the name on its wall.
    /// </summary>
    public sealed class Forge : RestingPlace, IAwakableComponent, IFinishedStateListener, IPersistentEntity
    {
        private static readonly ComponentKey SaveKey = new ComponentKey("LastFarewell.Forge");
        private static readonly PropertyKey<bool> BurningKey = new PropertyKey<bool>("Burning");

        private readonly List<GameObject> _plates = new List<GameObject>();
        private const int BellPriority = 30;

        private readonly BodyRegistry _registry;
        private readonly ISoundSystem _sounds;
        private LastFarewellForgeSpec _spec;
        private Manufactory _workshop;
        private MechanicalBuilding _power;
        private BlockableObject _blockable;
        private bool _burning;

        public Forge(BodyRegistry registry, ISoundSystem sounds)
        {
            _registry = registry;
            _sounds = sounds;
        }

        public override bool IsReadyFor(CareJob job) => HasLogs && HasScrapMetal && HasPower;

        public bool HasLogs => Has(_spec.Logs, "Log");

        public bool HasScrapMetal => Has(_spec.ScrapMetal, "ScrapMetal");

        public bool HasPower => _power.ActiveAndPowered && _blockable.IsUnblocked;

        public LastFarewellForgeSpec Spec => _spec;

        public override bool EldersWalkHere => false;

        public override Vector3? DestinationOf(CareJob job) => null;

        public override float Pace => HasPower ? Mathf.Clamp01(_power.Efficiency) : 0;

        public void Awake()
        {
            _spec = GetComponent<LastFarewellForgeSpec>();
            _workshop = GetComponent<Manufactory>();
            _power = GetComponent<MechanicalBuilding>();
            _blockable = GetComponent<BlockableObject>();
            var children = GameObject.GetComponentsInChildren<Transform>(true);
            for (var number = 1; ; number++)
            {
                var plate = children.FirstOrDefault(child => child.name == "#Plate" + number);
                if (!plate) break;
                _plates.Add(plate.gameObject);
            }

            ShowPlates();
        }

        public void OnEnterFinishedState() => ShowPlates();

        public void OnExitFinishedState()
        {
        }

        public override void Receive(CareJob job, Mortal body)
        {
            body.GetComponent<CharacterModel>().Hide();
            if (_burning) return; // loaded in the same moment
            ReceiveBrought();
            _registry.LetGo(body);
        }

        public override void ReceiveBrought()
        {
            _burning = true;
            Take(_spec.Logs, "Log");
            Take(_spec.ScrapMetal, "ScrapMetal");
            if (FarewellSettings.Gathering && !string.IsNullOrEmpty(_spec.Bell)) _sounds.PlaySound3D(GameObject, _spec.Bell, BellPriority);
        }

        /// <summary>Whether one more could be cared for after so many others.</summary>
        public bool HasGoodsAfter(int others) => Has(_spec.Logs * (others + 1), "Log") && Has(_spec.ScrapMetal * (others + 1), "ScrapMetal");

        /// <summary>As the stock workshop does it: walk in, work a while. The game shows the smoke and uses the power by itself.</summary>
        public override bool TryCare(BehaviorAgent agent, float hours, out Decision decision, out bool working)
        {
            decision = default;
            working = false;
            if (!HasPower || agent.GetComponent<Worker>().Workplace != GetComponent<Workplace>()) return false;
            var walk = agent.GetComponent<WalkInsideExecutor>();
            switch (walk.Launch(GetComponent<Enterable>()))
            {
                case ExecutorStatus.Running:
                    decision = Decision.ReturnWhenFinished(walk);
                    return true;
                case ExecutorStatus.Failure:
                    return false;
            }

            var work = agent.GetComponent<WorkExecutor>();
            work.Launch(hours);
            decision = Decision.ReturnWhenFinished(work);
            working = true;
            return true;
        }

        public override int LayToRest(CareJob job, string name)
        {
            _burning = false;
            // The book is written right after this, so the new plate is counted already.
            ShowPlates(1);
            return 0;
        }

        public override void Cancel(CareJob job) => _burning = false;

        public void Save(IEntitySaver entitySaver)
        {
            if (_burning) entitySaver.GetComponent(SaveKey).Set(BurningKey, true);
        }

        public void Load(IEntityLoader entityLoader) => _burning = entityLoader.TryGetComponent(SaveKey, out var loader) && loader.Get(BurningKey);

        private void ShowPlates(int more = 0)
        {
            var count = GetComponent<FarewellBook>().Count + more;
            for (var k = 0; k < _plates.Count; k++) _plates[k].SetActive(k < count);
        }

        private bool Has(int amount, string good) => _workshop.Inventory.HasUnreservedStock(new GoodAmount(good, amount));

        /// <summary>The goods were here when the porter left. If some are gone since, the farewell still takes place.</summary>
        private void Take(int amount, string good)
        {
            amount = Mathf.Min(amount, _workshop.Inventory.UnreservedAmountInStock(good));
            if (amount > 0) _workshop.Inventory.TakeConsumed(new GoodAmount(good, amount));
        }
    }
}
