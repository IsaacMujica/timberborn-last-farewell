using System;
using System.Collections.Generic;
using System.Globalization;
using Timberborn.Persistence;
using Timberborn.SingletonSystem;
using Timberborn.WorldPersistence;

namespace LastFarewell
{
    /// <summary>A name on the memorial: who, how old, and on which day.</summary>
    public readonly struct TownName : IEquatable<TownName>
    {
        private const char Separator = '\t';

        public TownName(string name, int age, int day)
        {
            Name = name;
            Age = age;
            Day = day;
        }

        public string Name { get; }
        public int Age { get; }
        public int Day { get; }

        public bool Equals(TownName other) => Name == other.Name && Age == other.Age && Day == other.Day;

        public override bool Equals(object other) => other is TownName name && Equals(name);

        public override int GetHashCode() => (Name, Age, Day).GetHashCode();

        public string ToText() => string.Join(Separator.ToString(), Number(Age), Number(Day), Name);

        public static bool TryRead(string text, out TownName name)
        {
            name = default;
            var parts = text.Split(new[] { Separator }, 3);
            if (parts.Length < 3 || !TryNumber(parts[0], out var age) || !TryNumber(parts[1], out var day)) return false;
            name = new TownName(parts[2], age, day);
            return true;
        }

        private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);

        private static bool TryNumber(string text, out int value) => int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
    }

    /// <summary>
    /// Everybody the town said farewell to, oldest first. The books of the groves and forges keep only their last names, and go when the building
    /// goes. This list keeps them all. The game drops it when the town is saved without the mod, so each memorial has a copy.
    /// </summary>
    public sealed class TownNames : ISaveableSingleton, ILoadableSingleton, IPostLoadableSingleton
    {
        private static readonly SingletonKey SaveKey = new SingletonKey("LastFarewell.TownNames");
        internal static readonly ListKey<string> NamesKey = new ListKey<string>("Names");

        private readonly ISingletonLoader _loader;
        private readonly OpenPlaces _open;
        private readonly List<TownName> _names = new List<TownName>();
        private readonly HashSet<TownName> _found = new HashSet<TownName>();
        private bool _known;

        public TownNames(ISingletonLoader loader, OpenPlaces open)
        {
            _loader = loader;
            _open = open;
        }

        public IReadOnlyList<TownName> All => _names;

        /// <summary>The game loads this before any building.</summary>
        public void Load()
        {
            if (!_loader.TryGetSingleton(SaveKey, out var saved)) return;
            _known = true;
            _names.AddRange(Read(saved.Get(NamesKey)));
        }

        /// <summary>A name that a building has saved. Only counts in a town that has no list of its own yet.</summary>
        internal void Find(TownName name)
        {
            if (!_known) _found.Add(name);
        }

        /// <summary>All buildings have loaded.</summary>
        public void PostLoad()
        {
            if (!_known)
            {
                _known = true;
                _names.AddRange(_found);
                _names.Sort((one, other) => one.Day.CompareTo(other.Day));
                _found.Clear();
            }

            _open.Tell();
        }

        internal void Write(Farewell farewell) => _names.Add(new TownName(farewell.Name, farewell.Age, farewell.Day));

        public void Save(ISingletonSaver singletonSaver) => singletonSaver.GetSingleton(SaveKey).Set(NamesKey, ToTexts());

        internal List<string> ToTexts() => _names.ConvertAll(name => name.ToText());

        internal static IEnumerable<TownName> Read(IEnumerable<string> texts)
        {
            foreach (var text in texts)
            {
                if (TownName.TryRead(text, out var name)) yield return name;
            }
        }
    }
}
