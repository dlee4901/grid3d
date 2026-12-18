using System.Collections.Generic;

public static partial class AbilityConfigs
{
    public static readonly AbilityConfig Aegis = new()
    {
        Id = "Aegis",
        DisplayName = "Aegis",
        Cooldown = 4,
        Description = "Grant self and target unit within 3 squares {Barrier}.",
        Effects = new List<AbilityEffect>
        {
            new StatusEffect
            {
                Relation = Occupant.Units & ~Occupant.Self,
                Status = "Barrier",
                Amount = 1
            },
            new StatusEffect
            {
                Relation = Occupant.Units & ~Occupant.Self,
                OnCaster = true,
                Status = "Barrier",
                Amount = 1,
                DescriptionToken = "SelfBarrier"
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
                        MaxDistance = 3,
                        Passthrough = Occupant.Any
                    }
                }
            }
        }
    };
}
