using System;
using System.Collections.Generic;

public class Ability : INameId, ITriggered
{
    public AbilityConfig Config { get; }

    public string Id => Config.Id;
    public Keyword Keywords => Config.Keywords;
    public PositionTargeting Targeting => Config.Targeting;
    public Trigger Trigger => Config.Trigger;
    public GridSelection Area => Config.Area;
    public EffectTargeting EffectTarget => Config.EffectTarget;
    public bool IsCastable => !Config.IsPassive;
    public bool HasMoveEffect => Effects != null && Effects.Exists(effect => effect is MoveEffect);
    public bool IsPureMove => Config.IsPureMove;
    public bool HasCounter => Config.Counter.HasValue || Config.CounterStatus != null;
    public int Count { get; private set; }
    public List<AbilityEffect> Effects => Config.Effects;
    public List<EffectStep> Steps => Config.Steps;

    public int DelayRemaining { get; private set; }
    public bool IsDelayed => DelayRemaining > 0;
    public bool HasStartedDelay { get; private set; }
    public bool Locked { get; private set; }

    internal Ability(AbilityConfig config)
    {
        Config = config;
        Count = config.Counter ?? 1;
        Locked = config.Locked;
    }

    private Ability(Ability source)
    {
        Config = source.Config;
        Count = source.Count;
        DelayRemaining = source.DelayRemaining;
        HasStartedDelay = source.HasStartedDelay;
        Locked = source.Locked;
    }

    internal Ability Copy() => new(this);

    internal bool Execute(GridState state, GridPosition sourcePosition, List<GridPosition> targetPositions,
                          IReadOnlyList<GridPosition> path = null)
    {
        var source = state.GetEntity(sourcePosition);
        if (source == null) return false;
        var origin = new GridSource(state, sourcePosition, source);
        if (!Targeting.GetEffectSteps(origin, targetPositions, out var steps)) return false;
        foreach (var target in targetPositions)
        {
            if (CanAffect(origin, target)) continue;
            GridLog.Warning($"[Ability] {Id} rejected target that affects nothing");
            return false;
        }
        if (path != null && !MovePath.IsValid(origin, this, targetPositions[0], path))
        {
            GridLog.Warning($"[Ability] {Id} rejected traced path");
            return false;
        }
        EffectResolver.Run(new EffectContext(origin, this, path: path, targets: targetPositions), steps, Effects);
        return true;
    }

    public bool CanAffect(GridSource origin, GridPosition target)
    {
        return Targeting != null && Targeting.GetPickSteps(origin, target, out var steps)
               && EffectResolver.AffectsAny(new EffectContext(origin, this), steps, Effects);
    }

    public bool CanAffect(GridSource origin, IReadOnlyList<GridPosition> picked, GridPosition target)
    {
        return CanAffect(origin, target);
    }

    public bool HasTarget(GridSource origin)
    {
        if (Targeting == null) return false;
        foreach (var position in Targeting.GetSelectableSteps(origin).GetPositions())
            if (CanAffect(origin, position)) return true;
        return false;
    }

    public int CounterFor(Entity holder)
    {
        if (Config.CounterStatus == null) return Count;
        if (holder == null || !holder.TryGetComponent<StatusComponent>(out var statuses)) return 0;
        foreach (var status in statuses.Statuses)
            if (status.Id == Config.CounterStatus) return status.Count;
        return 0;
    }

    public void CollectEffectPositions(GridSource origin, GridSteps steps, HashSet<GridPosition> positions, int distance = 0)
    {
        var evt = distance > 0 ? new TriggerEvent(GameEvent.Moved, origin.Entity, distance: distance) : null;
        var cast = new EffectContext(origin, this, null, evt);
        EffectResolver.CollectPositions(cast, EffectTarget, steps, Effects, positions);
    }

    internal void AdjustCount(int amount, int max) => Count = Math.Clamp(Count + amount, 0, max);

    internal void StartDelay()
    {
        DelayRemaining = Config.Delay;
        HasStartedDelay = true;
    }

    internal bool TickDelay()
    {
        if (DelayRemaining <= 0) return false;
        DelayRemaining--;
        return DelayRemaining == 0;
    }

    internal void CancelDelay()
    {
        DelayRemaining = 0;
    }
}
