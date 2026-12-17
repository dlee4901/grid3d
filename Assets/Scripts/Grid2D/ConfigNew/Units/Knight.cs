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
            "MoveOrthogonal3",
            "KnightSummon",
            "KnightMove",
            "KnightTurnEnd"
        }
    };
}

public static partial class NewAbilityConfigs
{
    public static readonly AbilityConfig KnightSummon = new()
    {
        Id = "KnightSummon",
        DisplayName = "Shockwave",
        Description = "On summon, deal {Damage} damage to surrounding units.",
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
                        Direction = GridDirection.All,
                        Linear = false,
                        MaxDistance = 1,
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
        EffectTarget = new AreaTargeting
        {
            Shape = new GridSelection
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

    public static readonly AbilityConfig KnightTurnEnd = new()
    {
        Id = "KnightTurnEnd",
        DisplayName = "Guard",
        Description = "At the end of turn, gain {Shield} facing forward.",
        Trigger = new Trigger
        {
            On = GameEvent.TurnEnd
        },
        Effects = new List<AbilityEffect>
        {
            new StatusEffect
            {
                Relation = Occupant.Self,
                Status = "Shield",
                Amount = 1
            }
        }
    };
}
