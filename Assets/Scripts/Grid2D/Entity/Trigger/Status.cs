using System.Collections.Generic;

public sealed class Status : ITriggered
{
    private readonly List<(string Source, int Delta)> _auras = new();

    public StatusConfig Config { get; }

    public string Id => Config.Id;
    public Trigger Trigger => Config.Trigger;
    public GridSelection Area => Config.Area;
    public EffectTargeting EffectTarget => Config.EffectTarget;
    public List<AbilityEffect> Effects => Config.Effects;
    public List<EffectStep> Steps => Config.Steps;
    public int Base { get; private set; }
    public int Count => Base + AuraTotal();
    public int Param { get; internal set; }
    public IReadOnlyList<(string Source, int Delta)> Auras => _auras;
    public StatusPolarity Polarity => Config.Counter == StatusCounter.Signed
        ? (Count > 0 ? StatusPolarity.Buff : Count < 0 ? StatusPolarity.Debuff : StatusPolarity.Neutral)
        : Config.Polarity;

    internal Status(StatusConfig config, int count, int param)
    {
        Config = config;
        Base = count;
        Param = param;
    }

    internal void Adjust(int amount) => Base += amount;

    internal void Set(int count) => Base = count;

    internal void ClearAuras() => _auras.Clear();

    internal void AddAura(string source, int delta)
    {
        if (delta == 0) return;
        for (var i = 0; i < _auras.Count; i++)
        {
            if (_auras[i].Source != source) continue;
            var next = _auras[i].Delta + delta;
            if (next == 0) _auras.RemoveAt(i);
            else _auras[i] = (source, next);
            return;
        }
        _auras.Add((source, delta));
    }

    private int AuraTotal()
    {
        var total = 0;
        for (var i = 0; i < _auras.Count; i++) total += _auras[i].Delta;
        return total;
    }

    internal Status Copy()
    {
        var copy = new Status(Config, Base, Param);
        copy._auras.AddRange(_auras);
        return copy;
    }
}
