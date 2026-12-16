using System.Collections.Generic;

public static partial class UnitConfigs
{
    public static readonly EntityConfig Archer = new()
    {
        Id = "Archer",
        DisplayName = "Archer",
        Cost = 1,
        Health = 3,
        Abilities = new List<string>
        {
            "MoveStraight3Step",
            "PiercingShot",
            "Multishot",
            "Reposition"
        }
    };
}
