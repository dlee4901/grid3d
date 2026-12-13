using System.Collections.Generic;

public static partial class UnitConfigs
{
    public static readonly EntityConfig Berserker = new()
    {
        Id = "Berserker",
        DisplayName = "Berserker",
        Cost = 3,
        Health = 4,
        Abilities = new List<string>
        {
            "MoveStraight3Step",
            "DoubleChop",
            "Axe Throw",
            "Enrage"
        }
    };
}
