using System.Collections.Generic;

public static partial class NewUnitConfigs
{
    public static readonly EntityConfig Archer = new()
    {
        Id = "Archer",
        DisplayName = "Archer",
        Cost = 2,
        Health = 2,
        Abilities = new List<string>
        {
            "MoveOrthogonal2",
            "ArcherSummon",
            "ArcherTurnEnd"
        }
    };
}

public static partial class NewAbilityConfigs
{
    public static readonly AbilityConfig ArcherSummon = new()
    {
        Id = "ArcherSummon",
        DisplayName = "Knockback Shot",
        Description = "On summon, push the first unit ahead {Push} square.",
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
                    MaxDistance = 3,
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

    public static readonly AbilityConfig ArcherTurnEnd = new()
    {
        Id = "ArcherTurnEnd",
        DisplayName = "Arrow Shot",
        Cooldown = 1,
        Description = "At turn end, deal {Damage} damage to the first unit ahead.",
        Trigger = new Trigger
        {
            On = GameEvent.TurnEnd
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
                    MaxDistance = 3,
                    Passthrough = Occupant.Any
                }
            }
        },
        Effects = new List<AbilityEffect>
        {
            new DamageEffect
            {
                Relation = Occupant.Units & ~Occupant.Self,
                Amount = 1
            }
        }
    };
}
