using System.Collections.Generic;

public static partial class NewUnitConfigs
{
    public static readonly EntityConfig EarthMage = new()
    {
        Id = "EarthMage",
        DisplayName = "Earth Mage",
        Cost = 3,
        Health = 3,
        Abilities = new List<string>
        {
            "MoveOrthogonal3",
            "EarthMageSummon",
            "EarthMageMove",
            "Unmovable"
        }
    };
}

public static partial class NewAbilityConfigs
{
    public static readonly AbilityConfig EarthMageSummon = new()
    {
        Id = "EarthMageSummon",
        DisplayName = "Stone Wall",
        Cooldown = 1,
        Windup = 1,
        Description = "1. Deal {Damage} damage to units in area.\n2. Push units {Push} square away.\n3. Summon Stone on empty squares.",
        Trigger = new Trigger
        {
            On = GameEvent.Summoned
        },
        EffectTarget = new ShapeTargeting
        {
            Shape = GridSelection.Ray(GridDirection.North, 1, startWidth: 2)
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
        Cooldown = 1,
        Description = "1. Roll a boulder up to 2 squares ahead.\n2. Deal {Damage} damage and push first unit hit 1 square.\n3. Summon Stone where it stops.",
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
                Damage = 2,
                Push = 1,
                SpawnUnit = "Stone"
            }
        }
    };
}
