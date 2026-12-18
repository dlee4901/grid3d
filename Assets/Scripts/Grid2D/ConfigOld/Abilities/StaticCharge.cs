using System.Collections.Generic;

public static partial class AbilityConfigs
{
    public static readonly AbilityConfig StaticCharge = new()
    {
        Id = "StaticCharge",
        DisplayName = "Static Charge",
        Description = "Whenever moving, gain 1 stack. Your next instance of damage dealt deals that much additional damage and resets stacks.",
        Counter = 0,
        Reactions = new List<Reaction>
        {
            new()
            {
                Trigger = new Trigger
                {
                    On = GameEvent.Moved
                },
                Effects = new List<AbilityEffect>
                {
                    new AbilityCounterEffect
                    {
                        Relation = Occupant.Self,
                        Ability = "StaticCharge",
                        Amount = 1
                    }
                }
            },
            new()
            {
                Trigger = new Trigger
                {
                    On = GameEvent.DamageDealt,
                    When = Var.Count > 0
                },
                Effects = new List<AbilityEffect>
                {
                    new ModifyDamageEffect
                    {
                        Relation = Occupant.Self,
                        Amount = Var.Count
                    },
                    new AbilityCounterEffect
                    {
                        Relation = Occupant.Self,
                        Ability = "StaticCharge",
                        Amount = -999
                    }
                }
            }
        }
    };
}
