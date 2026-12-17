using System.Collections.Generic;

public static partial class NewUnitConfigs
{
    public static readonly EntityConfig WindMage = new()
    {
        Id = "WindMage",
        DisplayName = "Wind Mage",
        Cost = 3,
        Health = 3,
        Abilities = new List<string>
        {
            "MoveFlyOrthogonal3",
            "WindMageSummon",
            "WindMageMove",
            "WindMagePassive"
        }
    };
}

public static partial class NewAbilityConfigs
{
    public static readonly AbilityConfig WindMageSummon = new()
    {
        Id = "WindMageSummon",
        DisplayName = "Gust",
        Description = "On summon, deal {Damage} damage and push surrounding units {Push} squares.",
        Trigger = new Trigger
        {
            On = GameEvent.Summoned
        },
        EffectTarget = new AreaTargeting
        {
            Shape = new GridSelection
            {
                MinDistance = 1,
                Traversals = new List<GridTraversal>
                {
                    new GridTraversal
                    {
                        Direction = GridDirection.All,
                        Linear = true,
                        MaxDistance = 1,
                        Passthrough = Occupant.Any
                    }
                }
            }
        },
        Effects = new List<AbilityEffect>
        {
            new DamageEffect
            {
                Relation = Occupant.Units & ~Occupant.Self,
                Amount = 1,
                Area = true
            },
            new PushEffect
            {
                Relation = Occupant.Units & ~Occupant.Self,
                Distance = 2
            }
        }
    };

    public static readonly AbilityConfig WindMageMove = new()
    {
        Id = "WindMageMove",
        DisplayName = "Gale",
        Description = "On move, deal {Damage} damage and push units ahead {Push} squares.",
        Trigger = new Trigger
        {
            On = GameEvent.Moved
        },
        EffectTarget = new AreaTargeting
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
                        StartWidth = 1,
                        Passthrough = Occupant.Any
                    }
                }
            }
        },
        Effects = new List<AbilityEffect>
        {
            new DamageEffect
            {
                Relation = Occupant.Units & ~Occupant.Self,
                Amount = 1,
                Area = true
            },
            new PushEffect
            {
                Relation = Occupant.Units & ~Occupant.Self,
                Distance = 2
            }
        }
    };

    public static readonly AbilityConfig WindMagePassive = new()
    {
        Id = "WindMagePassive",
        DisplayName = "Tailwind",
        Description = "Grant +1 Speed to self and adjacent allies.",
        Auras = new List<StatusAura>
        {
            new StatusAura
            {
                Status = "Speed",
                Amount = 1,
                Relation = Occupant.Self | Occupant.Ally,
                EffectTarget = new AreaTargeting
                {
                    Shape = new GridSelection
                    {
                        MinDistance = 0,
                        Traversals = new List<GridTraversal>
                        {
                            new GridTraversal
                            {
                                Direction = GridDirection.All,
                                Linear = false,
                                MaxDistance = 1,
                                Passthrough = Occupant.Any
                            }
                        }
                    }
                }
            }
        }
    };
}
