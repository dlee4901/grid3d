using System.Collections.Generic;

public static partial class NewUnitConfigs
{
    public static readonly EntityConfig Rogue = new()
    {
        Id = "Rogue",
        DisplayName = "Rogue",
        Cost = 2,
        Health = 1,
        Abilities = new List<string>
        {
            "MoveNimbleOrthogonal3",
            "RogueSummon",
            "RogueMove"
        }
    };
}

public static partial class NewAbilityConfigs
{
    public static readonly AbilityConfig RogueSummon = new()
    {
        Id = "RogueSummon",
        DisplayName = "Crippling Throw",
        Trigger = new Trigger
        {
            On = GameEvent.Played
        },
        EffectTarget = new ShapeTargeting
        {
            Shape = GridSelection.Ray(GridDirection.North, 2),
            MaxHits = 1
        },
        Effects = new List<AbilityEffect>
        {
            new StatusEffect
            {
                Relation = Occupant.Occupied & ~Occupant.Self,
                Status = "Root",
                Amount = 1
            }
        }
    };

    public static readonly AbilityConfig RogueMove = new()
    {
        Id = "RogueMove",
        DisplayName = "Backstab",
        Trigger = new Trigger
        {
            On = GameEvent.Moved
        },
        EffectTarget = new SeekTargeting
        {
            Range = GridSelection.Ray(GridDirection.Orthogonal, 1),
            Filter = Occupant.Hostile,
            Rule = SeekTargeting.SeekRule.LowestHealth
        },
        Effects = new List<AbilityEffect>
        {
            new DamageEffect
            {
                Relation = Occupant.Hostile,
                Amount = 1
            }
        }
    };
}
