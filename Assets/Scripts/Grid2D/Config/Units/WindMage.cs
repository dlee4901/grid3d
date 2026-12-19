using System.Collections.Generic;

public static partial class NewUnitConfigs
{
    public static readonly EntityConfig WindMage = new()
    {
        Id = "WindMage",
        DisplayName = "Wind Mage",
        Cost = 3,
        Health = 3,
        Abilities = new List<string>
        {
            "MoveFlyOrthogonal3",
            "WindMageSummon",
            "WindMageMove",
            "WindMagePassive"
        }
    };
}

public static partial class NewAbilityConfigs
{
    public static readonly AbilityConfig WindMageSummon = new()
    {
        Id = "WindMageSummon",
        DisplayName = "Gust",
        Description = "1. Deal {Damage} damage to units in area.\n2. Push units {Push} squares away.",
        Trigger = new Trigger
        {
            On = GameEvent.Summoned
        },
        EffectTarget = new ShapeTargeting
        {
            Shape = GridSelection.Ray(GridDirection.All, 1)
        },
        Effects = new List<AbilityEffect>
        {
            new DamageEffect
            {
                Relation = Occupant.Occupied & ~Occupant.Self,
                Amount = 1
            },
            new PushEffect
            {
                Relation = Occupant.Units & ~Occupant.Self,
                Distance = 2
            }
        }
    };

    public static readonly AbilityConfig WindMageMove = new()
    {
        Id = "WindMageMove",
        DisplayName = "Gale",
        Cooldown = 1,
        Description = "1. Deal {Damage} damage to units in area.\n2. Push units {Push} squares away.",
        Trigger = new Trigger
        {
            On = GameEvent.Moved
        },
        EffectTarget = new ShapeTargeting
        {
            Shape = GridSelection.Ray(GridDirection.North, 1, startWidth: 1)
        },
        Effects = new List<AbilityEffect>
        {
            new DamageEffect
            {
                Relation = Occupant.Occupied & ~Occupant.Self,
                Amount = 1
            },
            new PushEffect
            {
                Relation = Occupant.Units & ~Occupant.Self,
                Distance = 2
            }
        }
    };

    public static readonly AbilityConfig WindMagePassive = new()
    {
        Id = "WindMagePassive",
        DisplayName = "Tailwind",
        Description = "Grant +1 Speed to self and adjacent allies.",
        Auras = new List<StatusAura>
        {
            new StatusAura
            {
                Status = "Speed",
                Amount = 1,
                Relation = Occupant.Self | Occupant.Ally,
                EffectTarget = new ShapeTargeting
                {
                    Shape = GridSelection.Steps(GridDirection.All, 1, minDistance: 0),
                    ApplyRangeBonus = false
                }
            }
        }
    };
}
