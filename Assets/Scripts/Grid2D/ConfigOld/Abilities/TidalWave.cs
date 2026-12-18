using System.Collections.Generic;

public static partial class AbilityConfigs
{
    public static readonly AbilityConfig TidalWave = new()
    {
        Id = "TidalWave",
        DisplayName = "Tidal Wave",
        Cooldown = 3,
        Description = "Deal {Damage} damage and apply {Wet} terrain in a 3-wide wave forward.",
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
                Terrain = TerrainType.Wet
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
                        Direction = GridDirection.North,
                        Linear = true,
                        MaxDistance = 3,
                        StartWidth = 1,
                        Passthrough = Occupant.Any
                    },
                    new GridTraversal
                    {
                        Direction = GridDirection.East,
                        Linear = true,
                        MaxDistance = 3,
                        StartWidth = 1,
                        Passthrough = Occupant.Any
                    },
                    new GridTraversal
                    {
                        Direction = GridDirection.South,
                        Linear = true,
                        MaxDistance = 3,
                        StartWidth = 1,
                        Passthrough = Occupant.Any
                    },
                    new GridTraversal
                    {
                        Direction = GridDirection.West,
                        Linear = true,
                        MaxDistance = 3,
                        StartWidth = 1,
                        Passthrough = Occupant.Any
                    }
                }
            }
        }
    };
}
