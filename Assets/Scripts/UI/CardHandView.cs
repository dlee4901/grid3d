using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class CardHandView : StateView
{
    private const float CardSlideSmoothTime = 0.12f;
    private const int DeckCardsPerRow = 3;
    private const float DefaultHandSpacing = 12f;
    private const float HandHorizontalReservedWidth = 420f;
    private const int ExpandedCardSortingOrder = 20;

    private static readonly Color32 MulliganScrimFill = new Color32(10, 12, 16, 155);
    private static readonly Color32 MulliganHeaderFill = new Color32(22, 26, 33, 242);
    private static readonly Color32 MulliganHeaderBorder = new Color32(74, 86, 108, 255);
    private static readonly Color32 MulliganTimerNormal = new Color32(142, 214, 255, 255);
    private static readonly Color32 MulliganTimerUrgent = new Color32(255, 118, 96, 255);
    private static readonly Color32 SwapButtonFill = new Color32(34, 40, 50, 248);
    private static readonly Color32 SwapButtonBorder = new Color32(94, 108, 130, 255);
    private static readonly Color32 SwapButtonActiveBorder = new Color32(255, 192, 0, 255);
    private static readonly Color32 DeckStackBackFill = new Color32(20, 23, 29, 255);
    private static readonly Color32 DeckCardFill = new Color32(32, 37, 46, 250);
    private static readonly Color32 DeckCardBorder = new Color32(84, 96, 118, 255);
    private static readonly Color32 DeckOverlayBackdrop = new Color32(10, 12, 16, 208);
    private static readonly Color32 DeckModalFill = new Color32(24, 28, 35, 252);
    private static readonly Color32 DeckModalBorder = new Color32(72, 82, 100, 255);
    private static readonly Color32 MulliganButtonFill = new Color32(34, 118, 212, 255);
    private static readonly Color32 MulliganButtonBorder = new Color32(124, 198, 255, 255);
    private static readonly Color32 MutedText = new Color32(168, 176, 192, 255);
    private static readonly Color32 NeutralUnitColor = new Color32(160, 168, 182, 255);
    private static readonly Color32 DragPortraitBorder = new Color32(47, 53, 66, 255);

    private readonly List<CardItemView> _cards = new();
    private readonly List<CardItemView> _deckCards = new();
    private readonly HashSet<int> _mulliganSelected = new();
    private readonly List<string> _shownUnitIds = new();

    private GameObject _rootPanel;
    private RectTransform _trayRect;
    private HorizontalLayoutGroup _trayLayout;

    private GameObject _mulliganOverlay;
    private RectTransform _mulliganStage;
    private TMP_Text _mulliganTimerLabel;
    private TMP_Text _mulliganPromptLabel;
    private InteractableUI _mulliganConfirmButton;
    private TMP_Text _mulliganConfirmLabel;

    private InteractableUI _swapViewButton;
    private Image _swapViewAccent;
    private UISdfGraphic _swapViewGraphic;
    private TMP_Text _swapViewLabel;

    private InteractableUI _deckButton;
    private Image _deckAccent;
    private TMP_Text _deckOwnerLabel;
    private TMP_Text _deckCountLabel;

    private GameObject _deckOverlay;
    private InteractableUI _deckBackdropButton;
    private InteractableUI _deckCloseButton;
    private Image _deckModalAccent;
    private TMP_Text _deckModalTitle;
    private RectTransform _deckRowsContainer;
    private GameObject _deckEmptyLabel;

    private RectTransform _entityPreviewStack;
    private GameObject _entityPreviewHost;
    private RectTransform _terrainPreviewHost;
    private CardItemView _entityPreviewCard;
    private bool _terrainAttached;
    private bool _legacyBottomLeftHidden;

    private TMP_FontAsset _font;
    private SquarePortrait _portraitPrefab;
    private float _portraitSize;
    private TooltipStack _tooltipStack;
    private GameView _gameView;

    private bool _viewingOpponent;
    private bool _deckOpen;
    private bool _trayInMulliganLayout;
    private int _expandedCardIndex = -1;
    private int _previewingSlotIndex = -1;
    private int _suppressClickFrame = -1;
    private int _lastMulliganSeat = -1;
    private float _lastHandCanvasWidth = -1f;
    private bool _dragging;
    private bool _dragMoved;
    private int _heldIndex = -1;
    private string _heldUnitId;
    private Vector2 _pressPoint;
    private SquarePortrait _dragPortrait;
    private GameObject _ghost;
    private int _previewHoverPosition = SavedUnit.Unplaced;
    private bool _showingSummonHighlights;

    public static CardHandView EnsureAttached(GridManager gridManager)
    {
        var existing = FindAnyObjectByType<CardHandView>(FindObjectsInactive.Include);
        if (existing != null)
        {
            existing.BindManager(gridManager);
            return existing;
        }

        var canvas = ResolveHudCanvas();
        if (canvas == null) return null;

        var hostObj = new GameObject("CardHandView", typeof(RectTransform));
        var hostRect = (RectTransform)hostObj.transform;
        hostRect.SetParent(canvas.transform, false);
        hostRect.anchorMin = Vector2.zero;
        hostRect.anchorMax = Vector2.one;
        hostRect.offsetMin = Vector2.zero;
        hostRect.offsetMax = Vector2.zero;
        hostRect.SetAsLastSibling();

        var view = hostObj.AddComponent<CardHandView>();
        view.BindManager(gridManager);
        return view;
    }

    private static Canvas ResolveHudCanvas()
    {
        var gameView = FindAnyObjectByType<GameView>(FindObjectsInactive.Include);
        if (gameView != null)
        {
            var viewCanvas = gameView.GetComponentInParent<Canvas>();
            if (viewCanvas != null) return viewCanvas.rootCanvas;
        }
        var canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (var i = 0; i < canvases.Length; i++)
        {
            if (canvases[i].isRootCanvas && canvases[i].renderMode != RenderMode.WorldSpace)
            {
                return canvases[i];
            }
        }
        return FindAnyObjectByType<Canvas>();
    }

    private void BindManager(GridManager gridManager)
    {
        if (_gridManager == null) _gridManager = gridManager;
    }

    protected override void Start()
    {
        ResolveFont();
        ResolvePortraitPrefab();
        if (_portraitSize <= 0f) _portraitSize = CardItemView.DefaultPortraitSize;
        BuildLayout();
        if (_gridManager == null) _gridManager = FindAnyObjectByType<GridManager>();
        if (_gridManager == null) return;
        base.Start();
    }

    protected override void OnGameStarted()
    {
        _gridManager.Player.TargetingChanged += OnTargetingChanged;
        _gridManager.Player.SelectionChanged += OnSelectionChanged;
        _gridManager.Player.AbilityRangePreviewChanged += OnAbilityRangePreviewChanged;
        _gridManager.Input.OnCancelClicked += OnCancelClicked;
        _gridManager.StateChanged += OnStateChanged;
        base.OnGameStarted();
    }

    private void OnDisable()
    {
        CloseKeywordTooltip();
        EndDrag(clearHighlights: false);
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        CloseKeywordTooltip();
        EndDrag(clearHighlights: false);
        if (_swapViewButton != null) _swapViewButton.OnClickCompleted -= ToggleViewedPlayer;
        if (_deckButton != null) _deckButton.OnClickCompleted -= ToggleDeckOverlay;
        if (_deckBackdropButton != null) _deckBackdropButton.OnClickCompleted -= CloseDeckOverlay;
        if (_deckCloseButton != null) _deckCloseButton.OnClickCompleted -= CloseDeckOverlay;
        if (_mulliganConfirmButton != null) _mulliganConfirmButton.OnClickCompleted -= OnConfirmMulliganClicked;
        if (_entityPreviewCard != null && _entityPreviewCard.Button != null)
        {
            _entityPreviewCard.Button.OnClickCompleted -= OnEntityPreviewClicked;
            _entityPreviewCard.Button.OnHoldTriggered -= OnEntityPreviewHeld;
        }
        if (_gridManager != null)
        {
            _gridManager.StateChanged -= OnStateChanged;
            if (_gridManager.Input != null)
            {
                _gridManager.Input.OnCancelClicked -= OnCancelClicked;
            }
            if (_gridManager.Player != null)
            {
                _gridManager.Player.TargetingChanged -= OnTargetingChanged;
                _gridManager.Player.SelectionChanged -= OnSelectionChanged;
                _gridManager.Player.AbilityRangePreviewChanged -= OnAbilityRangePreviewChanged;
            }
        }
    }

    private void OnStateChanged()
    {
        CloseKeywordTooltip();
        if (_dragging) EndDrag(clearHighlights: false);
        _expandedCardIndex = -1;
        _previewingSlotIndex = -1;
        if (_gridManager != null && _gridManager.GridState != null && !_gridManager.GridState.IsMulliganPhase)
        {
            _mulliganSelected.Clear();
            _lastMulliganSeat = -1;
        }
    }

    private void OnCancelClicked()
    {
        if (_deckOpen || _trayInMulliganLayout) return;
        CloseKeywordTooltip();
        if (_expandedCardIndex < 0 && _previewingSlotIndex < 0) return;
        _expandedCardIndex = -1;
        _previewingSlotIndex = -1;
        RenderShown();
    }

    private void OnSelectionChanged(GridSource? selection)
    {
        CloseKeywordTooltip();
        if (selection.HasValue)
        {
            _expandedCardIndex = -1;
            _previewingSlotIndex = -1;
        }
        RenderShown();
    }

    private void OnAbilityRangePreviewChanged()
    {
        if (_entityPreviewCard == null || _gridManager == null || _gridManager.Player == null) return;
        _entityPreviewCard.SetActiveMiniGrids(_gridManager.Player.DisplayedAbilityIds);
    }

    private void OnTargetingChanged()
    {
        if (_gridManager != null && _gridManager.Player != null && !_viewingOpponent)
        {
            if (string.IsNullOrEmpty(_gridManager.Player.ActiveSummonUnitId))
            {
                _previewingSlotIndex = -1;
                var real = _gridManager.GridState;
                if (real != null && !real.IsMulliganPhase)
                {
                    _expandedCardIndex = -1;
                }
            }
            else if (_gridManager.Player.State is SummonPreviewState preview)
            {
                if (_previewingSlotIndex < 0
                    && _expandedCardIndex >= 0
                    && _expandedCardIndex < _shownUnitIds.Count
                    && _shownUnitIds[_expandedCardIndex] == preview.UnitId)
                {
                    _previewingSlotIndex = _expandedCardIndex;
                }
                _expandedCardIndex = -1;
            }
            else
            {
                _previewingSlotIndex = -1;
            }
        }
        RenderShown();
    }

    private void Update()
    {
        if (_rootPanel == null || !_rootPanel.activeSelf) return;

        UpdateMulliganTimerText();

        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            OnCancelClicked();
        }

        if (_tooltipStack != null && _tooltipStack.IsOpenFor(this) && WasPointerPressedThisFrame() && TryGetPointerPosition(out var pointerPos))
        {
            if (!IsPointerInsideTooltipSource(pointerPos))
            {
                CloseKeywordTooltip();
            }
        }

        if (_dragging)
        {
            if (!TryGetPointerPosition(out _) || _viewingOpponent || _deckOpen || !_gridManager.Player.CanAct)
            {
                EndDrag(clearHighlights: true);
            }
            else
            {
                UpdateDrag();
                if (WasPointerReleasedThisFrame() || !IsPointerPressed()) ReleaseDrag();
            }
        }

        if (!_trayInMulliganLayout)
        {
            var canvasWidth = ResolveCanvasWidth();
            if (!Mathf.Approximately(canvasWidth, _lastHandCanvasWidth))
            {
                UpdateHandTraySpacing(_shownUnitIds.Count);
            }
        }

        UpdateCardSlides();
    }

    private void UpdateMulliganTimerText()
    {
        if (_mulliganTimerLabel == null || _mulliganOverlay == null || !_mulliganOverlay.activeSelf) return;
        if (_gridManager == null || !_gridManager.IsGameStarted || _gridManager.Turns == null) return;
        var remainingMs = _gridManager.Turns.MulliganRemainingMs;
        _mulliganTimerLabel.text = TimerClock.Format(remainingMs);
        _mulliganTimerLabel.color = remainingMs <= 10000 ? MulliganTimerUrgent : MulliganTimerNormal;
    }

    private static bool TryGetPointerPosition(out Vector2 position)
    {
        if (Mouse.current != null)
        {
            position = Mouse.current.position.ReadValue();
            return true;
        }
        if (Pointer.current != null)
        {
            position = Pointer.current.position.ReadValue();
            return true;
        }
        position = default;
        return false;
    }

    private static bool IsPointerPressed()
    {
        if (Mouse.current != null) return Mouse.current.leftButton.isPressed;
        return Pointer.current != null && Pointer.current.press.isPressed;
    }

    private static bool WasPointerPressedThisFrame()
    {
        if (Mouse.current != null) return Mouse.current.leftButton.wasPressedThisFrame;
        return Pointer.current != null && Pointer.current.press.wasPressedThisFrame;
    }

    private static bool WasPointerReleasedThisFrame()
    {
        if (Mouse.current != null) return Mouse.current.leftButton.wasReleasedThisFrame;
        return Pointer.current != null && Pointer.current.press.wasReleasedThisFrame;
    }

    private bool IsPointerInsideTooltipSource(Vector2 pointerPos)
    {
        if (_tooltipStack.ContainsPoint(pointerPos)) return true;
        for (var i = 0; i < _cards.Count; i++)
        {
            if (_cards[i] != null
                && _cards[i].gameObject.activeInHierarchy
                && RectTransformUtility.RectangleContainsScreenPoint(_cards[i].VisualRect, pointerPos, null))
            {
                return true;
            }
        }
        if (_entityPreviewHost != null
            && _entityPreviewHost.activeInHierarchy
            && _entityPreviewCard != null
            && RectTransformUtility.RectangleContainsScreenPoint(_entityPreviewCard.VisualRect, pointerPos, null))
        {
            return true;
        }
        if (_deckOpen)
        {
            for (var i = 0; i < _deckCards.Count; i++)
            {
                if (_deckCards[i] != null
                    && _deckCards[i].gameObject.activeInHierarchy
                    && RectTransformUtility.RectangleContainsScreenPoint(_deckCards[i].VisualRect, pointerPos, null))
                {
                    return true;
                }
            }
        }
        return false;
    }

    protected override void Render(GridState shown)
    {
        if (_rootPanel == null) return;
        var visible = shown != null && shown.Definition.CardManaMode;
        _rootPanel.SetActive(visible);
        if (!visible)
        {
            _deckOpen = false;
            _lastMulliganSeat = -1;
            if (_deckOverlay != null) _deckOverlay.SetActive(false);
            if (_mulliganOverlay != null) _mulliganOverlay.SetActive(false);
            if (_entityPreviewHost != null) _entityPreviewHost.SetActive(false);
            EndDrag(clearHighlights: false);
            return;
        }

        EnsureTerrainAndLegacyPanels();

        var localSeat = _gridManager.LocalSeat;
        if (!shown.IsMulliganPhase)
        {
            _lastMulliganSeat = -1;
        }
        else if (localSeat != _lastMulliganSeat)
        {
            _lastMulliganSeat = localSeat;
            _mulliganSelected.Clear();
            _viewingOpponent = false;
            _expandedCardIndex = -1;
            CloseKeywordTooltip();
        }

        var viewedSeat = ResolveViewedSeat(shown, localSeat);
        var isLocalOwner = viewedSeat == localSeat;
        var hand = shown.GetHand(viewedSeat);
        var deck = shown.GetReserves(viewedSeat);
        var currentMana = shown.GetCurrentMana(viewedSeat);
        var teamColor = UIPalette.Active != null
            ? UIPalette.Active.TeamColorForSide(shown.Definition.SideOf(viewedSeat), _gridManager.ViewerSide)
            : Color.white;

        _shownUnitIds.Clear();
        for (var i = 0; i < hand.Count; i++) _shownUnitIds.Add(hand[i]);

        if (_expandedCardIndex >= hand.Count) _expandedCardIndex = -1;

        var showMulliganStage = shown.IsMulliganPhase;
        ApplyTrayMode(showMulliganStage);
        UpdateBottomRightControls(viewedSeat, isLocalOwner, deck.Count, teamColor);
        UpdateMulliganStage(shown, localSeat, isLocalOwner);
        RenderCards(shown, hand, teamColor, currentMana, isLocalOwner, showMulliganStage);
        RenderEntityPreview(shown);
        if (_deckOpen)
        {
            RenderDeckOverlay(shown, viewedSeat, isLocalOwner, deck, teamColor);
        }
    }

    private void ApplyTrayMode(bool inMulliganStage)
    {
        if (_trayRect == null || _trayLayout == null) return;
        if (_trayInMulliganLayout == inMulliganStage) return;
        _trayInMulliganLayout = inMulliganStage;

        if (inMulliganStage)
        {
            _trayRect.SetParent(_mulliganStage, false);
            _trayRect.SetSiblingIndex(1);
            _trayRect.anchorMin = new Vector2(0.5f, 0.5f);
            _trayRect.anchorMax = new Vector2(0.5f, 0.5f);
            _trayRect.pivot = new Vector2(0.5f, 0.5f);
            _trayRect.anchoredPosition = Vector2.zero;
            _trayLayout.spacing = 18f;
            _trayLayout.childAlignment = TextAnchor.UpperCenter;

            for (var i = 0; i < _cards.Count; i++)
            {
                SetCardElevated(_cards[i], false);
            }
        }
        else
        {
            _trayRect.SetParent(_rootPanel.transform, false);
            _trayRect.SetSiblingIndex(1);
            _trayRect.anchorMin = new Vector2(0.5f, 0f);
            _trayRect.anchorMax = new Vector2(0.5f, 0f);
            _trayRect.pivot = new Vector2(0.5f, 0f);
            _trayRect.anchoredPosition = Vector2.zero;
            _trayLayout.childAlignment = TextAnchor.LowerCenter;
            UpdateHandTraySpacing(_shownUnitIds.Count);

            for (var i = 0; i < _cards.Count; i++)
            {
                _cards[i].RestoreHandSlotHeight();
            }
        }
    }

    private void EnsureTerrainAndLegacyPanels()
    {
        if (!_terrainAttached && _terrainPreviewHost != null)
        {
            var terrainView = FindAnyObjectByType<TerrainView>(FindObjectsInactive.Include);
            if (terrainView != null)
            {
                terrainView.AttachToCardPreviewHost(_terrainPreviewHost, 76f);
                _terrainAttached = true;
            }
        }

        if (!_legacyBottomLeftHidden)
        {
            _legacyBottomLeftHidden = true;
            var entityView = FindAnyObjectByType<EntityView>(FindObjectsInactive.Include);
            if (entityView != null)
            {
                var portraitPanel = entityView.transform.Find("PortraitPanel") ?? entityView.transform;
                var images = portraitPanel.GetComponentsInChildren<Image>(true);
                for (var i = 0; i < images.Length; i++)
                {
                    if (_terrainPreviewHost != null && images[i].transform.IsChildOf(_terrainPreviewHost)) continue;
                    images[i].enabled = false;
                }
                var texts = portraitPanel.GetComponentsInChildren<TMP_Text>(true);
                for (var i = 0; i < texts.Length; i++)
                {
                    if (_terrainPreviewHost != null && texts[i].transform.IsChildOf(_terrainPreviewHost)) continue;
                    texts[i].enabled = false;
                }
            }
        }
    }

    private void UpdateBottomRightControls(int viewedSeat, bool isLocalOwner, int deckCount, Color teamColor)
    {
        if (_swapViewAccent != null) _swapViewAccent.color = teamColor;
        if (_swapViewGraphic != null)
        {
            _swapViewGraphic.BorderColor = _viewingOpponent ? SwapButtonActiveBorder : SwapButtonBorder;
        }
        if (_swapViewLabel != null)
        {
            _swapViewLabel.text = "⇄";
        }
        if (_deckAccent != null) _deckAccent.color = teamColor;
        if (_deckOwnerLabel != null)
        {
            _deckOwnerLabel.text = isLocalOwner ? "YOUR DECK" : "OPPONENT DECK";
        }
        if (_deckCountLabel != null)
        {
            _deckCountLabel.text = deckCount.ToString();
        }
    }

    private void RenderEntityPreview(GridState shown)
    {
        if (_entityPreviewHost == null) return;
        Entity entity = null;
        string summonUnitId = null;
        if (!_deckOpen && !shown.IsMulliganPhase && _gridManager != null && _gridManager.Player != null)
        {
            if (_gridManager.Player.CurrentSelection is { } selection)
            {
                entity = shown.GetEntity(selection.Position) ?? selection.Entity;
            }
            else if (_gridManager.Player.State is SummonPreviewState summonPreview)
            {
                entity = shown.GetEntity(summonPreview.Target);
                if (entity == null || entity.Id != summonPreview.UnitId)
                {
                    entity = null;
                    summonUnitId = summonPreview.UnitId;
                }
            }
        }
        var hasEntity = entity != null && IdRegistry<EntityConfig>.TryGet(entity.Id, out _);
        var hasSummonUnit = !hasEntity && !string.IsNullOrEmpty(summonUnitId) && IdRegistry<EntityConfig>.TryGet(summonUnitId, out _);
        if (!hasEntity && !hasSummonUnit)
        {
            _entityPreviewHost.SetActive(false);
            if (_entityPreviewStack != null) LayoutRebuilder.ForceRebuildLayoutImmediate(_entityPreviewStack);
            return;
        }

        _entityPreviewHost.SetActive(true);
        if (_portraitPrefab == null) ResolvePortraitPrefab();
        if (_entityPreviewCard == null)
        {
            _entityPreviewCard = CardItemView.Create(_entityPreviewHost.transform, _font, _portraitPrefab, _portraitSize);
            _entityPreviewCard.RootRect.anchorMin = new Vector2(0f, 1f);
            _entityPreviewCard.RootRect.anchorMax = new Vector2(0f, 1f);
            _entityPreviewCard.RootRect.pivot = new Vector2(0f, 1f);
            _entityPreviewCard.RootRect.anchoredPosition = Vector2.zero;
            _entityPreviewCard.Button.OnClickCompleted += OnEntityPreviewClicked;
            _entityPreviewCard.Button.OnHoldTriggered += OnEntityPreviewHeld;
        }

        if (hasEntity)
        {
            var teamColor = (Color)NeutralUnitColor;
            if (entity.TryGetComponent<ControlComponent>(out var control) && control.PlayerController > 0 && UIPalette.Active != null)
            {
                teamColor = UIPalette.Active.TeamColorForSide(control.Side, _gridManager.ViewerSide);
            }
            _entityPreviewCard.BindEntity(entity, shown, _gridManager.ViewerSide, teamColor);
        }
        else
        {
            var seat = _gridManager.LocalSeat;
            var teamColor = UIPalette.Active != null
                ? UIPalette.Active.TeamColorForSide(shown.Definition.SideOf(seat), _gridManager.ViewerSide)
                : (Color)NeutralUnitColor;
            _entityPreviewCard.BindUnit(summonUnitId, shown, teamColor);
            _entityPreviewCard.FitSlotToFullHeight();
        }
        _entityPreviewCard.SetVisualState(playable: false, mulliganReplace: false, hidden: false);
        var gameView = ResolveGameView();
        _entityPreviewCard.SetAbilityAccents(gameView != null ? gameView.GetActivePreviewAbilityColors() : null);
        var displayedAbilityIds = _gridManager != null && _gridManager.Player != null
            ? _gridManager.Player.DisplayedAbilityIds
            : null;
        _entityPreviewCard.SetActiveMiniGrids(displayedAbilityIds);
        var hostRect = (RectTransform)_entityPreviewHost.transform;
        hostRect.sizeDelta = new Vector2(CardItemView.CardWidth, _entityPreviewCard.FullHeight);
        var hostElem = _entityPreviewHost.GetComponent<LayoutElement>();
        if (hostElem != null)
        {
            hostElem.minHeight = _entityPreviewCard.FullHeight;
            hostElem.preferredHeight = _entityPreviewCard.FullHeight;
        }
        if (_entityPreviewStack != null) LayoutRebuilder.ForceRebuildLayoutImmediate(_entityPreviewStack);
    }

    private GameView ResolveGameView()
    {
        if (_gameView == null) _gameView = FindAnyObjectByType<GameView>(FindObjectsInactive.Include);
        return _gameView;
    }

    private void OnEntityPreviewHeld()
    {
        if (_entityPreviewCard == null || !TryGetPointerPosition(out var pointerPos)) return;
        if (!_entityPreviewCard.TryGetKeywordAt(pointerPos, out var content, out var bounds)) return;
        if (_tooltipStack == null) _tooltipStack = FindAnyObjectByType<TooltipStack>(FindObjectsInactive.Include);
        if (_tooltipStack == null) return;
        _tooltipStack.OpenRoot(this, content, _entityPreviewCard.VisualRect, bounds, TooltipSide.Right);
    }

    private void OnEntityPreviewClicked()
    {
        if (_entityPreviewCard == null || !TryGetPointerPosition(out var pointerPos)) return;
        CloseKeywordTooltip();
        if (_entityPreviewCard.TryGetAbilityGridAt(pointerPos, out var abilityId))
        {
            ToggleEntityPreviewAbilityRange(abilityId);
            return;
        }
        if (_entityPreviewCard.TryGetAbilitySectionAt(pointerPos, out var sectionAbilityId)
            && TryResolveEntityPreviewAbility(sectionAbilityId, out var sectionAbility, out _)
            && (ThreatMap.IsThreatAbility(sectionAbility) || GridState.IsDelayTelegraphedAbility(sectionAbility)))
        {
            var gameView = ResolveGameView();
            if (gameView != null)
            {
                gameView.TogglePreviewAbility(sectionAbilityId);
                _entityPreviewCard.SetAbilityAccents(gameView.GetActivePreviewAbilityColors());
            }
        }
    }

    private bool TryResolveEntityPreviewAbility(string abilityId, out Ability matched, out GridSource source)
    {
        matched = null;
        source = default;
        if (string.IsNullOrEmpty(abilityId) || _gridManager == null || _gridManager.Player == null) return false;
        var displayed = _gridManager.DisplayedState ?? _gridManager.GridState;
        if (displayed == null) return false;

        Entity entity = null;
        if (_gridManager.Player.State is SummonPreviewState summonPreview)
        {
            var placed = displayed.GetEntity(summonPreview.Target);
            if (placed != null && placed.Id == summonPreview.UnitId)
            {
                entity = placed;
                source = new GridSource(displayed, summonPreview.Target, placed);
            }
            else if (IdRegistry<EntityConfig>.TryGet(summonPreview.UnitId, out var config))
            {
                var baseState = _gridManager.GridState;
                entity = baseState.Definition.CreateEntity(config, _gridManager.LocalSeat, summonPreview.Facing);
                source = new GridSource(baseState, summonPreview.Target, entity);
            }
        }
        else if (_gridManager.Player.CurrentSelection is { } selection)
        {
            if (selection.Entity != null)
            {
                entity = displayed.GetEntityByUid(selection.Entity.Uid);
            }
            var resolvedOnDisplayed = entity != null;
            if (entity == null)
            {
                entity = displayed.GetEntity(selection.Position) ?? selection.Entity;
            }
            var pos = resolvedOnDisplayed ? entity.Position : selection.Position;
            source = new GridSource(displayed, pos, entity);
        }

        if (entity == null || !entity.TryGetComponent<AbilityComponent>(out var abilities)) return false;
        for (var i = 0; i < abilities.List.Count; i++)
        {
            if (abilities.List[i].Id == abilityId)
            {
                matched = abilities.List[i];
                return true;
            }
        }
        return false;
    }

    private void ToggleEntityPreviewAbilityRange(string abilityId)
    {
        if (!TryResolveEntityPreviewAbility(abilityId, out var matched, out var source)) return;
        _gridManager.Player.ToggleAbilityRangePreview(matched, source);
    }

    private void RenderDeckOverlay(GridState shown, int viewedSeat, bool isLocalOwner, IReadOnlyList<string> deck, Color teamColor)
    {
        if (_deckOverlay == null) return;
        _deckOverlay.SetActive(true);
        _deckOverlay.transform.SetAsLastSibling();

        if (_deckModalAccent != null) _deckModalAccent.color = teamColor;
        if (_deckModalTitle != null)
        {
            var owner = isLocalOwner ? "YOUR DECK" : "OPPONENT DECK";
            var suffix = deck.Count == 1 ? "CARD" : "CARDS";
            _deckModalTitle.text = $"{owner}  ·  {deck.Count} {suffix}";
        }

        _deckCards.Clear();
        for (var i = _deckRowsContainer.childCount - 1; i >= 0; i--)
        {
            Destroy(_deckRowsContainer.GetChild(i).gameObject);
        }

        if (_deckEmptyLabel != null) _deckEmptyLabel.SetActive(deck.Count == 0);
        if (deck.Count == 0) return;

        if (_portraitPrefab == null) ResolvePortraitPrefab();

        RectTransform currentRow = null;
        for (var i = 0; i < deck.Count; i++)
        {
            if (i % DeckCardsPerRow == 0)
            {
                var rowObj = new GameObject("DeckRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
                currentRow = (RectTransform)rowObj.transform;
                currentRow.SetParent(_deckRowsContainer, false);
                var rowLayout = rowObj.GetComponent<HorizontalLayoutGroup>();
                rowLayout.spacing = 16f;
                rowLayout.childAlignment = TextAnchor.UpperCenter;
                rowLayout.childControlWidth = false;
                rowLayout.childControlHeight = false;
                rowLayout.childForceExpandWidth = false;
                rowLayout.childForceExpandHeight = false;
            }

            var card = CardItemView.Create(currentRow, _font, _portraitPrefab, _portraitSize);
            card.BindUnit(deck[i], shown, teamColor);
            card.FitSlotToFullHeight();
            card.SetVisualState(playable: false, mulliganReplace: false, hidden: false);
            var captured = card;
            card.Button.OnClickCompleted += CloseKeywordTooltip;
            card.Button.OnHoldTriggered += () => OnDeckCardHeld(captured);
            _deckCards.Add(card);
        }

        LayoutRebuilder.ForceRebuildLayoutImmediate(_deckRowsContainer);
    }

    private void OnDeckCardHeld(CardItemView card)
    {
        if (card == null || !TryGetPointerPosition(out var pointerPos)) return;
        if (!card.TryGetKeywordAt(pointerPos, out var content, out var bounds)) return;
        if (_tooltipStack == null) _tooltipStack = FindAnyObjectByType<TooltipStack>(FindObjectsInactive.Include);
        if (_tooltipStack == null) return;
        _tooltipStack.OpenRoot(this, content, card.VisualRect, bounds, TooltipSide.Above);
    }

    private void RenderCards(GridState shown, IReadOnlyList<string> hand, Color teamColor, int currentMana, bool isLocalOwner, bool inMulliganStage)
    {
        string previewedUnitId = null;
        if (_gridManager.IsPreviewing && _gridManager.PreviewCommand is SummonUnitCommand summon && summon.IssuingPlayer == _gridManager.LocalSeat && isLocalOwner)
        {
            previewedUnitId = summon.UnitId;
        }

        if (_portraitPrefab == null) ResolvePortraitPrefab();

        while (_cards.Count < hand.Count)
        {
            var slotIndex = _cards.Count;
            var card = CardItemView.Create(_trayRect, _font, _portraitPrefab, _portraitSize);
            card.Button.OnPressStarted += () => OnCardPressStarted(slotIndex);
            card.Button.OnClickCompleted += () => OnCardClicked(slotIndex);
            card.Button.OnHoldTriggered += () => OnCardHeld(slotIndex);
            _cards.Add(card);
        }

        var previewHideIndex = ResolvePreviewHideIndex(hand, previewedUnitId);
        var canSelectMulligan = inMulliganStage && isLocalOwner && shown.CanMulligan(_gridManager.LocalSeat);
        var canSummonNow = !inMulliganStage && isLocalOwner && _gridManager.Player.CanAct && shown.CanSummonAny(_gridManager.LocalSeat);

        for (var i = 0; i < _cards.Count; i++)
        {
            var active = i < hand.Count;
            _cards[i].gameObject.SetActive(active);
            if (!active)
            {
                SetCardElevated(_cards[i], false);
                _cards[i].SetSpinningPortrait(false);
                continue;
            }

            var unitId = hand[i];
            _cards[i].BindUnit(unitId, shown, teamColor);
            if (inMulliganStage)
            {
                _cards[i].FitSlotToFullHeight();
            }
            else
            {
                _cards[i].RestoreHandSlotHeight();
            }

            var cost = IdRegistry<EntityConfig>.TryGet(unitId, out var config) ? config.Cost : 0;
            var playable = canSummonNow && cost <= currentMana;
            var isMulliganMarked = canSelectMulligan && _mulliganSelected.Contains(i);

            var hideForPreview = i == previewHideIndex;
            var hideForDrag = _dragging && _dragMoved && _heldIndex == i;

            _cards[i].SetVisualState(playable, isMulliganMarked, hideForPreview || hideForDrag);
        }

        if (inMulliganStage && _mulliganStage != null)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(_trayRect);
            LayoutRebuilder.ForceRebuildLayoutImmediate(_mulliganStage);
        }
        else if (!inMulliganStage)
        {
            UpdateHandTraySpacing(hand.Count);
        }
    }

    private int ResolvePreviewHideIndex(IReadOnlyList<string> hand, string previewedUnitId)
    {
        if (string.IsNullOrEmpty(previewedUnitId) || hand == null) return -1;
        if (_previewingSlotIndex >= 0 && _previewingSlotIndex < hand.Count && hand[_previewingSlotIndex] == previewedUnitId)
        {
            return _previewingSlotIndex;
        }
        if (_expandedCardIndex >= 0 && _expandedCardIndex < hand.Count && hand[_expandedCardIndex] == previewedUnitId)
        {
            return _expandedCardIndex;
        }
        for (var i = 0; i < hand.Count; i++)
        {
            if (hand[i] == previewedUnitId) return i;
        }
        return -1;
    }

    private bool IsPreviewingLocalSummon()
    {
        return !_viewingOpponent
               && _gridManager != null
               && _gridManager.IsPreviewing
               && _gridManager.PreviewCommand is SummonUnitCommand summon
               && summon.IssuingPlayer == _gridManager.LocalSeat;
    }

    private int ResolveSelectedCardIndex(IReadOnlyList<string> hand, string activeUnitId, bool inMulliganStage)
    {
        if (inMulliganStage || hand == null || hand.Count == 0) return -1;
        if (_dragging && _dragMoved) return -1;
        if (IsPreviewingLocalSummon()) return -1;
        if (_expandedCardIndex >= 0 && _expandedCardIndex < hand.Count) return _expandedCardIndex;
        if (!string.IsNullOrEmpty(activeUnitId))
        {
            for (var i = 0; i < hand.Count; i++)
            {
                if (hand[i] == activeUnitId) return i;
            }
        }
        return -1;
    }

    private void UpdateCardSlides()
    {
        if (_trayInMulliganLayout) return;

        var activeUnitId = !_viewingOpponent && _gridManager != null && _gridManager.Player != null
            ? _gridManager.Player.ActiveSummonUnitId
            : null;
        var selectedIndex = ResolveSelectedCardIndex(_shownUnitIds, activeUnitId, inMulliganStage: false);

        for (var i = 0; i < _shownUnitIds.Count && i < _cards.Count; i++)
        {
            var card = _cards[i];
            if (!card.gameObject.activeSelf) continue;

            var isExpanded = i == selectedIndex;
            var targetY = isExpanded ? card.ExpandedSlideOffset() : 0f;
            card.StepSlide(targetY, CardSlideSmoothTime);
            card.SetSpinningPortrait(isExpanded);
            SetCardElevated(card, isExpanded);
        }
    }

    private float ResolveCanvasWidth()
    {
        var canvas = GetComponentInParent<Canvas>();
        if (canvas != null && canvas.rootCanvas.transform is RectTransform canvasRect && canvasRect.rect.width > 0f)
        {
            return canvasRect.rect.width;
        }
        return Screen.width > 0 ? Screen.width : 1920f;
    }

    private void UpdateHandTraySpacing(int cardCount)
    {
        if (_trayLayout == null || _trayInMulliganLayout) return;
        var canvasWidth = ResolveCanvasWidth();
        _lastHandCanvasWidth = canvasWidth;
        var maxWidth = Mathf.Max(CardItemView.CardWidth, canvasWidth - HandHorizontalReservedWidth);
        var spacing = DefaultHandSpacing;
        if (cardCount > 1)
        {
            var needed = cardCount * CardItemView.CardWidth + (cardCount - 1) * DefaultHandSpacing;
            if (needed > maxWidth)
            {
                spacing = (maxWidth - cardCount * CardItemView.CardWidth) / (cardCount - 1);
            }
        }
        if (!Mathf.Approximately(_trayLayout.spacing, spacing))
        {
            _trayLayout.spacing = spacing;
            if (_trayRect != null)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(_trayRect);
            }
        }
    }

    private static void SetCardElevated(CardItemView card, bool elevated)
    {
        if (card == null || card.VisualRect == null) return;
        var target = card.VisualRect.gameObject;
        var canvas = target.GetComponent<Canvas>();
        if (!elevated)
        {
            if (canvas != null && canvas.overrideSorting)
            {
                canvas.overrideSorting = false;
                canvas.sortingOrder = 0;
            }
            return;
        }
        if (canvas == null)
        {
            canvas = target.AddComponent<Canvas>();
        }
        if (target.GetComponent<GraphicRaycaster>() == null)
        {
            target.AddComponent<GraphicRaycaster>();
        }
        canvas.overrideSorting = true;
        canvas.sortingOrder = ExpandedCardSortingOrder;
    }

    private void UpdateMulliganStage(GridState shown, int localSeat, bool isLocalOwner)
    {
        var showMulligan = shown.IsMulliganPhase;
        if (_mulliganOverlay != null) _mulliganOverlay.SetActive(showMulligan);
        if (!showMulligan) return;

        UpdateMulliganTimerText();

        var canMulligan = shown.CanMulligan(localSeat);
        _mulliganConfirmButton.gameObject.SetActive(canMulligan);

        if (!canMulligan)
        {
            _mulliganPromptLabel.text = "MULLIGAN COMPLETE  ·  WAITING FOR OPPONENT";
            return;
        }

        if (!isLocalOwner)
        {
            _mulliganPromptLabel.text = "SWITCH TO YOUR VIEW TO CHOOSE MULLIGAN CARDS";
            _mulliganConfirmLabel.text = _mulliganSelected.Count > 0 ? $"REPLACE {_mulliganSelected.Count}" : "KEEP HAND";
            return;
        }

        var count = _mulliganSelected.Count;
        _mulliganPromptLabel.text = count > 0
            ? $"{count} CARD{(count == 1 ? "" : "S")} MARKED TO REPLACE"
            : "CLICK CARDS TO REPLACE OR KEEP HAND";
        _mulliganConfirmLabel.text = count > 0 ? $"REPLACE {count}" : "KEEP HAND";
    }

    private void ToggleViewedPlayer()
    {
        CloseKeywordTooltip();
        EndDrag(clearHighlights: true);
        _viewingOpponent = !_viewingOpponent;
        _expandedCardIndex = -1;
        RenderShown();
    }

    private void ToggleDeckOverlay()
    {
        CloseKeywordTooltip();
        EndDrag(clearHighlights: true);
        _deckOpen = !_deckOpen;
        if (!_deckOpen && _deckOverlay != null)
        {
            _deckOverlay.SetActive(false);
        }
        RenderShown();
    }

    private void CloseDeckOverlay()
    {
        if (!_deckOpen) return;
        CloseKeywordTooltip();
        _deckOpen = false;
        if (_deckOverlay != null) _deckOverlay.SetActive(false);
        RenderShown();
    }

    private void OnConfirmMulliganClicked()
    {
        var indices = new List<int>(_mulliganSelected);
        indices.Sort();
        if (_gridManager.Player.SubmitMulligan(indices))
        {
            _mulliganSelected.Clear();
            _expandedCardIndex = -1;
        }
    }

    private void OnCardPressStarted(int slotIndex)
    {
        if (_dragging || _deckOpen || !TryGetPointerPosition(out var pointerPos)) return;
        if (_viewingOpponent) return;
        var state = _gridManager.GridState;
        if (state == null || state.IsMulliganPhase || !_gridManager.Player.CanAct) return;
        if (slotIndex < 0 || slotIndex >= _shownUnitIds.Count) return;

        var unitId = _shownUnitIds[slotIndex];
        if (!IdRegistry<EntityConfig>.TryGet(unitId, out var config)) return;
        if (state.GetCurrentMana(_gridManager.LocalSeat) < config.Cost) return;

        _heldIndex = slotIndex;
        _heldUnitId = unitId;
        _pressPoint = pointerPos;
        _dragMoved = false;
        _dragging = true;
        _previewHoverPosition = SavedUnit.Unplaced;
        _showingSummonHighlights = false;
        CreateDragPortrait(unitId, _gridManager.LocalSeat);
        CreateGhost(unitId, _gridManager.LocalSeat);
    }

    private void OnCardHeld(int slotIndex)
    {
        if (_deckOpen || _dragMoved) return;
        if (slotIndex < 0 || slotIndex >= _shownUnitIds.Count) return;
        if (_dragging)
        {
            EndDrag(clearHighlights: false);
        }
        TryOpenKeywordTooltip(slotIndex);
    }

    private void OnCardClicked(int slotIndex)
    {
        if (_dragMoved || _deckOpen || _suppressClickFrame == Time.frameCount) return;
        if (slotIndex < 0 || slotIndex >= _shownUnitIds.Count) return;

        var state = _gridManager.GridState;
        if (state == null) return;

        if (state.IsMulliganPhase)
        {
            if (_tooltipStack != null && _tooltipStack.IsOpenFor(this))
            {
                CloseKeywordTooltip();
                return;
            }
            if (!_viewingOpponent && state.CanMulligan(_gridManager.LocalSeat))
            {
                if (!_mulliganSelected.Add(slotIndex)) _mulliganSelected.Remove(slotIndex);
                RenderShown();
            }
            return;
        }

        var activeUnitId = !_viewingOpponent && _gridManager.Player != null ? _gridManager.Player.ActiveSummonUnitId : null;
        if (_tooltipStack != null && _tooltipStack.IsOpenFor(this))
        {
            CloseKeywordTooltip();
            return;
        }

        if (_viewingOpponent)
        {
            _expandedCardIndex = _expandedCardIndex == slotIndex ? -1 : slotIndex;
            RenderShown();
            return;
        }

        var unitId = _shownUnitIds[slotIndex];
        var currentSelected = ResolveSelectedCardIndex(_shownUnitIds, activeUnitId, inMulliganStage: false);
        var togglingOff = currentSelected == slotIndex;
        if (togglingOff)
        {
            _expandedCardIndex = -1;
            if (!string.IsNullOrEmpty(_gridManager.Player.ActiveSummonUnitId)) _gridManager.Player.Cancel();
            RenderShown();
            return;
        }

        var canAfford = IdRegistry<EntityConfig>.TryGet(unitId, out var config)
                        && state.GetCurrentMana(_gridManager.LocalSeat) >= config.Cost;
        if (!string.IsNullOrEmpty(_gridManager.Player.ActiveSummonUnitId))
        {
            _gridManager.Player.Cancel();
        }
        _expandedCardIndex = slotIndex;
        if (_gridManager.Player.CanAct && canAfford)
        {
            _gridManager.Player.OnSummonUnitSelected(unitId);
        }
        RenderShown();
    }

    private void CreateDragPortrait(string unitId, int seat)
    {
        if (_dragPortrait != null) Destroy(_dragPortrait.gameObject);
        if (_portraitPrefab == null) ResolvePortraitPrefab();
        if (_portraitPrefab == null) return;
        var teamColor = UIPalette.Active != null
            ? UIPalette.Active.TeamColorForSide(_gridManager.GridState.Definition.SideOf(seat), _gridManager.ViewerSide)
            : Color.white;
        var canvas = GetComponentInParent<Canvas>();
        var parent = canvas != null ? canvas.rootCanvas.transform : transform;
        _dragPortrait = Instantiate(_portraitPrefab, parent);
        var rect = (RectTransform)_dragPortrait.transform;
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(_portraitSize, _portraitSize);
        var group = _dragPortrait.GetComponent<CanvasGroup>();
        if (group == null) group = _dragPortrait.gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;
        _dragPortrait.Configure(PortraitElements.Health);
        if (_dragPortrait.Button != null) _dragPortrait.Button.enabled = false;
        _dragPortrait.BindUnit(unitId, teamColor);
        _dragPortrait.SetArmed(false);
        _dragPortrait.SetBorderOverride(DragPortraitBorder);
        _dragPortrait.gameObject.SetActive(false);
    }

    private void CreateGhost(string unitId, int seat)
    {
        if (_ghost != null) Destroy(_ghost);
        if (!IdRegistry<EntityAssets>.TryGet(unitId, out var assets) || assets.Model3D == null) return;
        var facing = _gridManager.PlacementFacing(seat);
        _ghost = Instantiate(assets.Model3D, Vector3.zero, EntityRenderer.RotationOf(facing));
        _ghost.SetActive(false);
    }

    private void UpdateDrag()
    {
        if (!TryGetPointerPosition(out var pointerPos)) return;
        if (!_dragMoved)
        {
            var threshold = EventSystem.current != null ? EventSystem.current.pixelDragThreshold : 10f;
            _dragMoved = Vector2.Distance(pointerPos, _pressPoint) > threshold;
            if (_dragMoved)
            {
                CloseKeywordTooltip();
                _expandedCardIndex = -1;
                _previewingSlotIndex = -1;
                if (!string.IsNullOrEmpty(_gridManager.Player.ActiveSummonUnitId))
                {
                    _gridManager.Player.Cancel();
                }
                ShowSummonableHighlights();
                RenderShown();
            }
        }
        if (!_dragMoved) return;

        var seat = _gridManager.LocalSeat;
        if (_gridManager.Input.CellUnderPointer() is { } cell
            && _gridManager.GridState.CanSummon(seat, _heldUnitId, cell.Position))
        {
            if (_dragPortrait != null) _dragPortrait.gameObject.SetActive(false);
            if (_ghost != null)
            {
                var preferred = _gridManager.PlacementFacing(seat);
                var facing = GridUtil.DefaultFacing(cell.Position, preferred);
                _ghost.SetActive(true);
                _ghost.transform.SetPositionAndRotation(_gridManager.Renderer.CellCenter(cell.Position), EntityRenderer.RotationOf(facing));
            }
            if (_previewHoverPosition != cell.Position.Dim1)
            {
                _previewHoverPosition = cell.Position.Dim1;
                ShowOnSummonPreview(seat, _heldUnitId, cell.Position);
            }
            return;
        }

        if (_previewHoverPosition != SavedUnit.Unplaced)
        {
            _previewHoverPosition = SavedUnit.Unplaced;
            ShowSummonableHighlights();
        }
        if (_ghost != null) _ghost.SetActive(false);
        if (_dragPortrait != null)
        {
            _dragPortrait.gameObject.SetActive(true);
            _dragPortrait.transform.SetAsLastSibling();
            _dragPortrait.transform.position = pointerPos;
        }
    }

    private void ReleaseDrag()
    {
        var moved = _dragMoved;
        var heldIndex = _heldIndex;
        var unitId = _heldUnitId;
        var seat = _gridManager.LocalSeat;
        var cell = _gridManager.Input.CellUnderPointer();
        var canDrop = moved && cell.HasValue && _gridManager.GridState.CanSummon(seat, unitId, cell.Value.Position);

        if (moved) _suppressClickFrame = Time.frameCount;
        EndDrag(clearHighlights: true);

        if (canDrop)
        {
            _expandedCardIndex = -1;
            _previewingSlotIndex = heldIndex;
            _gridManager.Player.OnSummonUnitDropped(unitId, cell.Value.Position);
        }
        else if (moved)
        {
            RenderShown();
        }
    }

    private void EndDrag(bool clearHighlights)
    {
        var hadHighlights = _showingSummonHighlights;
        _dragging = false;
        _dragMoved = false;
        _heldIndex = -1;
        _heldUnitId = null;
        _previewHoverPosition = SavedUnit.Unplaced;
        _showingSummonHighlights = false;

        if (_dragPortrait != null)
        {
            Destroy(_dragPortrait.gameObject);
            _dragPortrait = null;
        }
        if (_ghost != null)
        {
            Destroy(_ghost);
            _ghost = null;
        }
        if (clearHighlights && hadHighlights && _gridManager != null && _gridManager.Renderer != null)
        {
            if (_gridManager.Player != null && _gridManager.Player.State != null)
            {
                _gridManager.Player.State.OnEnter();
            }
            else
            {
                _gridManager.Renderer.Highlights.Clear();
            }
        }
    }

    private void ShowSummonableHighlights()
    {
        var seat = _gridManager.LocalSeat;
        var state = _gridManager.GridState;
        var origin = new GridSource(state, new GridPosition(state, 0));
        var summonable = PositionTargeting.Summon(seat, _heldUnitId).GetSelectableSteps(origin).GetPositions();
        var highlights = _gridManager.Renderer.Highlights;
        highlights.Clear();
        if (summonable.Count > 0) highlights.Highlight(summonable, HighlightType.AvailableTargets);
        _showingSummonHighlights = true;
    }

    private void ShowOnSummonPreview(int seat, string unitId, GridPosition position)
    {
        var state = _gridManager.GridState;
        var highlights = _gridManager.Renderer.Highlights;
        highlights.Clear();
        var origin = new GridSource(state, position);
        var summonable = PositionTargeting.Summon(seat, _heldUnitId).GetSelectableSteps(origin).GetPositions();
        if (summonable.Count > 0) highlights.Highlight(summonable, HighlightType.PossibleTargets);
        var preferred = _gridManager.PlacementFacing(seat);
        var facing = GridUtil.DefaultFacing(position, preferred);
        TargetingDisplay.ShowSummonEffectArea(highlights, state, seat, unitId, position, facing);
        highlights.Highlight(new HashSet<GridPosition> { position }, HighlightType.ConfirmTarget);
        _showingSummonHighlights = true;
    }

    private int ResolveViewedSeat(GridState state, int localSeat)
    {
        if (!_viewingOpponent || state.Definition.PlayerCount < 2) return localSeat;
        for (var seat = 1; seat <= state.Definition.PlayerCount; seat++)
        {
            if (seat != localSeat) return seat;
        }
        return localSeat;
    }

    private void ResolveFont()
    {
        var canvas = GetComponentInParent<Canvas>();
        if (canvas != null)
        {
            var existingText = canvas.rootCanvas.GetComponentInChildren<TMP_Text>(true);
            if (existingText != null && existingText.font != null)
            {
                _font = existingText.font;
                return;
            }
        }
        _font = TMP_Settings.defaultFontAsset;
    }

    private void ResolvePortraitPrefab()
    {
        var orderView = FindAnyObjectByType<ResolutionOrderView>(FindObjectsInactive.Include);
        if (orderView == null) return;
        _portraitPrefab = orderView.IconPrefab;
        if (orderView.IconSize > 0f) _portraitSize = orderView.IconSize;
    }

    private bool TryOpenKeywordTooltip(int slotIndex)
    {
        if (!TryGetPointerPosition(out var pointerPos) || slotIndex < 0 || slotIndex >= _cards.Count) return false;
        var card = _cards[slotIndex];
        if (!card.TryGetKeywordAt(pointerPos, out var content, out var bounds)) return false;
        if (_tooltipStack == null) _tooltipStack = FindAnyObjectByType<TooltipStack>(FindObjectsInactive.Include);
        if (_tooltipStack == null) return false;
        _tooltipStack.OpenRoot(this, content, card.VisualRect, bounds, TooltipSide.Above);
        return true;
    }

    private void CloseKeywordTooltip()
    {
        if (_tooltipStack != null) _tooltipStack.Close(this);
    }

    private void BuildLayout()
    {
        _rootPanel = new GameObject("CardHandRoot", typeof(RectTransform));
        var rootRect = (RectTransform)_rootPanel.transform;
        rootRect.SetParent(transform, false);
        rootRect.anchorMin = Vector2.zero;
        rootRect.anchorMax = Vector2.one;
        rootRect.offsetMin = Vector2.zero;
        rootRect.offsetMax = Vector2.zero;

        BuildEntityPreviewHost(rootRect);
        BuildCardTray(rootRect);
        BuildMulliganOverlay(rootRect);
        BuildBottomRightControls(rootRect);
        BuildDeckOverlay(rootRect);
        _rootPanel.SetActive(false);
    }

    private void BuildEntityPreviewHost(RectTransform parent)
    {
        var stackObj = new GameObject("EntityPreviewStack", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        _entityPreviewStack = (RectTransform)stackObj.transform;
        _entityPreviewStack.SetParent(parent, false);
        _entityPreviewStack.anchorMin = new Vector2(0f, 1f);
        _entityPreviewStack.anchorMax = new Vector2(0f, 1f);
        _entityPreviewStack.pivot = new Vector2(0f, 1f);
        _entityPreviewStack.anchoredPosition = new Vector2(160f, -16f);

        var stackLayout = stackObj.GetComponent<VerticalLayoutGroup>();
        stackLayout.spacing = 10f;
        stackLayout.childAlignment = TextAnchor.UpperLeft;
        stackLayout.childControlWidth = false;
        stackLayout.childControlHeight = false;
        stackLayout.childForceExpandWidth = false;
        stackLayout.childForceExpandHeight = false;

        var stackFitter = stackObj.GetComponent<ContentSizeFitter>();
        stackFitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        stackFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        _entityPreviewHost = new GameObject("EntityCardPreview", typeof(RectTransform), typeof(LayoutElement));
        var hostRect = (RectTransform)_entityPreviewHost.transform;
        hostRect.SetParent(_entityPreviewStack, false);
        hostRect.anchorMin = new Vector2(0f, 1f);
        hostRect.anchorMax = new Vector2(0f, 1f);
        hostRect.pivot = new Vector2(0f, 1f);
        hostRect.anchoredPosition = Vector2.zero;
        hostRect.sizeDelta = new Vector2(CardItemView.CardWidth, CardItemView.RestingPeekHeight);
        var hostElem = _entityPreviewHost.GetComponent<LayoutElement>();
        hostElem.minWidth = CardItemView.CardWidth;
        hostElem.preferredWidth = CardItemView.CardWidth;
        hostElem.minHeight = CardItemView.RestingPeekHeight;
        hostElem.preferredHeight = CardItemView.RestingPeekHeight;
        _entityPreviewHost.SetActive(false);

        var terrainObj = new GameObject("TerrainPreviewHost", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter));
        _terrainPreviewHost = (RectTransform)terrainObj.transform;
        _terrainPreviewHost.SetParent(_entityPreviewStack, false);
        var terrainLayout = terrainObj.GetComponent<HorizontalLayoutGroup>();
        terrainLayout.childAlignment = TextAnchor.UpperLeft;
        terrainLayout.childControlWidth = false;
        terrainLayout.childControlHeight = false;
        terrainLayout.childForceExpandWidth = false;
        terrainLayout.childForceExpandHeight = false;
        var terrainFitter = terrainObj.GetComponent<ContentSizeFitter>();
        terrainFitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        terrainFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
    }

    private void BuildMulliganOverlay(RectTransform parent)
    {
        _mulliganOverlay = new GameObject("MulliganOverlay", typeof(RectTransform));
        var overlayRect = (RectTransform)_mulliganOverlay.transform;
        overlayRect.SetParent(parent, false);
        overlayRect.anchorMin = Vector2.zero;
        overlayRect.anchorMax = Vector2.one;
        overlayRect.offsetMin = Vector2.zero;
        overlayRect.offsetMax = Vector2.zero;

        var scrimObj = new GameObject("Scrim", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var scrimRect = (RectTransform)scrimObj.transform;
        scrimRect.SetParent(overlayRect, false);
        scrimRect.anchorMin = Vector2.zero;
        scrimRect.anchorMax = Vector2.one;
        scrimRect.offsetMin = Vector2.zero;
        scrimRect.offsetMax = Vector2.zero;
        var scrimImg = scrimObj.GetComponent<Image>();
        scrimImg.color = MulliganScrimFill;
        scrimImg.raycastTarget = false;

        var stageObj = new GameObject("MulliganStage", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        _mulliganStage = (RectTransform)stageObj.transform;
        _mulliganStage.SetParent(overlayRect, false);
        _mulliganStage.anchorMin = new Vector2(0.5f, 0.5f);
        _mulliganStage.anchorMax = new Vector2(0.5f, 0.5f);
        _mulliganStage.pivot = new Vector2(0.5f, 0.5f);
        _mulliganStage.anchoredPosition = new Vector2(0f, 12f);

        var stageLayout = stageObj.GetComponent<VerticalLayoutGroup>();
        stageLayout.spacing = 22f;
        stageLayout.childAlignment = TextAnchor.MiddleCenter;
        stageLayout.childControlWidth = false;
        stageLayout.childControlHeight = false;
        stageLayout.childForceExpandWidth = false;
        stageLayout.childForceExpandHeight = false;

        var stageFitter = stageObj.GetComponent<ContentSizeFitter>();
        stageFitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        stageFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var headerObj = new GameObject(
            "MulliganHeader",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(UnityEngine.UI.Outline),
            typeof(HorizontalLayoutGroup),
            typeof(ContentSizeFitter));
        headerObj.transform.SetParent(_mulliganStage, false);

        var headerImg = headerObj.GetComponent<Image>();
        headerImg.color = MulliganHeaderFill;
        headerImg.raycastTarget = false;

        var headerOutline = headerObj.GetComponent<UnityEngine.UI.Outline>();
        headerOutline.effectColor = MulliganHeaderBorder;
        headerOutline.effectDistance = new Vector2(2f, -2f);

        var headerLayout = headerObj.GetComponent<HorizontalLayoutGroup>();
        headerLayout.padding = new RectOffset(22, 22, 10, 10);
        headerLayout.spacing = 16f;
        headerLayout.childAlignment = TextAnchor.MiddleCenter;
        headerLayout.childControlWidth = true;
        headerLayout.childControlHeight = true;
        headerLayout.childForceExpandWidth = false;
        headerLayout.childForceExpandHeight = false;

        var headerFitter = headerObj.GetComponent<ContentSizeFitter>();
        headerFitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        headerFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var titleObj = new GameObject("Title", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        titleObj.transform.SetParent(headerObj.transform, false);
        var titleText = titleObj.GetComponent<TextMeshProUGUI>();
        if (_font != null) titleText.font = _font;
        titleText.text = "MULLIGAN";
        titleText.fontSize = 24f;
        titleText.fontStyle = FontStyles.Bold;
        titleText.color = Color.white;
        titleText.textWrappingMode = TextWrappingModes.NoWrap;
        titleText.raycastTarget = false;

        var promptObj = new GameObject("Prompt", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        promptObj.transform.SetParent(headerObj.transform, false);
        _mulliganPromptLabel = promptObj.GetComponent<TextMeshProUGUI>();
        if (_font != null) _mulliganPromptLabel.font = _font;
        _mulliganPromptLabel.fontSize = 18f;
        _mulliganPromptLabel.fontStyle = FontStyles.Bold;
        _mulliganPromptLabel.color = MutedText;
        _mulliganPromptLabel.textWrappingMode = TextWrappingModes.NoWrap;
        _mulliganPromptLabel.raycastTarget = false;

        var timerObj = new GameObject("Timer", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        timerObj.transform.SetParent(headerObj.transform, false);
        _mulliganTimerLabel = timerObj.GetComponent<TextMeshProUGUI>();
        if (_font != null) _mulliganTimerLabel.font = _font;
        _mulliganTimerLabel.text = "00:30";
        _mulliganTimerLabel.fontSize = 24f;
        _mulliganTimerLabel.fontStyle = FontStyles.Bold;
        _mulliganTimerLabel.color = MulliganTimerNormal;
        _mulliganTimerLabel.textWrappingMode = TextWrappingModes.NoWrap;
        _mulliganTimerLabel.raycastTarget = false;

        var (_btn, _lbl) = CreateButton(_mulliganStage, "MulliganConfirm", "KEEP HAND", MulliganButtonFill, MulliganButtonBorder, 20f, 28, 12);
        _mulliganConfirmButton = _btn;
        _mulliganConfirmLabel = _lbl;
        _mulliganConfirmButton.OnClickCompleted += OnConfirmMulliganClicked;

        _mulliganOverlay.SetActive(false);
    }

    private void BuildBottomRightControls(RectTransform parent)
    {
        var clusterObj = new GameObject("BottomRightControls", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        var clusterRect = (RectTransform)clusterObj.transform;
        clusterRect.SetParent(parent, false);
        clusterRect.anchorMin = new Vector2(1f, 0f);
        clusterRect.anchorMax = new Vector2(1f, 0f);
        clusterRect.pivot = new Vector2(1f, 0f);
        clusterRect.anchoredPosition = new Vector2(-16f, 16f);

        var clusterLayout = clusterObj.GetComponent<VerticalLayoutGroup>();
        clusterLayout.spacing = 10f;
        clusterLayout.childAlignment = TextAnchor.LowerRight;
        clusterLayout.childControlWidth = false;
        clusterLayout.childControlHeight = false;
        clusterLayout.childForceExpandWidth = false;
        clusterLayout.childForceExpandHeight = false;

        var clusterFitter = clusterObj.GetComponent<ContentSizeFitter>();
        clusterFitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        clusterFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        BuildSwapViewButton(clusterRect);
        BuildDeckButton(clusterRect);
    }

    private void BuildSwapViewButton(RectTransform parent)
    {
        var btnObj = new GameObject(
            "SwapPlayerView",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(UISdfGraphic),
            typeof(InteractableUI));
        var btnRect = (RectTransform)btnObj.transform;
        btnRect.SetParent(parent, false);
        btnRect.sizeDelta = new Vector2(54f, 46f);

        _swapViewGraphic = btnObj.GetComponent<UISdfGraphic>();
        _swapViewGraphic.Configure(SwapButtonFill, SwapButtonBorder, 1.5f);
        _swapViewGraphic.raycastTarget = true;

        var accentObj = new GameObject("Accent", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var accentRect = (RectTransform)accentObj.transform;
        accentRect.SetParent(btnRect, false);
        accentRect.anchorMin = new Vector2(0f, 0f);
        accentRect.anchorMax = new Vector2(0f, 1f);
        accentRect.pivot = new Vector2(0f, 0.5f);
        accentRect.anchoredPosition = Vector2.zero;
        accentRect.sizeDelta = new Vector2(5f, 0f);
        _swapViewAccent = accentObj.GetComponent<Image>();
        _swapViewAccent.color = Color.white;
        _swapViewAccent.raycastTarget = false;

        var labelObj = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        var labelRect = (RectTransform)labelObj.transform;
        labelRect.SetParent(btnRect, false);
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = new Vector2(6f, 0f);
        labelRect.offsetMax = new Vector2(-2f, 0f);

        _swapViewLabel = labelObj.GetComponent<TextMeshProUGUI>();
        if (_font != null) _swapViewLabel.font = _font;
        _swapViewLabel.text = "⇄";
        _swapViewLabel.fontSize = 26f;
        _swapViewLabel.fontStyle = FontStyles.Bold;
        _swapViewLabel.color = Color.white;
        _swapViewLabel.alignment = TextAlignmentOptions.Center;
        _swapViewLabel.textWrappingMode = TextWrappingModes.NoWrap;
        _swapViewLabel.raycastTarget = false;

        _swapViewButton = btnObj.GetComponent<InteractableUI>();
        _swapViewButton.OnClickCompleted += ToggleViewedPlayer;
    }

    private void BuildDeckButton(RectTransform parent)
    {
        var slotObj = new GameObject("DeckSlot", typeof(RectTransform));
        var slotRect = (RectTransform)slotObj.transform;
        slotRect.SetParent(parent, false);
        slotRect.sizeDelta = new Vector2(152f, 136f);

        var backCard = new GameObject("DeckBack", typeof(RectTransform), typeof(CanvasRenderer), typeof(UISdfGraphic));
        var backRect = (RectTransform)backCard.transform;
        backRect.SetParent(slotRect, false);
        backRect.anchorMin = Vector2.zero;
        backRect.anchorMax = Vector2.one;
        backRect.offsetMin = new Vector2(6f, 6f);
        backRect.offsetMax = Vector2.zero;
        var backGraphic = backCard.GetComponent<UISdfGraphic>();
        backGraphic.Configure(DeckStackBackFill, DeckCardBorder, 1.5f);
        backGraphic.raycastTarget = false;

        var frontObj = new GameObject(
            "DeckButton",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(UISdfGraphic),
            typeof(InteractableUI));
        var frontRect = (RectTransform)frontObj.transform;
        frontRect.SetParent(slotRect, false);
        frontRect.anchorMin = Vector2.zero;
        frontRect.anchorMax = Vector2.one;
        frontRect.offsetMin = Vector2.zero;
        frontRect.offsetMax = new Vector2(-6f, -6f);

        var frontGraphic = frontObj.GetComponent<UISdfGraphic>();
        frontGraphic.Configure(DeckCardFill, DeckCardBorder, 1.5f);
        frontGraphic.raycastTarget = true;

        var accentObj = new GameObject("Accent", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var accentRect = (RectTransform)accentObj.transform;
        accentRect.SetParent(frontRect, false);
        accentRect.anchorMin = new Vector2(0f, 1f);
        accentRect.anchorMax = new Vector2(1f, 1f);
        accentRect.pivot = new Vector2(0.5f, 1f);
        accentRect.anchoredPosition = Vector2.zero;
        accentRect.sizeDelta = new Vector2(0f, 6f);
        _deckAccent = accentObj.GetComponent<Image>();
        _deckAccent.color = Color.white;
        _deckAccent.raycastTarget = false;

        var ownerObj = new GameObject("Owner", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        var ownerRect = (RectTransform)ownerObj.transform;
        ownerRect.SetParent(frontRect, false);
        ownerRect.anchorMin = new Vector2(0f, 1f);
        ownerRect.anchorMax = new Vector2(1f, 1f);
        ownerRect.pivot = new Vector2(0.5f, 1f);
        ownerRect.anchoredPosition = new Vector2(0f, -12f);
        ownerRect.sizeDelta = new Vector2(-12f, 24f);
        _deckOwnerLabel = ownerObj.GetComponent<TextMeshProUGUI>();
        if (_font != null) _deckOwnerLabel.font = _font;
        _deckOwnerLabel.text = "YOUR DECK";
        _deckOwnerLabel.fontSize = 16f;
        _deckOwnerLabel.fontStyle = FontStyles.Bold;
        _deckOwnerLabel.color = MutedText;
        _deckOwnerLabel.alignment = TextAlignmentOptions.Center;
        _deckOwnerLabel.raycastTarget = false;

        var countObj = new GameObject("Count", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        var countRect = (RectTransform)countObj.transform;
        countRect.SetParent(frontRect, false);
        countRect.anchorMin = new Vector2(0f, 0.5f);
        countRect.anchorMax = new Vector2(1f, 0.5f);
        countRect.pivot = new Vector2(0.5f, 0.5f);
        countRect.anchoredPosition = new Vector2(0f, -12f);
        countRect.sizeDelta = new Vector2(-12f, 60f);
        _deckCountLabel = countObj.GetComponent<TextMeshProUGUI>();
        if (_font != null) _deckCountLabel.font = _font;
        _deckCountLabel.text = "0";
        _deckCountLabel.fontSize = 48f;
        _deckCountLabel.fontStyle = FontStyles.Bold;
        _deckCountLabel.color = Color.white;
        _deckCountLabel.alignment = TextAlignmentOptions.Center;
        _deckCountLabel.raycastTarget = false;

        _deckButton = frontObj.GetComponent<InteractableUI>();
        _deckButton.OnClickCompleted += ToggleDeckOverlay;
    }

    private void BuildDeckOverlay(RectTransform parent)
    {
        _deckOverlay = new GameObject("DeckOverlay", typeof(RectTransform));
        var overlayRect = (RectTransform)_deckOverlay.transform;
        overlayRect.SetParent(parent, false);
        overlayRect.anchorMin = Vector2.zero;
        overlayRect.anchorMax = Vector2.one;
        overlayRect.offsetMin = Vector2.zero;
        overlayRect.offsetMax = Vector2.zero;

        var backdropObj = new GameObject("Backdrop", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(InteractableUI));
        var backdropRect = (RectTransform)backdropObj.transform;
        backdropRect.SetParent(overlayRect, false);
        backdropRect.anchorMin = Vector2.zero;
        backdropRect.anchorMax = Vector2.one;
        backdropRect.offsetMin = Vector2.zero;
        backdropRect.offsetMax = Vector2.zero;
        var backdropImg = backdropObj.GetComponent<Image>();
        backdropImg.color = DeckOverlayBackdrop;
        backdropImg.raycastTarget = true;
        _deckBackdropButton = backdropObj.GetComponent<InteractableUI>();
        _deckBackdropButton.OnClickCompleted += CloseDeckOverlay;

        var modalObj = new GameObject("Modal", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(UnityEngine.UI.Outline));
        var modalRect = (RectTransform)modalObj.transform;
        modalRect.SetParent(overlayRect, false);
        modalRect.anchorMin = new Vector2(0.5f, 0.5f);
        modalRect.anchorMax = new Vector2(0.5f, 0.5f);
        modalRect.pivot = new Vector2(0.5f, 0.5f);
        modalRect.anchoredPosition = Vector2.zero;
        modalRect.sizeDelta = new Vector2(980f, 680f);

        var modalImg = modalObj.GetComponent<Image>();
        modalImg.color = DeckModalFill;
        modalImg.raycastTarget = true;

        var modalOutline = modalObj.GetComponent<UnityEngine.UI.Outline>();
        modalOutline.effectColor = DeckModalBorder;
        modalOutline.effectDistance = new Vector2(2f, -2f);

        var headerObj = new GameObject("Header", typeof(RectTransform));
        var headerRect = (RectTransform)headerObj.transform;
        headerRect.SetParent(modalRect, false);
        headerRect.anchorMin = new Vector2(0f, 1f);
        headerRect.anchorMax = new Vector2(1f, 1f);
        headerRect.pivot = new Vector2(0.5f, 1f);
        headerRect.anchoredPosition = Vector2.zero;
        headerRect.sizeDelta = new Vector2(0f, 58f);

        var accentObj = new GameObject("Accent", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var accentRect = (RectTransform)accentObj.transform;
        accentRect.SetParent(headerRect, false);
        accentRect.anchorMin = new Vector2(0f, 0.5f);
        accentRect.anchorMax = new Vector2(0f, 0.5f);
        accentRect.pivot = new Vector2(0f, 0.5f);
        accentRect.anchoredPosition = new Vector2(18f, 0f);
        accentRect.sizeDelta = new Vector2(7f, 28f);
        _deckModalAccent = accentObj.GetComponent<Image>();
        _deckModalAccent.color = Color.white;
        _deckModalAccent.raycastTarget = false;

        var titleObj = new GameObject("Title", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        var titleRect = (RectTransform)titleObj.transform;
        titleRect.SetParent(headerRect, false);
        titleRect.anchorMin = new Vector2(0f, 0f);
        titleRect.anchorMax = new Vector2(1f, 1f);
        titleRect.offsetMin = new Vector2(36f, 0f);
        titleRect.offsetMax = new Vector2(-120f, 0f);
        _deckModalTitle = titleObj.GetComponent<TextMeshProUGUI>();
        if (_font != null) _deckModalTitle.font = _font;
        _deckModalTitle.text = "YOUR DECK";
        _deckModalTitle.fontSize = 22f;
        _deckModalTitle.fontStyle = FontStyles.Bold;
        _deckModalTitle.color = Color.white;
        _deckModalTitle.alignment = TextAlignmentOptions.MidlineLeft;
        _deckModalTitle.raycastTarget = false;

        var (closeBtn, _) = CreateButton(headerRect, "CloseDeck", "CLOSE", SwapButtonFill, SwapButtonBorder, 16f, 14, 6);
        _deckCloseButton = closeBtn;
        var closeRect = (RectTransform)closeBtn.transform;
        closeRect.anchorMin = new Vector2(1f, 0.5f);
        closeRect.anchorMax = new Vector2(1f, 0.5f);
        closeRect.pivot = new Vector2(1f, 0.5f);
        closeRect.anchoredPosition = new Vector2(-16f, 0f);
        _deckCloseButton.OnClickCompleted += CloseDeckOverlay;

        var scrollObj = new GameObject("Scroll", typeof(RectTransform), typeof(RectMask2D), typeof(ScrollRect), typeof(CanvasRenderer), typeof(Image));
        var scrollRectTransform = (RectTransform)scrollObj.transform;
        scrollRectTransform.SetParent(modalRect, false);
        scrollRectTransform.anchorMin = Vector2.zero;
        scrollRectTransform.anchorMax = Vector2.one;
        scrollRectTransform.offsetMin = new Vector2(16f, 16f);
        scrollRectTransform.offsetMax = new Vector2(-16f, -64f);
        var scrollBg = scrollObj.GetComponent<Image>();
        scrollBg.color = new Color32(0, 0, 0, 0);
        scrollBg.raycastTarget = true;

        var contentObj = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        _deckRowsContainer = (RectTransform)contentObj.transform;
        _deckRowsContainer.SetParent(scrollRectTransform, false);
        _deckRowsContainer.anchorMin = new Vector2(0f, 1f);
        _deckRowsContainer.anchorMax = new Vector2(1f, 1f);
        _deckRowsContainer.pivot = new Vector2(0.5f, 1f);
        _deckRowsContainer.anchoredPosition = Vector2.zero;
        _deckRowsContainer.sizeDelta = Vector2.zero;

        var contentLayout = contentObj.GetComponent<VerticalLayoutGroup>();
        contentLayout.padding = new RectOffset(8, 8, 8, 16);
        contentLayout.spacing = 16f;
        contentLayout.childAlignment = TextAnchor.UpperCenter;
        contentLayout.childControlWidth = true;
        contentLayout.childControlHeight = true;
        contentLayout.childForceExpandWidth = true;
        contentLayout.childForceExpandHeight = false;

        var contentFitter = contentObj.GetComponent<ContentSizeFitter>();
        contentFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        contentFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var scroll = scrollObj.GetComponent<ScrollRect>();
        scroll.content = _deckRowsContainer;
        scroll.viewport = scrollRectTransform;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.scrollSensitivity = 36f;
        scroll.movementType = ScrollRect.MovementType.Clamped;

        _deckEmptyLabel = new GameObject("EmptyLabel", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        var emptyRect = (RectTransform)_deckEmptyLabel.transform;
        emptyRect.SetParent(scrollRectTransform, false);
        emptyRect.anchorMin = Vector2.zero;
        emptyRect.anchorMax = Vector2.one;
        emptyRect.offsetMin = Vector2.zero;
        emptyRect.offsetMax = Vector2.zero;
        var emptyText = _deckEmptyLabel.GetComponent<TextMeshProUGUI>();
        if (_font != null) emptyText.font = _font;
        emptyText.text = "NO CARDS REMAINING IN DECK";
        emptyText.fontSize = 22f;
        emptyText.fontStyle = FontStyles.Bold;
        emptyText.color = MutedText;
        emptyText.alignment = TextAlignmentOptions.Center;
        emptyText.raycastTarget = false;
        _deckEmptyLabel.SetActive(false);

        _deckOverlay.SetActive(false);
    }

    private void BuildCardTray(RectTransform parent)
    {
        var trayObj = new GameObject(
            "CardTray",
            typeof(RectTransform),
            typeof(HorizontalLayoutGroup),
            typeof(ContentSizeFitter));
        _trayRect = (RectTransform)trayObj.transform;
        _trayRect.SetParent(parent, false);
        _trayRect.anchorMin = new Vector2(0.5f, 0f);
        _trayRect.anchorMax = new Vector2(0.5f, 0f);
        _trayRect.pivot = new Vector2(0.5f, 0f);
        _trayRect.anchoredPosition = Vector2.zero;

        _trayLayout = trayObj.GetComponent<HorizontalLayoutGroup>();
        _trayLayout.spacing = 12f;
        _trayLayout.childAlignment = TextAnchor.LowerCenter;
        _trayLayout.childControlWidth = false;
        _trayLayout.childControlHeight = false;
        _trayLayout.childForceExpandWidth = false;
        _trayLayout.childForceExpandHeight = false;

        var fitter = trayObj.GetComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
    }

    private (InteractableUI Button, TMP_Text Label) CreateButton(
        Transform parent,
        string name,
        string text,
        Color32 fill,
        Color32 border,
        float fontSize,
        int padX,
        int padY)
    {
        var btnObj = new GameObject(
            name,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(UISdfGraphic),
            typeof(HorizontalLayoutGroup),
            typeof(ContentSizeFitter),
            typeof(InteractableUI));
        btnObj.transform.SetParent(parent, false);

        var graphic = btnObj.GetComponent<UISdfGraphic>();
        graphic.Configure(fill, border, 1.5f);
        graphic.raycastTarget = true;

        var layout = btnObj.GetComponent<HorizontalLayoutGroup>();
        layout.padding = new RectOffset(padX, padX, padY, padY);
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        var fitter = btnObj.GetComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var textObj = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        textObj.transform.SetParent(btnObj.transform, false);
        var label = textObj.GetComponent<TextMeshProUGUI>();
        if (_font != null) label.font = _font;
        label.text = text;
        label.fontSize = fontSize;
        label.fontStyle = FontStyles.Bold;
        label.color = Color.white;
        label.alignment = TextAlignmentOptions.Center;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.raycastTarget = false;

        return (btnObj.GetComponent<InteractableUI>(), label);
    }
}
