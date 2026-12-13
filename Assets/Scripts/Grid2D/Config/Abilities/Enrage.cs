using System.Collections.Generic;

public static partial class AbilityConfigs
{
    public static readonly AbilityConfig Enrage = new()
    {
        Id = "Enrage",
        DisplayName = "Enrage",
        Description = "On damage taken, gain +1 Strength and +1 Speed.",
        Trigger = new Trigger
        {
            On = GameEvent.HealthReduced
        },
        Effects = new List<AbilityEffect>
        {
            new StatusEffect
            {
                Relation = Occupant.Self,
                Status = "Strength",
                Amount = 1
            },
            new StatusEffect
            {
                Relation = Occupant.Self,
                Status = "Speed",
                Amount = 1
            }
        }
    };
}
