using System.Collections.Generic;

public static partial class UnitConfigs
{
    public static readonly EntityConfig WindMage = new()
    {
        Id = "WindMage",
        DisplayName = "Wind Mage",
        Cost = 4,
        Health = 4,
        Abilities = new List<string>
        {
            "MoveFly",
            "WindBlast",
            "Displace",
            "Tailwind"
        }
    };
}
