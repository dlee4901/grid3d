using System.Collections.Generic;

public static partial class NewUnitConfigs
{
    public static readonly EntityConfig Bomber = new()
    {
        Id = "Bomber",
        DisplayName = "Bomber",
        Cost = 3,
        Health = 1,
        Abilities = new List<string>
        {
            "MoveOrthogonal2",
            "BomberTurnEnd",
            "BomberDeath"
        }
    };
}

public static partial class NewAbilityConfigs
{
    public static readonly AbilityConfig BomberTurnEnd = new()
    {
        Id = "BomberTurnEnd",
        DisplayName = "Lob Bomb",
        Cooldown = 2,
        Warmup = 1,
        Description = "At turn end, deal {Damage} damage in a forward cone.",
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
                    Direction = GridDirection.NorthCone,
                    Linear = false,
                    MaxDistance = 2,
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

    public static readonly AbilityConfig BomberDeath = new()
    {
        Id = "BomberDeath",
        DisplayName = "Blast",
        Description = "On death, deal {Damage} damage to all surrounding units.",
        Trigger = new Trigger
        {
            On = GameEvent.Died
        },
        Area = new GridSelection
        {
            MinDistance = 1,
            Traversals = new List<GridTraversal>
            {
                new GridTraversal
                {
                    Direction = GridDirection.All,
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
