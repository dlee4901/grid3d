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
        Description = "1. Grant {BubbleBarrierStatus} to self.\n2. Grant Bubble Barrier to closest ally in range.",
        Trigger = new Trigger
        {
            On = GameEvent.Summoned
        },
        EffectTarget = new SeekTargeting
        {
            Range = GridSelection.Steps(GridDirection.Orthogonal, 2),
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
        Cooldown = 1,
        Description = "1. Send a 3-wide wave forward equal to distance moved.\n2. Deal {Damage} damage to all units hit.",
        Trigger = new Trigger
        {
            On = GameEvent.Moved
        },
        EffectTarget = new ShapeTargeting
        {
            DistanceBonus = Var.EventDistance,
            Shape = GridSelection.Ray(GridDirection.North, 0, startWidth: 1)
        },
        Effects = new List<AbilityEffect>
        {
            new DamageEffect
            {
                Relation = Occupant.Occupied & ~Occupant.Self,
                Amount = 1
            }
        }
    };

    public static readonly AbilityConfig WaterMagePassive = new()
    {
        Id = "WaterMagePassive",
        DisplayName = "High Tide",
        Description = "While standing on Water, gain +1 Attack, +1 Defense, and +1 Speed. Ignore Water terrain effects.",
        IgnoresWater = true,
        Auras = new List<StatusAura>
        {
            new StatusAura
            {
                Status = "Strength",
                Amount = 1,
                When = Is.SourceOnTerrain(TerrainType.Water)
            },
            new StatusAura
            {
                Status = "Defense",
                Amount = 1,
                When = Is.SourceOnTerrain(TerrainType.Water)
            },
            new StatusAura
            {
                Status = "Speed",
                Amount = 1,
                When = Is.SourceOnTerrain(TerrainType.Water)
            }
        }
    };
}
