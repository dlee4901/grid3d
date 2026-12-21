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
    public bool CanConfirm => State is AbilityPreviewState { Castable: true } or SummonPreviewState { Summonable: true } or EndTurnPreviewState { Confirmable: true };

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
        else if (State is EndTurnPreviewState endTurn) endTurn.Confirm();
    }

    public void ToggleEndTurnPreview()
    {
        if (_ctx.Grid.Definition.RosterMode && !_ctx.Grid.Definition.CardManaMode) return;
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
        if (_ctx.Grid.Definition.RosterMode && !_ctx.Grid.Definition.CardManaMode) return;
        if (!CanAct) return;
        var ok = _ctx.Dispatcher.Submit(seat => new EndTurnCommand(seat, _ctx.Turns.ElapsedMs(seat)));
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

    public void BeginAbilityRangePreview(Ability ability, GridSource source)
    {
        if (_ctx?.Display == null || ability == null) return;
        var empty = System.Array.Empty<GridPosition>();
        var selectable = AbilityInputState.AreaOf(ability, source, empty);
        var valid = ability.IsCastable ? AbilityInputState.ValidPicks(ability, source, empty, selectable) : selectable;
        _previewingAbilityRange = true;
        _ctx.Display.Show(new TargetingSnapshot(source, ability, selectable, valid, empty));
    }

    public void EndAbilityRangePreview()
    {
        if (!_previewingAbilityRange) return;
        _previewingAbilityRange = false;
        State?.OnEnter();
    }

    public void ResetToIdle() => TransitionTo(new IdleState(_ctx));

    public void TransitionTo(PlayerInputState next)
    {
        if (ReferenceEquals(State, next)) return;
        _previewingAbilityRange = false;
        InspectedRosterUnitId = null;
        InspectedRosterSeat = 0;
        Log($"State: {State?.GetType().Name} → {next.GetType().Name}");
        State?.OnExit();
        State = next;
        State.OnEnter();
        UpdateActiveAbility();
        UpdateActiveSummonUnit();
        UpdateSelection();
        TargetingChanged?.Invoke();
    }

    public void LogState(string message) => Log(message);
}
