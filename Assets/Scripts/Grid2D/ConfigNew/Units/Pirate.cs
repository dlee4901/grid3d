using System.Collections.Generic;

public static partial class NewUnitConfigs
{
    public static readonly EntityConfig Pirate = new()
    {
        Id = "Pirate",
        DisplayName = "Pirate",
        Cost = 2,
        Health = 3,
        Abilities = new List<string>
        {
            "MoveLinear2",
            "PirateMove"
        }
    };
}

public static partial class NewAbilityConfigs
{
    public static readonly AbilityConfig PirateMove = new()
    {
        Id = "PirateMove",
        DisplayName = "Hook",
        Cooldown = 1,
        Description = "On move, pull the first unit ahead {Pull} squares.",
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
                Distance = 2,
                Pull = true
            }
        }
    };
}
