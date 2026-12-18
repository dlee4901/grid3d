using System;

public sealed class PiercingDamageEffect : AbilityEffect
{
    public int Range { get; init; } = 3;
    public Value Amount { get; init; } = 3;
    public int Falloff { get; init; } = 1;
    public Occupant TargetRelation { get; init; } = Occupant.Enemy;
    public bool Area { get; init; } = true;

    public PiercingDamageEffect() => Relation = Occupant.Any;

    protected override string DefaultDescriptionToken => "Damage";

    public override bool TryGetValueRange(GridState state, out int min, out int max)
    {
        return Amount.TryGetRange(out min, out max);
    }

    internal override bool Affects(in EffectContext ctx)
    {
        if (!base.Affects(ctx) || ctx.Source == null) return false;
        var origin = ctx.Origin.Position;
        var dx = Math.Sign(ctx.Position.Dim2.x - origin.Dim2.x);
        var dy = Math.Sign(ctx.Position.Dim2.y - origin.Dim2.y);
        if (dx == 0 && dy == 0) return false;
        for (var i = 1; i <= Range; i++)
        {
            var next = new GridPosition(ctx.State, (origin.Dim2.x + dx * i, origin.Dim2.y + dy * i));
            if (!next.IsValid()) break;
            if (!ctx.State.TryGetEntity(next, out var hit)) continue;
            if ((TargetRelation & Occupants.Of(ctx.Source, hit)) != 0) return true;
        }
        return false;
    }

    internal override void Apply(in EffectContext ctx)
    {
        if (ctx.Source == null) return;
        var origin = ctx.Origin.Position;
        var dx = Math.Sign(ctx.Position.Dim2.x - origin.Dim2.x);
        var dy = Math.Sign(ctx.Position.Dim2.y - origin.Dim2.y);
        if (dx == 0 && dy == 0) return;

        var hitDirection = DirectionOf(dx, dy);
        var currentDamage = Amount.Eval(ctx);
        for (var i = 1; i <= Range; i++)
        {
            if (currentDamage <= 0) break;
            var next = new GridPosition(ctx.State, (origin.Dim2.x + dx * i, origin.Dim2.y + dy * i));
            if (!next.IsValid()) break;
            if (!ctx.State.TryGetEntity(next, out var hit)) continue;
            if ((TargetRelation & Occupants.Of(ctx.Source, hit)) == 0) continue;

            var damageEffect = new DamageEffect
            {
                Amount = currentDamage,
                Area = Area
            };
            damageEffect.Apply(ctx.At(next, hit, i, hitDirection));
            currentDamage = Math.Max(0, currentDamage - Falloff);
        }
    }

    private static GridDirection? DirectionOf(int dx, int dy)
    {
        if (dx == 0 && dy > 0) return GridDirection.North;
        if (dx > 0 && dy > 0) return GridDirection.NorthEast;
        if (dx > 0 && dy == 0) return GridDirection.East;
        if (dx > 0 && dy < 0) return GridDirection.SouthEast;
        if (dx == 0 && dy < 0) return GridDirection.South;
        if (dx < 0 && dy < 0) return GridDirection.SouthWest;
        if (dx < 0 && dy == 0) return GridDirection.West;
        if (dx < 0 && dy > 0) return GridDirection.NorthWest;
        return null;
    }
}
