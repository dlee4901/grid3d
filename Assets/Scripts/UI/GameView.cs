using System.Collections.Generic;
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
    [SerializeField] private string[] _playerNames;
    [SerializeField] private UIPalette _uiPalette;
    [SerializeField] private InteractableUI _undo;
    [SerializeField] private InteractableUI _back;
    [SerializeField] private string _backScene = SceneNames.MainMenu;

    public static string ReturnScene { get; set; }
    public bool ShowTurnEndTelegraphs => _showTurnEndTelegraphs;

    public void SetPlayerName(int seat, string name)
    {
        if (seat < 1) return;
        if (_playerNames == null || _playerNames.Length < seat)
        {
            System.Array.Resize(ref _playerNames, seat);
        }
        _playerNames[seat - 1] = name;
        RenderShown();
    }

    private string PlayerLabel(int seat)
    {
        if (_playerNames != null && seat >= 1 && seat <= _playerNames.Length && !string.IsNullOrEmpty(_playerNames[seat - 1]))
        {
            return _playerNames[seat - 1];
        }
        return "Player " + seat;
    }

    private int _shownActivePlayer;
    private bool _showDanger;
    private bool _showTurnEndTelegraphs;
    private bool _cardHudApplied;

    protected override void Start()
    {
        base.Start();
        if (_endTurn != null) _endTurn.OnClickCompleted += OnEndTurnClicked;
        if (_endTurnPreview != null) _endTurnPreview.OnClickCompleted += _gridManager.Player.ToggleEndTurnPreview;
        _gridManager.Player.TargetingChanged += RenderShown;
        _gridManager.Player.SelectionChanged += OnSelectionChanged;
        if (_toggleHealth != null) _toggleHealth.OnClickCompleted += ToggleHealth;
        if (_toggleDanger != null) _toggleDanger.OnClickCompleted += ToggleDanger;
        if (_toggleTurnEnd != null) _toggleTurnEnd.OnClickCompleted += ToggleTurnEnd;
        if (_togglePerspective != null) _togglePerspective.OnClickCompleted += TogglePerspective;
        _gridManager.StateChanged += RefreshDanger;
        if (_cameraCenter != null) _cameraCenter.OnClickCompleted += _cameraRig.ResetView;
        if (_cameraRotate != null) _cameraRotate.OnClickCompleted += _cameraRig.Rotate;
        if (_undo != null) _undo.OnClickCompleted += OnUndoClicked;
        if (_back != null) _back.OnClickCompleted += GoBack;
        ShowToggles();
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (_endTurn != null) _endTurn.OnClickCompleted -= OnEndTurnClicked;
        if (_endTurnPreview != null && _gridManager != null && _gridManager.Player != null)
            _endTurnPreview.OnClickCompleted -= _gridManager.Player.ToggleEndTurnPreview;
        if (_gridManager != null && _gridManager.Player != null)
        {
            _gridManager.Player.TargetingChanged -= RenderShown;
            _gridManager.Player.SelectionChanged -= OnSelectionChanged;
        }
        if (_toggleHealth != null) _toggleHealth.OnClickCompleted -= ToggleHealth;
        if (_toggleDanger != null) _toggleDanger.OnClickCompleted -= ToggleDanger;
        if (_toggleTurnEnd != null) _toggleTurnEnd.OnClickCompleted -= ToggleTurnEnd;
        if (_togglePerspective != null) _togglePerspective.OnClickCompleted -= TogglePerspective;
        if (_gridManager != null) _gridManager.StateChanged -= RefreshDanger;
        if (_cameraCenter != null && _cameraRig != null) _cameraCenter.OnClickCompleted -= _cameraRig.ResetView;
        if (_cameraRotate != null && _cameraRig != null) _cameraRotate.OnClickCompleted -= _cameraRig.Rotate;
        if (_undo != null) _undo.OnClickCompleted -= OnUndoClicked;
        if (_back != null) _back.OnClickCompleted -= GoBack;
    }

    protected override void Render(GridState shown)
    {
        if (!_gridManager.IsGameStarted) return;
        var state = shown;
        var real = _gridManager.GridState;
        if (real.Definition.CardManaMode && !_cardHudApplied)
        {
            ApplyCardManaHudLayout();
        }
        var turns = _gridManager.Turns;
        var players = state.Definition.PlayerCount;

        _shownActivePlayer = real.ActivePlayer;

        for (var i = 0; i < _playerTimerViews.Length; i++) _playerTimerViews[i].gameObject.SetActive(i < players);
        for (var p = 1; p <= players; p++)
        {
            var isActive = p == real.ActivePlayer;
            var view = ViewFor(p);
            if (view == null) continue;
            view.SetLabel(PlayerLabel(p));
            view.SetTeamColor(_uiPalette.TeamColorForSide(state.Definition.SideOf(p), _gridManager.ViewerSide));
            view.SetTimeMs(turns.RemainingMs(p));
            var captureTarget = !state.Definition.CardManaMode && state.Definition.HasCaptureTiles ? state.Definition.CaptureWinPoints : 0;
            view.SetCaptureHold(state.GetCapturePoints(p), captureTarget);
            view.HideActionPoints();
            if (state.Definition.CardManaMode)
            {
                view.SetMana(state.GetCurrentMana(p), state.GetMaxMana(p), state.Definition.MaxManaCap);
            }
            view.SetActiveVisual(isActive && turns.TimersEnabled && !real.IsMulliganPhase);
        }

        var isConfirmPreview = _gridManager.Player.State is AbilityPreviewState or SummonPreviewState or EndTurnPreviewState;
        var canManuallyEndTurn = !real.Definition.RosterMode || real.Definition.CardManaMode;
        if (_endTurnText != null) _endTurnText.text = EndTurnLabel(real);
        if (_endTurn != null)
        {
            var showButton = real.IsGameOver || _gridManager.StopReason != null
                             || (real.ActivePlayer == _gridManager.LocalSeat && !real.IsMulliganPhase && (canManuallyEndTurn || isConfirmPreview));
            var canClick = showButton && (isConfirmPreview || !_gridManager.IsPreviewing);
            if (real.Definition.CardManaMode)
            {
                _endTurn.gameObject.SetActive(true);
                _endTurn.enabled = canClick;
                SetButtonDim(_endTurn, canClick);
            }
            else
            {
                _endTurn.enabled = isConfirmPreview || !_gridManager.IsPreviewing;
                _endTurn.gameObject.SetActive(showButton);
            }
        }
        if (_endTurnPreview != null)
        {
            var showEndTurnPreview = canManuallyEndTurn && !real.IsMulliganPhase && !real.IsGameOver && _gridManager.StopReason == null
                                     && real.ActivePlayer == _gridManager.LocalSeat;
            if (real.Definition.CardManaMode)
            {
                _endTurnPreview.gameObject.SetActive(true);
                _endTurnPreview.enabled = showEndTurnPreview;
                SetButtonDim(_endTurnPreview, showEndTurnPreview);
            }
            else
            {
                _endTurnPreview.gameObject.SetActive(showEndTurnPreview);
            }
            var endTurnFrame = _endTurnPreview.GetComponentInChildren<ButtonFrame>(true);
            if (endTurnFrame != null) endTurnFrame.SetOn(_gridManager.Player.State is EndTurnPreviewState);
        }
        if (_undo != null)
        {
            _undo.gameObject.SetActive(!_gridManager.IsNetworked);
            _undo.enabled = _gridManager.CanUndo;
        }
        RefreshDanger();
        ShowToggles();
    }

    private void ApplyCardManaHudLayout()
    {
        _cardHudApplied = true;
        if (_cameraRig != null)
        {
            _cameraRig.SetBottomInsetFraction(0.22f);
        }

        var controlsPanel = FindAncestorByName(_toggleHealth != null ? _toggleHealth.transform : null, "ControlsPanel");
        if (controlsPanel != null)
        {
            controlsPanel.anchorMin = new Vector2(1f, 1f);
            controlsPanel.anchorMax = new Vector2(1f, 1f);
            controlsPanel.pivot = new Vector2(1f, 1f);
            controlsPanel.anchoredPosition = new Vector2(-16f, -16f);

            var testButtons = controlsPanel.Find("TestButtons") as RectTransform;
            if (testButtons != null)
            {
                testButtons.anchorMin = new Vector2(1f, 0f);
                testButtons.anchorMax = new Vector2(1f, 0f);
                testButtons.pivot = new Vector2(1f, 1f);
                testButtons.anchoredPosition = new Vector2(-12f, -8f);
            }
        }

        var gamePanel = FindAncestorByName(_endTurn != null ? _endTurn.transform : null, "GamePanel");
        if (gamePanel == null) return;

        gamePanel.gameObject.SetActive(true);
        gamePanel.anchorMin = new Vector2(1f, 0.5f);
        gamePanel.anchorMax = new Vector2(1f, 0.5f);
        gamePanel.pivot = new Vector2(1f, 0.5f);
        gamePanel.anchoredPosition = new Vector2(-16f, 36f);
        gamePanel.sizeDelta = new Vector2(312f, 288f);

        var container = gamePanel.Find("Container") as RectTransform;
        if (container == null) return;

        var oldP1 = container.Find("Player1Row");
        if (oldP1 != null) oldP1.gameObject.SetActive(false);
        var oldP2 = container.Find("Player2Row");
        if (oldP2 != null) oldP2.gameObject.SetActive(false);

        var centerRow = container.Find("CenterRow") as RectTransform;
        if (centerRow != null)
        {
            centerRow.SetParent(container, false);
            centerRow.anchorMin = new Vector2(0.5f, 0.5f);
            centerRow.anchorMax = new Vector2(0.5f, 0.5f);
            centerRow.pivot = new Vector2(0.5f, 0.5f);
            centerRow.anchoredPosition = Vector2.zero;
            centerRow.sizeDelta = new Vector2(280f, 56f);

            var rowLayout = centerRow.GetComponent<HorizontalLayoutGroup>();
            if (rowLayout != null)
            {
                rowLayout.spacing = 10f;
                rowLayout.childAlignment = TextAnchor.MiddleCenter;
                rowLayout.childControlWidth = false;
                rowLayout.childControlHeight = false;
                rowLayout.childForceExpandWidth = false;
                rowLayout.childForceExpandHeight = false;
            }
        }

        if (_endTurnPreview != null)
        {
            var previewRect = (RectTransform)_endTurnPreview.transform;
            if (centerRow != null) previewRect.SetParent(centerRow, false);
            previewRect.sizeDelta = new Vector2(56f, 56f);
            previewRect.SetAsFirstSibling();
        }

        if (_endTurn != null)
        {
            var endTurnRect = (RectTransform)_endTurn.transform;
            if (centerRow != null) endTurnRect.SetParent(centerRow, false);
            endTurnRect.sizeDelta = new Vector2(214f, 56f);
            endTurnRect.SetAsLastSibling();
        }

        if (_endTurnText != null)
        {
            _endTurnText.fontSize = 24f;
            _endTurnText.enableAutoSizing = true;
            _endTurnText.fontSizeMin = 15f;
            _endTurnText.fontSizeMax = 24f;
        }

        if (_playerTimerViews != null && _playerTimerViews.Length > 1 && _playerTimerViews[1] != null)
        {
            var p2Rect = (RectTransform)_playerTimerViews[1].transform;
            p2Rect.SetParent(container, false);
            p2Rect.anchorMin = new Vector2(0.5f, 1f);
            p2Rect.anchorMax = new Vector2(0.5f, 1f);
            p2Rect.pivot = new Vector2(0.5f, 1f);
            p2Rect.anchoredPosition = Vector2.zero;
            p2Rect.sizeDelta = new Vector2(280f, 88f);
            _playerTimerViews[1].ConfigureCardModeLayout(true);
        }

        if (_playerTimerViews != null && _playerTimerViews.Length > 0 && _playerTimerViews[0] != null)
        {
            var p1Rect = (RectTransform)_playerTimerViews[0].transform;
            p1Rect.SetParent(container, false);
            p1Rect.anchorMin = new Vector2(0.5f, 0f);
            p1Rect.anchorMax = new Vector2(0.5f, 0f);
            p1Rect.pivot = new Vector2(0.5f, 0f);
            p1Rect.anchoredPosition = Vector2.zero;
            p1Rect.sizeDelta = new Vector2(280f, 88f);
            _playerTimerViews[0].ConfigureCardModeLayout(false);
        }
    }

    private static void SetButtonDim(InteractableUI button, bool interactable)
    {
        var group = button.GetComponent<CanvasGroup>();
        if (group == null) group = button.gameObject.AddComponent<CanvasGroup>();
        group.alpha = interactable ? 1f : 0.45f;
    }

    private static RectTransform FindAncestorByName(Transform start, string targetName)
    {
        var current = start;
        while (current != null)
        {
            if (current.name == targetName) return current as RectTransform;
            current = current.parent;
        }
        return null;
    }

    private void Update()
    {
        if (!_gridManager.IsGameStarted) return;
        var view = ViewFor(_shownActivePlayer);
        if (view != null) view.SetTimeMs(_gridManager.Turns.RemainingMs(_shownActivePlayer));
        if (Keyboard.current != null)
        {
            if (Keyboard.current.spaceKey.wasPressedThisFrame && _endTurn != null && _endTurn.isActiveAndEnabled)
            {
                OnEndTurnClicked();
            }
            var undoModifier = Keyboard.current.leftCommandKey.isPressed || Keyboard.current.rightCommandKey.isPressed
                               || Keyboard.current.leftCtrlKey.isPressed || Keyboard.current.rightCtrlKey.isPressed;
            if (undoModifier && Keyboard.current.zKey.wasPressedThisFrame)
            {
                OnUndoClicked();
            }
        }
    }

    private void OnUndoClicked()
    {
        _gridManager.Undo();
    }

    private void GoBack()
    {
        var scene = ReturnScene ?? _backScene;
        ReturnScene = null;
        SceneManager.LoadScene(scene);
    }

    private string EndTurnLabel(GridState state)
    {
        if (_gridManager.Player.State is AbilityPreviewState or SummonPreviewState or EndTurnPreviewState)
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
        else if (player.State is AbilityPreviewState or SummonPreviewState) player.Cancel();
        else if (!_gridManager.GridState.Definition.RosterMode || _gridManager.GridState.Definition.CardManaMode) player.EndTurn();
    }

    private PlayerTimerView ViewFor(int seat)
    {
        if (_playerTimerViews == null || seat < 1 || seat > _playerTimerViews.Length) return null;
        if (_gridManager != null && _gridManager.IsGameStarted && _gridManager.GridState.Definition.CardManaMode && _playerTimerViews.Length >= 2)
        {
            return seat == _gridManager.ViewerSeat ? _playerTimerViews[0] : _playerTimerViews[1];
        }
        return _playerTimerViews[seat - 1];
    }

    private void ToggleDanger()
    {
        _showDanger = !_showDanger;
        RefreshDanger();
        ShowToggles();
    }

    private void OnSelectionChanged(GridSource? source) => RefreshDanger();

    private void RefreshDanger()
    {
        if (!_gridManager.IsGameStarted) return;
        var state = _gridManager.DisplayedState;
        var telegraphState = _gridManager.Player.State is SummonPreviewState ? _gridManager.GridState : state;
        var overlay = new HashSet<GridPosition>();
        if (_showDanger)
        {
            foreach (var pos in ThreatMap.For(state, _gridManager.LocalSeat, _showTurnEndTelegraphs)) overlay.Add(pos);
        }
        foreach (var pos in telegraphState.GetTelegraphedPositions(_showTurnEndTelegraphs)) overlay.Add(pos);

        HashSet<GridPosition> focused = null;
        if (_gridManager.Player.CurrentSelection is { Entity: { } selected })
        {
            focused = new HashSet<GridPosition>();
            if (_showDanger)
            {
                var selectedInState = FindEntity(state, selected);
                if (selectedInState != null
                    && selectedInState.TryGetComponent<ControlComponent>(out var control)
                    && control.PlayerController != 0
                    && control.Side != state.Definition.SideOf(_gridManager.LocalSeat))
                {
                    foreach (var pos in ThreatMap.ForUnit(state, selectedInState, _showTurnEndTelegraphs)) focused.Add(pos);
                }
            }
            var selectedInTelegraph = FindEntity(telegraphState, selected);
            if (selectedInTelegraph != null)
            {
                foreach (var pos in telegraphState.GetTelegraphedPositionsFor(selectedInTelegraph, _showTurnEndTelegraphs))
                {
                    focused.Add(pos);
                }
            }
        }

        _gridManager.Renderer.Highlights.SetDanger(
            overlay.Count > 0 ? overlay : null,
            focused is { Count: > 0 } ? focused : null);
    }

    private static Entity FindEntity(GridState state, Entity target)
    {
        if (state == null || target == null) return null;
        foreach (var entity in state.ResolutionOrder.Entities)
        {
            if (entity.Uid == target.Uid) return entity;
        }
        return null;
    }

    private void ToggleTurnEnd()
    {
        if (_gridManager.IsGameStarted && _gridManager.GridState.Definition.RosterMode)
        {
            _showTurnEndTelegraphs = !_showTurnEndTelegraphs;
            _entityRenderer.ShowTriggerCooldowns = _showTurnEndTelegraphs;
            RefreshDanger();
            ShowToggles();
            return;
        }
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
        var turnEndOn = _gridManager != null && _gridManager.IsGameStarted && _gridManager.GridState.Definition.RosterMode
            ? _showTurnEndTelegraphs
            : _gridManager != null && _gridManager.AutoEndTurn;
        Tint(_turnEndBorder, turnEndOn);
        Tint(_perspectiveBorder, !_cameraRig.TopDown);
    }

    private void Tint(Image border, bool on)
    {
        if (border == null) return;
        var frame = border.GetComponentInParent<ButtonFrame>(true);
        if (frame != null) frame.SetOn(on);
    }
}
