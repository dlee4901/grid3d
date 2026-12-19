using System.Collections.Generic;

public static partial class NewUnitConfigs
{
    public static readonly EntityConfig LightningMage = new()
    {
        Id = "LightningMage",
        DisplayName = "Lightning Mage",
        Cost = 3,
        Health = 3,
        Abilities = new List<string>
        {
            "MoveTeleportOrthogonal3",
            "LightningMageSummon",
            "LightningMageMove",
            "LightningMageTurnEnd"
        }
    };
}

public static partial class NewAbilityConfigs
{
    private static readonly GridSelection LightningSpreadStart = GridSelection.Ray(GridDirection.Orthogonal, 1);

    public static readonly AbilityConfig LightningMageSummon = new()
    {
        Id = "LightningMageSummon",
        DisplayName = "Arc Flash",
        Description = "Deal {Damage} damage, spreading through adjacent units and Water.",
        Trigger = new Trigger
        {
            On = GameEvent.Summoned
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

    public static readonly AbilityConfig LightningMageMove = new()
    {
        Id = "LightningMageMove",
        DisplayName = "Surge",
        Cooldown = 1,
        Description = "1. Deal {Damage} damage plus Charge, spreading through adjacent units and Water.\n2. If damage was dealt, clear Charge.",
        Trigger = new Trigger
        {
            On = GameEvent.Moved
        },
        Effects = new List<AbilityEffect>
        {
            new SpreadDamageEffect
            {
                Amount = 1 + Var.SourceStatus("Charge"),
                StartShape = LightningSpreadStart,
                SpreadEntities = true,
                SpreadTerrain = TerrainType.Water
            }
        },
        Reactions = new List<Reaction>
        {
            new Reaction
            {
                Trigger = new Trigger
                {
                    On = GameEvent.HealthReduced,
                    Subject = Occupant.Units,
                    When = Is.DamageFrom("LightningMageMove") & Is.SourceIsOther
                },
                Effects = new List<AbilityEffect>
                {
                    new StatusEffect
                    {
                        Relation = Occupant.Self,
                        Status = "Charge",
                        Amount = -999
                    }
                }
            }
        }
    };

    public static readonly AbilityConfig LightningMageTurnEnd = new()
    {
        Id = "LightningMageTurnEnd",
        DisplayName = "Static Charge",
        Cooldown = 1,
        Description = "Gain {Charge}.",
        Trigger = new Trigger
        {
            On = GameEvent.TurnEnd
        },
        Effects = new List<AbilityEffect>
        {
            new StatusEffect
            {
                Relation = Occupant.Self,
                Status = "Charge",
                Amount = 1
            }
        }
    };
}
