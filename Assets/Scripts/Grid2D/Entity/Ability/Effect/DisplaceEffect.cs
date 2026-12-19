using System;

public sealed class DisplaceEffect : AbilityEffect
{
    public int Distance { get; init; } = 1;

    public DisplaceEffect() => Relation = Occupant.Any;

    internal override bool Affects(in EffectContext ctx)
    {
        if (ctx.Targets is not { Count: >= 2 }) return false;
        var anchor = ctx.Targets[0];
        var target = ctx.State.GetEntity(anchor);
        if (target == null || target == ctx.Source || ctx.State.IsUnmovable(target)) return false;
        var dx = Math.Sign(ctx.Targets[1].Dim2.x - anchor.Dim2.x);
        var dy = Math.Sign(ctx.Targets[1].Dim2.y - anchor.Dim2.y);
        if (dx == 0 && dy == 0) return false;
        var next = new GridPosition(ctx.State, (anchor.Dim2.x + dx, anchor.Dim2.y + dy));
        return ctx.State.CanForceMoveInto(next);
    }

    internal override void Apply(in EffectContext ctx)
    {
        if (ctx.Targets is not { Count: >= 2 }) return;
        var anchor = ctx.Targets[0];
        var target = ctx.State.GetEntity(anchor);
        if (target == null || target == ctx.Source || ctx.State.IsUnmovable(target)) return;
        var dx = Math.Sign(ctx.Targets[1].Dim2.x - anchor.Dim2.x);
        var dy = Math.Sign(ctx.Targets[1].Dim2.y - anchor.Dim2.y);
        if (dx == 0 && dy == 0) return;

        var current = anchor;
        for (var i = Distance; i > 0; i--)
        {
            if (!ctx.State.IsOnBoard(target)) break;
            var next = new GridPosition(ctx.State, (current.Dim2.x + dx, current.Dim2.y + dy));
            if (!ctx.State.CanForceMoveInto(next)) break;
            ctx.State.ChangeEntityPosition(current, next, forced: true, forceSource: ctx.Origin.Position);
            current = next;
        }
    }
}
