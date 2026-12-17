using System;

public sealed class BoulderEffect : AbilityEffect
{
    public int Range { get; init; } = 3;
    public Value Damage { get; init; } = 3;
    public Value Push { get; init; } = 0;
    public string SpawnUnit { get; init; } = "Stone";

    protected override string DefaultDescriptionToken => "Damage";

    public override bool TryGetValueRange(GridState state, out int min, out int max) => Damage.TryGetRange(out min, out max);

    public BoulderEffect() => Relation = Occupant.Any;

    internal override void Apply(in EffectContext ctx)
    {
        if (ctx.Source == null) return;
        var origin = ctx.Origin.Position;
        var (dx, dy) = Direction(ctx, origin);
        if (dx == 0 && dy == 0) return;
        var hitDirection = DirectionOf(dx, dy);

        GridPosition? stopEmpty = null;
        GridPosition? spawnPos = null;
        for (var i = 1; i <= Range; i++)
        {
            var next = new GridPosition(ctx.State, (origin.Dim2.x + dx * i, origin.Dim2.y + dy * i));
            if (!next.IsValid()) break;
            if (ctx.State.TryGetEntity(next, out var hit))
            {
                var damageEffect = new DamageEffect { Amount = Damage };
                damageEffect.Apply(ctx.At(next, hit, i, hitDirection));
                var pushDist = Push.Eval(ctx);
                if (pushDist > 0 && ctx.State.GetEntity(next) == hit)
                {
                    var pushEffect = new PushEffect { Distance = pushDist };
                    pushEffect.Apply(ctx.At(next, hit, i, hitDirection));
                }
                spawnPos = ctx.State.IsTraversable(next) ? next : stopEmpty;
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
        if (ctx.State.SetEntityPosition(spawnPos.Value, entity)) ctx.State.MarkActed(entity, false);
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

    private static (int dx, int dy) Direction(in EffectContext ctx, GridPosition origin)
    {
        var dx = Math.Sign(ctx.Position.Dim2.x - origin.Dim2.x);
        var dy = Math.Sign(ctx.Position.Dim2.y - origin.Dim2.y);
        if (dx != 0 || dy != 0) return (dx, dy);
        return ctx.Source.Facing switch
        {
            GridDirectionFacing.North => (0, 1),
            GridDirectionFacing.East => (1, 0),
            GridDirectionFacing.South => (0, -1),
            _ => (-1, 0)
        };
    }
}
