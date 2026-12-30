using System.Collections.Immutable;
using Timberborn.BlueprintSystem;

namespace LastFarewell
{
    /// <summary>A workplace whose worker brings dead beavers here. What happens to them here is up to the resting place beside it.</summary>
    public sealed record LastFarewellBodyCareSpec : ComponentSpec
    {
        /// <summary>Added to the worker's movement speed while a body is on the sled or cart.</summary>
        [Serialize] public float SpeedWhileCarrying { get; init; }

        [Serialize] public float HoursOfCare { get; init; }

        /// <summary>From the worker to the middle of the sled, in tiles.</summary>
        [Serialize] public float RopeLength { get; init; }

        /// <summary>How the body lies on the sled. Set in the blueprint, so that it can be tuned without a new build.</summary>
        [Serialize] public float BodyHeight { get; init; }
        [Serialize] public float BodyForward { get; init; }
        [Serialize] public float BodyTurn { get; init; }
    }

    /// <summary>Folktails: hollows in the earth. A birch grows over each body, is cut for wood, and the hollow is free again.</summary>
    public sealed record LastFarewellGroveSpec : ComponentSpec
    {
        /// <summary>Ordinary birches never take the last ones.</summary>
        [Serialize] public int HollowsKeptFree { get; init; }

        [Serialize] public float FarewellBirchDays { get; init; }
        [Serialize] public int FarewellBirchLogs { get; init; }
        [Serialize] public int CradleLogs { get; init; }
        [Serialize] public float BirchDays { get; init; }
        [Serialize] public int BirchLogs { get; init; }
        [Serialize] public float PlantHours { get; init; }
        [Serialize] public float CutHours { get; init; }

        /// <summary>A birch without water for this long is cleared away without wood.</summary>
        [Serialize] public float DryDays { get; init; }

        /// <summary>How deep a body lies, in tiles. The ground is cut open here, and the hollows of the model are really below it.</summary>
        [Serialize] public float HollowDepth { get; init; }
    }

    /// <summary>Iron Teeth: a fire that burns for an hour, and a press that stamps the name on a plate. Uses the stock workshop's own stock.</summary>
    public sealed record LastFarewellForgeSpec : ComponentSpec
    {
        [Serialize] public int Logs { get; init; }
        [Serialize] public int ScrapMetal { get; init; }

        /// <summary>A stock sound, heard near the forge when the fire is lit for someone. Empty: none.</summary>
        [Serialize] public string Bell { get; init; }
    }

    /// <summary>Iron Teeth: shows the last names of the forges, and works only once there are some.</summary>
    public sealed record LastFarewellNamePostSpec : ComponentSpec;

    /// <summary>Every name of the town, one per district. The parts #Ring1, #Ring2 and so on appear as the names grow.</summary>
    public sealed record LastFarewellMemorialSpec : ComponentSpec
    {
        /// <summary>The number of names for each ring.</summary>
        [Serialize] public ImmutableArray<int> RingsAt { get; init; }

        [Serialize] public string NextRingLocKey { get; init; }

        /// <summary>Degrees a second for the part #Drum, at full power. 0: nothing turns.</summary>
        [Serialize] public float TurnSpeed { get; init; }
    }

    /// <summary>Beside a <see cref="LastFarewellGroveSpec"/>: the worker also digs hollows for the groves of the district, and dirt.</summary>
    public sealed record LastFarewellDiggerSpec : ComponentSpec
    {
        [Serialize] public float HoursPerHollow { get; init; }
        [Serialize] public float HoursPerDirt { get; init; }
    }

    /// <summary>Iron Teeth: a second cart that takes bodies to a forge. The dirt comes from the stock workshop.</summary>
    public sealed record LastFarewellSecondCartSpec : ComponentSpec
    {
        /// <summary>Degrees a second, while the workshop runs.</summary>
        [Serialize] public float TurnSpeed { get; init; }
    }

    /// <summary>A place where elders spend their last days. The seats are children of the model, #Elder1, #Kit1 and so on.
    /// Not in the stock slot system, because that one gives any free seat to anyone.</summary>
    public sealed record LastFarewellElderPlaceSpec : ComponentSpec
    {
        [Serialize] public float LastDays { get; init; }
        [Serialize] public int ElderSeats { get; init; }

        /// <summary>For kits who come to listen, or for lessons with Beaver Library.</summary>
        [Serialize] public int KitSeats { get; init; }
        [Serialize] public int KitsPerElder { get; init; }

        /// <summary>From each seated elder who isn't teaching. 0: none.</summary>
        [Serialize] public float SciencePerHour { get; init; }

        /// <summary>The need of kits that the elders' stories satisfy, or empty.</summary>
        [Serialize] public string StoriesNeed { get; init; }
    }
}
