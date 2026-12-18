using System.Collections.Generic;

public static partial class AbilityConfigs
{
    public static readonly AbilityConfig BubbleBarrier = new()
    {
        Id = "BubbleBarrier",
        DisplayName = "Bubble Barrier",
        Cooldown = 3,
        Description = "Grant target {BubbleBarrier}. While active, target also gains High Tide on Wet terrain.",
        Effects = new List<AbilityEffect>
        {
            new StatusEffect
            {
                Relation = Occupant.Units,
                Status = "BubbleBarrierStatus",
                Amount = 1,
                DescriptionToken = "BubbleBarrier"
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
                        MaxDistance = 2,
                        Passthrough = Occupant.Any
                    }
                }
            }
        }
    };
}
