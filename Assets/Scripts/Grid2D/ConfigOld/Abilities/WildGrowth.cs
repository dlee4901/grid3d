using System.Collections.Generic;

public static partial class AbilityConfigs
{
    public static readonly AbilityConfig WildGrowth = new()
    {
        Id = "WildGrowth",
        DisplayName = "Wild Growth",
        Cooldown = 2,
        Description = "Apply {Thorns} terrain in an area within 2 squares.",
        Effects = new List<AbilityEffect>
        {
            new TerrainEffect
            {
                Relation = Occupant.Any,
                Terrain = TerrainType.Thorns
            }
        },
        Targeting = new PositionTargetingOld
        {
            EffectArea = new GridSelection
            {
                Traversals = new List<GridTraversal>
                {
                    new GridTraversal
                    {
                        Direction = GridDirection.All,
                        Linear = true,
                        MaxDistance = 1,
                        Passthrough = Occupant.Any
                    }
                }
            },
            SelectableArea = new GridSelection
            {
                Traversals = new List<GridTraversal>
                {
                    new GridTraversal
                    {
                        Direction = GridDirection.Orthogonal,
                        Linear = false,
                        MaxDistance = 2,
                        Passthrough = Occupant.Any
                    }
                }
            }
        }
    };
}
