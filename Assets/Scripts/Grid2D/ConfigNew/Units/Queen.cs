using System.Collections.Generic;

public static partial class NewUnitConfigs
{
    public static readonly EntityConfig Queen = new()
    {
        Id = "Queen",
        DisplayName = "Queen",
        Cost = 1,
        Health = 2,
        Abilities = new List<string>
        {
            "MoveOrthogonal2"
        }
    };
}
