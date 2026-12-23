using System.Collections.Generic;

public static partial class NewUnitConfigs
{
    public static readonly EntityConfig SkeletonSpawner = new()
    {
        Id = "SkeletonSpawner",
        DisplayName = "Skeleton Spawner",
        Cost = 5,
        Health = 3,
        HasFacing = true,
        OpeningHand = true,
        Abilities = new List<string>
        {
            "Move0",
            "SkeletonSpawnerTurnEnd"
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
}
