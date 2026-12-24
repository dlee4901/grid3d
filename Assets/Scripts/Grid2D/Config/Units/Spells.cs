using System.Collections.Generic;

public static partial class NewUnitConfigs
{
    public static readonly EntityConfig Lead = new()
    {
        Id = "Lead",
        DisplayName = "Spotlight",
        Cost = 1,
        Health = 0,
        HasFacing = false,
        IsSpell = true,
        Abilities = new List<string>
        {
            "SpellLead"
        }
    };

    public static readonly EntityConfig LightningBolt = new()
    {
        Id = "LightningBolt",
        DisplayName = "Lightning Bolt",
        Cost = 1,
        Health = 0,
        HasFacing = false,
        IsSpell = true,
        Abilities = new List<string>
        {
            "SpellLightningBolt"
        }
    };

    public static readonly EntityConfig Barrier = new()
    {
        Id = "Barrier",
        DisplayName = "Protect",
        Cost = 3,
        Health = 0,
        HasFacing = false,
        IsSpell = true,
        Abilities = new List<string>
        {
            "SpellBarrier"
        }
    };

    public static readonly EntityConfig Recall = new()
    {
        Id = "Recall",
        DisplayName = "Recall",
        Cost = 3,
        Health = 0,
        HasFacing = false,
        IsSpell = true,
        Abilities = new List<string>
        {
            "SpellRecall"
        }
    };

    public static readonly EntityConfig Draw = new()
    {
        Id = "Draw",
        DisplayName = "Accelerate",
        Cost = 3,
        Health = 0,
        HasFacing = false,
        IsSpell = true,
        TargetsDeck = true,
        Abilities = new List<string>
        {
            "SpellDraw"
        }
    };

    public static readonly EntityConfig Geyser = new()
    {
        Id = "Geyser",
        DisplayName = "Geyser",
        Cost = 4,
        Health = 0,
        HasFacing = false,
        IsSpell = true,
        Abilities = new List<string>
        {
            "SpellGeyser"
        }
    };

    public static readonly EntityConfig Fireball = new()
    {
        Id = "Fireball",
        DisplayName = "Fireball",
        Cost = 4,
        Health = 0,
        HasFacing = false,
        IsSpell = true,
        Abilities = new List<string>
        {
            "SpellFireball"
        }
    };

    public static readonly EntityConfig Return = new()
    {
        Id = "Return",
        DisplayName = "Return",
        Cost = 5,
        Health = 0,
        HasFacing = false,
        IsSpell = true,
        Abilities = new List<string>
        {
            "SpellReturn"
        }
    };

    public static readonly EntityConfig FlashFreeze = new()
    {
        Id = "FlashFreeze",
        DisplayName = "Flash Freeze",
        Cost = 6,
        Health = 0,
        HasFacing = false,
        IsSpell = true,
        Abilities = new List<string>
        {
            "SpellFlashFreeze"
        }
    };

    public static readonly EntityConfig Collapse = new()
    {
        Id = "Collapse",
        DisplayName = "Collapse",
        Cost = 6,
        Health = 0,
        HasFacing = false,
        IsSpell = true,
        Abilities = new List<string>
        {
            "SpellCollapse"
        }
    };

    public static readonly EntityConfig Abduct = new()
    {
        Id = "Abduct",
        DisplayName = "Abduct",
        Cost = 7,
        Health = 0,
        HasFacing = false,
        IsSpell = true,
        Abilities = new List<string>
        {
            "SpellAbduct"
        }
    };

    public static readonly EntityConfig Destroy = new()
    {
        Id = "Destroy",
        DisplayName = "Assassinate",
        Cost = 7,
        Health = 0,
        HasFacing = false,
        IsSpell = true,
        Abilities = new List<string>
        {
            "SpellDestroy"
        }
    };
}

public static partial class NewAbilityConfigs
{
    public static readonly AbilityConfig SpellLead = new()
    {
        Id = "SpellLead",
        DisplayName = "Spotlight",
        Description = "Grant lead to ally.",
        EffectTarget = new ShapeTargeting
        {
            Shape = GridSelection.Steps(GridDirection.All, 0, minDistance: 0),
            ApplyRangeBonus = false
        },
        Effects = new List<AbilityEffect>
        {
            new LeadEffect
            {
                Relation = Occupant.Ally
            }
        }
    };

    public static readonly AbilityConfig SpellLightningBolt = new()
    {
        Id = "SpellLightningBolt",
        DisplayName = "Lightning Bolt",
        EffectTarget = new ShapeTargeting
        {
            Shape = GridSelection.Steps(GridDirection.All, 0, minDistance: 0),
            ApplyRangeBonus = false
        },
        Effects = new List<AbilityEffect>
        {
            new DamageEffect
            {
                Relation = Occupant.Occupied,
                Amount = 1
            }
        }
    };

    public static readonly AbilityConfig SpellBarrier = new()
    {
        Id = "SpellBarrier",
        DisplayName = "Protect",
        Description = "Grant barrier to entity.",
        EffectTarget = new ShapeTargeting
        {
            Shape = GridSelection.Steps(GridDirection.All, 0, minDistance: 0),
            ApplyRangeBonus = false
        },
        Effects = new List<AbilityEffect>
        {
            new StatusEffect
            {
                Relation = Occupant.Occupied,
                Status = "Barrier",
                Amount = 1
            }
        }
    };

    public static readonly AbilityConfig SpellRecall = new()
    {
        Id = "SpellRecall",
        DisplayName = "Recall",
        Description = "Move ally entity to hand.",
        EffectTarget = new ShapeTargeting
        {
            Shape = GridSelection.Steps(GridDirection.All, 0, minDistance: 0),
            ApplyRangeBonus = false
        },
        Effects = new List<AbilityEffect>
        {
            new ReturnToHandEffect
            {
                Relation = Occupant.Ally
            }
        }
    };

    public static readonly AbilityConfig SpellDraw = new()
    {
        Id = "SpellDraw",
        DisplayName = "Accelerate",
        Effects = new List<AbilityEffect>
        {
            new DrawEffect
            {
                Amount = 2
            }
        }
    };

    public static readonly AbilityConfig SpellGeyser = new()
    {
        Id = "SpellGeyser",
        DisplayName = "Geyser",
        EffectTarget = new ShapeTargeting
        {
            Shape = GridSelection.Steps(GridDirection.All, 0, minDistance: 0),
            ApplyRangeBonus = false
        },
        Effects = new List<AbilityEffect>
        {
            new DamageEffect
            {
                Relation = Occupant.Occupied,
                Amount = 1
            },
            new SetTerrainEffect
            {
                Terrain = TerrainType.Water
            }
        }
    };

    public static readonly AbilityConfig SpellFireball = new()
    {
        Id = "SpellFireball",
        DisplayName = "Fireball",
        EffectTarget = new ShapeTargeting
        {
            Shape = GridSelection.Steps(GridDirection.Orthogonal, 3, minDistance: 0),
            ApplyRangeBonus = false
        },
        Effects = new List<AbilityEffect>
        {
            new DamageEffect
            {
                Relation = Occupant.Occupied,
                Amount = 2
            }
        }
    };

    public static readonly AbilityConfig SpellReturn = new()
    {
        Id = "SpellReturn",
        DisplayName = "Return",
        Description = "Move entity to owner's hand.",
        EffectTarget = new ShapeTargeting
        {
            Shape = GridSelection.Steps(GridDirection.All, 0, minDistance: 0),
            ApplyRangeBonus = false
        },
        Effects = new List<AbilityEffect>
        {
            new ReturnToHandEffect
            {
                Relation = Occupant.Occupied
            }
        }
    };

    public static readonly AbilityConfig SpellFlashFreeze = new()
    {
        Id = "SpellFlashFreeze",
        DisplayName = "Flash Freeze",
        Description = "Stun entities.",
        EffectTarget = new ShapeTargeting
        {
            Shape = GridSelection.Ray(GridDirection.All, 3, minDistance: 0),
            ApplyRangeBonus = false
        },
        Effects = new List<AbilityEffect>
        {
            new DamageEffect
            {
                Relation = Occupant.Occupied,
                Amount = 2
            },
            new StatusEffect
            {
                Relation = Occupant.Occupied,
                Status = "Stun",
                Amount = 1
            }
        }
    };

    public static readonly AbilityConfig SpellCollapse = new()
    {
        Id = "SpellCollapse",
        DisplayName = "Collapse",
        Description = "Can only target empty squares.",
        EffectTarget = new ShapeTargeting
        {
            Shape = GridSelection.Steps(GridDirection.All, 0, minDistance: 0),
            ApplyRangeBonus = false
        },
        Effects = new List<AbilityEffect>
        {
            new SetTerrainEffect
            {
                Terrain = TerrainType.Chasm,
                RequireEmpty = true
            }
        }
    };

    public static readonly AbilityConfig SpellAbduct = new()
    {
        Id = "SpellAbduct",
        DisplayName = "Abduct",
        Description = "Move entity to hand.",
        EffectTarget = new ShapeTargeting
        {
            Shape = GridSelection.Steps(GridDirection.All, 0, minDistance: 0),
            ApplyRangeBonus = false
        },
        Effects = new List<AbilityEffect>
        {
            new ReturnToHandEffect
            {
                Relation = Occupant.Occupied,
                ToCasterHand = true
            }
        }
    };

    public static readonly AbilityConfig SpellDestroy = new()
    {
        Id = "SpellDestroy",
        DisplayName = "Assassinate",
        Description = "Kill entity.",
        EffectTarget = new ShapeTargeting
        {
            Shape = GridSelection.Steps(GridDirection.All, 0, minDistance: 0),
            ApplyRangeBonus = false
        },
        Effects = new List<AbilityEffect>
        {
            new KillEffect
            {
                Relation = Occupant.Occupied
            }
        }
    };
}
