using System;

public static class GridUtil
{
    public static readonly (int dx, int dy)[] OrthogonalOffsets =
    {
        (0, 1),
        (1, 0),
        (0, -1),
        (-1, 0)
    };

    public static (int dx, int dy) OffsetOf(GridDirectionFacing facing)
    {
        switch (facing)
        {
            case GridDirectionFacing.North:
                return (0, 1);
            case GridDirectionFacing.East:
                return (1, 0);
            case GridDirectionFacing.South:
                return (0, -1);
            default:
                return (-1, 0);
        }
    }

    public static (int dx, int dy) OffsetOf(GridDirection direction)
    {
        switch (direction)
        {
            case GridDirection.North:
                return (0, 1);
            case GridDirection.NorthEast:
                return (1, 1);
            case GridDirection.East:
                return (1, 0);
            case GridDirection.SouthEast:
                return (1, -1);
            case GridDirection.South:
                return (0, -1);
            case GridDirection.SouthWest:
                return (-1, -1);
            case GridDirection.West:
                return (-1, 0);
            case GridDirection.NorthWest:
                return (-1, 1);
            default:
                return (0, 0);
        }
    }

    public static GridDirection ToDirection(GridDirectionFacing facing)
    {
        return (GridDirection)((int)facing * 2);
    }

    public static GridPosition AdjacentOf(GridPosition position, GridDirectionFacing facing)
    {
        return position.Add(OffsetOf(facing));
    }

    public static bool IsValidFacing(GridPosition position, GridDirectionFacing facing)
    {
        return position.IsValid() && AdjacentOf(position, facing).IsValid();
    }

    public static bool TryGetFacing(GridPosition from, GridPosition to, out GridDirectionFacing facing)
    {
        var dx = to.Dim2.x - from.Dim2.x;
        var dy = to.Dim2.y - from.Dim2.y;
        if (dx == 0 && dy == 1)
        {
            facing = GridDirectionFacing.North;
            return true;
        }
        if (dx == 1 && dy == 0)
        {
            facing = GridDirectionFacing.East;
            return true;
        }
        if (dx == 0 && dy == -1)
        {
            facing = GridDirectionFacing.South;
            return true;
        }
        if (dx == -1 && dy == 0)
        {
            facing = GridDirectionFacing.West;
            return true;
        }
        facing = GridDirectionFacing.North;
        return false;
    }

    public static GridDirectionFacing DefaultFacing(GridPosition position, GridDirectionFacing preferred)
    {
        var order = new[]
        {
            preferred,
            (GridDirectionFacing)(((int)preferred + 2) % 4),
            (GridDirectionFacing)(((int)preferred + 1) % 4),
            (GridDirectionFacing)(((int)preferred + 3) % 4)
        };
        foreach (var candidate in order)
        {
            if (IsValidFacing(position, candidate)) return candidate;
        }
        return preferred;
    }

    public static GridDirectionFacing ClosestOrthogonalFacing(GridPosition from, GridPosition to, GridDirectionFacing current)
    {
        var dx = to.Dim2.x - from.Dim2.x;
        var dy = to.Dim2.y - from.Dim2.y;
        if (dx == 0 && dy == 0) return current;
        var ax = Math.Abs(dx);
        var ay = Math.Abs(dy);
        if (ax > ay)
        {
            return dx > 0 ? GridDirectionFacing.East : GridDirectionFacing.West;
        }
        if (ay > ax)
        {
            return dy > 0 ? GridDirectionFacing.North : GridDirectionFacing.South;
        }
        var horiz = dx > 0 ? GridDirectionFacing.East : GridDirectionFacing.West;
        var vert = dy > 0 ? GridDirectionFacing.North : GridDirectionFacing.South;
        return TurnSteps(current, vert) <= TurnSteps(current, horiz) ? vert : horiz;
    }

    private static int TurnSteps(GridDirectionFacing a, GridDirectionFacing b)
    {
        var diff = Math.Abs((int)a - (int)b);
        return diff > 2 ? 4 - diff : diff;
    }

    public static GridDirection? DirectionOf(int dx, int dy)
    {
        var sx = Math.Sign(dx);
        var sy = Math.Sign(dy);
        if (sx == 0 && sy == 0) return null;
        return (sx, sy) switch
        {
            (0, 1) => GridDirection.North,
            (1, 1) => GridDirection.NorthEast,
            (1, 0) => GridDirection.East,
            (1, -1) => GridDirection.SouthEast,
            (0, -1) => GridDirection.South,
            (-1, -1) => GridDirection.SouthWest,
            (-1, 0) => GridDirection.West,
            _ => GridDirection.NorthWest
        };
    }

    public static GridDirection DirectionBetween(GridPosition from, GridPosition to)
    {
        var dx = Math.Sign(to.Dim2.x - from.Dim2.x);
        var dy = Math.Sign(to.Dim2.y - from.Dim2.y);
        return (dx, dy) switch
        {
            (0, 1) => GridDirection.North,
            (1, 1) => GridDirection.NorthEast,
            (1, 0) => GridDirection.East,
            (1, -1) => GridDirection.SouthEast,
            (0, -1) => GridDirection.South,
            (-1, -1) => GridDirection.SouthWest,
            (-1, 0) => GridDirection.West,
            _ => GridDirection.NorthWest
        };
    }
}
