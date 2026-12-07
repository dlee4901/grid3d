using System.Collections.Generic;

public static partial class UnitConfigs
{
    public static readonly EntityConfig Priest = new()
    {
        Id = "Priest",
        Cost = 1,
        Health = 1,
        Abilities = new List<string> {"MoveStraight3Step"}
    };
}
