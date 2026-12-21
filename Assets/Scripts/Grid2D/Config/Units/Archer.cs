using System.Collections.Generic;

public static partial class NewUnitConfigs
{
    public static readonly EntityConfig Archer = new()
    {
        Id = "Archer",
        DisplayName = "Archer",
        Cost = 2,
        Health = 1,
        Abilities = new List<string>
        {
            "MoveOrthogonal3",
            "ArcherSummon",
            "ArcherMove"
        }
    };
}

public static partial class NewAbilityConfigs
{
    public static readonly AbilityConfig ArcherSummon = new()
    {
        Id = "ArcherSummon",
        DisplayName = "Piercing Shot",
        Trigger = new Trigger
        {
            On = GameEvent.Played
        },
        EffectTarget = new ShapeTargeting
        {
            Shape = GridSelection.Ray(GridDirection.North, 3),
            MaxHits = 1
        },
        Effects = new List<AbilityEffect>
        {
            new DamageEffect
            {
                Relation = Occupant.Occupied & ~Occupant.Self,
                Amount = 1
            }
        }
    };

    public static readonly AbilityConfig ArcherMove = new()
    {
        Id = "ArcherMove",
        DisplayName = "Quick Shot",
        Trigger = new Trigger
        {
            On = GameEvent.Moved
        },
        EffectTarget = new ShapeTargeting
        {
            Shape = GridSelection.Ray(GridDirection.North, 3),
            MaxHits = 1
        },
        Effects = new List<AbilityEffect>
        {
            new DamageEffect
            {
                Relation = Occupant.Occupied & ~Occupant.Self,
                Amount = 1
            }
        }
    };
}
