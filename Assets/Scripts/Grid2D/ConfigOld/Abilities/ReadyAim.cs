using System.Collections.Generic;

public static partial class AbilityConfigs
{
    public static readonly AbilityConfig ReadyAim = new()
    {
        Id = "ReadyAim",
        DisplayName = "Ready Aim",
        Cooldown = 1,
        Description = "Face a direction and gain {Readied}.",
        Effects = new List<AbilityEffect>
        {
            new FaceEffect
            {
                Relation = Occupant.Any
            },
            new StatusEffect
            {
                Relation = Occupant.Any,
                OnCaster = true,
                Status = "Readied",
                Amount = 1
            }
        },
        Targeting = new DirectionTargetingOld
        {
            EffectArea = new GridSelection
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
