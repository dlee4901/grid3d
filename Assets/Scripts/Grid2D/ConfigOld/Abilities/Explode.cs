using System.Collections.Generic;

public static partial class AbilityConfigs
{
    public static readonly AbilityConfig Explode = new()
    {
        Id = "Explode",
        DisplayName = "Explode",
        Description = "On death, deal {Damage} damage to surrounding entities.",
        Trigger = new Trigger
        {
            On = GameEvent.Died
        },
        Area = new GridSelection
        {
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
        },
        Effects = new List<AbilityEffect>
        {
            new DamageEffect
            {
                Relation = Occupant.Units,
                Amount = 4,
                Area = true
            }
        }
    };
}
