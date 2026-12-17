using System.Collections.Generic;

public static partial class AbilityConfigs
{
    public static readonly AbilityConfig Purify = new()
    {
        Id = "Purify",
        DisplayName = "Purify",
        Cooldown = 3,
        Description = "Remove all debuffs from target unit within 3 squares.",
        Effects = new List<AbilityEffect>
        {
            new PurifyEffect
            {
                Relation = Occupant.Units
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
