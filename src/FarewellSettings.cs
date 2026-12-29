namespace LastFarewell
{
    /// <summary>Set by the settings page, which only exists when eMka's Mod Settings is installed.</summary>
    public static class FarewellSettings
    {
        public static bool EldersWalkToTheGrove { get; private set; } = true;

        public static bool EldersRetire { get; private set; } = true;

        public static bool OldStories { get; private set; } = true;

        /// <summary>Only matters with Beaver Library.</summary>
        public static bool EldersTeach { get; private set; } = true;

        /// <summary>Visits to the grove and the Name Posts give the Farewell need.</summary>
        public static bool Remembering { get; private set; } = true;

        /// <summary>Neighbours at a burial, and the forge's bell.</summary>
        public static bool Gathering { get; private set; } = true;

        public static bool BodiesUpset { get; private set; }

        public static void Set(bool eldersWalkToTheGrove, bool eldersRetire, bool oldStories, bool eldersTeach, bool remembering, bool gathering, bool bodiesUpset)
        {
            EldersWalkToTheGrove = eldersWalkToTheGrove;
            EldersRetire = eldersRetire;
            OldStories = oldStories;
            EldersTeach = eldersTeach;
            Remembering = remembering;
            Gathering = gathering;
            BodiesUpset = bodiesUpset;
            OpenPlaces.Current?.Tell();
            Elders.Current?.CheckSoon();
        }
    }
}
