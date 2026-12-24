using System;
using UnityEngine;

public class TurnController : LoggableBehaviour
{
    public const int DefaultMulliganTimeMs = 30000;

    private GridManager _gridManager;
    private bool _timersEnabled;
    private readonly PlayerTimers _timers = new();
    private float _mulliganRemainingMs;
    private int _mulliganTimerSeat;
    private bool _mulliganTimeoutSubmitted;

    private GridState State => _gridManager.GridState;

    public bool TimersEnabled => _timersEnabled;
    public bool IsLocalTurn => !State.IsGameOver && !State.IsMulliganPhase && State.ActivePlayer == _gridManager.LocalSeat;
    public bool IsMulliganTimerActive => _timersEnabled && _gridManager != null && _gridManager.IsGameStarted && State.IsMulliganPhase;
    public int MulliganRemainingMs => Mathf.Max(0, Mathf.CeilToInt(_mulliganRemainingMs));
    public int RemainingMs(int player) => _timers.RemainingMs(player);
    public int ActiveRemainingMs => State != null ? _timers.RemainingMs(State.ActivePlayer) : 0;
    public int ElapsedMs(int seat) => _timers.ElapsedMs(seat);

    public void Init(GridManager gridManager, bool timersEnabled)
    {
        _gridManager = gridManager;
        _timersEnabled = timersEnabled;
        _timers.Init(State.Definition.PlayerCount);
        _timers.SeatExpired += OnTimerExpired;
        _gridManager.StateChanged += OnStateChanged;
        OnStateChanged();
    }

    private void OnStateChanged()
    {
        var inMulligan = State.IsMulliganPhase;
        for (var p = 1; p <= State.Definition.PlayerCount; p++)
        {
            _timers.SetTimeMs(p, State.GetTimeMs(p));
            _timers.SetRunning(p, _timersEnabled && !inMulligan && p == State.ActivePlayer && !State.IsGameOver);
        }

        if (inMulligan)
        {
            var seat = _gridManager.LocalSeat;
            if (_mulliganTimerSeat != seat)
            {
                _mulliganTimerSeat = seat;
                _mulliganRemainingMs = DefaultMulliganTimeMs;
                _mulliganTimeoutSubmitted = false;
            }
        }
        else
        {
            _mulliganTimerSeat = 0;
            _mulliganRemainingMs = 0f;
            _mulliganTimeoutSubmitted = false;
        }
    }

    private void Update()
    {
        if (_gridManager == null || !_gridManager.IsGameStarted) return;
        if (State.IsMulliganPhase)
        {
            if (!_timersEnabled) return;
            _mulliganRemainingMs = Mathf.Max(0f, _mulliganRemainingMs - Time.deltaTime * 1000f);
            if (_mulliganRemainingMs <= 0f && !_mulliganTimeoutSubmitted && State.CanMulligan(_gridManager.LocalSeat))
            {
                _mulliganTimeoutSubmitted = true;
                _gridManager.Player.SubmitMulligan(Array.Empty<int>());
            }
            return;
        }
        _timers.Tick(Time.deltaTime);
    }

    private void OnTimerExpired(int player)
    {
        if (player == State.ActivePlayer && IsLocalTurn)
        {
            _gridManager.Submit(seat => new EndTurnCommand(seat, State.GetTimeMs(seat)));
        }
    }

    private void OnDestroy()
    {
        _timers.SeatExpired -= OnTimerExpired;
        if (_gridManager != null) _gridManager.StateChanged -= OnStateChanged;
    }
}
