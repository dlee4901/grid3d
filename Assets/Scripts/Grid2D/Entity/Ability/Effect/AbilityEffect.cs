using System.Collections.Generic;

public readonly struct EffectContext
{
    public readonly GridSource Origin;
    public readonly Ability Ability;
    public readonly ITriggered Triggered;
    public readonly TriggerEvent Event;
    public readonly IReadOnlyList<GridPosition> Path;
    public readonly IReadOnlyList<GridPosition> Targets;
    public readonly GridPosition Position;
    public readonly Entity Target;
    public readonly int Distance;
    public readonly GridDirection? Direction;
    public readonly bool IsArea;

    public GridState State => Origin.Grid;
    public Entity Source => Origin.Entity;
    public DamageRoll Damage => Event?.Damage;

    internal EffectContext(GridSource origin, Ability ability, ITriggered triggered = null, TriggerEvent evt = null,
                           IReadOnlyList<GridPosition> path = null, IReadOnlyList<GridPosition> targets = null)
        : this(origin, ability, triggered, evt, path, targets, origin.Position, origin.Entity, 0, null, false) { }

    private EffectContext(GridSource origin, Ability ability, ITriggered triggered, TriggerEvent evt,
                          IReadOnlyList<GridPosition> path, IReadOnlyList<GridPosition> targets,
                          GridPosition position, Entity target, int distance, GridDirection? direction, bool isArea)
    {
        Origin = origin;
        Ability = ability;
        Triggered = triggered;
        Event = evt;
        Path = path;
        Targets = targets;
        Position = position;
        Target = target;
        Distance = distance;
        Direction = direction;
        IsArea = isArea;
    }

    internal EffectContext At(GridPosition position, Entity target, int distance, GridDirection? direction = null)
        => new(Origin, Ability, Triggered, Event, Path, Targets, position, target, distance, ResolveDirection(Origin.Position, position, direction), IsArea);

    private static GridDirection? ResolveDirection(GridPosition origin, GridPosition position, GridDirection? stepDirection)
    {
        if (stepDirection.HasValue)
        {
            var index = (int)stepDirection.Value;
            if (index >= 0 && index < GridTraversal.UnidirectionalCount) return stepDirection.Value;
        }
        if (!position.Equals(origin)) return GridUtil.DirectionBetween(origin, position);
        return null;
    }

    internal EffectContext WithOrigin(GridSource origin)
        => new(origin, Ability, Triggered, Event, Path, Targets, origin.Position, origin.Entity, 0, null, IsArea);

    internal EffectContext WithArea(bool isArea)
        => new(Origin, Ability, Triggered, Event, Path, Targets, Position, Target, Distance, Direction, isArea);
}

public abstract class AbilityEffect
{
    public Occupant Relation { get; init; } = Occupant.Occupied;
    public Condition When { get; init; } = Condition.Always;
    public string DescriptionToken { get; init; }
    protected virtual string DefaultDescriptionToken => null;
    public string EffectiveDescriptionToken => DescriptionToken ?? DefaultDescriptionToken;
    internal bool MatchesToken(string token) => EffectiveDescriptionToken == token;
    internal abstract void Apply(in EffectContext ctx);

    public virtual string DescribeClause(bool compact, string formattedValue) => null;

    public virtual bool TryGetValueRange(GridState state, out int min, out int max)
    {
        min = max = 0;
        return false;
    }

    internal virtual bool Affects(in EffectContext ctx)
    {
        return (Relation & Occupants.Of(ctx.Source, ctx.Target)) != 0 && When.Eval(ctx);
    }
}
