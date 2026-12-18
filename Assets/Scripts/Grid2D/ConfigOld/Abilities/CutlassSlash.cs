using System.Collections.Generic;

public static partial class AbilityConfigs
{
    public static readonly AbilityConfig CutlassSlash = new()
    {
        Id = "CutlassSlash",
        DisplayName = "Cutlass Slash",
        Cooldown = 2,
        Description = "Deal {Damage} damage to an adjacent target.",
        Effects = new List<AbilityEffect>
        {
            new DamageEffect
            {
                Amount = 2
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
                        MaxDistance = 1,
                        Passthrough = Occupant.Any
                    }
                }
            }
        }
    };
}
