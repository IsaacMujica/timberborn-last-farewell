using System;
using Timberborn.BaseComponentSystem;
using Timberborn.BehaviorSystem;
using Timberborn.EntitySystem;
using Timberborn.Persistence;
using Timberborn.TimeSystem;
using Timberborn.WalkingSystem;
using Timberborn.WorkSystem;
using Timberborn.WorldPersistence;
using UnityEngine;

namespace LastFarewell
{
    /// <summary>
    /// The digger's third job, after the dead and the birches: dig the free hollows of the district's groves ahead of time, then dirt for the colony.
    /// Every grove has this job, but it does nothing without a <see cref="LastFarewellDiggerSpec"/>.
    /// </summary>
    public sealed class DiggerWork : WalkingJob, IAwakableComponent, IPersistentEntity
    {
        private const float DirtStep = 1; // hours; between two steps the digger is free for a body

        private static readonly ComponentKey SaveKey = new ComponentKey("LastFarewell.DiggerWork");
        private static readonly PropertyKey<float> DirtHoursKey = new PropertyKey<float>("DirtHours");
        private static readonly PropertyKey<bool> DiggingDirtKey = new PropertyKey<bool>("DiggingDirt");

        private readonly OpenPlaces _open;
        private LastFarewellDiggerSpec _spec;
        private Grove _own;
        private Transform _pit;

        private Worker _worker;
        private Grove _grove; // where a hollow is dug; none while digging dirt
        private Grove.Hollow _hollow;
        private bool _busy;
        private bool _atWork;
        private float _dirtHours;

        public DiggerWork(OpenPlaces open) => _open = open;

        public bool Digs => _spec != null;

        /// <summary>How much of the next dirt is done, from 0 to 1.</summary>
        public float DirtDone => Mathf.Clamp01(_dirtHours / _spec.HoursPerDirt);

        public void Awake()
        {
            _spec = GetComponent<LastFarewellDiggerSpec>();
            _own = GetComponent<Grove>();
            if (Digs) _pit = Child("#Pit");
        }

        public override Decision Decide(BehaviorAgent agent)
        {
            if (!Digs) return Decision.ReleaseNow();
            var worker = agent.GetComponent<Worker>();
            if (_worker && _worker != worker)
            {
                if (IsAtIt<DiggerWork>(_worker)) return Decision.ReleaseNow();
                Stop(); // the last digger left in the middle
            }

            if (_busy && _hollow != null && (!_grove || !_grove.Enabled)) Stop(); // that grove was taken down
            if (_atWork) return Finish(worker);
            if (!_busy && !Choose()) return Decision.ReleaseNow();
            _worker = worker;
            switch (WalkTo(agent, _hollow != null ? _hollow.Stand.position : _pit.position, out var decision))
            {
                case Walk.Going: return decision;
                case Walk.Impossible:
                    Stop();
                    return Decision.ReleaseNow();
            }

            _atWork = true;
            Animate(worker, "Planting"); // the stock digging movement
            var wait = agent.GetComponent<WaitExecutor>();
            wait.LaunchForSpecifiedTime(_hollow != null ? _spec.HoursPerHollow / worker.WorkingSpeedMultiplier : DirtStep);
            return Decision.ReturnWhenFinished(wait);
        }

        public void Save(IEntitySaver entitySaver)
        {
            if (!Digs || _dirtHours <= 0 && !_atWork) return;
            var saver = entitySaver.GetComponent(SaveKey);
            saver.Set(DirtHoursKey, _dirtHours);
            // A hollow that is being dug isn't kept: at most half an hour is lost.
            saver.Set(DiggingDirtKey, _atWork && _hollow == null);
        }

        public void Load(IEntityLoader entityLoader)
        {
            if (!Digs || !entityLoader.TryGetComponent(SaveKey, out var loader)) return;
            _dirtHours = loader.Get(DirtHoursKey);
            _busy = _atWork = loader.Get(DiggingDirtKey);
        }

        private bool Choose()
        {
            _hollow = null;
            _grove = null;
            foreach (var place in _open.All)
            {
                var grove = place.GetComponent<Grove>();
                if (!grove || place.GetComponent<DiggerWork>().Digs || place.District != GetComponent<BodyCare>().District) continue;
                _hollow = grove.NextToDig();
                if (_hollow == null) continue;
                _grove = grove;
                break;
            }

            _busy = _hollow != null || _own.HasRoomForDirt;
            NewWalk();
            return _busy;
        }

        /// <summary>The hollow may have been used in the meantime, and the stock may have been filled.</summary>
        private Decision Finish(Worker worker)
        {
            if (_hollow != null)
            {
                if (_hollow.Use == Grove.Use.Free) _grove.Dig(_hollow);
                Debug.Log($"{ModStarter.Mark}digger: hollow {_hollow.Number} dug ahead");
            }
            else
            {
                _dirtHours = Math.Min(_dirtHours + DirtStep * worker.WorkingSpeedMultiplier, _spec.HoursPerDirt * 2);
                while (_dirtHours >= _spec.HoursPerDirt - .001f && _own.HasRoomForDirt)
                {
                    _dirtHours -= _spec.HoursPerDirt;
                    _own.StoreDirt();
                    Debug.Log(ModStarter.Mark + "digger: 1 dirt");
                }
            }

            Stop();
            return Decision.ReleaseNextTick();
        }

        private void Stop()
        {
            Animate(null, null);
            _worker = null;
            _grove = null;
            _hollow = null;
            _busy = false;
            _atWork = false;
        }
    }
}
