using System.Collections.Generic;

public static partial class AbilityConfigs
{
    public static readonly AbilityConfig PiercingShot = new()
    {
        Id = "PiercingShot",
        DisplayName = "Piercing Shot",
        Cooldown = 2,
        Description = "Fire a piercing arrow up to 3 squares in a line, dealing {Damage} damage to enemies. Deals 1 less damage for each enemy already hit.",
        Effects = new List<AbilityEffect>
        {
            new PiercingDamageEffect
            {
                Range = 3,
                Amount = 3,
                Falloff = 1,
                TargetRelation = Occupant.Enemy,
                Area = true,
                When = Var.Distance <= 1
            }
        },
        Targeting = new DirectionTargetingOld
        {
            EffectArea = new GridSelection
            {
                MinDistance = 1,
                Traversals = new List<GridTraversal>
                {
                    new GridTraversal
                    {
                        Direction = GridDirection.Orthogonal,
                        Linear = true,
                        MaxDistance = 3,
                        Passthrough = Occupant.Any
                    }
                }
            }
        }
    };
}
