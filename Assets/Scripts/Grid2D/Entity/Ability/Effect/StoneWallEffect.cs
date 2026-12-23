using System;

public sealed class StoneWallEffect : AbilityEffect
{
    public string SpawnUnit { get; init; } = "Stone";

    public StoneWallEffect() => Relation = Occupant.Any;

    internal override bool Affects(in EffectContext ctx)
    {
        if (ctx.Targets is not { Count: >= 2 }) return false;
        var anchor = ctx.Targets[0];
        var dx = Math.Sign(ctx.Targets[1].Dim2.x - anchor.Dim2.x);
        var dy = Math.Sign(ctx.Targets[1].Dim2.y - anchor.Dim2.y);
        if (dx == 0 && dy == 0) return false;
        var px = -dy;
        var py = dx;

        for (var offset = -1; offset <= 1; offset++)
        {
            var tile = new GridPosition(ctx.State, (anchor.Dim2.x + px * offset, anchor.Dim2.y + py * offset));
            if (!tile.IsValid()) continue;
            var occupant = ctx.State.GetEntity(tile);
            if (occupant == null) return true;
            if (ctx.State.IsUnmovable(occupant)) continue;
            var pushDest = new GridPosition(ctx.State, (tile.Dim2.x + dx, tile.Dim2.y + dy));
            if (ctx.State.CanForceMoveInto(pushDest)) return true;
        }
        return false;
    }

    internal override void Apply(in EffectContext ctx)
    {
        if (ctx.Targets is not { Count: >= 2 }) return;
        var anchor = ctx.Targets[0];
        var dx = Math.Sign(ctx.Targets[1].Dim2.x - anchor.Dim2.x);
        var dy = Math.Sign(ctx.Targets[1].Dim2.y - anchor.Dim2.y);
        if (dx == 0 && dy == 0) return;
        var px = -dy;
        var py = dx;

        for (var offset = -1; offset <= 1; offset++)
        {
            var tile = new GridPosition(ctx.State, (anchor.Dim2.x + px * offset, anchor.Dim2.y + py * offset));
            if (!tile.IsValid() || !ctx.State.TryGetEntity(tile, out var occupant)) continue;
            if (ctx.State.IsUnmovable(occupant)) continue;
            var pushDest = new GridPosition(ctx.State, (tile.Dim2.x + dx, tile.Dim2.y + dy));
            if (ctx.State.CanForceMoveInto(pushDest))
                ctx.State.ChangeEntityPosition(tile, pushDest, forced: true, forceSource: ctx.Origin.Position);
        }

        if (!IdRegistry<EntityConfig>.TryGet(SpawnUnit, out var config)) return;
        var player = 0;
        if (ctx.Source != null && ctx.Source.TryGetComponent<ControlComponent>(out var control))
            player = control.PlayerController;

        for (var offset = -1; offset <= 1; offset++)
        {
            var tile = new GridPosition(ctx.State, (anchor.Dim2.x + px * offset, anchor.Dim2.y + py * offset));
            if (!ctx.State.IsTraversable(tile)) continue;
            var stone = ctx.State.Definition.CreateEntity(config, player);
            if (ctx.State.SetEntityPosition(tile, stone))
            {
                ctx.State.MarkActed(stone, false);
                ctx.State.MarkSummonedThisTurn(stone);
            }
        }
    }
}
