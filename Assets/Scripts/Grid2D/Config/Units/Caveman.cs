using System.Collections.Generic;

public static partial class NewUnitConfigs
{
    public static readonly EntityConfig Caveman = new()
    {
        Id = "Caveman",
        DisplayName = "Caveman",
        Cost = 1,
        Health = 2,
        Abilities = new List<string>
        {
            "MoveOrthogonal2"
        }
    };
}
