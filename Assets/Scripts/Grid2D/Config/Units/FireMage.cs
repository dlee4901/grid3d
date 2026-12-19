using System.Collections.Generic;

public static partial class NewUnitConfigs
{
    public static readonly EntityConfig FireMage = new()
    {
        Id = "FireMage",
        DisplayName = "Fire Mage",
        Cost = 3,
        Health = 3,
        Abilities = new List<string>
        {
            "MoveOrthogonal3",
            "FireMageSummon",
            "FireMageMove",
            "FireMagePassive"
        }
    };
}

public static partial class NewAbilityConfigs
{
    public static readonly AbilityConfig FireMageSummon = new()
    {
        Id = "FireMageSummon",
        DisplayName = "Firebreath",
        Description = "Deal {Damage} damage to all units in cone.",
        Trigger = new Trigger
        {
            On = GameEvent.Summoned
        },
        EffectTarget = new ShapeTargeting
        {
            Shape = new GridSelection
            {
                MinDistance = 1,
                Traversals = new List<GridTraversal>
                {
                    new GridTraversal
                    {
                        Direction = GridDirection.North,
                        Linear = true,
                        MaxDistance = 1,
                        Passthrough = Occupant.Any,
                        Chain = new GridTraversal
                        {
                            Direction = GridDirection.NorthCone,
                            Linear = false,
                            MaxDistance = 1,
                            Passthrough = Occupant.Any
                        }
                    }
                }
            }
        },
        Effects = new List<AbilityEffect>
        {
            new DamageEffect
            {
                Relation = Occupant.Occupied & ~Occupant.Self,
                Amount = 2
            }
        }
    };

    public static readonly AbilityConfig FireMageMove = new()
    {
        Id = "FireMageMove",
        DisplayName = "Fireball",
        Cooldown = 1,
        Description = "1. Target lowest-HP enemy in range.\n2. Deal {Damage} damage in area around target.",
        Trigger = new Trigger
        {
            On = GameEvent.Moved
        },
        Steps = new List<EffectStep>
        {
            new EffectStep
            {
                Target = new SeekTargeting
                {
                    Range = GridSelection.Steps(GridDirection.Orthogonal, 2),
                    Filter = Occupant.Hostile,
                    Rule = SeekTargeting.SeekRule.LowestHealth
                }
            },
            new EffectStep
            {
                FromPrevious = true,
                Target = new ShapeTargeting
                {
                    Shape = GridSelection.Steps(GridDirection.All, 1, minDistance: 0),
                    ApplyRangeBonus = false
                },
                Effects = new List<AbilityEffect>
                {
                    new DamageEffect
                    {
                        Relation = Occupant.Occupied & ~Occupant.Self,
                        Amount = 2
                    }
                }
            }
        }
    };

    public static readonly AbilityConfig FireMagePassive = new()
    {
        Id = "FireMagePassive",
        DisplayName = "Blaze",
        Description = "While below starting health, gain +1 Range.",
        Auras = new List<StatusAura>
        {
            new StatusAura
            {
                Status = "Range",
                Amount = 1,
                When = Is.SourceDamaged
            }
        }
    };
}
