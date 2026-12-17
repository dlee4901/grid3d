using System.Collections.Generic;

public static partial class NewUnitConfigs
{
    public static readonly EntityConfig Slime = new()
    {
        Id = "Slime",
        DisplayName = "Slime",
        Cost = 1,
        Health = 2,
        Abilities = new List<string>
        {
            "MoveOrthogonal2"
        }
    };
}
