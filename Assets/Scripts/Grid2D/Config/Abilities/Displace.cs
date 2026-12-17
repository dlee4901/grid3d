using System.Collections.Generic;

public static partial class AbilityConfigs
{
    public static readonly AbilityConfig Displace = new()
    {
        Id = "Displace",
        DisplayName = "Displace",
        Cooldown = 2,
        Description = "Select a unit within 2 squares, then select a direction to push it 1 square.",
        Effects = new List<AbilityEffect>
        {
            new DisplaceEffect
            {
                Distance = 1
            }
        },
        Targeting = new PositionTargetingOld
        {
            SelectableArea = new GridSelection
            {
                MinDistance = 1,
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
            },
            Chain = new DirectionTargetingOld
            {
                EffectArea = new GridSelection
                {
                    MinDistance = 1,
                    Traversals = new List<GridTraversal>
                    {
                        new GridTraversal
                        {
                            Direction = GridDirection.Orthogonal,
                            Linear = true,
                            MaxDistance = 1,
                            Passthrough = Occupant.Any
                        }
                    }
                }
            }
        }
    };
}
