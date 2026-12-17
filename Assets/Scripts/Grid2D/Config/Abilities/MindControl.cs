using System.Collections.Generic;

public static partial class AbilityConfigs
{
    public static readonly AbilityConfig MindControl = new()
    {
        Id = "Mind Control",
        DisplayName = "Mind Control",
        Description = "Take control of an adjacent enemy unit to the left or right.",
        Cooldown = 3,
        Effects = new List<AbilityEffect>
        {
            new ControlEffect()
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
