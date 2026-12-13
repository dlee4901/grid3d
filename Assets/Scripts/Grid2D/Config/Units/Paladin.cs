using System.Collections.Generic;

public static partial class UnitConfigs
{
    public static readonly EntityConfig Paladin = new()
    {
        Id = "Paladin",
        DisplayName = "Paladin",
        Cost = 5,
        Health = 5,
        Abilities = new List<string>
        {
            "MoveStraight3Step",
            "HolyMaul",
            "Aegis",
            "Retribution"
        }
    };
}
