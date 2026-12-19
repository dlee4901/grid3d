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
        Terrain = new List<TerrainPlacement>
        {
            new TerrainPlacement
            {
                TerrainType = "Water",
                PositionValues = new List<int> { 25, 33, 30, 38 }
            },
            new TerrainPlacement
            {
                TerrainType = "Chasm",
                PositionValues = new List<int> { 18, 45 }
            }
        },
        EntityStartPositions = new List<EntityStartConfig>
        {
            new EntityStartConfig
            {
                EntityId = "Tree",
                PositionValues = new List<int> { 21, 42 }
            }
        }
    };
}
