using System.Collections.Generic;

public static partial class AbilityConfigs
{
    public static readonly AbilityConfig ThrowBomb = new()
    {
        Id = "ThrowBomb",
        DisplayName = "Throw Bomb",
        Cooldown = 3,
        Description = "Throw a Bomb onto an empty square within 2 squares.",
        Effects = new List<AbilityEffect>
        {
            new SpawnEffect
            {
                Unit = "Bomb"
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
            }
        }
    };
}
