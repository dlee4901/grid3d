using System.Collections.Generic;

public static partial class NewUnitConfigs
{
    public static readonly EntityConfig Druid = new()
    {
        Id = "Druid",
        DisplayName = "Druid",
        Cost = 1,
        Health = 2,
        Abilities = new List<string>
        {
            "MoveOrthogonal2"
        }
    };
}
