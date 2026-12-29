using System;
using System.Collections.Generic;
using System.Linq;
using Timberborn.SingletonSystem;

namespace LastFarewell
{
    /// <summary>The finished groves, forges and their helpers, so that nobody has to search for them.</summary>
    public sealed class OpenPlaces : ILoadableSingleton, IUnloadableSingleton
    {
        private readonly List<BodyCare> _places = new List<BodyCare>();
        private readonly List<CareJob> _jobs = new List<CareJob>();

        /// <summary>A place opened or closed, a name was written, or a switch was changed.</summary>
        public event EventHandler Changed;

        internal static OpenPlaces Current { get; private set; }

        public IReadOnlyList<BodyCare> All => _places;

        /// <summary>One for each sled or cart.</summary>
        public IReadOnlyList<CareJob> Jobs => _jobs;

        public void Load() => Current = this;

        public void Unload() => Current = null;

        public void Add(CareJob job)
        {
            if (_jobs.Contains(job)) return;
            _jobs.Add(job);
            if (!(job is BodyCare place)) return;
            _places.Add(place);
            Tell();
        }

        public void Remove(CareJob job)
        {
            _jobs.Remove(job);
            if (job is BodyCare place && _places.Remove(place)) Tell();
        }

        public void Tell() => Changed?.Invoke(this, EventArgs.Empty);

        /// <summary>The last names of all forges, newest first.</summary>
        public IEnumerable<Farewell> ForgeNames() =>
            _places.Where(place => place.GetComponent<Forge>()).SelectMany(place => place.GetComponent<FarewellBook>().Names).OrderByDescending(name => name.Day);
    }
}
