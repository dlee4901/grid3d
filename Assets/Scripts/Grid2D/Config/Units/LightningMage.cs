using System.Collections.Generic;

public static partial class UnitConfigs
{
    public static readonly EntityConfig LightningMage = new()
    {
        Id = "Lightning Mage",
        Cost = 1,
        Health = 1,
        Abilities = new List<string> {"MoveStraight3Step"}
    };
}
