using System.Collections.Generic;

public static partial class AbilityConfigs
{
    public static readonly AbilityConfig HolyMaul = new()
    {
        Id = "HolyMaul",
        DisplayName = "Holy Maul",
        Cooldown = 2,
        Description = "Deal {Damage} damage and apply -1 Strength to an adjacent target.",
        Effects = new List<AbilityEffect>
        {
            new DamageEffect
            {
                Relation = Occupant.Units & ~Occupant.Self,
                Amount = 5
            },
            new StatusEffect
            {
                Relation = Occupant.Units & ~Occupant.Self,
                Status = "Strength",
                Amount = -1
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
