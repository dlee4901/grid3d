using System.Collections.Generic;

public static partial class NewUnitConfigs
{
    public static readonly EntityConfig Barbarian = new()
    {
        Id = "Barbarian",
        DisplayName = "Barbarian",
        Cost = 1,
        Health = 2,
        Abilities = new List<string>
        {
            "MoveOrthogonal2"
        }
    };
}
