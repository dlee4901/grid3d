using System.Collections.Generic;

public static partial class AbilityConfigs
{
    public static readonly AbilityConfig ReadyFocus = new()
    {
        Id = "ReadyFocus",
        DisplayName = "Ready Focus",
        Description = "At end of turn, if Readied, gain 1 stack. Gain +1 Strength per stack. After using an ability, reset stacks to 0.",
        Counter = 0,
        Auras = new List<StatusAura>
        {
            new()
            {
                Status = "Strength",
                Amount = Var.SourceCounter("ReadyFocus")
            }
        },
        Reactions = new List<Reaction>
        {
            new()
            {
                Trigger = new Trigger
                {
                    On = GameEvent.TurnEnd,
                    When = Var.SourceStatus("Readied") > 0
                },
                Effects = new List<AbilityEffect>
                {
                    new AbilityCounterEffect
                    {
                        Relation = Occupant.Self,
                        Ability = "ReadyFocus",
                        Amount = 1
                    }
                }
            },
            new()
            {
                Trigger = new Trigger
                {
                    On = GameEvent.AbilityUsed,
                    When = Var.Count > 0
                },
                Effects = new List<AbilityEffect>
                {
                    new AbilityCounterEffect
                    {
                        Relation = Occupant.Self,
                        Ability = "ReadyFocus",
                        Amount = -999
                    }
                }
            }
        }
    };
}
