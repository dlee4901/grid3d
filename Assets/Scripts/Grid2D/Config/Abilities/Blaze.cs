using System.Collections.Generic;

public static partial class AbilityConfigs
{
    public static readonly AbilityConfig Blaze = new()
    {
        Id = "Blaze",
        DisplayName = "Blaze",
        Description = "Burn does not affect this unit. Each Burn stack increases Strength by 1.",
        CounterStatus = "Burn",
        Auras = new List<StatusAura>
        {
            new()
            {
                Status = "Strength",
                Amount = Var.SourceStatus("Burn")
            }
        },
        Reactions = new List<Reaction>
        {
            new()
            {
                Trigger = new Trigger
                {
                    On = GameEvent.DamageTaken,
                    When = Is.DamageFrom("Burn")
                },
                Effects = new List<AbilityEffect>
                {
                    new ModifyDamageEffect
                    {
                        Prevent = true
                    }
                }
            }
        }
    };
}
