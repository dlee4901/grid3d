using System.Collections.Generic;

public static partial class AbilityConfigs
{
    public static readonly AbilityConfig ArcFlash = new()
    {
        Id = "ArcFlash",
        DisplayName = "Arc Flash",
        Cooldown = 3,
        Description = "Teleport to a square within 2 squares, then deal {Damage} damage to surrounding units.",
        Effects = new List<AbilityEffect>
        {
            new MoveEffect
            {
                Teleport = true,
                When = Var.Distance <= 0
            },
            new DamageEffect
            {
                Relation = Occupant.Units & ~Occupant.Self,
                Amount = 2,
                Area = true,
                When = Var.Distance > 0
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
                        Linear = false,
                        MaxDistance = 1,
                        Passthrough = Occupant.Any
                    }
                }
            },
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
