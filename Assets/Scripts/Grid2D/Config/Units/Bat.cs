using System.Collections.Generic;

public static partial class NewUnitConfigs
{
    public static readonly EntityConfig Bat = new()
    {
        Id = "Bat",
        DisplayName = "Bat",
        Cost = 0,
        Health = 1,
        Abilities = new List<string>
        {
            "Flying",
            "March",
            "Bite"
        }
    };
}

public static partial class NewAbilityConfigs
{
    public static readonly AbilityConfig Flying = new()
    {
        Id = "Flying",
        DisplayName = "Flying",
        Description = "Moves over Water and Chasms.",
        Flying = true
    };
}
