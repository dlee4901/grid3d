using System.Collections.Generic;

public static partial class NewUnitConfigs
{
    public static readonly EntityConfig Devil = new()
    {
        Id = "Devil",
        DisplayName = "Devil",
        Cost = 1,
        Health = 2,
        Abilities = new List<string>
        {
            "MoveOrthogonal2"
        }
    };
}
