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
    [SerializeField] private SquarePortrait _unitCardPrefab;
    [SerializeField] private PortraitElements _unitCardElements = PortraitElements.Cost;
    [SerializeField] private float _unitCardHoldTime;
    [SerializeField] private ScrollRect _unitScroll;
    [SerializeField] private EntityView _entityView;
    [SerializeField] private ResolutionOrderView _resolutionOrder;
    [SerializeField] private float _dragLift = 0.5f;
    [SerializeField] private float _holdTime = 0.25f;

    private static string _mapId = "KOTH_8x8";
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
            LogError($"Map '{_mapId}' not found");
            return;
        }
        _gridManager.StartGame(_map, Seeds());
        _gridManager.Input.OnPositionPressed += PressBoard;
        _gridManager.Input.OnPositionSelected += ReleaseOnBoard;
        _gridManager.Input.OnReleasedOffGrid += ReleaseOffBoard;
        _gridManager.Input.OnCancelClicked += CancelClick;
        _gridManager.Player.TargetingChanged += RefreshHighlights;
        _resolutionOrder.Reordered += Reorder;
        BindPanel();
        DeleteEmptyTeams();
        var startNew = _startNewTeam;
        _startNewTeam = false;
        if (startNew) NewTeam();
        else OpenValidTeamOrNew(_teamId);
    }

    private void OnDestroy()
    {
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
        new SpawnTeamsCommand()
    };

    private SavedTeam Draft(string id)
    {
        var units = new List<SavedUnit>();
        foreach (var unit in _units) units.Add(new SavedUnit(unit.UnitId, (int[])unit.Positions.Clone()));
        return new SavedTeam(id, _map.Id, units);
    }

    private void Update()
    {
        _wasTargeting = _gridManager.Player.State is AbilityInputState;
        if (_pressedUnit != null && !_dragging && Pointer.current.press.isPressed
            && (Time.unscaledTime - _pressedAt >= _holdTime || PointerPosition() != _pressedPosition))
            StartDrag(_pressedUnit, null, false);
        if (!_dragging) return;
        MoveGhost();
        if (_draggingFromCard && Pointer.current.press.wasReleasedThisFrame) ReleaseCardDrag();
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
        if (!_wasTargeting && IsLegal(position))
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
        _units.Remove(pressed);
        _selected = null;
        Save();
        Rebuild();
    }

    private void PressCard(EntityConfig config)
    {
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
        _cardConfig = config;
        _cardPressPoint = Pointer.current.position.ReadValue();
        _cardMoved = false;
        _selectedBeforeCard = _selected;
        _armedBeforeCard = _armedUnitId;
        var placed = PlacedUnit(config.Id);
        StartDrag(placed, placed == null ? config.Id : null, true);
    }

    private GridDirectionFacing GhostFacing(DraftUnit unit, string armedUnitId)
    {
        var state = _gridManager.GridState;
        if (unit != null && state.GetEntity(new GridPosition(state, unit.Positions[_side - 1])) is { } placed) return placed.Facing;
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
        if (unit != null) _gridManager.Renderer.Entities.HideModel(new GridPosition(_gridManager.GridState, unit.Positions[_side - 1]));
        Reselect();
        MoveGhost();
    }

    private void ReleaseCardDrag()
    {
        var cell = _gridManager.Input.CellUnderPointer();
        var clicked = !_cardMoved;
        EndDrag();
        if (clicked)
        {
            _selected = _selectedBeforeCard;
            _armedUnitId = _armedBeforeCard;
            PressCard(_cardConfig);
            return;
        }
        if (cell is { } target && IsLegal(target.Position.Dim1)) Commit(target.Position.Dim1);
        else Deselect();
    }

    private void EndDrag()
    {
        _dragging = false;
        _draggingFromCard = false;
        _unitScroll.enabled = true;
        if (_ghost != null) Destroy(_ghost);
        _gridManager.Renderer.Entities.HideModel(null);
    }

    private void MoveGhost()
    {
        if (_draggingFromCard && !_cardMoved)
        {
            _cardMoved = Vector2.Distance(Pointer.current.position.ReadValue(), _cardPressPoint) > EventSystem.current.pixelDragThreshold;
            _ghost.SetActive(_cardMoved);
        }
        var renderer = _gridManager.Renderer;
        if (_gridManager.Input.CellUnderPointer() is { } cell && IsLegal(cell.Position.Dim1))
        {
            _ghost.transform.position = renderer.CellCenter(cell.Position);
            return;
        }
        var dragBase = renderer.CellCenter(new GridPosition(_gridManager.GridState, 0), _dragLift);
        var ray = _gridManager.MainCamera.ScreenPointToRay(Pointer.current.position.ReadValue());
        if (!new Plane(Vector3.up, dragBase).Raycast(ray, out var distance)) return;
        _ghost.transform.position = ray.GetPoint(distance);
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
        _selected = null;
        Save();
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
        if (_loadedId == null)
        {
            _loadedId = _draftName ?? NextNewTeamName();
            _draftName = null;
            _teamId = _loadedId;
            var saved = Draft(_loadedId);
            JsonHandler.SaveData(saved.FileId, saved);
            LoadTeams();
            return;
        }
        var current = Draft(_loadedId);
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
        var renamed = Draft(name);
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
        _units.Clear();
        foreach (var saved in team.Units)
        {
            var positions = new int[_map.PlayerCount];
            for (var seat = 1; seat <= positions.Length; seat++) positions[seat - 1] = saved.PositionFor(seat);
            _units.Add(new DraftUnit { UnitId = saved.UnitId, Positions = positions });
        }
        _loadedId = team.Id;
        _teamId = team.Id;
        _draftName = null;
        _selected = null;
        _armedUnitId = null;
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
            var state = _gridManager.GridState;
            var gridPosition = new GridPosition(state, _selected.Positions[_side - 1]);
            player.OnPositionSelected(new GridSource(state, gridPosition, state.GetEntity(gridPosition)));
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
        return gridPosition.IsValid() && _map.GetSpawnPlayer(gridPosition) == _side;
    }

    private bool IsOpenSpawn(int position) => IsSpawn(position) && UnitAt(position) == null;

    private int Cost()
    {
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
        foreach (var field in typeof(UnitConfigs).GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static))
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
            card.Button.HoldTime = _unitCardHoldTime;
            card.Init(assets.Model2D);
            card.SetCost(config.Cost);
            var cardConfig = config;
            card.Button.OnClickCompleted += () => PressCard(cardConfig);
            card.Button.OnHoldTriggered += () => HoldCard(cardConfig);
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
            card.SetPlaced(PlacedUnit(config.Id) != null);
        }
        RefreshTeamOptions();
    }
}
