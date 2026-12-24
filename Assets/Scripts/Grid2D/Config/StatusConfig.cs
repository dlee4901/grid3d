using System.Collections.Generic;

public enum StatusCounter { Increment, Decrement, None, Value, Signed }
public enum StatusParam { None, SourceUid, Direction }
public enum StatusPolarity { Neutral, Buff, Debuff }

public sealed class StatusConfig : EffectConfig
{
    public Trigger Trigger { get; init; }
    public GridSelection Area { get; init; }
    public EffectTargeting EffectTarget { get; init; }
    public List<Reaction> Reactions { get; init; } = new();
    public List<StatusAura> Auras { get; init; } = new();
    public StatusCounter Counter { get; init; } = StatusCounter.Increment;
    public StatusParam Param { get; init; } = StatusParam.None;
    public StatusPolarity Polarity { get; init; } = StatusPolarity.Neutral;
    public string SourceAbility { get; init; }
    public bool OnePerSource { get; init; }
    public bool RemoveOnSourceDeath { get; init; }
    public bool PreventsAct { get; init; }
    public bool PreventsAbility { get; init; }
    public bool PreventsMove { get; init; }
    public bool IgnoresWater { get; init; }
    public bool ExpireAfterTriggered { get; init; }
    public bool ExpireAtTurnEnd { get; init; }
    public List<AbilityEffect> OnExpire { get; init; } = new();
}
