using System.Collections.Generic;

public static partial class NewUnitConfigs { }

public static partial class NewAbilityConfigs
{
    private static PositionTargeting MovePattern(
        GridDirection direction,
        int distance,
        bool linear,
        Occupant passthrough = Occupant.Empty,
        bool groundMove = true)
    {
        return new PositionTargeting
        {
            DistanceBonus = Var.SourceStatus("Speed") - Value.If(Is.SourceIgnoresFrost, 0, Var.SourceStatus("Frost")),
            SelectableArea = linear
                ? GridSelection.Ray(direction, distance, passthrough: passthrough, groundMove: groundMove)
                : GridSelection.Steps(direction, distance, passthrough: passthrough, groundMove: groundMove)
        };
    }

    public static readonly AbilityConfig Move0 = new()
    {
        Id = "Move0",
        DisplayName = "Immobile",
        Cooldown = 0,
        Description = "Cannot move.",
        Effects = new List<AbilityEffect>
        {
            new MoveEffect()
        },
        Targeting = new PositionTargeting
        {
            SelectableArea = new GridSelection
            {
                MinDistance = 1,
                Selectable = Occupant.None,
                Traversals = new List<GridTraversal>
                {
                    new GridTraversal
                    {
                        Direction = GridDirection.Custom,
                        Linear = false,
                        MaxDistance = 0
                    }
                }
            }
        }
    };

    public static readonly AbilityConfig MoveOrthogonal1 = new()
    {
        Id = "MoveOrthogonal1",
        DisplayName = "Step",
        Cooldown = 0,
        Description = "Move 1 square.",
        Effects = new List<AbilityEffect>
        {
            new MoveEffect()
        },
        Targeting = MovePattern(GridDirection.Orthogonal, 1, linear: true)
    };

    public static readonly AbilityConfig MoveOrthogonal2 = new()
    {
        Id = "MoveOrthogonal2",
        DisplayName = "March",
        Cooldown = 0,
        Description = "Move up to 2 orthogonal steps.",
        Effects = new List<AbilityEffect>
        {
            new MoveEffect()
        },
        Targeting = MovePattern(GridDirection.Orthogonal, 2, linear: false)
    };

    public static readonly AbilityConfig MoveOrthogonal3 = new()
    {
        Id = "MoveOrthogonal3",
        DisplayName = "Run",
        Cooldown = 0,
        Description = "Move up to 3 orthogonal steps.",
        Effects = new List<AbilityEffect>
        {
            new MoveEffect()
        },
        Targeting = MovePattern(GridDirection.Orthogonal, 3, linear: false)
    };

    public static readonly AbilityConfig MoveNimbleOrthogonal3 = new()
    {
        Id = "MoveNimbleOrthogonal3",
        DisplayName = "Nimble Walk",
        Cooldown = 0,
        Description = "Move up to 3 orthogonal steps, passing through allies and enemies.",
        Effects = new List<AbilityEffect>
        {
            new MoveEffect()
        },
        Targeting = MovePattern(GridDirection.Orthogonal, 3, linear: false, passthrough: Occupant.Any, groundMove: true)
    };

    public static readonly AbilityConfig MoveOrthogonal4 = new()
    {
        Id = "MoveOrthogonal4",
        DisplayName = "Sprint",
        Cooldown = 0,
        Description = "Move up to 4 orthogonal steps.",
        Effects = new List<AbilityEffect>
        {
            new MoveEffect()
        },
        Targeting = MovePattern(GridDirection.Orthogonal, 4, linear: false)
    };

    public static readonly AbilityConfig MoveAll3 = new()
    {
        Id = "MoveAll3",
        DisplayName = "Run",
        Cooldown = 0,
        Description = "Move up to 3 steps in any direction.",
        Effects = new List<AbilityEffect>
        {
            new MoveEffect()
        },
        Targeting = MovePattern(GridDirection.All, 3, linear: false)
    };

    public static readonly AbilityConfig MoveAll4 = new()
    {
        Id = "MoveAll4",
        DisplayName = "Sprint",
        Cooldown = 0,
        Description = "Move up to 4 steps in any direction.",
        Effects = new List<AbilityEffect>
        {
            new MoveEffect()
        },
        Targeting = MovePattern(GridDirection.All, 4, linear: false)
    };

    public static readonly AbilityConfig MoveFlyOrthogonal2 = new()
    {
        Id = "MoveFlyOrthogonal2",
        DisplayName = "Fly",
        Cooldown = 0,
        Description = "Fly up to 2 orthogonal steps, moving through entities and ignoring terrain while moving.",
        Effects = new List<AbilityEffect>
        {
            new MoveEffect
            {
                Flying = true
            }
        },
        Targeting = MovePattern(GridDirection.Orthogonal, 2, linear: false, passthrough: Occupant.Any, groundMove: false)
    };

    public static readonly AbilityConfig MoveFlyOrthogonal3 = new()
    {
        Id = "MoveFlyOrthogonal3",
        DisplayName = "Fly",
        Cooldown = 0,
        Description = "Fly up to 3 orthogonal steps, moving through entities and ignoring terrain while moving.",
        Effects = new List<AbilityEffect>
        {
            new MoveEffect
            {
                Flying = true
            }
        },
        Targeting = MovePattern(GridDirection.Orthogonal, 3, linear: false, passthrough: Occupant.Any, groundMove: false)
    };

    public static readonly AbilityConfig MoveOrthogonalUnlimited = new()
    {
        Id = "MoveOrthogonalUnlimited",
        DisplayName = "Slide",
        Cooldown = 0,
        Description = "Move any distance in a straight orthogonal line.",
        Effects = new List<AbilityEffect>
        {
            new MoveEffect()
        },
        Targeting = MovePattern(GridDirection.Orthogonal, GridTraversal.Unlimited, linear: true)
    };

    public static readonly AbilityConfig MoveTeleportOrthogonal3 = new()
    {
        Id = "MoveTeleportOrthogonal3",
        DisplayName = "Blink",
        Cooldown = 0,
        Description = "Teleport up to 3 orthogonal steps.",
        Effects = new List<AbilityEffect>
        {
            new MoveEffect
            {
                Teleport = true
            }
        },
        Targeting = MovePattern(GridDirection.Orthogonal, 3, linear: false, passthrough: Occupant.Any, groundMove: false)
    };

    public static readonly AbilityConfig MoveLinearPhaseOrthogonal3 = new()
    {
        Id = "MoveLinearPhaseOrthogonal3",
        DisplayName = "Dash",
        Cooldown = 0,
        Description = "Move up to 3 orthogonal steps in a straight line, passing through entities.",
        Effects = new List<AbilityEffect>
        {
            new MoveEffect()
        },
        Targeting = MovePattern(GridDirection.Orthogonal, 3, linear: true, passthrough: Occupant.Any, groundMove: true)
    };

    public static readonly AbilityConfig MoveLinear2 = new()
    {
        Id = "MoveLinear2",
        DisplayName = "Stride",
        Cooldown = 0,
        Description = "Move up to 2 squares in a straight line.",
        Effects = new List<AbilityEffect>
        {
            new MoveEffect()
        },
        Targeting = MovePattern(GridDirection.Orthogonal, 2, linear: true)
    };

    public static readonly AbilityConfig MoveDiagonal2 = new()
    {
        Id = "MoveDiagonal2",
        DisplayName = "Glide",
        Cooldown = 0,
        Description = "Move up to 2 squares diagonally without changing facing.",
        Effects = new List<AbilityEffect>
        {
            new MoveEffect()
        },
        Targeting = MovePattern(GridDirection.Diagonal, 2, linear: true)
    };

    public static readonly AbilityConfig MoveTeleportAll2 = new()
    {
        Id = "MoveTeleportAll2",
        DisplayName = "Phase Step",
        Cooldown = 0,
        Description = "Teleport up to 2 steps in any direction.",
        Effects = new List<AbilityEffect>
        {
            new MoveEffect
            {
                Teleport = true
            }
        },
        Targeting = MovePattern(GridDirection.All, 2, linear: false, passthrough: Occupant.Any, groundMove: false)
    };
}

public static partial class NewStatusConfigs
{
    public static readonly StatusConfig Strength = new()
    {
        Id = "Strength",
        DisplayName = "Attack",
        Description = "Damage dealt by abilities.",
        Counter = StatusCounter.Signed,
        Trigger = new Trigger
        {
            On = GameEvent.DamageDealt,
            When = Is.AbilityDamage
        },
        Effects = new List<AbilityEffect>
        {
            new ModifyDamageEffect
            {
                Amount = Var.Count
            }
        }
    };

    public static readonly StatusConfig Defense = new()
    {
        Id = "Defense",
        DisplayName = "Defense",
        Description = "Modifies damage taken from abilities.",
        Counter = StatusCounter.Signed,
        Trigger = new Trigger
        {
            On = GameEvent.DamageTaken,
            When = Is.AbilityDamage & !Is.IgnoresDefense
        },
        Effects = new List<AbilityEffect>
        {
            new ModifyDamageEffect
            {
                Amount = -Var.Count
            }
        }
    };

    public static readonly StatusConfig Speed = new()
    {
        Id = "Speed",
        DisplayName = "Speed",
        Description = "Move distance.",
        Counter = StatusCounter.Signed
    };

    public static readonly StatusConfig Range = new()
    {
        Id = "Range",
        DisplayName = "Range",
        Description = "Ability distance.",
        Counter = StatusCounter.Signed
    };

    public static readonly StatusConfig Barrier = new()
    {
        Id = "Barrier",
        DisplayName = "Barrier",
        Description = "Blocks instance of damage.",
        Counter = StatusCounter.None,
        Polarity = StatusPolarity.Buff,
        Trigger = new Trigger
        {
            On = GameEvent.DamageTaken,
            When = Is.PositiveDamage
        },
        Effects = new List<AbilityEffect>
        {
            new ModifyDamageEffect
            {
                Prevent = true
            },
            new StatusEffect
            {
                Relation = Occupant.Self,
                Status = "Barrier",
                Amount = -1
            }
        }
    };

    public static readonly StatusConfig Block = new()
    {
        Id = "Block",
        DisplayName = "Block",
        Description = "When this entity takes damage, absorb up to the counter for the rest of the turn, then remove at the end of the turn.",
        Polarity = StatusPolarity.Buff,
        ExpireAfterTriggered = true,
        Trigger = new Trigger
        {
            On = GameEvent.DamageTaken,
            When = Is.PositiveDamage
        },
        Effects = new List<AbilityEffect>
        {
            new AbsorbDamageEffect()
        }
    };

    public static readonly StatusConfig Shield = new()
    {
        Id = "Shield",
        DisplayName = "Shield",
        Description = "Blocks instance of non-area ability damage from the front.",
        Counter = StatusCounter.None,
        Param = StatusParam.Direction,
        Polarity = StatusPolarity.Buff,
        Trigger = new Trigger
        {
            On = GameEvent.DamageTaken,
            When = Is.AbilityDamage & !Is.AreaDamage & Is.FromStatusDirection
        },
        Effects = new List<AbilityEffect>
        {
            new ModifyDamageEffect
            {
                Prevent = true
            },
            new StatusEffect
            {
                Relation = Occupant.Self,
                Status = "Shield",
                Amount = -1
            }
        }
    };

    public static readonly StatusConfig Silence = new()
    {
        Id = "Silence",
        DisplayName = "Silence",
        Description = "Cannot use abilities this turn (delays do not tick down).",
        Counter = StatusCounter.None,
        Polarity = StatusPolarity.Debuff,
        PreventsAbility = true
    };

    public static readonly StatusConfig Stun = new()
    {
        Id = "Stun",
        DisplayName = "Stun",
        Description = "Cannot move or use abilities this turn (delays do not tick down).",
        Counter = StatusCounter.None,
        Polarity = StatusPolarity.Debuff,
        PreventsAct = true
    };

    public static readonly StatusConfig Root = new()
    {
        Id = "Root",
        DisplayName = "Root",
        Description = "Cannot move this turn.",
        Counter = StatusCounter.None,
        Polarity = StatusPolarity.Debuff,
        PreventsMove = true
    };

    public static readonly StatusConfig Burn = new()
    {
        Id = "Burn",
        DisplayName = "Burn",
        Description = "At the end of this entity's turn, take {Damage} damage and lose one stack.",
        Polarity = StatusPolarity.Debuff,
        Trigger = new Trigger
        {
            On = GameEvent.TurnEnd
        },
        Effects = new List<AbilityEffect>
        {
            new DamageEffect
            {
                Relation = Occupant.Self,
                Amount = 1
            },
            new StatusEffect
            {
                Relation = Occupant.Self,
                Status = "Burn",
                Amount = -1
            }
        }
    };

    public static readonly StatusConfig Frost = new()
    {
        Id = "Frost",
        DisplayName = "Frost",
        Description = "Move distance is reduced by 1 per stack. At the end of this entity's turn, lose one stack.",
        Polarity = StatusPolarity.Debuff,
        Trigger = new Trigger
        {
            On = GameEvent.TurnEnd,
            When = !Is.SourceIgnoresFrost
        },
        Effects = new List<AbilityEffect>
        {
            new StatusEffect
            {
                Relation = Occupant.Self,
                Status = "Frost",
                Amount = -1
            }
        }
    };

    public static readonly StatusConfig Revive = new()
    {
        Id = "Revive",
        DisplayName = "Revive",
        Description = "On death, summon a new copy of this entity.",
        Counter = StatusCounter.None,
        Polarity = StatusPolarity.Buff,
        Trigger = new Trigger
        {
            On = GameEvent.Died
        },
        EffectTarget = new ShapeTargeting
        {
            Shape = GridSelection.Steps(GridDirection.Orthogonal, 0, minDistance: 0),
            ApplyRangeBonus = false
        },
        Effects = new List<AbilityEffect>
        {
            new SpawnEffect()
        }
    };

    public static readonly StatusConfig Charge = new()
    {
        Id = "Charge",
        DisplayName = "Charge",
        Description = "Increases damage dealt by Surge.",
        Polarity = StatusPolarity.Buff
    };

    private static readonly EffectTargeting BubbleBurstTarget = new ShapeTargeting
    {
        Shape = GridSelection.Steps(GridDirection.All, 1, minDistance: 0),
        ApplyRangeBonus = false
    };

    public static readonly StatusConfig BubbleBarrier = new()
    {
        Id = "BubbleBarrierStatus",
        DisplayName = "Bubble Barrier",
        Description = "Blocks the next instance of damage and grants Water Mage's passive while active. When broken, deals 1 damage to surrounding entities.",
        Counter = StatusCounter.None,
        Polarity = StatusPolarity.Buff,
        IgnoresWater = true,
        Auras = new List<StatusAura>
        {
            new StatusAura
            {
                Status = "Strength",
                Amount = 1,
                When = Is.SourceOnTerrain(TerrainType.Water)
            },
            new StatusAura
            {
                Status = "Defense",
                Amount = 1,
                When = Is.SourceOnTerrain(TerrainType.Water)
            },
            new StatusAura
            {
                Status = "Speed",
                Amount = 1,
                When = Is.SourceOnTerrain(TerrainType.Water)
            }
        },
        Reactions = new List<Reaction>
        {
            new Reaction
            {
                Trigger = new Trigger
                {
                    On = GameEvent.DamageTaken,
                    When = Is.PositiveDamage
                },
                EffectTarget = BubbleBurstTarget,
                Effects = new List<AbilityEffect>
                {
                    new ModifyDamageEffect
                    {
                        Relation = Occupant.Self,
                        Prevent = true
                    },
                    new StatusEffect
                    {
                        Relation = Occupant.Self,
                        Status = "BubbleBarrierStatus",
                        Amount = -1
                    },
                    new DamageEffect
                    {
                        Relation = Occupant.Occupied & ~Occupant.Self,
                        Amount = 1
                    }
                }
            }
        }
    };
}

public static partial class NewTerrainConfigs
{
    public static readonly TerrainConfig Plain = new()
    {
        Id = "Plain",
        DisplayName = "Plain",
        Description = "No effect."
    };

    public static readonly TerrainConfig Water = new()
    {
        Id = "Water",
        DisplayName = "Water",
        Abilities = new List<TerrainAbility>
        {
            new TerrainAbility
            {
                TriggerLabel = "Enter",
                TriggerDescription = "Triggers when an entity enters this square.",
                Description = "Cannot leave Water during the same Move they enter it."
            }
        }
    };

    public static readonly TerrainConfig Chasm = new()
    {
        Id = "Chasm",
        DisplayName = "Chasm",
        Immutable = true,
        Abilities = new List<TerrainAbility>
        {
            new TerrainAbility
            {
                TriggerLabel = "Enter",
                TriggerDescription = "Triggers when an entity enters this square.",
                Description = "Kills entities on square."
            },
            new TerrainAbility
            {
                TriggerLabel = "Passive",
                TriggerDescription = "Always active on this square.",
                IsPassive = true,
                Description = "Cannot be terraformed or removed."
            }
        }
    };

    public static readonly TerrainConfig Capture = new()
    {
        Id = "Capture",
        DisplayName = "Capture",
        Immutable = true,
        Abilities = new List<TerrainAbility>
        {
            new TerrainAbility
            {
                TriggerLabel = "Turn End",
                TriggerDescription = "Triggers at the end of each turn.",
                Description = "Turns into your team's color if your entity ends its turn here."
            },
            new TerrainAbility
            {
                TriggerLabel = "Turn Start",
                TriggerDescription = "Triggers at the start of your turn.",
                Description = "Gain 1 point for each Capture square you control."
            },
            new TerrainAbility
            {
                TriggerLabel = "Passive",
                TriggerDescription = "Always active on this square.",
                IsPassive = true,
                Description = "Cannot be terraformed or removed."
            }
        }
    };
}

public static partial class NewMapConfigs { }
