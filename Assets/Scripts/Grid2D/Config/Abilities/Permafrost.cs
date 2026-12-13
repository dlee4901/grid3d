using System.Collections.Generic;

public static partial class AbilityConfigs
{
    public static readonly AbilityConfig Permafrost = new()
    {
        Id = "Permafrost",
        DisplayName = "Permafrost",
        Description = "Frost does not slow this unit or tick down. Each Frost stack increases Strength by 1.",
        CounterStatus = "Frost",
        IgnoresFrost = true,
        Auras = new List<StatusAura>
        {
            new()
            {
                Status = "Strength",
                Amount = Var.SourceStatus("Frost")
            }
        }
    };
}
