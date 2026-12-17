using System.Collections.Generic;

public static partial class AbilityConfigs
{
    public static readonly AbilityConfig ExtendedBlow = new()
    {
        Id = "ExtendedBlow",
        DisplayName = "Extended Blow",
        Cooldown = 1,
        Description = "Strike up to 2 squares in a line, dealing {Damage} damage to all units hit.",
        Effects = new List<AbilityEffect>
        {
            new DamageEffect
            {
                Relation = Occupant.Units & ~Occupant.Self,
                Amount = 3,
                Area = true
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
                        MaxDistance = 2,
                        Passthrough = Occupant.Any
                    }
                }
            }
        }
    };
}
