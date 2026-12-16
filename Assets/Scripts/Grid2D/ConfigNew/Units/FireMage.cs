using System.Collections.Generic;

public static partial class NewUnitConfigs
{
    public static readonly EntityConfig FireMage = new()
    {
        Id = "Fire Mage",
        DisplayName = "Fire Mage",
        Cost = 3,
        Health = 2,
        Abilities = new List<string>
        {
            "MoveOrthogonal2",
            "FireMageTurnEnd"
        }
    };
}

public static partial class NewAbilityConfigs
{
    public static readonly AbilityConfig FireMageTurnEnd = new()
    {
        Id = "FireMageTurnEnd",
        DisplayName = "Meteor",
        Cooldown = 2,
        Windup = 1,
        Description = "Winds up for 1 turn, then deals {Damage} damage in a line ahead.",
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
                Amount = 2
            }
        }
    };
}
