using System.Collections.Generic;

public static partial class NewUnitConfigs
{
    public static readonly EntityConfig SkeletonSpawner = new()
    {
        Id = "SkeletonSpawner",
        DisplayName = "Skeleton Spawner",
        Cost = 7,
        Health = 3,
        HasFacing = true,
        OpeningHand = true,
        Abilities = new List<string>
        {
            "SkeletonSpawnerTurnEnd",
            "Unmovable"
        }
    };

    public static readonly EntityConfig SlimeSpawner = new()
    {
        Id = "SlimeSpawner",
        DisplayName = "Slime Spawner",
        Cost = 3,
        Health = 4,
        HasFacing = true,
        OpeningHand = true,
        Abilities = new List<string>
        {
            "Unmovable",
            "SlimeSpawnerTurnStart"
        }
    };

    public static readonly EntityConfig BatSpawner = new()
    {
        Id = "BatSpawner",
        DisplayName = "Bat Spawner",
        Cost = 3,
        Health = 4,
        HasFacing = true,
        OpeningHand = true,
        Abilities = new List<string>
        {
            "Unmovable",
            "BatSpawnerTurnStart"
        }
    };
}

public static partial class NewAbilityConfigs
{
    public static readonly AbilityConfig SkeletonSpawnerTurnEnd = new()
    {
        Id = "SkeletonSpawnerTurnEnd",
        DisplayName = "Spawn Skeleton",
        Windup = 1,
        Trigger = new Trigger
        {
            On = GameEvent.TurnEnd
        },
        EffectTarget = new ShapeTargeting
        {
            Shape = GridSelection.Ray(GridDirection.North, 1),
            ApplyRangeBonus = false
        },
        Effects = new List<AbilityEffect>
        {
            new SpawnEffect
            {
                Unit = "Skeleton"
            }
        }
    };

    public static readonly AbilityConfig SlimeSpawnerTurnStart = new()
    {
        Id = "SlimeSpawnerTurnStart",
        DisplayName = "Spawn Slime",
        Trigger = new Trigger
        {
            On = GameEvent.TurnStart
        },
        EffectTarget = new ShapeTargeting
        {
            Shape = GridSelection.Ray(GridDirection.North, 1),
            ApplyRangeBonus = false
        },
        Effects = new List<AbilityEffect>
        {
            new SpawnEffect
            {
                Unit = "Slime"
            }
        }
    };

    public static readonly AbilityConfig BatSpawnerTurnStart = new()
    {
        Id = "BatSpawnerTurnStart",
        DisplayName = "Spawn Bat",
        Trigger = new Trigger
        {
            On = GameEvent.TurnStart
        },
        EffectTarget = new ShapeTargeting
        {
            Shape = GridSelection.Ray(GridDirection.North, 1),
            ApplyRangeBonus = false
        },
        Effects = new List<AbilityEffect>
        {
            new SpawnEffect
            {
                Unit = "Bat"
            }
        }
    };
}
