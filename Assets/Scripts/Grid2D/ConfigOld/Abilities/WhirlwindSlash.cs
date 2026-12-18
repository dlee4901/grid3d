using System.Collections.Generic;

public static partial class AbilityConfigs
{
    public static readonly AbilityConfig WhirlwindSlash = new()
    {
        Id = "WhirlwindSlash",
        DisplayName = "Whirlwind Slash",
        Cooldown = 2,
        Description = "Deal {Damage} damage ignoring Defense to surrounding entities.",
        Effects = new List<AbilityEffect>
        {
            new DamageEffect
            {
                Relation = Occupant.Units & ~Occupant.Self,
                Amount = 3,
                Area = true,
                IgnoreDefense = true
            }
        },
        Targeting = new FillTargetingOld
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
            }
        }
    };
}
