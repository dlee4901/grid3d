using System;

[Flags]
public enum Occupant
{
    None = 0,
    Self = 1 << 0,
    Enemy = 1 << 1,
    Ally = 1 << 2,
    Obstacle = 1 << 3,
    Empty = 1 << 4,
    Hostile = Enemy | Obstacle,
    Units = Self | Enemy | Ally,
    Occupied = Units | Obstacle,
    Any = Occupied | Empty
}

public static class Occupants
{
    public static Occupant Of(Entity source, Entity target)
        => target == null ? Occupant.Empty : Between(source, target);

    public static Occupant Between(Entity source, Entity target)
    {
        if (source == null) return Occupant.Obstacle;
        if (ReferenceEquals(source, target) || (source.Uid > 0 && source.Uid == target.Uid)) return Occupant.Self;
        if (source.IsObstacle || target.IsObstacle) return Occupant.Obstacle;
        if (!source.TryGetComponent<ControlComponent>(out var sourceControl)
            || !target.TryGetComponent<ControlComponent>(out var targetControl)
            || sourceControl.PlayerController == 0
            || targetControl.PlayerController == 0)
            return Occupant.Obstacle;
        return sourceControl.IsAlly(targetControl) ? Occupant.Ally : Occupant.Enemy;
    }

    public static Occupant At(GridState grid, GridPosition position, Entity source)
        => Of(source, grid.GetEntity(position));
}
