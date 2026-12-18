using System.Collections.Generic;

public static partial class MapConfigs
{
    public static readonly GridDefinition TwoVsTwo_10x10 = new()
    {
        Id = "2v2_10x10",
        DisplayName = "2v2 10x10",
        X = 10,
        Y = 10,
        Format = MatchFormat.TwoVsTwo,
        MaxTeamCost = 10,
        SeatTransforms = new[]
        {
            SeatTransform.Identity,
            SeatTransform.Rotate180,
            SeatTransform.MirrorX,
            SeatTransform.MirrorY
        },
        PlayerStartPositions = new List<PositionConfig>
        {
            new()
            {
                PositionRanges = new List<IntRange>
                {
                    new IntRange(0, 4),
                    new IntRange(10, 14)
                }
            },
            new()
            {
                PositionRanges = new List<IntRange>
                {
                    new IntRange(85, 89),
                    new IntRange(95, 99)
                }
            },
            new()
            {
                PositionRanges = new List<IntRange>
                {
                    new IntRange(5, 9),
                    new IntRange(15, 19)
                }
            },
            new()
            {
                PositionRanges = new List<IntRange>
                {
                    new IntRange(80, 84),
                    new IntRange(90, 94)
                }
            }
        }
    };
}
