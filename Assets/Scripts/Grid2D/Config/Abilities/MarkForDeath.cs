using System.Collections.Generic;

public static partial class AbilityConfigs
{
    public static readonly AbilityConfig MarkForDeath = new()
    {
        Id = "Mark for Death",
        DisplayName = "Mark for Death",
        Description = "Give a unit within 4 squares {MarkForDeath}. Only one unit can be marked at a time.",
        Cooldown = 2,
        Effects = new List<AbilityEffect>
        {
            new StatusEffect
            {
                Relation = Occupant.Units & ~Occupant.Self,
                Status = "MarkForDeathStatus",
                DescriptionToken = "MarkForDeath"
            }
        },
        Targeting = new PositionTargetingOld
        {
            SelectableArea = new GridSelection
            {
                MinDistance = 1,
                Traversals = new List<GridTraversal>
                {
                    new GridTraversal { Direction = GridDirection.Orthogonal, Linear = false, MaxDistance = 4, Passthrough = Occupant.Any }
                }
            }
        }
    };
}

public static partial class StatusConfigs
{
    public static readonly StatusConfig MarkForDeath = new()
    {
        Id = "MarkForDeathStatus",
        DisplayName = "Mark for Death",
        Description = "When the unit that marked this unit deals ability damage to it, this unit dies. Removed if the marker dies.",
        Counter = StatusCounter.None,
        Param = StatusParam.SourceUid,
        Polarity = StatusPolarity.Debuff,
        SourceAbility = "Mark for Death",
        OnePerSource = true,
        RemoveOnSourceDeath = true,
        Reactions = new List<Reaction>
        {
            new()
            {
                Trigger = new Trigger
                {
                    On = GameEvent.HealthReduced,
                    When = Is.AbilityDamage & Is.FromStatusSource
                },
                Effects = new List<AbilityEffect>
                {
                    new KillEffect
                    {
                        Relation = Occupant.Self
                    }
                }
            }
        }
    };
}
