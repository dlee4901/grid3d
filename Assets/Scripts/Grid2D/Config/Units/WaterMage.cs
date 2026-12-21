using System.Collections.Generic;

public static partial class NewUnitConfigs
{
    public static readonly EntityConfig WaterMage = new()
    {
        Id = "WaterMage",
        DisplayName = "Water Mage",
        Cost = 4,
        Health = 2,
        Abilities = new List<string>
        {
            "MoveOrthogonalUnlimited",
            "WaterMageSummon",
            "WaterMageMove",
            "WaterMagePassive"
        }
    };
}

public static partial class NewAbilityConfigs
{
    public static readonly AbilityConfig WaterMageSummon = new()
    {
        Id = "WaterMageSummon",
        DisplayName = "Flood",
        Trigger = new Trigger
        {
            On = GameEvent.Played
        },
        EffectTarget = new ShapeTargeting
        {
            Shape = GridSelection.Steps(GridDirection.All, 0, minDistance: 0),
            ApplyRangeBonus = false
        },
        Effects = new List<AbilityEffect>
        {
            new SetTerrainEffect
            {
                Terrain = TerrainType.Water
            }
        }
    };

    public static readonly AbilityConfig WaterMageMove = new()
    {
        Id = "WaterMageMove",
        DisplayName = "Tidal Wave",
        Description = "Deal {Damage} [damage]. [range] equals distance moved.",
        Trigger = new Trigger
        {
            On = GameEvent.Moved
        },
        EffectTarget = new ShapeTargeting
        {
            IsWave = true,
            DistanceBonus = Var.EventDistance,
            Shape = GridSelection.Ray(GridDirection.North, 0, startWidth: 1)
        },
        Effects = new List<AbilityEffect>
        {
            new DamageEffect
            {
                Relation = Occupant.Occupied & ~Occupant.Self,
                Amount = 1
            }
        }
    };

    public static readonly AbilityConfig WaterMagePassive = new()
    {
        Id = "WaterMagePassive",
        DisplayName = "High Tide",
        Description = "Ignore Water terrain effects.",
        IgnoresWater = true
    };
}
