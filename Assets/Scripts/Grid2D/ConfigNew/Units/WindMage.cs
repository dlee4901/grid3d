using System.Collections.Generic;

public static partial class NewUnitConfigs
{
    public static readonly EntityConfig WindMage = new()
    {
        Id = "WindMage",
        DisplayName = "Wind Mage",
        Cost = 2,
        Health = 2,
        Abilities = new List<string>
        {
            "MoveDiagonal2",
            "WindMageSummon",
            "WindMageMove"
        }
    };
}

public static partial class NewAbilityConfigs
{
    public static readonly AbilityConfig WindMageSummon = new()
    {
        Id = "WindMageSummon",
        DisplayName = "Gust",
        Cooldown = 1,
        Description = "On summon, push units ahead {Push} squares.",
        Trigger = new Trigger
        {
            On = GameEvent.Summoned
        },
        Area = new GridSelection
        {
            MinDistance = 1,
            Traversals = new List<GridTraversal>
            {
                new GridTraversal
                {
                    Direction = GridDirection.North,
                    Linear = true,
                    MaxDistance = 2,
                    Passthrough = Occupant.Any
                }
            }
        },
        Effects = new List<AbilityEffect>
        {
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
        Description = "On move, push units ahead {Push} square.",
        Trigger = new Trigger
        {
            On = GameEvent.Moved
        },
        Area = new GridSelection
        {
            MinDistance = 1,
            Traversals = new List<GridTraversal>
            {
                new GridTraversal
                {
                    Direction = GridDirection.North,
                    Linear = true,
                    MaxDistance = 2,
                    Passthrough = Occupant.Any
                }
            }
        },
        Effects = new List<AbilityEffect>
        {
            new PushEffect
            {
                Relation = Occupant.Units & ~Occupant.Self,
                Distance = 1
            }
        }
    };
}
