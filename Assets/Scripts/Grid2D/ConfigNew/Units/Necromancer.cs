using System.Collections.Generic;

public static partial class NewUnitConfigs
{
    public static readonly EntityConfig Necromancer = new()
    {
        Id = "Necromancer",
        DisplayName = "Necromancer",
        Cost = 1,
        Health = 2,
        Abilities = new List<string>
        {
            "MoveOrthogonal2"
        }
    };
}
