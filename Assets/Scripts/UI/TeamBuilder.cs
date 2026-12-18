using System;
using System.Collections.Generic;
using System.IO;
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

    private sealed class TeamListColumn
    {
        public GameObject Panel;
        public LayoutGroup Container;
        public readonly List<SquarePortrait> Cards = new();
    }

    private sealed class PortalState
    {
        public SquarePortrait Proxy;
        public DraftUnit Unit;
        public DraftUnit DisplayedUnit;
        public int SourceIndex = -1;
        public int TargetIndex = -1;
    }

    private const string SceneName = "TeamBuilderScene";
    private const string NewTeamName = "New Team";
    public const string NewTeamOption = "<align=center>+</align>";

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
    [SerializeField] private int _teamListColumnCapacity = 5;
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

    private static string _mapId = "Arena_8x8";
    private static string _teamId;
    private static bool _startNewTeam;

    private GridDefinition _map;
    private readonly List<DraftUnit> _units = new();
    private int _side = 1;
    private string _armedUnitId;
    private DraftUnit _selected;
    private DraftUnit _pressedUnit;
    private int _pressedPosition;
    private float _pressedAt;
    private bool _dragging;
    private bool _draggingFromCard;
    private GameObject _ghost;
    private SquarePortrait _dragPortrait;
    private SquarePortrait _dragSourceCard;
    private EntityConfig _cardConfig;
    private Vector2 _cardPressPoint;
    private bool _cardMoved;
    private DraftUnit _selectedBeforeCard;
    private string _armedBeforeCard;
    private bool _wasTargeting;
    private string _loadedId;
    private string _draftName;

    private readonly List<SavedTeam> _teams = new();
    private readonly List<(EntityConfig Config, SquarePortrait Card)> _cards = new();
    private const float SlideSettlePixels = 0.5f;
    private const float OverflowColumnGap = 8f;
    private readonly List<TeamListColumn> _teamListColumns = new();
    private readonly Dictionary<SquarePortrait, Vector2> _slideVelocities = new();
    private readonly Dictionary<int, PortalState> _portals = new();
    private int _activeOverflowColumns;
    private bool _teamListExpanded;
    private int _previousTeamCount;
    private DraftUnit _heldTeamUnit;
    private int _dragPreviewIndex = -1;
    private int _previewHoverPosition = SavedUnit.Unplaced;

    public static void OpenFor(string mapId, bool newTeam)
    {
        _mapId = mapId;
        _teamId = null;
        _startNewTeam = newTeam;
        GameView.ReturnScene = SceneManager.GetActiveScene().name;
        SceneManager.LoadScene(SceneName);
    }

    private void Start()
    {
        _bootstrap.RegisterContent();
        if (!IdRegistry<GridDefinition>.TryGet(_mapId, out _map))
        {
            foreach (var fallback in MapConfigs.All())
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
        _gridManager.StartGame(_map, Seeds());
        _gridManager.Input.OnPositionPressed += PressBoard;
        _gridManager.Input.OnPositionSelected += ReleaseOnBoard;
        _gridManager.Input.OnReleasedOffGrid += ReleaseOffBoard;
        _gridManager.Input.OnCancelClicked += CancelClick;
        _gridManager.Player.TargetingChanged += RefreshHighlights;
        if (_resolutionOrder != null) _resolutionOrder.Reordered += Reorder;
        if (_teamListExpandButton != null) _teamListExpandButton.OnClickCompleted += ToggleTeamListExpand;
        if (_teamListContainer != null && _teamListContainer.GetComponent<RectMask2D>() == null)
        {
            _teamListContainer.gameObject.AddComponent<RectMask2D>();
        }
        InitializeTeamListColumns();
        ApplyTeamListExpandState();
        BindPanel();
        DeleteEmptyTeams();
        var startNew = _startNewTeam;
        _startNewTeam = false;
        if (startNew) NewTeam();
        else OpenValidTeamOrNew(_teamId);
    }

    private void OnDestroy()
    {
        if (_teamListExpandButton != null) _teamListExpandButton.OnClickCompleted -= ToggleTeamListExpand;
        if (_loadedId != null && _units.Count == 0) JsonHandler.Delete(FileId(_loadedId));
        if (_gridManager == null || _gridManager.Input == null) return;
        _gridManager.Input.OnPositionPressed -= PressBoard;
        _gridManager.Input.OnPositionSelected -= ReleaseOnBoard;
        _gridManager.Input.OnReleasedOffGrid -= ReleaseOffBoard;
        _gridManager.Input.OnCancelClicked -= CancelClick;
        _gridManager.Player.TargetingChanged -= RefreshHighlights;
        if (_resolutionOrder != null) _resolutionOrder.Reordered -= Reorder;
    }

    private List<Command> Seeds() => new()
    {
        new LoadTeamCommand(_side, Draft(null).ForSeat(_side)),
        new SpawnTeamsCommand(true)
    };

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

    private void Update()
    {
        _wasTargeting = _gridManager.Player.State is AbilityInputState;
        if (_pressedUnit != null && !_dragging && Pointer.current.press.isPressed
            && (Time.unscaledTime - _pressedAt >= _holdTime || PointerPosition() != _pressedPosition))
            StartDrag(_pressedUnit, null, false);
        if (_dragging)
        {
            MoveGhost();
            if (_draggingFromCard && Pointer.current.press.wasReleasedThisFrame) ReleaseCardDrag();
        }
        UpdateTeamListSlide();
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
        if (!_wasTargeting && _teamListContainer == null && IsLegal(position))
        {
            Commit(position);
            return;
        }
        _armedUnitId = null;
        _selected = _gridManager.Player.CurrentSelection is { Entity: not null } source ? UnitAt(source.Position.Dim1) : null;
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
        if (_teamListContainer != null)
        {
            for (var i = 0; i < pressed.Positions.Length; i++) pressed.Positions[i] = SavedUnit.Unplaced;
            _selected = pressed;
            Rebuild();
            return;
        }
        _units.Remove(pressed);
        _selected = null;
        Save();
        Rebuild();
    }

    private void PressCard(EntityConfig config)
    {
        if (_teamListContainer != null)
        {
            var existing = _units.Find(u => u.UnitId == config.Id);
            if (existing != null)
            {
                if (existing == _selected) Deselect();
                else Select(existing);
                return;
            }
            if (Cost() + config.Cost > _map.MaxTeamCost) return;
            var positions = new int[_map.PlayerCount];
            for (var i = 0; i < positions.Length; i++) positions[i] = SavedUnit.Unplaced;
            var added = new DraftUnit
            {
                UnitId = config.Id,
                Positions = positions
            };
            _units.Add(added);
            _selected = added;
            _armedUnitId = null;
            Save();
            Rebuild();
            return;
        }
        if (PlacedUnit(config.Id) is { } placed)
        {
            if (placed == _selected) Deselect();
            else Select(placed);
            return;
        }
        _armedUnitId = _armedUnitId == config.Id ? null : config.Id;
        _selected = null;
        Reselect();
    }

    private void CancelClick()
    {
        if (!_wasTargeting) Deselect();
    }

    private void HoldCard(EntityConfig config)
    {
        _heldTeamUnit = null;
        _cardConfig = config;
        _cardPressPoint = Pointer.current.position.ReadValue();
        _cardMoved = false;
        _selectedBeforeCard = _selected;
        _armedBeforeCard = _armedUnitId;
        var placed = PlacedUnit(config.Id);
        StartDrag(placed, placed == null ? config.Id : null, true);
    }

    private void HoldTeamListCard(int index)
    {
        if (index < 0 || index >= _units.Count) return;
        var unit = _units[index];
        _dragSourceCard = TeamListCardAt(index);
        _heldTeamUnit = unit;
        _cardConfig = null;
        _cardPressPoint = Pointer.current.position.ReadValue();
        _cardMoved = false;
        _selectedBeforeCard = _selected;
        _armedBeforeCard = _armedUnitId;
        StartDrag(unit, null, true);
    }

    private GridDirectionFacing GhostFacing(DraftUnit unit, string armedUnitId)
    {
        var state = _gridManager.GridState;
        if (unit != null && unit.Positions[_side - 1] != SavedUnit.Unplaced
            && state.GetEntity(new GridPosition(state, unit.Positions[_side - 1])) is { } placed)
        {
            return placed.Facing;
        }
        IdRegistry<EntityConfig>.TryGet(unit?.UnitId ?? armedUnitId, out var config);
        return _map.CreateEntity(config, _side).Facing;
    }

    private void StartDrag(DraftUnit unit, string armedUnitId, bool fromCard)
    {
        _selected = unit;
        _armedUnitId = armedUnitId;
        _dragging = true;
        _draggingFromCard = fromCard;
        _unitScroll.enabled = !fromCard;
        IdRegistry<EntityAssets>.TryGet(unit?.UnitId ?? armedUnitId, out var assets);
        _ghost = Instantiate(assets.Model3D, Vector3.zero, EntityRenderer.RotationOf(GhostFacing(unit, armedUnitId)));
        _ghost.SetActive(!fromCard);
        if (_heldTeamUnit != null)
        {
            CreateDragPortrait(_heldTeamUnit);
        }
        if (!fromCard && unit != null && unit.Positions[_side - 1] != SavedUnit.Unplaced)
        {
            _gridManager.Renderer.Entities.HideModel(new GridPosition(_gridManager.GridState, unit.Positions[_side - 1]));
        }
        Reselect();
        MoveGhost();
    }

    private void CreateDragPortrait(DraftUnit unit)
    {
        if (_dragPortrait != null) Destroy(_dragPortrait.gameObject);
        var canvas = _teamListContainer != null ? _teamListContainer.GetComponentInParent<Canvas>() : null;
        var parent = canvas != null ? canvas.rootCanvas.transform : transform;
        _dragPortrait = Instantiate(_unitCardPrefab, parent);
        var rect = (RectTransform)_dragPortrait.transform;
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        if (_teamListContainer is GridLayoutGroup grid)
        {
            rect.sizeDelta = grid.cellSize;
        }
        var group = _dragPortrait.gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;
        _dragPortrait.Configure(PortraitElements.Health | PortraitElements.Cost);
        _dragPortrait.Button.enabled = false;
        Sprite sprite = null;
        if (IdRegistry<EntityAssets>.TryGet(unit.UnitId, out var assets)) sprite = assets.Model2D;
        _dragPortrait.Init(sprite);
        if (IdRegistry<EntityConfig>.TryGet(unit.UnitId, out var config))
        {
            _dragPortrait.SetCost(config.Cost > 0 ? config.Cost : null);
            if (config.Health > 0)
            {
                var teamColor = Color.white;
                if (_uiPalette != null)
                {
                    teamColor = _uiPalette.TeamColorForSide(_map.SideOf(_side), _gridManager.ViewerSide);
                }
                _dragPortrait.SetHealthVisible(true);
                _dragPortrait.Health.SetHealthCount(config.Health);
                _dragPortrait.Health.SetTeamColor(teamColor);
            }
        }
        _dragPortrait.gameObject.SetActive(false);
    }

    private void ReleaseCardDrag()
    {
        var cell = _gridManager.Input.CellUnderPointer();
        var clicked = !_cardMoved;
        var heldTeamUnit = _heldTeamUnit;
        var pointerPos = Pointer.current.position.ReadValue();
        Dictionary<DraftUnit, Vector3> previousPositions = null;
        Dictionary<DraftUnit, int> previousIndices = null;
        Dictionary<DraftUnit, (Vector3 Pos, int TargetCol)> activePortals = null;
        if (!clicked && heldTeamUnit != null && !(cell is { } legalCell && IsLegal(legalCell.Position.Dim1)) && IsPointerOverTeamList(pointerPos))
        {
            previousPositions = CaptureTeamListVisualPositions(heldTeamUnit);
            previousIndices = CaptureTeamListIndices();
            activePortals = CaptureActivePortals();
        }
        _heldTeamUnit = null;
        EndDrag();
        if (clicked)
        {
            _selected = _selectedBeforeCard;
            _armedUnitId = _armedBeforeCard;
            if (heldTeamUnit != null)
            {
                if (heldTeamUnit == _selected) Deselect();
                else Select(heldTeamUnit);
            }
            else if (_cardConfig != null)
            {
                PressCard(_cardConfig);
            }
            return;
        }
        if (cell is { } target && IsLegal(target.Position.Dim1))
        {
            Commit(target.Position.Dim1);
            return;
        }
        if (heldTeamUnit != null)
        {
            if (previousPositions != null)
            {
                ReorderTeamUnit(heldTeamUnit, pointerPos, previousPositions, previousIndices, activePortals);
                return;
            }
            ResetTeamListSlide();
            _units.Remove(heldTeamUnit);
            _selected = null;
            Save();
            Rebuild();
            return;
        }
        Deselect();
    }

    private void InitializeTeamListColumns()
    {
        _teamListColumns.Clear();
        if (_teamListContainer == null) return;
        _teamListColumns.Add(new TeamListColumn
        {
            Panel = _teamListContainer.gameObject,
            Container = _teamListContainer
        });
        if (_teamListOverflowPanel != null && _teamListOverflowContainer != null)
        {
            _teamListColumns.Add(new TeamListColumn
            {
                Panel = _teamListOverflowPanel,
                Container = _teamListOverflowContainer
            });
        }
    }

    private void EnsureTeamListColumns(int totalColumns)
    {
        if (_teamListOverflowPanel == null || _teamListOverflowContainer == null) return;
        var templateRect = (RectTransform)_teamListOverflowPanel.transform;
        var baseX = templateRect.anchoredPosition.x;
        var strideX = templateRect.sizeDelta.x + OverflowColumnGap;
        while (_teamListColumns.Count < totalColumns)
        {
            var colIndex = _teamListColumns.Count;
            var panel = Instantiate(_teamListOverflowPanel, templateRect.parent);
            panel.name = $"OverflowPanel_{colIndex}";
            var panelRect = (RectTransform)panel.transform;
            panelRect.anchoredPosition = new Vector2(baseX + (colIndex - 1) * strideX, templateRect.anchoredPosition.y);
            var container = panel.GetComponentInChildren<LayoutGroup>(true);
            if (container != null)
            {
                for (var i = container.transform.childCount - 1; i >= 0; i--)
                {
                    var child = container.transform.GetChild(i);
                    child.SetParent(null);
                    Destroy(child.gameObject);
                }
            }
            panel.SetActive(false);
            _teamListColumns.Add(new TeamListColumn
            {
                Panel = panel,
                Container = container
            });
        }
    }

    private int ActiveTeamListCapacity() => Mathf.Max(1, _map != null && _map.ActiveRosterSize > 0 ? _map.ActiveRosterSize : _teamListColumnCapacity);

    private int BackupColumnCapacity() => Mathf.Max(1, _teamListColumnCapacity);

    private int ColumnStartIndex(int column) => column <= 0 ? 0 : ActiveTeamListCapacity() + (column - 1) * BackupColumnCapacity();

    private int ColumnCapacity(int column) => column <= 0 ? ActiveTeamListCapacity() : BackupColumnCapacity();

    private int TeamListColumnOf(int index)
    {
        if (_teamListColumns.Count <= 1) return 0;
        var activeCap = ActiveTeamListCapacity();
        if (index < activeCap) return 0;
        return 1 + (index - activeCap) / BackupColumnCapacity();
    }

    private SquarePortrait TeamListCardAt(int index)
    {
        if (index < 0 || index >= _units.Count || _teamListColumns.Count == 0) return null;
        if (_teamListColumns.Count == 1)
        {
            var mainCards = _teamListColumns[0].Cards;
            if (index >= mainCards.Count) return null;
            return mainCards[index];
        }
        var col = TeamListColumnOf(index);
        var slot = index - ColumnStartIndex(col);
        if (col < 0 || col >= _teamListColumns.Count) return null;
        var cards = _teamListColumns[col].Cards;
        if (slot < 0 || slot >= cards.Count) return null;
        return cards[slot];
    }

    private int TeamListDropIndex(int fromIndex, Vector2 screenPoint)
    {
        var targetColumn = 0;
        for (var c = 1; c < _teamListColumns.Count; c++)
        {
            var panel = _teamListColumns[c].Panel;
            if (panel == null || !panel.activeInHierarchy) continue;
            if (!RectTransformUtility.RectangleContainsScreenPoint((RectTransform)panel.transform, screenPoint)) continue;
            targetColumn = c;
            break;
        }
        var cards = _teamListColumns[targetColumn].Cards;
        var baseIndex = Mathf.Min(ColumnStartIndex(targetColumn), _units.Count);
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
        return Mathf.Clamp(targetIndex, 0, _units.Count - 1);
    }

    private float TeamListPortalStride()
    {
        if (_teamListContainer is not GridLayoutGroup mainGrid) return 0f;
        var overflowTop = _teamListOverflowContainer is GridLayoutGroup overflowGrid
            ? overflowGrid.padding.top
            : mainGrid.padding.top;
        return mainGrid.cellSize.y + mainGrid.padding.bottom + overflowTop;
    }

    private Dictionary<DraftUnit, int> CaptureTeamListIndices()
    {
        var indices = new Dictionary<DraftUnit, int>();
        for (var i = 0; i < _units.Count; i++)
        {
            indices[_units[i]] = i;
        }
        return indices;
    }

    private Dictionary<DraftUnit, (Vector3 Pos, int TargetCol)> CaptureActivePortals()
    {
        var active = new Dictionary<DraftUnit, (Vector3 Pos, int TargetCol)>();
        foreach (var portal in _portals.Values)
        {
            if (portal.Unit == null || portal.Proxy == null) continue;
            if (!portal.Proxy.gameObject.activeSelf || portal.Proxy.Visual == null) continue;
            active[portal.Unit] = (portal.Proxy.Visual.position, TeamListColumnOf(portal.TargetIndex));
        }
        return active;
    }

    private Dictionary<DraftUnit, Vector3> CaptureTeamListVisualPositions(DraftUnit draggedUnit)
    {
        var positions = new Dictionary<DraftUnit, Vector3>();
        for (var i = 0; i < _units.Count; i++)
        {
            var unit = _units[i];
            if (unit == draggedUnit && _dragPortrait != null && _dragPortrait.gameObject.activeSelf)
            {
                positions[unit] = _dragPortrait.transform.position;
                continue;
            }
            var card = TeamListCardAt(i);
            if (card != null && card.Visual != null)
            {
                positions[unit] = card.Visual.position;
            }
        }
        return positions;
    }

    private void ApplyTeamListSlideFrom(
        Dictionary<DraftUnit, Vector3> previousPositions,
        Dictionary<DraftUnit, int> previousIndices,
        DraftUnit draggedUnit,
        Dictionary<DraftUnit, (Vector3 Pos, int TargetCol)> activePortals)
    {
        ResetTeamListSlide();
        var settleSq = SlideSettlePixels * SlideSettlePixels;
        for (var i = 0; i < _units.Count; i++)
        {
            var unit = _units[i];
            var card = TeamListCardAt(i);
            if (card == null || card.Visual == null || !card.gameObject.activeInHierarchy) continue;
            var currentCol = TeamListColumnOf(i);
            Vector3 previousWorldPos;
            if (activePortals != null && activePortals.TryGetValue(unit, out var portal) && portal.TargetCol == currentCol)
            {
                previousWorldPos = portal.Pos;
            }
            else
            {
                if (unit != draggedUnit && previousIndices != null && previousIndices.TryGetValue(unit, out var oldIndex))
                {
                    var oldCol = TeamListColumnOf(oldIndex);
                    if (oldCol != currentCol)
                    {
                        var stride = TeamListPortalStride();
                        if (stride > 0f)
                        {
                            card.Visual.anchoredPosition = new Vector2(0f, currentCol > oldCol ? stride : -stride);
                        }
                        continue;
                    }
                }
                if (!previousPositions.TryGetValue(unit, out previousWorldPos)) continue;
            }
            var localDelta = card.transform.InverseTransformPoint(previousWorldPos);
            var offset = new Vector2(localDelta.x, localDelta.y);
            if (offset.sqrMagnitude < settleSq) continue;
            card.Visual.anchoredPosition = offset;
        }
    }

    private void ResetTeamListSlide()
    {
        _slideVelocities.Clear();
        ClearPortalProxies();
        foreach (var column in _teamListColumns)
        {
            ResetCardVisuals(column.Cards);
        }
    }

    private void ClearPortalProxies()
    {
        foreach (var portal in _portals.Values)
        {
            ClearPortalState(portal);
        }
    }

    private static void ClearPortalState(PortalState portal)
    {
        portal.Unit = null;
        portal.DisplayedUnit = null;
        portal.SourceIndex = -1;
        portal.TargetIndex = -1;
        if (portal.Proxy != null) portal.Proxy.gameObject.SetActive(false);
    }

    private static void ResetCardVisuals(List<SquarePortrait> cards)
    {
        foreach (var card in cards)
        {
            if (card == null || card.Visual == null) continue;
            card.Visual.anchoredPosition = Vector2.zero;
        }
    }

    private void UpdateTeamListSlide()
    {
        if (_teamListContainer == null) return;
        var fromIndex = -1;
        if (_dragPreviewIndex >= 0 && _heldTeamUnit != null)
        {
            fromIndex = _units.IndexOf(_heldTeamUnit);
        }
        UpdatePortalAssignments(fromIndex);
        var settleSq = SlideSettlePixels * SlideSettlePixels;
        for (var i = 0; i < _units.Count; i++)
        {
            var card = TeamListCardAt(i);
            if (card == null || card.Visual == null || !card.gameObject.activeInHierarchy) continue;
            var targetOffset = TeamListSlideTargetOffset(i, fromIndex, card);
            var current = card.Visual.anchoredPosition;
            if (current == targetOffset) continue;
            _slideVelocities.TryGetValue(card, out var velocity);
            var next = Vector2.SmoothDamp(current, targetOffset, ref velocity, _teamListSlideSmoothTime, Mathf.Infinity, Time.unscaledDeltaTime);
            if ((next - targetOffset).sqrMagnitude < settleSq)
            {
                next = targetOffset;
                velocity = Vector2.zero;
            }
            card.Visual.anchoredPosition = next;
            _slideVelocities[card] = velocity;
        }
        UpdatePortalProxies(fromIndex);
    }

    private void UpdatePortalAssignments(int fromIndex)
    {
        if (_teamListColumns.Count <= 1 || _dragPreviewIndex < 0 || fromIndex < 0) return;
        var fromCol = TeamListColumnOf(fromIndex);
        var toCol = TeamListColumnOf(_dragPreviewIndex);
        if (fromCol == toCol) return;
        if (_dragPreviewIndex > fromIndex)
        {
            for (var b = fromCol; b < toCol; b++)
            {
                var sourceIndex = ColumnStartIndex(b + 1);
                var targetIndex = sourceIndex - 1;
                if (sourceIndex >= _units.Count) continue;
                AssignPortal(b, sourceIndex, targetIndex, _units[sourceIndex]);
            }
            return;
        }
        for (var b = toCol; b < fromCol; b++)
        {
            var sourceIndex = ColumnStartIndex(b + 1) - 1;
            var targetIndex = sourceIndex + 1;
            if (sourceIndex >= _units.Count || targetIndex >= _units.Count) continue;
            AssignPortal(b, sourceIndex, targetIndex, _units[sourceIndex]);
        }
    }

    private void AssignPortal(int boundary, int sourceIndex, int targetIndex, DraftUnit unit)
    {
        if (!_portals.TryGetValue(boundary, out var portal))
        {
            portal = new PortalState();
            _portals[boundary] = portal;
        }
        portal.SourceIndex = sourceIndex;
        portal.TargetIndex = targetIndex;
        portal.Unit = unit;
    }

    private void UpdatePortalProxies(int fromIndex)
    {
        foreach (var portal in _portals.Values)
        {
            UpdatePortalProxy(portal, fromIndex);
        }
    }

    private void UpdatePortalProxy(PortalState portal, int fromIndex)
    {
        if (portal.Unit == null || portal.SourceIndex < 0 || portal.TargetIndex < 0)
        {
            if (portal.Proxy != null) portal.Proxy.gameObject.SetActive(false);
            return;
        }
        var sourceCard = TeamListCardAt(portal.SourceIndex);
        var targetCard = TeamListCardAt(portal.TargetIndex);
        if (sourceCard == null || sourceCard.Visual == null || !sourceCard.gameObject.activeInHierarchy
            || targetCard == null || !targetCard.gameObject.activeInHierarchy)
        {
            ClearPortalState(portal);
            return;
        }
        var realY = sourceCard.Visual.anchoredPosition.y;
        if (Mathf.Abs(realY) < SlideSettlePixels)
        {
            var targetOffset = TeamListSlideTargetOffset(portal.SourceIndex, fromIndex, sourceCard);
            if (targetOffset == Vector2.zero)
            {
                ClearPortalState(portal);
                return;
            }
            if (portal.Proxy != null) portal.Proxy.gameObject.SetActive(false);
            return;
        }
        EnsurePortalProxy(portal, portal.Unit);
        var sourceCol = TeamListColumnOf(portal.SourceIndex);
        var targetCol = TeamListColumnOf(portal.TargetIndex);
        if (targetCol < 0 || targetCol >= _teamListColumns.Count || _teamListColumns[targetCol].Container == null)
        {
            ClearPortalState(portal);
            return;
        }
        var targetContainer = _teamListColumns[targetCol].Container;
        var proxyRect = (RectTransform)portal.Proxy.transform;
        if (proxyRect.parent != targetContainer.transform)
        {
            proxyRect.SetParent(targetContainer.transform, false);
        }
        var targetRect = (RectTransform)targetCard.transform;
        proxyRect.anchorMin = targetRect.anchorMin;
        proxyRect.anchorMax = targetRect.anchorMax;
        proxyRect.pivot = targetRect.pivot;
        proxyRect.sizeDelta = targetRect.sizeDelta;
        proxyRect.anchoredPosition = targetRect.anchoredPosition;
        proxyRect.SetAsLastSibling();
        var stride = TeamListPortalStride();
        var proxyY = targetCol > sourceCol ? realY + stride : realY - stride;
        portal.Proxy.Visual.anchoredPosition = new Vector2(0f, proxyY);
        portal.Proxy.gameObject.SetActive(true);
    }

    private void EnsurePortalProxy(PortalState portal, DraftUnit unit)
    {
        if (portal.Proxy == null)
        {
            portal.Proxy = Instantiate(_unitCardPrefab, _teamListContainer.transform);
            var layout = portal.Proxy.gameObject.AddComponent<LayoutElement>();
            layout.ignoreLayout = true;
            var group = portal.Proxy.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            portal.Proxy.Configure(PortraitElements.Health | PortraitElements.Cost);
            portal.Proxy.Button.enabled = false;
        }
        if (portal.DisplayedUnit == unit) return;
        portal.DisplayedUnit = unit;
        Sprite sprite = null;
        if (IdRegistry<EntityAssets>.TryGet(unit.UnitId, out var assets)) sprite = assets.Model2D;
        portal.Proxy.Init(sprite);
        if (IdRegistry<EntityConfig>.TryGet(unit.UnitId, out var config))
        {
            portal.Proxy.SetCost(config.Cost > 0 ? config.Cost : null);
            portal.Proxy.SetHealthVisible(config.Health > 0);
            if (config.Health > 0)
            {
                var teamColor = Color.white;
                if (_uiPalette != null)
                {
                    teamColor = _uiPalette.TeamColorForSide(_map.SideOf(_side), _gridManager.ViewerSide);
                }
                portal.Proxy.Health.SetHealthCount(config.Health);
                portal.Proxy.Health.SetTeamColor(teamColor);
            }
        }
        portal.Proxy.SetArmed(unit == _selected);
    }

    private Vector2 TeamListSlideTargetOffset(int index, int fromIndex, SquarePortrait card)
    {
        if (_dragPreviewIndex < 0 || fromIndex < 0 || index == fromIndex) return Vector2.zero;
        var previewSlot = index;
        if (_dragPreviewIndex > fromIndex && index > fromIndex && index <= _dragPreviewIndex)
        {
            previewSlot = index - 1;
        }
        else if (_dragPreviewIndex < fromIndex && index >= _dragPreviewIndex && index < fromIndex)
        {
            previewSlot = index + 1;
        }
        if (previewSlot == index) return Vector2.zero;
        var sourceCol = TeamListColumnOf(index);
        var targetCol = TeamListColumnOf(previewSlot);
        if (sourceCol != targetCol)
        {
            var stride = TeamListPortalStride();
            return new Vector2(0f, targetCol > sourceCol ? -stride : stride);
        }
        var targetCard = TeamListCardAt(previewSlot);
        if (targetCard == null || !targetCard.gameObject.activeInHierarchy) return Vector2.zero;
        var localDelta = card.transform.InverseTransformPoint(targetCard.transform.position);
        return new Vector2(localDelta.x, localDelta.y);
    }

    private void ReorderTeamUnit(
        DraftUnit unit,
        Vector2 screenPoint,
        Dictionary<DraftUnit, Vector3> previousPositions,
        Dictionary<DraftUnit, int> previousIndices,
        Dictionary<DraftUnit, (Vector3 Pos, int TargetCol)> activePortals)
    {
        var fromIndex = _units.IndexOf(unit);
        if (fromIndex < 0) return;
        var targetIndex = TeamListDropIndex(fromIndex, screenPoint);
        if (targetIndex == fromIndex)
        {
            Select(unit);
            ApplyTeamListSlideFrom(previousPositions, previousIndices, unit, activePortals);
            return;
        }
        _units.RemoveAt(fromIndex);
        _units.Insert(targetIndex, unit);
        _selected = unit;
        Save();
        Rebuild();
        ApplyTeamListSlideFrom(previousPositions, previousIndices, unit, activePortals);
    }

    private bool IsPointerOverTeamList(Vector2 screenPoint)
    {
        foreach (var column in _teamListColumns)
        {
            if (column.Panel == null || !column.Panel.activeInHierarchy) continue;
            if (RectTransformUtility.RectangleContainsScreenPoint((RectTransform)column.Panel.transform, screenPoint))
            {
                return true;
            }
        }
        return false;
    }

    private void SetSourceCardVisible(bool visible)
    {
        if (_dragSourceCard == null) return;
        var group = _dragSourceCard.GetComponent<CanvasGroup>();
        if (group == null) group = _dragSourceCard.gameObject.AddComponent<CanvasGroup>();
        group.alpha = visible ? 1f : 0f;
    }

    private void EndDrag()
    {
        _dragging = false;
        _draggingFromCard = false;
        _dragPreviewIndex = -1;
        _previewHoverPosition = SavedUnit.Unplaced;
        _unitScroll.enabled = true;
        ClearPortalProxies();
        SetSourceCardVisible(true);
        _dragSourceCard = null;
        if (_ghost != null) Destroy(_ghost);
        if (_dragPortrait != null)
        {
            Destroy(_dragPortrait.gameObject);
            _dragPortrait = null;
        }
        _gridManager.Renderer.Entities.HideModel(null);
        RefreshHighlights();
    }

    private void MoveGhost()
    {
        var pointerPos = Pointer.current.position.ReadValue();
        if (_draggingFromCard && !_cardMoved)
        {
            _cardMoved = Vector2.Distance(pointerPos, _cardPressPoint) > EventSystem.current.pixelDragThreshold;
            if (_cardMoved) SetSourceCardVisible(false);
        }
        if (_draggingFromCard && !_cardMoved)
        {
            _dragPreviewIndex = -1;
            if (_ghost != null) _ghost.SetActive(false);
            if (_dragPortrait != null) _dragPortrait.gameObject.SetActive(false);
            return;
        }
        var renderer = _gridManager.Renderer;
        if (_gridManager.Input.CellUnderPointer() is { } cell && IsLegal(cell.Position.Dim1))
        {
            _dragPreviewIndex = -1;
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
            if (_heldTeamUnit != null && IsPointerOverTeamList(pointerPos))
            {
                var fromIndex = _units.IndexOf(_heldTeamUnit);
                _dragPreviewIndex = fromIndex >= 0 ? TeamListDropIndex(fromIndex, pointerPos) : -1;
            }
            else
            {
                _dragPreviewIndex = -1;
            }
            return;
        }
        _dragPreviewIndex = -1;
        if (_ghost != null) _ghost.SetActive(true);
        var dragBase = renderer.CellCenter(new GridPosition(_gridManager.GridState, 0), _dragLift);
        var ray = _gridManager.MainCamera.ScreenPointToRay(pointerPos);
        if (!new Plane(Vector3.up, dragBase).Raycast(ray, out var distance)) return;
        _ghost.transform.position = ray.GetPoint(distance);
    }

    private void ShowOnSummonPreview(GridPosition position)
    {
        var highlights = _gridManager.Renderer.Highlights;
        highlights.Clear();
        highlights.Highlight(new HashSet<GridPosition> { position }, HighlightType.ConfirmTarget);
        var unitId = _selected?.UnitId ?? _armedUnitId;
        if (string.IsNullOrEmpty(unitId) || !IdRegistry<EntityConfig>.TryGet(unitId, out var config)) return;
        var previewEntity = _map.CreateEntity(config, _side);
        if (!previewEntity.TryGetComponent<AbilityComponent>(out var abilities)) return;
        var origin = new GridSource(_gridManager.GridState, position, previewEntity);
        var effectTiles = new HashSet<GridPosition>();
        foreach (var ability in abilities.List)
        {
            if (ability.Trigger == null || ability.Trigger.On != GameEvent.Summoned || ability.Area == null) continue;
            var steps = ability.Area.GetGridSteps(origin);
            foreach (var tile in steps.GetPositions()) effectTiles.Add(tile);
        }
        if (effectTiles.Count > 0) highlights.Highlight(effectTiles, HighlightType.EffectArea);
    }

    private int PointerPosition() => _gridManager.Input.CellUnderPointer() is { } cell ? cell.Position.Dim1 : SavedUnit.Unplaced;

    private void Select(DraftUnit unit)
    {
        _selected = unit;
        _armedUnitId = null;
        Reselect();
    }

    private void Deselect()
    {
        _selected = null;
        _armedUnitId = null;
        Reselect();
    }

    private bool IsLegal(int position)
    {
        if (!IsOpenSpawn(position)) return false;
        if (_selected != null) return true;
        if (_armedUnitId == null) return false;
        return _units.Exists(u => u.UnitId == _armedUnitId) || Cost() + CostOf(_armedUnitId) <= _map.MaxTeamCost;
    }

    private void Commit(int position)
    {
        if (_selected != null)
        {
            Move(_selected, position);
            return;
        }
        var unit = _units.Find(u => u.UnitId == _armedUnitId);
        if (unit == null)
        {
            unit = new DraftUnit { UnitId = _armedUnitId, Positions = new int[_map.PlayerCount] };
            for (var i = 0; i < unit.Positions.Length; i++) unit.Positions[i] = SavedUnit.Unplaced;
            _units.Add(unit);
        }
        _armedUnitId = null;
        Move(unit, position);
    }

    private void Move(DraftUnit unit, int position)
    {
        unit.Positions[_side - 1] = position;
        if (_map.IsSymmetric) CopyToOtherSeats(unit, position);
        _selected = _teamListContainer != null ? unit : null;
        if (_teamListContainer == null) Save();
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

    private void ToggleSide()
    {
        _side = _side % _map.PlayerCount + 1;
        _selected = null;
        _armedUnitId = null;
        Rebuild();
    }

    private string FileId(string teamName) => SavedTeam.FileIdOf(_map.Id, teamName);

    private string NextNewTeamName()
    {
        for (var i = 1; ; i++)
        {
            var name = $"{NewTeamName} {i}";
            if (!JsonHandler.Exists(FileId(name))) return name;
        }
    }

    private void Save()
    {
        if (_units.Count == 0)
        {
            if (_loadedId != null)
            {
                JsonHandler.Delete(FileId(_loadedId));
                _loadedId = null;
                _teamId = null;
                LoadTeams();
            }
            return;
        }
        var savePositions = _teamListContainer == null;
        if (_loadedId == null)
        {
            _loadedId = _draftName ?? NextNewTeamName();
            _draftName = null;
            _teamId = _loadedId;
            var saved = Draft(_loadedId, savePositions);
            JsonHandler.SaveData(saved.FileId, saved);
            LoadTeams();
            return;
        }
        var current = Draft(_loadedId, savePositions);
        JsonHandler.SaveData(current.FileId, current);
    }

    private void BeginRename()
    {
        _teamDropdown.interactable = false;
        _teamDropdown.captionText.gameObject.SetActive(false);
        _nameField.gameObject.SetActive(true);
        _nameField.SetTextWithoutNotify(_loadedId ?? _draftName ?? NextNewTeamName());
        _nameField.Select();
        _nameField.ActivateInputField();
    }

    private void EndRename(string text)
    {
        if (!_nameField.gameObject.activeSelf) return;
        _nameField.gameObject.SetActive(false);
        _teamDropdown.captionText.gameObject.SetActive(true);
        _teamDropdown.interactable = true;
        var currentName = _loadedId ?? _draftName ?? NextNewTeamName();
        var name = text.Trim();
        if (name == currentName) return;
        if (NameIssue(name) is { } issue)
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
        var renamed = Draft(name, _teamListContainer == null);
        JsonHandler.SaveData(renamed.FileId, renamed);
        if (!string.Equals(name, _loadedId, StringComparison.OrdinalIgnoreCase)) JsonHandler.Delete(FileId(_loadedId));
        _loadedId = name;
        _teamId = name;
        LoadTeams();
        RefreshTeamOptions();
    }

    private string NameIssue(string name)
    {
        if (name.Length == 0) return "Team name is empty";
        if (name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) return "Team name has an invalid character";
        if (!string.Equals(name, _loadedId, StringComparison.OrdinalIgnoreCase) && JsonHandler.Exists(FileId(name))) return $"A team named {name} already exists";
        return null;
    }

    private void Open(SavedTeam team)
    {
        ResetTeamListSlide();
        _units.Clear();
        foreach (var saved in team.Units)
        {
            var positions = new int[_map.PlayerCount];
            for (var seat = 1; seat <= positions.Length; seat++)
            {
                positions[seat - 1] = _teamListContainer != null ? SavedUnit.Unplaced : saved.PositionFor(seat);
            }
            _units.Add(new DraftUnit { UnitId = saved.UnitId, Positions = positions });
        }
        _loadedId = team.Id;
        _teamId = team.Id;
        _draftName = null;
        _selected = null;
        _armedUnitId = null;
        _previousTeamCount = _units.Count;
        _teamListExpanded = false;
        LoadTeams();
        Rebuild();
    }

    private void OpenValidTeamOrNew(string preferredTeamId)
    {
        var teams = TeamsForMap();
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
            var issue = ValidateTeam(team);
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

    private string ValidateTeam(SavedTeam team)
    {
        var issue = team.Validate(_map);
        if (issue != null) return issue;
        foreach (var unit in team.Units)
        {
            if (!IdRegistry<EntityAssets>.TryGet(unit.UnitId, out var assets) || assets.Model3D == null)
                return $"unit '{unit.UnitId}' is missing visuals";
        }
        return null;
    }

    private void NewTeam()
    {
        ResetTeamListSlide();
        if (_loadedId != null && _units.Count == 0)
        {
            JsonHandler.Delete(FileId(_loadedId));
            _loadedId = null;
        }
        _units.Clear();
        _loadedId = null;
        _teamId = null;
        _draftName = null;
        _selected = null;
        _armedUnitId = null;
        _previousTeamCount = 0;
        _teamListExpanded = false;
        LoadTeams();
        Rebuild();
    }

    private const int TeamOffset = 1;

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
            JsonHandler.Delete(FileId(_loadedId));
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
        _teams.AddRange(TeamsForMap());
    }

    private void DeleteEmptyTeams()
    {
        var currentFileId = _loadedId != null ? FileId(_loadedId) : null;
        foreach (var id in JsonHandler.Ids())
        {
            if (string.Equals(id, currentFileId, StringComparison.OrdinalIgnoreCase)) continue;
            var team = LoadSyncedTeam(id);
            if (team == null) continue;
            if (team.Units.Count == 0) JsonHandler.Delete(team.FileId);
        }
    }

    private SavedTeam LoadSyncedTeam(string fileId)
    {
        SavedTeam team;
        try
        {
            team = JsonHandler.LoadData<SavedTeam>(fileId);
        }
        catch (Exception exception)
        {
            LogError($"Deleting unreadable team '{fileId}': {exception.Message}");
            JsonHandler.Delete(fileId);
            return null;
        }
        if (team == null || string.IsNullOrWhiteSpace(team.MapId))
        {
            LogError($"Deleting unreadable team '{fileId}'");
            JsonHandler.Delete(fileId);
            return null;
        }
        var prefix = $"{team.MapId}_";
        if (fileId.StartsWith(prefix, StringComparison.Ordinal))
        {
            var syncedId = fileId.Substring(prefix.Length);
            if (!string.Equals(team.Id, syncedId, StringComparison.Ordinal))
            {
                team = new SavedTeam(syncedId, team.MapId, team.Units);
                JsonHandler.SaveData(team.FileId, team);
            }
            return team;
        }
        var migratedId = string.IsNullOrWhiteSpace(team.Id) ? fileId : team.Id;
        team = new SavedTeam(migratedId, team.MapId, team.Units);
        JsonHandler.SaveData(team.FileId, team);
        if (!string.Equals(fileId, team.FileId, StringComparison.OrdinalIgnoreCase)) JsonHandler.Delete(fileId);
        return team;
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
        if (_loadedId == null) _teamDropdown.captionText.text = _draftName ?? NextNewTeamName();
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
        _side = 1;
        _loadedId = null;
        DeleteEmptyTeams();
        OpenValidTeamOrNew(null);
    }

    private List<SavedTeam> TeamsForMap()
    {
        var teams = new List<SavedTeam>();
        foreach (var id in JsonHandler.Ids())
        {
            var team = LoadSyncedTeam(id);
            if (team != null && team.MapId == _map.Id) teams.Add(team);
        }
        teams.Sort((a, b) => string.Compare(a.Id, b.Id, StringComparison.OrdinalIgnoreCase));
        return teams;
    }

    private void Rebuild()
    {
        _gridManager.Restart(_map, Seeds());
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
            else if (IdRegistry<EntityConfig>.TryGet(_selected.UnitId, out var selectedConfig))
            {
                _entityView.ShowDetached(_map.CreateEntity(selectedConfig, _side));
            }
            else
            {
                _entityView.ShowDetached(null);
            }
        }
        else if (_armedUnitId != null && IdRegistry<EntityConfig>.TryGet(_armedUnitId, out var config)) _entityView.ShowDetached(_map.CreateEntity(config, _side));
        else _entityView.ShowDetached(null);
        RefreshHighlights();
        RefreshPanel();
    }

    private void RefreshHighlights()
    {
        if (_gridManager.Player.State is AbilityInputState) return;
        var highlights = _gridManager.Renderer.Highlights;
        highlights.Clear();
        if (_map.RosterMode) return;
        var selected = _gridManager.Player.CurrentSelection?.Position.Dim1;
        var starts = new HashSet<GridPosition>();
        var state = _gridManager.GridState;
        for (var i = 0; i < state.Size; i++)
            if (IsSpawn(i) && i != selected) starts.Add(new GridPosition(state, i));
        highlights.Highlight(starts, HighlightType.StartingPositions);
    }

    private DraftUnit PlacedUnit(string unitId) => _units.Find(u => u.UnitId == unitId && u.Positions[_side - 1] != SavedUnit.Unplaced);

    private void Reorder(IReadOnlyList<int> uids)
    {
        var state = _gridManager.GridState;
        var ordered = new List<DraftUnit>();
        foreach (var uid in uids)
            if (state.GetEntityByUid(uid) is { } entity && UnitAt(entity.Position.Dim1) is { } unit) ordered.Add(unit);
        foreach (var unit in _units)
            if (!ordered.Contains(unit)) ordered.Add(unit);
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

    private int Cost()
    {
        if (_teamListContainer != null)
        {
            var total = 0;
            foreach (var unit in _units) total += CostOf(unit.UnitId);
            return total;
        }
        var cost = 0;
        foreach (var entity in _gridManager.GridState.ResolutionOrder.Entities)
        {
            if (!entity.TryGetComponent<ControlComponent>(out var control) || control.PlayerController != _side) continue;
            if (!IdRegistry<EntityAssets>.TryGet(entity.Id, out var assets) || assets.Model3D == null) continue;
            cost += CostOf(entity.Id);
        }
        return cost;
    }

    private static int CostOf(string unitId) => IdRegistry<EntityConfig>.TryGet(unitId, out var config) ? config.Cost : 0;

    private void BindPanel()
    {
        var maps = new List<GridDefinition>(MapConfigs.All());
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
        _filter.Changed += ApplyFilter;
        BuildUnitGrid();
    }

    private void BuildUnitGrid()
    {
        var configs = new List<EntityConfig>();
        foreach (var field in ContentRegistry.UnitConfigType.GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static))
        {
            if (field.GetValue(null) is not EntityConfig { Cost: > 0 } config) continue;
            if (!IdRegistry<EntityAssets>.TryGet(config.Id, out var assets) || assets.Model3D == null) continue;
            configs.Add(config);
        }
        configs.Sort((a, b) => a.Cost != b.Cost ? a.Cost.CompareTo(b.Cost) : string.Compare(DisplayNames.Of(a), DisplayNames.Of(b), StringComparison.Ordinal));
        foreach (var config in configs)
        {
            IdRegistry<EntityAssets>.TryGet(config.Id, out var assets);
            var card = Instantiate(_unitCardPrefab, _unitGrid);
            card.Configure(_unitCardElements);
            card.Button.HoldTime = _teamListContainer != null ? float.PositiveInfinity : _unitCardHoldTime;
            card.Init(assets.Model2D);
            card.SetCost(config.Cost);
            var cardConfig = config;
            card.Button.OnClickCompleted += () => PressCard(cardConfig);
            if (_teamListContainer == null)
            {
                card.Button.OnHoldTriggered += () => HoldCard(cardConfig);
            }
            _cards.Add((config, card));
        }
    }

    private void ApplyFilter()
    {
        foreach (var (config, card) in _cards) card.gameObject.SetActive(_filter.Matches(DisplayNames.Of(config), config.Cost));
    }

    private void RefreshPanel()
    {
        _costText.text = $"Cost {Cost()} / {_map.MaxTeamCost}";
        foreach (var (config, card) in _cards)
        {
            card.SetArmed(config.Id == _armedUnitId);
            var drafted = _teamListContainer != null
                ? _units.Exists(u => u.UnitId == config.Id)
                : PlacedUnit(config.Id) != null;
            card.SetPlaced(drafted);
        }
        RefreshTeamList();
        RefreshTeamOptions();
    }

    private void ResizeTeamListRail(int slots)
    {
        if (_teamListContainer is not GridLayoutGroup grid || _teamListContainer.transform.parent is not RectTransform rail) return;
        var count = Mathf.Max(1, slots);
        var height = grid.padding.top + grid.padding.bottom + count * grid.cellSize.y + (count - 1) * grid.spacing.y;
        var size = rail.sizeDelta;
        if (!Mathf.Approximately(size.y, height)) rail.sizeDelta = new Vector2(size.x, height);
    }

    private void RefreshTeamList()
    {
        if (_teamListColumns.Count == 0) return;
        var activeCap = ActiveTeamListCapacity();
        ResizeTeamListRail(activeCap);
        var teamColor = Color.white;
        if (_uiPalette != null)
        {
            teamColor = _uiPalette.TeamColorForSide(_map.SideOf(_side), _gridManager.ViewerSide);
        }
        if (_teamListOverflowPanel == null || _teamListOverflowContainer == null)
        {
            _activeOverflowColumns = 0;
            RenderTeamListColumn(_teamListColumns[0], 0, 0, _units.Count, teamColor);
            _previousTeamCount = _units.Count;
            if (_teamListExpandButton != null) _teamListExpandButton.gameObject.SetActive(false);
            ApplyTeamListExpandState();
            return;
        }
        var backupCap = BackupColumnCapacity();
        var overflowCount = Mathf.Max(0, _units.Count - activeCap);
        var overflowColumns = overflowCount > 0 ? (overflowCount + backupCap - 1) / backupCap : 0;
        var totalColumns = 1 + overflowColumns;
        EnsureTeamListColumns(totalColumns);
        _activeOverflowColumns = overflowColumns;
        for (var c = 0; c < _teamListColumns.Count; c++)
        {
            var startIndex = ColumnStartIndex(c);
            var count = Mathf.Clamp(_units.Count - startIndex, 0, ColumnCapacity(c));
            RenderTeamListColumn(_teamListColumns[c], c, startIndex, count, teamColor);
        }
        if (overflowCount > 0 && _units.Count > _previousTeamCount) _teamListExpanded = true;
        if (overflowCount == 0) _teamListExpanded = false;
        _previousTeamCount = _units.Count;
        if (_teamListExpandButton != null) _teamListExpandButton.gameObject.SetActive(overflowCount > 0);
        ApplyTeamListExpandState();
    }

    private void RenderTeamListColumn(
        TeamListColumn column,
        int columnIndex,
        int startIndex,
        int count,
        Color teamColor)
    {
        if (column.Container == null) return;
        var cards = column.Cards;
        while (cards.Count < count)
        {
            var slotIndex = cards.Count;
            var card = Instantiate(_unitCardPrefab, column.Container.transform);
            card.Configure(PortraitElements.Health | PortraitElements.Cost);
            card.Button.HoldTime = _unitCardHoldTime;
            var cardColumn = columnIndex;
            var cardSlot = slotIndex;
            card.Button.OnHoldTriggered += () => HoldTeamListCard(ColumnStartIndex(cardColumn) + cardSlot);
            cards.Add(card);
        }
        for (var i = 0; i < cards.Count; i++)
        {
            var active = i < count;
            cards[i].gameObject.SetActive(active);
            if (!active) continue;
            var unit = _units[startIndex + i];
            Sprite sprite = null;
            if (IdRegistry<EntityAssets>.TryGet(unit.UnitId, out var assets)) sprite = assets.Model2D;
            cards[i].Init(sprite);
            if (IdRegistry<EntityConfig>.TryGet(unit.UnitId, out var config))
            {
                cards[i].SetCost(config.Cost > 0 ? config.Cost : null);
                if (config.Health > 0)
                {
                    cards[i].SetHealthVisible(true);
                    cards[i].Health.SetHealthCount(config.Health);
                    cards[i].Health.SetTeamColor(teamColor);
                }
            }
            cards[i].SetArmed(unit == _selected);
        }
    }

    private void ToggleTeamListExpand()
    {
        _teamListExpanded = !_teamListExpanded;
        ApplyTeamListExpandState();
    }

    private void ApplyTeamListExpandState()
    {
        for (var i = 1; i < _teamListColumns.Count; i++)
        {
            var panel = _teamListColumns[i].Panel;
            if (panel == null) continue;
            panel.SetActive(_teamListExpanded && i <= _activeOverflowColumns);
        }
        if (_teamListExpandArrow != null)
        {
            _teamListExpandArrow.localRotation = Quaternion.Euler(0f, 0f, _teamListExpanded ? 90f : -90f);
        }
    }
}
