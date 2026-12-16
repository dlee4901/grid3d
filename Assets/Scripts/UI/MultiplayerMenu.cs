using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MultiplayerMenu : LoggableBehaviour
{
    [Serializable]
    private struct TeamRow
    {
        public GameObject Root;
        public TMP_Text Label;
        public TMP_Dropdown Dropdown;
    }

    private const string GameScene = "GameSceneV2";
    private const string MainMenuScene = "MainMenuScene";
    private const int MinutesPerStep = 5;
    private const int MsPerMinute = 60_000;
    private const int SideCount = 2;

    [SerializeField] private GameBootstrap _bootstrap;
    [SerializeField] private GridManager _gridManager;
    [SerializeField] private CameraRig _cameraRig;
    [SerializeField] private InteractableUI _back;
    [SerializeField] private InteractableUI _onlineButton;
    [SerializeField] private InteractableUI _localButton;
    [SerializeField] private TMP_Dropdown _mapDropdown;
    [SerializeField] private RangeSlider _timeRange;
    [SerializeField] private TMP_Text _timeText;
    [SerializeField] private TeamRow[] _teamRows;
    [SerializeField] private InteractableUI _startButton;
    [SerializeField] private UIPalette _uiPalette;
    [SerializeField] private Color32 _selectedColor = new(255, 255, 255, 255);
    [SerializeField] private Color32 _unselectedColor = new(255, 255, 255, 96);

    private static bool _online;
    private static string _mapId;
    private static int _lowSteps = 2;
    private static int _highSteps = 4;
    private static int _localSteps = 2;
    private static readonly string[] _teamIds = new string[SideCount];

    private readonly List<GridDefinition> _maps = new();
    private readonly List<SavedTeam> _validTeams = new();
    private bool _startReady;

    private GridDefinition Map => _mapId != null && IdRegistry<GridDefinition>.TryGet(_mapId, out var map) ? map : null;
    private int ShownRows => Map == null ? 0 : _online ? 1 : SideCount;

    private void Start()
    {
        _bootstrap.RegisterContent();
        _back.OnClickCompleted += () => SceneManager.LoadScene(MainMenuScene);
        _onlineButton.OnClickCompleted += () => SetOnline(true);
        _localButton.OnClickCompleted += () => SetOnline(false);
        _mapDropdown.onValueChanged.AddListener(SelectMap);
        _timeRange.Changed += SetTime;
        for (var i = 0; i < _teamRows.Length; i++)
        {
            var seat = i;
            _teamRows[i].Dropdown.onValueChanged.AddListener(index => SelectTeam(seat, index));
        }
        _startButton.OnClickCompleted += StartMatch;
        ApplyTimeMode();
        RefreshMaps();
    }

    private void SetOnline(bool online)
    {
        if (online == _online) return;
        _online = online;
        ApplyTimeMode();
        RefreshMaps();
    }

    private void SelectMap(int index)
    {
        _mapId = _maps[index].Id;
        RefreshTeams();
    }

    private void ApplyTimeMode()
    {
        _timeRange.Single = !_online;
        if (_online) _timeRange.SetValues(_lowSteps, _highSteps);
        else _timeRange.SetValues(_localSteps, _localSteps);
        ShowTime();
    }

    private void SetTime()
    {
        if (_online)
        {
            _lowSteps = _timeRange.Low;
            _highSteps = _timeRange.High;
        }
        else
        {
            _localSteps = _timeRange.High;
        }
        ShowTime();
    }

    private void ShowTime()
    {
        if (!_online)
        {
            _timeText.text = $"{_localSteps * MinutesPerStep} min";
            return;
        }
        var low = _lowSteps * MinutesPerStep;
        var high = _highSteps * MinutesPerStep;
        _timeText.text = low == high ? $"{low} min" : $"{low}–{high} min";
    }

    private void SelectTeam(int seat, int index)
    {
        if (index == _validTeams.Count)
        {
            CreateTeam();
            return;
        }
        _teamIds[seat] = index >= 0 && index < _validTeams.Count ? _validTeams[index].Id : null;
        RefreshStart();
        ShowBoard();
    }

    private void RefreshMaps()
    {
        Tint(_onlineButton, _online);
        Tint(_localButton, !_online);
        _maps.Clear();
        foreach (var map in MapConfigs.All())
            if (!_online || map.Format == MatchFormat.OneVsOne) _maps.Add(map);
        _maps.Sort(CompareMaps);
        if (_maps.FindIndex(map => map.Id == _mapId) < 0) _mapId = _maps.Count > 0 ? _maps[0].Id : null;
        _mapDropdown.ClearOptions();
        _mapDropdown.AddOptions(_maps.ConvertAll(map => $"{DisplayNames.Of(map)} · {map.Format.Label()}"));
        _mapDropdown.SetValueWithoutNotify(_maps.FindIndex(map => map.Id == _mapId));
        RefreshTeams();
    }

    private static int CompareMaps(GridDefinition a, GridDefinition b)
    {
        if (a.Format != b.Format) return a.Format.CompareTo(b.Format);
        if (a.Size != b.Size) return a.Size.CompareTo(b.Size);
        return string.Compare(DisplayNames.Of(a), DisplayNames.Of(b), StringComparison.Ordinal);
    }

    private void RefreshTeams()
    {
        LoadValidTeams();
        RefreshTeamRows();
        RefreshStart();
        ShowBoard();
    }

    private void ShowBoard()
    {
        var map = Map;
        if (map == null) return;
        if (!_gridManager.IsGameStarted)
        {
            _gridManager.StartGame(map, PreviewSeeds());
            return;
        }
        _gridManager.Restart(map, PreviewSeeds());
    }

    private List<Command> PreviewSeeds()
    {
        var seeds = new List<Command>();
        var map = Map;
        for (var seat = 1; seat <= map.PlayerCount; seat++)
        {
            var side = map.SideOf(seat);
            if (side > ShownRows) continue;
            var team = _validTeams.Find(saved => saved.Id == _teamIds[side - 1]);
            if (team == null) continue;
            seeds.Add(new LoadTeamCommand(seat, team.ForSeat(seat)));
        }
        seeds.Add(new SpawnTeamsCommand());
        return seeds;
    }

    private void LoadValidTeams()
    {
        _validTeams.Clear();
        var map = Map;
        if (map == null) return;
        foreach (var id in JsonHandler.Ids())
        {
            var team = JsonHandler.LoadData<SavedTeam>(id);
            if (team.Validate(map) == null) _validTeams.Add(team);
        }
        _validTeams.Sort((a, b) => string.Compare(a.Id, b.Id, StringComparison.OrdinalIgnoreCase));
    }

    private void RefreshTeamRows()
    {
        var options = _validTeams.ConvertAll(team => team.Id);
        options.Add(TeamBuilder.NewTeamOption);
        for (var i = 0; i < _teamRows.Length; i++)
        {
            var row = _teamRows[i];
            var shown = i < ShownRows;
            row.Root.SetActive(shown);
            if (!shown) continue;
            row.Label.text = _online ? "Your team" : $"Player {i + 1}";
            row.Label.color = _online ? Color.white : _uiPalette.TeamColorForSide(i + 1, 1);
            row.Dropdown.ClearOptions();
            row.Dropdown.AddOptions(options);
            var index = _validTeams.FindIndex(team => team.Id == _teamIds[i]);
            if (index < 0) _teamIds[i] = null;
            row.Dropdown.SetValueWithoutNotify(index);
        }
    }

    private void RefreshStart()
    {
        var ready = ShownRows > 0;
        for (var i = 0; i < ShownRows; i++)
            if (_teamIds[i] == null) ready = false;
        _startReady = ready;
        Tint(_startButton, ready);
    }

    private void Tint(InteractableUI button, bool selected)
    {
        button.GetComponentInChildren<TMP_Text>().color = selected ? _selectedColor : _unselectedColor;
    }

    private void CreateTeam()
    {
        if (Map == null) return;
        TeamBuilder.OpenFor(_mapId, true);
    }

    private void StartMatch()
    {
        if (!_startReady) return;
        var teamIds = new List<string>();
        for (var i = 0; i < ShownRows; i++) teamIds.Add(_teamIds[i]);
        var low = _online ? _lowSteps : _localSteps;
        var high = _online ? _highSteps : _localSteps;
        var range = new TimeRange(low * MinutesPerStep * MsPerMinute, high * MinutesPerStep * MsPerMinute);
        MatchRequest.Current = new MatchRequest(_mapId, teamIds, range, _online);
        MatchRequest.Current.Remember();
        _cameraRig.HandOff();
        SceneManager.LoadScene(GameScene);
    }
}
