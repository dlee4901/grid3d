using System;
using System.Collections.Generic;
using System.IO;

public static class SavedTeamStore
{
    public const string DefaultTeamName = "New Team";

    public static string FileId(string mapId, string teamName)
    {
        return SavedTeam.FileIdOf(mapId, teamName);
    }

    public static string NextNewTeamName(string mapId)
    {
        for (var i = 1; ; i++)
        {
            var name = $"{DefaultTeamName} {i}";
            if (!JsonHandler.Exists(FileId(mapId, name))) return name;
        }
    }

    public static string NameIssue(string mapId, string loadedId, string name)
    {
        if (name.Length == 0) return "Team name is empty";
        if (name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) return "Team name has an invalid character";
        if (!string.Equals(name, loadedId, StringComparison.OrdinalIgnoreCase) && JsonHandler.Exists(FileId(mapId, name)))
        {
            return $"A team named {name} already exists";
        }
        return null;
    }

    public static string ValidateTeam(SavedTeam team, GridDefinition map, bool requireFullDeck = true)
    {
        var issue = team.Validate(map, requireFullDeck);
        if (issue != null) return issue;
        foreach (var unit in team.Units)
        {
            if (IdRegistry<EntityConfig>.TryGet(unit.UnitId, out var config) && config.IsSpell) continue;
            if (!IdRegistry<EntityAssets>.TryGet(unit.UnitId, out var assets) || assets.Model3D == null)
            {
                return $"unit '{unit.UnitId}' is missing visuals";
            }
        }
        return null;
    }

    public static void DeleteEmptyTeams(string mapId, string activeLoadedId, Action<string> logError)
    {
        var currentFileId = activeLoadedId != null ? FileId(mapId, activeLoadedId) : null;
        foreach (var id in JsonHandler.Ids())
        {
            if (string.Equals(id, currentFileId, StringComparison.OrdinalIgnoreCase)) continue;
            var team = LoadSyncedTeam(id, logError);
            if (team == null) continue;
            if (team.Units.Count == 0) JsonHandler.Delete(team.FileId);
        }
    }

    public static List<SavedTeam> TeamsForMap(string mapId, Action<string> logError)
    {
        var teams = new List<SavedTeam>();
        foreach (var id in JsonHandler.Ids())
        {
            var team = LoadSyncedTeam(id, logError);
            if (team != null && team.MapId == mapId) teams.Add(team);
        }
        teams.Sort((a, b) => string.Compare(a.Id, b.Id, StringComparison.OrdinalIgnoreCase));
        return teams;
    }

    public static SavedTeam LoadSyncedTeam(string fileId, Action<string> logError)
    {
        SavedTeam team;
        try
        {
            team = JsonHandler.LoadData<SavedTeam>(fileId);
        }
        catch (Exception exception)
        {
            logError?.Invoke($"Deleting unreadable team '{fileId}': {exception.Message}");
            JsonHandler.Delete(fileId);
            return null;
        }
        if (team == null || string.IsNullOrWhiteSpace(team.MapId))
        {
            logError?.Invoke($"Deleting unreadable team '{fileId}'");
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
        if (!string.Equals(fileId, team.FileId, StringComparison.OrdinalIgnoreCase))
        {
            JsonHandler.Delete(fileId);
        }
        return team;
    }
}
