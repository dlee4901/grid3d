using System.Collections.Generic;

public static partial class NewMapConfigs
{
    public static readonly GridDefinition Arena_8x8 = new()
    {
        Id = "Arena_8x8",
        DisplayName = "Arena 8x8",
        X = 8,
        Y = 8,
        MaxTeamCost = 16,
        RosterMode = true,
        CaptureTurns = 3,
        BonusActionPositions = new PositionConfig
        {
            PositionValues = new List<int>
            {
                25,
                38
            }
        }
    };
}
