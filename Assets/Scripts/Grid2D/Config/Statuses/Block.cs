using System.Collections.Generic;

public static partial class StatusConfigs
{
    public static readonly StatusConfig Block = new()
    {
        Id = "Block",
        DisplayName = "Block",
        Description = "Absorbs damage up to the counter, reducing the counter by the amount absorbed.",
        Polarity = StatusPolarity.Buff,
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
