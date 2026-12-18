using System.Collections.Generic;

public static partial class AbilityConfigs
{
    public static readonly AbilityConfig Sacrifice = new()
    {
        Id = "Sacrifice",
        DisplayName = "Sacrifice",
        Description = "Select a unit within 4 squares to protect with {Sacrifice}. Only one unit can be protected at a time.",
        Cooldown = 2,
        Effects = new List<AbilityEffect>
        {
            new StatusEffect
            {
                Relation = Occupant.Units & ~Occupant.Self,
                Status = "SacrificeStatus",
                DescriptionToken = "Sacrifice"
            }
        },
        Targeting = new PositionTargetingOld
        {
            SelectableArea = new GridSelection
            {
                MinDistance = 1,
                Traversals = new List<GridTraversal>
                {
                    new GridTraversal
                    {
                        Direction = GridDirection.Orthogonal,
                        Linear = false,
                        MaxDistance = 4,
                        Passthrough = Occupant.Any
                    }
                }
            }
        }
    };
}

public static partial class StatusConfigs
{
    public static readonly StatusConfig Sacrifice = new()
    {
        Id = "SacrificeStatus",
        DisplayName = "Sacrifice",
        Description = "When this unit would take damage, the unit that cast Sacrifice takes it instead. Ends if that unit dies.",
        Counter = StatusCounter.None,
        Param = StatusParam.SourceUid,
        Polarity = StatusPolarity.Buff,
        SourceAbility = "Sacrifice",
        OnePerSource = true,
        RemoveOnSourceDeath = true,
        Trigger = new Trigger
        {
            On = GameEvent.DamageTaken
        },
        Effects = new List<AbilityEffect>
        {
            new RedirectDamageEffect()
        }
    };
}
