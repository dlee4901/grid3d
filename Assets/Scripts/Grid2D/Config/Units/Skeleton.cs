using System.Collections.Generic;

public static partial class NewUnitConfigs
{
    public static readonly EntityConfig Skeleton = new()
    {
        Id = "Skeleton",
        DisplayName = "Skeleton",
        Cost = 1,
        Health = 2,
        Abilities = new List<string>
        {
            "MoveOrthogonal2"
        }
    };
}
