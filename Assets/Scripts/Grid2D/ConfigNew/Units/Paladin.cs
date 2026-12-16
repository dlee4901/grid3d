using System.Collections.Generic;

public static partial class NewUnitConfigs
{
    public static readonly EntityConfig Paladin = new()
    {
        Id = "Paladin",
        DisplayName = "Paladin",
        Cost = 3,
        Health = 5,
        Abilities = new List<string>
        {
            "MoveOrthogonal1",
            "PaladinTurnEnd",
            "PaladinPassive"
        }
    };
}

public static partial class NewAbilityConfigs
{
    public static readonly AbilityConfig PaladinTurnEnd = new()
    {
        Id = "PaladinTurnEnd",
        DisplayName = "Holy Slam",
        Cooldown = 1,
        Description = "At turn end, deal {Damage} damage to the unit ahead.",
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
                Amount = 2
            }
        }
    };

    public static readonly AbilityConfig PaladinPassive = new()
    {
        Id = "PaladinPassive",
        DisplayName = "Steadfast",
        Unmovable = true,
        Description = "Cannot be pushed or pulled."
    };
}
