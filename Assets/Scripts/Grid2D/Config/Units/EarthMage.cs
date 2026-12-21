using System.Collections.Generic;

public static partial class NewUnitConfigs
{
    public static readonly EntityConfig EarthMage = new()
    {
        Id = "EarthMage",
        DisplayName = "Earth Mage",
        Cost = 4,
        Health = 6,
        Abilities = new List<string>
        {
            "MoveOrthogonal3",
            "EarthMageSummon",
            "EarthMageMove"
        }
    };
}

public static partial class NewAbilityConfigs
{
    public static readonly AbilityConfig EarthMageSummon = new()
    {
        Id = "EarthMageSummon",
        DisplayName = "Stone Wall",
        Windup = 1,
        Trigger = new Trigger
        {
            On = GameEvent.Played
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
                Relation = Occupant.Occupied & ~Occupant.Self,
                Distance = 1
            },
            new SpawnEffect
            {
                Unit = "Stone"
            }
        }
    };

    public static readonly AbilityConfig EarthMageMove = new()
    {
        Id = "EarthMageMove",
        DisplayName = "Boulder",
        Description = "Deal {Damage} [damage] and [summon] Stone where it stops.",
        Trigger = new Trigger
        {
            On = GameEvent.Moved
        },
        Effects = new List<AbilityEffect>
        {
            new BoulderEffect
            {
                Relation = Occupant.Self,
                Range = 2,
                Damage = 1,
                Push = 0,
                SpawnUnit = "Stone"
            }
        }
    };
}
