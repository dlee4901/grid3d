using System;
using System.Collections.Generic;

public sealed class BoulderEffect : AbilityEffect
{
    public int Range { get; init; } = 3;
    public Value Damage { get; init; } = 3;
    public Value Push { get; init; } = 0;
    public string SpawnUnit { get; init; } = "Stone";

    protected override string DefaultDescriptionToken => "Damage";

    public override bool TryGetValueRange(GridState state, out int min, out int max) => Damage.TryGetRange(out min, out max);

    public override string DescribeClause(bool compact, string formattedValue)
    {
        var dmg = string.IsNullOrEmpty(formattedValue) ? "" : $"Deal {formattedValue} [damage]";
        var spawn = string.IsNullOrEmpty(SpawnUnit) ? "" : $"[summon] {SpawnUnit} where it stops";
        if (!string.IsNullOrEmpty(dmg) && !string.IsNullOrEmpty(spawn)) return $"{dmg} and {spawn}.";
        if (!string.IsNullOrEmpty(dmg)) return $"{dmg}.";
        if (!string.IsNullOrEmpty(spawn)) return $"Summon {SpawnUnit} where it stops.";
        return "";
    }

    public BoulderEffect() => Relation = Occupant.Any;

    public void CollectPreview(GridSource origin, HashSet<GridPosition> tiles, List<PreviewLine> previewLines = null)
    {
        if (origin.Entity == null) return;
        var (dx, dy) = GridUtil.OffsetOf(origin.Entity.Facing);
        var state = origin.Grid;
        GridPosition? stop = null;
        GridPosition? maxEnd = null;
        var blocked = false;
        for (var i = 1; i <= Range; i++)
        {
            var next = new GridPosition(state, (origin.Position.Dim2.x + dx * i, origin.Position.Dim2.y + dy * i));
            if (!next.IsValid()) break;
            maxEnd = next;
            if (blocked) continue;
            tiles.Add(next);
            stop = next;
            if ((state.TryGetEntity(next, out var hit) && hit.Uid != origin.Entity.Uid) || state.IsChasm(next))
            {
                blocked = true;
            }
        }
        if (previewLines == null) return;
        if (stop.HasValue) previewLines.Add(new PreviewLine(origin.Position, stop.Value, blocked: false));
        if (stop.HasValue && maxEnd.HasValue && !maxEnd.Value.Equals(stop.Value))
        {
            previewLines.Add(new PreviewLine(stop.Value, maxEnd.Value, blocked: true));
        }
    }

    internal override void Apply(in EffectContext ctx)
    {
        if (ctx.Source == null) return;
        var origin = ctx.Origin.Position;
        var (dx, dy) = Direction(ctx, origin);
        if (dx == 0 && dy == 0) return;
        var hitDirection = GridUtil.DirectionOf(dx, dy);

        GridPosition? stopEmpty = null;
        GridPosition? spawnPos = null;
        for (var i = 1; i <= Range; i++)
        {
            var next = new GridPosition(ctx.State, (origin.Dim2.x + dx * i, origin.Dim2.y + dy * i));
            if (!next.IsValid()) break;
            if (ctx.State.TryGetEntity(next, out var hit))
            {
                var damageEffect = new DamageEffect
                {
                    Amount = Damage
                };
                damageEffect.Apply(ctx.At(next, hit, i, hitDirection));
                var pushDist = Push.Eval(ctx);
                if (pushDist > 0 && ctx.State.IsOnBoard(hit))
                {
                    var pushEffect = new PushEffect
                    {
                        Distance = pushDist
                    };
                    pushEffect.Apply(ctx.At(next, hit, i, hitDirection));
                }
                spawnPos = ctx.State.IsTraversable(next) ? next : stopEmpty;
                break;
            }
            if (ctx.State.IsChasm(next))
            {
                spawnPos = null;
                break;
            }
            stopEmpty = next;
            spawnPos = stopEmpty;
        }

        if (!spawnPos.HasValue || !ctx.State.IsTraversable(spawnPos.Value)) return;
        if (!IdRegistry<EntityConfig>.TryGet(SpawnUnit, out var config)) return;
        var player = 0;
        if (ctx.Source.TryGetComponent<ControlComponent>(out var control)) player = control.PlayerController;
        var entity = ctx.State.Definition.CreateEntity(config, player);
        if (ctx.State.SetEntityPosition(spawnPos.Value, entity))
        {
            ctx.State.MarkActed(entity, false);
            ctx.State.MarkSummonedThisTurn(entity);
        }
    }

    private static (int dx, int dy) Direction(in EffectContext ctx, GridPosition origin)
    {
        var dx = Math.Sign(ctx.Position.Dim2.x - origin.Dim2.x);
        var dy = Math.Sign(ctx.Position.Dim2.y - origin.Dim2.y);
        if (dx != 0 || dy != 0) return (dx, dy);
        return GridUtil.OffsetOf(ctx.Source.Facing);
    }
}
