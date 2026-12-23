using System;
using System.Collections.Generic;

public sealed partial class GridState
{
    internal void MarkAbilityUsed(Entity entity)
    {
        if (!_usedAbilityThisTurn.Contains(entity.Uid)) _usedAbilityThisTurn.Add(entity.Uid);
    }

    internal void MarkSummonedThisTurn(Entity entity)
    {
        if (entity != null && !_summonedThisTurn.Contains(entity.Uid)) _summonedThisTurn.Add(entity.Uid);
    }

    internal void GrantMoveAction(Entity entity)
    {
        if (entity == null) return;
        _acted.Remove(entity.Uid);
        if (!_moveOnly.Contains(entity.Uid)) _moveOnly.Add(entity.Uid);
    }

    internal void ResetTurnActions()
    {
        if (!Definition.RosterMode)
        {
            SummonsRemaining = 0;
            MovesRemaining = 0;
            return;
        }
        SummonsRemaining = 1;
        MovesRemaining = 1;
    }

    internal void SpendSummon()
    {
        SummonsRemaining = System.Math.Max(0, SummonsRemaining - 1);
    }

    internal void SpendMove()
    {
        MovesRemaining = System.Math.Max(0, MovesRemaining - 1);
    }

    internal void GrantMove(int amount = 1)
    {
        if (amount <= 0) return;
        MovesRemaining += amount;
    }

    internal bool HasRemainingTurnAction()
    {
        return CanSummonAny(ActivePlayer) || GetAvailableEntityPositions().Count > 0;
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
        while (!IsGameOver && !HasPendingDraw && !IsMulliganPhase && !HasRemainingTurnAction())
        {
            _consecutivePasses++;
            if (_consecutivePasses >= RemainingPlayers() && (!Definition.CardManaMode || !CanAnyPlayerGainResources()))
            {
                Outcome = GameOutcome.Draw;
                return;
            }
            StartNextTurn();
        }
    }

    private bool CanAnyPlayerGainResources()
    {
        for (var player = 1; player <= Definition.PlayerCount; player++)
        {
            if (_eliminated[player]) continue;
            if (_maxMana[player] < Definition.MaxManaCap || _reserves[player].Count > 0) return true;
        }
        return false;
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
        for (var i = _pendingSpells.Count - 1; i >= 0; i--)
        {
            if (_pendingSpells[i].Player == player) _pendingSpells.RemoveAt(i);
        }
        _eliminated[player] = true;
        _mulliganDone[player] = true;
        CheckVictory();
        if (IsGameOver || player != ActivePlayer) return true;
        _consecutivePasses = 0;
        BeginTurn(NextPlayer(ActivePlayer));
        ResolveForcedPasses();
        return true;
    }

    public bool IsEliminated(int player) => player >= 1 && player <= Definition.PlayerCount && _eliminated[player];

    internal void EliminatePlayer(int player)
    {
        if (IsGameOver || player < 1 || player > Definition.PlayerCount || _eliminated[player]) return;
        _eliminated[player] = true;
        CheckVictory();
    }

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
        ClearEndOfTurnStatuses(ActivePlayer);
        ClaimCaptureSquares(ActivePlayer);
        CheckEliminations();
        if (IsGameOver) return;
        if (!Definition.CardManaMode) RequestFillHand(ActivePlayer);
        BeginTurn(NextPlayer(ActivePlayer));
    }

    private void TickWindups(int player)
    {
        var entities = new List<Entity>(ResolutionOrder.Entities);
        foreach (var entity in entities)
        {
            if (!IsOnBoard(entity)) continue;
            if (!IsOwnedBy(entity, player)) continue;
            if (StatusComponent.IsAbilityLocked(entity)) continue;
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

    private void ClearEndOfTurnStatuses(int player)
    {
        foreach (var entity in new List<Entity>(ResolutionOrder.Entities))
        {
            if (!IsOwnedBy(entity, player)) continue;
            if (!entity.TryGetComponent<StatusComponent>(out var statuses)) continue;
            for (var i = statuses.Statuses.Count - 1; i >= 0; i--)
            {
                var status = statuses.Statuses[i];
                if (status.Config.Counter != StatusCounter.None) continue;
                ApplyStatus(entity, status.Config, -status.Count);
            }
        }
    }

    private void BeginTurn(int player)
    {
        ActivePlayer = player;
        Turn++;
        ResetTurnActions();
        if (Definition.CardManaMode) StartCardManaTurn(player);
        _acted.Clear();
        _moveOnly.Clear();
        _usedAbilityThisTurn.Clear();
        _summonedThisTurn.Clear();
        _turnUsedAbility = false;
        ScoreCaptureSquares(ActivePlayer);
        if (IsGameOver) return;
        TickWindups(ActivePlayer);
        TickPendingSpells(ActivePlayer);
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
