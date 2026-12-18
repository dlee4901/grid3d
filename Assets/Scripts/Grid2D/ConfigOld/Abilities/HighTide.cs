using System.Collections.Generic;

public static partial class AbilityConfigs
{
    public static readonly AbilityConfig HighTide = new()
    {
        Id = "HighTide",
        DisplayName = "High Tide",
        Description = "While standing on Wet terrain, gain +1 Strength, +1 Defense, and +1 Speed.",
        Auras = new List<StatusAura>
        {
            new()
            {
                Status = "Strength",
                Amount = 1,
                When = Is.SourceOnTerrain(TerrainType.Wet)
            },
            new()
            {
                Status = "Defense",
                Amount = 1,
                When = Is.SourceOnTerrain(TerrainType.Wet)
            },
            new()
            {
                Status = "Speed",
                Amount = 1,
                When = Is.SourceOnTerrain(TerrainType.Wet)
            }
        }
    };
}
