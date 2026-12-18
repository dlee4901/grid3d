using System.Collections.Generic;

public static partial class UnitConfigs
{
    public static readonly EntityConfig WaterMage = new()
    {
        Id = "WaterMage",
        DisplayName = "Water Mage",
        Cost = 1,
        Health = 4,
        Abilities = new List<string>
        {
            "MoveStraight3Step",
            "TidalWave",
            "BubbleBarrier",
            "HighTide"
        }
    };
}
