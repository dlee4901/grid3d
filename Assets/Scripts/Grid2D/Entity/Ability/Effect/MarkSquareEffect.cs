public sealed class MarkSquareEffect : AbilityEffect
{
    internal override void Apply(in EffectContext ctx)
    {
        if (ctx.Source == null) return;
        var (dx, dy) = ctx.Source.Facing switch
        {
            GridDirectionFacing.North => (0, 1),
            GridDirectionFacing.East => (1, 0),
            GridDirectionFacing.South => (0, -1),
            GridDirectionFacing.West => (-1, 0),
            _ => (0, 1)
        };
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
