using Timberborn.BaseComponentSystem;
using Timberborn.BehaviorSystem;
using Timberborn.MortalSystem;
using UnityEngine;

namespace LastFarewell
{
    /// <summary>What a building does with a body. The errand itself is the same for both factions. A building with two sleds is asked by two jobs.</summary>
    public abstract class RestingPlace : BaseComponent
    {
        /// <summary>Everything a farewell needs is here: a free place, goods, power.</summary>
        public abstract bool IsReadyFor(CareJob job);

        /// <summary>Old beavers may come here on their last morning.</summary>
        public abstract bool EldersWalkHere { get; }

        /// <summary>Where the worker brings the body, or null for the entrance.</summary>
        public abstract Vector3? DestinationOf(CareJob job);

        /// <summary>Someone will be brought here, so a place is kept for them.</summary>
        public virtual void Expect(CareJob job)
        {
        }

        /// <summary>The body has arrived.</summary>
        public abstract void Receive(CareJob job, Mortal body);

        /// <summary>The care begins for someone who was left here by a second cart. There is no body to show any more.</summary>
        public virtual void ReceiveBrought()
        {
        }

        /// <summary>
        /// The next step of the care. False when it can't go on right now; the worker is then free for something else.
        /// <paramref name="working"/> tells whether the step is care or only the way to it.
        /// </summary>
        public abstract bool TryCare(BehaviorAgent agent, float hours, out Decision decision, out bool working);

        /// <summary>Hours of care in an hour of work: 1, or less with little power.</summary>
        public abstract float Pace { get; }

        /// <summary>1, or less when part of the work was done before. Asked once the body is here.</summary>
        public virtual float CareShare(CareJob job) => 1;

        /// <summary>The care is over. Returns where the beaver rests, for the book.</summary>
        public abstract int LayToRest(CareJob job, string name);

        /// <summary>The errand ended before the care was over.</summary>
        public abstract void Cancel(CareJob job);
    }
}
