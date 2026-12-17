using System.Collections.Generic;

public static partial class NewUnitConfigs
{
    public static readonly EntityConfig King = new()
    {
        Id = "King",
        DisplayName = "King",
        Cost = 1,
        Health = 2,
        Abilities = new List<string>
        {
            "MoveOrthogonal2"
        }
    };
}
