using System.Collections.Generic;

public static partial class AbilityConfigs
{
    public static readonly AbilityConfig Deflect = new()
    {
        Id = "Deflect",
        DisplayName = "Deflect",
        Description = "When damage is mitigated by Block, deal the mitigated amount to the attacker if in range.",
        Trigger = new Trigger
        {
            On = GameEvent.DamageBlocked,
            When = Is.PositiveDamage,
            Range = new GridSelection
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
            new DamageEffect
            {
                Relation = Occupant.Units & ~Occupant.Self,
                Amount = Var.EventDamage
            }
        }
    };
}
