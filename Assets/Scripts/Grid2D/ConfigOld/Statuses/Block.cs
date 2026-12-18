using System.Collections.Generic;

public static partial class StatusConfigs
{
    public static readonly StatusConfig Block = new()
    {
        Id = "Block",
        DisplayName = "Block",
        Description = "When this unit takes damage, absorb up to the counter for the rest of the turn, then remove at the end of the turn.",
        Polarity = StatusPolarity.Buff,
        ExpireAfterTriggered = true,
        Trigger = new Trigger
        {
            On = GameEvent.DamageTaken,
            When = Is.PositiveDamage
        },
        Effects = new List<AbilityEffect>
        {
            new AbsorbDamageEffect()
        }
    };
}
