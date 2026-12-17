using System.Collections.Generic;

public static partial class AbilityConfigs
{
    public static readonly AbilityConfig PistolShot = new()
    {
        Id = "PistolShot",
        DisplayName = "Pistol Shot",
        Cooldown = 2,
        Description = "Deal {Damage} damage to the first unit hit.",
        Effects = new List<AbilityEffect>
        {
            new DamageEffect
            {
                Relation = Occupant.Units & ~Occupant.Self,
                Amount = 2
            }
        },
        Targeting = new DirectionTargetingOld
        {
            MaxHits = 1,
            EffectArea = new GridSelection
            {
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
