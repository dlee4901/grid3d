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

    private const int TeamOffset = 1;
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
    private TeamListRail<DraftUnit> _teamList;
    private DraftUnit _heldTeamUnit;
    private int _dragPreviewIndex = -1;
    private int _previewHoverPosition = SavedUnit.Unplaced;

    public static void OpenFor(string mapId, bool newTeam)
    {
        _mapId = mapId;
        _teamId = null;
        _startNewTeam = newTeam;
        GameView.ReturnScene = SceneManager.GetActiveScene().name;
        SceneManager.LoadScene(SceneNames.TeamBuilder);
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
        _gridManager.StartGame(_map, Seeds());
        _gridManager.Input.OnPositionPressed += PressBoard;
        _gridManager.Input.OnPositionSelected += ReleaseOnBoard;
        _gridManager.Input.OnReleasedOffGrid += ReleaseOffBoard;
        _gridManager.Input.OnCancelClicked += CancelClick;
        _gridManager.Player.TargetingChanged += RefreshHighlights;
        if (_resolutionOrder != null) _resolutionOrder.Reordered += Reorder;
        _teamList = new TeamListRail<DraftUnit>(
            _teamListContainer,
            _teamListOverflowContainer,
            _teamListOverflowPanel,
            _teamListExpandButton,
            _teamListExpandArrow,
            _unitCardPrefab,
            _teamListColumnCapacity,
            _unitCardHoldTime,
            _teamListSlideSmoothTime,
            unit => unit.UnitId,
            HoldTeamListCard);
        _teamList.Initialize();
        BindPanel();
        DeleteEmptyTeams();
        var startNew = _startNewTeam;
        _startNewTeam = false;
        if (startNew) NewTeam();
        else OpenValidTeamOrNew(_teamId);
    }

    private void OnDestroy()
    {
        _teamList?.Dispose();
        if (_loadedId != null && _units.Count == 0) JsonHandler.Delete(SavedTeamStore.FileId(_map.Id, _loadedId));
        if (_gridManager == null || _gridManager.Input == null) return;
        _gridManager.Input.OnPositionPressed -= PressBoard;
        _gridManager.Input.OnPositionSelected -= ReleaseOnBoard;
        _gridManager.Input.OnReleasedOffGrid -= ReleaseOffBoard;
        _gridManager.Input.OnCancelClicked -= CancelClick;
        _gridManager.Player.TargetingChanged -= RefreshHighlights;
        if (_resolutionOrder != null) _resolutionOrder.Reordered -= Reorder;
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
        if (_pressedUnit != null && !_dragging && Pointer.current.press.isPressed
            && (Time.unscaledTime - _pressedAt >= _holdTime || PointerPosition() != _pressedPosition))
        {
            StartDrag(_pressedUnit, null, false);
        }
        if (_dragging)
        {
            MoveGhost();
            if (_draggingFromCard && Pointer.current.press.wasReleasedThisFrame) ReleaseCardDrag();
        }
        var fromIndex = _dragPreviewIndex >= 0 && _heldTeamUnit != null ? _units.IndexOf(_heldTeamUnit) : -1;
        _teamList.UpdateSlide(_units, fromIndex, _dragPreviewIndex, _selected, CurrentTeamColor());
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
                _teamList.ResetSlide();
                _units.Remove(existing);
                if (_selected == existing) _selected = null;
                Save();
                Rebuild();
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
        _dragSourceCard = _teamList.CardAt(index, _units.Count);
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
            if (_dragPortrait != null) Destroy(_dragPortrait.gameObject);
            _dragPortrait = PortraitRailUtil.CreateDragPortrait(
                _unitCardPrefab,
                _teamListContainer,
                transform,
                PortraitElements.Health | PortraitElements.Cost,
                _heldTeamUnit.UnitId,
                CurrentTeamColor(),
                hideZeroCost: true);
        }
        if (!fromCard && unit != null && unit.Positions[_side - 1] != SavedUnit.Unplaced)
        {
            _gridManager.Renderer.Entities.HideModel(new GridPosition(_gridManager.GridState, unit.Positions[_side - 1]));
        }
        Reselect();
        MoveGhost();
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
        if (!clicked && heldTeamUnit != null && !(cell is { } legalCell && IsLegal(legalCell.Position.Dim1)) && _teamList.IsPointerOver(pointerPos))
        {
            previousPositions = _teamList.CaptureVisualPositions(_units, heldTeamUnit, _dragPortrait);
            previousIndices = _teamList.CaptureIndices(_units);
            activePortals = _teamList.CaptureActivePortals();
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
            _teamList.ResetSlide();
            _units.Remove(heldTeamUnit);
            _selected = null;
            Save();
            Rebuild();
            return;
        }
        Deselect();
    }

    private void SetSourceCardVisible(bool visible)
    {
        if (_dragSourceCard != null) _dragSourceCard.SetVisible(visible, toggleRaycasts: false);
    }

    private void EndDrag()
    {
        _dragging = false;
        _draggingFromCard = false;
        _dragPreviewIndex = -1;
        _previewHoverPosition = SavedUnit.Unplaced;
        _unitScroll.enabled = true;
        _teamList.ClearPortalProxies();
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
            if (_heldTeamUnit != null && _teamList.IsPointerOver(pointerPos))
            {
                var fromIndex = _units.IndexOf(_heldTeamUnit);
                _dragPreviewIndex = fromIndex >= 0 ? _teamList.DropIndex(fromIndex, _units.Count, pointerPos) : -1;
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
        var unitId = _selected?.UnitId ?? _armedUnitId;
        var facing = GridUtil.DefaultFacing(position, _map.FacingOf(_side));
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
            var positions = new int[_map.PlayerCount];
            for (var i = 0; i < positions.Length; i++) positions[i] = SavedUnit.Unplaced;
            unit = new DraftUnit
            {
                UnitId = _armedUnitId,
                Positions = positions
            };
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
        var savePositions = _teamListContainer == null;
        if (_loadedId == null)
        {
            _loadedId = _draftName ?? SavedTeamStore.NextNewTeamName(_map.Id);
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
        var renamed = Draft(name, _teamListContainer == null);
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
                positions[seat - 1] = _teamListContainer != null ? SavedUnit.Unplaced : saved.PositionFor(seat);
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
        _armedUnitId = null;
        _teamList.ResetForTeam(_units.Count);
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
            var issue = SavedTeamStore.ValidateTeam(team, _map);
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
        _armedUnitId = null;
        _teamList.ResetForTeam(0);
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
        _side = 1;
        _loadedId = null;
        DeleteEmptyTeams();
        OpenValidTeamOrNew(null);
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
        else if (_armedUnitId != null && IdRegistry<EntityConfig>.TryGet(_armedUnitId, out var config))
        {
            _entityView.ShowDetached(_map.CreateEntity(config, _side));
        }
        else
        {
            _entityView.ShowDetached(null);
        }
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
        {
            if (IsSpawn(i) && i != selected) starts.Add(new GridPosition(state, i));
        }
        highlights.Highlight(starts, HighlightType.StartingPositions);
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
        _filter.Changed += ApplyFilter;
        BuildUnitGrid();
    }

    private void BuildUnitGrid()
    {
        var configs = new List<EntityConfig>();
        foreach (var config in IdRegistry<EntityConfig>.All)
        {
            if (config.Cost <= 0) continue;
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
        foreach (var (config, card) in _cards)
        {
            card.gameObject.SetActive(_filter.Matches(DisplayNames.Of(config), config.Cost));
        }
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
        var mainCapacity = _teamListColumnCapacity * Mathf.Max(1, _teamListMainColumns);
        _teamList.Refresh(_units, mainCapacity, _selected, CurrentTeamColor());
        RefreshTeamOptions();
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
        var targetIndex = _teamList.DropIndex(fromIndex, _units.Count, screenPoint);
        if (targetIndex == fromIndex)
        {
            Select(unit);
            _teamList.ApplySlideFrom(_units, previousPositions, previousIndices, unit, activePortals);
            return;
        }
        _units.RemoveAt(fromIndex);
        _units.Insert(targetIndex, unit);
        _selected = unit;
        Save();
        Rebuild();
        _teamList.ApplySlideFrom(_units, previousPositions, previousIndices, unit, activePortals);
    }
}
