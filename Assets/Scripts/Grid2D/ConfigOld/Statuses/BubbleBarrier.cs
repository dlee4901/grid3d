using System.Collections.Generic;

public static partial class StatusConfigs
{
    private static readonly GridSelection BubbleArea = new()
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
    };

    public static readonly StatusConfig BubbleBarrier = new()
    {
        Id = "BubbleBarrierStatus",
        DisplayName = "Bubble Barrier",
        Description = "Blocks the next instance of damage. When broken or on death, deals 1 damage to surrounding enemies and wets current and surrounding squares. Grants High Tide on Wet terrain.",
        Counter = StatusCounter.None,
        Polarity = StatusPolarity.Buff,
        Auras = new List<StatusAura>
        {
            new()
            {
                Status = "Strength",
                Amount = 1,
                When = Is.SourceOnTerrain(TerrainType.Wet)
            },
            new()
            {
                Status = "Defense",
                Amount = 1,
                When = Is.SourceOnTerrain(TerrainType.Wet)
            },
            new()
            {
                Status = "Speed",
                Amount = 1,
                When = Is.SourceOnTerrain(TerrainType.Wet)
            }
        },
        Reactions = new List<Reaction>
        {
            new()
            {
                Trigger = new Trigger
                {
                    On = GameEvent.DamageTaken,
                    When = Is.PositiveDamage
                },
                Area = BubbleArea,
                Effects = new List<AbilityEffect>
                {
                    new ModifyDamageEffect
                    {
                        Relation = Occupant.Self,
                        Prevent = true
                    },
                    new StatusEffect
                    {
                        Relation = Occupant.Self,
                        Status = "BubbleBarrierStatus",
                        Amount = -1
                    },
                    new DamageEffect
                    {
                        Relation = Occupant.Enemy,
                        Amount = 1,
                        Area = true
                    },
                    new TerrainEffect
                    {
                        Relation = Occupant.Any,
                        Terrain = TerrainType.Wet
                    }
                }
            },
            new()
            {
                Trigger = new Trigger
                {
                    On = GameEvent.Died
                },
                Area = BubbleArea,
                Effects = new List<AbilityEffect>
                {
                    new DamageEffect
                    {
                        Relation = Occupant.Enemy,
                        Amount = 1,
                        Area = true
                    },
                    new TerrainEffect
                    {
                        Relation = Occupant.Any,
                        Terrain = TerrainType.Wet
                    }
                }
            }
        }
    };
}
