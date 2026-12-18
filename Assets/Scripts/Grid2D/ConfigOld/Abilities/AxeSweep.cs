using System.Collections.Generic;

public static partial class AbilityConfigs
{
    public static readonly AbilityConfig AxeSweep = new()
    {
        Id = "AxeSweep",
        DisplayName = "Axe Sweep",
        Cooldown = 2,
        Description = "Deal {Damage} damage in an area, push entities hit up to {Push} squares back, and reduce their positive Defense to 0.",
        Effects = new List<AbilityEffect>
        {
            new DamageEffect
            {
                Relation = Occupant.Units & ~Occupant.Self,
                Amount = 3,
                Area = true
            },
            new PushEffect
            {
                Relation = Occupant.Units & ~Occupant.Self,
                Distance = 2
            },
            new StatusEffect
            {
                Relation = Occupant.Units & ~Occupant.Self,
                Status = "Defense",
                Amount = -Var.TargetStatus("Defense"),
                When = Var.TargetStatus("Defense") > 0
            }
        },
        Targeting = new DirectionTargetingOld
        {
            Grouping = new[] { 1, 0, 2, 0, 3, 0, 4, 0 },
            EffectArea = new GridSelection
            {
                MinDistance = 1,
                Traversals = new List<GridTraversal>
                {
                    new GridTraversal
                    {
                        Direction = GridDirection.NorthCone,
                        MaxDistance = 1,
                        Linear = false,
                        Passthrough = Occupant.Any
                    },
                    new GridTraversal
                    {
                        Direction = GridDirection.EastCone,
                        MaxDistance = 1,
                        Linear = false,
                        Passthrough = Occupant.Any
                    },
                    new GridTraversal
                    {
                        Direction = GridDirection.SouthCone,
                        MaxDistance = 1,
                        Linear = false,
                        Passthrough = Occupant.Any
                    },
                    new GridTraversal
                    {
                        Direction = GridDirection.WestCone,
                        MaxDistance = 1,
                        Linear = false,
                        Passthrough = Occupant.Any
                    }
                }
            }
        }
    };
}
