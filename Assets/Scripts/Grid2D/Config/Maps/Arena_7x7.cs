using System.Collections.Generic;

public static partial class NewMapConfigs
{
    public static readonly GridDefinition Arena_7x7 = new()
    {
        Id = "Arena_7x7",
        DisplayName = "Arena 7x7",
        X = 7,
        Y = 7,
        DeckSize = 30,
        RosterMode = true,
        CaptureWinPoints = 20,
        Terrain = new List<TerrainPlacement>
        {
            new TerrainPlacement
            {
                TerrainType = "Capture",
                PositionValues = new List<int>
                {
                    8,
                    12,
                    24,
                    36,
                    40
                }
            },
            new TerrainPlacement
            {
                TerrainType = "Water",
                PositionValues = new List<int>
                {
                    21,
                    27
                }
            },
            new TerrainPlacement
            {
                TerrainType = "Chasm",
                PositionValues = new List<int>
                {
                    16,
                    18,
                    30,
                    32
                }
            }
        },
        EntityStartPositions = new List<EntityStartConfig>
        {
            new EntityStartConfig
            {
                EntityId = "Tree",
                PositionValues = new List<int>
                {
                    10,
                    38
                }
            }
        }
    };
}
