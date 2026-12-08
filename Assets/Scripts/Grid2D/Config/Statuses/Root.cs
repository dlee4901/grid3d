using System.Collections.Generic;

public static partial class StatusConfigs
{
    public static readonly StatusConfig Root = new()
    {
        Id = "Root",
        DisplayName = "Root",
        Description = "This unit cannot use move abilities. At the end of this unit's turn, lose one stack.",
        Polarity = StatusPolarity.Debuff,
        PreventsMove = true,
        Trigger = new Trigger
        {
            On = GameEvent.TurnEnd
        },
        Effects = new List<AbilityEffect>
        {
            new StatusEffect
            {
                Relation = Occupant.Self,
                Status = "Root",
                Amount = -1
            }
        }
    };
}
