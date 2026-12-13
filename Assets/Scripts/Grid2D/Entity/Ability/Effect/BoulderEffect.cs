using System;

public sealed class BoulderEffect : AbilityEffect
{
    public int Range { get; init; } = 3;
    public Value Damage { get; init; } = 3;
    public string SpawnUnit { get; init; } = "Stone";

    public BoulderEffect() => Relation = Occupant.Any;

    internal override void Apply(in EffectContext ctx)
    {
        if (ctx.Source == null) return;
        var origin = ctx.Origin.Position;
        var dx = Math.Sign(ctx.Position.Dim2.x - origin.Dim2.x);
        var dy = Math.Sign(ctx.Position.Dim2.y - origin.Dim2.y);
        if (dx == 0 && dy == 0) return;

        GridPosition? stopEmpty = null;
        for (var i = 1; i <= Range; i++)
        {
            var next = new GridPosition(ctx.State, (origin.Dim2.x + dx * i, origin.Dim2.y + dy * i));
            if (!next.IsValid()) break;
            if (ctx.State.TryGetEntity(next, out var hit))
            {
                var damageEffect = new DamageEffect { Amount = Damage };
                damageEffect.Apply(ctx.At(next, hit, i));
                break;
            }
            stopEmpty = next;
        }

        if (!stopEmpty.HasValue || !ctx.State.IsTraversable(stopEmpty.Value)) return;
        if (!IdRegistry<EntityConfig>.TryGet(SpawnUnit, out var config)) return;
        var player = 0;
        if (ctx.Source.TryGetComponent<ControlComponent>(out var control)) player = control.PlayerController;
        var entity = ctx.State.Definition.CreateEntity(config, player);
        if (ctx.State.SetEntityPosition(stopEmpty.Value, entity)) ctx.State.MarkActed(entity, false);
    }
}
