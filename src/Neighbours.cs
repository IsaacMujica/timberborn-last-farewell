using System.Collections.Generic;
using System.Linq;
using BeaverKit;
using Timberborn.BaseComponentSystem;
using Timberborn.BehaviorSystem;
using Timberborn.Beavers;
using Timberborn.CharacterModelSystem;
using Timberborn.GameDistricts;
using Timberborn.SingletonSystem;
using Timberborn.WalkingSystem;
using UnityEngine;

namespace LastFarewell
{
    /// <summary>
    /// Folktails: up to four beavers who would only wander about come to a burial and stand around the hollow until it is over. Nobody leaves work,
    /// food or sleep for it.
    /// </summary>
    public sealed class Neighbours : ILoadableSingleton
    {
        private const int Most = 4;
        private const int MaxTries = 4;
        private const float MaxDistance = 30;
        private const float Reached = .4f;
        private const float HoursStanding = .1f;

        private readonly OpenPlaces _open;
        private readonly Dictionary<BaseComponent, Guest> _guests = new Dictionary<BaseComponent, Guest>();

        public Neighbours(OpenPlaces open) => _open = open;

        public void Load() => Habits.Add("LastFarewell.Burial", Habits.FreeTime, _ => _guests.Count > 0 || FarewellSettings.Gathering && AnyBurial, Join);

        private bool AnyBurial
        {
            get
            {
                foreach (var place in _open.Jobs)
                {
                    if (place.IsBurying) return true;
                }

                return false;
            }
        }

        private Decision Join(BehaviorAgent agent)
        {
            var decision = Decision.ReleaseNow();
            TryJoin(agent.GetComponent<Beaver>(), ref decision);
            return decision;
        }

        /// <summary>Asked each time a beaver is about to wander, so it stops at once when there is no burial.</summary>
        private bool TryJoin(BaseComponent beaver, ref Decision decision)
        {
            if (!beaver) return false; // a bot
            if (_guests.Count > 0) SendHome();
            if (!_guests.TryGetValue(beaver, out var guest))
            {
                if (!FarewellSettings.Gathering) return false;
                guest = Invite(beaver);
                if (guest == null) return false;
                _guests.Add(beaver, guest);
            }

            var spots = guest.Grove.PlacesAround(guest.Place, Most);
            if (guest.Spot >= spots.Count || guest.Tries > MaxTries) return false; // stays on the list, so that they aren't invited again
            var spot = spots[guest.Spot];
            if (Vector3.Distance(beaver.Transform.position, spot) > Reached)
            {
                guest.Tries++;
                var walk = beaver.GetComponent<WalkToPositionExecutor>();
                switch (walk.Launch(spot))
                {
                    case ExecutorStatus.Running:
                        decision = Decision.ReleaseWhenFinished(walk);
                        return true;
                    case ExecutorStatus.Failure:
                        guest.Tries = MaxTries + 1;
                        return false;
                }
            }

            guest.Tries = 0;
            var towards = guest.Grove.BurialPlace(guest.Place) - beaver.Transform.position;
            towards.y = 0;
            if (towards.sqrMagnitude > .01f) beaver.GetComponent<CharacterModel>().Rotation = Quaternion.LookRotation(towards);
            var wait = beaver.GetComponent<WaitExecutor>();
            wait.LaunchForSpecifiedTime(HoursStanding);
            decision = Decision.ReleaseWhenFinished(wait);
            return true;
        }

        private Guest Invite(BaseComponent beaver)
        {
            var district = beaver.GetComponent<Citizen>().AssignedDistrict;
            foreach (var place in _open.Jobs)
            {
                if (!place.IsBurying || place.District != district) continue;
                var grove = place.GetComponent<Grove>();
                if (!grove || (place.Transform.position - beaver.Transform.position).sqrMagnitude > MaxDistance * MaxDistance) continue;
                var spots = grove.PlacesAround(place, Most).Count;
                for (var spot = 0; spot < spots; spot++)
                {
                    if (_guests.Values.All(other => other.Place != place || other.Spot != spot)) return new Guest(place, grove, spot);
                }
            }

            return null;
        }

        private void SendHome()
        {
            var gone = _guests.Where(pair => !pair.Key || !pair.Value.Place || !pair.Value.Place.IsBurying || pair.Value.Place.Errand != pair.Value.Errand)
                .Select(pair => pair.Key).ToList();
            foreach (var beaver in gone) _guests.Remove(beaver);
        }

        private sealed class Guest
        {
            public Guest(CareJob place, Grove grove, int spot)
            {
                Place = place;
                Grove = grove;
                Spot = spot;
                Errand = place.Errand;
            }

            public CareJob Place { get; }
            public Grove Grove { get; }
            public int Spot { get; }
            public int Errand { get; }
            public int Tries { get; set; }
        }
    }
}
