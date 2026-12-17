using System.Collections.Generic;

public static partial class AbilityConfigs
{
    public static readonly AbilityConfig TripleShot = new()
    {
        Id = "Triple Shot",
        DisplayName = "Triple Shot",
        Description = "Fire up to 3 shots clockwise in a cone, dealing {Damage} damage to the first unit hit on each line.",
        Cooldown = 3,
        Effects = new List<AbilityEffect>
        {
            new DamageEffect
            {
                Relation = Occupant.Units & ~Occupant.Self,
                Amount = 2
            }
        },
        Targeting = new DirectionTargetingOld
        {
            Grouping = new[] { 1, 0, 2, 0, 3, 0, 4, 0 },
            MaxHits = 1,
            ClockwiseRays = true,
            MaxRays = Var.SourceCounter("Six Shooter"),
            EffectArea = new GridSelection
            {
                MinDistance = 1,
                Traversals = new List<GridTraversal>
                {
                    new GridTraversal
                    {
                        Direction = GridDirection.NorthCone,
                        Linear = true,
                        MaxDistance = 3,
                        Passthrough = Occupant.Any
                    },
                    new GridTraversal
                    {
                        Direction = GridDirection.EastCone,
                        Linear = true,
                        MaxDistance = 3,
                        Passthrough = Occupant.Any
                    },
                    new GridTraversal
                    {
                        Direction = GridDirection.SouthCone,
                        Linear = true,
                        MaxDistance = 3,
                        Passthrough = Occupant.Any
                    },
                    new GridTraversal
                    {
                        Direction = GridDirection.WestCone,
                        Linear = true,
                        MaxDistance = 3,
                        Passthrough = Occupant.Any
                    }
                }
            }
        }
    };
}
