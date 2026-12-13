using System.Collections.Generic;

public static partial class UnitConfigs
{
    public static readonly EntityConfig EarthMage = new()
    {
        Id = "EarthMage",
        DisplayName = "Earth Mage",
        Cost = 4,
        Health = 4,
        Abilities = new List<string>
        {
            "MoveStraight3Step",
            "StoneWall",
            "RollingBoulder",
            "Grounded"
        }
    };
}
