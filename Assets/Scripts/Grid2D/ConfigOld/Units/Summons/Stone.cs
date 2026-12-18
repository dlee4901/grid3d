using System.Collections.Generic;

public static partial class UnitConfigs
{
    public static readonly EntityConfig Stone = new()
    {
        Id = "Stone",
        DisplayName = "Stone",
        Cost = 0,
        Health = 5,
        HasFacing = false,
        Neutral = true,
        Abilities = new List<string>
        {
            "Unmovable"
        }
    };
}
