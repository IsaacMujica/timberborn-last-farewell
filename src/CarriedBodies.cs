using System.Collections.Generic;
using Timberborn.SingletonSystem;

namespace LastFarewell
{
    /// <summary>Moves the sleds that are out, once per frame. Does nothing when no sled is out.</summary>
    public sealed class CarriedBodies : ILateUpdatableSingleton
    {
        private readonly List<CareJob> _out = new List<CareJob>();

        public void Add(CareJob care)
        {
            if (!_out.Contains(care)) _out.Add(care);
        }

        public void Remove(CareJob care) => _out.Remove(care);

        public void LateUpdateSingleton()
        {
            for (var i = _out.Count - 1; i >= 0; i--) _out[i].MoveSled();
        }
    }
}
