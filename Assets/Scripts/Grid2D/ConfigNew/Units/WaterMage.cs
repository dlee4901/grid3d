using System.Collections.Generic;

public static partial class NewUnitConfigs
{
    public static readonly EntityConfig WaterMage = new()
    {
        Id = "WaterMage",
        DisplayName = "Water Mage",
        Cost = 3,
        Health = 3,
        Abilities = new List<string>
        {
            "MoveOrthogonalUnlimited",
            "WaterMageSummon",
            "WaterMageMove",
            "WaterMagePassive"
        }
    };
}

public static partial class NewAbilityConfigs
{
    public static readonly AbilityConfig WaterMageSummon = new()
    {
        Id = "WaterMageSummon",
        DisplayName = "Bubble Barrier",
        Description = "On summon, grant Bubble Barrier to self and the closest ally within 2 orthogonal steps.",
        Trigger = new Trigger
        {
            On = GameEvent.Summoned
        },
        EffectTarget = new SeekTargeting
        {
            Range = new GridSelection
            {
                MinDistance = 1,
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
            },
            Filter = Occupant.Ally,
            Rule = SeekTargeting.SeekRule.Closest
        },
        Effects = new List<AbilityEffect>
        {
            new StatusEffect
            {
                Relation = Occupant.Ally,
                Status = "BubbleBarrierStatus",
                Amount = 1
            }
        },
        Reactions = new List<Reaction>
        {
            new Reaction
            {
                Trigger = new Trigger
                {
                    On = GameEvent.Summoned
                },
                Effects = new List<AbilityEffect>
                {
                    new StatusEffect
                    {
                        Relation = Occupant.Self,
                        Status = "BubbleBarrierStatus",
                        Amount = 1
                    }
                }
            }
        }
    };

    public static readonly AbilityConfig WaterMageMove = new()
    {
        Id = "WaterMageMove",
        DisplayName = "Tidal Wave",
        Description = "On move, send a 3-wide wave forward equal to the distance moved, dealing {Damage} damage and wetting squares for 3 rounds.",
        Trigger = new Trigger
        {
            On = GameEvent.Moved
        },
        EffectTarget = new ProjectileTargeting
        {
            ScaleToEventDistance = true,
            Shape = new GridSelection
            {
                MinDistance = 1,
                Traversals = new List<GridTraversal>
                {
                    new GridTraversal
                    {
                        Direction = GridDirection.North,
                        Linear = true,
                        MaxDistance = 0,
                        StartWidth = 1,
                        Passthrough = Occupant.Any
                    }
                }
            }
        },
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
                Terrain = TerrainType.Wet,
                Rounds = 3
            }
        }
    };

    public static readonly AbilityConfig WaterMagePassive = new()
    {
        Id = "WaterMagePassive",
        DisplayName = "High Tide",
        Description = "While standing on Water, gain +1 Attack, +1 Defense, and +1 Speed.",
        Auras = new List<StatusAura>
        {
            new StatusAura
            {
                Status = "Strength",
                Amount = 1,
                When = Is.SourceOnTerrain(TerrainType.Wet)
            },
            new StatusAura
            {
                Status = "Defense",
                Amount = 1,
                When = Is.SourceOnTerrain(TerrainType.Wet)
            },
            new StatusAura
            {
                Status = "Speed",
                Amount = 1,
                When = Is.SourceOnTerrain(TerrainType.Wet)
            }
        }
    };
}
