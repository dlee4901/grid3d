using System.Collections.Generic;

public static partial class NewUnitConfigs
{
    public static readonly EntityConfig Archer = new()
    {
        Id = "Archer",
        DisplayName = "Archer",
        Cost = 2,
        Health = 3,
        Abilities = new List<string>
        {
            "MoveOrthogonal3",
            "ArcherSummon",
            "ArcherMove",
            "ArcherPassive"
        }
    };
}

public static partial class NewAbilityConfigs
{
    public static readonly AbilityConfig ArcherSummon = new()
    {
        Id = "ArcherSummon",
        DisplayName = "Piercing Shot",
        Description = "1. Fire a projectile ahead.\n2. Deal {Damage} damage to first unit hit.",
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
                Relation = Occupant.Occupied & ~Occupant.Self,
                Amount = 2
            }
        }
    };

    public static readonly AbilityConfig ArcherMove = new()
    {
        Id = "ArcherMove",
        DisplayName = "Quick Shot",
        Cooldown = 1,
        Description = "1. Target lowest-HP enemy in range.\n2. Deal {Damage} damage.",
        Trigger = new Trigger
        {
            On = GameEvent.Moved
        },
        EffectTarget = new SeekTargeting
        {
            Range = GridSelection.Ray(GridDirection.Orthogonal, 1),
            Filter = Occupant.Hostile,
            Rule = SeekTargeting.SeekRule.LowestHealth
        },
        Effects = new List<AbilityEffect>
        {
            new DamageEffect
            {
                Relation = Occupant.Hostile,
                Amount = 3
            }
        }
    };

    public static readonly AbilityConfig ArcherPassive = new()
    {
        Id = "ArcherPassive",
        DisplayName = "Eagle Eye",
        Description = "Gain +1 Range.",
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
                    new StatusEffect
                    {
                        Relation = Occupant.Self,
                        Status = "Range",
                        Amount = 1
                    }
                }
            }
        }
    };
}
