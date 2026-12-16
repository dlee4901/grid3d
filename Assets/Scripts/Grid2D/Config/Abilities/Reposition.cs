using System.Collections.Generic;

public static partial class AbilityConfigs
{
    public static readonly AbilityConfig Reposition = new()
    {
        Id = "Reposition",
        DisplayName = "Reposition",
        Description = "On kill, this unit can move.",
        Trigger = new Trigger
        {
            On = GameEvent.Died,
            Subject = Occupant.Units & ~Occupant.Self,
            When = Is.SourceIsKiller
        },
        Effects = new List<AbilityEffect>
        {
            new GrantMoveEffect()
        }
    };
}
