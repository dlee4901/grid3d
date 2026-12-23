using System.Collections.Generic;

public static partial class NewUnitConfigs
{
    public static readonly EntityConfig Stone = new()
    {
        Id = "Stone",
        DisplayName = "Stone",
        Cost = 0,
        Health = 3,
        HasFacing = false,
        IsSummon = true,
        Abilities = new List<string>
        {
            "Move0"
        }
    };
}

public static partial class NewAbilityConfigs
{
    public static readonly AbilityConfig Unmovable = new()
    {
        Id = "Unmovable",
        DisplayName = "Unmovable",
        Description = "Cannot be moved.",
        Unmovable = true
    };
}
