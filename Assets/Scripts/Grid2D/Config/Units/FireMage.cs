using System.Collections.Generic;

public static partial class NewUnitConfigs
{
    public static readonly EntityConfig FireMage = new()
    {
        Id = "Fire Mage",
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
        Description = "On summon, deal {Damage} damage and ignite a cone ahead for 2 rounds.",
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
                Relation = Occupant.Units & ~Occupant.Self,
                Amount = 2
            },
            new TerrainEffect
            {
                Relation = Occupant.Any,
                Terrain = TerrainType.Burning,
                Rounds = 2
            }
        }
    };

    public static readonly AbilityConfig FireMageMove = new()
    {
        Id = "FireMageMove",
        DisplayName = "Fireball",
        Cooldown = 1,
        Description = "On move, blast the lowest-health enemy within 2 squares for {Damage} damage and ignite the area for 2 rounds.",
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
                    Range = new GridSelection
                    {
                        MinDistance = 1,
                        Traversals = new List<GridTraversal>
                        {
                            new GridTraversal
                            {
                                Direction = GridDirection.Orthogonal,
                                Linear = false,
                                MaxDistance = 2,
                                Passthrough = Occupant.Any
                            }
                        }
                    },
                    Filter = Occupant.Enemy,
                    Rule = SeekTargeting.SeekRule.LowestHealth
                }
            },
            new EffectStep
            {
                FromPrevious = true,
                Target = new ShapeTargeting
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
                },
                Effects = new List<AbilityEffect>
                {
                    new DamageEffect
                    {
                        Relation = Occupant.Units & ~Occupant.Self,
                        Amount = 2
                    },
                    new TerrainEffect
                    {
                        Relation = Occupant.Any,
                        Terrain = TerrainType.Burning,
                        Rounds = 2
                    }
                }
            }
        }
    };

    public static readonly AbilityConfig FireMagePassive = new()
    {
        Id = "FireMagePassive",
        DisplayName = "Blaze",
        Description = "Immune to Burn damage. Gain Attack equal to Burn stacks.",
        CounterStatus = "Burn",
        Auras = new List<StatusAura>
        {
            new StatusAura
            {
                Status = "Strength",
                Amount = Var.SourceStatus("Burn")
            }
        },
        Reactions = new List<Reaction>
        {
            new Reaction
            {
                Trigger = new Trigger
                {
                    On = GameEvent.DamageTaken,
                    When = Is.DamageFrom("Burn")
                },
                Effects = new List<AbilityEffect>
                {
                    new ModifyDamageEffect
                    {
                        Prevent = true
                    }
                }
            }
        }
    };
}
