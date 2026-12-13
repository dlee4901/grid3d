using System.Collections.Generic;

public static partial class UnitConfigs
{
    public static readonly EntityConfig Assassin = new()
    {
        Id = "Assassin",
        DisplayName = "Assassin",
        Cost = 3,
        Health = 3,
        Abilities = new List<string>
        {
            "MoveNimble",
            "Backstab",
            "Mark for Death",
            "Bloodlust"
        }
    };
}
