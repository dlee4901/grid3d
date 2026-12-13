using System.Collections.Generic;

public static partial class StatusConfigs
{
    public static readonly StatusConfig Frost = new()
    {
        Id = "Frost",
        DisplayName = "Frost",
        Description = "Move distance is reduced by 1 per stack. At the end of this unit's turn, lose one stack.",
        Polarity = StatusPolarity.Debuff,
        Trigger = new Trigger
        {
            On = GameEvent.TurnEnd,
            When = !Is.SourceIgnoresFrost
        },
        Effects = new List<AbilityEffect>
        {
            new StatusEffect
            {
                Relation = Occupant.Self,
                Status = "Frost",
                Amount = -1
            }
        }
    };
}
