using System.Collections.Generic;

public static partial class AbilityConfigs
{
    public static readonly AbilityConfig HellfireTrail = new()
    {
        Id = "Hellfire Trail",
        DisplayName = "Hellfire Trail",
        Description = "When this unit moves, apply {Burning} to empty squares it leaves.",
        Trigger = new Trigger
        {
            On = GameEvent.TileLeft
        },
        Effects = new List<AbilityEffect>
        {
            new TerrainEffect
            {
                Relation = Occupant.Empty,
                Terrain = TerrainType.Burning,
                Rounds = 3
            }
        }
    };
}
