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
            EmitMoved(ctx, start);
            return;
        }
        var path = ctx.Path ?? ctx.Ability?.Targeting.GetSelectableSteps(ctx.Origin).PathTo(from, ctx.Position);
        if (path == null)
        {
            ctx.State.ChangeEntityPosition(from, ctx.Position, flying: Flying);
            EmitMoved(ctx, start);
            return;
        }
        var passedThrough = new List<GridPosition>();
        foreach (var next in path)
        {
            if (ctx.State.GetEntity(next) != null)
            {
                passedThrough.Add(next);
                continue;
            }
            if (!ctx.State.ChangeEntityPosition(from, next, flying: Flying, passedThrough: passedThrough)) return;
            passedThrough.Clear();
            from = next;
        }
        EmitMoved(ctx, start);
    }

    private static void EmitMoved(in EffectContext ctx, GridPosition start)
    {
        if (ctx.Source.Position.Equals(start)) return;
        if (ctx.State.GetEntity(ctx.Source.Position) != ctx.Source) return;
        ctx.State.Triggers.Emit(new TriggerEvent(GameEvent.Moved, ctx.Source));
    }
}
