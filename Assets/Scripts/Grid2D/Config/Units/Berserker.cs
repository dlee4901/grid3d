using System.Collections.Generic;

public static partial class NewUnitConfigs
{
    public static readonly EntityConfig Berserker = new()
    {
        Id = "Berserker",
        DisplayName = "Berserker",
        Cost = 1,
        Health = 2,
        Abilities = new List<string>
        {
            "MoveOrthogonal2"
        }
    };
}
