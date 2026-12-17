using System.Collections.Generic;

public static partial class NewUnitConfigs
{
    public static readonly EntityConfig Sniper = new()
    {
        Id = "Sniper",
        DisplayName = "Sniper",
        Cost = 1,
        Health = 2,
        Abilities = new List<string>
        {
            "MoveOrthogonal2"
        }
    };
}
