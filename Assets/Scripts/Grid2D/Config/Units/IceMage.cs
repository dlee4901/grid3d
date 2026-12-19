using System.Collections.Generic;

public static partial class NewUnitConfigs
{
    public static readonly EntityConfig IceMage = new()
    {
        Id = "IceMage",
        DisplayName = "Ice Mage",
        Cost = 3,
        Health = 3,
        Abilities = new List<string>
        {
            "MoveOrthogonal3",
            "IceMageSummon",
            "IceMageMove",
            "IceMagePassive"
        }
    };
}

public static partial class NewAbilityConfigs
{
    public static readonly AbilityConfig IceMageSummon = new()
    {
        Id = "IceMageSummon",
        DisplayName = "Flash Freeze",
        Description = "Apply {Stun} to self and units in area.",
        Trigger = new Trigger
        {
            On = GameEvent.Summoned
        },
        EffectTarget = new ShapeTargeting
        {
            Shape = GridSelection.Steps(GridDirection.Orthogonal, 1, minDistance: 0)
        },
        Effects = new List<AbilityEffect>
        {
            new StatusEffect
            {
                Relation = Occupant.Units,
                Status = "Stun",
                Amount = 1
            }
        }
    };

    public static readonly AbilityConfig IceMageMove = new()
    {
        Id = "IceMageMove",
        DisplayName = "Frost Nova",
        Cooldown = 1,
        Description = "Deal {Damage} damage to all units in area.",
        Trigger = new Trigger
        {
            On = GameEvent.Moved
        },
        EffectTarget = new ShapeTargeting
        {
            Shape = GridSelection.Ray(GridDirection.All, 2)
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

    public static readonly AbilityConfig IceMagePassive = new()
    {
        Id = "IceMagePassive",
        DisplayName = "Permafrost",
        Description = "Surrounding units have -1 Speed.",
        Auras = new List<StatusAura>
        {
            new StatusAura
            {
                Status = "Speed",
                Amount = -1,
                Relation = Occupant.Units & ~Occupant.Self,
                EffectTarget = new ShapeTargeting
                {
                    Shape = GridSelection.Steps(GridDirection.All, 1),
                    ApplyRangeBonus = false
                }
            }
        }
    };
}
