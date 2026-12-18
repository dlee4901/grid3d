using System.Collections.Generic;

public static partial class UnitConfigs
{
    public static readonly EntityConfig Devil = new()
    {
        Id = "Devil",
        DisplayName = "Devil",
        Cost = 1,
        Health = 7,
        Abilities = new List<string> { "MoveFly", "Triple Skewer", "Mind Control", "Hellfire Trail" }
    };
}
