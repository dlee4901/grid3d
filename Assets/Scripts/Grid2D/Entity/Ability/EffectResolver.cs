using System;
using System.Collections.Generic;

internal static class EffectResolver
{
    internal static void Run(in EffectContext cast, EffectTargeting target, GridSteps steps, List<AbilityEffect> effects)
    {
        var resolvedCast = target != null ? cast.WithArea(target.IsAreaDamage) : cast;
        if (target is ShapeTargeting shape && !shape.IsAreaDamage)
        {
            RunProjectile(resolvedCast, steps, effects, shape.MaxHits, shape.HitFilter);
            return;
        }
        Run(resolvedCast, steps, effects);
    }

    internal static void RunSteps(in EffectContext cast, IReadOnlyList<EffectStep> steps)
    {
        WalkSteps(cast, steps, (step, stepCtx, gridSteps) =>
        {
            if (step.Target is SeekTargeting seek) seek.FaceTarget(stepCtx.Origin);
            if (step.Effects != null && step.Effects.Count > 0)
                Run(stepCtx, step.Target, gridSteps, step.Effects);
            return true;
        });
    }

    internal static bool AffectsAnySteps(in EffectContext cast, IReadOnlyList<EffectStep> steps)
    {
        var affected = false;
        WalkSteps(cast, steps, (step, stepCtx, gridSteps) =>
        {
            if (step.Effects == null || step.Effects.Count == 0) return true;
            if (!AffectsAny(stepCtx, gridSteps, step.Effects)) return true;
            affected = true;
            return false;
        });
        return affected;
    }

    internal static void CollectPositions(
        in EffectContext cast,
        EffectTargeting target,
        GridSteps steps,
        List<AbilityEffect> effects,
        HashSet<GridPosition> positions)
    {
        if (steps == null) return;
        if (target is ShapeTargeting shape && !shape.IsAreaDamage && shape.MaxHits > 0)
        {
            CollectProjectilePositions(cast, shape, steps, effects, positions);
            return;
        }
        for (var group = 0; group < steps.GroupCount; group++)
        {
            foreach (var position in steps.GetPositions(group)) positions.Add(position);
        }
    }

    internal static void CollectStepPositions(GridSource origin, IReadOnlyList<EffectStep> steps, int eventDistance, HashSet<GridPosition> positions)
    {
        var evt = eventDistance > 0 ? new TriggerEvent(GameEvent.Moved, origin.Entity, distance: eventDistance) : null;
        WalkSteps(new EffectContext(origin, null, null, evt), steps, (step, stepCtx, gridSteps) =>
        {
            if (step.Effects != null && step.Effects.Count > 0)
            {
                CollectPositions(stepCtx, step.Target, gridSteps, step.Effects, positions);
            }
            return true;
        });
    }

    private static void CollectProjectilePositions(
        in EffectContext cast,
        ShapeTargeting shape,
        GridSteps steps,
        List<AbilityEffect> effects,
        HashSet<GridPosition> positions)
    {
        var state = cast.State;
        for (var group = 0; group < steps.GroupCount; group++)
        {
            var buckets = DistanceBuckets(state, steps, group);
            var hits = 0;
            foreach (var bucket in buckets.Values)
            {
                var bucketSlots = OrderBucket(state, steps, group, bucket.Occupied, bucket.Empty);
                var stopped = false;
                foreach (var (position, slotTarget, distance, direction) in bucketSlots)
                {
                    if (hits >= shape.MaxHits)
                    {
                        stopped = true;
                        break;
                    }
                    positions.Add(position);
                    if (slotTarget != null
                        && AnyEffectAffects(cast, position, slotTarget, distance, direction, effects)
                        && shape.MatchesHit(cast.Source, slotTarget))
                    {
                        hits++;
                        if (hits >= shape.MaxHits)
                        {
                            stopped = true;
                            break;
                        }
                    }
                }
                if (stopped) break;
            }
        }
    }

    private static bool AnyEffectAffects(
        in EffectContext cast,
        GridPosition position,
        Entity target,
        int distance,
        GridDirection? direction,
        List<AbilityEffect> effects)
    {
        if (effects == null || effects.Count == 0) return true;
        var ctx = cast.At(position, target, distance, direction);
        for (var i = 0; i < effects.Count; i++)
        {
            if (effects[i].Affects(ctx)) return true;
        }
        return false;
    }

    internal static void CollectStepPreview(GridSource origin, IReadOnlyList<EffectStep> steps, int eventDistance,
                                            HashSet<GridPosition> rangeTiles, HashSet<GridPosition> effectTiles,
                                            List<PreviewLine> previewLines)
    {
        var evt = eventDistance > 0 ? new TriggerEvent(GameEvent.Moved, origin.Entity, distance: eventDistance) : null;
        WalkSteps(new EffectContext(origin, null, null, evt), steps, (step, stepCtx, gridSteps) =>
        {
            if (step.Target is SeekTargeting seek)
            {
                if (seek.Range != null)
                {
                    foreach (var pos in seek.GetRangeSteps(stepCtx.Origin).GetPositions()) rangeTiles.Add(pos);
                }
                if (seek.Pick(stepCtx.Origin) is { } picked) previewLines.Add(new PreviewLine(stepCtx.Origin.Position, picked.Position));
            }
            else if (step.Target is ShapeTargeting shape && shape.DrawsProjectileLines)
            {
                shape.AddPreviewLines(stepCtx.Origin, gridSteps, previewLines);
            }
            if (step.Effects != null && step.Effects.Count > 0)
            {
                CollectPositions(stepCtx, step.Target, gridSteps, step.Effects, effectTiles);
            }
            return true;
        });
    }

    private static void WalkSteps(in EffectContext cast, IReadOnlyList<EffectStep> steps, Func<EffectStep, EffectContext, GridSteps, bool> visit)
    {
        if (steps == null || steps.Count == 0) return;
        List<GridPosition> previousAnchors = null;
        for (var i = 0; i < steps.Count; i++)
        {
            var step = steps[i];
            var origins = ResolveOrigins(cast, step.FromPrevious, previousAnchors);
            var nextAnchors = new List<GridPosition>();
            var seen = new HashSet<GridPosition>();
            for (var o = 0; o < origins.Count; o++)
            {
                var origin = origins[o];
                var stepCtx = cast.WithOrigin(origin);
                var gridSteps = ResolveStepGrid(stepCtx, step.Target);
                if (step.Target != null)
                {
                    foreach (var anchor in step.Target.GetAnchorPositions(stepCtx, gridSteps))
                    {
                        if (seen.Add(anchor)) nextAnchors.Add(anchor);
                    }
                }
                else if (seen.Add(origin.Position))
                {
                    nextAnchors.Add(origin.Position);
                }
                if (!visit(step, stepCtx, gridSteps)) return;
            }
            previousAnchors = nextAnchors;
        }
    }

    private static List<GridSource> ResolveOrigins(in EffectContext cast, bool fromPrevious, List<GridPosition> previousAnchors)
    {
        var origins = new List<GridSource>();
        if (!fromPrevious)
        {
            origins.Add(cast.Origin);
            return origins;
        }
        if (previousAnchors == null) return origins;
        for (var i = 0; i < previousAnchors.Count; i++)
            origins.Add(new GridSource(cast.State, previousAnchors[i], cast.Source));
        return origins;
    }

    private static GridSteps ResolveStepGrid(in EffectContext ctx, EffectTargeting target)
    {
        if (target != null) return target.ResolveSteps(ctx);
        var selfSteps = new GridSteps();
        selfSteps.Add(new GridStep(ctx.Origin.Position, GridDirection.All, 0));
        return selfSteps;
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
                if (target != null && !state.IsOnBoard(target)) target = null;
                var ctx = cast.At(target?.Position ?? position, target, distance, direction);
                if (effect.Affects(ctx)) effect.Apply(ctx);
            }
        }
    }

    internal static void RunProjectile(in EffectContext cast, GridSteps steps, List<AbilityEffect> effects,
                                       int maxHits = 0, Occupant hitFilter = Occupant.Occupied & ~Occupant.Self)
    {
        if (effects == null || effects.Count == 0) return;
        var state = cast.State;
        for (var group = 0; group < steps.GroupCount; group++)
        {
            RunProjectileGroup(cast, state, steps, group, effects, maxHits, hitFilter);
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
                                           List<AbilityEffect> effects, int maxHits, Occupant hitFilter)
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
                        if (target != null && !state.IsOnBoard(target)) target = null;
                        var ctx = cast.At(target?.Position ?? position, target, distance, direction);
                        if (!effect.Affects(ctx)) continue;
                        effect.Apply(ctx);
                        applied = true;
                    }
                    if (slotTarget != null && applied && (hitFilter & Occupants.Of(cast.Source, slotTarget)) != 0)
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
                if (target != null && !state.IsOnBoard(target)) target = null;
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
