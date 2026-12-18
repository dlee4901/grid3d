using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class RosterView : StateView
{
    private const float SlideSettlePixels = 0.5f;

    [SerializeField] private LayoutGroup _container;
    [SerializeField] private LayoutGroup _overflowContainer;
    [SerializeField] private GameObject _overflowPanel;
    [SerializeField] private InteractableUI _expandButton;
    [SerializeField] private RectTransform _expandArrow;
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

    private ScrollRect _overflowScroll;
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
        if (_overflowPanel != null) _overflowScroll = _overflowPanel.GetComponentInChildren<ScrollRect>(true);
        _gridManager.Player.TargetingChanged += RenderShown;
        _gridManager.StateChanged += OnStateChanged;
        if (_expandButton != null) _expandButton.OnClickCompleted += ToggleExpand;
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
        var visible = shown.Definition.RosterMode;
        if (_container != null) _container.gameObject.SetActive(visible);
        if (!visible)
        {
            EndDrag(clearHighlights: false);
            if (_overflowPanel != null) _overflowPanel.SetActive(false);
            if (_expandButton != null) _expandButton.gameObject.SetActive(false);
            return;
        }

        if (shown.Definition.ActiveRosterSize > 0) _summonWindow = shown.Definition.ActiveRosterSize;
        ResizeActiveRail(_summonWindow);

        var seat = ResolveSeat();
        var roster = _gridManager.GridState.GetRoster(seat);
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
        for (var i = 0; i < roster.Count; i++) _rosterUnitIds.Add(roster[i]);

        var splitCount = _overflowContainer != null
            ? Mathf.Min(_summonWindow, roster.Count)
            : roster.Count;
        var overflowCount = _overflowContainer != null
            ? Mathf.Max(0, roster.Count - splitCount)
            : 0;

        RenderSlotGroup(_activeIcons, _container, roster, 0, splitCount, teamColor, activeUnitId, previewedUnitId, isLocalOwner, false);
        if (_overflowContainer != null)
        {
            RenderSlotGroup(_overflowIcons, _overflowContainer, roster, splitCount, overflowCount, teamColor, inspectedUnitId, null, true, true);
        }

        if (_expandButton != null) _expandButton.gameObject.SetActive(overflowCount > 0);
        if (overflowCount == 0 && _expanded) _expanded = false;
        ApplyExpandState();
    }

    private void ResizeActiveRail(int slots)
    {
        if (_container is not GridLayoutGroup grid) return;
        var rail = (RectTransform)transform;
        var count = Mathf.Max(1, slots);
        var height = grid.padding.top + grid.padding.bottom + count * grid.cellSize.y + (count - 1) * grid.spacing.y;
        var size = rail.sizeDelta;
        if (!Mathf.Approximately(size.y, height)) rail.sizeDelta = new Vector2(size.x, height);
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
            if (isOverflow) portrait.Button.OnClickCompleted += () => OnBackupCardClicked(slotIndex);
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

            Sprite sprite = null;
            if (IdRegistry<EntityAssets>.TryGet(unitId, out var assets)) sprite = assets.Model2D;
            icons[i].Init(sprite);
            icons[i].SetImageColor(Color.white);

            if (IdRegistry<EntityConfig>.TryGet(unitId, out var config))
            {
                if ((_iconElements & PortraitElements.Cost) != 0) icons[i].SetCost(config.Cost);
                var hasHealth = config.Health > 0;
                icons[i].SetHealthVisible(hasHealth);
                if (hasHealth)
                {
                    icons[i].Health.SetHealthCount(config.Health);
                    icons[i].Health.SetTeamColor(teamColor);
                }
            }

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
            SetCardVisible(icons[i], !hideForPreview && !hideForDrag);
        }
    }

    private void OnBackupCardClicked(int slotIndex)
    {
        if (_allowReorder) return;
        var rosterIndex = ActiveSlotCount() + slotIndex;
        if (rosterIndex < 0 || rosterIndex >= _rosterUnitIds.Count) return;
        _gridManager.Player.InspectRosterUnit(_rosterUnitIds[rosterIndex], ResolveSeat());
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

        if (_overflowScroll != null) _overflowScroll.enabled = false;
        CreateDragPortrait(unitId, seat);
        if (!isOverflow) CreateGhost(unitId, seat);
    }

    private void CreateDragPortrait(string unitId, int seat)
    {
        if (_dragPortrait != null) Destroy(_dragPortrait.gameObject);
        var canvas = _container != null ? _container.GetComponentInParent<Canvas>() : null;
        var parent = canvas != null ? canvas.rootCanvas.transform : transform;
        _dragPortrait = Instantiate(_iconPrefab, parent);
        var rect = (RectTransform)_dragPortrait.transform;
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        if (_container is GridLayoutGroup grid)
        {
            rect.sizeDelta = grid.cellSize;
        }
        var group = _dragPortrait.gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;
        _dragPortrait.Configure(_iconElements);
        _dragPortrait.Button.enabled = false;

        Sprite sprite = null;
        if (IdRegistry<EntityAssets>.TryGet(unitId, out var assets)) sprite = assets.Model2D;
        _dragPortrait.Init(sprite);

        var teamColor = Color.white;
        if (_uiPalette != null)
        {
            teamColor = _uiPalette.TeamColorForSide(_gridManager.GridState.Definition.SideOf(seat), _gridManager.ViewerSide);
        }
        if (IdRegistry<EntityConfig>.TryGet(unitId, out var config))
        {
            if ((_iconElements & PortraitElements.Cost) != 0) _dragPortrait.SetCost(config.Cost);
            var hasHealth = config.Health > 0;
            _dragPortrait.SetHealthVisible(hasHealth);
            if (hasHealth)
            {
                _dragPortrait.Health.SetHealthCount(config.Health);
                _dragPortrait.Health.SetTeamColor(teamColor);
            }
        }
        _dragPortrait.gameObject.SetActive(false);
    }

    private void CreateGhost(string unitId, int seat)
    {
        if (_ghost != null) Destroy(_ghost);
        if (!IdRegistry<EntityAssets>.TryGet(unitId, out var assets) || assets.Model3D == null) return;
        var facing = _gridManager.GridState.Definition.FacingOf(seat);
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
                var preferred = _gridManager.GridState.Definition.FacingOf(seat);
                var facing = DirectionTargeting.DefaultFacing(cell.Position, preferred);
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

        if (_overflowScroll != null) _overflowScroll.enabled = true;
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
            _gridManager.Renderer.Highlights.Clear();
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
        highlights.Highlight(new HashSet<GridPosition> { position }, HighlightType.ConfirmTarget);
        if (IdRegistry<EntityConfig>.TryGet(unitId, out var config))
        {
            var preferred = state.Definition.FacingOf(seat);
            var facing = DirectionTargeting.DefaultFacing(position, preferred);
            var previewEntity = state.Definition.CreateEntity(config, seat, facing);
            if (previewEntity.TryGetComponent<AbilityComponent>(out var abilities))
            {
                var entityOrigin = new GridSource(state, position, previewEntity);
                var effectTiles = new HashSet<GridPosition>();
                foreach (var ability in abilities.List)
                {
                    if (ability.Trigger == null || ability.Trigger.On != GameEvent.Summoned) continue;
                    if (ability.Steps is { Count: > 0 })
                    {
                        EffectStep.CollectPositions(entityOrigin, ability.Steps, 0, effectTiles);
                        continue;
                    }
                    GridSteps steps;
                    if (ability.EffectTarget != null) steps = ability.EffectTarget.Resolve(entityOrigin);
                    else if (ability.Area != null) steps = ability.Area.GetGridSteps(entityOrigin);
                    else continue;
                    foreach (var tile in steps.GetPositions()) effectTiles.Add(tile);
                }
                if (effectTiles.Count > 0) highlights.Highlight(effectTiles, HighlightType.EffectArea);
            }
        }
        _showingSummonHighlights = true;
    }

    private bool IsHeldInSummonWindow() => _heldIndex >= 0 && _heldIndex < ActiveSlotCount();

    private int ActiveSlotCount()
    {
        if (_overflowContainer == null) return _rosterUnitIds.Count;
        return Mathf.Min(_summonWindow, _rosterUnitIds.Count);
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
        var targetIndex = baseIndex;
        var corners = new Vector3[4];
        for (var i = 0; i < cards.Count; i++)
        {
            if (!cards[i].gameObject.activeInHierarchy) continue;
            var rect = (RectTransform)cards[i].transform;
            rect.GetWorldCorners(corners);
            var midY = (corners[0].y + corners[1].y) * 0.5f;
            if (screenPoint.y < midY) targetIndex = baseIndex + i + 1;
        }
        if (targetIndex > fromIndex) targetIndex--;
        return Mathf.Clamp(targetIndex, 0, Mathf.Max(0, _rosterUnitIds.Count - 1));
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
        var settleSq = SlideSettlePixels * SlideSettlePixels;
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
        var settleSq = SlideSettlePixels * SlideSettlePixels;
        for (var i = 0; i < _rosterUnitIds.Count; i++)
        {
            var card = CardAt(i);
            if (card == null || card.Visual == null || !card.gameObject.activeInHierarchy) continue;
            var targetOffset = SlideTargetOffset(i, card);
            var current = card.Visual.anchoredPosition;
            if (current == targetOffset) continue;
            _slideVelocities.TryGetValue(card, out var velocity);
            var next = Vector2.SmoothDamp(current, targetOffset, ref velocity, _slideSmoothTime, Mathf.Infinity, Time.unscaledDeltaTime);
            if ((next - targetOffset).sqrMagnitude < settleSq)
            {
                next = targetOffset;
                velocity = Vector2.zero;
            }
            card.Visual.anchoredPosition = next;
            _slideVelocities[card] = velocity;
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

    private void SetSourceCardVisible(bool visible) => SetCardVisible(_dragSourceCard, visible);

    private static void SetCardVisible(SquarePortrait card, bool visible)
    {
        if (card == null) return;
        var group = card.GetComponent<CanvasGroup>();
        if (group == null)
        {
            if (visible) return;
            group = card.gameObject.AddComponent<CanvasGroup>();
        }
        group.alpha = visible ? 1f : 0f;
        group.blocksRaycasts = visible;
        group.interactable = visible;
    }

    private int ResolveSeat()
    {
        if (_playerSeat > 0) return _playerSeat;
        return _gridManager.LocalSeat;
    }

    private void ToggleExpand()
    {
        _expanded = !_expanded;
        ApplyExpandState();
    }

    private void ApplyExpandState()
    {
        if (_overflowPanel != null) _overflowPanel.SetActive(_expanded);
        if (_expandArrow != null)
        {
            var expandLeft = ((RectTransform)transform).pivot.x > 0.5f;
            var angle = _expanded == expandLeft ? -90f : 90f;
            _expandArrow.localRotation = Quaternion.Euler(0f, 0f, angle);
        }
    }
}
