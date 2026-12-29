using System.Collections.Generic;
using HarmonyLib;
using BeaverKit;
using Timberborn.BaseComponentSystem;
using Timberborn.Beavers;
using Timberborn.Characters;
using Timberborn.EnterableSystem;
using Timberborn.GameDistricts;
using Timberborn.MortalSystem;
using Timberborn.SingletonSystem;
using Timberborn.TimeSystem;
using UnityEngine;

namespace LastFarewell
{
    /// <summary>The dead beavers that wait to be fetched. Filled by Beaver Kit's events, never by a search. Bots are left out.</summary>
    public sealed class BodyRegistry : ILoadableSingleton
    {
        private static readonly AccessTools.FieldRef<Mortal, string> DeathMessage =
            AccessTools.FieldRefAccess<Mortal, string>("_deathMessage");

        private const float StockHoursKept = 24;
        private const string Owner = "LastFarewell";
        private const float LyingInside = 1e6f; // added to the distance, so further than anyone outside

        private readonly IDayNightCycle _dayNightCycle;
        private readonly List<Mortal> _waiting = new List<Mortal>();
        private readonly Dictionary<Mortal, DistrictCenter> _districts = new Dictionary<Mortal, DistrictCenter>();
        private readonly Dictionary<Mortal, CareJob> _taken = new Dictionary<Mortal, CareJob>();
        private readonly Dictionary<Mortal, float> _retryDay = new Dictionary<Mortal, float>();

        public BodyRegistry(IDayNightCycle dayNightCycle)
        {
            _dayNightCycle = dayNightCycle;
        }

        public void Load()
        {
            Life.Died += OnDied;
            Life.BodyGone += OnBodyGone;
        }

        /// <summary>
        /// Bodies in a save are told too, each while the game sets it up. That can be before or after the building that holds it, so both orders work.
        /// </summary>
        private void OnDied(Death death)
        {
            if (!death.HasBody) return;
            var body = death.Beaver.GetComponent<Mortal>();
            if (!body) return;
            Add(body);
            // The dead are taken off their district's list, so it is noted here. Not saved: after loading, the way there decides.
            if (death.District && _waiting.Contains(body)) _districts[body] = death.District;
        }

        private void OnBodyGone(BaseComponent beaver)
        {
            var body = beaver.GetComponent<Mortal>();
            if (!body) return;
            Forget(body);
            _taken.Remove(body);
            _districts.Remove(body);
        }

        public bool AnyWaiting => _waiting.Count > 0;

        /// <summary>The stock timer runs for 23 to 25 hours from the death, so this can be off by an hour.</summary>
        public IEnumerable<Mortal> LeftAloneFor(float hours)
        {
            foreach (var body in _waiting)
            {
                if (body && body.Dead && Life.BodyHoursLeft(body) <= StockHoursKept - hours) yield return body;
            }
        }

        /// <summary>Those who lie outside come first: whoever died indoors, or among friends on the porch, is out of the way.</summary>
        public Mortal TakeNearest(Vector3 position, DistrictCenter district, CareJob taker)
        {
            Mortal nearest = null;
            var best = float.MaxValue;
            foreach (var body in _waiting)
            {
                if (!body || !body.Dead || _retryDay.TryGetValue(body, out var day) && _dayNightCycle.PartialDayNumber < day) continue;
                if (Life.BodyKeptBy(body) is { } holder && holder != Owner) continue; // another mod has plans for it
                if (_districts.TryGetValue(body, out var home) && home && home != district) continue;
                var distance = (body.Transform.position - position).sqrMagnitude;
                if (body.GetComponent<Enterer>().IsInside) distance += LyingInside;
                if (distance >= best) continue;
                best = distance;
                nearest = body;
            }

            if (nearest) Take(nearest, taker);
            return nearest;
        }

        /// <summary>Back on the list, for instance because nobody could reach it. Tried again an hour later.</summary>
        public void GiveBack(Mortal body, CareJob taker)
        {
            if (!body || !body.Dead || !IsTakenBy(body, taker)) return;
            _taken.Remove(body);
            Life.LetBodyGo(body, Owner);
            Add(body);
            _retryDay[body] = _dayNightCycle.DayNumberHoursFromNow(1);
        }

        /// <summary>From now on this building cares for the body, and nobody else looks for it. Also asked by a building loaded with a body.</summary>
        public void Take(Mortal body, CareJob taker)
        {
            Forget(body);
            _taken[body] = taker;
        }

        public bool IsTakenBy(Mortal body, CareJob taker) => _taken.TryGetValue(body, out var holder) && holder == taker;

        public bool IsTaken(Mortal body) => _taken.ContainsKey(body);

        /// <summary>The stock timer removes a body 23 to 25 hours after death. Set once per errand, so that it can't vanish on the way.</summary>
        public void KeepFor(Mortal body, float hours) => Life.KeepBody(body, Owner, hours);

        /// <summary>The stock game deletes the body on its next tick.</summary>
        public void LetGo(Mortal body) => Life.LetBodyGo(body, Owner, now: true);

        /// <summary>What the book will say.</summary>
        public Farewell Describe(Mortal body)
        {
            var character = body.GetComponent<Character>();
            return new Farewell(character.FirstName, character.Age, _dayNightCycle.DayNumber, 0, DeathMessage(body) ?? "");
        }

        private void Add(Mortal body)
        {
            if (body.GetComponent<Beaver>() && !_taken.ContainsKey(body) && !_waiting.Contains(body)) _waiting.Add(body);
        }

        private void Forget(Mortal body)
        {
            _waiting.Remove(body);
            _retryDay.Remove(body);
        }
    }
}
