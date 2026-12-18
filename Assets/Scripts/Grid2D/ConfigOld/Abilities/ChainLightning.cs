using System.Collections.Generic;

public static partial class AbilityConfigs
{
    public static readonly AbilityConfig ChainLightning = new()
    {
        Id = "ChainLightning",
        DisplayName = "Chain Lightning",
        Cooldown = 2,
        Description = "Deal {Damage} damage to an adjacent target. Damage propagates to orthogonally adjacent entities.",
        Effects = new List<AbilityEffect>
        {
            new ChainDamageEffect
            {
                Relation = Occupant.Units & ~Occupant.Self,
                Amount = 2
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
                        MaxDistance = 1,
                        Passthrough = Occupant.Any
                    }
                }
            }
        }
    };
}
