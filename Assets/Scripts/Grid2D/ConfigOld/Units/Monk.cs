using System.Collections.Generic;

public static partial class UnitConfigs
{
    public static readonly EntityConfig Monk = new()
    {
        Id = "Monk",
        DisplayName = "Monk",
        Cost = 1,
        Health = 4,
        Abilities = new List<string>
        {
            "MoveSlip",
            "ExtendedBlow",
            "Meditate",
            "Deflect"
        }
    };
}
