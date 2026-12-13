using System.Collections.Generic;

public static partial class UnitConfigs
{
    public static readonly EntityConfig Pirate = new()
    {
        Id = "Pirate",
        DisplayName = "Pirate",
        Cost = 2,
        Health = 3,
        Abilities = new List<string>
        {
            "MoveStraight3Step",
            "CutlassSlash",
            "PistolShot",
            "XMarksTheSpot"
        }
    };
}
