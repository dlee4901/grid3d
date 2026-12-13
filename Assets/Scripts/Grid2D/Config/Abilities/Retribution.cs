using System.Collections.Generic;

public static partial class AbilityConfigs
{
    public static readonly AbilityConfig Retribution = new()
    {
        Id = "Retribution",
        DisplayName = "Retribution",
        Description = "When attacked by an adjacent unit, deal {Damage} damage to the attacker.",
        Trigger = new Trigger
        {
            On = GameEvent.DamageTaken,
            When = Is.AbilityDamage,
            Range = new GridSelection
            {
                MinDistance = 1,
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
        },
        Effects = new List<AbilityEffect>
        {
            new DamageEffect
            {
                Relation = Occupant.Units & ~Occupant.Self,
                Amount = 3
            }
        }
    };
}
