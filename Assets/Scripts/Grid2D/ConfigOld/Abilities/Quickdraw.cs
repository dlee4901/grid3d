using System.Collections.Generic;

public static partial class AbilityConfigs
{
    public static readonly AbilityConfig Quickdraw = new()
    {
        Id = "Quickdraw",
        DisplayName = "Quickdraw",
        Description = "Fire forward up to 4 squares, dealing {Damage} damage to the first unit hit.",
        Cooldown = 2,
        Keywords = Keyword.Opener,
        Effects = new List<AbilityEffect>
        {
            new DamageEffect
            {
                Relation = Occupant.Units & ~Occupant.Self,
                When = Var.SourceCounter("Six Shooter") > 0,
                Amount = 2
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
                        MaxDistance = 4,
                        Passthrough = Occupant.Any
                    }
                }
            }
        }
    };
}
