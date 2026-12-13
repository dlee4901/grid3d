using System.Collections.Generic;

public static partial class UnitConfigs
{
    public static readonly EntityConfig Bomb = new()
    {
        Id = "Bomb",
        DisplayName = "Bomb",
        Cost = 0,
        Health = 1,
        Abilities = new List<string>
        {
            "Explode",
            "Ticking"
        }
    };
}
