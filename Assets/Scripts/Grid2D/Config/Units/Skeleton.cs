using System.Collections.Generic;

public static partial class NewUnitConfigs
{
    public static readonly EntityConfig Skeleton = new()
    {
        Id = "Skeleton",
        DisplayName = "Skeleton",
        Cost = 1,
        Health = 1,
        Abilities = new List<string>
        {
            "MoveOrthogonal2",
            "SkeletonSummon",
            "SkeletonMove"
        }
    };
}

public static partial class NewAbilityConfigs
{
    public static readonly AbilityConfig March = new()
    {
        Id = "March",
        DisplayName = "March",
        Description = "Move 2 squares towards the enemy Core along the shortest path.",
        Trigger = new Trigger
        {
            On = GameEvent.TurnStart
        },
        Effects = new List<AbilityEffect>
        {
            new MoveTowardsCoreEffect
            {
                Steps = 2
            }
        }
    };

    public static readonly AbilityConfig SkeletonSummon = new()
    {
        Id = "SkeletonSummon",
        DisplayName = "Undying",
        Trigger = new Trigger
        {
            On = GameEvent.Played
        },
        Effects = new List<AbilityEffect>
        {
            new StatusEffect
            {
                Relation = Occupant.Self,
                Status = "Revive",
                Amount = 1
            }
        }
    };

    public static readonly AbilityConfig SkeletonMove = new()
    {
        Id = "SkeletonMove",
        DisplayName = "Bone Slash",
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
                Amount = 1
            }
        }
    };

    public static readonly AbilityConfig Bite = new()
    {
        Id = "Bite",
        DisplayName = "Bite",
        Trigger = new Trigger
        {
            On = GameEvent.Moved
        },
        EffectTarget = new ShapeTargeting
        {
            Shape = GridSelection.Steps(GridDirection.Orthogonal, 1),
            ApplyRangeBonus = false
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
