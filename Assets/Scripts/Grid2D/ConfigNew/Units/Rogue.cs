using System.Collections.Generic;

public static partial class NewUnitConfigs
{
    public static readonly EntityConfig Rogue = new()
    {
        Id = "Rogue",
        DisplayName = "Rogue",
        Cost = 2,
        Health = 2,
        Abilities = new List<string>
        {
            "MoveOrthogonal3",
            "RogueMove"
        }
    };
}

public static partial class NewAbilityConfigs
{
    public static readonly AbilityConfig RogueMove = new()
    {
        Id = "RogueMove",
        DisplayName = "Backstab",
        Cooldown = 1,
        Description = "On move, deal {Damage} damage to the unit directly ahead.",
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
}
