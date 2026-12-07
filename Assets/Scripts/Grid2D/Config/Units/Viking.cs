using System.Collections.Generic;

public static partial class UnitConfigs
{
    public static readonly EntityConfig Viking = new()
    {
        Id = "Viking",
        Cost = 3,
        Health = 5,
        Abilities = new List<string> {"MoveStraight3Step", "Axe Throw", "Snack", "Enrage"}
    };
}
