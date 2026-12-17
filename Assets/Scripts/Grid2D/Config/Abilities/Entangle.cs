using System.Collections.Generic;

public static partial class AbilityConfigs
{
    public static readonly AbilityConfig Entangle = new()
    {
        Id = "Entangle",
        DisplayName = "Entangle",
        Cooldown = 2,
        Description = "Deal {Damage} damage and apply Root to all enemies in a 3-square line.",
        Effects = new List<AbilityEffect>
        {
            new DamageEffect
            {
                Relation = Occupant.Enemy,
                Amount = 2,
                Area = true
            },
            new StatusEffect
            {
                Relation = Occupant.Enemy,
                Status = "Root",
                Amount = 1
            }
        },
        Targeting = new DirectionTargetingOld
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
                        MaxDistance = 3,
                        Passthrough = Occupant.Any
                    }
                }
            }
        }
    };
}
