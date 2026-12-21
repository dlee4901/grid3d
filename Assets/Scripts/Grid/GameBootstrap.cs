using System;
using System.Collections.Generic;
using UnityEngine;

public class GameBootstrap : LoggableBehaviour
{
    private enum StartMode { Local, Steam }

    private static bool _contentRegistered;
    private static bool _gameContentRegistered;

    [SerializeField] private GridManager _gridManager;
    [SerializeField] private List<EntityAssets> _entityAssets;
    [SerializeField] private List<StatusAssets> _statusAssets;
    [SerializeField] private List<AbilityVisuals> _abilityVisuals;
    [SerializeField] private bool _autoStart = true;
    [SerializeField] private bool _cardManaMode = true;
    [SerializeField] private string _mapId = "Arena_7x7";
    [SerializeField] private string _team1Id;
    [SerializeField] private string _team2Id;
    [SerializeField] private StartMode _startMode = StartMode.Local;

    private void Start()
    {
        if (!_autoStart) return;

        RegisterContent();
        var request = MatchRequest.Current ?? DefaultRequest();
        if (!IdRegistry<GridDefinition>.TryGet(request.MapId, out var definition))
        {
            LogError($"{request.MapId} not found");
            return;
        }

        if (_cardManaMode && !definition.CardManaMode)
        {
            definition = definition.WithCardManaMode();
        }
        if (definition.CardManaMode)
        {
            CardHandView.EnsureAttached(_gridManager);
        }

        if (request.Online)
        {
            StartOnline(definition, request);
            return;
        }
        StartLocal(definition, request);
    }

    private MatchRequest DefaultRequest()
    {
        var online = _startMode == StartMode.Steam;
        var teamIds = online ? new[] { _team1Id } : new[] { _team1Id, _team2Id };
        return new MatchRequest(_mapId, teamIds, TimeRange.Default, online);
    }

    private SavedTeam LoadTeam(string id, GridDefinition definition)
    {
        var fileId = SavedTeam.FileIdOf(definition.Id, id);
        if (!JsonHandler.Exists(fileId) && JsonHandler.Exists(id)) fileId = id;
        var saved = JsonHandler.LoadData<SavedTeam>(fileId);
        if (!string.Equals(saved.Id, id, StringComparison.Ordinal))
        {
            saved = new SavedTeam(id, saved.MapId, saved.Units);
            JsonHandler.SaveData(saved.FileId, saved);
        }
        if (saved.Validate(definition) is { } issue) LogError($"Team '{saved.Id}': {issue}");
        return saved;
    }

    private void StartOnline(GridDefinition definition, MatchRequest request)
    {
        var saved = LoadTeam(request.TeamIds[0], definition);
        var hostTeam = saved.ForSeat(1, definition);
        var guestTeam = saved.ForSeat(2, definition);
        ValidateContent(definition, new[] { hostTeam, guestTeam });
        _gridManager.StartAuditRecording("Online");
        gameObject.AddComponent<SteamMatchController>().Init(_gridManager, definition, hostTeam, guestTeam, request.TimeRange);
    }

    private void StartLocal(GridDefinition definition, MatchRequest request)
    {
        var teams = new List<TeamData>();
        var playerIds = new List<string>();
        for (var seat = 1; seat <= definition.PlayerCount; seat++)
        {
            var teamId = request.TeamIds[System.Math.Min(definition.SideOf(seat), request.TeamIds.Count) - 1];
            teams.Add(LoadTeam(teamId, definition).ForSeat(seat, definition));
            playerIds.Add($"local-{seat}");
        }
        ValidateContent(definition, teams);

        var setup = new MatchSetup(definition.Id, playerIds, teams, request.TimeRange.MinMs);
        var issue = setup.Validate(definition);
        if (issue != null)
        {
            LogError($"Match setup invalid: {issue}");
            return;
        }
        _gridManager.StartAuditRecording("Local");
        _gridManager.StartGame(definition, setup.SeedCommands(), 0, setup.StartingTimeMs);
    }

    private void ValidateContent(GridDefinition map, IReadOnlyList<TeamData> teams)
    {
        foreach (var issue in RegistryValidator.Validate(map, teams)) LogError(issue);

        var spawnable = new HashSet<string>();
        foreach (var team in teams)
        foreach (var unit in team.UnitStartPositions) spawnable.Add(unit.UnitId);
        if (map.EntityStartPositions != null) foreach (var spec in map.EntityStartPositions) spawnable.Add(spec.EntityId);
        foreach (var id in spawnable)
        {
            if (!IdRegistry<EntityConfig>.TryGet(id, out var entityConfig)) continue;
            if (!entityConfig.IsSpell)
            {
                if (!IdRegistry<EntityAssets>.TryGet(id, out var assets))
                    LogError($"Entity '{id}' has no EntityAssets (no model/sprite)");
                else if (assets.Model3D == null)
                    LogError($"Entity '{id}' is missing Model3D");
            }
            foreach (var abilityId in entityConfig.Abilities)
                if (!IdRegistry<AbilityVisuals>.TryGet(abilityId, out _)) LogError($"Ability '{abilityId}' on '{id}' has no AbilityVisuals (no icon)");
        }
    }

    public void RegisterContent()
    {
        if (_contentRegistered) return;
        _contentRegistered = true;
        RegisterGameContent();
        RegistryManager.Register(_entityAssets);
        RegistryManager.Register(_statusAssets);
        RegistryManager.Register(_abilityVisuals);
        ValidateEntityModels();
    }

    private void ValidateEntityModels()
    {
        foreach (var config in IdRegistry<EntityConfig>.All)
        {
            if (config.IsSpell) continue;
            if (!IdRegistry<EntityAssets>.TryGet(config.Id, out var assets))
                LogError($"Entity '{config.Id}' has no EntityAssets");
            else if (assets.Model3D == null)
                LogError($"Entity '{config.Id}' is missing Model3D");
        }
    }

    public static void RegisterGameContent()
    {
        if (_gameContentRegistered) return;
        _gameContentRegistered = true;
        ContentRegistry.RegisterAll();
    }
}
