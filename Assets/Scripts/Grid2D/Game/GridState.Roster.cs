using System;
using System.Collections.Generic;

public sealed partial class GridState
{
    public IReadOnlyList<string> GetHand(int player)
    {
        if (player < 1 || player > Definition.PlayerCount) return Array.Empty<string>();
        return _hands[player];
    }

    public IReadOnlyList<string> GetReserves(int player)
    {
        if (player < 1 || player > Definition.PlayerCount) return Array.Empty<string>();
        return _reserves[player];
    }

    public bool HasHandUnit(int player, string unitId)
    {
        if (player < 1 || player > Definition.PlayerCount || string.IsNullOrEmpty(unitId)) return false;
        return _hands[player].Contains(unitId);
    }

    public bool HasFreeShuffle(int player)
    {
        if (player < 1 || player > Definition.PlayerCount) return false;
        return !_freeShuffleUsed[player];
    }

    public int ShuffleCost(int player)
    {
        return HasFreeShuffle(player) ? 0 : 1;
    }

    public bool CanShuffle(int player)
    {
        if (!Definition.RosterMode || !CanPlayerAct(player)) return false;
        if (_hands[player].Count == 0 || _reserves[player].Count == 0) return false;
        return ActionPoints >= ShuffleCost(player);
    }

    public bool ShuffleNeedsSeed(int player)
    {
        if (player < 1 || player > Definition.PlayerCount) return false;
        var handCount = _hands[player].Count;
        var reservesCount = _reserves[player].Count;
        return handCount > 0 && reservesCount > 0 && reservesCount != handCount;
    }

    public bool CanSummon(int player, string unitId, GridPosition position)
    {
        if (!CanPlayerAct(player)) return false;
        if (Definition.RosterMode && ActionPoints < 1) return false;
        if (!HasHandUnit(player, unitId)) return false;
        if (!Definition.IsSummonable(position)) return false;
        return IsTraversable(position);
    }

    public bool CanSummon(int player, string unitId, GridPosition position, GridDirectionFacing facing)
    {
        if (!CanSummon(player, unitId, position)) return false;
        return facing == Definition.FacingOf(player) || GridUtil.IsValidFacing(position, facing);
    }

    public bool CanSummonAny(int player)
    {
        if (player < 1 || player > Definition.PlayerCount || _hands[player].Count == 0) return false;
        if (Definition.RosterMode && ActionPoints < 1) return false;
        for (var i = 0; i < _entities.Length; i++)
        {
            var position = new GridPosition(this, i);
            if (Definition.IsSummonable(position) && IsTraversable(position)) return true;
        }
        return false;
    }

    public HashSet<GridPosition> GetSummonablePositions(int player)
    {
        var positions = new HashSet<GridPosition>();
        if (!CanPlayerAct(player) || _hands[player].Count == 0) return positions;
        if (Definition.RosterMode && ActionPoints < 1) return positions;
        for (var i = 0; i < _entities.Length; i++)
        {
            var position = new GridPosition(this, i);
            if (Definition.IsSummonable(position) && IsTraversable(position)) positions.Add(position);
        }
        return positions;
    }

    internal bool SummonUnit(int player, string unitId, GridPosition position, GridDirectionFacing facing)
    {
        if (!CanSummon(player, unitId, position, facing)) return false;
        if (!IdRegistry<EntityConfig>.TryGet(unitId, out var config)) return false;
        var index = _hands[player].IndexOf(unitId);
        if (index < 0) return false;
        _hands[player].RemoveAt(index);
        var entity = Definition.CreateEntity(config, player, facing);
        if (!SetEntityPosition(position, entity))
        {
            _hands[player].Insert(index, unitId);
            return false;
        }
        Triggers.Emit(new TriggerEvent(GameEvent.Summoned, entity));
        Triggers.Resolve();
        return true;
    }

    internal bool ReorderRoster(int player, int fromIndex, int toIndex)
    {
        if (!Definition.RosterMode || !CanPlayerAct(player)) return false;
        if (player < 1 || player > Definition.PlayerCount) return false;
        var hand = _hands[player];
        if (fromIndex < 0 || fromIndex >= hand.Count) return false;
        if (toIndex < 0 || toIndex >= hand.Count) return false;
        if (fromIndex == toIndex) return false;
        var unitId = hand[fromIndex];
        hand.RemoveAt(fromIndex);
        hand.Insert(toIndex, unitId);
        return true;
    }

    internal void RequestFillHand(int player)
    {
        if (!Definition.RosterMode) return;
        if (player < 1 || player > Definition.PlayerCount) return;
        if (_eliminated[player]) return;
        var targetSize = Definition.ActiveRosterSize > 0
            ? Definition.ActiveRosterSize
            : _hands[player].Count + _reserves[player].Count;
        var needed = targetSize - _hands[player].Count;
        if (needed <= 0 || _reserves[player].Count == 0) return;

        if (_reserves[player].Count <= needed)
        {
            DeckRng.Draw(_reserves[player], _hands[player], needed, null);
            return;
        }
        _pendingDraws.Add(new PendingDraw(player, needed));
    }

    internal bool ApplyDraw(int player, int count, byte[] seed)
    {
        if (!Definition.RosterMode || IsGameOver) return false;
        if (player < 1 || player > Definition.PlayerCount || count <= 0) return false;
        if (_pendingDraws.Count == 0) return false;

        var expected = _pendingDraws[0];
        if (expected.Player != player || expected.Count != count) return false;

        var reserves = _reserves[player];
        var drawCount = Math.Min(count, reserves.Count);
        if (reserves.Count > drawCount && (seed == null || seed.Length != DeckRng.SeedSize)) return false;

        _pendingDraws.RemoveAt(0);
        DeckRng.Draw(reserves, _hands[player], drawCount, seed);
        if (_pendingDraws.Count == 0) ResolveForcedPasses();
        return true;
    }

    internal bool ShuffleHand(int player, byte[] seed)
    {
        if (!CanShuffle(player)) return false;
        if (ShuffleNeedsSeed(player) && (seed == null || seed.Length != DeckRng.SeedSize)) return false;

        var cost = ShuffleCost(player);
        _freeShuffleUsed[player] = true;
        if (cost > 0) SpendActionPoints(cost);
        DeckRng.ShuffleHand(_reserves[player], _hands[player], seed);
        return true;
    }
}
