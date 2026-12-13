using System;

public sealed class FaceEffect : AbilityEffect
{
    internal override void Apply(in EffectContext ctx)
    {
        if (ctx.Source == null) return;
        var dx = Math.Sign(ctx.Position.Dim2.x - ctx.Origin.Position.Dim2.x);
        var dy = Math.Sign(ctx.Position.Dim2.y - ctx.Origin.Position.Dim2.y);
        if (dx == 0 && dy == 0) return;
        var facing = (dx, dy) switch
        {
            (0, > 0) => GridDirectionFacing.North,
            (> 0, 0) => GridDirectionFacing.East,
            (0, < 0) => GridDirectionFacing.South,
            (< 0, 0) => GridDirectionFacing.West,
            _ => ctx.Source.Facing
        };
        ctx.Source.SetFacing(facing);
    }
}
