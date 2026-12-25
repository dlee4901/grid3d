using System.Collections.Generic;
using TMPro;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class PlayerInputController : LoggableBehaviour
{
    public PlayerInputState State { get; private set; }
    public string ActiveAbilityId { get; private set; }
    public string ActiveSummonUnitId { get; private set; }
    public string InspectedRosterUnitId { get; private set; }
    public int InspectedRosterSeat { get; private set; }
    public event System.Action<string> OnActiveAbilityChanged;
    public event System.Action TargetingChanged;
    public bool CanAct => _ctx.Dispatcher.Enabled && _ctx.Grid.CanPlayerAct(_ctx.Dispatcher.LocalSeat);
    public bool CanConfirm => State is AbilityPreviewState { Castable: true } or SummonPreviewState { Summonable: true };

    private PlayerInputContext _ctx;

    public void Init(GridManager manager, GridInput input, CommandDispatcher dispatcher, HighlightRenderer highlights, GridState grid)
    {
        _ctx = new PlayerInputContext
        {
            Controller = this,
            Manager = manager,
            Input = input,
            Dispatcher = dispatcher,
            Turns = manager.Turns,
            Display = new TargetingDisplay(manager, highlights),
            Grid = grid
        };

        State = new IdleState(_ctx);
        State.OnEnter();

        input.OnPositionPressed += OnInputPressed;
        input.OnPositionSelected += OnInputSelected;
        input.OnPositionDragged += OnInputDragged;
        input.OnReleasedOffGrid += OnInputReleasedOffGrid;
        input.OnCancelClicked += OnInputCancel;
    }

    private void OnDestroy()
    {
        if (_ctx?.Input == null) return;
        _ctx.Input.OnPositionPressed -= OnInputPressed;
        _ctx.Input.OnPositionSelected -= OnInputSelected;
        _ctx.Input.OnPositionDragged -= OnInputDragged;
        _ctx.Input.OnReleasedOffGrid -= OnInputReleasedOffGrid;
        _ctx.Input.OnCancelClicked -= OnInputCancel;
    }

    private void OnInputPressed(GridSource pressed) => State.OnPress(pressed);
    private void OnInputSelected(GridSource clicked) => State.OnPositionSelected(clicked);
    private void OnInputDragged(GridSource dragged) => State.OnDrag(dragged);
    private void OnInputReleasedOffGrid() => State.OnReleasedOffGrid();
    private void OnInputCancel() => State.OnCancel();

    public void SetDisplayEnabled(bool enabled)
    {
        if (_ctx.Display.Enabled == enabled) return;
        _ctx.Display.Enabled = enabled;
        ResetToIdle();
    }

    public void Rebind(CommandDispatcher dispatcher, GridState grid)
    {
        _ctx.Dispatcher = dispatcher;
        _ctx.Grid = grid;
        ResetToIdle();
    }

    private void Update()
    {
        if (State == null) return;
        State.OnUpdate();
        var keyboard = Keyboard.current;
        if (keyboard == null || IsTyping()) return;
        if (keyboard.escapeKey.wasPressedThisFrame)
        {
            Log("Cancel (ESC)");
            State.OnCancel();
        }
        for (var i = 0; i < AbilityKeys.Length; i++)
            if (keyboard[AbilityKeys[i]].wasPressedThisFrame) ActivateAbilityAt(i);
    }

    private static bool IsTyping() =>
        EventSystem.current != null
        && EventSystem.current.currentSelectedGameObject is var selected
        && selected != null
        && selected.TryGetComponent<TMP_InputField>(out var field) && field.isFocused;

    private static readonly Key[] AbilityKeys = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4 };

    private void ActivateAbilityAt(int index)
    {
        if (CurrentSelection is not { Entity: { } entity } source) return;
        if (!entity.TryGetComponent<AbilityComponent>(out var abilities) || index >= abilities.List.Count) return;
        Log($"Ability key {index + 1}: {abilities.List[index].Id}");
        State.OnAbilityActivate(abilities.List[index], source);
    }

    public void OnAbilityActivate(Ability ability, GridSource source) => State.OnAbilityActivate(ability, source);
    public void OnPositionSelected(GridSource source) => State.OnPositionSelected(source);
    public void OnSummonUnitSelected(string unitId) => State.OnSummonUnitSelected(unitId);

    public void InspectRosterUnit(string unitId, int seat)
    {
        if (string.IsNullOrEmpty(unitId)) return;
        var toggleOff = InspectedRosterUnitId == unitId && InspectedRosterSeat == seat && ActiveSummonUnitId == null;
        ResetToIdle();
        if (toggleOff) return;
        InspectedRosterUnitId = unitId;
        InspectedRosterSeat = seat;
        TargetingChanged?.Invoke();
    }

    public void OnSummonUnitDropped(string unitId, GridPosition target)
    {
        if (!CanAct) return;
        if (!_ctx.Grid.CanSummon(_ctx.Dispatcher.LocalSeat, unitId, target)) return;
        TransitionTo(new SummonPreviewState(_ctx, unitId, target));
    }

    public bool ReorderRoster(int fromIndex, int toIndex)
    {
        if (!CanAct) return false;
        return _ctx.Dispatcher.Submit(seat => new ReorderRosterCommand(seat, fromIndex, toIndex));
    }

    public bool RefreshHand()
    {
        if (!CanAct) return false;
        var seat = _ctx.Dispatcher.LocalSeat;
        if (!_ctx.Grid.CanRefresh(seat)) return false;
        if (_ctx.Manager.IsNetworked) return false;
        var seed = _ctx.Grid.RefreshNeedsSeed(seat) ? DeckRng.CreateLocalSeed() : null;
        return _ctx.Dispatcher.Submit(s => new RefreshHandCommand(s, seed, _ctx.Turns.ElapsedMs(s)));
    }

    public bool SubmitMulligan(IReadOnlyList<int> handIndices)
    {
        if (!_ctx.Dispatcher.Enabled) return false;
        var seat = _ctx.Dispatcher.LocalSeat;
        if (!_ctx.Grid.CanMulligan(seat)) return false;
        var count = handIndices != null ? handIndices.Count : 0;
        var indices = new int[count];
        for (var i = 0; i < count; i++) indices[i] = handIndices[i];
        var needsSeed = _ctx.Grid.MulliganNeedsSeed(seat, count);
        if (_ctx.Manager.IsNetworked && needsSeed) return false;
        var seed = needsSeed ? DeckRng.CreateLocalSeed() : null;
        return _ctx.Dispatcher.Submit(s => new MulliganCommand(s, indices, seed));
    }

    public void Confirm()
    {
        if (State is AbilityPreviewState ability) ability.Confirm();
        else if (State is SummonPreviewState summon) summon.Confirm();
    }

    public void ToggleEndTurnPreview()
    {
        if (State is EndTurnPreviewState)
        {
            ResetToIdle();
            return;
        }
        if (!CanAct) return;
        TransitionTo(new EndTurnPreviewState(_ctx));
    }

    public void EndTurn()
    {
        if (!CanAct) return;
        var ok = _ctx.Dispatcher.Submit(seat => new EndTurnCommand(seat, _ctx.Turns.ElapsedMs(seat)));
        if (ok && State is EndTurnPreviewState) ResetToIdle();
        Log($"EndTurnCommand ok={ok}");
    }

    public void Cancel() => State.OnCancel();

    public void DeselectAbility()
    {
        if (State is AbilityInputState ability) TransitionTo(new PositionSelectedState(_ctx, ability.Source));
    }

    private void UpdateActiveAbility()
    {
        var id = (State as AbilityInputState)?.AbilityId;
        if (ActiveAbilityId == id) return;
        ActiveAbilityId = id;
        OnActiveAbilityChanged?.Invoke(id);
    }

    private void UpdateActiveSummonUnit()
    {
        string id = null;
        if (State is SummonSelectedState selected) id = selected.UnitId;
        else if (State is SummonPreviewState preview) id = preview.UnitId;
        ActiveSummonUnitId = id;
    }

    private GridSource? _currentSelection;
    public GridSource? CurrentSelection => _currentSelection;
    public event System.Action<GridSource?> SelectionChanged;

    private void UpdateSelection()
    {
        GridSource? sel = State switch
        {
            PositionSelectedState s => s.Selected,
            AbilityInputState a => a.Source,
            _ => null
        };
        if (_currentSelection == sel) return;
        _currentSelection = sel;
        SelectionChanged?.Invoke(sel);
    }

    private bool _previewingAbilityRange;
    private string _previewingAbilityId;

    public string PreviewingAbilityId => _previewingAbilityRange ? _previewingAbilityId : null;
    public IReadOnlyCollection<string> DisplayedAbilityIds => _ctx?.Display?.DisplayedAbilityIds;
    public event System.Action AbilityRangePreviewChanged;

    public void BeginAbilityRangePreview(Ability ability, GridSource source)
    {
        if (_ctx?.Display == null || ability == null) return;
        var empty = System.Array.Empty<GridPosition>();
        var selectable = AbilityInputState.AreaOf(ability, source, empty);
        var valid = ability.IsCastable ? AbilityInputState.ValidPicks(ability, source, empty, selectable) : selectable;
        _previewingAbilityRange = true;
        _previewingAbilityId = ability.Id;
        _ctx.Display.ShowAbilityRangePreview(new TargetingSnapshot(source, ability, selectable, valid, empty));
        AbilityRangePreviewChanged?.Invoke();
    }

    public bool ToggleAbilityRangePreview(Ability ability, GridSource source)
    {
        if (ability == null) return false;
        if (_previewingAbilityRange && _previewingAbilityId == ability.Id)
        {
            EndAbilityRangePreview();
            return false;
        }
        if (!_previewingAbilityRange && State is AbilityInputState activeAbility && activeAbility.AbilityId == ability.Id)
        {
            TransitionTo(new PositionSelectedState(_ctx, activeAbility.Source));
            return false;
        }
        if (!_previewingAbilityRange && _ctx?.Display != null)
        {
            if (IsDisplayedAbility(ability.Id))
            {
                _ctx.Display.SetTriggeredAbilityHidden(ability.Id, true);
                State?.OnEnter();
                AbilityRangePreviewChanged?.Invoke();
                return false;
            }
            if (_ctx.Display.IsTriggeredAbilityHidden(ability.Id))
            {
                _ctx.Display.SetTriggeredAbilityHidden(ability.Id, false);
                State?.OnEnter();
                AbilityRangePreviewChanged?.Invoke();
                return true;
            }
        }
        if (State is PositionSelectedState && CanAct && source.Entity != null && _ctx.Grid.CanCast(source.Entity, ability, _ctx.Dispatcher.LocalSeat))
        {
            OnAbilityActivate(ability, source);
            return true;
        }
        BeginAbilityRangePreview(ability, source);
        return true;
    }

    private bool IsDisplayedAbility(string abilityId)
    {
        var displayed = _ctx?.Display?.DisplayedAbilityIds;
        if (displayed == null) return false;
        foreach (var id in displayed)
        {
            if (id == abilityId) return true;
        }
        return false;
    }

    public void EndAbilityRangePreview()
    {
        if (!_previewingAbilityRange) return;
        _previewingAbilityRange = false;
        _previewingAbilityId = null;
        State?.OnEnter();
        AbilityRangePreviewChanged?.Invoke();
    }

    public void ClearAbilityRangePreviewFlag()
    {
        if (!_previewingAbilityRange && _previewingAbilityId == null) return;
        _previewingAbilityRange = false;
        _previewingAbilityId = null;
        AbilityRangePreviewChanged?.Invoke();
    }

    public void RefreshSummonAbilityRangePreview(string unitId, GridPosition target, GridDirectionFacing facing)
    {
        if (!_previewingAbilityRange || string.IsNullOrEmpty(_previewingAbilityId)) return;
        if (_ctx?.Manager == null || _ctx.Display == null) return;
        var displayed = _ctx.Manager.DisplayedState ?? _ctx.Grid;
        if (displayed == null) return;

        Entity entity = displayed.GetEntity(target);
        GridSource source;
        if (entity != null && entity.Id == unitId)
        {
            source = new GridSource(displayed, target, entity);
        }
        else if (IdRegistry<EntityConfig>.TryGet(unitId, out var config))
        {
            entity = _ctx.Grid.Definition.CreateEntity(config, _ctx.Dispatcher.LocalSeat, facing);
            source = new GridSource(_ctx.Grid, target, entity);
        }
        else
        {
            return;
        }

        if (!entity.TryGetComponent<AbilityComponent>(out var abilities)) return;
        for (var i = 0; i < abilities.List.Count; i++)
        {
            if (abilities.List[i].Id == _previewingAbilityId)
            {
                BeginAbilityRangePreview(abilities.List[i], source);
                return;
            }
        }
    }

    public void ResetToIdle() => TransitionTo(new IdleState(_ctx));

    public void TransitionTo(PlayerInputState next)
    {
        if (ReferenceEquals(State, next)) return;
        var sameSummonPreview = State is SummonPreviewState prevSummon
            && next is SummonPreviewState nextSummon
            && prevSummon.UnitId == nextSummon.UnitId;
        var hadRangePreview = _previewingAbilityRange;
        if (!sameSummonPreview)
        {
            _previewingAbilityRange = false;
            _previewingAbilityId = null;
            _ctx?.Display?.ClearHiddenTriggeredAbilities();
        }
        InspectedRosterUnitId = null;
        InspectedRosterSeat = 0;
        Log($"State: {State?.GetType().Name} → {next.GetType().Name}");
        State?.OnExit();
        State = next;
        State.OnEnter();
        if (sameSummonPreview && _previewingAbilityRange && State is SummonPreviewState activeSummon)
        {
            RefreshSummonAbilityRangePreview(activeSummon.UnitId, activeSummon.Target, activeSummon.Facing);
        }
        UpdateActiveAbility();
        UpdateActiveSummonUnit();
        UpdateSelection();
        if (hadRangePreview && !sameSummonPreview) AbilityRangePreviewChanged?.Invoke();
        TargetingChanged?.Invoke();
    }

    public void LogState(string message) => Log(message);
}
