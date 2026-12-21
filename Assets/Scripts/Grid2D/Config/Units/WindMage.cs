using System.Collections.Generic;

public static partial class NewUnitConfigs
{
    public static readonly EntityConfig WindMage = new()
    {
        Id = "WindMage",
        DisplayName = "Wind Mage",
        Cost = 4,
        Health = 2,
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
        Windup = 1,
        Trigger = new Trigger
        {
            On = GameEvent.Played
        },
        EffectTarget = new ShapeTargeting
        {
            Shape = GridSelection.Ray(GridDirection.All, 1)
        },
        Effects = new List<AbilityEffect>
        {
            new PushEffect
            {
                Relation = Occupant.Occupied & ~Occupant.Self,
                Distance = 2
            },
            new DamageEffect
            {
                Relation = Occupant.Occupied & ~Occupant.Self,
                Amount = 1
            }
        }
    };

    public static readonly AbilityConfig WindMageMove = new()
    {
        Id = "WindMageMove",
        DisplayName = "Gale",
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
            new PushEffect
            {
                Relation = Occupant.Occupied & ~Occupant.Self,
                Distance = 2
            },
            new DamageEffect
            {
                Relation = Occupant.Occupied & ~Occupant.Self,
                Amount = 1
            }
        }
    };

    public static readonly AbilityConfig WindMagePassive = new()
    {
        Id = "WindMagePassive",
        DisplayName = "Tailwind",
        Description = "Grant +1 [speed] to self and surrounding units.",
        Auras = new List<StatusAura>
        {
            new StatusAura
            {
                Status = "Speed",
                Amount = 1,
                Relation = Occupant.Occupied,
                EffectTarget = new ShapeTargeting
                {
                    Shape = GridSelection.Steps(GridDirection.All, 1, minDistance: 0),
                    ApplyRangeBonus = false
                }
            }
        }
    };
}
