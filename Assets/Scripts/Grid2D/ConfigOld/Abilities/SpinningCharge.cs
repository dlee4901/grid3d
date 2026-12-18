using System.Collections.Generic;

public static partial class AbilityConfigs
{
    public static readonly AbilityConfig SpinningCharge = new()
    {
        Id = "SpinningCharge",
        DisplayName = "Spinning Charge",
        Cooldown = 2,
        Description = "Charge up to 2 squares in a direction, dealing 2 damage to surrounding enemies and reducing their positive Defense to 0.",
        Effects = new List<AbilityEffect>
        {
            new ChargeEffect
            {
                Distance = 2,
                Damage = 2,
                StripPositiveDefense = true
            }
        },
        Targeting = new DirectionTargetingOld
        {
            EffectArea = new GridSelection
            {
                Traversals = new List<GridTraversal>
                {
                    new GridTraversal
                    {
                        Direction = GridDirection.Orthogonal,
                        Linear = true,
                        MaxDistance = 1,
                        Passthrough = Occupant.Any
                    }
                }
            }
        }
    };
}
