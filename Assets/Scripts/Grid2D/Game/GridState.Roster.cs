using System;
using System.Collections.Generic;

public sealed partial class GridState
{
    public IReadOnlyList<string> GetRoster(int player)
    {
        if (player < 1 || player > Definition.PlayerCount) return Array.Empty<string>();
        return _rosters[player];
    }

    public bool HasRosterUnit(int player, string unitId)
    {
        if (player < 1 || player > Definition.PlayerCount || string.IsNullOrEmpty(unitId)) return false;
        return _rosters[player].Contains(unitId);
    }

    public bool CanSummon(int player, string unitId, GridPosition position)
    {
        if (!CanPlayerAct(player)) return false;
        if (Definition.RosterMode && ActionPoints < 1) return false;
        if (!HasRosterUnit(player, unitId)) return false;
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
        if (player < 1 || player > Definition.PlayerCount || _rosters[player].Count == 0) return false;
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
        if (!CanPlayerAct(player) || _rosters[player].Count == 0) return positions;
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
        var index = _rosters[player].IndexOf(unitId);
        if (index < 0) return false;
        _rosters[player].RemoveAt(index);
        var entity = Definition.CreateEntity(config, player, facing);
        if (!SetEntityPosition(position, entity))
        {
            _rosters[player].Insert(index, unitId);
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
        var roster = _rosters[player];
        if (fromIndex < 0 || fromIndex >= roster.Count) return false;
        if (toIndex < 0 || toIndex >= roster.Count) return false;
        if (fromIndex == toIndex) return false;
        var unitId = roster[fromIndex];
        roster.RemoveAt(fromIndex);
        roster.Insert(toIndex, unitId);
        return true;
    }
}
