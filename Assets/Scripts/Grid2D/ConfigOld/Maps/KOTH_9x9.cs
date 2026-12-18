using System.Collections.Generic;

public static partial class MapConfigs
{
    public static readonly GridDefinition KOTH_9x9 = new()
    {
        Id = "KOTH_9x9",
        DisplayName = "KOTH 9x9",
        X = 9,
        Y = 9,
        PlayerStartPositions = new List<PositionConfig>
        {
            new() { PositionRanges = new List<IntRange> { new IntRange(0, 17) } },
            new() { PositionRanges = new List<IntRange> { new IntRange(63, 80) } }
        }
    };
}
