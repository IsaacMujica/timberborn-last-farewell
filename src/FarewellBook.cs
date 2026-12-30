using System;
using System.Collections.Generic;
using System.Globalization;
using Timberborn.BaseComponentSystem;
using Timberborn.EntitySystem;
using Timberborn.Persistence;
using Timberborn.WorldPersistence;

namespace LastFarewell
{
    /// <summary>One name in the book. The message is the game's own sentence about the death, so it names the cause.</summary>
    public readonly struct Farewell
    {
        private const char Separator = '\t';

        public Farewell(string name, int age, int day, int place, string message)
        {
            Name = name;
            Age = age;
            Day = day;
            Place = place;
            Message = message;
        }

        public string Name { get; }
        public int Age { get; }
        public int Day { get; }

        /// <summary>The hollow, from 1, or 0 when there is none.</summary>
        public int Place { get; }

        public string Message { get; }

        public Farewell RestingAt(int day, int place) => new Farewell(Name, Age, day, place, Message);

        /// <summary>
        /// The same death, written down twice at most two days apart. The sentence has the name and the cause. The age goes on by the day.
        /// </summary>
        public bool IsSameBeaver(Farewell other) =>
            Name == other.Name && Message == other.Message && Math.Abs(Day - other.Day) <= 2 && Math.Abs(Age - other.Age) <= 2;

        public string ToText() => string.Join(Separator.ToString(), Name.Replace(Separator, ' '), Number(Age), Number(Day), Number(Place), Message);

        public static bool TryRead(string text, out Farewell farewell)
        {
            farewell = default;
            var parts = text.Split(new[] { Separator }, 5);
            if (parts.Length < 5 || !TryNumber(parts[1], out var age) || !TryNumber(parts[2], out var day) || !TryNumber(parts[3], out var place))
                return false;
            farewell = new Farewell(parts[0], age, day, place, parts[4]);
            return true;
        }

        private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);

        private static bool TryNumber(string text, out int value) => int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
    }

    /// <summary>The names of those who were cared for here, newest first. Saved with the building.</summary>
    public sealed class FarewellBook : BaseComponent, IPersistentEntity
    {
        private const int NamesKept = 50;

        private static readonly ComponentKey SaveKey = new ComponentKey("LastFarewell.Book");
        private static readonly ListKey<string> NamesKey = new ListKey<string>("Names");
        private static readonly PropertyKey<int> CountKey = new PropertyKey<int>("Count");

        private readonly OpenPlaces _open;
        private readonly TownNames _town;
        private readonly List<Farewell> _names = new List<Farewell>();

        public FarewellBook(OpenPlaces open, TownNames town)
        {
            _open = open;
            _town = town;
        }

        public IReadOnlyList<Farewell> Names => _names;

        /// <summary>All farewells here, also those whose names are no longer in the book.</summary>
        public int Count { get; private set; }

        public bool Has(Farewell who) => _names.Exists(who.IsSameBeaver);

        public void Write(Farewell farewell)
        {
            Count++;
            _names.Insert(0, farewell);
            if (_names.Count > NamesKept) _names.RemoveAt(NamesKept);
            _town.Write(farewell);
            _open.Tell();
        }

        public void Save(IEntitySaver entitySaver)
        {
            if (Count == 0) return;
            var saver = entitySaver.GetComponent(SaveKey);
            saver.Set(CountKey, Count);
            var texts = new List<string>();
            foreach (var name in _names) texts.Add(name.ToText());
            saver.Set(NamesKey, texts);
        }

        public void Load(IEntityLoader entityLoader)
        {
            if (!entityLoader.TryGetComponent(SaveKey, out var loader)) return;
            Count = loader.Get(CountKey);
            // Before 0.4.0.1 a save in the middle of a farewell could bring a second one for the same beaver. Only the first one, further down, counts.
            foreach (var text in loader.Get(NamesKey))
            {
                if (!Farewell.TryRead(text, out var farewell)) continue;
                Count -= _names.RemoveAll(farewell.IsSameBeaver);
                _names.Add(farewell);
            }

            foreach (var name in _names) _town.Find(new TownName(name.Name, name.Age, name.Day));
        }
    }
}
