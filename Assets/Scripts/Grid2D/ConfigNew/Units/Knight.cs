using System.Collections.Generic;

public static partial class NewUnitConfigs
{
    public static readonly EntityConfig Knight = new()
    {
        Id = "Knight",
        DisplayName = "Knight",
        Cost = 2,
        Health = 3,
        Abilities = new List<string>
        {
            "MoveOrthogonal2",
            "KnightSummon",
            "KnightMove"
        }
    };
}

public static partial class NewAbilityConfigs
{
    public static readonly AbilityConfig KnightSummon = new()
    {
        Id = "KnightSummon",
        DisplayName = "Shockwave",
        Description = "On summon, push surrounding units {Push} square.",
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
                    Direction = GridDirection.All,
                    Linear = true,
                    MaxDistance = 1,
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

    public static readonly AbilityConfig KnightMove = new()
    {
        Id = "KnightMove",
        DisplayName = "Cleave",
        Description = "On move, deal {Damage} damage to units ahead.",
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
                    Direction = GridDirection.NorthCone,
                    Linear = false,
                    MaxDistance = 1,
                    Passthrough = Occupant.Any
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
            }
        }
    };
}
