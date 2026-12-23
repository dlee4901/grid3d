using System.Collections.Generic;

public static partial class NewUnitConfigs
{
    public static readonly EntityConfig Graveyard = new()
    {
        Id = "Graveyard",
        DisplayName = "Graveyard",
        Cost = 0,
        Health = 1,
        HasFacing = false,
        IsSummon = true,
        Abilities = new List<string>
        {
            "Move0",
            "GraveyardSummon"
        }
    };
}

public static partial class NewAbilityConfigs
{
    public static readonly AbilityConfig GraveyardSummon = new()
    {
        Id = "GraveyardSummon",
        DisplayName = "Rise",
        Description = "Set health to 0.",
        Windup = 2,
        Trigger = new Trigger
        {
            On = GameEvent.Summoned
        },
        EffectTarget = new ShapeTargeting
        {
            Shape = GridSelection.Steps(GridDirection.All, 0, minDistance: 0),
            ApplyRangeBonus = false
        },
        Effects = new List<AbilityEffect>
        {
            new KillEffect
            {
                Relation = Occupant.Self
            },
            new SpawnEffect
            {
                Unit = "Skeleton"
            }
        }
    };
}
