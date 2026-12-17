using System.Collections.Generic;

internal static class EffectResolver
{
    internal static void Run(in EffectContext cast, EffectTargeting target, GridSteps steps, List<AbilityEffect> effects)
    {
        if (target is ProjectileTargeting projectile)
        {
            RunProjectile(cast, steps, effects, projectile.MaxHits);
            return;
        }
        Run(cast, steps, effects);
    }

    internal static void Run(in EffectContext cast, GridSteps steps, List<AbilityEffect> effects)
    {
        if (effects == null || effects.Count == 0) return;
        var state = cast.State;
        for (var group = 0; group < steps.GroupCount; group++)
        {
            var slots = Slots(state, steps, group);
            foreach (var effect in effects)
            foreach (var (position, slotTarget, distance, direction) in slots)
            {
                if (effect.Relation == Occupant.Empty)
                {
                    var emptyCtx = cast.At(position, state.GetEntity(position), distance, direction);
                    if (effect.Affects(emptyCtx)) effect.Apply(emptyCtx);
                    continue;
                }
                var target = slotTarget;
                if (target != null && state.GetEntity(target.Position) != target) target = null;
                var ctx = cast.At(target?.Position ?? position, target, distance, direction);
                if (effect.Affects(ctx)) effect.Apply(ctx);
            }
        }
    }

    internal static void RunProjectile(in EffectContext cast, GridSteps steps, List<AbilityEffect> effects, int maxHits = 0)
    {
        if (effects == null || effects.Count == 0) return;
        var state = cast.State;
        for (var group = 0; group < steps.GroupCount; group++)
        {
            RunProjectileGroup(cast, state, steps, group, effects, maxHits);
        }
    }

    internal static bool AffectsAny(in EffectContext cast, GridSteps steps, List<AbilityEffect> effects)
    {
        if (effects == null) return false;
        for (var group = 0; group < steps.GroupCount; group++)
        foreach (var (position, target, distance, direction) in Slots(cast.State, steps, group))
        foreach (var effect in effects)
            if (effect.Affects(cast.At(position, target, distance, direction))) return true;
        return false;
    }

    private static void RunProjectileGroup(in EffectContext cast, GridState state, GridSteps steps, int group,
                                           List<AbilityEffect> effects, int maxHits)
    {
        var buckets = DistanceBuckets(state, steps, group);
        var hits = 0;
        foreach (var bucket in buckets.Values)
        {
            var bucketSlots = OrderBucket(state, steps, group, bucket.Occupied, bucket.Empty);
            if (maxHits > 0)
            {
                foreach (var (position, slotTarget, distance, direction) in bucketSlots)
                {
                    if (slotTarget != null && hits >= maxHits) return;
                    var applied = false;
                    foreach (var effect in effects)
                    {
                        var target = slotTarget;
                        if (target != null && state.GetEntity(target.Position) != target) target = null;
                        var ctx = cast.At(target?.Position ?? position, target, distance, direction);
                        if (!effect.Affects(ctx)) continue;
                        effect.Apply(ctx);
                        applied = true;
                    }
                    if (slotTarget != null && applied)
                    {
                        hits++;
                        if (hits >= maxHits) return;
                    }
                }
                continue;
            }
            foreach (var effect in effects)
            foreach (var (position, slotTarget, distance, direction) in bucketSlots)
            {
                var target = slotTarget;
                if (target != null && state.GetEntity(target.Position) != target) target = null;
                var ctx = cast.At(target?.Position ?? position, target, distance, direction);
                if (effect.Affects(ctx)) effect.Apply(ctx);
            }
        }
    }

    private static SortedDictionary<int, (HashSet<Entity> Occupied, List<GridPosition> Empty)> DistanceBuckets(
        GridState state, GridSteps steps, int group)
    {
        var buckets = new SortedDictionary<int, (HashSet<Entity> Occupied, List<GridPosition> Empty)>();
        foreach (var position in steps.GetPositions(group))
        {
            var distance = steps.GetShortestDistance(position, group);
            if (!buckets.TryGetValue(distance, out var bucket))
            {
                bucket = (new HashSet<Entity>(), new List<GridPosition>());
                buckets[distance] = bucket;
            }
            if (state.TryGetEntity(position, out var entity)) bucket.Occupied.Add(entity);
            else bucket.Empty.Add(position);
        }
        return buckets;
    }

    private static List<(GridPosition, Entity, int, GridDirection?)> OrderBucket(
        GridState state, GridSteps steps, int group, HashSet<Entity> occupied, List<GridPosition> empty)
    {
        empty.Sort((a, b) => a.Dim1.CompareTo(b.Dim1));
        var slots = new List<(GridPosition, Entity, int, GridDirection?)>();
        foreach (var entity in state.ResolutionOrder.GetOrderByPriority(occupied))
            slots.Add((entity.Position, entity, steps.GetShortestDistance(entity.Position, group), steps.GetStepDirection(entity.Position, group)));
        foreach (var position in empty)
            slots.Add((position, null, steps.GetShortestDistance(position, group), steps.GetStepDirection(position, group)));
        return slots;
    }

    private static List<(GridPosition, Entity, int, GridDirection?)> Slots(GridState state, GridSteps steps, int group)
    {
        var occupied = new HashSet<Entity>();
        var empty = new List<GridPosition>();
        foreach (var position in steps.GetPositions(group))
            if (state.TryGetEntity(position, out var entity)) occupied.Add(entity);
            else empty.Add(position);
        return OrderBucket(state, steps, group, occupied, empty);
    }
}
