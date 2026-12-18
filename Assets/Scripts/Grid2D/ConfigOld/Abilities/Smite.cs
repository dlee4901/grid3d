using System.Collections.Generic;

public static partial class AbilityConfigs
{
    public static readonly AbilityConfig Smite = new()
    {
        Id = "Smite",
        DisplayName = "Smite",
        Description = "Kill an adjacent unit.",
        Cooldown = 3,
        Effects = new List<AbilityEffect>
        {
            new KillEffect
            {
                Relation = Occupant.Units & ~Occupant.Self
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
                        MaxDistance = 1,
                        Passthrough = Occupant.Any
                    }
                }
            }
        }
    };
}
