using System.Collections.Generic;

public static partial class NewUnitConfigs
{
    public static readonly EntityConfig Stone = new()
    {
        Id = "Stone",
        DisplayName = "Stone",
        Cost = 0,
        Health = 5,
        HasFacing = false,
        IsObstacle = true,
        Abilities = new List<string>
        {
            "Unmovable"
        }
    };
}

public static partial class NewAbilityConfigs
{
    public static readonly AbilityConfig Unmovable = new()
    {
        Id = "Unmovable",
        DisplayName = "Unmovable",
        Description = "Cannot be pushed or pulled.",
        Unmovable = true
    };
}
