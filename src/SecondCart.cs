using System.Collections.Generic;
using Timberborn.BaseComponentSystem;
using Timberborn.BehaviorSystem;
using Timberborn.CharacterModelSystem;
using Timberborn.GameDistricts;
using Timberborn.MortalSystem;
using Timberborn.WorkSystem;
using Timberborn.Workshops;
using UnityEngine;

namespace LastFarewell
{
    /// <summary>
    /// The Pit Drill's driller also fetches the dead and leaves them at a forge of the district, where the porter takes over. The drill itself is a
    /// stock workshop that makes dirt.
    /// </summary>
    public sealed class SecondCart : RestingPlace, IAwakableComponent
    {
        private const int MostBrought = 2;

        private readonly OpenPlaces _open;
        private BodyCare _own;

        public SecondCart(OpenPlaces open) => _open = open;

        /// <summary>A body is only fetched when a forge has a worker, power and goods for it.</summary>
        public bool IsReady => NearestForge(true) != null;

        public override bool IsReadyFor(CareJob job) => IsReady;

        public override bool EldersWalkHere => false;

        /// <summary>With the body on the cart any forge will do, even if it ran out of something in the meantime.</summary>
        public override Vector3? DestinationOf(CareJob job) => (NearestForge(true) ?? NearestForge(false))?.Access;

        public override float Pace => 0;

        public void Awake() => _own = GetComponent<BodyCare>();

        public void HandOver(Farewell who) => (NearestForge(true) ?? NearestForge(false)).Bring(who);

        public override void Receive(CareJob job, Mortal body) => body.GetComponent<CharacterModel>().Hide();

        public override bool TryCare(BehaviorAgent agent, float hours, out Decision decision, out bool working)
        {
            decision = default;
            working = false;
            return false;
        }

        public override int LayToRest(CareJob job, string name) => 0;

        public override void Cancel(CareJob job)
        {
        }

        private BodyCare NearestForge(bool ready)
        {
            BodyCare nearest = null;
            var best = float.MaxValue;
            foreach (var place in _open.All)
            {
                var forge = place.GetComponent<Forge>();
                if (!forge || place.District != _own.District || !place.Access.HasValue || ready && !CanTakeOneMore(place, forge)) continue;
                var distance = (place.Transform.position - Transform.position).sqrMagnitude;
                if (distance >= best) continue;
                best = distance;
                nearest = place;
            }

            return nearest;
        }

        private static bool CanTakeOneMore(BodyCare place, Forge forge) =>
            place.NumberBrought < MostBrought && forge.HasPower && forge.HasGoodsAfter(place.NumberBrought) && place.GetComponent<Workplace>().NumberOfAssignedWorkers > 0;
    }

    /// <summary>Turns the drill while its worker is at work.</summary>
    public sealed class DrillTurner : BaseComponent, IAwakableComponent, IUpdatableComponent
    {
        private Workshop _workshop;
        private Transform _drill;
        private float _speed;

        public void Awake()
        {
            _workshop = GetComponent<Workshop>();
            _speed = GetComponent<LastFarewellSecondCartSpec>().TurnSpeed;
            foreach (var child in GameObject.GetComponentsInChildren<Transform>(true))
            {
                if (child.name == "#Drill") _drill = child;
            }
        }

        public void Update()
        {
            if (_workshop.CurrentlyWorking) _drill.Rotate(0, _speed * Time.deltaTime, 0, Space.Self);
        }
    }
}
