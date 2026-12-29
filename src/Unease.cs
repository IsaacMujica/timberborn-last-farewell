using Timberborn.Beavers;
using Timberborn.Effects;
using Timberborn.EntitySystem;
using Timberborn.MortalSystem;
using Timberborn.NeedSystem;
using Timberborn.TickSystem;
using Timberborn.TimeSystem;

namespace LastFarewell
{
    /// <summary>Optional and off by default: a body that nobody came for upsets the beavers near it. Looked at once an hour.</summary>
    public sealed class Unease : ITickableSingleton
    {
        private const string Need = "LF_Unease";
        private const float Points = -.5f;
        private const float HoursBefore = 4;
        private const float Radius = 5;

        private readonly BodyRegistry _registry;
        private readonly EntityComponentRegistry _entities;
        private readonly IDayNightCycle _dayNightCycle;
        private int _lastHour = -1;

        public Unease(BodyRegistry registry, EntityComponentRegistry entities, IDayNightCycle dayNightCycle)
        {
            _registry = registry;
            _entities = entities;
            _dayNightCycle = dayNightCycle;
        }

        public void Tick()
        {
            if (!FarewellSettings.BodiesUpset || !_registry.AnyWaiting) return;
            var hour = (int)_dayNightCycle.HoursPassedToday;
            if (hour == _lastHour) return;
            _lastHour = hour;
            foreach (var body in _registry.LeftAloneFor(HoursBefore)) Upset(body);
        }

        private void Upset(Mortal body)
        {
            foreach (var needs in _entities.GetEnabled<NeedManager>())
            {
                if ((needs.Transform.position - body.Transform.position).sqrMagnitude > Radius * Radius) continue;
                if (!needs.GetComponent<Beaver>() || needs.GetComponent<Mortal>().Dead || !needs.HasNeed(Need)) continue;
                needs.ApplyEffect(new InstantEffect(Need, Points, 1));
            }
        }
    }
}
