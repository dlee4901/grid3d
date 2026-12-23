using System.Collections.Generic;

public static partial class NewUnitConfigs
{
    public static readonly EntityConfig FireMage = new()
    {
        Id = "FireMage",
        DisplayName = "Fire Mage",
        Cost = 4,
        Health = 2,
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
        DisplayName = "Ignite",
        Trigger = new Trigger
        {
            On = GameEvent.Played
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

    public static readonly AbilityConfig FireMageMove = new()
    {
        Id = "FireMageMove",
        DisplayName = "Firebreath",
        Trigger = new Trigger
        {
            On = GameEvent.Moved
        },
        EffectTarget = new ShapeTargeting
        {
            IsWave = true,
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

    public static readonly AbilityConfig FireMagePassive = new()
    {
        Id = "FireMagePassive",
        DisplayName = "Blaze",
        Description = "This entity has +1 range.",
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
