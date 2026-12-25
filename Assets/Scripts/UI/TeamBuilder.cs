using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class TeamBuilder : LoggableBehaviour
{
    private sealed class DraftUnit
    {
        public string UnitId;
        public int[] Positions;
    }

    private sealed class CatalogEntry
    {
        public EntityConfig Config;
        public CardItemView Card;
    }

    private sealed class DeckRowView
    {
        public string UnitId;
        public GameObject Root;
        public UISdfGraphic Background;
        public TMP_Text ManaText;
        public TMP_Text NameText;
        public TMP_Text CountText;
        public InteractableUI RowButton;
        public InteractableUI RemoveButton;
    }

    private const int TeamOffset = 1;
    private const int DefaultDeckSize = 30;
    private const float SidePanelWidth = 340f;
    private const float ScreenMargin = 16f;
    private const float PanelGap = 16f;
    private const float CatalogHeaderHeight = 56f;
    private const float CatalogCardSpacing = 14f;
    private const float CatalogHorizontalChrome = 40f;
    private const float DeckRowHeight = 46f;
    private const int ManaFilterCount = 10;

    public const string NewTeamOption = "<align=center>+</align>";

    private static readonly Color32 PanelFill = new Color32(22, 26, 33, 244);
    private static readonly Color32 PanelBorder = new Color32(66, 76, 94, 255);
    private static readonly Color32 HeaderFill = new Color32(18, 21, 27, 255);
    private static readonly Color32 ToggleButtonFill = new Color32(36, 42, 54, 255);
    private static readonly Color32 ToggleButtonBorder = new Color32(92, 106, 128, 255);
    private static readonly Color32 RowFill = new Color32(32, 37, 46, 255);
    private static readonly Color32 RowSelectedFill = new Color32(44, 52, 66, 255);
    private static readonly Color32 RowBorder = new Color32(62, 72, 88, 255);
    private static readonly Color32 RowSelectedBorder = new Color32(255, 192, 0, 255);
    private static readonly Color32 ManaFill = new Color32(24, 106, 214, 255);
    private static readonly Color32 ManaBorder = new Color32(106, 190, 255, 255);
    private static readonly Color32 CountPillFill = new Color32(24, 28, 36, 255);
    private static readonly Color32 RemoveButtonFill = new Color32(64, 34, 38, 255);
    private static readonly Color32 RemoveButtonBorder = new Color32(146, 74, 82, 255);
    private static readonly Color32 MutedText = new Color32(170, 178, 194, 255);
    private static readonly Color32 DragPortraitBorder = new Color32(47, 53, 66, 255);

    [SerializeField] private GameBootstrap _bootstrap;
    [SerializeField] private GridManager _gridManager;
    [SerializeField] private TMP_Dropdown _mapDropdown;
    [SerializeField] private DeletableDropdown _teamDropdown;
    [SerializeField] private TMP_InputField _nameField;
    [SerializeField] private TMP_Text _costText;
    [SerializeField] private UnitFilterView _filter;
    [SerializeField] private RectTransform _unitGrid;
    [SerializeField] private LayoutGroup _teamListContainer;
    [SerializeField] private LayoutGroup _teamListOverflowContainer;
    [SerializeField] private GameObject _teamListOverflowPanel;
    [SerializeField] private InteractableUI _teamListExpandButton;
    [SerializeField] private RectTransform _teamListExpandArrow;
    [SerializeField] private int _teamListColumnCapacity = 6;
    [SerializeField] private int _teamListMainColumns = 2;
    [SerializeField] private UIPalette _uiPalette;
    [SerializeField] private SquarePortrait _unitCardPrefab;
    [SerializeField] private PortraitElements _unitCardElements = PortraitElements.Cost;
    [SerializeField] private float _unitCardHoldTime;
    [SerializeField] private ScrollRect _unitScroll;
    [SerializeField] private EntityView _entityView;
    [SerializeField] private ResolutionOrderView _resolutionOrder;
    [SerializeField] private float _dragLift = 0.5f;
    [SerializeField] private float _holdTime = 0.25f;
    [SerializeField] private float _teamListSlideSmoothTime = 0.15f;

    private static string _mapId = "Arena_7x7";
    private static string _teamId;
    private static bool _startNewTeam;

    private GridDefinition _map;
    private GridDefinition _previewMap;
    private readonly List<DraftUnit> _units = new();
    private int _side = 1;
    private DraftUnit _selected;
    private string _previewUnitId;
    private DraftUnit _pressedUnit;
    private int _pressedPosition;
    private float _pressedAt;
    private bool _dragging;
    private bool _draggingFromDeckRow;
    private string _heldDeckUnitId;
    private GameObject _ghost;
    private SquarePortrait _dragPortrait;
    private Vector2 _cardPressPoint;
    private bool _cardMoved;
    private bool _wasTargeting;
    private string _loadedId;
    private string _draftName;
    private int _previewHoverPosition = SavedUnit.Unplaced;
    private int _suppressDeckClickFrame = -1;

    private readonly List<SavedTeam> _teams = new();
    private readonly List<CatalogEntry> _catalogEntries = new();
    private readonly List<DeckRowView> _deckRows = new();

    private TMP_FontAsset _font;
    private TooltipStack _tooltipStack;
    private RectTransform _catalogPanelRect;
    private GameObject _catalogBody;
    private RectTransform _catalogViewport;
    private RectTransform _catalogRowsContainer;
    private GameObject _catalogHeaderControls;
    private TMP_InputField _catalogSearchField;
    private InteractableUI _catalogZeroCostToggle;
    private bool _catalogZeroCostFilter;
    private readonly List<InteractableUI> _catalogManaToggles = new();
    private readonly bool[] _catalogManaFilter = new bool[ManaFilterCount];
    private readonly Vector3[] _previewCorners = new Vector3[4];
    private float _lastCatalogCanvasWidth = -1f;
    private InteractableUI _catalogToggleButton;
    private TMP_Text _catalogToggleLabel;
    private bool _catalogMinimized;
    private int _lastCatalogColumns = -1;

    private GameObject _cardPreviewHost;
    private CardItemView _cardPreview;

    public static void OpenFor(string mapId, bool newTeam)
    {
        _mapId = mapId;
        _teamId = null;
        _startNewTeam = newTeam;
        GameView.ReturnScene = SceneManager.GetActiveScene().name;
        SceneManager.LoadScene(SceneNames.Cards);
    }

    private void Start()
    {
        _bootstrap.RegisterContent();
        if (!IdRegistry<GridDefinition>.TryGet(_mapId, out _map))
        {
            foreach (var fallback in IdRegistry<GridDefinition>.All)
            {
                _map = fallback;
                _mapId = fallback.Id;
                break;
            }
            if (_map == null)
            {
                LogError($"Map '{_mapId}' not found");
                return;
            }
        }
        _previewMap = _map.WithDeckSize(0);
        _gridManager.StartGame(_previewMap, Seeds());
        _gridManager.Input.OnPositionPressed += PressBoard;
        _gridManager.Input.OnPositionSelected += ReleaseOnBoard;
        _gridManager.Input.OnReleasedOffGrid += ReleaseOffBoard;
        _gridManager.Input.OnCancelClicked += CancelClick;
        _gridManager.Player.TargetingChanged += RefreshHighlights;
        if (_resolutionOrder != null) _resolutionOrder.Reordered += Reorder;

        ResolveFont();
        _tooltipStack = FindAnyObjectByType<TooltipStack>(FindObjectsInactive.Include);
        ConfigureDeckListContainer();
        BuildCatalogPanel();
        BuildCardPreviewHost();
        BindPanel();
        DeleteEmptyTeams();
        var startNew = _startNewTeam;
        _startNewTeam = false;
        if (startNew) NewTeam();
        else OpenValidTeamOrNew(_teamId);
    }

    private void OnDestroy()
    {
        CloseKeywordTooltip();
        if (_catalogToggleButton != null) _catalogToggleButton.OnClickCompleted -= ToggleCatalogMinimized;
        if (_cardPreview != null && _cardPreview.Button != null)
        {
            _cardPreview.Button.OnClickCompleted -= CloseKeywordTooltip;
            _cardPreview.Button.OnHoldTriggered -= OnCardPreviewHeld;
        }
        if (_loadedId != null && _units.Count == 0) JsonHandler.Delete(SavedTeamStore.FileId(_map.Id, _loadedId));
        if (_gridManager == null || _gridManager.Input == null) return;
        _gridManager.Input.OnPositionPressed -= PressBoard;
        _gridManager.Input.OnPositionSelected -= ReleaseOnBoard;
        _gridManager.Input.OnReleasedOffGrid -= ReleaseOffBoard;
        _gridManager.Input.OnCancelClicked -= CancelClick;
        _gridManager.Player.TargetingChanged -= RefreshHighlights;
        if (_resolutionOrder != null) _resolutionOrder.Reordered -= Reorder;
    }

    private int DeckLimit()
    {
        return _map != null && _map.DeckSize > 0 ? _map.DeckSize : DefaultDeckSize;
    }

    private int MaxCopies()
    {
        return _map != null && _map.MaxCardCopies > 0 ? _map.MaxCardCopies : 2;
    }

    private int CountOf(string unitId)
    {
        var count = 0;
        for (var i = 0; i < _units.Count; i++)
        {
            if (_units[i].UnitId == unitId) count++;
        }
        return count;
    }

    private List<Command> Seeds()
    {
        return new List<Command>
        {
            new LoadTeamCommand(_side, Draft(null).ForSeat(_side)),
            new SpawnTeamsCommand(true)
        };
    }

    private SavedTeam Draft(string id, bool includePositions = true)
    {
        var units = new List<SavedUnit>();
        foreach (var unit in _units)
        {
            int[] positions;
            if (includePositions)
            {
                positions = (int[])unit.Positions.Clone();
            }
            else
            {
                positions = new int[unit.Positions.Length];
                for (var i = 0; i < positions.Length; i++) positions[i] = SavedUnit.Unplaced;
            }
            units.Add(new SavedUnit(unit.UnitId, positions));
        }
        return new SavedTeam(id, _map.Id, units);
    }

    private Color CurrentTeamColor()
    {
        if (_uiPalette == null) return Color.white;
        return _uiPalette.TeamColorForSide(_map.SideOf(_side), _gridManager.ViewerSide);
    }

    private void Update()
    {
        _wasTargeting = _gridManager.Player.State is AbilityInputState;

        if (_tooltipStack != null && _tooltipStack.IsOpenFor(this) && WasPointerPressedThisFrame() && TryGetPointerPosition(out var pointerPos))
        {
            if (!IsPointerInsideTooltipSource(pointerPos))
            {
                CloseKeywordTooltip();
            }
        }

        if (!_catalogMinimized && _catalogPanelRect != null)
        {
            var canvas = ResolveCanvas();
            var canvasWidth = canvas != null ? ((RectTransform)canvas.transform).rect.width : 0f;
            var cols = ComputeCatalogColumns();
            if (cols != _lastCatalogColumns || Mathf.Abs(canvasWidth - _lastCatalogCanvasWidth) > 0.5f)
            {
                LayoutCatalogPanelExpanded();
                RebuildCatalogRows();
            }
        }

        if (_cardPreviewHost != null && _cardPreviewHost.activeSelf)
        {
            PositionCardPreview();
        }

        if (_pressedUnit != null && !_dragging && IsPointerPressed()
            && (Time.unscaledTime - _pressedAt >= _holdTime || PointerPosition() != _pressedPosition))
        {
            StartBoardDrag(_pressedUnit);
        }
        if (_dragging)
        {
            MoveGhost();
            if (_draggingFromDeckRow && (WasPointerReleasedThisFrame() || !IsPointerPressed()))
            {
                ReleaseDeckRowDrag();
            }
        }
    }

    private void PressBoard(GridSource cell)
    {
        _pressedPosition = cell.Position.Dim1;
        _pressedUnit = _wasTargeting ? null : UnitAt(_pressedPosition);
        _pressedAt = Time.unscaledTime;
    }

    private void ReleaseOnBoard(GridSource cell)
    {
        var position = cell.Position.Dim1;
        var pressed = _pressedUnit;
        _pressedUnit = null;
        if (_gridManager.Player.State is AbilityInputState) return;
        if (pressed != null && (_dragging || position != _pressedPosition))
        {
            EndDrag();
            if (IsOpenSpawn(position)) Move(pressed, position);
            else Deselect();
            return;
        }
        _selected = _gridManager.Player.CurrentSelection is { Entity: not null } source ? UnitAt(source.Position.Dim1) : null;
        _previewUnitId = _selected != null ? _selected.UnitId : null;
        RefreshHighlights();
        RefreshPanel();
    }

    private void ReleaseOffBoard()
    {
        if (_wasTargeting) return;
        var pressed = _pressedUnit;
        _pressedUnit = null;
        EndDrag();
        if (pressed == null)
        {
            Deselect();
            return;
        }
        for (var i = 0; i < pressed.Positions.Length; i++) pressed.Positions[i] = SavedUnit.Unplaced;
        _selected = null;
        _previewUnitId = pressed.UnitId;
        Rebuild();
    }

    private void CancelClick()
    {
        if (!_wasTargeting) Deselect();
    }

    private void OnCatalogCardClicked(CatalogEntry entry)
    {
        if (entry == null) return;
        if (_tooltipStack != null && _tooltipStack.IsOpenFor(this))
        {
            CloseKeywordTooltip();
            return;
        }
        AddCardToDeck(entry.Config);
    }

    private void OnCatalogCardHeld(CatalogEntry entry)
    {
        if (entry == null || !TryGetPointerPosition(out var pointerPos)) return;
        if (!entry.Card.TryGetKeywordAt(pointerPos, out var content, out var bounds)) return;
        OpenKeywordTooltip(content, entry.Card.VisualRect, bounds, TooltipSide.Above);
    }

    private void AddCardToDeck(EntityConfig config)
    {
        if (config == null || config.Cost <= 0 || config.IsSummon) return;
        if (_units.Count >= DeckLimit()) return;
        if (CountOf(config.Id) >= MaxCopies()) return;

        var positions = new int[_map.PlayerCount];
        for (var i = 0; i < positions.Length; i++) positions[i] = SavedUnit.Unplaced;
        var added = new DraftUnit
        {
            UnitId = config.Id,
            Positions = positions
        };
        _units.Add(added);
        Save();
        RefreshPanel();
        ScrollDeckRowIntoView(config.Id);
    }

    private void RemoveCardFromDeck(string unitId)
    {
        if (string.IsNullOrEmpty(unitId)) return;
        var removeIndex = -1;
        for (var i = _units.Count - 1; i >= 0; i--)
        {
            if (_units[i].UnitId != unitId) continue;
            if (_units[i].Positions[_side - 1] == SavedUnit.Unplaced)
            {
                removeIndex = i;
                break;
            }
            if (removeIndex < 0) removeIndex = i;
        }
        if (removeIndex < 0) return;

        var removed = _units[removeIndex];
        var wasPlaced = removed.Positions[_side - 1] != SavedUnit.Unplaced;
        _units.RemoveAt(removeIndex);
        if (_selected == removed) _selected = null;
        if (CountOf(unitId) == 0 && _previewUnitId == unitId) _previewUnitId = null;
        Save();
        if (wasPlaced) Rebuild();
        else RefreshPanel();
    }

    private void OnDeckRowPressStarted(string unitId)
    {
        if (_dragging || string.IsNullOrEmpty(unitId) || !TryGetPointerPosition(out var pointerPos)) return;
        if (IdRegistry<EntityConfig>.TryGet(unitId, out var config) && config.IsSpell) return;
        _heldDeckUnitId = unitId;
        _cardPressPoint = pointerPos;
        _cardMoved = false;
        _dragging = true;
        _draggingFromDeckRow = true;
        _previewHoverPosition = SavedUnit.Unplaced;
        if (_unitScroll != null) _unitScroll.enabled = false;

        CreateGhost(unitId);
        CreateDragPortrait(unitId);
    }

    private void OnDeckRowClicked(string unitId)
    {
        if (_suppressDeckClickFrame == Time.frameCount) return;
        CloseKeywordTooltip();
        if (_previewUnitId == unitId)
        {
            _previewUnitId = null;
            _selected = null;
            _gridManager.Player.ResetToIdle();
        }
        else
        {
            _previewUnitId = unitId;
            var placed = PlacedUnit(unitId);
            if (placed != null)
            {
                Select(placed);
                return;
            }
            _selected = null;
            _gridManager.Player.ResetToIdle();
        }
        RefreshHighlights();
        UpdateDeckRowSelectionVisuals();
        RefreshCardPreview();
    }

    private void StartBoardDrag(DraftUnit unit)
    {
        _selected = unit;
        _previewUnitId = unit.UnitId;
        _dragging = true;
        _draggingFromDeckRow = false;
        _heldDeckUnitId = unit.UnitId;
        CreateGhost(unit.UnitId, unit);
        if (_ghost != null) _ghost.SetActive(true);
        if (unit.Positions[_side - 1] != SavedUnit.Unplaced)
        {
            _gridManager.Renderer.Entities.HideModel(new GridPosition(_gridManager.GridState, unit.Positions[_side - 1]));
        }
        Reselect();
        MoveGhost();
    }

    private void CreateGhost(string unitId, DraftUnit existingUnit = null)
    {
        if (_ghost != null) Destroy(_ghost);
        if (!IdRegistry<EntityAssets>.TryGet(unitId, out var assets) || assets.Model3D == null) return;
        _ghost = Instantiate(assets.Model3D, Vector3.zero, EntityRenderer.RotationOf(GhostFacing(existingUnit, unitId)));
        _ghost.SetActive(false);
    }

    private void CreateDragPortrait(string unitId)
    {
        if (_dragPortrait != null) Destroy(_dragPortrait.gameObject);
        if (_unitCardPrefab == null) return;
        var canvas = ResolveCanvas();
        var parent = canvas != null ? canvas.transform : transform;
        _dragPortrait = Instantiate(_unitCardPrefab, parent);
        var rect = (RectTransform)_dragPortrait.transform;
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(96f, 96f);
        var group = _dragPortrait.GetComponent<CanvasGroup>();
        if (group == null) group = _dragPortrait.gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;
        _dragPortrait.Configure(PortraitElements.Health);
        if (_dragPortrait.Button != null) _dragPortrait.Button.enabled = false;
        _dragPortrait.BindUnit(unitId, CurrentTeamColor());
        _dragPortrait.SetArmed(false);
        _dragPortrait.SetBorderOverride(DragPortraitBorder);
        _dragPortrait.gameObject.SetActive(false);
    }

    private GridDirectionFacing GhostFacing(DraftUnit unit, string unitId)
    {
        var state = _gridManager.GridState;
        if (unit != null && unit.Positions[_side - 1] != SavedUnit.Unplaced
            && state.GetEntity(new GridPosition(state, unit.Positions[_side - 1])) is { } placed)
        {
            return placed.Facing;
        }
        return _gridManager.PlacementFacing(_side);
    }

    private void ReleaseDeckRowDrag()
    {
        var moved = _cardMoved;
        var unitId = _heldDeckUnitId;
        var cell = _gridManager.Input.CellUnderPointer();
        if (moved) _suppressDeckClickFrame = Time.frameCount;

        EndDrag();

        if (!moved) return;

        if (cell is { } target && IsOpenSpawn(target.Position.Dim1) && !string.IsNullOrEmpty(unitId))
        {
            PlaceDeckUnitOnGrid(unitId, target.Position.Dim1);
        }
    }

    private void PlaceDeckUnitOnGrid(string unitId, int position)
    {
        DraftUnit targetUnit = null;
        for (var i = 0; i < _units.Count; i++)
        {
            if (_units[i].UnitId != unitId) continue;
            if (_units[i].Positions[_side - 1] == SavedUnit.Unplaced)
            {
                targetUnit = _units[i];
                break;
            }
            if (targetUnit == null) targetUnit = _units[i];
        }
        if (targetUnit == null) return;
        Move(targetUnit, position);
    }

    private void EndDrag()
    {
        _dragging = false;
        _draggingFromDeckRow = false;
        _heldDeckUnitId = null;
        _previewHoverPosition = SavedUnit.Unplaced;
        if (_unitScroll != null) _unitScroll.enabled = true;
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
        if (_gridManager != null && _gridManager.Renderer != null)
        {
            _gridManager.Renderer.Entities.HideModel(null);
            RefreshHighlights();
        }
    }

    private void MoveGhost()
    {
        if (!TryGetPointerPosition(out var pointerPos)) return;
        if (_draggingFromDeckRow && !_cardMoved)
        {
            var threshold = EventSystem.current != null ? EventSystem.current.pixelDragThreshold : 10f;
            _cardMoved = Vector2.Distance(pointerPos, _cardPressPoint) > threshold;
            if (_cardMoved)
            {
                CloseKeywordTooltip();
                if (!_catalogMinimized) SetCatalogMinimized(true);
            }
        }
        if (_draggingFromDeckRow && !_cardMoved)
        {
            if (_ghost != null) _ghost.SetActive(false);
            if (_dragPortrait != null) _dragPortrait.gameObject.SetActive(false);
            return;
        }

        var renderer = _gridManager.Renderer;
        if (_gridManager.Input.CellUnderPointer() is { } cell && IsOpenSpawn(cell.Position.Dim1))
        {
            if (_dragPortrait != null) _dragPortrait.gameObject.SetActive(false);
            if (_ghost != null)
            {
                _ghost.SetActive(true);
                _ghost.transform.position = renderer.CellCenter(cell.Position);
            }
            if (_previewHoverPosition != cell.Position.Dim1)
            {
                _previewHoverPosition = cell.Position.Dim1;
                ShowOnSummonPreview(cell.Position);
            }
            return;
        }

        if (_previewHoverPosition != SavedUnit.Unplaced)
        {
            _previewHoverPosition = SavedUnit.Unplaced;
            RefreshHighlights();
        }

        if (_dragPortrait != null)
        {
            if (_ghost != null) _ghost.SetActive(false);
            _dragPortrait.gameObject.SetActive(true);
            _dragPortrait.transform.SetAsLastSibling();
            _dragPortrait.transform.position = pointerPos;
            return;
        }

        if (_ghost != null)
        {
            _ghost.SetActive(true);
            var dragBase = renderer.CellCenter(new GridPosition(_gridManager.GridState, 0), _dragLift);
            var ray = _gridManager.MainCamera.ScreenPointToRay(pointerPos);
            if (new Plane(Vector3.up, dragBase).Raycast(ray, out var distance))
            {
                _ghost.transform.position = ray.GetPoint(distance);
            }
        }
    }

    private void ShowOnSummonPreview(GridPosition position)
    {
        var highlights = _gridManager.Renderer.Highlights;
        highlights.Clear();
        var unitId = _heldDeckUnitId ?? _selected?.UnitId;
        if (string.IsNullOrEmpty(unitId)) return;
        var facing = GridUtil.DefaultFacing(position, _gridManager.PlacementFacing(_side));
        TargetingDisplay.ShowSummonEffectArea(highlights, _gridManager.GridState, _side, unitId, position, facing);
        highlights.Highlight(new HashSet<GridPosition> { position }, HighlightType.ConfirmTarget);
    }

    private int PointerPosition()
    {
        return _gridManager.Input.CellUnderPointer() is { } cell ? cell.Position.Dim1 : SavedUnit.Unplaced;
    }

    private void Select(DraftUnit unit)
    {
        _selected = unit;
        _previewUnitId = unit?.UnitId;
        Reselect();
    }

    private void Deselect()
    {
        _selected = null;
        _previewUnitId = null;
        Reselect();
    }

    private void Move(DraftUnit unit, int position)
    {
        unit.Positions[_side - 1] = position;
        if (_map.IsSymmetric) CopyToOtherSeats(unit, position);
        _selected = unit;
        _previewUnitId = unit.UnitId;
        Rebuild();
    }

    private void CopyToOtherSeats(DraftUnit unit, int position)
    {
        for (var seat = 1; seat <= _map.PlayerCount; seat++)
        {
            if (seat == _side) continue;
            unit.Positions[seat - 1] = _map.SeatPosition(position, _side, seat);
        }
    }

    private void Save()
    {
        if (_units.Count == 0)
        {
            if (_loadedId != null)
            {
                JsonHandler.Delete(SavedTeamStore.FileId(_map.Id, _loadedId));
                _loadedId = null;
                _teamId = null;
                LoadTeams();
            }
            return;
        }
        if (_loadedId == null)
        {
            _loadedId = _draftName ?? SavedTeamStore.NextNewTeamName(_map.Id);
            _draftName = null;
            _teamId = _loadedId;
            var saved = Draft(_loadedId, includePositions: false);
            JsonHandler.SaveData(saved.FileId, saved);
            LoadTeams();
            return;
        }
        var current = Draft(_loadedId, includePositions: false);
        JsonHandler.SaveData(current.FileId, current);
    }

    private void BeginRename()
    {
        _teamDropdown.interactable = false;
        _teamDropdown.captionText.gameObject.SetActive(false);
        _nameField.gameObject.SetActive(true);
        _nameField.SetTextWithoutNotify(_loadedId ?? _draftName ?? SavedTeamStore.NextNewTeamName(_map.Id));
        _nameField.Select();
        _nameField.ActivateInputField();
    }

    private void EndRename(string text)
    {
        if (!_nameField.gameObject.activeSelf) return;
        _nameField.gameObject.SetActive(false);
        _teamDropdown.captionText.gameObject.SetActive(true);
        _teamDropdown.interactable = true;
        var currentName = _loadedId ?? _draftName ?? SavedTeamStore.NextNewTeamName(_map.Id);
        var name = text.Trim();
        if (name == currentName) return;
        if (SavedTeamStore.NameIssue(_map.Id, _loadedId, name) is { } issue)
        {
            LogWarning(issue);
            return;
        }
        if (_loadedId == null)
        {
            _draftName = name;
            RefreshTeamOptions();
            return;
        }
        var renamed = Draft(name, includePositions: false);
        JsonHandler.SaveData(renamed.FileId, renamed);
        if (!string.Equals(name, _loadedId, StringComparison.OrdinalIgnoreCase))
        {
            JsonHandler.Delete(SavedTeamStore.FileId(_map.Id, _loadedId));
        }
        _loadedId = name;
        _teamId = name;
        LoadTeams();
        RefreshTeamOptions();
    }

    private void Open(SavedTeam team)
    {
        _units.Clear();
        foreach (var saved in team.Units)
        {
            var positions = new int[_map.PlayerCount];
            for (var seat = 1; seat <= positions.Length; seat++)
            {
                positions[seat - 1] = SavedUnit.Unplaced;
            }
            _units.Add(new DraftUnit
            {
                UnitId = saved.UnitId,
                Positions = positions
            });
        }
        _loadedId = team.Id;
        _teamId = team.Id;
        _draftName = null;
        _selected = null;
        _previewUnitId = null;
        LoadTeams();
        Rebuild();
    }

    private void OpenValidTeamOrNew(string preferredTeamId)
    {
        var teams = SavedTeamStore.TeamsForMap(_map.Id, LogError);
        if (preferredTeamId != null)
        {
            var preferredIndex = teams.FindIndex(t => t.Id == preferredTeamId);
            if (preferredIndex > 0)
            {
                var preferred = teams[preferredIndex];
                teams.RemoveAt(preferredIndex);
                teams.Insert(0, preferred);
            }
        }
        foreach (var team in teams)
        {
            var issue = SavedTeamStore.ValidateTeam(team, _map, requireFullDeck: false);
            if (issue == null)
            {
                Open(team);
                return;
            }
            LogError($"Deleting invalid team '{team.Id}': {issue}");
            JsonHandler.Delete(team.FileId);
        }
        NewTeam();
    }

    private void NewTeam()
    {
        if (_loadedId != null && _units.Count == 0)
        {
            JsonHandler.Delete(SavedTeamStore.FileId(_map.Id, _loadedId));
            _loadedId = null;
        }
        _units.Clear();
        _loadedId = null;
        _teamId = null;
        _draftName = null;
        _selected = null;
        _previewUnitId = null;
        LoadTeams();
        Rebuild();
    }

    private void SelectTeam(int index)
    {
        if (index < TeamOffset)
        {
            NewTeam();
            return;
        }
        var targetId = _teams[index - TeamOffset].Id;
        if (string.Equals(targetId, _loadedId, StringComparison.OrdinalIgnoreCase)) return;
        if (_loadedId != null && _units.Count == 0)
        {
            JsonHandler.Delete(SavedTeamStore.FileId(_map.Id, _loadedId));
            _loadedId = null;
        }
        DeleteEmptyTeams();
        OpenValidTeamOrNew(targetId);
    }

    private void DeleteTeam(int index)
    {
        var team = _teams[index - TeamOffset];
        JsonHandler.Delete(team.FileId);
        if (team.Id != _loadedId)
        {
            LoadTeams();
            RefreshTeamOptions();
            return;
        }
        _loadedId = null;
        DeleteEmptyTeams();
        OpenValidTeamOrNew(null);
    }

    private void LoadTeams()
    {
        DeleteEmptyTeams();
        _teams.Clear();
        _teams.AddRange(SavedTeamStore.TeamsForMap(_map.Id, LogError));
    }

    private void DeleteEmptyTeams()
    {
        SavedTeamStore.DeleteEmptyTeams(_map.Id, _loadedId, LogError);
    }

    private void RefreshTeamOptions()
    {
        var options = new List<string> { NewTeamOption };
        foreach (var team in _teams) options.Add(team.Id);
        _teamDropdown.ClearOptions();
        _teamDropdown.AddOptions(options);
        var index = _teams.FindIndex(t => t.Id == _loadedId);
        _teamDropdown.SetValueWithoutNotify(index >= 0 ? index + TeamOffset : 0);
        _teamDropdown.RefreshShownValue();
        if (_loadedId == null) _teamDropdown.captionText.text = _draftName ?? SavedTeamStore.NextNewTeamName(_map.Id);
    }

    private void SelectMap(string mapId)
    {
        if (mapId == _map.Id) return;
        if (!IdRegistry<GridDefinition>.TryGet(mapId, out var map))
        {
            LogError($"Map '{mapId}' not found");
            return;
        }
        EndDrag();
        _pressedUnit = null;
        _mapId = mapId;
        _teamId = null;
        _map = map;
        _previewMap = _map.WithDeckSize(0);
        _side = 1;
        _loadedId = null;
        DeleteEmptyTeams();
        OpenValidTeamOrNew(null);
    }

    private void Rebuild()
    {
        _gridManager.Restart(_previewMap, Seeds());
        Reselect();
    }

    private void Reselect()
    {
        var player = _gridManager.Player;
        player.ResetToIdle();
        if (_selected != null)
        {
            var position = _selected.Positions[_side - 1];
            if (position != SavedUnit.Unplaced)
            {
                var state = _gridManager.GridState;
                var gridPosition = new GridPosition(state, position);
                player.OnPositionSelected(new GridSource(state, gridPosition, state.GetEntity(gridPosition)));
                player.DeselectAbility();
            }
        }
        if (_entityView != null) _entityView.ShowDetached(null);
        RefreshHighlights();
        RefreshPanel();
    }

    private void RefreshHighlights()
    {
        if (_gridManager.Player.State is AbilityInputState) return;
        var highlights = _gridManager.Renderer.Highlights;
        highlights.Clear();
    }

    private DraftUnit PlacedUnit(string unitId)
    {
        return _units.Find(u => u.UnitId == unitId && u.Positions[_side - 1] != SavedUnit.Unplaced);
    }

    private void Reorder(IReadOnlyList<int> uids)
    {
        var state = _gridManager.GridState;
        var ordered = new List<DraftUnit>();
        foreach (var uid in uids)
        {
            if (state.GetEntityByUid(uid) is { } entity && UnitAt(entity.Position.Dim1) is { } unit)
            {
                ordered.Add(unit);
            }
        }
        foreach (var unit in _units)
        {
            if (!ordered.Contains(unit)) ordered.Add(unit);
        }
        _units.Clear();
        _units.AddRange(ordered);
        Save();
        Rebuild();
    }

    private DraftUnit UnitAt(int position) => _units.Find(u => u.Positions[_side - 1] == position);

    private bool IsSpawn(int position)
    {
        var gridPosition = new GridPosition(_map.Shape, position);
        if (!gridPosition.IsValid()) return false;
        if (_map.RosterMode) return true;
        return _map.GetSpawnPlayer(gridPosition) == _side;
    }

    private bool IsOpenSpawn(int position) => IsSpawn(position) && UnitAt(position) == null;

    private void BindPanel()
    {
        var maps = new List<GridDefinition>(IdRegistry<GridDefinition>.All);
        maps.Sort((a, b) => a.Size.CompareTo(b.Size));
        _mapDropdown.ClearOptions();
        _mapDropdown.AddOptions(maps.ConvertAll(DisplayNames.Of));
        _mapDropdown.SetValueWithoutNotify(maps.FindIndex(map => map.Id == _map.Id));
        _mapDropdown.onValueChanged.AddListener(index => SelectMap(maps[index].Id));
        _teamDropdown.onValueChanged.AddListener(SelectTeam);
        _teamDropdown.GetComponentInChildren<InteractableUI>().OnHoldTriggered += BeginRename;
        _nameField.onEndEdit.AddListener(EndRename);
        _teamDropdown.DeleteRequested += DeleteTeam;
        _teamDropdown.CanDelete = index => index >= TeamOffset;
        if (_filter != null) _filter.Changed += ApplyFilter;
        BuildCatalogEntries();
    }

    private void ConfigureDeckListContainer()
    {
        if (_unitGrid == null) return;
        UnityUtil.DestroyAllChildren(_unitGrid.gameObject);
        var oldGrid = _unitGrid.GetComponent<GridLayoutGroup>();
        if (oldGrid != null) DestroyImmediate(oldGrid);

        _unitGrid.anchorMin = new Vector2(0f, 1f);
        _unitGrid.anchorMax = new Vector2(1f, 1f);
        _unitGrid.pivot = new Vector2(0.5f, 1f);
        _unitGrid.anchoredPosition = Vector2.zero;
        _unitGrid.sizeDelta = Vector2.zero;

        var vertical = _unitGrid.GetComponent<VerticalLayoutGroup>();
        if (vertical == null) vertical = _unitGrid.gameObject.AddComponent<VerticalLayoutGroup>();
        vertical.padding = new RectOffset(8, 8, 8, 8);
        vertical.spacing = 6f;
        vertical.childAlignment = TextAnchor.UpperCenter;
        vertical.childControlWidth = true;
        vertical.childControlHeight = true;
        vertical.childForceExpandWidth = true;
        vertical.childForceExpandHeight = false;

        var fitter = _unitGrid.GetComponent<ContentSizeFitter>();
        if (fitter == null) fitter = _unitGrid.gameObject.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        if (_unitScroll != null)
        {
            _unitScroll.horizontal = false;
            _unitScroll.vertical = true;
            _unitScroll.movementType = ScrollRect.MovementType.Clamped;
            _unitScroll.scrollSensitivity = 40f;

            var scrollRectTransform = (RectTransform)_unitScroll.transform;
            var well = scrollRectTransform.Find("Well") as RectTransform;
            if (well != null) well.sizeDelta = Vector2.zero;
            var viewport = scrollRectTransform.Find("Viewport") as RectTransform;
            if (viewport != null)
            {
                viewport.sizeDelta = Vector2.zero;
                if (viewport.GetComponent<RectMask2D>() == null && viewport.GetComponent<Mask>() == null)
                {
                    viewport.gameObject.AddComponent<RectMask2D>();
                }
            }

            var container = scrollRectTransform.parent;
            if (container != null && container.TryGetComponent<VerticalLayoutGroup>(out var containerLayout))
            {
                containerLayout.childControlHeight = true;
                containerLayout.childForceExpandHeight = false;
                for (var i = 0; i < container.childCount; i++)
                {
                    var child = container.GetChild(i);
                    var elem = child.GetComponent<LayoutElement>();
                    if (elem == null) elem = child.gameObject.AddComponent<LayoutElement>();
                    if (child == scrollRectTransform)
                    {
                        elem.minHeight = 0f;
                        elem.preferredHeight = -1f;
                        elem.flexibleHeight = 1f;
                    }
                    else
                    {
                        var childRect = child as RectTransform;
                        var height = childRect != null && childRect.sizeDelta.y > 0f ? childRect.sizeDelta.y : 64f;
                        elem.minHeight = height;
                        elem.preferredHeight = height;
                        elem.flexibleHeight = 0f;
                    }
                }
            }
        }

        if (_filter != null)
        {
            _filter.enabled = false;
        }
        if (_costText != null && _costText.transform.parent != null)
        {
            var costRow = _costText.transform.parent;
            costRow.gameObject.SetActive(true);
            var filterButton = costRow.Find("FilterButton");
            if (filterButton != null) filterButton.gameObject.SetActive(false);
            var filterPopup = costRow.Find("FilterPopup");
            if (filterPopup != null) filterPopup.gameObject.SetActive(false);
            if (costRow.TryGetComponent<HorizontalLayoutGroup>(out var costLayout))
            {
                costLayout.childAlignment = TextAnchor.MiddleCenter;
                costLayout.childControlWidth = true;
                costLayout.childForceExpandWidth = true;
            }
            if (costRow.TryGetComponent<LayoutElement>(out var costRowElem))
            {
                costRowElem.minHeight = 44f;
                costRowElem.preferredHeight = 44f;
            }
            _costText.gameObject.SetActive(true);
            _costText.fontSize = 24f;
            _costText.alignment = TextAlignmentOptions.Center;
        }
    }

    private void BuildCatalogPanel()
    {
        var canvas = ResolveCanvas();
        if (canvas == null) return;

        var panelObj = new GameObject(
            "AllCardsPanel",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(UISdfGraphic));
        _catalogPanelRect = (RectTransform)panelObj.transform;
        _catalogPanelRect.SetParent(canvas.transform, false);

        var tooltipsTransform = _tooltipStack != null ? _tooltipStack.transform : null;
        var rightViewTransform = _unitGrid != null ? _unitGrid.GetComponentInParent<RectTransform>() : null;
        var targetIndex = 0;
        if (rightViewTransform != null)
        {
            var topChild = rightViewTransform;
            while (topChild.parent != null && topChild.parent != canvas.transform)
            {
                topChild = topChild.parent as RectTransform;
            }
            if (topChild != null && topChild.parent == canvas.transform)
            {
                targetIndex = topChild.GetSiblingIndex();
            }
        }
        else if (tooltipsTransform != null && tooltipsTransform.parent == canvas.transform)
        {
            targetIndex = Mathf.Max(0, tooltipsTransform.GetSiblingIndex() - 1);
        }
        _catalogPanelRect.SetSiblingIndex(targetIndex);

        var panelGraphic = panelObj.GetComponent<UISdfGraphic>();
        panelGraphic.Configure(PanelFill, PanelBorder, 1.5f);
        panelGraphic.raycastTarget = true;

        var headerObj = new GameObject("Header", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var headerRect = (RectTransform)headerObj.transform;
        headerRect.SetParent(_catalogPanelRect, false);
        headerRect.anchorMin = new Vector2(0f, 1f);
        headerRect.anchorMax = new Vector2(1f, 1f);
        headerRect.pivot = new Vector2(0.5f, 1f);
        headerRect.anchoredPosition = Vector2.zero;
        headerRect.sizeDelta = new Vector2(0f, CatalogHeaderHeight);
        var headerImg = headerObj.GetComponent<Image>();
        headerImg.color = HeaderFill;
        headerImg.raycastTarget = false;

        BuildCatalogHeaderControls(headerRect);

        var toggleObj = new GameObject(
            "ToggleButton",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(UISdfGraphic),
            typeof(InteractableUI));
        var toggleRect = (RectTransform)toggleObj.transform;
        toggleRect.SetParent(headerRect, false);
        toggleRect.anchorMin = new Vector2(1f, 0.5f);
        toggleRect.anchorMax = new Vector2(1f, 0.5f);
        toggleRect.pivot = new Vector2(1f, 0.5f);
        toggleRect.anchoredPosition = new Vector2(-12f, 0f);
        toggleRect.sizeDelta = new Vector2(136f, 38f);

        var toggleGraphic = toggleObj.GetComponent<UISdfGraphic>();
        toggleGraphic.Configure(ToggleButtonFill, ToggleButtonBorder, 1.5f);
        toggleGraphic.raycastTarget = true;

        var toggleLabelObj = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        var toggleLabelRect = (RectTransform)toggleLabelObj.transform;
        toggleLabelRect.SetParent(toggleRect, false);
        toggleLabelRect.anchorMin = Vector2.zero;
        toggleLabelRect.anchorMax = Vector2.one;
        toggleLabelRect.offsetMin = Vector2.zero;
        toggleLabelRect.offsetMax = Vector2.zero;
        _catalogToggleLabel = toggleLabelObj.GetComponent<TextMeshProUGUI>();
        if (_font != null) _catalogToggleLabel.font = _font;
        _catalogToggleLabel.text = "HIDE CARDS";
        _catalogToggleLabel.fontSize = 18f;
        _catalogToggleLabel.color = Color.white;
        _catalogToggleLabel.alignment = TextAlignmentOptions.Center;
        _catalogToggleLabel.raycastTarget = false;

        _catalogToggleButton = toggleObj.GetComponent<InteractableUI>();
        _catalogToggleButton.OnClickCompleted += ToggleCatalogMinimized;

        _catalogBody = new GameObject("Body", typeof(RectTransform), typeof(RectMask2D), typeof(ScrollRect), typeof(CanvasRenderer), typeof(Image));
        _catalogViewport = (RectTransform)_catalogBody.transform;
        _catalogViewport.SetParent(_catalogPanelRect, false);
        _catalogViewport.anchorMin = Vector2.zero;
        _catalogViewport.anchorMax = Vector2.one;
        _catalogViewport.offsetMin = new Vector2(12f, 12f);
        _catalogViewport.offsetMax = new Vector2(-12f, -(CatalogHeaderHeight + 8f));
        var scrollBg = _catalogBody.GetComponent<Image>();
        scrollBg.color = new Color32(0, 0, 0, 0);
        scrollBg.raycastTarget = true;

        var contentObj = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        _catalogRowsContainer = (RectTransform)contentObj.transform;
        _catalogRowsContainer.SetParent(_catalogViewport, false);
        _catalogRowsContainer.anchorMin = new Vector2(0f, 1f);
        _catalogRowsContainer.anchorMax = new Vector2(1f, 1f);
        _catalogRowsContainer.pivot = new Vector2(0.5f, 1f);
        _catalogRowsContainer.anchoredPosition = Vector2.zero;
        _catalogRowsContainer.sizeDelta = Vector2.zero;

        var contentLayout = contentObj.GetComponent<VerticalLayoutGroup>();
        contentLayout.padding = new RectOffset(8, 8, 8, 16);
        contentLayout.spacing = CatalogCardSpacing;
        contentLayout.childAlignment = TextAnchor.UpperCenter;
        contentLayout.childControlWidth = true;
        contentLayout.childControlHeight = true;
        contentLayout.childForceExpandWidth = true;
        contentLayout.childForceExpandHeight = false;

        var contentFitter = contentObj.GetComponent<ContentSizeFitter>();
        contentFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        contentFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var scroll = _catalogBody.GetComponent<ScrollRect>();
        scroll.content = _catalogRowsContainer;
        scroll.viewport = _catalogViewport;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.scrollSensitivity = 40f;
        scroll.movementType = ScrollRect.MovementType.Clamped;

        SetCatalogMinimized(false);
    }

    private void BuildCatalogHeaderControls(RectTransform headerRect)
    {
        _catalogHeaderControls = new GameObject("FilterControls", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        var controlsRect = (RectTransform)_catalogHeaderControls.transform;
        controlsRect.SetParent(headerRect, false);
        controlsRect.anchorMin = Vector2.zero;
        controlsRect.anchorMax = Vector2.one;
        controlsRect.offsetMin = new Vector2(14f, 8f);
        controlsRect.offsetMax = new Vector2(-160f, -8f);

        var controlsLayout = _catalogHeaderControls.GetComponent<HorizontalLayoutGroup>();
        controlsLayout.spacing = 10f;
        controlsLayout.childAlignment = TextAnchor.MiddleLeft;
        controlsLayout.childControlWidth = true;
        controlsLayout.childControlHeight = true;
        controlsLayout.childForceExpandWidth = false;
        controlsLayout.childForceExpandHeight = false;

        var manaRowObj = new GameObject("ManaFilters", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        manaRowObj.transform.SetParent(controlsRect, false);
        var manaLayout = manaRowObj.GetComponent<HorizontalLayoutGroup>();
        manaLayout.spacing = 3f;
        manaLayout.childAlignment = TextAnchor.MiddleLeft;
        manaLayout.childControlWidth = true;
        manaLayout.childControlHeight = true;
        manaLayout.childForceExpandWidth = false;
        manaLayout.childForceExpandHeight = false;

        _catalogZeroCostToggle = CreateCatalogManaButton(manaRowObj.transform, "Mana_0", "0", ToggleCatalogZeroCost);
        RefreshCatalogZeroCostVisual();

        var dividerSlot = new GameObject("ZeroCostDivider", typeof(RectTransform), typeof(LayoutElement));
        dividerSlot.transform.SetParent(manaRowObj.transform, false);
        var dividerSlotElem = dividerSlot.GetComponent<LayoutElement>();
        dividerSlotElem.minWidth = 12f;
        dividerSlotElem.preferredWidth = 12f;
        dividerSlotElem.minHeight = 36f;
        dividerSlotElem.preferredHeight = 36f;

        var dividerLine = new GameObject("Line", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var dividerLineRect = (RectTransform)dividerLine.transform;
        dividerLineRect.SetParent(dividerSlot.transform, false);
        dividerLineRect.anchorMin = new Vector2(0.5f, 0.5f);
        dividerLineRect.anchorMax = new Vector2(0.5f, 0.5f);
        dividerLineRect.pivot = new Vector2(0.5f, 0.5f);
        dividerLineRect.anchoredPosition = Vector2.zero;
        dividerLineRect.sizeDelta = new Vector2(2f, 22f);
        var dividerImg = dividerLine.GetComponent<Image>();
        dividerImg.color = ToggleButtonBorder;
        dividerImg.raycastTarget = false;

        _catalogManaToggles.Clear();
        for (var i = 0; i < ManaFilterCount; i++)
        {
            var index = i;
            var toggle = CreateCatalogManaButton(manaRowObj.transform, $"Mana_{i + 1}", (i + 1).ToString(), () => ToggleCatalogMana(index));
            _catalogManaToggles.Add(toggle);
            RefreshCatalogManaVisual(index);
        }

        var searchObj = new GameObject(
            "SearchField",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(UISdfGraphic),
            typeof(LayoutElement),
            typeof(TMP_InputField));
        searchObj.transform.SetParent(controlsRect, false);
        var searchElem = searchObj.GetComponent<LayoutElement>();
        searchElem.minWidth = 180f;
        searchElem.preferredWidth = 260f;
        searchElem.flexibleWidth = 1f;
        searchElem.minHeight = 36f;
        searchElem.preferredHeight = 36f;

        var searchBg = searchObj.GetComponent<UISdfGraphic>();
        searchBg.Configure(RowFill, ToggleButtonBorder, 1.5f);
        searchBg.raycastTarget = true;

        var textAreaObj = new GameObject("TextArea", typeof(RectTransform), typeof(RectMask2D));
        var textAreaRect = (RectTransform)textAreaObj.transform;
        textAreaRect.SetParent(searchObj.transform, false);
        textAreaRect.anchorMin = Vector2.zero;
        textAreaRect.anchorMax = Vector2.one;
        textAreaRect.offsetMin = new Vector2(10f, 2f);
        textAreaRect.offsetMax = new Vector2(-10f, -2f);

        var placeholderObj = new GameObject("Placeholder", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        var placeholderRect = (RectTransform)placeholderObj.transform;
        placeholderRect.SetParent(textAreaRect, false);
        placeholderRect.anchorMin = Vector2.zero;
        placeholderRect.anchorMax = Vector2.one;
        placeholderRect.offsetMin = Vector2.zero;
        placeholderRect.offsetMax = Vector2.zero;
        var placeholder = placeholderObj.GetComponent<TextMeshProUGUI>();
        if (_font != null) placeholder.font = _font;
        placeholder.text = "Search cards...";
        placeholder.fontSize = 18f;
        placeholder.color = MutedText;
        placeholder.alignment = TextAlignmentOptions.MidlineLeft;
        placeholder.raycastTarget = false;

        var textObj = new GameObject("Text", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        var textRect = (RectTransform)textObj.transform;
        textRect.SetParent(textAreaRect, false);
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;
        var inputText = textObj.GetComponent<TextMeshProUGUI>();
        if (_font != null) inputText.font = _font;
        inputText.fontSize = 18f;
        inputText.color = Color.white;
        inputText.alignment = TextAlignmentOptions.MidlineLeft;
        inputText.raycastTarget = false;

        _catalogSearchField = searchObj.GetComponent<TMP_InputField>();
        _catalogSearchField.targetGraphic = searchBg;
        _catalogSearchField.textViewport = textAreaRect;
        _catalogSearchField.textComponent = inputText;
        _catalogSearchField.placeholder = placeholder;
        _catalogSearchField.fontAsset = _font;
        _catalogSearchField.pointSize = 18f;
        _catalogSearchField.onValueChanged.AddListener(_ => ApplyFilter());
    }

    private InteractableUI CreateCatalogManaButton(Transform parent, string objectName, string labelText, Action onClick)
    {
        var btnObj = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(UISdfGraphic),
            typeof(LayoutElement),
            typeof(InteractableUI));
        btnObj.transform.SetParent(parent, false);
        var elem = btnObj.GetComponent<LayoutElement>();
        elem.minWidth = 32f;
        elem.preferredWidth = 32f;
        elem.minHeight = 36f;
        elem.preferredHeight = 36f;

        var graphic = btnObj.GetComponent<UISdfGraphic>();
        graphic.Configure(ToggleButtonFill, ToggleButtonBorder, 1.5f);
        graphic.raycastTarget = true;

        var labelObj = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        var labelRect = (RectTransform)labelObj.transform;
        labelRect.SetParent(btnObj.transform, false);
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = Vector2.zero;
        labelRect.offsetMax = Vector2.zero;
        var label = labelObj.GetComponent<TextMeshProUGUI>();
        if (_font != null) label.font = _font;
        label.text = labelText;
        label.fontSize = 18f;
        label.fontStyle = FontStyles.Bold;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;

        var toggle = btnObj.GetComponent<InteractableUI>();
        toggle.HoldTime = float.PositiveInfinity;
        toggle.OnClickCompleted += onClick;
        return toggle;
    }

    private void ToggleCatalogZeroCost()
    {
        _catalogZeroCostFilter = !_catalogZeroCostFilter;
        if (_catalogZeroCostFilter)
        {
            for (var i = 0; i < _catalogManaFilter.Length; i++)
            {
                if (!_catalogManaFilter[i]) continue;
                _catalogManaFilter[i] = false;
                RefreshCatalogManaVisual(i);
            }
        }
        RefreshCatalogZeroCostVisual();
        ApplyFilter();
    }

    private void ToggleCatalogMana(int index)
    {
        _catalogManaFilter[index] = !_catalogManaFilter[index];
        if (_catalogManaFilter[index] && _catalogZeroCostFilter)
        {
            _catalogZeroCostFilter = false;
            RefreshCatalogZeroCostVisual();
        }
        RefreshCatalogManaVisual(index);
        ApplyFilter();
    }

    private void RefreshCatalogZeroCostVisual()
    {
        if (_catalogZeroCostToggle == null) return;
        ApplyCatalogToggleVisual(_catalogZeroCostToggle, _catalogZeroCostFilter);
    }

    private void RefreshCatalogManaVisual(int index)
    {
        if (index < 0 || index >= _catalogManaToggles.Count) return;
        ApplyCatalogToggleVisual(_catalogManaToggles[index], _catalogManaFilter[index]);
    }

    private void ApplyCatalogToggleVisual(InteractableUI toggle, bool on)
    {
        var palette = _uiPalette != null ? _uiPalette : UIPalette.Active;
        var bg = toggle.GetComponent<UISdfGraphic>();
        var text = toggle.GetComponentInChildren<TMP_Text>();
        if (palette != null)
        {
            bg.FillColor = on ? palette.FilterOn : palette.FilterOff;
            if (text != null) text.color = on ? palette.FilterOnText : palette.FilterOffText;
        }
        else
        {
            bg.FillColor = on ? ManaFill : ToggleButtonFill;
            if (text != null) text.color = on ? new Color32(255, 255, 255, 255) : MutedText;
        }
    }

    private bool MatchesCatalogFilter(EntityConfig config)
    {
        if (_catalogSearchField != null)
        {
            var query = _catalogSearchField.text.Trim();
            if (query.Length > 0 && !DisplayNames.Of(config).Contains(query, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
        }
        if (_catalogZeroCostFilter)
        {
            return config.Cost == 0;
        }
        if (config.Cost <= 0)
        {
            return false;
        }
        var anyManaSelected = false;
        for (var i = 0; i < _catalogManaFilter.Length; i++)
        {
            if (_catalogManaFilter[i])
            {
                anyManaSelected = true;
                break;
            }
        }
        if (!anyManaSelected) return true;
        var bucket = Mathf.Clamp(config.Cost, 1, ManaFilterCount) - 1;
        return _catalogManaFilter[bucket];
    }

    private void ToggleCatalogMinimized()
    {
        CloseKeywordTooltip();
        SetCatalogMinimized(!_catalogMinimized);
    }

    private void SetCatalogMinimized(bool minimized)
    {
        _catalogMinimized = minimized;
        if (_catalogPanelRect == null) return;
        if (minimized)
        {
            _catalogPanelRect.anchorMin = new Vector2(1f, 1f);
            _catalogPanelRect.anchorMax = new Vector2(1f, 1f);
            _catalogPanelRect.pivot = new Vector2(1f, 1f);
            _catalogPanelRect.anchoredPosition = new Vector2(-ScreenMargin, -ScreenMargin);
            _catalogPanelRect.sizeDelta = new Vector2(160f, CatalogHeaderHeight);
            if (_catalogHeaderControls != null) _catalogHeaderControls.SetActive(false);
            if (_catalogBody != null) _catalogBody.SetActive(false);
            if (_catalogToggleLabel != null) _catalogToggleLabel.text = "SHOW CARDS";
        }
        else
        {
            LayoutCatalogPanelExpanded();
            if (_catalogHeaderControls != null) _catalogHeaderControls.SetActive(true);
            if (_catalogBody != null) _catalogBody.SetActive(true);
            if (_catalogToggleLabel != null) _catalogToggleLabel.text = "HIDE CARDS";
            Canvas.ForceUpdateCanvases();
            RebuildCatalogRows();
        }
    }

    private void LayoutCatalogPanelExpanded()
    {
        if (_catalogPanelRect == null) return;
        var canvas = ResolveCanvas();
        var canvasWidth = canvas != null ? ((RectTransform)canvas.transform).rect.width : 1920f;
        _lastCatalogCanvasWidth = canvasWidth;
        var maxAvailable = Mathf.Max(CardItemView.CardWidth + CatalogHorizontalChrome, canvasWidth - (SidePanelWidth + ScreenMargin * 2f + PanelGap));
        var cols = ComputeCatalogColumns();
        var exactWidth = cols * CardItemView.CardWidth + Mathf.Max(0, cols - 1) * CatalogCardSpacing + CatalogHorizontalChrome;
        var width = Mathf.Min(maxAvailable, exactWidth);

        _catalogPanelRect.anchorMin = new Vector2(1f, 0f);
        _catalogPanelRect.anchorMax = new Vector2(1f, 1f);
        _catalogPanelRect.pivot = new Vector2(1f, 0.5f);
        _catalogPanelRect.offsetMin = new Vector2(-(width + ScreenMargin), ScreenMargin);
        _catalogPanelRect.offsetMax = new Vector2(-ScreenMargin, -ScreenMargin);
    }

    private void BuildCardPreviewHost()
    {
        var canvas = ResolveCanvas();
        if (canvas == null) return;

        _cardPreviewHost = new GameObject("TeamCardPreview", typeof(RectTransform));
        var hostRect = (RectTransform)_cardPreviewHost.transform;
        hostRect.SetParent(canvas.transform, false);
        hostRect.anchorMin = new Vector2(0f, 1f);
        hostRect.anchorMax = new Vector2(0f, 1f);
        hostRect.pivot = new Vector2(0f, 1f);
        hostRect.anchoredPosition = new Vector2(SidePanelWidth + ScreenMargin + PanelGap * 0.5f, -ScreenMargin);
        hostRect.sizeDelta = new Vector2(CardItemView.CardWidth, CardItemView.RestingPeekHeight);

        if (_tooltipStack != null && _tooltipStack.transform.parent == canvas.transform)
        {
            hostRect.SetSiblingIndex(Mathf.Max(0, _tooltipStack.transform.GetSiblingIndex()));
        }
        else
        {
            hostRect.SetAsLastSibling();
        }

        _cardPreview = CardItemView.Create(hostRect, _font, _unitCardPrefab, CardItemView.DefaultPortraitSize);
        _cardPreview.RootRect.anchorMin = new Vector2(0f, 1f);
        _cardPreview.RootRect.anchorMax = new Vector2(0f, 1f);
        _cardPreview.RootRect.pivot = new Vector2(0f, 1f);
        _cardPreview.RootRect.anchoredPosition = Vector2.zero;
        _cardPreview.Button.OnClickCompleted += CloseKeywordTooltip;
        _cardPreview.Button.OnHoldTriggered += OnCardPreviewHeld;
        _cardPreviewHost.SetActive(false);
    }

    private void OnCardPreviewHeld()
    {
        if (_cardPreview == null || !TryGetPointerPosition(out var pointerPos)) return;
        if (!_cardPreview.TryGetKeywordAt(pointerPos, out var content, out var bounds)) return;
        OpenKeywordTooltip(content, _cardPreview.VisualRect, bounds, TooltipSide.Right);
    }

    private static bool HasNonMoveAbility(EntityConfig config)
    {
        if (config?.Abilities == null || config.Abilities.Count == 0) return false;
        for (var i = 0; i < config.Abilities.Count; i++)
        {
            if (IdRegistry<AbilityConfig>.TryGet(config.Abilities[i], out var ability) && ability.Targeting == null)
            {
                return true;
            }
        }
        return false;
    }

    private void BuildCatalogEntries()
    {
        _catalogEntries.Clear();
        var configs = new List<EntityConfig>();
        foreach (var config in IdRegistry<EntityConfig>.All)
        {
            if (config.Cost <= 0 && !config.IsSummon) continue;
            if (!config.IsSpell && !config.IsSummon && !HasNonMoveAbility(config)) continue;
            if (!config.IsSpell && !config.IsSummon && (!IdRegistry<EntityAssets>.TryGet(config.Id, out var assets) || assets.Model3D == null)) continue;
            configs.Add(config);
        }
        configs.Sort((a, b) => a.Cost != b.Cost
            ? a.Cost.CompareTo(b.Cost)
            : string.Compare(DisplayNames.Of(a), DisplayNames.Of(b), StringComparison.Ordinal));

        var teamColor = CurrentTeamColor();
        for (var i = 0; i < configs.Count; i++)
        {
            var config = configs[i];
            var card = CardItemView.Create(_catalogRowsContainer, _font, _unitCardPrefab, CardItemView.DefaultPortraitSize);
            card.BindUnit(config.Id, _gridManager.GridState, teamColor);
            card.FitSlotToFullHeight();
            card.SetVisualState(playable: false, mulliganReplace: false, hidden: false);

            var entry = new CatalogEntry
            {
                Config = config,
                Card = card
            };
            card.Button.OnClickCompleted += () => OnCatalogCardClicked(entry);
            card.Button.OnHoldTriggered += () => OnCatalogCardHeld(entry);
            _catalogEntries.Add(entry);
        }

        Canvas.ForceUpdateCanvases();
        RebuildCatalogRows();
    }

    private int ComputeCatalogColumns()
    {
        var canvas = ResolveCanvas();
        if (canvas == null) return 3;
        var canvasWidth = ((RectTransform)canvas.transform).rect.width;
        var available = canvasWidth - (SidePanelWidth + ScreenMargin * 2f + PanelGap) - CatalogHorizontalChrome;
        if (available <= 0f) return 1;
        return Mathf.Max(1, Mathf.FloorToInt((available + CatalogCardSpacing) / (CardItemView.CardWidth + CatalogCardSpacing)));
    }

    private void RebuildCatalogRows()
    {
        if (_catalogRowsContainer == null) return;
        var columns = ComputeCatalogColumns();
        _lastCatalogColumns = columns;

        for (var i = 0; i < _catalogEntries.Count; i++)
        {
            _catalogEntries[i].Card.RootRect.SetParent(_catalogRowsContainer, false);
        }

        for (var i = _catalogRowsContainer.childCount - 1; i >= 0; i--)
        {
            var child = _catalogRowsContainer.GetChild(i);
            if (child.name == "CatalogRow") Destroy(child.gameObject);
        }

        var visibleCount = 0;
        RectTransform currentRow = null;
        for (var i = 0; i < _catalogEntries.Count; i++)
        {
            var entry = _catalogEntries[i];
            var matches = MatchesCatalogFilter(entry.Config);
            entry.Card.gameObject.SetActive(matches);
            if (!matches) continue;

            if (visibleCount % columns == 0)
            {
                var rowObj = new GameObject("CatalogRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
                currentRow = (RectTransform)rowObj.transform;
                currentRow.SetParent(_catalogRowsContainer, false);
                var rowLayout = rowObj.GetComponent<HorizontalLayoutGroup>();
                rowLayout.spacing = CatalogCardSpacing;
                rowLayout.childAlignment = TextAnchor.UpperLeft;
                rowLayout.childControlWidth = false;
                rowLayout.childControlHeight = false;
                rowLayout.childForceExpandWidth = false;
                rowLayout.childForceExpandHeight = false;
            }

            entry.Card.RootRect.SetParent(currentRow, false);
            entry.Card.FitSlotToFullHeight();
            visibleCount++;
        }

        LayoutRebuilder.ForceRebuildLayoutImmediate(_catalogRowsContainer);
    }

    private void ApplyFilter()
    {
        RebuildCatalogRows();
    }

    private void RefreshPanel()
    {
        var deckLimit = DeckLimit();
        var maxCopies = MaxCopies();
        if (_costText != null)
        {
            _costText.text = $"Deck {_units.Count} / {deckLimit}";
        }

        var deckFull = _units.Count >= deckLimit;
        for (var i = 0; i < _catalogEntries.Count; i++)
        {
            var entry = _catalogEntries[i];
            var count = CountOf(entry.Config.Id);
            var remaining = Mathf.Max(0, maxCopies - count);
            var unavailable = !entry.Config.IsSummon && (remaining <= 0 || deckFull);
            entry.Card.SetVisualState(playable: false, mulliganReplace: unavailable, hidden: false);
        }

        RebuildDeckListRows();
        RefreshCardPreview();
        RefreshTeamOptions();
    }

    private void UpdateDeckRowSelectionVisuals()
    {
        for (var i = 0; i < _deckRows.Count; i++)
        {
            var row = _deckRows[i];
            var isSelected = row.UnitId == _previewUnitId;
            if (row.Background != null)
            {
                row.Background.FillColor = isSelected ? RowSelectedFill : RowFill;
                row.Background.BorderColor = isSelected ? RowSelectedBorder : RowBorder;
            }
        }
    }

    private void RebuildDeckListRows()
    {
        if (_unitGrid == null) return;
        for (var i = 0; i < _deckRows.Count; i++)
        {
            if (_deckRows[i].Root == null) continue;
            _deckRows[i].Root.SetActive(false);
            _deckRows[i].Root.transform.SetParent(null, false);
            Destroy(_deckRows[i].Root);
        }
        _deckRows.Clear();

        var grouped = new Dictionary<string, int>(StringComparer.Ordinal);
        for (var i = 0; i < _units.Count; i++)
        {
            var id = _units[i].UnitId;
            grouped[id] = grouped.GetValueOrDefault(id, 0) + 1;
        }

        var entries = new List<(EntityConfig Config, int Count)>();
        foreach (var pair in grouped)
        {
            if (IdRegistry<EntityConfig>.TryGet(pair.Key, out var config))
            {
                entries.Add((config, pair.Value));
            }
        }
        entries.Sort((a, b) => a.Config.Cost != b.Config.Cost
            ? a.Config.Cost.CompareTo(b.Config.Cost)
            : string.Compare(DisplayNames.Of(a.Config), DisplayNames.Of(b.Config), StringComparison.Ordinal));

        for (var i = 0; i < entries.Count; i++)
        {
            var (config, count) = entries[i];
            var row = CreateDeckRow(config, count);
            _deckRows.Add(row);
        }

        LayoutRebuilder.ForceRebuildLayoutImmediate(_unitGrid);
    }

    private void ScrollDeckRowIntoView(string unitId)
    {
        if (_unitScroll == null || _unitGrid == null || string.IsNullOrEmpty(unitId)) return;
        DeckRowView targetRow = null;
        for (var i = 0; i < _deckRows.Count; i++)
        {
            if (_deckRows[i].UnitId == unitId)
            {
                targetRow = _deckRows[i];
                break;
            }
        }
        if (targetRow == null || targetRow.Root == null) return;

        var viewport = _unitScroll.viewport;
        if (viewport == null)
        {
            viewport = _unitScroll.transform.Find("Viewport") as RectTransform;
        }
        if (viewport == null) return;

        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(_unitGrid);

        var rowRect = (RectTransform)targetRow.Root.transform;
        rowRect.GetWorldCorners(_previewCorners);
        var rowBottom = viewport.InverseTransformPoint(_previewCorners[0]).y;
        var rowTop = viewport.InverseTransformPoint(_previewCorners[1]).y;
        var viewBottom = viewport.rect.yMin;
        var viewTop = viewport.rect.yMax;

        if (rowBottom >= viewBottom && rowTop <= viewTop) return;

        var padding = 8f;
        var pos = _unitGrid.anchoredPosition;
        if (rowBottom < viewBottom)
        {
            pos.y += (viewBottom - rowBottom) + padding;
        }
        else if (rowTop > viewTop)
        {
            pos.y -= (rowTop - viewTop) + padding;
        }

        var maxScroll = Mathf.Max(0f, _unitGrid.rect.height - viewport.rect.height);
        pos.y = Mathf.Clamp(pos.y, 0f, maxScroll);
        _unitGrid.anchoredPosition = pos;
        _unitScroll.velocity = Vector2.zero;
    }

    private DeckRowView CreateDeckRow(EntityConfig config, int count)
    {
        var isSelected = config.Id == _previewUnitId;
        var rowObj = new GameObject(
            $"DeckRow_{config.Id}",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(UISdfGraphic),
            typeof(HorizontalLayoutGroup),
            typeof(LayoutElement),
            typeof(InteractableUI));
        rowObj.transform.SetParent(_unitGrid, false);

        var rowElem = rowObj.GetComponent<LayoutElement>();
        rowElem.minHeight = DeckRowHeight;
        rowElem.preferredHeight = DeckRowHeight;

        var bg = rowObj.GetComponent<UISdfGraphic>();
        bg.Configure(isSelected ? RowSelectedFill : RowFill, isSelected ? RowSelectedBorder : RowBorder, 1.5f);
        bg.raycastTarget = true;

        var layout = rowObj.GetComponent<HorizontalLayoutGroup>();
        layout.padding = new RectOffset(8, 6, 4, 4);
        layout.spacing = 8f;
        layout.childAlignment = TextAnchor.MiddleLeft;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        var manaSlot = new GameObject("Mana", typeof(RectTransform), typeof(LayoutElement));
        manaSlot.transform.SetParent(rowObj.transform, false);
        var manaElem = manaSlot.GetComponent<LayoutElement>();
        manaElem.minWidth = 30f;
        manaElem.preferredWidth = 30f;
        manaElem.minHeight = 30f;
        manaElem.preferredHeight = 30f;

        var diamondObj = new GameObject("Diamond", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(UnityEngine.UI.Outline));
        var diamondRect = (RectTransform)diamondObj.transform;
        diamondRect.SetParent(manaSlot.transform, false);
        diamondRect.anchorMin = new Vector2(0.5f, 0.5f);
        diamondRect.anchorMax = new Vector2(0.5f, 0.5f);
        diamondRect.pivot = new Vector2(0.5f, 0.5f);
        diamondRect.anchoredPosition = Vector2.zero;
        diamondRect.sizeDelta = new Vector2(20f, 20f);
        diamondRect.localRotation = Quaternion.Euler(0f, 0f, 45f);
        var diamondImg = diamondObj.GetComponent<Image>();
        diamondImg.color = ManaFill;
        diamondImg.raycastTarget = false;
        var diamondOutline = diamondObj.GetComponent<UnityEngine.UI.Outline>();
        diamondOutline.effectColor = ManaBorder;
        diamondOutline.effectDistance = new Vector2(2f, -2f);

        var manaTextObj = new GameObject("Cost", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        var manaTextRect = (RectTransform)manaTextObj.transform;
        manaTextRect.SetParent(manaSlot.transform, false);
        manaTextRect.anchorMin = Vector2.zero;
        manaTextRect.anchorMax = Vector2.one;
        manaTextRect.offsetMin = Vector2.zero;
        manaTextRect.offsetMax = Vector2.zero;
        var manaText = manaTextObj.GetComponent<TextMeshProUGUI>();
        if (_font != null) manaText.font = _font;
        manaText.text = config.Cost.ToString();
        manaText.fontSize = 17f;
        manaText.fontStyle = FontStyles.Bold;
        manaText.color = Color.white;
        manaText.alignment = TextAlignmentOptions.Center;
        manaText.raycastTarget = false;

        var nameObj = new GameObject("Name", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI), typeof(LayoutElement));
        nameObj.transform.SetParent(rowObj.transform, false);
        var nameElem = nameObj.GetComponent<LayoutElement>();
        nameElem.flexibleWidth = 1f;
        nameElem.minWidth = 64f;
        nameElem.preferredHeight = 32f;
        var nameText = nameObj.GetComponent<TextMeshProUGUI>();
        if (_font != null) nameText.font = _font;
        nameText.text = DisplayNames.Of(config);
        nameText.fontSize = 20f;
        nameText.color = Color.white;
        nameText.alignment = TextAlignmentOptions.MidlineLeft;
        nameText.overflowMode = TextOverflowModes.Ellipsis;
        nameText.textWrappingMode = TextWrappingModes.NoWrap;
        nameText.raycastTarget = false;

        var countObj = new GameObject("Amount", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI), typeof(LayoutElement));
        countObj.transform.SetParent(rowObj.transform, false);
        var countElem = countObj.GetComponent<LayoutElement>();
        countElem.minWidth = 34f;
        countElem.preferredWidth = 34f;
        countElem.preferredHeight = 32f;
        var countText = countObj.GetComponent<TextMeshProUGUI>();
        if (_font != null) countText.font = _font;
        countText.text = $"x{count}";
        countText.fontSize = 18f;
        countText.fontStyle = FontStyles.Bold;
        countText.color = MutedText;
        countText.alignment = TextAlignmentOptions.Center;
        countText.textWrappingMode = TextWrappingModes.NoWrap;
        countText.raycastTarget = false;

        var removeObj = new GameObject(
            "Remove",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(UISdfGraphic),
            typeof(LayoutElement),
            typeof(InteractableUI));
        removeObj.transform.SetParent(rowObj.transform, false);
        var removeElem = removeObj.GetComponent<LayoutElement>();
        removeElem.minWidth = 30f;
        removeElem.preferredWidth = 30f;
        removeElem.minHeight = 30f;
        removeElem.preferredHeight = 30f;
        var removeGraphic = removeObj.GetComponent<UISdfGraphic>();
        removeGraphic.Configure(RemoveButtonFill, RemoveButtonBorder, 1.5f);
        removeGraphic.raycastTarget = true;

        var minusTextObj = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        var minusTextRect = (RectTransform)minusTextObj.transform;
        minusTextRect.SetParent(removeObj.transform, false);
        minusTextRect.anchorMin = Vector2.zero;
        minusTextRect.anchorMax = Vector2.one;
        minusTextRect.offsetMin = Vector2.zero;
        minusTextRect.offsetMax = Vector2.zero;
        var minusText = minusTextObj.GetComponent<TextMeshProUGUI>();
        if (_font != null) minusText.font = _font;
        minusText.text = "−";
        minusText.fontSize = 22f;
        minusText.fontStyle = FontStyles.Bold;
        minusText.color = Color.white;
        minusText.alignment = TextAlignmentOptions.Center;
        minusText.raycastTarget = false;

        var unitId = config.Id;
        var rowButton = rowObj.GetComponent<InteractableUI>();
        rowButton.HoldTime = float.PositiveInfinity;
        rowButton.OnPressStarted += () => OnDeckRowPressStarted(unitId);
        rowButton.OnClickCompleted += () => OnDeckRowClicked(unitId);

        var removeButton = removeObj.GetComponent<InteractableUI>();
        removeButton.HoldTime = float.PositiveInfinity;
        removeButton.OnClickCompleted += () => RemoveCardFromDeck(unitId);

        return new DeckRowView
        {
            UnitId = unitId,
            Root = rowObj,
            Background = bg,
            ManaText = manaText,
            NameText = nameText,
            CountText = countText,
            RowButton = rowButton,
            RemoveButton = removeButton
        };
    }

    private void RefreshCardPreview()
    {
        if (_cardPreviewHost == null || _cardPreview == null) return;
        if (string.IsNullOrEmpty(_previewUnitId) || !IdRegistry<EntityConfig>.TryGet(_previewUnitId, out _))
        {
            _cardPreview.SetSpinningPortrait(false);
            _cardPreviewHost.SetActive(false);
            return;
        }

        _cardPreviewHost.SetActive(true);
        _cardPreview.BindUnit(_previewUnitId, _gridManager.GridState, CurrentTeamColor());
        _cardPreview.FitSlotToFullHeight();
        _cardPreview.SetVisualState(playable: false, mulliganReplace: false, hidden: false);
        _cardPreview.SetSpinningPortrait(true);
        var hostRect = (RectTransform)_cardPreviewHost.transform;
        hostRect.sizeDelta = new Vector2(CardItemView.CardWidth, _cardPreview.FullHeight);
        PositionCardPreview();
    }

    private void PositionCardPreview()
    {
        if (_cardPreviewHost == null || _cardPreview == null) return;
        var canvas = ResolveCanvas();
        var scale = canvas != null ? canvas.scaleFactor : 1f;
        var margin = ScreenMargin * scale;
        var gap = PanelGap * 0.5f * scale;
        var previewWidth = CardItemView.CardWidth * scale;
        var previewHeight = _cardPreview.FullHeight * scale;
        var leftX = (SidePanelWidth + ScreenMargin + PanelGap * 0.5f) * scale;

        var panelRect = FindDeckPanelRect();
        if (panelRect != null)
        {
            panelRect.GetWorldCorners(_previewCorners);
            leftX = _previewCorners[2].x + gap;
        }
        leftX = Mathf.Clamp(leftX, margin, Mathf.Max(margin, Screen.width - previewWidth - margin));

        var topY = Screen.height - margin;
        for (var i = 0; i < _deckRows.Count; i++)
        {
            if (_deckRows[i].UnitId != _previewUnitId || _deckRows[i].Root == null) continue;
            var rowRect = (RectTransform)_deckRows[i].Root.transform;
            rowRect.GetWorldCorners(_previewCorners);
            var rowTop = _previewCorners[1].y;
            var rowBottom = _previewCorners[0].y;
            topY = rowTop;
            if (topY - previewHeight < margin)
            {
                topY = rowBottom + previewHeight;
            }
            break;
        }

        var maxTop = Screen.height - margin;
        var minTop = Mathf.Min(maxTop, previewHeight + margin);
        topY = Mathf.Clamp(topY, minTop, maxTop);

        var hostRect = (RectTransform)_cardPreviewHost.transform;
        hostRect.position = new Vector3(leftX, topY, hostRect.position.z);
    }

    private RectTransform FindDeckPanelRect()
    {
        var current = _unitScroll != null ? _unitScroll.transform : _unitGrid != null ? _unitGrid.transform : null;
        while (current != null)
        {
            if (current.name == "GamePanel") return current as RectTransform;
            current = current.parent;
        }
        return _unitScroll != null ? _unitScroll.transform as RectTransform : null;
    }

    private Canvas ResolveCanvas()
    {
        if (_unitGrid != null)
        {
            var canvas = _unitGrid.GetComponentInParent<Canvas>();
            if (canvas != null) return canvas.rootCanvas;
        }
        return FindAnyObjectByType<Canvas>();
    }

    private void ResolveFont()
    {
        if (_costText != null && _costText.font != null)
        {
            _font = _costText.font;
            return;
        }
        var canvas = ResolveCanvas();
        if (canvas != null)
        {
            var existing = canvas.GetComponentInChildren<TMP_Text>(true);
            if (existing != null && existing.font != null)
            {
                _font = existing.font;
                return;
            }
        }
        _font = TMP_Settings.defaultFontAsset;
    }

    private void OpenKeywordTooltip(TooltipContent content, RectTransform sourceRect, Rect bounds, TooltipSide side)
    {
        if (_tooltipStack == null) _tooltipStack = FindAnyObjectByType<TooltipStack>(FindObjectsInactive.Include);
        if (_tooltipStack == null) return;
        _tooltipStack.OpenRoot(this, content, sourceRect, bounds, side);
    }

    private void CloseKeywordTooltip()
    {
        if (_tooltipStack != null) _tooltipStack.Close(this);
    }

    private bool IsPointerInsideTooltipSource(Vector2 pointerPos)
    {
        if (_tooltipStack.ContainsPoint(pointerPos)) return true;
        if (_cardPreviewHost != null
            && _cardPreviewHost.activeInHierarchy
            && _cardPreview != null
            && RectTransformUtility.RectangleContainsScreenPoint(_cardPreview.VisualRect, pointerPos, null))
        {
            return true;
        }
        if (!_catalogMinimized)
        {
            for (var i = 0; i < _catalogEntries.Count; i++)
            {
                var card = _catalogEntries[i].Card;
                if (card != null
                    && card.gameObject.activeInHierarchy
                    && RectTransformUtility.RectangleContainsScreenPoint(card.VisualRect, pointerPos, null))
                {
                    return true;
                }
            }
        }
        return false;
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
}
