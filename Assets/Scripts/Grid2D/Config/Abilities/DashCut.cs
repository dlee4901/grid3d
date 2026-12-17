using System.Collections.Generic;

public static partial class AbilityConfigs
{
    public static readonly AbilityConfig DashCut = new()
    {
        Id = "DashCut",
        DisplayName = "Dash Cut",
        Cooldown = 2,
        Description = "Dash up to 3 squares in a line, dealing {Damage} damage ignoring Defense to all entities in the path.",
        Effects = new List<AbilityEffect>
        {
            new DashCutEffect
            {
                Damage = 3,
                IgnoreDefense = true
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
                        MaxDistance = 3,
                        Passthrough = Occupant.Any
                    }
                }
            }
        }
    };
}
