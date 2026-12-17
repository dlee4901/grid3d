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
        Description = "On summon, deal {Damage} damage and push units {Push} square in a 5-wide line ahead, then summon Stone on empty squares.",
        Trigger = new Trigger
        {
            On = GameEvent.Summoned
        },
        EffectTarget = new AreaTargeting
        {
            Shape = new GridSelection
            {
                MinDistance = 1,
                Traversals = new List<GridTraversal>
                {
                    new GridTraversal
                    {
                        Direction = GridDirection.North,
                        Linear = true,
                        MaxDistance = 1,
                        StartWidth = 2,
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
        Description = "On move, roll a boulder up to 2 squares ahead, dealing {Damage} damage, pushing the first unit hit 1 square, and summoning a Stone.",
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
