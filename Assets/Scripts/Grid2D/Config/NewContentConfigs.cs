using System.Collections.Generic;

public static partial class NewUnitConfigs { }

public static partial class NewAbilityConfigs
{
    private static PositionTargetingOld MovePattern(
        GridDirection direction,
        int distance,
        bool linear,
        Occupant passthrough = Occupant.Empty)
    {
        return new PositionTargetingOld
        {
            DistanceBonus = Var.SourceStatus("Speed") - Value.If(Is.SourceIgnoresFrost, 0, Var.SourceStatus("Frost")),
            SelectableArea = new GridSelection
            {
                MinDistance = 1,
                Traversals = new List<GridTraversal>
                {
                    new GridTraversal
                    {
                        Direction = direction,
                        MaxDistance = distance,
                        Linear = linear,
                        Passthrough = passthrough
                    }
                }
            }
        };
    }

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
        DisplayName = "Move",
        Cooldown = 0,
        Description = "Move up to 3 orthogonal steps.",
        Effects = new List<AbilityEffect>
        {
            new MoveEffect()
        },
        Targeting = MovePattern(GridDirection.Orthogonal, 3, linear: false)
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
        DisplayName = "Move",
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

    public static readonly AbilityConfig MoveFlyOrthogonal3 = new()
    {
        Id = "MoveFlyOrthogonal3",
        DisplayName = "Fly",
        Cooldown = 0,
        Description = "Fly up to 3 orthogonal steps, ignoring terrain while traversing.",
        Effects = new List<AbilityEffect>
        {
            new MoveEffect
            {
                Flying = true
            }
        },
        Targeting = MovePattern(GridDirection.Orthogonal, 3, linear: false, passthrough: Occupant.Any)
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
        Targeting = MovePattern(GridDirection.Orthogonal, 3, linear: false, passthrough: Occupant.Any)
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
}

public static partial class NewStatusConfigs
{
    public static readonly StatusConfig Strength = new()
    {
        Id = "Strength",
        DisplayName = "Attack",
        Description = "Damage dealt by this unit's abilities is modified by the counter.",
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
        Description = "Damage taken from abilities is reduced by the counter.",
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
        Description = "Move distance is modified by the counter.",
        Counter = StatusCounter.Signed
    };

    public static readonly StatusConfig Barrier = new()
    {
        Id = "Barrier",
        DisplayName = "Barrier",
        Description = "Blocks the next instance of damage. Does not stack.",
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
        Description = "When this unit takes damage, absorb up to the counter for the rest of the turn, then remove at the end of the turn.",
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
        Description = "Blocks the next ability damage coming straight from the shielded direction. Diagonal and area damage are not blocked.",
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

    public static readonly StatusConfig Stun = new()
    {
        Id = "Stun",
        DisplayName = "Stun",
        Description = "This unit cannot use abilities. Removed at the end of this unit's turn.",
        Counter = StatusCounter.None,
        Polarity = StatusPolarity.Debuff,
        PreventsAct = true,
        Trigger = new Trigger
        {
            On = GameEvent.TurnEnd
        },
        Effects = new List<AbilityEffect>
        {
            new StatusEffect
            {
                Relation = Occupant.Self,
                Status = "Stun",
                Amount = -1
            }
        }
    };

    public static readonly StatusConfig Root = new()
    {
        Id = "Root",
        DisplayName = "Root",
        Description = "This unit cannot use move abilities. Removed at the end of this unit's turn.",
        Counter = StatusCounter.None,
        Polarity = StatusPolarity.Debuff,
        PreventsMove = true,
        Trigger = new Trigger
        {
            On = GameEvent.TurnEnd
        },
        Effects = new List<AbilityEffect>
        {
            new StatusEffect
            {
                Relation = Occupant.Self,
                Status = "Root",
                Amount = -1
            }
        }
    };

    public static readonly StatusConfig Burn = new()
    {
        Id = "Burn",
        DisplayName = "Burn",
        Description = "At the end of this unit's turn, take {Damage} damage and lose one stack.",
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
        Description = "Move distance is reduced by 1 per stack. At the end of this unit's turn, lose one stack.",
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
        Description = "When this unit dies, a new copy of it is summoned where it died with health equal to the counter (or full health at 0).",
        Counter = StatusCounter.Value,
        Polarity = StatusPolarity.Buff,
        Trigger = new Trigger
        {
            On = GameEvent.Died
        },
        EffectTarget = new ShapeTargeting
        {
            Shape = new GridSelection
            {
                Traversals = new List<GridTraversal>
                {
                    new GridTraversal
                    {
                        Direction = GridDirection.Orthogonal,
                        MaxDistance = 0
                    }
                }
            }
        },
        Effects = new List<AbilityEffect>
        {
            new SpawnEffect
            {
                Health = Var.Count
            }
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
    };

    public static readonly StatusConfig BubbleBarrier = new()
    {
        Id = "BubbleBarrierStatus",
        DisplayName = "Bubble Barrier",
        Description = "Blocks the next instance of damage and grants Water Mage's passive while active. When broken, deals 1 damage to surrounding units and wets current and surrounding squares for 3 rounds.",
        Counter = StatusCounter.None,
        Polarity = StatusPolarity.Buff,
        Auras = new List<StatusAura>
        {
            new StatusAura
            {
                Status = "Strength",
                Amount = 1,
                When = Is.SourceOnTerrain(TerrainType.Wet)
            },
            new StatusAura
            {
                Status = "Defense",
                Amount = 1,
                When = Is.SourceOnTerrain(TerrainType.Wet)
            },
            new StatusAura
            {
                Status = "Speed",
                Amount = 1,
                When = Is.SourceOnTerrain(TerrainType.Wet)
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
                        Relation = Occupant.Units & ~Occupant.Self,
                        Amount = 1
                    },
                    new TerrainEffect
                    {
                        Relation = Occupant.Any,
                        Terrain = TerrainType.Wet,
                        Rounds = 3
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

    public static readonly TerrainConfig Wet = new()
    {
        Id = "Wet",
        DisplayName = "Water",
        Description = "Extinguishes Fire into Plain. Extends Ice and Thorns by 1 round.",
        AppliesOnPlace = false
    };

    public static readonly TerrainConfig Burning = new()
    {
        Id = "Burning",
        DisplayName = "Fire",
        Description = "When a unit ends its turn on this square, it takes {Damage} damage.",
        AppliesOnPlace = false,
        AppliesOnTurnEnd = true,
        Effects = new List<AbilityEffect>
        {
            new DamageEffect
            {
                Relation = Occupant.Self,
                Amount = 1
            }
        }
    };

    public static readonly TerrainConfig Thorns = new()
    {
        Id = "Thorns",
        DisplayName = "Thorns",
        Description = "When a unit moves off this square, it takes {Damage} damage.",
        AppliesOnPlace = false,
        AppliesOnLeave = true,
        Effects = new List<AbilityEffect>
        {
            new DamageEffect
            {
                Relation = Occupant.Self,
                Amount = 1
            }
        }
    };

    public static readonly TerrainConfig Freezing = new()
    {
        Id = "Freezing",
        DisplayName = "Ice",
        Description = "When a unit ends its turn on this square, apply {Frost}.",
        AppliesOnPlace = false,
        AppliesOnTurnEnd = true,
        Effects = new List<AbilityEffect>
        {
            new StatusEffect
            {
                Relation = Occupant.Self,
                Status = "Frost",
                Amount = 1
            }
        }
    };
}

public static partial class NewMapConfigs { }
