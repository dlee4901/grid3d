using System.Collections.Generic;

public static partial class NewUnitConfigs
{
    public static readonly EntityConfig Core = new()
    {
        Id = "Core",
        DisplayName = "Core",
        Cost = 0,
        Health = 15,
        HasFacing = false,
        Abilities = new List<string>
        {
            "CoreDeath",
            "CorePassive",
            "CoreSummonBlock",
            "CoreSummonRange"
        }
    };
}

public static partial class NewAbilityConfigs
{
    public static readonly AbilityConfig CoreDeath = new()
    {
        Id = "CoreDeath",
        DisplayName = "Core Collapse",
        Description = "1. Lose the game.",
        Trigger = new Trigger
        {
            On = GameEvent.Died
        },
        EffectTarget = new ShapeTargeting
        {
            Shape = GridSelection.Steps(GridDirection.Orthogonal, 0, minDistance: 0),
            ApplyRangeBonus = false
        },
        Effects = new List<AbilityEffect>
        {
            new LoseGameEffect()
        }
    };

    public static readonly AbilityConfig CorePassive = new()
    {
        Id = "CorePassive",
        DisplayName = "Anchored Core",
        Description = "1. Cannot be targeted by allies.\n2. Cannot be moved.",
        UntargetableByAllies = true,
        Unmovable = true
    };

    public static readonly AbilityConfig CoreSummonBlock = new()
    {
        Id = "CoreSummonBlock",
        DisplayName = "Core Ward",
        Description = "Enemies cannot be summoned in this range.",
        BlocksEnemySummon = true,
        EffectTarget = new ShapeTargeting
        {
            Shape = GridSelection.Steps(GridDirection.All, 2),
            ApplyRangeBonus = false
        }
    };

    public static readonly AbilityConfig CoreSummonRange = new()
    {
        Id = "CoreSummonRange",
        DisplayName = "Sanctuary",
        Description = "Allies can be summoned in this range. Range increases by 1 at the start of each turn.",
        AllowsAllySummon = true,
        EffectTarget = new ShapeTargeting
        {
            Shape = GridSelection.Steps(GridDirection.All, 2),
            DistanceBonus = Var.RoundsElapsed,
            ApplyRangeBonus = false
        }
    };
}
