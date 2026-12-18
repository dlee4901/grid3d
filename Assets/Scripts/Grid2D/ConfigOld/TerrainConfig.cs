public class TerrainConfig : EffectConfig
{
    public bool AppliesOnPlace { get; init; } = true;
    public bool AppliesOnLeave { get; init; }
    public bool AppliesOnTurnEnd { get; init; }
    public bool EmptyOnly { get; init; }
    public bool Grounded { get; init; } = true;
}
