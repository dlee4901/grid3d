using System.Collections.Generic;

public static partial class StatusConfigs
{
    public static readonly StatusConfig Stun = new()
    {
        Id = "Stun",
        DisplayName = "Stun",
        Description = "This unit cannot use abilities. At the end of this unit's turn, lose one stack.",
        Polarity = StatusPolarity.Debuff,
        PreventsAct = true,
        Trigger = new Trigger
        {
            On = GameEvent.TurnEnd
        },
        Effects = new List<AbilityEffect>
        {
            new StatusEffect
            {
                Relation = Occupant.Self,
                Status = "Stun",
                Amount = -1
            }
        }
    };
}
