using System.Collections.Generic;

public static partial class AbilityConfigs
{
    public static readonly AbilityConfig TripleSkewer = new()
    {
        Id = "Triple Skewer",
        DisplayName = "Triple Skewer",
        Description = "Deal {Damage} damage 3 times to all units up to 2 squares ahead.",
        Cooldown = 2,
        Effects = new List<AbilityEffect>
        {
            new DamageEffect
            {
                Relation = Occupant.Units & ~Occupant.Self,
                Amount = 2,
                Repeat = 3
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
                        Direction = GridDirection.North,
                        Linear = true,
                        MaxDistance = 2,
                        Passthrough = Occupant.Any
                    }
                }
            }
        }
    };
}
