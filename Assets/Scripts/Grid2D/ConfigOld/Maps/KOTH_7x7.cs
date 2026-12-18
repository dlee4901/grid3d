using System.Collections.Generic;

public static partial class MapConfigs
{
    public static readonly GridDefinition KOTH_7x7 = new()
    {
        Id = "KOTH_7x7",
        DisplayName = "KOTH 7x7",
        X = 7,
        Y = 7,
        PlayerStartPositions = new List<PositionConfig>
        {
            new() { PositionRanges = new List<IntRange> { new IntRange(0, 13) } },
            new() { PositionRanges = new List<IntRange> { new IntRange(35, 48) } }
        }
    };
}
