using System.Collections.Generic;

public static partial class NewUnitConfigs
{
    public static readonly EntityConfig Paladin = new()
    {
        Id = "Paladin",
        DisplayName = "Paladin",
        Cost = 1,
        Health = 2,
        Abilities = new List<string>
        {
            "MoveOrthogonal2"
        }
    };
}
