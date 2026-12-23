using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class RosterView : StateView
{
    private const float OverflowGap = 8f;
    private const float OverflowBottomMargin = 16f;

    [SerializeField] private LayoutGroup _container;
    [SerializeField] private LayoutGroup _overflowContainer;
    [SerializeField] private GameObject _overflowPanel;
    [SerializeField] private RectTransform[] _bottomObstacles;
    [SerializeField] private InteractableUI _expandButton;
    [SerializeField] private RectTransform _expandArrow;
    [SerializeField] private InteractableUI _refreshButton;
    [SerializeField] private Image _refreshBorder;
    [SerializeField] private Image _refreshIcon;
    [SerializeField] private SquarePortrait _iconPrefab;
    [SerializeField] private PortraitElements _iconElements = PortraitElements.Health;
    [SerializeField] private GridPalette _palette;
    [SerializeField] private UIPalette _uiPalette;
    [SerializeField] private int _playerSeat;
    [SerializeField] private int _summonWindow = 3;
    [SerializeField] private bool _allowReorder;
    [SerializeField] private float _slideSmoothTime = 0.15f;

    private readonly List<SquarePortrait> _activeIcons = new();
    private readonly List<SquarePortrait> _overflowIcons = new();
    private readonly List<string> _rosterUnitIds = new();
    private readonly Dictionary<SquarePortrait, Vector2> _slideVelocities = new();
    private int _handCount;
    private int _reserveCount;
    private Vector2 _lastCanvasSize;
    private bool _hadReserves;
    private bool _expanded;
    private bool _dragging;
    private bool _dragMoved;
    private int _heldIndex = -1;
    private string _heldUnitId;
    private Vector2 _pressPoint;
    private SquarePortrait _dragSourceCard;
    private SquarePortrait _dragPortrait;
    private GameObject _ghost;
    private int _dragPreviewIndex = -1;
    private int _previewHoverPosition = SavedUnit.Unplaced;
    private bool _showingSummonHighlights;

    public int SummonWindow => _summonWindow;
    public bool AllowReorder => _allowReorder;

    public void SetSummonWindow(int count)
    {
        var clamped = Mathf.Max(0, count);
        if (_summonWindow == clamped) return;
        _summonWindow = clamped;
        RenderShown();
    }

    public void SetAllowReorder(bool allow)
    {
        if (_allowReorder == allow) return;
        _allowReorder = allow;
        if (!_allowReorder && _dragging && !IsHeldInSummonWindow()) EndDrag(clearHighlights: true);
    }

    protected override void OnGameStarted()
    {
        _gridManager.Player.TargetingChanged += RenderShown;
        _gridManager.StateChanged += OnStateChanged;
        if (_expandButton != null) _expandButton.OnClickCompleted += ToggleExpand;
        if (_refreshButton != null) _refreshButton.OnClickCompleted += OnRefreshClicked;
        ApplyExpandState();
        base.OnGameStarted();
    }

    private void OnDisable()
    {
        EndDrag(clearHighlights: false);
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        EndDrag(clearHighlights: false);
        if (_expandButton != null) _expandButton.OnClickCompleted -= ToggleExpand;
        if (_refreshButton != null) _refreshButton.OnClickCompleted -= OnRefreshClicked;
        if (_gridManager != null)
        {
            _gridManager.StateChanged -= OnStateChanged;
            if (_gridManager.Player != null)
            {
                _gridManager.Player.TargetingChanged -= RenderShown;
            }
        }
    }

    private void OnStateChanged()
    {
        if (_dragging) EndDrag(clearHighlights: false);
    }

    private void Update()
    {
        UpdateOverflowLayoutForScreenSize();
        if (_dragging)
        {
            if (Pointer.current == null || ResolveSeat() != _gridManager.LocalSeat || !_gridManager.Player.CanAct)
            {
                EndDrag(clearHighlights: true);
            }
            else
            {
                UpdateDrag();
                if (Pointer.current.press.wasReleasedThisFrame || !Pointer.current.press.isPressed) ReleaseDrag();
            }
        }
        UpdateSlide();
    }

    protected override void Render(GridState shown)
    {
        var visible = shown.Definition.RosterMode && !shown.Definition.CardManaMode;
        if (_container != null) _container.gameObject.SetActive(visible);
        var railFill = transform.Find("Fill");
        if (railFill != null) railFill.gameObject.SetActive(visible);
        if (!visible)
        {
            EndDrag(clearHighlights: false);
            if (_overflowPanel != null) _overflowPanel.SetActive(false);
            if (_expandButton != null) _expandButton.gameObject.SetActive(false);
            if (_refreshButton != null) _refreshButton.gameObject.SetActive(false);
            return;
        }

        if (shown.Definition.ActiveRosterSize > 0) _summonWindow = shown.Definition.ActiveRosterSize;
        ResizeActiveRail(_summonWindow);

        var seat = ResolveSeat();
        var hand = shown.GetHand(seat);
        var reserves = shown.GetReserves(seat);
        var isLocalOwner = seat == _gridManager.LocalSeat;
        var activeUnitId = isLocalOwner ? _gridManager.Player.ActiveSummonUnitId : null;
        var inspectedUnitId = _gridManager.Player.InspectedRosterSeat == seat ? _gridManager.Player.InspectedRosterUnitId : null;
        string previewedUnitId = null;
        if (_gridManager.IsPreviewing && _gridManager.PreviewCommand is SummonUnitCommand summon && summon.IssuingPlayer == seat)
        {
            previewedUnitId = summon.UnitId;
        }
        var teamColor = Color.white;
        if (_uiPalette != null)
        {
            teamColor = _uiPalette.TeamColorForSide(shown.Definition.SideOf(seat), _gridManager.ViewerSide);
        }

        _rosterUnitIds.Clear();
        for (var i = 0; i < hand.Count; i++) _rosterUnitIds.Add(hand[i]);
        for (var i = 0; i < reserves.Count; i++) _rosterUnitIds.Add(reserves[i]);
        _handCount = hand.Count;

        var activeSelectedId = activeUnitId ?? inspectedUnitId;
        RenderSlotGroup(_activeIcons, _container, hand, 0, hand.Count, teamColor, activeSelectedId, previewedUnitId, true, false);
        if (_overflowContainer != null)
        {
            RenderSlotGroup(_overflowIcons, _overflowContainer, reserves, 0, reserves.Count, teamColor, inspectedUnitId, null, true, true);
        }

        _reserveCount = reserves.Count;
        if (reserves.Count > 0)
        {
            LayoutOverflowPanel();
        }
        else
        {
            _expanded = false;
        }
        _hadReserves = reserves.Count > 0;
        if (_expandButton != null) _expandButton.gameObject.SetActive(reserves.Count > 0);
        ApplyExpandState();
        RenderRefreshButton(shown, seat, isLocalOwner);
    }

    private void RenderRefreshButton(GridState shown, int seat, bool isLocalOwner)
    {
        if (_refreshButton == null) return;
        _refreshButton.gameObject.SetActive(isLocalOwner);
        if (!isLocalOwner) return;

        var canRefresh = _gridManager.Player.CanAct && shown.CanRefresh(seat);
        var isFree = shown.HasFreeRefresh(seat);
        Color tint;
        if (_uiPalette != null)
        {
            tint = canRefresh ? _uiPalette.SelectedText : _uiPalette.UnselectedText;
        }
        else
        {
            tint = canRefresh ? Color.white : Color.gray;
        }
        if (_refreshIcon != null) _refreshIcon.color = tint;
        if (_refreshBorder == null) return;
        if (isFree)
        {
            var freeColor = _uiPalette != null ? _uiPalette.ActionActive : Color.yellow;
            if (!canRefresh) freeColor.a = tint.a;
            _refreshBorder.color = freeColor;
        }
        else
        {
            _refreshBorder.color = tint;
        }
    }

    private void OnRefreshClicked()
    {
        var seat = ResolveSeat();
        if (seat != _gridManager.LocalSeat) return;
        _gridManager.Player.RefreshHand();
    }

    private void ResizeActiveRail(int slots)
    {
        PortraitRailUtil.ResizeRailHeight((RectTransform)transform, _container, slots);
    }

    private void RenderSlotGroup(
        List<SquarePortrait> icons,
        LayoutGroup container,
        IReadOnlyList<string> roster,
        int startIndex,
        int count,
        Color teamColor,
        string activeUnitId,
        string hiddenUnitId,
        bool canSummon,
        bool locked)
    {
        if (container == null) return;

        while (icons.Count < count)
        {
            var slotIndex = icons.Count;
            var isOverflow = locked;
            var portrait = Instantiate(_iconPrefab, container.transform);
            portrait.Configure(_iconElements);
            portrait.Button.OnPressStarted += () => BeginCardPress(isOverflow, slotIndex);
            if (isOverflow)
            {
                portrait.Button.OnClickCompleted += () => OnBackupCardClicked(slotIndex);
            }
            else
            {
                portrait.Button.OnClickCompleted += () => OnActiveCardClicked(slotIndex);
            }
            icons.Add(portrait);
        }

        var armedAssigned = false;
        var hiddenAssigned = false;
        for (var i = 0; i < icons.Count; i++)
        {
            var active = i < count;
            icons[i].gameObject.SetActive(active);
            if (!active) continue;

            var unitId = roster[startIndex + i];
            icons[i].BindUnit(unitId, teamColor);

            var isArmed = canSummon && !armedAssigned && activeUnitId == unitId;
            if (isArmed) armedAssigned = true;
            icons[i].SetArmed(isArmed);
            if (_palette != null)
            {
                Color? border = null;
                if (isArmed) border = _palette.UIColorFor(HighlightType.PositionSelected);
                icons[i].SetBorderOverride(border);
            }

            var hideForPreview = !hiddenAssigned && hiddenUnitId != null && unitId == hiddenUnitId;
            if (hideForPreview) hiddenAssigned = true;
            var hideForDrag = _dragging && _dragMoved && icons[i] == _dragSourceCard;
            icons[i].SetVisible(!hideForPreview && !hideForDrag);
        }
    }

    private void OnActiveCardClicked(int slotIndex)
    {
        var seat = ResolveSeat();
        if (seat == _gridManager.LocalSeat && _gridManager.Player.CanAct) return;
        if (slotIndex < 0 || slotIndex >= _handCount || slotIndex >= _rosterUnitIds.Count) return;
        _gridManager.Player.InspectRosterUnit(_rosterUnitIds[slotIndex], seat);
    }

    private void OnBackupCardClicked(int slotIndex)
    {
        var seat = ResolveSeat();
        if (_allowReorder && seat == _gridManager.LocalSeat && _gridManager.Player.CanAct) return;
        var rosterIndex = ActiveSlotCount() + slotIndex;
        if (rosterIndex < 0 || rosterIndex >= _rosterUnitIds.Count) return;
        _gridManager.Player.InspectRosterUnit(_rosterUnitIds[rosterIndex], seat);
    }

    private void BeginCardPress(bool isOverflow, int slotIndex)
    {
        if (_dragging || Pointer.current == null || !Pointer.current.press.isPressed) return;
        if (isOverflow && !_allowReorder) return;
        var seat = ResolveSeat();
        if (seat != _gridManager.LocalSeat || !_gridManager.Player.CanAct) return;
        var rosterIndex = isOverflow ? ActiveSlotCount() + slotIndex : slotIndex;
        if (rosterIndex < 0 || rosterIndex >= _rosterUnitIds.Count) return;

        var unitId = _rosterUnitIds[rosterIndex];
        _heldIndex = rosterIndex;
        _heldUnitId = unitId;
        _dragSourceCard = CardAt(rosterIndex);
        _pressPoint = Pointer.current.position.ReadValue();
        _dragMoved = false;
        _dragging = true;
        _dragPreviewIndex = -1;
        _previewHoverPosition = SavedUnit.Unplaced;
        _showingSummonHighlights = false;

        CreateDragPortrait(unitId, seat);
        if (!isOverflow) CreateGhost(unitId, seat);
    }

    private void CreateDragPortrait(string unitId, int seat)
    {
        if (_dragPortrait != null) Destroy(_dragPortrait.gameObject);
        var teamColor = Color.white;
        if (_uiPalette != null)
        {
            teamColor = _uiPalette.TeamColorForSide(_gridManager.GridState.Definition.SideOf(seat), _gridManager.ViewerSide);
        }
        _dragPortrait = PortraitRailUtil.CreateDragPortrait(_iconPrefab, _container, transform, _iconElements, unitId, teamColor);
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
        var pointerPos = Pointer.current.position.ReadValue();
        if (!_dragMoved)
        {
            var threshold = EventSystem.current != null ? EventSystem.current.pixelDragThreshold : 10f;
            _dragMoved = Vector2.Distance(pointerPos, _pressPoint) > threshold;
            if (_dragMoved)
            {
                if (_gridManager.Player.State is SummonPreviewState) _gridManager.Player.Cancel();
                SetSourceCardVisible(false);
                if (IsHeldInSummonWindow()) ShowSummonableHighlights();
            }
        }
        if (!_dragMoved)
        {
            _dragPreviewIndex = -1;
            if (_ghost != null) _ghost.SetActive(false);
            if (_dragPortrait != null) _dragPortrait.gameObject.SetActive(false);
            return;
        }

        var seat = ResolveSeat();
        if (IsHeldInSummonWindow()
            && _gridManager.Input.CellUnderPointer() is { } cell
            && _gridManager.GridState.CanSummon(seat, _heldUnitId, cell.Position))
        {
            _dragPreviewIndex = -1;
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
            if (IsHeldInSummonWindow()) ShowSummonableHighlights();
        }

        if (_ghost != null) _ghost.SetActive(false);
        if (_dragPortrait != null)
        {
            _dragPortrait.gameObject.SetActive(true);
            _dragPortrait.transform.SetAsLastSibling();
            _dragPortrait.transform.position = pointerPos;
        }
        _dragPreviewIndex = _allowReorder && IsPointerOverRoster(pointerPos) ? RosterDropIndex(_heldIndex, pointerPos) : -1;
    }

    private void ReleaseDrag()
    {
        var clicked = !_dragMoved;
        var heldIndex = _heldIndex;
        var heldUnitId = _heldUnitId;
        var inSummonWindow = IsHeldInSummonWindow();
        var seat = ResolveSeat();
        var pointerPos = Pointer.current.position.ReadValue();
        var cell = _gridManager.Input.CellUnderPointer();
        var canDropSummon = !clicked && inSummonWindow && cell.HasValue
                            && _gridManager.GridState.CanSummon(seat, heldUnitId, cell.Value.Position);
        var overRoster = _allowReorder && !clicked && !canDropSummon && IsPointerOverRoster(pointerPos);
        Dictionary<int, Vector3> previousPositions = null;
        if (overRoster) previousPositions = CaptureVisualPositions(heldIndex);

        EndDrag(clearHighlights: true);

        if (clicked)
        {
            if (!string.IsNullOrEmpty(heldUnitId))
            {
                if (inSummonWindow) _gridManager.Player.OnSummonUnitSelected(heldUnitId);
                else _gridManager.Player.InspectRosterUnit(heldUnitId, seat);
            }
            return;
        }

        if (canDropSummon)
        {
            _gridManager.Player.OnSummonUnitDropped(heldUnitId, cell.Value.Position);
            return;
        }

        if (overRoster)
        {
            var targetIndex = RosterDropIndex(heldIndex, pointerPos);
            if (targetIndex != heldIndex && _gridManager.Player.ReorderRoster(heldIndex, targetIndex))
            {
                ApplySlideAfterReorder(previousPositions, heldIndex, targetIndex);
            }
        }
    }

    private void EndDrag(bool clearHighlights)
    {
        var hadHighlights = _showingSummonHighlights;
        _dragging = false;
        _dragMoved = false;
        _heldIndex = -1;
        _heldUnitId = null;
        _dragPreviewIndex = -1;
        _previewHoverPosition = SavedUnit.Unplaced;
        _showingSummonHighlights = false;

        SetSourceCardVisible(true);
        _dragSourceCard = null;
        if (_ghost != null)
        {
            Destroy(_ghost);
            _ghost = null;
        }
        if (_dragPortrait != null)
        {
            Destroy(_dragPortrait.gameObject);
            _dragPortrait = null;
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
        var seat = ResolveSeat();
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
        var summonable = PositionTargeting.Summon(seat, unitId).GetSelectableSteps(origin).GetPositions();
        if (summonable.Count > 0) highlights.Highlight(summonable, HighlightType.AvailableTargets);
        var preferred = _gridManager.PlacementFacing(seat);
        var facing = GridUtil.DefaultFacing(position, preferred);
        TargetingDisplay.ShowSummonEffectArea(highlights, state, seat, unitId, position, facing);
        highlights.Highlight(new HashSet<GridPosition> { position }, HighlightType.ConfirmTarget);
        _showingSummonHighlights = true;
    }

    private bool IsHeldInSummonWindow() => _heldIndex >= 0 && _heldIndex < ActiveSlotCount();

    private int ActiveSlotCount()
    {
        if (_overflowContainer == null) return _rosterUnitIds.Count;
        return _handCount;
    }

    private SquarePortrait CardAt(int rosterIndex)
    {
        if (rosterIndex < 0 || rosterIndex >= _rosterUnitIds.Count) return null;
        var split = ActiveSlotCount();
        if (rosterIndex < split)
        {
            return rosterIndex < _activeIcons.Count ? _activeIcons[rosterIndex] : null;
        }
        var overflowIndex = rosterIndex - split;
        return overflowIndex < _overflowIcons.Count ? _overflowIcons[overflowIndex] : null;
    }

    private bool IsPointerOverRoster(Vector2 screenPoint)
    {
        if (_container != null && _container.gameObject.activeInHierarchy
            && RectTransformUtility.RectangleContainsScreenPoint((RectTransform)_container.transform, screenPoint))
        {
            return true;
        }
        if (_overflowPanel != null && _overflowPanel.activeInHierarchy
            && RectTransformUtility.RectangleContainsScreenPoint((RectTransform)_overflowPanel.transform, screenPoint))
        {
            return true;
        }
        return false;
    }

    private int RosterDropIndex(int fromIndex, Vector2 screenPoint)
    {
        var split = ActiveSlotCount();
        var inOverflow = _overflowPanel != null && _overflowPanel.activeInHierarchy
                         && RectTransformUtility.RectangleContainsScreenPoint((RectTransform)_overflowPanel.transform, screenPoint);
        var cards = inOverflow ? _overflowIcons : _activeIcons;
        var baseIndex = inOverflow ? split : 0;
        return PortraitRailUtil.DropIndexInColumn(cards, baseIndex, fromIndex, _rosterUnitIds.Count, screenPoint);
    }

    private Dictionary<int, Vector3> CaptureVisualPositions(int draggedIndex)
    {
        var positions = new Dictionary<int, Vector3>();
        for (var i = 0; i < _rosterUnitIds.Count; i++)
        {
            if (i == draggedIndex && _dragPortrait != null && _dragPortrait.gameObject.activeSelf)
            {
                positions[i] = _dragPortrait.transform.position;
                continue;
            }
            var card = CardAt(i);
            if (card != null && card.Visual != null && card.gameObject.activeInHierarchy)
            {
                positions[i] = card.Visual.position;
            }
        }
        return positions;
    }

    private void ApplySlideAfterReorder(Dictionary<int, Vector3> previousPositions, int fromIndex, int toIndex)
    {
        if (previousPositions == null) return;
        _slideVelocities.Clear();
        var settleSq = PortraitRailUtil.SlideSettlePixels * PortraitRailUtil.SlideSettlePixels;
        for (var newIndex = 0; newIndex < _rosterUnitIds.Count; newIndex++)
        {
            var oldIndex = MapNewToOldIndex(newIndex, fromIndex, toIndex);
            var card = CardAt(newIndex);
            if (card == null || card.Visual == null || !card.gameObject.activeInHierarchy) continue;
            if (!previousPositions.TryGetValue(oldIndex, out var previousWorldPos)) continue;
            var localDelta = card.transform.InverseTransformPoint(previousWorldPos);
            var offset = new Vector2(localDelta.x, localDelta.y);
            if (offset.sqrMagnitude < settleSq) continue;
            card.Visual.anchoredPosition = offset;
        }
    }

    private static int MapNewToOldIndex(int newIndex, int fromIndex, int toIndex)
    {
        if (newIndex == toIndex) return fromIndex;
        if (toIndex > fromIndex && newIndex >= fromIndex && newIndex < toIndex) return newIndex + 1;
        if (toIndex < fromIndex && newIndex > toIndex && newIndex <= fromIndex) return newIndex - 1;
        return newIndex;
    }

    private void UpdateSlide()
    {
        for (var i = 0; i < _rosterUnitIds.Count; i++)
        {
            var card = CardAt(i);
            if (card == null || card.Visual == null || !card.gameObject.activeInHierarchy) continue;
            var targetOffset = SlideTargetOffset(i, card);
            PortraitRailUtil.StepCardSlide(card, targetOffset, _slideVelocities, _slideSmoothTime);
        }
    }

    private Vector2 SlideTargetOffset(int index, SquarePortrait card)
    {
        if (!_dragging || !_dragMoved || _dragPreviewIndex < 0 || _heldIndex < 0 || index == _heldIndex)
        {
            return Vector2.zero;
        }
        var previewSlot = index;
        if (_dragPreviewIndex > _heldIndex && index > _heldIndex && index <= _dragPreviewIndex)
        {
            previewSlot = index - 1;
        }
        else if (_dragPreviewIndex < _heldIndex && index >= _dragPreviewIndex && index < _heldIndex)
        {
            previewSlot = index + 1;
        }
        if (previewSlot == index) return Vector2.zero;
        var targetCard = CardAt(previewSlot);
        if (targetCard == null || !targetCard.gameObject.activeInHierarchy) return Vector2.zero;
        var localDelta = card.transform.InverseTransformPoint(targetCard.transform.position);
        return new Vector2(localDelta.x, localDelta.y);
    }

    private void SetSourceCardVisible(bool visible)
    {
        if (_dragSourceCard != null) _dragSourceCard.SetVisible(visible);
    }

    private int ResolveSeat()
    {
        if (_playerSeat > 0) return _playerSeat;
        return _gridManager.LocalSeat;
    }

    private void ToggleExpand()
    {
        _expanded = !_expanded;
        if (_expanded) LayoutOverflowPanel();
        ApplyExpandState();
    }

    private void LayoutOverflowPanel()
    {
        if (_overflowPanel == null || _reserveCount <= 0) return;
        PortraitRailUtil.ResizeOverflowPanelToFit(
            (RectTransform)_overflowPanel.transform,
            _overflowContainer,
            _reserveCount,
            _bottomObstacles,
            OverflowBottomMargin);
    }

    private void UpdateOverflowLayoutForScreenSize()
    {
        var canvas = GetComponentInParent<Canvas>();
        if (canvas == null) return;
        var rootRect = canvas.rootCanvas.transform as RectTransform;
        if (rootRect == null) return;
        var currentSize = rootRect.rect.size;
        if (currentSize == _lastCanvasSize) return;
        _lastCanvasSize = currentSize;
        if (_reserveCount <= 0) return;
        LayoutOverflowPanel();
        ApplyExpandState();
    }

    private void ApplyExpandState()
    {
        var showOverflow = _expanded && _hadReserves;
        if (_overflowPanel != null) _overflowPanel.SetActive(showOverflow);
        var expandsLeft = ((RectTransform)transform).pivot.x > 0.5f;
        var expandRect = _expandButton != null ? (RectTransform)_expandButton.transform : null;
        var overflowRect = _overflowPanel != null ? (RectTransform)_overflowPanel.transform : null;
        PortraitRailUtil.PositionExpandButton(expandRect, overflowRect, showOverflow, expandsLeft, OverflowGap);
        if (_expandArrow != null)
        {
            var angle = showOverflow == expandsLeft ? -90f : 90f;
            _expandArrow.localRotation = Quaternion.Euler(0f, 0f, angle);
        }
    }
}
