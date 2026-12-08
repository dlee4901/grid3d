using System.Collections.Generic;

public static partial class StatusConfigs
{
    public static readonly StatusConfig Strength = new()
    {
        Id = "Strength",
        DisplayName = "Strength",
        Description = "Damage dealt by this unit's abilities is modified by the counter.",
        Counter = StatusCounter.Signed,
        Trigger = new Trigger { On = GameEvent.DamageDealt, When = Is.AbilityDamage },
        Effects = new List<AbilityEffect>
        {
            new ModifyDamageEffect { Amount = Var.Count }
        }
    };
}
