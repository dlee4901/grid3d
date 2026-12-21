using System.Collections.Generic;
using Newtonsoft.Json;

public sealed class SavedUnit
{
    public const int Unplaced = -1;

    public string UnitId { get; }
    public IReadOnlyList<int> Positions { get; }

    [JsonConstructor]
    public SavedUnit(string unitId, IReadOnlyList<int> positions)
    {
        UnitId = unitId;
        Positions = positions;
    }

    public int PositionFor(int seat) => seat >= 1 && seat <= Positions.Count ? Positions[seat - 1] : Unplaced;
}

public sealed class SavedTeam : INameId
{
    public static string FileIdOf(string mapId, string teamId) => $"{mapId}_{teamId}";

    public string Id { get; }
    public string MapId { get; }
    public IReadOnlyList<SavedUnit> Units { get; }

    [JsonIgnore]
    public string FileId => FileIdOf(MapId, Id);

    [JsonConstructor]
    public SavedTeam(string id, string mapId, IReadOnlyList<SavedUnit> units)
    {
        Id = id;
        MapId = mapId;
        Units = units ?? new List<SavedUnit>();
    }

    public TeamData ForRoster()
    {
        var placements = new List<(int, string)>();
        foreach (var unit in Units)
        {
            placements.Add((SavedUnit.Unplaced, unit.UnitId));
        }
        return new TeamData(Id, MapId, placements);
    }

    public TeamData ForSeat(int seat, GridDefinition map = null)
    {
        if (map != null && map.RosterMode) return ForRoster();
        var placements = new List<(int, string)>();
        foreach (var unit in Units)
        {
            var position = unit.PositionFor(seat);
            if (position != SavedUnit.Unplaced) placements.Add((position, unit.UnitId));
        }
        return new TeamData(Id, MapId, placements);
    }

    public string Validate(GridDefinition map, bool requireFullDeck = true)
    {
        if (map == null || map.Id != MapId) return $"team is for map '{MapId}'";
        if (map.RosterMode)
        {
            return MatchSetup.ValidateTeam(map, 1, ForRoster(), requireFullDeck);
        }
        for (var seat = 1; seat <= map.PlayerCount; seat++)
        {
            foreach (var unit in Units)
                if (unit.PositionFor(seat) == SavedUnit.Unplaced) return $"{unit.UnitId} has no side {seat} square";
            var issue = MatchSetup.ValidateTeam(map, seat, ForSeat(seat), requireFullDeck);
            if (issue != null) return $"side {seat}: {issue}";
        }
        return null;
    }
}
