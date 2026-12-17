using System.Collections.Generic;

public static partial class AbilityConfigs
{
    public static readonly AbilityConfig Blizzard = new()
    {
        Id = "Blizzard",
        DisplayName = "Blizzard",
        Cooldown = 3,
        Description = "Deal {Damage} damage and apply {Freezing} terrain in an area.",
        Effects = new List<AbilityEffect>
        {
            new DamageEffect
            {
                Relation = Occupant.Units & ~Occupant.Self,
                Amount = 1,
                Area = true
            },
            new TerrainEffect
            {
                Relation = Occupant.Any,
                Terrain = TerrainType.Freezing
            }
        },
        Targeting = new PositionTargetingOld
        {
            EffectArea = new GridSelection
            {
                Traversals = new List<GridTraversal>
                {
                    new GridTraversal
                    {
                        Direction = GridDirection.All,
                        Linear = false,
                        MaxDistance = 1,
                        Passthrough = Occupant.Any
                    }
                }
            },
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
