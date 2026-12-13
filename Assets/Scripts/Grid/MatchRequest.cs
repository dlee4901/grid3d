using System.Collections.Generic;
using UnityEngine;

public sealed class MatchRequest
{
    private const string LastMatchKey = "LastMatch";
    private const char FieldSeparator = '\n';
    private const char TeamSeparator = '|';

    public static MatchRequest Current { get; set; }

    public string MapId { get; }
    public IReadOnlyList<string> TeamIds { get; }
    public TimeRange TimeRange { get; }
    public bool Online { get; }

    public MatchRequest(string mapId, IReadOnlyList<string> teamIds, TimeRange timeRange, bool online)
    {
        MapId = mapId;
        TeamIds = teamIds;
        TimeRange = timeRange;
        Online = online;
    }

    public void Remember()
    {
        var fields = new[] { MapId, TimeRange.MinMs.ToString(), TimeRange.MaxMs.ToString(), string.Join(TeamSeparator, TeamIds) };
        PlayerPrefs.SetString(LastMatchKey, string.Join(FieldSeparator, fields));
        PlayerPrefs.Save();
    }

    public static MatchRequest LastLocal()
    {
        var fields = PlayerPrefs.GetString(LastMatchKey, "").Split(FieldSeparator);
        if (fields.Length != 4) return null;
        if (!int.TryParse(fields[1], out var minMs) || !int.TryParse(fields[2], out var maxMs)) return null;
        var mapId = fields[0];
        var teamIds = new List<string>(fields[3].Split(TeamSeparator));
        foreach (var id in teamIds)
            if (!JsonHandler.Exists(SavedTeam.FileIdOf(mapId, id)) && !JsonHandler.Exists(id)) return null;
        if (teamIds.Count == 1) teamIds.Add(teamIds[0]);
        return new MatchRequest(mapId, teamIds, new TimeRange(minMs, maxMs), false);
    }
}
