public sealed class MarkSquareEffect : AbilityEffect
{
    internal override void Apply(in EffectContext ctx)
    {
        if (ctx.Source == null) return;
        var (dx, dy) = GridUtil.OffsetOf(ctx.Source.Facing);
        var current = ctx.Source.Position;
        GridPosition? furthest = null;
        while (true)
        {
            var next = new GridPosition(ctx.State, (current.Dim2.x + dx, current.Dim2.y + dy));
            if (!next.IsValid()) break;
            if (ctx.State.GetEntity(next) == null) furthest = next;
            current = next;
        }
        if (furthest.HasValue) ctx.State.SetTreasureMark(furthest.Value, true);
    }
}
