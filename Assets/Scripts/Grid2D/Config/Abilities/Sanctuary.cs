using System.Collections.Generic;

public static partial class AbilityConfigs
{
    public static readonly AbilityConfig Sanctuary = new()
    {
        Id = "Sanctuary",
        DisplayName = "Sanctuary",
        Description = "All units within 2 squares have +1 Defense.",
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
                        new()
                        {
                            Direction = GridDirection.Orthogonal,
                            Linear = false,
                            MaxDistance = 2,
                            Passthrough = Occupant.Any
                        }
                    }
                }
            }
        }
    };
}
