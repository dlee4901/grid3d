using System.Collections.Generic;

public static partial class AbilityConfigs
{
    public static readonly AbilityConfig DivineBlessing = new()
    {
        Id = "Divine Blessing",
        DisplayName = "Divine Blessing",
        Description = "Grant adjacent units to the left and right {Strength} and {Speed}.",
        Cooldown = 3,
        Effects = new List<AbilityEffect>
        {
            new StatusEffect
            {
                Relation = Occupant.Units & ~Occupant.Self,
                Status = "Strength",
                Amount = 2
            },
            new StatusEffect
            {
                Relation = Occupant.Units & ~Occupant.Self,
                Status = "Speed",
                Amount = 1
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
                        Direction = GridDirection.Horizontal,
                        Linear = true,
                        MaxDistance = 1,
                        Passthrough = Occupant.Any
                    }
                }
            }
        }
    };
}
