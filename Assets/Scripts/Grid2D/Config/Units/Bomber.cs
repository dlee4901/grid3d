using System.Collections.Generic;

public static partial class NewUnitConfigs
{
    public static readonly EntityConfig Bomber = new()
    {
        Id = "Bomber",
        DisplayName = "Bomber",
        Cost = 1,
        Health = 2,
        Abilities = new List<string>
        {
            "MoveOrthogonal2"
        }
    };
}
