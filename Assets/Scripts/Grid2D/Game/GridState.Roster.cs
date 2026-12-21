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

    public bool HasFreeRefresh(int player)
    {
        if (player < 1 || player > Definition.PlayerCount) return false;
        return !_freeRefreshUsed[player];
    }

    public int GetMaxMana(int player)
    {
        if (player < 1 || player > Definition.PlayerCount) return 0;
        return _maxMana[player];
    }

    public int GetCurrentMana(int player)
    {
        if (player < 1 || player > Definition.PlayerCount) return 0;
        return _currentMana[player];
    }

    public bool HasCompletedMulligan(int player)
    {
        if (player < 1 || player > Definition.PlayerCount) return true;
        return _mulliganDone[player];
    }

    public bool CanMulligan(int player)
    {
        if (!Definition.CardManaMode || IsGameOver || HasPendingDraw) return false;
        if (player < 1 || player > Definition.PlayerCount || _eliminated[player]) return false;
        return !_mulliganDone[player];
    }

    public bool MulliganNeedsSeed(int player, int replaceCount)
    {
        if (player < 1 || player > Definition.PlayerCount) return false;
        var reservesCount = _reserves[player].Count;
        return replaceCount > 0 && reservesCount > 0 && reservesCount != replaceCount;
    }

    public int NextMulliganPlayer
    {
        get
        {
            for (var player = 1; player <= Definition.PlayerCount; player++)
            {
                if (!_eliminated[player] && !_mulliganDone[player]) return player;
            }
            return ActivePlayer;
        }
    }

    private bool HasPendingMulligan()
    {
        for (var player = 1; player <= Definition.PlayerCount; player++)
        {
            if (!_eliminated[player] && !_mulliganDone[player]) return true;
        }
        return false;
    }

    private bool HasAffordableHandCard(int player)
    {
        var hand = _hands[player];
        var mana = _currentMana[player];
        for (var i = 0; i < hand.Count; i++)
        {
            if (IdRegistry<EntityConfig>.TryGet(hand[i], out var config) && config.Cost <= mana) return true;
        }
        return false;
    }

    public bool CanRefresh(int player)
    {
        if (!Definition.RosterMode || Definition.CardManaMode || !CanPlayerAct(player)) return false;
        if (_hands[player].Count == 0 || _reserves[player].Count == 0) return false;
        return HasFreeRefresh(player) || SummonsRemaining > 0;
    }

    public bool RefreshNeedsSeed(int player)
    {
        if (player < 1 || player > Definition.PlayerCount) return false;
        var handCount = _hands[player].Count;
        var reservesCount = _reserves[player].Count;
        return handCount > 0 && reservesCount > 0 && reservesCount != handCount;
    }

    public bool IsSummonBlocked(int player, GridPosition position)
    {
        if (!position.IsValid() || player < 1 || player > Definition.PlayerCount) return false;
        var playerSide = Definition.SideOf(player);
        foreach (var entity in ResolutionOrder.Entities)
        {
            if (!entity.TryGetComponent<ControlComponent>(out var control)) continue;
            if (control.PlayerController == 0 || control.Side == playerSide) continue;
            if (!entity.TryGetComponent<AbilityComponent>(out var abilities)) continue;
            foreach (var ability in abilities.List)
            {
                if (!ability.Config.BlocksEnemySummon) continue;
                var origin = new GridSource(this, entity.Position, entity);
                GridSteps steps;
                if (ability.EffectTarget != null) steps = ability.EffectTarget.Resolve(origin);
                else if (ability.Area != null) steps = ability.Area.GetGridSteps(origin);
                else continue;
                for (var group = 0; group < steps.GroupCount; group++)
                {
                    if (steps.Contains(position, group)) return true;
                }
            }
        }
        return false;
    }

    public bool IsSummonAllowed(int player, GridPosition position)
    {
        if (!position.IsValid() || player < 1 || player > Definition.PlayerCount) return false;
        if (!Definition.RequireSummonSource) return true;
        var playerSide = Definition.SideOf(player);
        foreach (var entity in ResolutionOrder.Entities)
        {
            if (!entity.TryGetComponent<ControlComponent>(out var control)) continue;
            if (control.PlayerController == 0 || control.Side != playerSide) continue;
            if (!entity.TryGetComponent<AbilityComponent>(out var abilities)) continue;
            foreach (var ability in abilities.List)
            {
                if (!ability.Config.AllowsAllySummon) continue;
                var origin = new GridSource(this, entity.Position, entity);
                GridSteps steps;
                if (ability.EffectTarget != null) steps = ability.EffectTarget.Resolve(origin);
                else if (ability.Area != null) steps = ability.Area.GetGridSteps(origin);
                else continue;
                for (var group = 0; group < steps.GroupCount; group++)
                {
                    if (steps.Contains(position, group)) return true;
                }
            }
        }
        return false;
    }

    public bool CanSummon(int player, string unitId, GridPosition position)
    {
        if (!CanPlayerAct(player)) return false;
        if (!IdRegistry<EntityConfig>.TryGet(unitId, out var config)) return false;
        if (Definition.CardManaMode)
        {
            if (_currentMana[player] < config.Cost) return false;
        }
        else if (Definition.RosterMode && SummonsRemaining < 1)
        {
            return false;
        }
        if (!HasHandUnit(player, unitId)) return false;
        if (config.IsSpell)
        {
            if (config.TargetsDeck) return true;
            return position.IsValid();
        }
        if (!Definition.IsSummonable(position)) return false;
        if (!IsSummonAllowed(player, position)) return false;
        if (IsSummonBlocked(player, position)) return false;
        return IsTraversable(position);
    }

    public bool CanSummon(int player, string unitId, GridPosition position, GridDirectionFacing facing)
    {
        if (!CanSummon(player, unitId, position)) return false;
        if (IdRegistry<EntityConfig>.TryGet(unitId, out var config) && config.IsSpell) return true;
        return facing == Definition.FacingOf(player) || GridUtil.IsValidFacing(position, facing);
    }

    public bool CanSummonAny(int player)
    {
        if (player < 1 || player > Definition.PlayerCount || _hands[player].Count == 0) return false;
        if (Definition.CardManaMode)
        {
            if (!HasAffordableHandCard(player)) return false;
        }
        else if (Definition.RosterMode && SummonsRemaining < 1)
        {
            return false;
        }
        var hand = _hands[player];
        var mana = _currentMana[player];
        for (var i = 0; i < hand.Count; i++)
        {
            if (!IdRegistry<EntityConfig>.TryGet(hand[i], out var config)) continue;
            if (Definition.CardManaMode && config.Cost > mana) continue;
            if (config.IsSpell) return true;
        }
        for (var i = 0; i < _entities.Length; i++)
        {
            var position = new GridPosition(this, i);
            if (Definition.IsSummonable(position) && IsTraversable(position) && IsSummonAllowed(player, position) && !IsSummonBlocked(player, position)) return true;
        }
        return false;
    }

    public HashSet<GridPosition> GetSummonablePositions(int player)
    {
        var positions = new HashSet<GridPosition>();
        if (!CanPlayerAct(player) || _hands[player].Count == 0) return positions;
        if (Definition.CardManaMode)
        {
            if (!HasAffordableHandCard(player)) return positions;
        }
        else if (Definition.RosterMode && SummonsRemaining < 1)
        {
            return positions;
        }
        for (var i = 0; i < _entities.Length; i++)
        {
            var position = new GridPosition(this, i);
            if (Definition.IsSummonable(position) && IsTraversable(position) && IsSummonAllowed(player, position) && !IsSummonBlocked(player, position)) positions.Add(position);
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
        if (config.IsSpell)
        {
            CastSpell(player, config, position, facing);
            return true;
        }
        var entity = Definition.CreateEntity(config, player, facing);
        if (!SetEntityPosition(position, entity))
        {
            _hands[player].Insert(index, unitId);
            return false;
        }
        Triggers.Emit(new TriggerEvent(GameEvent.Played, entity));
        Triggers.Resolve();
        return true;
    }

    private void CastSpell(int player, EntityConfig config, GridPosition position, GridDirectionFacing facing)
    {
        if (config.Abilities == null || config.Abilities.Count == 0) return;
        if (!IdRegistry<AbilityConfig>.TryGet(config.Abilities[0], out var abilityConfig)) return;
        if (abilityConfig.Windup > 0)
        {
            var dim1 = position.IsValid() ? position.Dim1 : 0;
            _pendingSpells.Add(new PendingSpell(player, config.Id, dim1, facing, abilityConfig.Windup));
            return;
        }
        ExecuteSpell(player, config, abilityConfig, position, facing);
    }

    private void TickPendingSpells(int player)
    {
        for (var i = 0; i < _pendingSpells.Count;)
        {
            var pending = _pendingSpells[i];
            if (pending.Player != player)
            {
                i++;
                continue;
            }
            pending.RemainingTurns--;
            if (pending.RemainingTurns > 0)
            {
                i++;
                continue;
            }
            _pendingSpells.RemoveAt(i);
            if (!IdRegistry<EntityConfig>.TryGet(pending.SpellId, out var config)) continue;
            if (config.Abilities == null || config.Abilities.Count == 0) continue;
            if (!IdRegistry<AbilityConfig>.TryGet(config.Abilities[0], out var abilityConfig)) continue;
            var pos = new GridPosition(this, pending.Position);
            ExecuteSpell(pending.Player, config, abilityConfig, pos, pending.Facing);
        }
    }

    private void ExecuteSpell(int player, EntityConfig config, AbilityConfig abilityConfig, GridPosition position, GridDirectionFacing facing)
    {
        var caster = Definition.CreateEntity(config, player, facing);
        var resolvedPosition = position.IsValid() ? position : new GridPosition(this, 0);
        caster.SetPosition(resolvedPosition);
        var ability = new Ability(abilityConfig);
        var origin = new GridSource(this, resolvedPosition, caster);
        var ctx = new EffectContext(origin, ability, null, null);
        if (ability.Steps is { Count: > 0 })
        {
            EffectResolver.RunSteps(ctx, ability.Steps);
            Triggers.Resolve();
            return;
        }
        GridSteps steps;
        if (ability.EffectTarget != null)
        {
            steps = ability.EffectTarget.ResolveSteps(ctx);
        }
        else if (ability.Area != null)
        {
            steps = ability.Area.GetGridSteps(origin);
        }
        else
        {
            steps = new GridSteps();
            steps.Add(new GridStep(resolvedPosition, GridDirection.All, 0));
        }
        EffectResolver.Run(ctx, ability.EffectTarget, steps, ability.Effects);
        Triggers.Resolve();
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

    internal bool MoveOpeningHandUnits(int player)
    {
        if (!Definition.RosterMode) return false;
        if (player < 1 || player > Definition.PlayerCount) return false;
        if (_eliminated[player]) return false;
        var targetSize = Definition.ActiveRosterSize > 0
            ? Definition.ActiveRosterSize
            : _hands[player].Count + _reserves[player].Count;
        var spaces = targetSize - _hands[player].Count;
        if (spaces <= 0) return false;

        var openingCount = 0;
        for (var i = 0; i < _reserves[player].Count; i++)
        {
            if (IdRegistry<EntityConfig>.TryGet(_reserves[player][i], out var config) && config.OpeningHand)
            {
                openingCount++;
            }
        }
        if (openingCount == 0) return false;

        if (openingCount > spaces)
        {
            _pendingDraws.Add(new PendingDraw(player, spaces, openingHandOnly: true));
            return true;
        }

        for (var i = 0; i < _reserves[player].Count;)
        {
            var unitId = _reserves[player][i];
            if (IdRegistry<EntityConfig>.TryGet(unitId, out var config) && config.OpeningHand)
            {
                _hands[player].Add(unitId);
                _reserves[player].RemoveAt(i);
            }
            else
            {
                i++;
            }
        }
        return false;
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
        if (expected.OpeningHandOnly)
        {
            var pool = new List<string>();
            for (var i = 0; i < reserves.Count; i++)
            {
                if (IdRegistry<EntityConfig>.TryGet(reserves[i], out var config) && config.OpeningHand)
                {
                    pool.Add(reserves[i]);
                }
            }
            var poolDrawCount = Math.Min(count, pool.Count);
            if (pool.Count > poolDrawCount && (seed == null || seed.Length != DeckRng.SeedSize)) return false;

            _pendingDraws.RemoveAt(0);
            for (var i = reserves.Count - 1; i >= 0; i--)
            {
                if (IdRegistry<EntityConfig>.TryGet(reserves[i], out var config) && config.OpeningHand)
                {
                    reserves.RemoveAt(i);
                }
            }
            DeckRng.Draw(pool, _hands[player], poolDrawCount, seed);
            for (var i = 0; i < pool.Count; i++) reserves.Add(pool[i]);
            DeckRng.SortCanonical(reserves);
            if (_pendingDraws.Count == 0) ResolveForcedPasses();
            return true;
        }

        var drawCount = Math.Min(count, reserves.Count);
        if (reserves.Count > drawCount && (seed == null || seed.Length != DeckRng.SeedSize)) return false;

        _pendingDraws.RemoveAt(0);
        DeckRng.Draw(reserves, _hands[player], drawCount, seed);
        if (_pendingDraws.Count == 0) ResolveForcedPasses();
        return true;
    }

    internal bool RefreshHand(int player, byte[] seed)
    {
        if (!CanRefresh(player)) return false;
        if (RefreshNeedsSeed(player) && (seed == null || seed.Length != DeckRng.SeedSize)) return false;

        var isFree = HasFreeRefresh(player);
        _freeRefreshUsed[player] = true;
        if (!isFree) SpendSummon();
        DeckRng.RefreshHand(_reserves[player], _hands[player], seed);
        return true;
    }

    internal void RequestDraw(int player, int count)
    {
        if (!Definition.RosterMode || count <= 0) return;
        if (player < 1 || player > Definition.PlayerCount) return;
        if (_eliminated[player] || _reserves[player].Count == 0) return;
        if (_reserves[player].Count <= count)
        {
            DeckRng.Draw(_reserves[player], _hands[player], count, null);
            return;
        }
        _pendingDraws.Add(new PendingDraw(player, count));
    }

    internal void StartCardManaTurn(int player)
    {
        if (!Definition.CardManaMode) return;
        if (player < 1 || player > Definition.PlayerCount) return;
        if (_maxMana[player] < Definition.MaxManaCap) _maxMana[player]++;
        _currentMana[player] = _maxMana[player];
        RequestDraw(player, 1);
    }

    internal void SpendMana(int player, int amount)
    {
        if (player < 1 || player > Definition.PlayerCount || amount <= 0) return;
        _currentMana[player] = Math.Max(0, _currentMana[player] - amount);
    }

    internal bool ApplyMulligan(int player, IReadOnlyList<int> handIndices, byte[] seed)
    {
        if (!CanMulligan(player)) return false;
        var hand = _hands[player];
        var replaceCount = handIndices != null ? handIndices.Count : 0;
        if (replaceCount > 0)
        {
            var seen = new HashSet<int>();
            for (var i = 0; i < replaceCount; i++)
            {
                var idx = handIndices[i];
                if (idx < 0 || idx >= hand.Count || !seen.Add(idx)) return false;
            }
            if (MulliganNeedsSeed(player, replaceCount) && (seed == null || seed.Length != DeckRng.SeedSize)) return false;
            DeckRng.Mulligan(_reserves[player], hand, handIndices, seed);
        }
        _mulliganDone[player] = true;
        if (!HasPendingMulligan())
        {
            StartCardManaTurn(ActivePlayer);
            if (!HasPendingDraw) ResolveForcedPasses();
        }
        return true;
    }
}
