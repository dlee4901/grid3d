using System.Collections.Generic;

public static partial class NewUnitConfigs
{
    public static readonly EntityConfig Monk = new()
    {
        Id = "Monk",
        DisplayName = "Monk",
        Cost = 1,
        Health = 2,
        Abilities = new List<string>
        {
            "MoveOrthogonal2"
        }
    };
}
