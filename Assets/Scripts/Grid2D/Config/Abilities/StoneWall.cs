using System.Collections.Generic;

public static partial class AbilityConfigs
{
    public static readonly AbilityConfig StoneWall = new()
    {
        Id = "StoneWall",
        DisplayName = "Stone Wall",
        Cooldown = 3,
        Description = "Select a square within 2 squares, then select a direction to push entities in the perpendicular 3x1 row and summon Stones on empty squares.",
        Effects = new List<AbilityEffect>
        {
            new StoneWallEffect
            {
                SpawnUnit = "Stone"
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
