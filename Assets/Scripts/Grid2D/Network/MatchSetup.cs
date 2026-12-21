using System.Collections.Generic;
using System.IO;
using System.Text;

public sealed class MatchSetup
{
    public const byte Version = 2;
    public const int MaxPlayers = 8;

    public string MapId { get; }
    public IReadOnlyList<string> PlayerIds { get; }
    public IReadOnlyList<TeamData> Teams { get; }
    public int StartingTimeMs { get; }

    public MatchSetup(string mapId, IReadOnlyList<string> playerIds, IReadOnlyList<TeamData> teams,
                      int startingTimeMs = GridState.DefaultStartingTimeMs)
    {
        MapId = mapId;
        PlayerIds = playerIds;
        Teams = teams;
        StartingTimeMs = startingTimeMs;
    }

    public int SeatOf(string playerId)
    {
        for (var i = 0; i < PlayerIds.Count; i++)
            if (PlayerIds[i] == playerId) return i + 1;
        return 0;
    }

    public List<Command> SeedCommands()
    {
        var commands = new List<Command>();
        for (var i = 0; i < Teams.Count; i++) commands.Add(new LoadTeamCommand(i + 1, Teams[i]));
        commands.Add(new SpawnTeamsCommand());
        return commands;
    }

    public string Validate(GridDefinition map)
    {
        if (map == null || map.Id != MapId) return $"map '{MapId}' does not match";
        if (PlayerIds.Count != map.PlayerCount) return $"expected {map.PlayerCount} players, got {PlayerIds.Count}";
        if (Teams.Count != PlayerIds.Count) return $"expected {PlayerIds.Count} teams, got {Teams.Count}";
        if (StartingTimeMs <= 0) return $"starting time {StartingTimeMs}ms is not positive";

        var seen = new HashSet<string>();
        foreach (var playerId in PlayerIds)
            if (string.IsNullOrEmpty(playerId) || !seen.Add(playerId)) return $"player id '{playerId}' is empty or duplicated";

        for (var seat = 1; seat <= Teams.Count; seat++)
        {
            var issue = ValidateTeam(map, seat, Teams[seat - 1]);
            if (issue != null) return $"seat {seat}: {issue}";
        }
        return null;
    }

    public static string ValidateTeam(GridDefinition map, int seat, TeamData team, bool requireFullDeck = true)
    {
        if (team.MapId != map.Id) return $"team is for map '{team.MapId}'";
        if (team.UnitStartPositions.Count == 0) return "team has no units";
        var cost = 0;
        var occupied = new HashSet<int>();
        var unitCounts = new Dictionary<string, int>(System.StringComparer.Ordinal);
        var usesDeckRules = map.CardManaMode || map.DeckSize > 0;
        if (usesDeckRules && map.DeckSize > 0)
        {
            if (requireFullDeck && team.UnitStartPositions.Count != map.DeckSize)
            {
                return $"deck size {team.UnitStartPositions.Count} does not match required {map.DeckSize}";
            }
            if (!requireFullDeck && team.UnitStartPositions.Count > map.DeckSize)
            {
                return $"deck size {team.UnitStartPositions.Count} exceeds {map.DeckSize}";
            }
        }
        foreach (var unit in team.UnitStartPositions)
        {
            if (!IdRegistry<EntityConfig>.TryGet(unit.UnitId, out var config)) return $"unknown unit '{unit.UnitId}'";
            if (config.Cost <= 0) return $"unit '{unit.UnitId}' cannot be drafted";
            var nextCount = unitCounts.GetValueOrDefault(unit.UnitId, 0) + 1;
            unitCounts[unit.UnitId] = nextCount;
            if (usesDeckRules)
            {
                if (nextCount > map.MaxCardCopies)
                {
                    return $"card '{unit.UnitId}' exceeds max {map.MaxCardCopies} copies";
                }
            }
            else if (map.RosterMode && nextCount > 1)
            {
                return $"duplicate unit '{unit.UnitId}'";
            }
            if (!map.RosterMode)
            {
                var gridPosition = new GridPosition(map.Shape, unit.Position);
                if (!gridPosition.IsValid()) return $"position {unit.Position} is off the map";
                if (map.GetSpawnPlayer(gridPosition) != seat)
                    return $"position {unit.Position} is not a seat {seat} spawn";
                if (!occupied.Add(unit.Position)) return $"position {unit.Position} has more than one unit";
            }
            cost += config.Cost;
        }
        if (usesDeckRules) return null;
        return cost > map.MaxTeamCost ? $"team cost {cost} exceeds {map.MaxTeamCost}" : null;
    }

    public byte[] Encode()
    {
        using var stream = new MemoryStream();
        using (var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true))
        {
            writer.Write(Version);
            WireFormat.WriteId(writer, MapId);
            writer.Write(StartingTimeMs);
            writer.Write((byte)PlayerIds.Count);
            for (var i = 0; i < PlayerIds.Count; i++)
            {
                WireFormat.WriteId(writer, PlayerIds[i]);
                WireFormat.WriteTeam(writer, Teams[i]);
            }
        }
        return stream.ToArray();
    }

    public static bool TryDecode(byte[] bytes, out MatchSetup setup)
        => WireFormat.TryRead(bytes, Read, out setup);

    private static MatchSetup Read(BinaryReader reader)
    {
        if (reader.ReadByte() != Version) return null;
        var mapId = WireFormat.ReadId(reader);
        if (mapId == null) return null;
        var startingTimeMs = reader.ReadInt32();
        var playerCount = reader.ReadByte();
        if (playerCount > MaxPlayers) return null;

        var playerIds = new List<string>();
        var teams = new List<TeamData>();
        for (var i = 0; i < playerCount; i++)
        {
            var playerId = WireFormat.ReadId(reader);
            if (playerId == null) return null;
            var team = WireFormat.ReadTeam(reader, mapId);
            if (team == null) return null;
            playerIds.Add(playerId);
            teams.Add(team);
        }
        return new MatchSetup(mapId, playerIds, teams, startingTimeMs);
    }
}
