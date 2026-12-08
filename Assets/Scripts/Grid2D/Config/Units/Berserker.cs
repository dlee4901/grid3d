using System.Collections.Generic;

public static partial class UnitConfigs
{
    public static readonly EntityConfig Berserker = new()
    {
        Id = "Berserker",
        Cost = 3,
        Health = 5,
        Abilities = new List<string> {"MoveStraight3Step", "Axe Throw", "Snack", "Enrage"}
    };
}
