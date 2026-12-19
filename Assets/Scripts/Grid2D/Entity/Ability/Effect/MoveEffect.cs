using System.Collections.Generic;

public sealed class MoveEffect : AbilityEffect
{
    public bool Teleport { get; init; }
    public bool Flying { get; init; }

    public MoveEffect() => Relation = Occupant.Empty;

    internal override void Apply(in EffectContext ctx)
    {
        var start = ctx.Source.Position;
        var from = start;
        if (Teleport)
        {
            ctx.State.ChangeEntityPosition(from, ctx.Position, teleport: true, flying: Flying);
            EmitMoved(ctx, start, start.StepsTo(ctx.Source.Position));
            return;
        }
        var path = ctx.Path ?? ctx.Ability?.Targeting.GetSelectableSteps(ctx.Origin).PathTo(from, ctx.Position);
        if (path == null)
        {
            if (ctx.State.ChangeEntityPosition(from, ctx.Position, flying: Flying))
            {
                UpdateFacing(ctx, from, ctx.Position);
            }
            EmitMoved(ctx, start, start.StepsTo(ctx.Source.Position));
            return;
        }
        var passedThrough = new List<GridPosition>();
        var lastFrom = start;
        var lastTo = start;
        var moved = false;
        var traversed = 0;
        foreach (var next in path)
        {
            if (ctx.State.GetEntity(next) != null)
            {
                passedThrough.Add(next);
                continue;
            }
            if (!ctx.State.ChangeEntityPosition(from, next, flying: Flying, passedThrough: passedThrough))
            {
                if (moved) UpdateFacing(ctx, lastFrom, lastTo);
                return;
            }
            traversed += 1 + passedThrough.Count;
            lastFrom = passedThrough.Count > 0 ? passedThrough[passedThrough.Count - 1] : from;
            lastTo = next;
            moved = true;
            passedThrough.Clear();
            from = next;
        }
        if (moved) UpdateFacing(ctx, lastFrom, lastTo);
        EmitMoved(ctx, start, traversed);
    }

    private static void UpdateFacing(in EffectContext ctx, GridPosition from, GridPosition to)
    {
        if (!ctx.State.Definition.RosterMode) return;
        if (!ctx.State.IsOnBoard(ctx.Source)) return;
        var dx = to.Dim2.x - from.Dim2.x;
        var dy = to.Dim2.y - from.Dim2.y;
        if (dx != 0 && dy != 0) return;
        if (dx == 0 && dy > 0) ctx.Source.SetFacing(GridDirectionFacing.North);
        else if (dx == 0 && dy < 0) ctx.Source.SetFacing(GridDirectionFacing.South);
        else if (dx > 0 && dy == 0) ctx.Source.SetFacing(GridDirectionFacing.East);
        else if (dx < 0 && dy == 0) ctx.Source.SetFacing(GridDirectionFacing.West);
    }

    private void EmitMoved(in EffectContext ctx, GridPosition start, int traversed)
    {
        if (ctx.Source.Position.Equals(start)) return;
        if (!ctx.State.IsOnBoard(ctx.Source)) return;
        if (!Flying && !ctx.State.IsFlying(ctx.Source) && !ctx.State.IgnoresWater(ctx.Source)
            && (ctx.State.IsWater(start) || ctx.State.IsWater(ctx.Source.Position))) return;
        ctx.State.Triggers.Emit(new TriggerEvent(GameEvent.Moved, ctx.Source, distance: traversed));
    }
}
