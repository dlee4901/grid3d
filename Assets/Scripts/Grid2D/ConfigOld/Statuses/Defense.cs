using System.Collections.Generic;

public static partial class StatusConfigs
{
    public static readonly StatusConfig Defense = new()
    {
        Id = "Defense",
        DisplayName = "Defense",
        Description = "Damage taken from abilities is reduced by the counter.",
        Counter = StatusCounter.Signed,
        Trigger = new Trigger
        {
            On = GameEvent.DamageTaken,
            When = Is.AbilityDamage & !Is.IgnoresDefense
        },
        Effects = new List<AbilityEffect>
        {
            new ModifyDamageEffect
            {
                Amount = -Var.Count
            }
        }
    };
}
