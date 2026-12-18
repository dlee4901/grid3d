using System.Collections.Generic;

public static partial class AbilityConfigs
{
    public static readonly AbilityConfig SniperShot = new()
    {
        Id = "SniperShot",
        DisplayName = "Sniper Shot",
        Cooldown = 2,
        Description = "Requires Readied. Deal {Damage} damage to the first entity hit in front and lose Readied.",
        Effects = new List<AbilityEffect>
        {
            new DamageEffect
            {
                Relation = Occupant.Units & ~Occupant.Self,
                Amount = 1,
                When = Var.SourceStatus("Readied") > 0
            },
            new StatusEffect
            {
                Relation = Occupant.Units & ~Occupant.Self,
                OnCaster = true,
                Status = "Readied",
                Amount = -1,
                When = Var.SourceStatus("Readied") > 0
            }
        },
        Targeting = new DirectionTargetingOld
        {
            MaxHits = 1,
            EffectArea = new GridSelection
            {
                MinDistance = 1,
                Traversals = new List<GridTraversal>
                {
                    new GridTraversal
                    {
                        Direction = GridDirection.North,
                        Linear = true,
                        MaxDistance = 6,
                        Passthrough = Occupant.Any
                    }
                }
            }
        }
    };
}
