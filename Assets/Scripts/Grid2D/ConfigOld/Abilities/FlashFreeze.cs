using System.Collections.Generic;

public static partial class AbilityConfigs
{
    public static readonly AbilityConfig FlashFreeze = new()
    {
        Id = "FlashFreeze",
        DisplayName = "Flash Freeze",
        Cooldown = 2,
        Description = "Deal {Damage} damage to surrounding units and Stun those that have Frost.",
        Effects = new List<AbilityEffect>
        {
            new DamageEffect
            {
                Relation = Occupant.Units & ~Occupant.Self,
                Amount = 1,
                Area = true
            },
            new StatusEffect
            {
                Relation = Occupant.Units & ~Occupant.Self,
                Status = "Stun",
                Amount = 1,
                When = Var.TargetStatus("Frost") > 0
            }
        },
        Targeting = new PositionTargetingOld
        {
            EffectArea = new GridSelection
            {
                MinDistance = 1,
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
                Traversals = new List<GridTraversal>
                {
                    new GridTraversal
                    {
                        Direction = GridDirection.Orthogonal,
                        MaxDistance = 0
                    }
                }
            }
        }
    };
}
