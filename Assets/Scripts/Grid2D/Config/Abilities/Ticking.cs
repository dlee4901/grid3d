using System.Collections.Generic;

public static partial class AbilityConfigs
{
    public static readonly AbilityConfig Ticking = new()
    {
        Id = "Ticking",
        DisplayName = "Ticking",
        Description = "At the end of turn, reduce counter by 1. When counter reaches 0, detonate.",
        Counter = 3,
        Trigger = new Trigger
        {
            On = GameEvent.TurnEnd
        },
        Effects = new List<AbilityEffect>
        {
            new AbilityCounterEffect
            {
                Relation = Occupant.Self,
                Ability = "Ticking",
                Amount = -1
            },
            new KillEffect
            {
                Relation = Occupant.Self,
                When = Var.SourceCounter("Ticking") <= 0
            }
        }
    };
}
