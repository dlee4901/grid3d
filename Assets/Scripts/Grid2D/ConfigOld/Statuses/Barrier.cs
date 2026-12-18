using System.Collections.Generic;

public static partial class StatusConfigs
{
    public static readonly StatusConfig Barrier = new()
    {
        Id = "Barrier",
        DisplayName = "Barrier",
        Description = "Blocks the next instance of damage. Does not stack.",
        Counter = StatusCounter.None,
        Polarity = StatusPolarity.Buff,
        Trigger = new Trigger
        {
            On = GameEvent.DamageTaken,
            When = Is.PositiveDamage
        },
        Effects = new List<AbilityEffect>
        {
            new ModifyDamageEffect
            {
                Prevent = true
            },
            new StatusEffect
            {
                Relation = Occupant.Self,
                Status = "Barrier",
                Amount = -1
            }
        }
    };
}
