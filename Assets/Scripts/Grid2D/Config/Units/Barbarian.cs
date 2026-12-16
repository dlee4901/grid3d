using System.Collections.Generic;

public static partial class UnitConfigs
{
    public static readonly EntityConfig Barbarian = new()
    {
        Id = "Barbarian",
        DisplayName = "Barbarian",
        Cost = 1,
        Health = 5,
        Abilities = new List<string>
        {
            "MoveStraight3Step",
            "SpinningCharge",
            "AxeSweep",
            "Unstoppable"
        }
    };
}
