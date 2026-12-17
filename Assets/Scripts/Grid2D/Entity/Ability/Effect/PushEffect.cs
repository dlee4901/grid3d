public sealed class PushEffect : AbilityEffect
{
    public Value Distance { get; init; } = 1;
    public bool Pull { get; init; }

    protected override string DefaultDescriptionToken => Pull ? "Pull" : "Push";

    public override bool TryGetValueRange(GridState state, out int min, out int max) => Distance.TryGetRange(out min, out max);

    internal override void Apply(in EffectContext ctx)
    {
        if (ctx.Target == null || ctx.State.IsUnmovable(ctx.Target)) return;
        if (ctx.Direction is not { } hitDirection) return;
        var (dx, dy) = OffsetOf(hitDirection);
        if (Pull)
        {
            dx = -dx;
            dy = -dy;
        }
        if (dx == 0 && dy == 0) return;
        var origin = ctx.Origin.Position;
        var position = ctx.Target.Position;
        for (var i = Distance.Eval(ctx); i > 0; i--)
        {
            var next = new GridPosition(ctx.State, (position.Dim2.x + dx, position.Dim2.y + dy));
            if (!ctx.State.IsTraversable(next)) break;
            ctx.State.ChangeEntityPosition(position, next, forced: true, forceSource: origin);
            position = next;
        }
    }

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
}
