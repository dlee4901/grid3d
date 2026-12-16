using System.Collections.Generic;

public static partial class NewUnitConfigs { }

public static partial class NewAbilityConfigs
{
    private static PositionTargeting MovePattern(GridDirection direction, int distance, bool linear)
    {
        return new PositionTargeting
        {
            SelectableArea = new GridSelection
            {
                MinDistance = 1,
                Traversals = new List<GridTraversal>
                {
                    new GridTraversal
                    {
                        Direction = direction,
                        MaxDistance = distance,
                        Linear = linear,
                        Passthrough = Occupant.Empty
                    }
                }
            }
        };
    }

    public static readonly AbilityConfig MoveOrthogonal1 = new()
    {
        Id = "MoveOrthogonal1",
        DisplayName = "Step",
        Cooldown = 0,
        Description = "Move 1 square.",
        Effects = new List<AbilityEffect>
        {
            new MoveEffect()
        },
        Targeting = MovePattern(GridDirection.Orthogonal, 1, linear: true)
    };

    public static readonly AbilityConfig MoveOrthogonal2 = new()
    {
        Id = "MoveOrthogonal2",
        DisplayName = "March",
        Cooldown = 0,
        Description = "Move up to 2 orthogonal steps.",
        Effects = new List<AbilityEffect>
        {
            new MoveEffect()
        },
        Targeting = MovePattern(GridDirection.Orthogonal, 2, linear: false)
    };

    public static readonly AbilityConfig MoveOrthogonal3 = new()
    {
        Id = "MoveOrthogonal3",
        DisplayName = "Sprint",
        Cooldown = 0,
        Description = "Move up to 3 orthogonal steps.",
        Effects = new List<AbilityEffect>
        {
            new MoveEffect()
        },
        Targeting = MovePattern(GridDirection.Orthogonal, 3, linear: false)
    };

    public static readonly AbilityConfig MoveLinear2 = new()
    {
        Id = "MoveLinear2",
        DisplayName = "Stride",
        Cooldown = 0,
        Description = "Move up to 2 squares in a straight line.",
        Effects = new List<AbilityEffect>
        {
            new MoveEffect()
        },
        Targeting = MovePattern(GridDirection.Orthogonal, 2, linear: true)
    };

    public static readonly AbilityConfig MoveDiagonal2 = new()
    {
        Id = "MoveDiagonal2",
        DisplayName = "Glide",
        Cooldown = 0,
        Description = "Move up to 2 squares diagonally without changing facing.",
        Effects = new List<AbilityEffect>
        {
            new MoveEffect()
        },
        Targeting = MovePattern(GridDirection.Diagonal, 2, linear: true)
    };
}

public static partial class NewStatusConfigs { }

public static partial class NewTerrainConfigs { }

public static partial class NewMapConfigs { }
