using System.Collections.Generic;

public static partial class NewUnitConfigs
{
    public static readonly EntityConfig Farmer = new()
    {
        Id = "Farmer",
        DisplayName = "Farmer",
        Cost = 1,
        Health = 2,
        Abilities = new List<string>
        {
            "MoveOrthogonal2"
        }
    };
}
