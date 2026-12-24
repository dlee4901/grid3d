using System.Collections.Generic;
using System.Linq;

public readonly struct PreviewLine
{
    public GridPosition From { get; }
    public GridPosition To { get; }
    public bool Blocked { get; }

    public PreviewLine(GridPosition from, GridPosition to, bool blocked = false)
    {
        From = from;
        To = to;
        Blocked = blocked;
    }
}

public sealed class EffectStep
{
    public EffectTargeting Target { get; init; }
    public List<AbilityEffect> Effects { get; init; }
    public bool FromPrevious { get; init; }

    public static void CollectPositions(GridSource origin, IReadOnlyList<EffectStep> steps, int eventDistance, HashSet<GridPosition> positions)
    {
        EffectResolver.CollectStepPositions(origin, steps, eventDistance, positions);
    }

    public static void CollectPreview(GridSource origin, IReadOnlyList<EffectStep> steps, int eventDistance,
                                      HashSet<GridPosition> rangeTiles, HashSet<GridPosition> effectTiles,
                                      List<PreviewLine> previewLines)
    {
        EffectResolver.CollectStepPreview(origin, steps, eventDistance, rangeTiles, effectTiles, previewLines);
    }
}

public abstract class EffectTargeting
{
    public virtual bool IsAreaDamage => false;

    public GridSteps Resolve(GridSource origin, int eventDistance = 0)
    {
        var evt = eventDistance > 0 ? new TriggerEvent(GameEvent.Moved, origin.Entity, distance: eventDistance) : null;
        return ResolveSteps(new EffectContext(origin, null, null, evt));
    }

    internal abstract GridSteps ResolveSteps(in EffectContext ctx);

    internal virtual List<GridPosition> GetAnchorPositions(in EffectContext ctx, GridSteps steps)
    {
        var positions = new List<GridPosition>();
        foreach (var position in steps.GetPositions()) positions.Add(position);
        return positions;
    }

    internal static int RangeBonusOf(Entity source)
    {
        if (source == null || !source.TryGetComponent<StatusComponent>(out var statuses)) return 0;
        foreach (var status in statuses.Statuses)
            if (status.Id == "Range") return status.Count;
        return 0;
    }
}

public sealed class ShapeTargeting : EffectTargeting
{
    public GridSelection Shape { get; init; }
    public bool? IsArea { get; init; }
    public bool IsWave { get; init; }
    public int MaxHits { get; init; }
    public Occupant HitFilter { get; init; } = Occupant.Occupied & ~Occupant.Self;
    public Value DistanceBonus { get; init; }
    public bool ApplyRangeBonus { get; init; } = true;

    public override bool IsAreaDamage => IsArea ?? (MaxHits == 0 && !IsWave);
    public bool DrawsProjectileLines => !IsAreaDamage && HasSingleLaneRay(Shape, MaxHits, DistanceBonus != null);

    public bool MatchesHit(Entity source, Entity target)
    {
        if (target == null) return false;
        return (HitFilter & Occupants.Of(source, target)) != 0;
    }

    public void AddPreviewLines(GridSource origin, GridSteps steps, List<PreviewLine> previewLines)
    {
        var state = origin.Grid;
        var source = origin.Entity;
        for (var group = 0; group < steps.GroupCount; group++)
        {
            foreach (var ray in steps.GetSteps(group).GroupBy(step => step.Direction))
            {
                GridPosition? stop = null;
                GridPosition? maxEnd = null;
                var hits = 0;
                var blocked = false;
                foreach (var step in ray.OrderBy(step => step.Distance))
                {
                    maxEnd = step.Position;
                    if (blocked) continue;
                    stop = step.Position;
                    if (MaxHits > 0 && state.TryGetEntity(step.Position, out var hit) && MatchesHit(source, hit))
                    {
                        hits++;
                        if (hits >= MaxHits) blocked = true;
                    }
                }
                if (stop.HasValue && !stop.Value.Equals(origin.Position))
                {
                    previewLines.Add(new PreviewLine(origin.Position, stop.Value, blocked: false));
                }
                if (stop.HasValue && maxEnd.HasValue && !maxEnd.Value.Equals(stop.Value))
                {
                    previewLines.Add(new PreviewLine(stop.Value, maxEnd.Value, blocked: true));
                }
            }
        }
    }

    internal override GridSteps ResolveSteps(in EffectContext ctx)
    {
        if (Shape == null) return new GridSteps();
        var bonus = DistanceBonus != null ? DistanceBonus.Eval(ctx) : 0;
        if (ApplyRangeBonus) bonus += RangeBonusOf(ctx.Origin.Entity);
        return Shape.GetGridSteps(ctx.Origin, bonus);
    }

    internal override List<GridPosition> GetAnchorPositions(in EffectContext ctx, GridSteps steps)
    {
        if (IsAreaDamage) return base.GetAnchorPositions(ctx, steps);
        return RayEndpoints(ctx.Origin, steps);
    }

    private List<GridPosition> RayEndpoints(GridSource origin, GridSteps steps)
    {
        var endpoints = new List<GridPosition>();
        var state = origin.Grid;
        var source = origin.Entity;
        for (var group = 0; group < steps.GroupCount; group++)
        {
            foreach (var ray in steps.GetSteps(group).GroupBy(step => step.Direction))
            {
                GridPosition? end = null;
                var hits = 0;
                foreach (var step in ray.OrderBy(step => step.Distance))
                {
                    end = step.Position;
                    if (MaxHits > 0 && state.TryGetEntity(step.Position, out var hit) && MatchesHit(source, hit))
                    {
                        hits++;
                        if (hits >= MaxHits) break;
                    }
                }
                if (end.HasValue) endpoints.Add(end.Value);
            }
        }
        return endpoints;
    }

    private static bool IsNonLinear(GridSelection shape)
    {
        if (shape == null || shape.Traversals == null || shape.Traversals.Count == 0) return true;
        for (var i = 0; i < shape.Traversals.Count; i++)
        {
            for (var current = shape.Traversals[i]; current != null; current = current.Chain)
            {
                if (!current.Linear) return true;
            }
        }
        return false;
    }

    private static bool HasSingleLaneRay(GridSelection shape, int maxHits, bool hasDistanceBonus)
    {
        if (shape == null || shape.Traversals == null) return false;
        for (var i = 0; i < shape.Traversals.Count; i++)
        {
            var traversal = shape.Traversals[i];
            if (traversal.StartWidth > 0) continue;
            if (maxHits > 0 || traversal.MaxDistance > 1 || hasDistanceBonus) return true;
        }
        return false;
    }
}

public sealed class SeekTargeting : EffectTargeting
{
    public enum SeekRule { LowestHealth, HighestHealth, Closest, Farthest }

    public GridSelection Range { get; init; }
    public Occupant Filter { get; init; } = Occupant.Hostile;
    public SeekRule Rule { get; init; } = SeekRule.LowestHealth;

    internal override GridSteps ResolveSteps(in EffectContext ctx)
    {
        var steps = new GridSteps();
        var picked = Pick(ctx.Origin);
        if (picked != null) steps.Add(new GridStep(picked.Position, GridDirection.All, 0));
        return steps;
    }

    internal void FaceTarget(GridSource origin)
    {
        if (!origin.Grid.IsOnBoard(origin.Entity)) return;
        var picked = Pick(origin);
        if (picked == null) return;
        origin.Entity.SetFacing(GridUtil.ClosestOrthogonalFacing(origin.Position, picked.Position, origin.Entity.Facing));
    }

    public GridSteps GetRangeSteps(GridSource origin)
    {
        if (Range == null) return new GridSteps();
        return Range.GetGridSteps(origin, RangeBonusOf(origin.Entity));
    }

    public Entity Pick(GridSource origin)
    {
        if (Range == null) return null;
        var effectiveFilter = (Filter & Occupant.Enemy) != 0 ? Filter | Occupant.Neutral : Filter;
        var candidates = GetRangeSteps(origin);
        var matching = new HashSet<Entity>();
        foreach (var position in candidates.GetPositions())
        {
            if (!origin.Grid.TryGetEntity(position, out var entity)) continue;
            if (origin.Grid.IsUntargetableBy(entity, origin.Entity)) continue;
            if ((effectiveFilter & Occupants.Of(origin.Entity, entity)) == 0) continue;
            matching.Add(entity);
        }
        if (matching.Count == 0) return null;

        Entity best = null;
        var bestIsNeutral = true;
        var bestScore = int.MaxValue;
        foreach (var entity in origin.Grid.ResolutionOrder.GetOrderByPriority(matching))
        {
            var isNeutral = Occupants.Between(origin.Entity, entity) == Occupant.Neutral;
            var score = Score(entity, candidates.GetShortestDistance(entity.Position));
            var betterPriority = bestIsNeutral && !isNeutral;
            var betterScore = isNeutral == bestIsNeutral && score < bestScore;
            if (best == null || betterPriority || betterScore)
            {
                best = entity;
                bestIsNeutral = isNeutral;
                bestScore = score;
            }
        }
        return best;
    }

    private int Score(Entity entity, int distance)
    {
        var health = entity.TryGetComponent<HealthComponent>(out var hp) ? hp.Current : int.MaxValue;
        switch (Rule)
        {
            case SeekRule.LowestHealth:
                return health;
            case SeekRule.HighestHealth:
                return -health;
            case SeekRule.Closest:
                return distance;
            case SeekRule.Farthest:
                return -distance;
            default:
                return distance;
        }
    }
}
