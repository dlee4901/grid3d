using System.Collections.Generic;

public static partial class AbilityConfigs
{
    public static readonly AbilityConfig Sanctuary = new()
    {
        Id = "Sanctuary",
        DisplayName = "Sanctuary",
        Description = "All entities in surrounding squares and self have +1 Defense.",
        Auras = new List<StatusAura>
        {
            new()
            {
                Status = "Defense",
                Amount = 1,
                Relation = Occupant.Units,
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
