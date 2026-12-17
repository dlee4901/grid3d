using System.Collections.Generic;

public abstract class EffectTargeting
{
    public abstract GridSteps Resolve(GridSource origin);

    public GridSteps Resolve(GridSource origin, int distanceBonus)
    {
        ResolveTarget(origin, out var steps, distanceBonus);
        return steps;
    }

    internal virtual EffectTargeting ResolveTarget(GridSource origin, out GridSteps steps, int distanceBonus = 0)
    {
        steps = Resolve(origin);
        return this;
    }
}

public sealed class AreaTargeting : EffectTargeting
{
    public GridSelection Shape { get; init; }

    public override GridSteps Resolve(GridSource origin)
    {
        if (Shape == null) return new GridSteps();
        return Shape.GetGridSteps(origin);
    }
}

public sealed class ProjectileTargeting : EffectTargeting
{
    public GridSelection Shape { get; init; }
    public int MaxHits { get; init; }
    public bool ScaleToEventDistance { get; init; }

    public override GridSteps Resolve(GridSource origin)
    {
        if (Shape == null) return new GridSteps();
        return Shape.GetGridSteps(origin);
    }

    internal override EffectTargeting ResolveTarget(GridSource origin, out GridSteps steps, int distanceBonus = 0)
    {
        if (Shape == null)
        {
            steps = new GridSteps();
            return this;
        }
        steps = ScaleToEventDistance ? Shape.GetGridSteps(origin, distanceBonus) : Shape.GetGridSteps(origin);
        return this;
    }
}

public sealed class SeekTargeting : EffectTargeting
{
    public enum SeekRule { LowestHealth, HighestHealth, Closest, Farthest }

    public GridSelection Range { get; init; }
    public Occupant Filter { get; init; } = Occupant.Enemy;
    public SeekRule Rule { get; init; } = SeekRule.LowestHealth;
    public EffectTargeting Impact { get; init; }

    public override GridSteps Resolve(GridSource origin)
    {
        ResolveTarget(origin, out var steps);
        return steps;
    }

    internal override EffectTargeting ResolveTarget(GridSource origin, out GridSteps steps, int distanceBonus = 0)
    {
        var picked = Pick(origin);
        if (picked == null)
        {
            steps = new GridSteps();
            return this;
        }
        if (Impact != null)
        {
            return Impact.ResolveTarget(new GridSource(origin.Grid, picked.Position, origin.Entity), out steps, distanceBonus);
        }
        steps = new GridSteps();
        steps.Add(new GridStep(picked.Position, GridDirection.All, 0));
        return this;
    }

    private Entity Pick(GridSource origin)
    {
        if (Range == null) return null;
        var candidates = Range.GetGridSteps(origin);
        var matching = new HashSet<Entity>();
        foreach (var position in candidates.GetPositions())
        {
            if (!origin.Grid.TryGetEntity(position, out var entity)) continue;
            if ((Filter & Occupants.Of(origin.Entity, entity)) == 0) continue;
            matching.Add(entity);
        }
        if (matching.Count == 0) return null;

        Entity best = null;
        var bestScore = int.MaxValue;
        foreach (var entity in origin.Grid.ResolutionOrder.GetOrderByPriority(matching))
        {
            var score = Score(entity, candidates.GetShortestDistance(entity.Position));
            if (best == null || score < bestScore)
            {
                best = entity;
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
