public sealed class SetTerrainEffect : AbilityEffect
{
    public TerrainType Terrain { get; init; }
    public bool RequireEmpty { get; init; } = false;

    public SetTerrainEffect() => Relation = Occupant.Any;

    public override string DescribeClause(bool compact, string formattedValue)
        => RequireEmpty ? $"Turn an empty [tile] into {Terrain}." : $"Turn the [tile] into {Terrain}.";

    internal override bool Affects(in EffectContext ctx)
    {
        if (RequireEmpty && ctx.Target != null) return false;
        if (ctx.State.TryGetTerrain(ctx.Position, out var current)
            && IdRegistry<TerrainConfig>.TryGet(current.ToString(), out var currentConfig)
            && currentConfig.Immutable)
        {
            return false;
        }
        return base.Affects(ctx);
    }

    internal override void Apply(in EffectContext ctx)
    {
        ctx.State.SetTerrain(ctx.Position, Terrain, RequireEmpty);
    }
}
