using System.Collections.Generic;

public static partial class UnitConfigs
{
    public static readonly EntityConfig Priest = new()
    {
        Id = "Priest",
        DisplayName = "Priest",
        Cost = 1,
        Health = 4,
        Abilities = new List<string>
        {
            "MoveStraight3Step",
            "Bless",
            "Purify",
            "Sanctuary"
        }
    };
}
