using System.Collections.Generic;

public static partial class UnitConfigs
{
    public static readonly EntityConfig Rogue = new()
    {
        Id = "Rogue",
        DisplayName = "Rogue",
        Cost = 2,
        Health = 3,
        Abilities = new List<string>
        {
            "MoveNimble",
            "ExposingShot",
            "BolaSnare",
            "Adaptable"
        }
    };
}
