using System.Collections.Generic;

public static partial class StatusConfigs
{
    public static readonly StatusConfig Root = new()
    {
        Id = "Root",
        DisplayName = "Root",
        Description = "This unit cannot use move abilities. Removed at the end of this unit's turn.",
        Counter = StatusCounter.None,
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
