using System.Collections.Generic;

public static partial class UnitConfigs
{
    public static readonly EntityConfig Samurai = new()
    {
        Id = "Samurai",
        DisplayName = "Samurai",
        Cost = 1,
        Health = 4,
        Abilities = new List<string>
        {
            "MoveStraight3Step",
            "DashCut",
            "WhirlwindSlash",
            "FlowingBlade"
        }
    };
}
