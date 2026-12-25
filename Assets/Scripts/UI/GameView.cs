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
    [SerializeField] private InteractableUI _toggleInfo;
    [SerializeField] private InteractableUI _toggleDanger;
    [SerializeField] private InteractableUI _toggleDelay;
    [SerializeField] private InteractableUI _togglePerspective;
    [SerializeField] private Image _infoBorder;
    [SerializeField] private Image _dangerBorder;
    [SerializeField] private Image _delayBorder;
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

    private const int LowTimeThresholdSeconds = 30;
    private static readonly Color32 LowTimeColor = new Color32(235, 72, 72, 255);
    private static readonly Color32 FallbackTimerPanelFill = new Color32(22, 26, 33, 244);

    private bool _showDanger;
    private bool _showAllyRange;
    private bool _cardHudApplied;
    private RectTransform _sharedTimerContainer;
    private Image _sharedTimerIcon;
    private TMP_Text _sharedTimerText;
    private int _shownSharedTimerSeconds = int.MinValue;
    private HashSet<GridPosition> _cachedThreatAll;
    private HashSet<GridPosition> _cachedAllyThreatAll;
    private readonly Dictionary<int, HashSet<GridPosition>> _cachedThreatByUnit = new();
    private readonly HashSet<string> _disabledPreviewAbilities = new();
    private (int EntityUid, string SummonUnitId) _previewTargetKey;

    protected override void Start()
    {
        _gridManager.DisplayChanged += ClearDangerCache;
        base.Start();
        if (_endTurn != null) _endTurn.OnClickCompleted += OnEndTurnClicked;
        if (_endTurnPreview != null) _endTurnPreview.OnClickCompleted += _gridManager.Player.ToggleEndTurnPreview;
        _gridManager.Player.TargetingChanged += RenderShown;
        _gridManager.Player.SelectionChanged += OnSelectionChanged;
        if (_toggleInfo != null)
        {
            _toggleInfo.OnClickCompleted += ToggleInfo;
            var infoIcon = _toggleInfo.transform.Find("Icon")?.GetComponent<Image>();
            if (infoIcon != null)
            {
                infoIcon.sprite = TermIconSprites.HeartSprite;
                infoIcon.preserveAspect = true;
            }
        }
        if (_toggleDanger != null) _toggleDanger.OnClickCompleted += ToggleDanger;
        if (_toggleDelay != null)
        {
            _toggleDelay.OnClickCompleted += ToggleAllyRange;
            var allyRangeIcon = _toggleDelay.transform.Find("Icon")?.GetComponent<Image>();
            if (allyRangeIcon != null)
            {
                allyRangeIcon.sprite = TermIconSprites.SwordSprite;
                allyRangeIcon.preserveAspect = true;
            }
        }
        if (_togglePerspective != null) _togglePerspective.OnClickCompleted += TogglePerspective;
        if (_cameraCenter != null) _cameraCenter.OnClickCompleted += _cameraRig.ResetView;
        if (_cameraRotate != null) _cameraRotate.OnClickCompleted += _cameraRig.Rotate;
        if (_undo != null) _undo.OnClickCompleted += OnUndoClicked;
        if (_back != null) _back.OnClickCompleted += GoBack;
        ShowToggles();
    }

    protected override void OnGameStarted()
    {
        ClearDangerCache();
        base.OnGameStarted();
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
        if (_toggleInfo != null) _toggleInfo.OnClickCompleted -= ToggleInfo;
        if (_toggleDanger != null) _toggleDanger.OnClickCompleted -= ToggleDanger;
        if (_toggleDelay != null) _toggleDelay.OnClickCompleted -= ToggleAllyRange;
        if (_togglePerspective != null) _togglePerspective.OnClickCompleted -= TogglePerspective;
        if (_gridManager != null) _gridManager.DisplayChanged -= ClearDangerCache;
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

        for (var i = 0; i < _playerTimerViews.Length; i++) _playerTimerViews[i].gameObject.SetActive(i < players);
        for (var p = 1; p <= players; p++)
        {
            var isActive = p == real.ActivePlayer;
            var view = ViewFor(p);
            if (view == null) continue;
            view.SetLabel(PlayerLabel(p));
            var captureTarget = !state.Definition.CardManaMode && state.Definition.HasCaptureTiles ? state.Definition.CaptureWinPoints : 0;
            view.SetCaptureHold(state.GetCapturePoints(p), captureTarget);
            view.HideActionPoints();
            if (state.Definition.CardManaMode)
            {
                view.SetMana(state.GetCurrentMana(p), state.GetMaxMana(p), state.Definition.MaxManaCap);
            }
            view.SetActiveVisual(isActive && turns.TimersEnabled && !real.IsMulliganPhase);
        }

        UpdateSharedTurnTimer(real, turns, force: true);

        var isConfirmPreview = _gridManager.Player.State is AbilityPreviewState or SummonPreviewState;
        var isEndTurnPreview = _gridManager.Player.State is EndTurnPreviewState;
        if (_endTurnText != null) _endTurnText.text = EndTurnLabel(real);
        if (_endTurn != null)
        {
            var showButton = real.IsGameOver || _gridManager.StopReason != null
                             || (real.ActivePlayer == _gridManager.LocalSeat && !real.IsMulliganPhase);
            var canClick = showButton && (isConfirmPreview || isEndTurnPreview || !_gridManager.IsPreviewing);
            if (real.Definition.CardManaMode)
            {
                _endTurn.gameObject.SetActive(true);
                _endTurn.enabled = canClick;
                SetButtonDim(_endTurn, canClick);
            }
            else
            {
                _endTurn.enabled = isConfirmPreview || isEndTurnPreview || !_gridManager.IsPreviewing;
                _endTurn.gameObject.SetActive(showButton);
            }
        }
        if (_endTurnPreview != null)
        {
            var showEndTurnPreview = !real.IsMulliganPhase && !real.IsGameOver && _gridManager.StopReason == null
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

        var controlsPanel = FindAncestorByName(_toggleInfo != null ? _toggleInfo.transform : null, "ControlsPanel");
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

        EnsureSharedTurnTimer(gamePanel);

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

    private void EnsureSharedTurnTimer(RectTransform gamePanel)
    {
        if (_sharedTimerContainer != null) return;
        var panelObj = new GameObject("SharedTurnTimerPanel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(HorizontalLayoutGroup));
        _sharedTimerContainer = (RectTransform)panelObj.transform;
        _sharedTimerContainer.SetParent(gamePanel, false);
        _sharedTimerContainer.anchorMin = new Vector2(0.5f, 1f);
        _sharedTimerContainer.anchorMax = new Vector2(0.5f, 1f);
        _sharedTimerContainer.pivot = new Vector2(0.5f, 0f);
        _sharedTimerContainer.anchoredPosition = new Vector2(0f, 10f);
        _sharedTimerContainer.sizeDelta = new Vector2(148f, 44f);

        var panelBg = panelObj.GetComponent<Image>();
        panelBg.raycastTarget = false;
        var sourceFill = gamePanel.Find("Fill");
        var sourceImage = sourceFill != null ? sourceFill.GetComponent<Image>() : null;
        if (sourceImage != null)
        {
            panelBg.sprite = sourceImage.sprite;
            panelBg.type = sourceImage.type;
            panelBg.pixelsPerUnitMultiplier = sourceImage.pixelsPerUnitMultiplier;
            panelBg.color = sourceImage.color;
        }
        else
        {
            panelBg.color = FallbackTimerPanelFill;
        }

        var layout = panelObj.GetComponent<HorizontalLayoutGroup>();
        layout.spacing = 8f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = false;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        var iconObj = new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var iconRect = (RectTransform)iconObj.transform;
        iconRect.SetParent(_sharedTimerContainer, false);
        iconRect.sizeDelta = new Vector2(20f, 20f);
        _sharedTimerIcon = iconObj.GetComponent<Image>();
        _sharedTimerIcon.sprite = TermIconSprites.ClockSprite;
        _sharedTimerIcon.preserveAspect = true;
        _sharedTimerIcon.raycastTarget = false;

        var textObj = new GameObject("Time", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        var textRect = (RectTransform)textObj.transform;
        textRect.SetParent(_sharedTimerContainer, false);
        textRect.sizeDelta = new Vector2(82f, 30f);
        _sharedTimerText = textObj.GetComponent<TextMeshProUGUI>();
        if (_endTurnText != null && _endTurnText.font != null) _sharedTimerText.font = _endTurnText.font;
        _sharedTimerText.fontSize = 24f;
        _sharedTimerText.alignment = TextAlignmentOptions.MidlineLeft;
        _sharedTimerText.textWrappingMode = TextWrappingModes.NoWrap;
        _sharedTimerText.raycastTarget = false;
    }

    private void UpdateSharedTurnTimer(GridState real, TurnController turns, bool force)
    {
        if (_sharedTimerContainer == null || _sharedTimerText == null) return;
        var active = turns.TimersEnabled && !real.IsMulliganPhase && !real.IsGameOver;
        var ms = turns.ActiveRemainingMs;
        var seconds = ms / 1000;
        if (force || seconds != _shownSharedTimerSeconds)
        {
            _shownSharedTimerSeconds = seconds;
            _sharedTimerText.text = TimerClock.Format(ms);
        }
        Color color;
        if (!active) color = _uiPalette.InactiveText;
        else if (seconds <= LowTimeThresholdSeconds) color = LowTimeColor;
        else color = _uiPalette.ActiveText;
        _sharedTimerText.color = color;
        if (_sharedTimerIcon != null) _sharedTimerIcon.color = color;
    }

    private void Update()
    {
        if (!_gridManager.IsGameStarted) return;
        UpdateSharedTurnTimer(_gridManager.GridState, _gridManager.Turns, force: false);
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
        if (_gridManager.Player.State is AbilityPreviewState or SummonPreviewState)
            return _gridManager.Player.CanConfirm ? "CONFIRM" : "PREVIEW";
        if (_gridManager.IsPreviewing && _gridManager.Player.State is not EndTurnPreviewState) return "PREVIEW";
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
        else player.EndTurn();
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

    public Dictionary<string, Color32> GetActivePreviewAbilityColors()
    {
        var colors = new Dictionary<string, Color32>();
        if (_gridManager == null || !_gridManager.IsGameStarted || _gridManager.Player == null) return colors;
        var palette = _gridManager.Renderer != null && _gridManager.Renderer.Highlights != null
            ? _gridManager.Renderer.Highlights.Palette
            : null;
        if (palette == null) return colors;

        SyncPreviewTarget();
        var state = _gridManager.DisplayedState;
        if (state == null) return colors;

        Entity entity = null;
        var isPlayerControlled = false;
        var isAlly = false;

        if (_gridManager.Player.CurrentSelection is { Entity: { } selected })
        {
            entity = FindEntity(state, selected);
            if (entity != null
                && entity.TryGetComponent<ControlComponent>(out var control)
                && control.PlayerController != 0)
            {
                isPlayerControlled = true;
                isAlly = control.Side == state.Definition.SideOf(_gridManager.LocalSeat);
            }
        }
        else if (_gridManager.Player.State is SummonPreviewState summonPreview)
        {
            entity = state.GetEntity(summonPreview.Target);
            isPlayerControlled = true;
            isAlly = true;
        }

        if (entity == null || !entity.TryGetComponent<AbilityComponent>(out var abilities)) return colors;

        for (var i = 0; i < abilities.List.Count; i++)
        {
            var ability = abilities.List[i];
            if (_disabledPreviewAbilities.Contains(ability.Id)) continue;

            if (GridState.IsDelayTelegraphedAbility(ability))
            {
                var delayColor = GridState.IsImminentDelayTelegraphedAbility(ability)
                    ? palette.DangerSelectedUIColor
                    : palette.DelayWarningSelectedUIColor;
                colors[ability.Id] = (Color32)delayColor;
                continue;
            }

            if (isPlayerControlled && ThreatMap.IsThreatAbility(ability))
            {
                var threatColor = isAlly
                    ? palette.AllyThreatUIColor
                    : palette.ThreatSelectedUIColor;
                colors[ability.Id] = (Color32)threatColor;
            }
        }

        return colors;
    }

    public void TogglePreviewAbility(string abilityId)
    {
        if (string.IsNullOrEmpty(abilityId)) return;
        SyncPreviewTarget();
        if (!_disabledPreviewAbilities.Add(abilityId))
        {
            _disabledPreviewAbilities.Remove(abilityId);
        }
        RefreshDanger();
    }

    private void SyncPreviewTarget()
    {
        (int EntityUid, string SummonUnitId) key = (0, null);
        if (_gridManager != null && _gridManager.Player != null)
        {
            if (_gridManager.Player.CurrentSelection is { Entity: { } selected })
            {
                key = (selected.Uid, null);
            }
            else if (_gridManager.Player.State is SummonPreviewState summonPreview)
            {
                key = (0, summonPreview.UnitId);
            }
        }
        if (key != _previewTargetKey)
        {
            _previewTargetKey = key;
            _disabledPreviewAbilities.Clear();
        }
    }

    private void ClearDangerCache()
    {
        _cachedThreatAll = null;
        _cachedAllyThreatAll = null;
        _cachedThreatByUnit.Clear();
    }

    private void RefreshDanger()
    {
        if (!_gridManager.IsGameStarted) return;
        SyncPreviewTarget();
        var excluded = _disabledPreviewAbilities.Count > 0 ? _disabledPreviewAbilities : null;
        var state = _gridManager.DisplayedState;
        HashSet<GridPosition> threats = null;
        if (_showDanger)
        {
            if (_cachedThreatAll == null)
            {
                _cachedThreatAll = ThreatMap.For(state, _gridManager.LocalSeat);
            }
            threats = _cachedThreatAll;
        }
        HashSet<GridPosition> allyThreats = null;
        if (_showAllyRange)
        {
            if (_cachedAllyThreatAll == null)
            {
                _cachedAllyThreatAll = ThreatMap.ForAllies(state, _gridManager.LocalSeat);
            }
            allyThreats = _cachedAllyThreatAll;
        }
        HashSet<GridPosition> futureDelays = null;
        var imminentDelays = state.GetImminentTelegraphedPositions();

        HashSet<GridPosition> focusedThreats = null;
        HashSet<GridPosition> focusedAllyThreats = null;
        HashSet<GridPosition> focusedFutureDelays = null;
        HashSet<GridPosition> focusedImminentDelays = null;
        List<PreviewLine> dangerLines = null;
        Color? dangerLineColor = null;
        if (_gridManager.Player.CurrentSelection is { Entity: { } selected })
        {
            var selectedInState = FindEntity(state, selected);
            if (selectedInState != null
                && selectedInState.TryGetComponent<ControlComponent>(out var control)
                && control.PlayerController != 0)
            {
                HashSet<GridPosition> unitThreat;
                if (excluded != null)
                {
                    unitThreat = ThreatMap.ForUnit(state, selectedInState, excluded);
                }
                else if (!_cachedThreatByUnit.TryGetValue(selectedInState.Uid, out unitThreat))
                {
                    unitThreat = ThreatMap.ForUnit(state, selectedInState);
                    _cachedThreatByUnit[selectedInState.Uid] = unitThreat;
                }
                if (control.Side == state.Definition.SideOf(_gridManager.LocalSeat))
                {
                    focusedAllyThreats = unitThreat;
                }
                else
                {
                    focusedThreats = unitThreat;
                }
            }
            if (selectedInState != null)
            {
                var delayPositions = state.GetDelayTelegraphedPositionsFor(selectedInState, out var delayRemaining, excluded);
                if (delayPositions.Count > 0)
                {
                    if (delayRemaining == 1)
                    {
                        focusedImminentDelays = delayPositions;
                    }
                    else
                    {
                        focusedFutureDelays = delayPositions;
                        dangerLineColor = _gridManager.Renderer.Highlights.Palette.DelayWarningLineColor;
                    }
                }
                dangerLines = state.GetDelayTelegraphedLinesFor(selectedInState, excluded);
            }
        }
        else if (_gridManager.Player.State is SummonPreviewState summonPreview)
        {
            var previewEntity = state.GetEntity(summonPreview.Target);
            if (previewEntity != null)
            {
                var unitThreat = ThreatMap.ForUnit(state, previewEntity, excluded);
                if (unitThreat.Count > 0)
                {
                    focusedAllyThreats = unitThreat;
                }
                var delayPositions = state.GetDelayTelegraphedPositionsFor(previewEntity, out var delayRemaining, excluded);
                if (delayPositions.Count > 0)
                {
                    if (delayRemaining == 1)
                    {
                        focusedImminentDelays = delayPositions;
                    }
                    else
                    {
                        focusedFutureDelays = delayPositions;
                        dangerLineColor = _gridManager.Renderer.Highlights.Palette.DelayWarningLineColor;
                    }
                }
                dangerLines = state.GetDelayTelegraphedLinesFor(previewEntity, excluded);
            }
        }

        _gridManager.Renderer.Highlights.SetDanger(
            threats,
            futureDelays is { Count: > 0 } ? futureDelays : null,
            imminentDelays.Count > 0 ? imminentDelays : null,
            focusedThreats,
            focusedAllyThreats,
            focusedFutureDelays,
            focusedImminentDelays,
            allyThreats);
        _gridManager.Renderer.Highlights.SetDangerLines(dangerLines, dangerLineColor);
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

    private void ToggleAllyRange()
    {
        _showAllyRange = !_showAllyRange;
        RefreshDanger();
        ShowToggles();
    }

    private void TogglePerspective()
    {
        _cameraRig.ToggleTopDown();
        ShowToggles();
    }

    private void ToggleInfo()
    {
        _entityRenderer.ShowEntityInfo = !_entityRenderer.ShowEntityInfo;
        ShowToggles();
    }

    private void ShowToggles()
    {
        Tint(_infoBorder, _entityRenderer.ShowEntityInfo);
        Tint(_dangerBorder, _showDanger);
        Tint(_delayBorder, _showAllyRange);
        Tint(_perspectiveBorder, !_cameraRig.TopDown);
    }

    private void Tint(Image border, bool on)
    {
        if (border == null) return;
        var frame = border.GetComponentInParent<ButtonFrame>(true);
        if (frame != null) frame.SetOn(on);
    }
}
