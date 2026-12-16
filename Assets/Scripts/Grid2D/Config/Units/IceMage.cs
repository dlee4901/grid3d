using System.Collections.Generic;

public static partial class UnitConfigs
{
    public static readonly EntityConfig IceMage = new()
    {
        Id = "IceMage",
        DisplayName = "Ice Mage",
        Cost = 1,
        Health = 4,
        Abilities = new List<string>
        {
            "MoveStraight3Step",
            "Blizzard",
            "FlashFreeze",
            "Permafrost"
        }
    };
}
