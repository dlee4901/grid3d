using System.Collections.Generic;

public static partial class UnitConfigs
{
    public static readonly EntityConfig Boxer = new()
    {
        Id = "Boxer",
        DisplayName = "Boxer",
        Cost = 1,
        Health = 1,
        Abilities = new List<string> {"MoveStraight3Step"}
    };
}
