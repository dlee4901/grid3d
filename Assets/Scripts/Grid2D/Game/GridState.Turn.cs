using System;
using System.Collections.Generic;

public sealed partial class GridState
{
    internal void MarkAbilityUsed(Entity entity)
    {
        if (!_usedAbilityThisTurn.Contains(entity.Uid)) _usedAbilityThisTurn.Add(entity.Uid);
    }

    internal void GrantMoveAction(Entity entity)
    {
        if (entity == null) return;
        _acted.Remove(entity.Uid);
        if (!_moveOnly.Contains(entity.Uid)) _moveOnly.Add(entity.Uid);
    }

    internal void SpendActionPoints(int amount)
    {
        if (amount <= 0) return;
        ActionPoints = System.Math.Max(0, ActionPoints - amount);
    }

    internal void GrantActionPoints(int amount)
    {
        if (amount <= 0) return;
        ActionPoints += amount;
    }

    public int StartingActionPoints(int player)
    {
        if (!Definition.RosterMode) return 0;
        var points = 1;
        foreach (var index in Definition.BonusActionSquares)
        {
            if (IsOwnedBy(_entities[index], player)) points++;
        }
        return points;
    }

    internal void MarkActed(Entity entity, bool opener)
    {
        if (Definition.RosterMode) return;
        var first = !_turnUsedAbility;
        _turnUsedAbility = true;
        if (_moveOnly.Remove(entity.Uid))
        {
            _acted.Add(entity.Uid);
            return;
        }
        if (opener && first) return;
        _acted.Add(entity.Uid);
    }

    internal void AdvanceTurn()
    {
        _consecutivePasses = 0;
        StartNextTurn();
        ResolveForcedPasses();
    }

    internal void ResolveForcedPasses()
    {
        while (!IsGameOver && !HasPendingDraw && GetAvailableEntityPositions().Count == 0 && !CanSummonAny(ActivePlayer))
        {
            _consecutivePasses++;
            if (_consecutivePasses >= RemainingPlayers())
            {
                Outcome = GameOutcome.Draw;
                return;
            }
            StartNextTurn();
        }
    }

    internal bool Forfeit(int player)
    {
        if (IsGameOver || player < 1 || player > Definition.PlayerCount || _eliminated[player]) return false;
        for (var i = 0; i < _entities.Length; i++)
        {
            var entity = _entities[i];
            if (!IsOwnedBy(entity, player)) continue;
            RemoveEntity(entity.Position);
        }
        _hands[player].Clear();
        _reserves[player].Clear();
        for (var i = _pendingDraws.Count - 1; i >= 0; i--)
        {
            if (_pendingDraws[i].Player == player) _pendingDraws.RemoveAt(i);
        }
        _eliminated[player] = true;
        CheckVictory();
        if (IsGameOver || player != ActivePlayer) return true;
        _consecutivePasses = 0;
        BeginTurn(NextPlayer(ActivePlayer));
        ResolveForcedPasses();
        return true;
    }

    public bool IsEliminated(int player) => player >= 1 && player <= Definition.PlayerCount && _eliminated[player];

    public bool IsWinner(int player) => Outcome == GameOutcome.Victory && Definition.SideOf(player) == Winner;

    internal void CheckEliminations()
    {
        if (IsGameOver) return;
        for (var player = 1; player <= Definition.PlayerCount; player++)
            if (!_eliminated[player] && !HasUnits(player)) _eliminated[player] = true;
        CheckVictory();
    }

    private bool HasUnits(int player)
    {
        if (_hands[player].Count > 0 || _reserves[player].Count > 0) return true;
        foreach (var entity in _entities)
            if (IsOwnedBy(entity, player)) return true;
        return false;
    }

    private void CheckVictory()
    {
        var side = 0;
        for (var player = 1; player <= Definition.PlayerCount; player++)
        {
            if (_eliminated[player]) continue;
            var playerSide = Definition.SideOf(player);
            if (side != 0 && playerSide != side) return;
            side = playerSide;
        }
        if (side == 0)
        {
            Outcome = GameOutcome.Draw;
            return;
        }
        Outcome = GameOutcome.Victory;
        Winner = side;
    }

    private int RemainingPlayers()
    {
        var count = 0;
        for (var player = 1; player <= Definition.PlayerCount; player++)
            if (!_eliminated[player]) count++;
        return count;
    }

    private int NextPlayer(int player)
    {
        for (var step = 1; step <= Definition.PlayerCount; step++)
        {
            var next = (player - 1 + step) % Definition.PlayerCount + 1;
            if (!_eliminated[next]) return next;
        }
        return player;
    }

    private void StartNextTurn()
    {
        TickCooldowns(ActivePlayer);
        foreach (var entity in ResolutionOrder.Entities)
            if (IsOwnedBy(entity, ActivePlayer))
                Triggers.Emit(new TriggerEvent(GameEvent.TurnEnd, entity));
        Triggers.Resolve();
        ClearTriggeredStatuses();
        CheckEliminations();
        if (IsGameOver) return;
        RequestFillHand(ActivePlayer);
        PromoteCaptureZoneUnits(ActivePlayer);
        BeginTurn(NextPlayer(ActivePlayer));
    }

    private void TickWindups(int player)
    {
        var entities = new List<Entity>(ResolutionOrder.Entities);
        foreach (var entity in entities)
        {
            if (!IsOnBoard(entity)) continue;
            if (!IsOwnedBy(entity, player)) continue;
            if (!entity.TryGetComponent<AbilityComponent>(out var abilities)) continue;
            foreach (var ability in abilities.List)
            {
                if (!ability.IsWindingUp) continue;
                if (!ability.TickWindup()) continue;
                if (!IsOnBoard(entity)) break;
                var origin = new GridSource(this, entity.Position, entity);
                var ctx = new EffectContext(origin, null, ability, null);
                if (ability.Steps is { Count: > 0 })
                {
                    if (ability.Config.Cooldown > 0) ability.RecordCast();
                    EffectResolver.RunSteps(ctx, ability.Steps);
                    Triggers.Resolve();
                    continue;
                }
                GridSteps steps;
                if (ability.EffectTarget != null)
                    steps = ability.EffectTarget.ResolveSteps(ctx);
                else if (ability.Area != null)
                    steps = ability.Area.GetGridSteps(origin);
                else
                {
                    steps = new GridSteps();
                    steps.Add(new GridStep(entity.Position, GridDirection.All, 0));
                }
                if (ability.Config.Cooldown > 0) ability.RecordCast();
                if (ability.EffectTarget is SeekTargeting seek) seek.FaceTarget(origin);
                EffectResolver.Run(ctx, ability.EffectTarget, steps, ability.Effects);
                Triggers.Resolve();
            }
        }
    }

    private void ClearTriggeredStatuses()
    {
        foreach (var entity in new List<Entity>(ResolutionOrder.Entities))
        {
            if (!entity.TryGetComponent<StatusComponent>(out var statuses)) continue;
            for (var i = statuses.Statuses.Count - 1; i >= 0; i--)
            {
                var status = statuses.Statuses[i];
                if (!status.Config.ExpireAfterTriggered || status.Param == 0) continue;
                ApplyStatus(entity, status.Config, -status.Count);
            }
        }
    }

    private void PromoteCaptureZoneUnits(int player)
    {
        if (Definition.RosterMode || Definition.HasPlayerCaptures) return;
        var entities = new List<Entity>(ResolutionOrder.Entities);
        foreach (var entity in entities)
        {
            if (!Definition.IsCaptureZone(entity.Position)) continue;
            if (!IsOwnedBy(entity, player)) continue;
            ResolutionOrder.MoveToFront(entity);
        }
    }

    private void BeginTurn(int player)
    {
        ActivePlayer = player;
        Turn++;
        ActionPoints = StartingActionPoints(player);
        _acted.Clear();
        _moveOnly.Clear();
        _usedAbilityThisTurn.Clear();
        _turnUsedAbility = false;
        TickCapture();
        if (IsGameOver) return;
        TickWindups(ActivePlayer);
        CheckEliminations();
        if (IsGameOver) return;
        foreach (var entity in ResolutionOrder.Entities)
            if (IsOwnedBy(entity, ActivePlayer))
                Triggers.Emit(new TriggerEvent(GameEvent.TurnStart, entity));
        Triggers.Resolve();
        CheckEliminations();
    }

    private void TickCooldowns(int player)
    {
        for (var i = 0; i < _entities.Length; i++)
        {
            var entity = _entities[i];
            if (!IsOwnedBy(entity, player)) continue;
            if (!entity.TryGetComponent<AbilityComponent>(out var abilities)) continue;
            foreach (var ability in abilities.List) ability.TurnUpdate();
        }
    }
}
