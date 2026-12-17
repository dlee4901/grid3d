using System.Collections.Generic;

public static partial class NewUnitConfigs
{
    public static readonly EntityConfig Priest = new()
    {
        Id = "Priest",
        DisplayName = "Priest",
        Cost = 1,
        Health = 2,
        Abilities = new List<string>
        {
            "MoveOrthogonal2"
        }
    };
}
