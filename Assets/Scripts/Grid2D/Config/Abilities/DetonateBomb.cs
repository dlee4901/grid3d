using System.Collections.Generic;

public static partial class AbilityConfigs
{
    public static readonly AbilityConfig DetonateBomb = new()
    {
        Id = "DetonateBomb",
        DisplayName = "Detonate Bomb",
        Cooldown = 2,
        Description = "Detonate a Bomb within 2 squares, or target self to deal 4 damage to surrounding entities and self.",
        Effects = new List<AbilityEffect>
        {
            new DetonateBombEffect
            {
                Relation = Occupant.Units,
                When = Is.Unit("Bomb") | Is.SelfTarget,
                SelfDamage = 4
            }
        },
        Targeting = new PositionTargetingOld
        {
            SelectableArea = new GridSelection
            {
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
            }
        }
    };
}
