public sealed class SetTerrainEffect : AbilityEffect
{
    public TerrainType Terrain { get; init; }
    public bool RequireEmpty { get; init; } = false;

    public SetTerrainEffect() => Relation = Occupant.Any;

    public override string DescribeClause(bool compact, string formattedValue)
        => compact ? $"[tile] → {Terrain}" : $"Transform [tile] into {Terrain}.";

    internal override void Apply(in EffectContext ctx)
    {
        ctx.State.SetTerrain(ctx.Position, Terrain, RequireEmpty);
    }
}
