using System.Collections.Generic;

public static partial class TerrainConfigs
{
    public static readonly TerrainConfig Freezing = new()
    {
        Id = "Freezing",
        DisplayName = "Freezing",
        Description = "When a unit ends its turn on this square, apply {Frost}.",
        AppliesOnPlace = false,
        AppliesOnTurnEnd = true,
        Effects = new List<AbilityEffect>
        {
            new StatusEffect
            {
                Relation = Occupant.Self,
                Status = "Frost",
                Amount = 1
            }
        }
    };
}
