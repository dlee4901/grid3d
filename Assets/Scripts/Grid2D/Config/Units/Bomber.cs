using System.Collections.Generic;

public static partial class UnitConfigs
{
    public static readonly EntityConfig Bomber = new()
    {
        Id = "Bomber",
        DisplayName = "Bomber",
        Cost = 3,
        Health = 3,
        Abilities = new List<string>
        {
            "MoveStraight3Step",
            "ThrowBomb",
            "DetonateBomb",
            "HiddenBomb"
        }
    };
}
