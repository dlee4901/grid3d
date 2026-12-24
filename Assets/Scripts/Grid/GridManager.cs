using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class GridManager : LoggableBehaviour
{
    private enum SeatMode { Hotseat, Fixed }

    [SerializeField] private GridRenderer _renderer;
    [SerializeField] private SeatMode _seatMode = SeatMode.Hotseat;
    [SerializeField] private int _fixedSeat = 1;
    [SerializeField] private bool _timersEnabled = true;
    [SerializeField] private bool _castingEnabled = true;
    [SerializeField] private bool _boardPreview;

    private Camera _mainCamera;
    private InputAction _selectAction;

    private TurnExecutor _executor;
    private CommandDispatcher _dispatcher;
    private GridState _preview;
    private Func<int, Command> _previewBuild;
    private string _pendingAuditMode;

    public GridState GridState => _executor.State;
    public GridState DisplayedState => _preview ?? GridState;
    public bool IsPreviewing => _preview != null;
    public Command PreviewCommand { get; private set; }
    public Command LastCommand { get; private set; }
    public bool AutoEndTurn { get; private set; } = false;
    public GridInput Input { get; private set; }
    public PlayerInputController Player { get; private set; }
    public TurnController Turns { get; private set; }
    public Camera MainCamera => _mainCamera;
    public GridRenderer Renderer => _renderer;
    public GridDirectionFacing PlacementFacing(int seat)
    {
        if (_renderer != null && _renderer.CameraRig != null)
        {
            return _renderer.CameraRig.ForwardFacing;
        }
        return GridState.Definition.FacingOf(seat);
    }
    public int LocalSeat => _seatMode == SeatMode.Hotseat
        ? (GridState.IsMulliganPhase ? GridState.NextMulliganPlayer : GridState.ActivePlayer)
        : _fixedSeat;
    public int ViewerSeat => LocalSeat;
    public int ViewerSide => GridState.Definition.SideOf(ViewerSeat);
    public bool IsNetworked => _seatMode == SeatMode.Fixed;
    public bool CanUndo => IsGameStarted && !IsNetworked && _executor != null && _executor.CanUndo;
    public string StopReason { get; private set; }
    public ulong StateHash => _executor != null ? _executor.StateHash : 0;
    public MatchCommandRecorder AuditRecorder { get; private set; }

    public bool BoardPreview
    {
        get => _boardPreview;
        set
        {
            _boardPreview = value;
            ApplyBoardPreview();
        }
    }

    public event Action StateChanged;
    public event Action DisplayChanged;
    public event Action GameStarted;
    public event Action Restarted;
    public event Action<Command> CommandApplied;
    public bool IsGameStarted { get; private set; }

    public bool Submit(Func<int, Command> build) => _dispatcher.Submit(build);

    public bool Preview(Func<int, Command> build)
    {
        Command command = null;
        var preview = _dispatcher.Preview(seat =>
        {
            command = build(seat);
            return command;
        });
        if (preview == null) return false;
        _preview = preview;
        _previewBuild = build;
        PreviewCommand = command;
        DisplayChanged?.Invoke();
        return true;
    }

    public void ToggleAutoEndTurn()
    {
        AutoEndTurn = !AutoEndTurn;
        if (_previewBuild != null && !Preview(_previewBuild)) ClearPreview();
    }

    public void ClearPreview()
    {
        if (_preview == null) return;
        _preview = null;
        PreviewCommand = null;
        _previewBuild = null;
        DisplayChanged?.Invoke();
    }

    public void StartAuditRecording(string mode)
    {
        _pendingAuditMode = mode;
        if (!IsGameStarted || _executor == null) return;
        AuditRecorder = new MatchCommandRecorder(
            GridState.Definition,
            mode,
            GridState.StartingTimeMs,
            _executor.Log,
            GridState,
            _executor.StateHash);
        _pendingAuditMode = null;
    }

    private void Awake()
    {
        GridLog.Info    = Debug.Log;
        GridLog.Warning = Debug.LogWarning;
        GridLog.Error   = Debug.LogError;

        Input = gameObject.AddComponent<GridInput>();
        Player = gameObject.AddComponent<PlayerInputController>();
        Turns = gameObject.AddComponent<TurnController>();
    }

    public void StartGame(GridDefinition definition, IReadOnlyList<Command> seedCommands, int fixedSeat = 0,
                          int startingTimeMs = GridState.DefaultStartingTimeMs)
    {
        if (IsGameStarted) return;
        if (fixedSeat > 0)
        {
            _seatMode = SeatMode.Fixed;
            _fixedSeat = fixedSeat;
        }

        _mainCamera = Camera.main;
        _selectAction = InputSystem.actions.FindAction("Player/Select");

        _executor = TurnExecutor.ForDefinition(definition, startingTimeMs);
        _dispatcher = new CommandDispatcher(_executor, () => LocalSeat) { Enabled = _castingEnabled };
        if (seedCommands != null) foreach (var command in seedCommands) _executor.Apply(command);
        ResolveLocalPendingDraws();
        _executor.MarkSeedBoundary();
        if (!string.IsNullOrEmpty(_pendingAuditMode))
        {
            AuditRecorder = new MatchCommandRecorder(
                definition,
                _pendingAuditMode,
                startingTimeMs,
                _executor.Log,
                GridState,
                _executor.StateHash);
            _pendingAuditMode = null;
        }

        _lastActivePlayer = GridState.ActivePlayer;
        _lastTurn = GridState.Turn;
        _lastCanAct = GridState.CanPlayerAct(LocalSeat);
        _executor.CommandApplied += OnCommandApplied;

        _renderer.Build();
        Input.Init(_renderer.Grid, _mainCamera, GridState, _selectAction, _renderer.GroundLevel);
        Player.Init(this, Input, _dispatcher, _renderer.Highlights, GridState);
        Turns.Init(this, _timersEnabled);

        IsGameStarted = true;
        ApplyBoardPreview();
        GameStarted?.Invoke();
    }

    public void Restart(IReadOnlyList<Command> seedCommands) => Restart(GridState.Definition, seedCommands);

    public void Restart(GridDefinition definition, IReadOnlyList<Command> seedCommands)
    {
        var mapChanged = definition != GridState.Definition;
        var startingTimeMs = GridState.StartingTimeMs;
        _executor.CommandApplied -= OnCommandApplied;
        _preview = null;
        PreviewCommand = null;
        _previewBuild = null;
        LastCommand = null;
        _executor = TurnExecutor.ForDefinition(definition, startingTimeMs);
        _dispatcher = new CommandDispatcher(_executor, () => LocalSeat) { Enabled = _castingEnabled };
        if (seedCommands != null) foreach (var command in seedCommands) _executor.Apply(command);
        ResolveLocalPendingDraws();
        _executor.MarkSeedBoundary();
        _lastActivePlayer = GridState.ActivePlayer;
        _lastTurn = GridState.Turn;
        _lastCanAct = GridState.CanPlayerAct(LocalSeat);
        _executor.CommandApplied += OnCommandApplied;
        if (mapChanged) _renderer.Rebuild();

        Input.SetState(GridState);
        Player.Rebind(_dispatcher, GridState);
        Restarted?.Invoke();
        StateChanged?.Invoke();
        DisplayChanged?.Invoke();
    }

    public bool Undo()
    {
        if (!CanUndo) return false;
        if (!_executor.UndoTurn()) return false;
        AuditRecorder?.RecordUndo(GridState, _executor.StateHash);
        _preview = null;
        PreviewCommand = null;
        _previewBuild = null;
        LastCommand = null;
        _lastActivePlayer = GridState.ActivePlayer;
        _lastTurn = GridState.Turn;
        _lastCanAct = GridState.CanPlayerAct(LocalSeat);
        Input.SetState(GridState);
        Player.Rebind(_dispatcher, GridState);
        Restarted?.Invoke();
        StateChanged?.Invoke();
        DisplayChanged?.Invoke();
        return true;
    }

    private void ApplyBoardPreview()
    {
        if (!IsGameStarted) return;
        Input.PressesEnabled = !_boardPreview;
        Player.SetDisplayEnabled(!_boardPreview);
        _renderer.Entities.PreviewMode = _boardPreview;
        _renderer.RefreshUnitEdges();
    }

    public void AttachSession(LockstepSession session)
    {
        session.Failed += OnSessionFailed;
        session.Attach(_executor);
    }

    private void OnSessionFailed(string reason)
    {
        StopReason = reason;
        AuditRecorder?.RecordStopped(reason, _executor?.State, StateHash);
        _dispatcher.Enabled = false;
        StateChanged?.Invoke();
        DisplayChanged?.Invoke();
    }

    private int _lastActivePlayer;
    private int _lastTurn;
    private bool _lastCanAct;

    private void OnCommandApplied(Command command)
    {
        AuditRecorder?.RecordCommand(command, GridState, _executor.StateHash);
        LastCommand = command;
        _preview = null;
        PreviewCommand = null;
        _previewBuild = null;
        var turnChanged = GridState.Turn != _lastTurn || GridState.ActivePlayer != _lastActivePlayer;
        var canAct = GridState.CanPlayerAct(LocalSeat);
        var canActChanged = canAct != _lastCanAct;
        _lastTurn = GridState.Turn;
        _lastActivePlayer = GridState.ActivePlayer;
        _lastCanAct = canAct;
        if (turnChanged || canActChanged || HasStaleSelection() || Player.State is IdleState)
        {
            Player.ResetToIdle();
        }
        else if (Player.State is PositionSelectedState)
        {
            Player.State.OnEnter();
        }
        StateChanged?.Invoke();
        DisplayChanged?.Invoke();
        CommandApplied?.Invoke(command);
        ResolveLocalPendingDraws();
    }

    private void ResolveLocalPendingDraws()
    {
        if (IsNetworked || _executor == null) return;
        while (GridState.NextPendingDraw is { } pending)
        {
            if (!_executor.Apply(new DrawUnitsCommand(pending.Player, pending.Count, DeckRng.CreateLocalSeed()))) break;
        }
    }

    private bool HasStaleSelection()
    {
        if (Player.CurrentSelection is not { Entity: { } entity } selection) return false;
        return GridState.GetEntity(selection.Position) != entity;
    }
}
