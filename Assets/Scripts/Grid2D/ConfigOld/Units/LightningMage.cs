using System.Collections.Generic;

public static partial class UnitConfigs
{
    public static readonly EntityConfig LightningMage = new()
    {
        Id = "LightningMage",
        DisplayName = "Lightning Mage",
        Cost = 1,
        Health = 4,
        Abilities = new List<string>
        {
            "MoveStraight3Step",
            "ArcFlash",
            "ChainLightning",
            "StaticCharge"
        }
    };
}
