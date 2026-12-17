using System.Collections.Generic;

public static partial class AbilityConfigs
{
    public static readonly AbilityConfig ExposingShot = new()
    {
        Id = "ExposingShot",
        DisplayName = "Exposing Shot",
        Cooldown = 2,
        Keywords = Keyword.Opener,
        Description = "Deal {Damage} damage to the first unit hit and apply -1 Defense.",
        Effects = new List<AbilityEffect>
        {
            new DamageEffect
            {
                Relation = Occupant.Units & ~Occupant.Self,
                Amount = 1
            },
            new StatusEffect
            {
                Relation = Occupant.Units & ~Occupant.Self,
                Status = "Defense",
                Amount = -1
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
