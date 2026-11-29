using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameView : StateView
{
    [SerializeField] private EntityRenderer _entityRenderer;
    [SerializeField] private CameraRig _cameraRig;
    [SerializeField] private InteractableUI _toggleHealth;
    [SerializeField] private InteractableUI _toggleDanger;
    [SerializeField] private InteractableUI _toggleTurnEnd;
    [SerializeField] private InteractableUI _togglePerspective;
    [SerializeField] private Image _healthBorder;
    [SerializeField] private Image _dangerBorder;
    [SerializeField] private Image _turnEndBorder;
    [SerializeField] private Image _perspectiveBorder;
    [SerializeField] private InteractableUI _cameraCenter;
    [SerializeField] private InteractableUI _cameraRotate;
    [SerializeField] private InteractableUI _endTurn;
    [SerializeField] private InteractableUI _endTurnPreview;
    [SerializeField] private TMP_Text _endTurnText;
    [SerializeField] private TooltipStack _tooltips;
    [SerializeField] private PlayerTimerView[] _playerTimerViews;
    [SerializeField] private UIPalette _uiPalette;
    [SerializeField] private InteractableUI _back;
    [SerializeField] private string _backScene = "MainMenuScene";

    public static string ReturnScene { get; set; }

    private int _shownActivePlayer;
    private bool _showDanger;

    protected override void Start()
    {
        base.Start();
        if (_endTurn != null) _endTurn.OnClickCompleted += OnEndTurnClicked;
        if (_endTurnPreview != null) _endTurnPreview.OnClickCompleted += _gridManager.Player.ToggleEndTurnPreview;
        _gridManager.Player.TargetingChanged += RenderShown;
        if (_toggleHealth != null) _toggleHealth.OnClickCompleted += ToggleHealth;
        if (_toggleDanger != null) _toggleDanger.OnClickCompleted += ToggleDanger;
        if (_toggleTurnEnd != null) _toggleTurnEnd.OnClickCompleted += ToggleTurnEnd;
        if (_togglePerspective != null) _togglePerspective.OnClickCompleted += TogglePerspective;
        _gridManager.StateChanged += RefreshDanger;
        if (_cameraCenter != null) _cameraCenter.OnClickCompleted += _cameraRig.ResetView;
        if (_cameraRotate != null) _cameraRotate.OnClickCompleted += _cameraRig.Rotate;
        if (_back != null) _back.OnClickCompleted += GoBack;
        ShowToggles();
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (_endTurn != null) _endTurn.OnClickCompleted -= OnEndTurnClicked;
        if (_endTurnPreview != null && _gridManager != null && _gridManager.Player != null)
            _endTurnPreview.OnClickCompleted -= _gridManager.Player.ToggleEndTurnPreview;
        if (_gridManager != null && _gridManager.Player != null) _gridManager.Player.TargetingChanged -= RenderShown;
        if (_toggleHealth != null) _toggleHealth.OnClickCompleted -= ToggleHealth;
        if (_toggleDanger != null) _toggleDanger.OnClickCompleted -= ToggleDanger;
        if (_toggleTurnEnd != null) _toggleTurnEnd.OnClickCompleted -= ToggleTurnEnd;
        if (_togglePerspective != null) _togglePerspective.OnClickCompleted -= TogglePerspective;
        if (_gridManager != null) _gridManager.StateChanged -= RefreshDanger;
        if (_cameraCenter != null && _cameraRig != null) _cameraCenter.OnClickCompleted -= _cameraRig.ResetView;
        if (_cameraRotate != null && _cameraRig != null) _cameraRotate.OnClickCompleted -= _cameraRig.Rotate;
        if (_back != null) _back.OnClickCompleted -= GoBack;
    }

    protected override void Render(GridState shown)
    {
        if (!_gridManager.IsGameStarted) return;
        var state = shown;
        var real = _gridManager.GridState;
        var turns = _gridManager.Turns;
        var players = state.Definition.PlayerCount;

        _shownActivePlayer = real.ActivePlayer;

        for (var i = 0; i < _playerTimerViews.Length; i++) _playerTimerViews[i].gameObject.SetActive(i < players);
        for (var p = 1; p <= players; p++)
        {
            var isActive = p == real.ActivePlayer;
            var view = ViewFor(p);
            if (view == null) continue;
            view.SetLabel("Player " + p);
            view.SetTeamColor(_uiPalette.TeamColorForSide(state.Definition.SideOf(p), _gridManager.ViewerSide));
            view.SetTimeMs(turns.RemainingMs(p));
            view.SetCaptureHold(state.GetCaptureHold(p), state.Definition.CaptureTurns);
            view.SetActiveVisual(isActive && turns.TimersEnabled);
        }

        if (_endTurnText != null) _endTurnText.text = EndTurnLabel(real);
        if (_endTurn != null)
        {
            _endTurn.enabled = _gridManager.Player.State is AbilityPreviewState or EndTurnPreviewState
                               || !_gridManager.IsPreviewing;
            _endTurn.gameObject.SetActive(real.IsGameOver || _gridManager.StopReason != null
                                          || real.ActivePlayer == _gridManager.LocalSeat);
        }
        if (_endTurnPreview != null)
        {
            _endTurnPreview.gameObject.SetActive(!real.IsGameOver && _gridManager.StopReason == null
                                                 && real.ActivePlayer == _gridManager.LocalSeat);
            _endTurnPreview.GetComponentInChildren<ButtonFrame>().SetOn(_gridManager.Player.State is EndTurnPreviewState);
        }
    }

    private void Update()
    {
        if (!_gridManager.IsGameStarted) return;
        var view = ViewFor(_shownActivePlayer);
        if (view != null) view.SetTimeMs(_gridManager.Turns.RemainingMs(_shownActivePlayer));
        if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame
            && _endTurn != null && _endTurn.isActiveAndEnabled) OnEndTurnClicked();
    }

    private void GoBack()
    {
        var scene = ReturnScene ?? _backScene;
        ReturnScene = null;
        SceneManager.LoadScene(scene);
    }

    private string EndTurnLabel(GridState state)
    {
        if (_gridManager.Player.State is AbilityPreviewState or EndTurnPreviewState)
            return _gridManager.Player.CanConfirm ? "CONFIRM" : "PREVIEW";
        if (_gridManager.IsPreviewing) return "PREVIEW";
        if (state.Outcome == GameOutcome.Draw) return "DRAW";
        if (state.Outcome == GameOutcome.Victory)
        {
            if (_gridManager.IsNetworked) return state.IsWinner(_gridManager.LocalSeat) ? "YOU\nWIN" : "YOU\nLOSE";
            var winner = state.Definition.Format.HasTeammates() ? "TEAM" : "PLAYER";
            return $"{winner} {state.Winner}\nWINS";
        }
        if (_gridManager.StopReason != null) return "MATCH\nSTOPPED";
        return "END TURN";
    }

    private void OnEndTurnClicked()
    {
        var player = _gridManager.Player;
        if (player.CanConfirm) player.Confirm();
        else if (player.State is AbilityPreviewState) player.Cancel();
        else player.EndTurn();
    }

    private PlayerTimerView ViewFor(int seat)
        => _playerTimerViews != null && seat >= 1 && seat <= _playerTimerViews.Length
            ? _playerTimerViews[seat - 1]
            : null;

    private void ToggleDanger()
    {
        _showDanger = !_showDanger;
        RefreshDanger();
        ShowToggles();
    }

    private void RefreshDanger()
    {
        if (!_gridManager.IsGameStarted) return;
        _gridManager.Renderer.Highlights.SetDanger(_showDanger ? ThreatMap.For(_gridManager.GridState, _gridManager.LocalSeat) : null);
    }

    private void ToggleTurnEnd()
    {
        _gridManager.ToggleAutoEndTurn();
        ShowToggles();
    }

    private void TogglePerspective()
    {
        _cameraRig.ToggleTopDown();
        ShowToggles();
    }

    private void ToggleHealth()
    {
        _entityRenderer.ShowHealthCounters = !_entityRenderer.ShowHealthCounters;
        ShowToggles();
    }

    private void ShowToggles()
    {
        Tint(_healthBorder, _entityRenderer.ShowHealthCounters);
        Tint(_dangerBorder, _showDanger);
        Tint(_turnEndBorder, _gridManager.AutoEndTurn);
        Tint(_perspectiveBorder, !_cameraRig.TopDown);
    }

    private void Tint(Image border, bool on)
    {
        if (border == null) return;
        border.GetComponentInParent<ButtonFrame>().SetOn(on);
    }
}
