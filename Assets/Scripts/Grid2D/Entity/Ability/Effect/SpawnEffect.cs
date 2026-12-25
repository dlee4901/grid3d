public sealed class SpawnEffect : AbilityEffect
{
    public string Unit { get; init; }
    public bool Exact { get; init; }
    public bool Subject { get; init; }
    public Value Health { get; init; }
    public System.Collections.Generic.List<(string Id, int Count)> Statuses { get; init; } = new();

    protected override string DefaultDescriptionToken => "Spawn";

    public SpawnEffect() => Relation = Occupant.Empty;

    public override string DescribeClause(bool compact, string formattedValue)
    {
        if (string.IsNullOrEmpty(formattedValue)) return "[summon] an entity.";
        return $"[summon] a {formattedValue}.";
    }

    internal override void Apply(in EffectContext ctx)
    {
        var template = Subject ? ctx.Event?.Subject : ctx.Source;
        var position = Subject ? ctx.Event?.Subject?.Position ?? default : ctx.Position;
        if (!position.IsValid() || ctx.State.GetEntity(position) != null) return;
        var entity = Exact ? template?.Copy() : Create(ctx, template);
        if (entity == null) return;
        ApplyHealth(entity, ctx);
        if (!ctx.State.SetEntityPosition(position, entity)) return;
        ctx.State.MarkActed(entity, false);
        ctx.State.MarkSummonedThisTurn(entity);
        foreach (var (id, count) in Statuses)
            if (IdRegistry<StatusConfig>.TryGet(id, out var status)) ctx.State.ApplyStatus(entity, status, count);
        ctx.State.Triggers.Emit(new TriggerEvent(GameEvent.Summoned, entity));
    }

    private void ApplyHealth(Entity entity, in EffectContext ctx)
    {
        if (Health == null || !entity.TryGetComponent<HealthComponent>(out var health)) return;
        var target = Health.Eval(ctx);
        if (target <= 0) return;
        if (target > health.Starting)
        {
            GridLog.Warning($"[SpawnEffect] health {target} exceeds {entity.Id} full health {health.Starting}; capping at full health");
            return;
        }
        health.Current = target;
    }

    private Entity Create(in EffectContext ctx, Entity template)
    {
        var id = Unit ?? template?.Id;
        if (!IdRegistry<EntityConfig>.TryGet(id, out var config))
        {
            GridLog.Error($"[SpawnEffect] unknown unit '{id}'");
            return null;
        }
        var player = 0;
        if (template != null && template.TryGetComponent<ControlComponent>(out var control)) player = control.PlayerController;
        var facing = template != null ? template.Facing : ctx.State.Definition.FacingOf(player);
        return ctx.State.Definition.CreateEntity(config, player, facing);
    }
}
