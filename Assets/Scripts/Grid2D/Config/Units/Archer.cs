using System.Collections.Generic;

public static partial class NewUnitConfigs
{
    public static readonly EntityConfig Archer = new()
    {
        Id = "Archer",
        DisplayName = "Archer",
        Cost = 1,
        Health = 2,
        Abilities = new List<string>
        {
            "MoveOrthogonal2"
        }
    };
}
