using System.Collections.Generic;

public sealed class StatusAura
{
    public string Status { get; init; }
    public Value Amount { get; init; } = 1;
    public Occupant Relation { get; init; } = Occupant.Occupied;
    public GridSelection Area { get; init; }
    public EffectTargeting EffectTarget { get; init; }
    public Condition When { get; init; } = Condition.Always;
}

public class AbilityConfig : EffectConfig
{
    public Keyword Keywords { get; init; }
    public PositionTargeting Targeting { get; init; }
    public Trigger Trigger { get; init; }
    public List<Reaction> Reactions { get; init; } = new();
    public List<StatusAura> Auras { get; init; } = new();
    public GridSelection Area { get; init; }
    public EffectTargeting EffectTarget { get; init; }

    public int? Counter { get; init; }
    public string CounterStatus { get; init; }
    public bool IsPassive => Targeting == null;

    private int? _cooldown;

    public int Warmup { get; init; } = 0;
    public int Windup { get; init; } = 0;
    public int Cooldown { get => _cooldown ?? (IsPassive ? 0 : 1); init => _cooldown = value; }
    public int Delay { get; init; } = 0;
    public bool Locked { get; init; } = false;
    public bool Unmovable { get; init; } = false;
    public bool Flying { get; init; } = false;
    public bool UntargetableByAllies { get; init; } = false;
    public bool BlocksEnemySummon { get; init; } = false;
    public bool AllowsAllySummon { get; init; } = false;
    public bool PreventRoot { get; init; } = false;
    public bool PreventNegativeSpeed { get; init; } = false;
    public bool IgnoresFrost { get; init; } = false;
    public bool IgnoresWater { get; init; } = false;

    public bool IsPureMove
    {
        get
        {
            if (Effects == null || Effects.Count == 0) return false;
            for (var i = 0; i < Effects.Count; i++)
            {
                if (Effects[i] is not MoveEffect) return false;
            }
            return true;
        }
    }
}
