using System.Collections.Generic;

public static partial class NewUnitConfigs
{
    public static readonly EntityConfig LightningMage = new()
    {
        Id = "LightningMage",
        DisplayName = "Lightning Mage",
        Cost = 4,
        Health = 2,
        Abilities = new List<string>
        {
            "MoveLinearPhaseOrthogonal3",
            "LightningMageMove"
        }
    };
}

public static partial class NewAbilityConfigs
{
    private static readonly GridSelection LightningSpreadStart = GridSelection.Ray(GridDirection.Orthogonal, 1);

    public static readonly AbilityConfig LightningMageMove = new()
    {
        Id = "LightningMageMove",
        DisplayName = "Arc Flash",
        Description = "Damage chains to orthogonally adjacent entities and water terrain.",
        Trigger = new Trigger
        {
            On = GameEvent.Moved
        },
        Effects = new List<AbilityEffect>
        {
            new SpreadDamageEffect
            {
                Amount = 1,
                StartShape = LightningSpreadStart,
                SpreadEntities = true,
                SpreadTerrain = TerrainType.Water
            }
        }
    };
}
