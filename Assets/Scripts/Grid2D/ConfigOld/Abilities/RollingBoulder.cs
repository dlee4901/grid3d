using System.Collections.Generic;

public static partial class AbilityConfigs
{
    public static readonly AbilityConfig RollingBoulder = new()
    {
        Id = "RollingBoulder",
        DisplayName = "Rolling Boulder",
        Cooldown = 2,
        Description = "Deal 3 damage to the first entity hit up to 3 squares away, then summon a Stone where the boulder stopped.",
        Effects = new List<AbilityEffect>
        {
            new BoulderEffect
            {
                Range = 3,
                Damage = 3,
                SpawnUnit = "Stone",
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
