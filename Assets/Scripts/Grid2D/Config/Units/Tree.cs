using System.Collections.Generic;

public static partial class NewUnitConfigs
{
    public static readonly EntityConfig Tree = new()
    {
        Id = "Tree",
        DisplayName = "Tree",
        Cost = 0,
        Health = 3,
        HasFacing = false,
        IsObstacle = true,
        Abilities = new List<string>
        {
            "Unmovable",
            "TreeFall"
        }
    };
}

public static partial class NewAbilityConfigs
{
    public static readonly AbilityConfig TreeFall = new()
    {
        Id = "TreeFall",
        DisplayName = "Timber",
        Description = "1. When destroyed by an attack, fall in the attack direction (3 straight, 2 diagonal).\n2. Deal {Damage} damage to all units in line.",
        Trigger = new Trigger
        {
            On = GameEvent.Died
        },
        Effects = new List<AbilityEffect>
        {
            new TreeFallEffect
            {
                Amount = 2,
                StraightRange = 3,
                DiagonalRange = 2
            }
        }
    };
}
