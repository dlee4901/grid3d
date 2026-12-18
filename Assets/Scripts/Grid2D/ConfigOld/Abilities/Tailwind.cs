using System.Collections.Generic;

public static partial class AbilityConfigs
{
    public static readonly AbilityConfig Tailwind = new()
    {
        Id = "Tailwind",
        DisplayName = "Tailwind",
        Description = "Surrounding allies and self have +1 Speed.",
        Auras = new List<StatusAura>
        {
            new()
            {
                Status = "Speed",
                Amount = 1,
                Relation = Occupant.Self | Occupant.Ally,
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
                }
            }
        }
    };
}
