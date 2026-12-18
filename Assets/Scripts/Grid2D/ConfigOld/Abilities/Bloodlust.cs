using System.Collections.Generic;

public static partial class AbilityConfigs
{
    public static readonly AbilityConfig Bloodlust = new()
    {
        Id = "Bloodlust",
        DisplayName = "Bloodlust",
        Description = "When killing a unit, gain +1 Speed.",
        Trigger = new Trigger
        {
            On = GameEvent.Died,
            Subject = Occupant.Units & ~Occupant.Self,
            When = Is.SourceIsKiller
        },
        Effects = new List<AbilityEffect>
        {
            new StatusEffect
            {
                OnCaster = true,
                Relation = Occupant.Units,
                Status = "Speed",
                Amount = 1
            }
        }
    };
}
