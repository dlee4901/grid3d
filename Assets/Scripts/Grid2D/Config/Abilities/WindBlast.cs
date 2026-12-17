using System.Collections.Generic;

public static partial class AbilityConfigs
{
    public static readonly AbilityConfig WindBlast = new()
    {
        Id = "WindBlast",
        DisplayName = "Wind Blast",
        Cooldown = 2,
        Description = "Deal {Damage} damage in an area and push entities hit up to {Push} squares back.",
        Effects = new List<AbilityEffect>
        {
            new DamageEffect
            {
                Relation = Occupant.Units & ~Occupant.Self,
                Amount = 2,
                Area = true
            },
            new PushEffect
            {
                Relation = Occupant.Units & ~Occupant.Self,
                Distance = 2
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
