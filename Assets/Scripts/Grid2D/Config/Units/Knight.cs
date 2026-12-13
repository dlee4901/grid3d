using System.Collections.Generic;

public static partial class UnitConfigs
{
    public static readonly EntityConfig Knight = new()
    {
        Id = "Knight",
        DisplayName = "Knight",
        Cost = 4,
        Health = 5,
        Abilities = new List<string> {"MoveStraight3Step", "Sword Slash", "Shield Bash", "Armored"}
    };
}
