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
        Trigger = new Trigger
        {
            On = GameEvent.TurnEnd
        },
        Steps = new List<EffectStep>
        {
            new EffectStep
            {
                Target = new ShapeTargeting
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
            },
            new EffectStep
            {
                Target = new ShapeTargeting
                {
                    Shape = GridSelection.Steps(GridDirection.All, 0, minDistance: 0),
                    ApplyRangeBonus = false
                },
                Effects = new List<AbilityEffect>
                {
                    new DamageEffect
                    {
                        Relation = Occupant.Self,
                        Amount = 1,
                        IgnoreDefense = true
                    }
                }
            }
        }
    };
}
