using System.Collections.Generic;

public static partial class AbilityConfigs
{
    public static readonly AbilityConfig Multishot = new()
    {
        Id = "Multishot",
        DisplayName = "Multishot",
        Cooldown = 3,
        Description = "Fire arrows in a 3-square cone, dealing {Damage} damage to the first enemy hit on each line.",
        Effects = new List<AbilityEffect>
        {
            new DamageEffect
            {
                Relation = Occupant.Enemy,
                Amount = 3
            }
        },
        Targeting = new DirectionTargetingOld
        {
            Grouping = new[] { 1, 0, 2, 0, 3, 0, 4, 0 },
            MaxHits = 1,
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
