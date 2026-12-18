using System.Collections.Generic;

public interface ITriggered
{
    string Id { get; }
    Trigger Trigger { get; }
    GridSelection Area { get; }
    EffectTargeting EffectTarget { get; }
    List<AbilityEffect> Effects { get; }
    List<EffectStep> Steps { get; }
    int Count { get; }
}
