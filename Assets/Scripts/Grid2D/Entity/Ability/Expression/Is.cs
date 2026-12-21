public static class Is
{
    public static readonly Condition AbilityDamage = new FuncCondition(ctx => ctx.Damage != null && ctx.Damage.FromAbility);
    public static readonly Condition AreaDamage = new FuncCondition(ctx => ctx.Damage != null && ctx.Damage.Area);
    public static readonly Condition IgnoresDefense = new FuncCondition(ctx => ctx.Damage != null && ctx.Damage.IgnoreDefense);
    public static readonly Condition PositiveDamage = new FuncCondition(ctx => ctx.Damage != null && !ctx.Damage.Prevented && ctx.Damage.Amount > 0);
    public static readonly Condition SourceUsedAbilityThisTurn = new FuncCondition(ctx => ctx.Source != null && ctx.State.UsedAbilityThisTurn(ctx.Source));
    public static Condition DamageFrom(string id) => new FuncCondition(ctx => ctx.Damage?.Cause == id);
    public static Condition OnTerrain(TerrainType terrain)
        => new FuncCondition(ctx => ctx.State.TryGetTerrain(ctx.Position, out var current) && current == terrain);
    public static Condition SourceOnTerrain(TerrainType terrain)
        => new FuncCondition(ctx => ctx.Source != null && ctx.State.TryGetTerrain(ctx.Source.Position, out var current) && current == terrain);
    public static Condition Unit(string id) => new FuncCondition(ctx => ctx.Target?.Id == id);
    public static readonly Condition SelfTarget = new FuncCondition(ctx => ctx.Target != null && ctx.Target == ctx.Source);
    public static Condition SourceHasAbility(string id)
        => new FuncCondition(ctx => ctx.Source != null && ctx.Source.TryGetComponent<AbilityComponent>(out var abilities) && abilities.Dictionary.ContainsKey(id));
    public static readonly Condition SourceIgnoresFrost = new FuncCondition(ctx => ctx.Source != null && ctx.State.IgnoresFrost(ctx.Source));
    public static readonly Condition SourceIsKiller = new FuncCondition(ctx => ctx.Source != null && ctx.Event?.Other == ctx.Source);
    public static readonly Condition SourceIsOther = new FuncCondition(ctx => ctx.Source != null && ctx.Event?.Other == ctx.Source);
    public static readonly Condition SourceDamaged = new FuncCondition(ctx =>
        ctx.Source != null
        && ctx.Source.TryGetComponent<HealthComponent>(out var hp)
        && hp.Current < hp.Starting);
    public static Condition SourceHealthLessThan(int value)
        => new FuncCondition(ctx =>
            ctx.Source != null
            && ctx.Source.TryGetComponent<HealthComponent>(out var hp)
            && hp.Current < value);

    public static readonly Condition FirstInLine = new FuncCondition(ctx =>
    {
        if (ctx.Target == null || ctx.Source == null) return false;
        var from = ctx.Source.Position.Dim2;
        var to = ctx.Target.Position.Dim2;
        var dx = System.Math.Sign(to.x - from.x);
        var dy = System.Math.Sign(to.y - from.y);
        for (var step = (x: from.x + dx, y: from.y + dy); step != to; step = (step.x + dx, step.y + dy))
            if (ctx.State.GetEntity(new GridPosition(ctx.State, step)) != null) return false;
        return true;
    });

    public static readonly Condition FromBehind = new FuncCondition(ctx =>
    {
        if (ctx.Target == null || ctx.Source == null) return false;
        var (x, y) = ctx.Target.Position.Dim2;
        var (dx, dy) = GridUtil.OffsetOf(ctx.Target.Facing);
        return ctx.Source.Position.Dim2 == (x - dx, y - dy);
    });

    public static readonly Condition FromStatusSource = new FuncCondition(ctx => ctx.Event?.Other != null && ctx.Event.Other.Uid == StatusParam(ctx));
    public static readonly Condition SubjectIsStatusSource = new FuncCondition(ctx => ctx.Event?.Subject != null && ctx.Event.Subject.Uid == StatusParam(ctx));
    public static readonly Condition SubjectTileEmpty = new FuncCondition(ctx =>
    {
        var subject = ctx.Event?.Subject;
        if (subject == null || !subject.Position.IsValid()) return false;
        return ctx.State.GetEntity(subject.Position) == null;
    });

    public static readonly Condition FromStatusDirection = new FuncCondition(ctx =>
    {
        if (ctx.Damage?.Direction is not { } incoming) return false;
        var incomingIndex = (int)incoming;
        if (incomingIndex < 0 || incomingIndex >= GridTraversal.UnidirectionalCount) return false;
        var fromDirection = (incomingIndex + 4) % GridTraversal.UnidirectionalCount;
        return fromDirection == StatusParam(ctx);
    });

    private static int StatusParam(in EffectContext ctx)
    {
        if (ReactionInstance.OwnerOf(ctx.Triggered) is Status status) return status.Param;
        return -1;
    }
}
