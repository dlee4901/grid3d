using System.Collections.Generic;

public static partial class UnitConfigs
{
    public static readonly EntityConfig FireMage = new()
    {
        Id = "Fire Mage",
        DisplayName = "Fire Mage",
        Cost = 1,
        Health = 4,
        Abilities = new List<string> {"MoveStraight3Step", "Fireball", "Incinerate", "Blaze"}
    };
}
