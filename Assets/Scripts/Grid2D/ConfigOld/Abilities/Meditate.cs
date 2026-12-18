using System.Collections.Generic;

public static partial class AbilityConfigs
{
    public static readonly AbilityConfig Meditate = new()
    {
        Id = "Meditate",
        DisplayName = "Meditate",
        Cooldown = 2,
        Description = "Gain 3 {Block}.",
        Effects = new List<AbilityEffect>
        {
            new StatusEffect
            {
                Relation = Occupant.Self,
                Status = "Block",
                Amount = 3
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
                        MaxDistance = 0
                    }
                }
            }
        }
    };
}
