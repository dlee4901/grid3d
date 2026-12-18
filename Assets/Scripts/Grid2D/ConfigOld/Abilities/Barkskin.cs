using System.Collections.Generic;

public static partial class AbilityConfigs
{
    public static readonly AbilityConfig Barkskin = new()
    {
        Id = "Barkskin",
        DisplayName = "Barkskin",
        Description = "Immune to Thorns damage. At end of turn, if standing on Thorns, gain 3 {Block}.",
        ImmuneTerrain = TerrainType.Thorns,
        Trigger = new Trigger
        {
            On = GameEvent.TurnEnd,
            When = Is.SourceOnTerrain(TerrainType.Thorns)
        },
        Effects = new List<AbilityEffect>
        {
            new StatusEffect
            {
                Relation = Occupant.Self,
                Status = "Block",
                Amount = 3
            }
        }
    };
}
