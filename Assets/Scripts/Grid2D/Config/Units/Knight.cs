using System.Collections.Generic;

public static partial class NewUnitConfigs
{
    public static readonly EntityConfig Knight = new()
    {
        Id = "Knight",
        DisplayName = "Knight",
        Cost = 3,
        Health = 2,
        Abilities = new List<string>
        {
            "MoveOrthogonal3",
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
        DisplayName = "Shield Bash",
        Description = "Gain Shield.",
        Trigger = new Trigger
        {
            On = GameEvent.Played
        },
        Steps = new List<EffectStep>
        {
            new EffectStep
            {
                Target = new ShapeTargeting
                {
                    Shape = GridSelection.Steps(GridDirection.All, 0, minDistance: 0),
                    ApplyRangeBonus = false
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
            },
            new EffectStep
            {
                Target = new ShapeTargeting
                {
                    Shape = GridSelection.Ray(GridDirection.North, 1)
                },
                Effects = new List<AbilityEffect>
                {
                    new PushEffect
                    {
                        Relation = Occupant.Occupied & ~Occupant.Self,
                        Distance = 1
                    }
                }
            }
        }
    };

    public static readonly AbilityConfig KnightMove = new()
    {
        Id = "KnightMove",
        DisplayName = "Strike",
        Trigger = new Trigger
        {
            On = GameEvent.Moved
        },
        EffectTarget = new ShapeTargeting
        {
            Shape = GridSelection.Ray(GridDirection.North, 1)
        },
        Effects = new List<AbilityEffect>
        {
            new DamageEffect
            {
                Relation = Occupant.Occupied & ~Occupant.Self,
                Amount = 2
            }
        }
    };
}
