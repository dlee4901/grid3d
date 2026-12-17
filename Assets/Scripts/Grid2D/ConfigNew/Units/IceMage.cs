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
            "IceMageTurnEnd"
        }
    };
}

public static partial class NewAbilityConfigs
{
    public static readonly AbilityConfig IceMageSummon = new()
    {
        Id = "IceMageSummon",
        DisplayName = "Flash Freeze",
        Description = "On summon, apply {Stun} to self and orthogonally adjacent units.",
        Trigger = new Trigger
        {
            On = GameEvent.Summoned
        },
        EffectTarget = new AreaTargeting
        {
            Shape = new GridSelection
            {
                MinDistance = 0,
                Traversals = new List<GridTraversal>
                {
                    new GridTraversal
                    {
                        Direction = GridDirection.Orthogonal,
                        Linear = false,
                        MaxDistance = 1,
                        Passthrough = Occupant.Any
                    }
                }
            }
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
        Description = "On move, deal {Damage} damage to units within 2 squares in straight lines.",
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
                        Direction = GridDirection.All,
                        Linear = true,
                        MaxDistance = 2,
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
            }
        }
    };

    public static readonly AbilityConfig IceMageTurnEnd = new()
    {
        Id = "IceMageTurnEnd",
        DisplayName = "Permafrost",
        Cooldown = 1,
        Description = "At the end of turn, freeze surrounding squares for 2 rounds.",
        Trigger = new Trigger
        {
            On = GameEvent.TurnEnd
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
                        Linear = false,
                        MaxDistance = 1,
                        Passthrough = Occupant.Any
                    }
                }
            }
        },
        Effects = new List<AbilityEffect>
        {
            new TerrainEffect
            {
                Relation = Occupant.Any,
                Terrain = TerrainType.Freezing,
                Rounds = 2
            }
        }
    };
}
