using System.Collections.Generic;

public static partial class NewUnitConfigs
{
    public static readonly EntityConfig Pirate = new()
    {
        Id = "Pirate",
        DisplayName = "Pirate",
        Cost = 2,
        Health = 3,
        Abilities = new List<string>
        {
            "MoveAll3",
            "PirateSummon",
            "PirateMove",
            "PirateTurnStart"
        }
    };
}

public static partial class NewAbilityConfigs
{
    public static readonly AbilityConfig PirateSummon = new()
    {
        Id = "PirateSummon",
        DisplayName = "Broadside",
        Description = "On summon, deal {Damage} damage in a 3x3 area centered 2 squares ahead.",
        Trigger = new Trigger
        {
            On = GameEvent.Summoned
        },
        Steps = new List<EffectStep>
        {
            new EffectStep
            {
                Target = new ShapeTargeting
                {
                    Shape = new GridSelection
                    {
                        MinDistance = 2,
                        Traversals = new List<GridTraversal>
                        {
                            new GridTraversal
                            {
                                Direction = GridDirection.North,
                                Linear = true,
                                MaxDistance = 2,
                                Passthrough = Occupant.Any
                            }
                        }
                    }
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
                    }
                }
            }
        }
    };

    public static readonly AbilityConfig PirateMove = new()
    {
        Id = "PirateMove",
        DisplayName = "Pistol Shot",
        Cooldown = 1,
        Description = "On move, deal {Damage} damage to the lowest-health enemy within 2 orthogonal steps.",
        Trigger = new Trigger
        {
            On = GameEvent.Moved
        },
        EffectTarget = new SeekTargeting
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
        },
        Effects = new List<AbilityEffect>
        {
            new DamageEffect
            {
                Relation = Occupant.Enemy,
                Amount = 2
            }
        }
    };

    public static readonly AbilityConfig PirateTurnStart = new()
    {
        Id = "PirateTurnStart",
        DisplayName = "Cutlass",
        Cooldown = 1,
        Description = "At the start of turn, deal {Damage} damage to the unit ahead.",
        Trigger = new Trigger
        {
            On = GameEvent.TurnStart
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
                Amount = 1
            }
        }
    };
}
