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
    /// <summary>A keeper's second job, when nobody waits for care: cut grown birches, clear dry ones, plant new ones in the free hollows.</summary>
    public sealed class GroveWork : WalkingJob, IAwakableComponent, IPersistentEntity
    {
        private enum Task { None, Cut, Clear, Plant }

        private static readonly ComponentKey SaveKey = new ComponentKey("LastFarewell.GroveWork");
        private static readonly PropertyKey<string> TaskKey = new PropertyKey<string>("Task");
        private static readonly PropertyKey<int> HollowKey = new PropertyKey<int>("Hollow");
        private static readonly PropertyKey<bool> AtWorkKey = new PropertyKey<bool>("AtWork");

        private Grove _grove;
        private Task _task;
        private Grove.Hollow _hollow;
        private bool _atWork;
        private Worker _worker;

        public void Awake() => _grove = GetComponent<Grove>();

        public override Decision Decide(BehaviorAgent agent)
        {
            var worker = agent.GetComponent<Worker>();
            if (_worker && _worker != worker)
            {
                if (IsAtIt<GroveWork>(_worker)) return Decision.ReleaseNow();
                Stop(); // the last keeper left in the middle
            }

            if (_atWork) return Finish();
            if (_task == Task.None && !Choose()) return Decision.ReleaseNow();
            _worker = worker;
            switch (WalkTo(agent, _hollow.Stand.position, out var decision))
            {
                case Walk.Going: return decision;
                case Walk.Impossible:
                    Stop();
                    return Decision.ReleaseNow();
            }

            _atWork = true;
            Animate(worker, _task == Task.Plant ? "Planting" : "Cutting");
            var hours = _task == Task.Cut ? _grove.Spec.CutHours : _grove.Spec.PlantHours;
            var wait = agent.GetComponent<WaitExecutor>();
            wait.LaunchForSpecifiedTime(hours / worker.WorkingSpeedMultiplier);
            return Decision.ReturnWhenFinished(wait);
        }

        public void Save(IEntitySaver entitySaver)
        {
            if (_task == Task.None) return;
            var saver = entitySaver.GetComponent(SaveKey);
            saver.Set(TaskKey, _task.ToString());
            saver.Set(HollowKey, _hollow.Number);
            saver.Set(AtWorkKey, _atWork);
        }

        public void Load(IEntityLoader entityLoader)
        {
            if (!entityLoader.TryGetComponent(SaveKey, out var loader)) return;
            var number = loader.Get(HollowKey);
            if (number < 1 || number > _grove.Hollows.Count || !System.Enum.TryParse(loader.Get(TaskKey), out _task)) return;
            _hollow = _grove.Hollows[number - 1];
            _atWork = loader.Get(AtWorkKey);
        }

        private bool Choose()
        {
            _task = Task.Cut;
            _hollow = _grove.NextToCut();
            if (_hollow == null)
            {
                _task = Task.Clear;
                _hollow = _grove.NextToClear();
            }

            if (_hollow == null)
            {
                _task = Task.Plant;
                _hollow = _grove.NextToPlant();
            }

            if (_hollow == null) _task = Task.None;
            NewWalk();
            return _task != Task.None;
        }

        /// <summary>The hollow may have been used in the meantime, so each task checks it once more.</summary>
        private Decision Finish()
        {
            var logs = 0;
            if (_task == Task.Cut && _grove.IsGrown(_hollow)) logs = _grove.Cut(_hollow);
            else if (_task == Task.Clear && Grove.HasTree(_hollow)) _grove.Clear(_hollow);
            else if (_task == Task.Plant && _hollow.Use == Grove.Use.Free && _hollow.KeptFor == 0) _grove.Plant(_hollow, Grove.Use.Birch);
            Debug.Log($"{ModStarter.Mark}grove: {_task} at hollow {_hollow.Number}, {logs} logs");
            Stop();
            return Decision.ReleaseNextTick();
        }

        private void Stop()
        {
            Animate(null, null);
            _task = Task.None;
            _hollow = null;
            _atWork = false;
            _worker = null;
        }
    }
}
