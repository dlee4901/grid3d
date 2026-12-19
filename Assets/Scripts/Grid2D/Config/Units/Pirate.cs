using System.Collections.Generic;

public static partial class NewUnitConfigs
{
    public static readonly EntityConfig Pirate = new()
    {
        Id = "Pirate",
        DisplayName = "Pirate",
        Cost = 2,
        Health = 3,
        Abilities = new List<string>
        {
            "MoveOrthogonal3",
            "PirateSummon",
            "PirateMove",
            "PirateTurnStart"
        }
    };
}

public static partial class NewAbilityConfigs
{
    public static readonly AbilityConfig PirateSummon = new()
    {
        Id = "PirateSummon",
        DisplayName = "Broadside",
        Description = "Deal {Damage} damage to all units in area.",
        Trigger = new Trigger
        {
            On = GameEvent.Summoned
        },
        Steps = new List<EffectStep>
        {
            new EffectStep
            {
                Target = new ShapeTargeting
                {
                    Shape = GridSelection.Ray(GridDirection.North, 2, minDistance: 2)
                }
            },
            new EffectStep
            {
                FromPrevious = true,
                Target = new ShapeTargeting
                {
                    Shape = GridSelection.Steps(GridDirection.All, 1, minDistance: 0),
                    ApplyRangeBonus = false
                },
                Effects = new List<AbilityEffect>
                {
                    new DamageEffect
                    {
                        Relation = Occupant.Occupied & ~Occupant.Self,
                        Amount = 2
                    }
                }
            }
        }
    };

    public static readonly AbilityConfig PirateMove = new()
    {
        Id = "PirateMove",
        DisplayName = "Pistol Shot",
        Cooldown = 1,
        Description = "1. Target lowest-HP enemy in range.\n2. Deal {Damage} damage.",
        Trigger = new Trigger
        {
            On = GameEvent.Moved
        },
        EffectTarget = new SeekTargeting
        {
            Range = GridSelection.Steps(GridDirection.Orthogonal, 2),
            Filter = Occupant.Hostile,
            Rule = SeekTargeting.SeekRule.LowestHealth
        },
        Effects = new List<AbilityEffect>
        {
            new DamageEffect
            {
                Relation = Occupant.Hostile,
                Amount = 2
            }
        }
    };

    public static readonly AbilityConfig PirateTurnStart = new()
    {
        Id = "PirateTurnStart",
        DisplayName = "Cutlass",
        Cooldown = 1,
        Description = "Deal {Damage} damage to unit ahead.",
        Trigger = new Trigger
        {
            On = GameEvent.TurnStart
        },
        EffectTarget = new ShapeTargeting
        {
            Shape = GridSelection.Ray(GridDirection.North, 1)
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
}
