using System.Collections.Generic;

public class StatusComponent : IEntityComponent
{
    private readonly List<Status> _statuses = new();
    public IReadOnlyList<Status> Statuses => _statuses;

    public StatusComponent(List<(string Id, int Count)> statuses = null)
    {
        if (statuses != null)
            foreach (var (id, count) in statuses)
                if (IdRegistry<StatusConfig>.TryGet(id, out var config)) Apply(config, count, 0);
    }

    private StatusComponent() { }

    public IEntityComponent Copy()
    {
        var copy = new StatusComponent();
        foreach (var status in _statuses) copy._statuses.Add(status.Copy());
        return copy;
    }

    public Status Find(StatusConfig config) => _statuses.Find(status => status.Config == config);

    internal bool Apply(StatusConfig config, int amount, int param)
    {
        var status = Find(config);
        if (status == null)
        {
            if (config.Counter == StatusCounter.Signed)
            {
                if (amount != 0) _statuses.Add(new Status(config, amount, param));
                return false;
            }
            if (config.Counter == StatusCounter.Value)
            {
                if (amount >= 0) _statuses.Add(new Status(config, amount, param));
                return false;
            }
            if (amount > 0) _statuses.Add(new Status(config, config.Counter == StatusCounter.None ? 1 : amount, param));
            return false;
        }
        if (config.Counter == StatusCounter.Signed)
        {
            if (config.Param != StatusParam.None) status.Param = param;
            status.Adjust(amount);
            if (!IsEmpty(status)) return false;
            _statuses.Remove(status);
            return true;
        }
        if (config.Counter == StatusCounter.Value)
        {
            if (amount < 0)
            {
                _statuses.Remove(status);
                return true;
            }
            if (config.Param != StatusParam.None) status.Param = param;
            status.Set(amount);
            return false;
        }
        if (amount > 0)
        {
            if (config.Param != StatusParam.None) status.Param = param;
            if (config.Counter == StatusCounter.Increment) status.Adjust(amount);
            else if (config.Counter == StatusCounter.Decrement) status.Adjust(-1);
        }
        else status.Adjust(amount);
        if (!IsEmpty(status)) return false;
        _statuses.Remove(status);
        return true;
    }

    internal void ClearAuras()
    {
        for (var i = 0; i < _statuses.Count; i++) _statuses[i].ClearAuras();
    }

    internal void AddAura(StatusConfig config, string source, int amount)
    {
        if (amount == 0) return;
        var status = Find(config);
        if (status == null)
        {
            status = new Status(config, 0, 0);
            _statuses.Add(status);
        }
        status.AddAura(source, amount);
    }

    internal void PruneEmpty()
    {
        for (var i = _statuses.Count - 1; i >= 0; i--)
            if (IsEmpty(_statuses[i])) _statuses.RemoveAt(i);
    }

    private static bool IsEmpty(Status status)
    {
        if (status.Auras.Count > 0) return false;
        if (status.Config.Counter == StatusCounter.Value) return false;
        if (status.Config.Counter == StatusCounter.Signed) return status.Base == 0;
        return status.Base <= 0;
    }

    internal void Remove(Status status) => _statuses.Remove(status);
}
