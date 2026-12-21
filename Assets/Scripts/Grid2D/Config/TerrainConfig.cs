using System.Collections.Generic;

public sealed class TerrainAbility
{
    public string TriggerLabel { get; init; }
    public string TriggerDescription { get; init; }
    public bool IsPassive { get; init; }
    public string Description { get; init; }
}

public class TerrainConfig : EffectConfig
{
    public bool Immutable { get; init; }
    public List<TerrainAbility> Abilities { get; init; } = new();
}
