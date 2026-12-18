using System.Collections.Generic;

public static partial class AbilityConfigs
{
    public static readonly AbilityConfig Armored = new()
    {
        Id = "Armored",
        DisplayName = "Armored",
        Description = "This unit has +1 Defense.",
        Auras = new List<StatusAura>
        {
            new()
            {
                Status = "Defense",
                Amount = 1
            }
        }
    };
}
