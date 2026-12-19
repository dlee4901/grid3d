using System.Collections.Generic;

public sealed class TurnExecutor
{
    private GridState _state;
    private readonly List<Command> _log = new();
    private readonly List<(int Turn, int ActivePlayer)> _commandTurns = new();
    private int _seedCount;

    public GridState State => _state;
    public IReadOnlyList<Command> Log => _log;
    public ulong StateHash { get; private set; }
    public bool CanUndo => _log.Count > _seedCount;

    private TurnExecutor(GridState state)
    {
        _state = state;
        StateHash = state.ComputeHash();
    }

    public static TurnExecutor ForDefinition(GridDefinition definition, int startingTimeMs = GridState.DefaultStartingTimeMs)
        => new TurnExecutor(new GridState(definition, startingTimeMs));

    public event System.Action<Command> CommandApplied;

    public void MarkSeedBoundary()
    {
        _seedCount = _log.Count;
    }

    public GridState Preview(Command command)
    {
        var state = new GridState(_state.Definition, _state.StartingTimeMs);
        foreach (var logged in _log) logged.ApplyTo(state);
        if (command.RequiresActiveTurn && !state.CanPlayerAct(command.IssuingPlayer)) return null;
        state.ClearMoves();
        return command.ApplyTo(state) ? state : null;
    }

    public bool Apply(Command command)
    {
        var current = _state.ComputeHash();
        if (current != StateHash)
        {
            GridLog.Error($"[TurnExecutor] state changed outside a command after #{_log.Count}");
            StateHash = current;
        }
        if (command.RequiresActiveTurn && !_state.CanPlayerAct(command.IssuingPlayer))
        {
            GridLog.Warning($"[TurnExecutor] off-turn command from player {command.IssuingPlayer} " +
                            $"(active={_state.ActivePlayer})");
            return false;
        }
        var turnBefore = (_state.Turn, _state.ActivePlayer);
        _state.ClearMoves();
        if (!command.ApplyTo(_state)) return false;

        _log.Add(command);
        _commandTurns.Add(turnBefore);
        StateHash = _state.ComputeHash();
        CommandApplied?.Invoke(command);
        return true;
    }

    public bool UndoTurn()
    {
        if (!CanUndo) return false;
        while (_log.Count > _seedCount && !_log[_log.Count - 1].RequiresActiveTurn)
        {
            _log.RemoveAt(_log.Count - 1);
            _commandTurns.RemoveAt(_commandTurns.Count - 1);
        }
        if (_log.Count > _seedCount)
        {
            var target = _commandTurns[_log.Count - 1];
            while (_log.Count > _seedCount
                && _commandTurns[_log.Count - 1] == target
                && _log[_log.Count - 1].RequiresActiveTurn)
            {
                _log.RemoveAt(_log.Count - 1);
                _commandTurns.RemoveAt(_commandTurns.Count - 1);
            }
        }
        var rebuilt = new GridState(_state.Definition, _state.StartingTimeMs);
        foreach (var logged in _log)
        {
            rebuilt.ClearMoves();
            logged.ApplyTo(rebuilt);
        }
        _state = rebuilt;
        StateHash = _state.ComputeHash();
        return true;
    }
}
