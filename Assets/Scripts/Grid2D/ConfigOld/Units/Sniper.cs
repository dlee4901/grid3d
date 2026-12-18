using System.Collections.Generic;

public static partial class UnitConfigs
{
    public static readonly EntityConfig Sniper = new()
    {
        Id = "Sniper",
        DisplayName = "Sniper",
        Cost = 1,
        Health = 4,
        Abilities = new List<string>
        {
            "MoveStraight2Step",
            "SniperShot",
            "ReadyAim",
            "ReadyFocus"
        }
    };
}
