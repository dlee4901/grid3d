public readonly struct TimeRange
{
    public static readonly TimeRange Default = new(GridState.DefaultStartingTimeMs, GridState.DefaultStartingTimeMs);

    public int MinMs { get; }
    public int MaxMs { get; }

    public TimeRange(int minMs, int maxMs)
    {
        MinMs = minMs;
        MaxMs = maxMs;
    }

    public bool IsValid => MinMs > 0 && MinMs <= MaxMs;

    public bool Contains(int ms) => ms >= MinMs && ms <= MaxMs;

    public bool TryOverlapStart(TimeRange other, out int startMs)
    {
        startMs = System.Math.Max(MinMs, other.MinMs);
        return IsValid && other.IsValid && startMs <= System.Math.Min(MaxMs, other.MaxMs);
    }
}
