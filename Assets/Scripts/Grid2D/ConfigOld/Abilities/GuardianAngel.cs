using System.Collections.Generic;

public static partial class AbilityConfigs
{
    public static readonly AbilityConfig GuardianAngel = new()
    {
        Id = "Guardian Angel",
        DisplayName = "Guardian Angel",
        Description = "Starts with 2 charges. When an ally within 4 squares dies, revive it with 1 health.",
        Counter = 2,
        Trigger = new Trigger
        {
            On = GameEvent.Died,
            Subject = Occupant.Ally,
            When = Var.Count > 0 & Is.SubjectTileEmpty,
            Range = new GridSelection
            {
                MinDistance = 1,
                Traversals = new List<GridTraversal>
                {
                    new GridTraversal
                    {
                        Direction = GridDirection.Orthogonal,
                        Linear = false,
                        MaxDistance = 4,
                        Passthrough = Occupant.Any
                    }
                }
            }
        },
        Effects = new List<AbilityEffect>
        {
            new SpawnEffect
            {
                Relation = Occupant.Self,
                Subject = true,
                Health = 1
            },
            new AbilityCounterEffect
            {
                Relation = Occupant.Self,
                Ability = "Guardian Angel",
                Amount = -1
            }
        }
    };
}
