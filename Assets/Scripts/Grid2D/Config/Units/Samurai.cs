using System.Collections.Generic;

public static partial class NewUnitConfigs
{
    public static readonly EntityConfig Samurai = new()
    {
        Id = "Samurai",
        DisplayName = "Samurai",
        Cost = 1,
        Health = 2,
        Abilities = new List<string>
        {
            "MoveOrthogonal2"
        }
    };
}
