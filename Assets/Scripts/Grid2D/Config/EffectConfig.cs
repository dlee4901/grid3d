using System.Collections.Generic;

public abstract class EffectConfig : IDisplayNamed
{
    public string Id { get; init; }
    public string DisplayName { get; init; }
    public string Description { get; init; }
    public List<AbilityEffect> Effects { get; init; } = new();
    public List<EffectStep> Steps { get; init; }
}
