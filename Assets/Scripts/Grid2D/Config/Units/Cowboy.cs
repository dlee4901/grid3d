using System.Collections.Generic;

public static partial class UnitConfigs
{
    public static readonly EntityConfig Cowboy = new()
    {
        Id = "Cowboy",
        DisplayName = "Cowboy",
        Cost = 1,
        Health = 3,
        Abilities = new List<string> { "MoveStraight3Step", "Quickdraw", "Triple Shot", "Six Shooter" }
    };
}
