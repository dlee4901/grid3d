using System.Collections.Generic;

public static partial class UnitConfigs
{
    public static readonly EntityConfig Angel = new()
    {
        Id = "Angel",
        DisplayName = "Angel",
        Cost = 7,
        Health = 7,
        Abilities = new List<string> { "MoveFly", "Smite", "Divine Blessing", "Guardian Angel" }
    };
}
