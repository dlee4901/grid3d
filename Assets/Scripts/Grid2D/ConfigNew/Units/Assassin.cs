using System.Collections.Generic;

public static partial class NewUnitConfigs
{
    public static readonly EntityConfig Assassin = new()
    {
        Id = "Assassin",
        DisplayName = "Assassin",
        Cost = 1,
        Health = 2,
        Abilities = new List<string>
        {
            "MoveOrthogonal2"
        }
    };
}
