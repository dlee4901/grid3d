using System.Collections.Generic;

public static partial class NewUnitConfigs
{
    public static readonly EntityConfig Rogue = new()
    {
        Id = "Rogue",
        DisplayName = "Rogue",
        Cost = 2,
        Health = 3,
        Abilities = new List<string>
        {
            "MoveAll4",
            "RogueSummon",
            "RogueMove",
            "RoguePassive"
        }
    };
}

public static partial class NewAbilityConfigs
{
    public static readonly AbilityConfig RogueSummon = new()
    {
        Id = "RogueSummon",
        DisplayName = "Crippling Throw",
        Description = "On summon, fire a projectile up to 3 squares ahead, dealing {Damage} damage and applying {Root} to the first unit hit.",
        Trigger = new Trigger
        {
            On = GameEvent.Summoned
        },
        EffectTarget = new ShapeTargeting
        {
            Shape = GridSelection.Ray(GridDirection.North, 3),
            MaxHits = 1
        },
        Effects = new List<AbilityEffect>
        {
            new DamageEffect
            {
                Relation = Occupant.Units & ~Occupant.Self,
                Amount = 1
            },
            new StatusEffect
            {
                Relation = Occupant.Units & ~Occupant.Self,
                Status = "Root",
                Amount = 1
            }
        }
    };

    public static readonly AbilityConfig RogueMove = new()
    {
        Id = "RogueMove",
        DisplayName = "Backstab",
        Cooldown = 0,
        Description = "On move, deal {Damage} damage to the lowest-health orthogonally adjacent enemy.",
        Trigger = new Trigger
        {
            On = GameEvent.Moved
        },
        EffectTarget = new SeekTargeting
        {
            Range = GridSelection.Ray(GridDirection.Orthogonal, 1),
            Filter = Occupant.Enemy,
            Rule = SeekTargeting.SeekRule.LowestHealth
        },
        Effects = new List<AbilityEffect>
        {
            new DamageEffect
            {
                Relation = Occupant.Enemy,
                Amount = 2
            }
        }
    };

    public static readonly AbilityConfig RoguePassive = new()
    {
        Id = "RoguePassive",
        DisplayName = "Opportunist",
        Description = "When this unit kills a unit, gain 1 Energy.",
        Reactions = new List<Reaction>
        {
            new Reaction
            {
                Trigger = new Trigger
                {
                    On = GameEvent.Died,
                    Subject = Occupant.Any,
                    When = Is.SourceIsKiller
                },
                Effects = new List<AbilityEffect>
                {
                    new GrantActionPointsEffect
                    {
                        Amount = 1
                    }
                }
            }
        }
    };
}
