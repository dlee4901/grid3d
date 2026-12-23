using System.Collections.Generic;

public static partial class NewUnitConfigs
{
    public static readonly EntityConfig IceMage = new()
    {
        Id = "IceMage",
        DisplayName = "Ice Mage",
        Cost = 4,
        Health = 2,
        Abilities = new List<string>
        {
            "MoveOrthogonal3",
            "IceMageSummon",
            "IceMageTurnEnd",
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
        Description = "Stun entities.",
        Windup = 1,
        Trigger = new Trigger
        {
            On = GameEvent.Played
        },
        EffectTarget = new ShapeTargeting
        {
            Shape = GridSelection.Steps(GridDirection.Orthogonal, 1)
        },
        Effects = new List<AbilityEffect>
        {
            new StatusEffect
            {
                Relation = Occupant.Occupied & ~Occupant.Self,
                Status = "Stun",
                Amount = 1
            }
        }
    };

    public static readonly AbilityConfig IceMageTurnEnd = new()
    {
        Id = "IceMageTurnEnd",
        DisplayName = "Frost Nova",
        Windup = 1,
        Trigger = new Trigger
        {
            On = GameEvent.TurnEnd
        },
        EffectTarget = new ShapeTargeting
        {
            Shape = GridSelection.Steps(GridDirection.All, 1)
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
        Description = "Surrounding entities have -1 speed.",
        Auras = new List<StatusAura>
        {
            new StatusAura
            {
                Status = "Speed",
                Amount = -1,
                Relation = Occupant.Occupied & ~Occupant.Self,
                EffectTarget = new ShapeTargeting
                {
                    Shape = GridSelection.Steps(GridDirection.All, 1),
                    ApplyRangeBonus = false
                }
            }
        }
    };
}
