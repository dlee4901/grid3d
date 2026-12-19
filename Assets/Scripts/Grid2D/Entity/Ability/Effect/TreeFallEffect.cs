using System;
using System.Collections.Generic;

public sealed class TreeFallEffect : AbilityEffect
{
    public Value Amount { get; init; } = 2;
    public int StraightRange { get; init; } = 3;
    public int DiagonalRange { get; init; } = 2;

    protected override string DefaultDescriptionToken => "Damage";

    public override bool TryGetValueRange(GridState state, out int min, out int max) => Amount.TryGetRange(out min, out max);

    public void CollectPreview(GridSource origin, HashSet<GridPosition> tiles)
    {
        if (origin.Entity == null) return;
        for (var dirIndex = 0; dirIndex < 8; dirIndex++)
        {
            CollectFallTiles(origin.Grid, origin.Position, (GridDirection)dirIndex, tiles);
        }
    }

    public void CollectFallTiles(GridState state, GridPosition origin, GridDirection direction, HashSet<GridPosition> tiles)
    {
        if (!IsSingleDirection(direction)) return;
        var (dx, dy) = OffsetOf(direction);
        var range = IsDiagonal(direction) ? DiagonalRange : StraightRange;
        var center = origin.Dim2;
        for (var step = 1; step <= range; step++)
        {
            var pos = new GridPosition(state, (center.x + dx * step, center.y + dy * step));
            if (!pos.IsValid()) break;
            tiles.Add(pos);
        }
    }

    internal override void Apply(in EffectContext ctx)
    {
        if (ctx.Event?.Damage == null || !ctx.Event.Damage.FromAbility) return;
        if (!TryResolveDirection(ctx, out var fallDirection)) return;

        var state = ctx.State;
        state.RecordFall(ctx.Source.Uid, fallDirection);
        var (dx, dy) = OffsetOf(fallDirection);
        var range = IsDiagonal(fallDirection) ? DiagonalRange : StraightRange;
        var origin = ctx.Source.Position.Dim2;
        var damageAmount = Amount.Eval(ctx);

        for (var step = 1; step <= range; step++)
        {
            var pos = new GridPosition(state, (origin.x + dx * step, origin.y + dy * step));
            if (!pos.IsValid()) break;
            if (!state.TryGetEntity(pos, out var target)) continue;
            if (!target.TryGetComponent<HealthComponent>(out var health)) continue;

            var hit = new DamageRoll(
                damageAmount,
                ctx.Triggered?.Id,
                fromAbility: true,
                area: false,
                ignoreDefense: false,
                direction: fallDirection
            );
            state.Triggers.Fire(new TriggerEvent(GameEvent.DamageDealt, ctx.Source, target, step, hit));
            state.Triggers.Fire(new TriggerEvent(GameEvent.DamageTaken, target, ctx.Source, step, hit));
            if (hit.Prevented || hit.Amount <= 0) continue;

            state.RecordHit(target.Uid, fallDirection);
            var killed = health.ApplyDamage(hit.Amount);
            state.Triggers.Emit(new TriggerEvent(GameEvent.HealthReduced, target, ctx.Source, step, hit));
            if (killed)
            {
                state.Kill(target, ctx.Source, step, hit);
            }
        }
    }

    private static bool TryResolveDirection(in EffectContext ctx, out GridDirection direction)
    {
        if (ctx.Event.Damage.Direction is { } recorded && IsSingleDirection(recorded))
        {
            direction = recorded;
            return true;
        }
        if (ctx.Event.Other != null)
        {
            var from = ctx.Event.Other.Position.Dim2;
            var to = ctx.Source.Position.Dim2;
            var dx = Math.Sign(to.x - from.x);
            var dy = Math.Sign(to.y - from.y);
            if (TryDirectionOf(dx, dy, out direction)) return true;
        }
        direction = default;
        return false;
    }

    private static bool IsSingleDirection(GridDirection direction) => (int)direction >= 0 && (int)direction < 8;

    private static bool IsDiagonal(GridDirection direction) => ((int)direction & 1) == 1;

    private static (int dx, int dy) OffsetOf(GridDirection direction)
    {
        switch (direction)
        {
            case GridDirection.North: return (0, 1);
            case GridDirection.NorthEast: return (1, 1);
            case GridDirection.East: return (1, 0);
            case GridDirection.SouthEast: return (1, -1);
            case GridDirection.South: return (0, -1);
            case GridDirection.SouthWest: return (-1, -1);
            case GridDirection.West: return (-1, 0);
            case GridDirection.NorthWest: return (-1, 1);
            default: return (0, 0);
        }
    }

    private static bool TryDirectionOf(int dx, int dy, out GridDirection direction)
    {
        if (dx == 0 && dy > 0) { direction = GridDirection.North; return true; }
        if (dx > 0 && dy > 0) { direction = GridDirection.NorthEast; return true; }
        if (dx > 0 && dy == 0) { direction = GridDirection.East; return true; }
        if (dx > 0 && dy < 0) { direction = GridDirection.SouthEast; return true; }
        if (dx == 0 && dy < 0) { direction = GridDirection.South; return true; }
        if (dx < 0 && dy < 0) { direction = GridDirection.SouthWest; return true; }
        if (dx < 0 && dy == 0) { direction = GridDirection.West; return true; }
        if (dx < 0 && dy > 0) { direction = GridDirection.NorthWest; return true; }
        direction = default;
        return false;
    }
}
