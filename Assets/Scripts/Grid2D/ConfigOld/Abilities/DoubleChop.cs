using System.Collections.Generic;

public static partial class AbilityConfigs
{
    public static readonly AbilityConfig DoubleChop = new()
    {
        Id = "DoubleChop",
        DisplayName = "Double Chop",
        Cooldown = 2,
        Description = "Deal {Damage} damage twice to an adjacent target.",
        Effects = new List<AbilityEffect>
        {
            new DamageEffect
            {
                Relation = Occupant.Units & ~Occupant.Self,
                Amount = 2,
                Repeat = 2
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
                        Linear = true,
                        MaxDistance = 1,
                        Passthrough = Occupant.Any
                    }
                }
            }
        }
    };
}
