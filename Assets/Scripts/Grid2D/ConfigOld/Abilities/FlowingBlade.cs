using System.Collections.Generic;

public static partial class AbilityConfigs
{
    public static readonly AbilityConfig FlowingBlade = new()
    {
        Id = "FlowingBlade",
        DisplayName = "Flowing Blade",
        Description = "At the end of turn, if an ability was used, gain 1 stack; otherwise lose all stacks. Each stack grants +1 Strength.",
        Counter = 0,
        Auras = new List<StatusAura>
        {
            new()
            {
                Status = "Strength",
                Amount = Var.SourceCounter("FlowingBlade")
            }
        },
        Reactions = new List<Reaction>
        {
            new()
            {
                Trigger = new Trigger
                {
                    On = GameEvent.TurnEnd,
                    When = Is.SourceUsedAbilityThisTurn
                },
                Effects = new List<AbilityEffect>
                {
                    new AbilityCounterEffect
                    {
                        Relation = Occupant.Self,
                        Ability = "FlowingBlade",
                        Amount = 1
                    }
                }
            },
            new()
            {
                Trigger = new Trigger
                {
                    On = GameEvent.TurnEnd,
                    When = !Is.SourceUsedAbilityThisTurn & Var.Count > 0
                },
                Effects = new List<AbilityEffect>
                {
                    new AbilityCounterEffect
                    {
                        Relation = Occupant.Self,
                        Ability = "FlowingBlade",
                        Amount = -999
                    }
                }
            }
        }
    };
}
