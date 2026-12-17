using System.Collections.Generic;

public static partial class AbilityConfigs
{
    public static readonly AbilityConfig Bless = new()
    {
        Id = "Bless",
        DisplayName = "Bless",
        Cooldown = 2,
        Description = "Grant +1 {Strength} to target unit within 3 squares.",
        Effects = new List<AbilityEffect>
        {
            new StatusEffect
            {
                Relation = Occupant.Units,
                Status = "Strength",
                Amount = 1
            }
        },
        Targeting = new PositionTargetingOld
        {
            SelectableArea = new GridSelection
            {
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
