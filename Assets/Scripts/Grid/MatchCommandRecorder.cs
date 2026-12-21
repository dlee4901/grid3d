using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using UnityEngine;

public sealed class MatchCommandRecorder
{
    public sealed class MatchAuditLog
    {
        public string MapId;
        public string Mode;
        public int StartingTimeMs;
        public string StartedAtUtc;
        public string EndedAtUtc;
        public int? Winner;
        public string StopReason;
        public List<CommandEntry> SeedCommands = new();
        public List<CommandEntry> Commands = new();
    }

    public sealed class CommandEntry
    {
        public int Index;
        public string TimestampUtc;
        public int Turn;
        public int ActivePlayer;
        public int IssuingPlayer;
        public string Type;
        public string Summary;
        public Dictionary<string, object> Details;
        public string WireBase64;
        public string StateHash;
    }

    private readonly MatchAuditLog _log;

    public string FilePath { get; }

    public MatchCommandRecorder(
        GridDefinition definition,
        string mode,
        int startingTimeMs,
        IReadOnlyList<Command> seedCommands,
        GridState initialState,
        ulong initialHash)
    {
        var now = DateTime.UtcNow;
        var folder = ResolveLogFolder();
        Directory.CreateDirectory(folder);
        var safeMap = SanitizeFileName(definition.Id);
        var safeMode = SanitizeFileName(string.IsNullOrEmpty(mode) ? "Match" : mode);
        var fileName = $"{now:yyyyMMdd_HHmmss}_{safeMap}_{safeMode}.json";
        FilePath = Path.Combine(folder, fileName);

        _log = new MatchAuditLog
        {
            MapId = definition.Id,
            Mode = mode,
            StartingTimeMs = startingTimeMs,
            StartedAtUtc = now.ToString("O")
        };

        if (seedCommands != null)
        {
            for (var i = 0; i < seedCommands.Count; i++)
            {
                _log.SeedCommands.Add(BuildEntry(i, seedCommands[i], initialState, initialHash, includeWire: false));
            }
        }

        Flush();
        Debug.Log($"[MatchAudit] Recording match commands to {FilePath}");
    }

    public void RecordCommand(Command command, GridState state, ulong stateHash)
    {
        if (command == null) return;
        var entry = BuildEntry(_log.Commands.Count, command, state, stateHash, includeWire: true);
        _log.Commands.Add(entry);
        if (state.IsGameOver)
        {
            _log.EndedAtUtc = DateTime.UtcNow.ToString("O");
            _log.Winner = state.Winner;
        }
        Flush();
    }

    public void RecordUndo(GridState state, ulong stateHash)
    {
        var entry = new CommandEntry
        {
            Index = _log.Commands.Count,
            TimestampUtc = DateTime.UtcNow.ToString("O"),
            Turn = state.Turn,
            ActivePlayer = state.ActivePlayer,
            IssuingPlayer = state.ActivePlayer,
            Type = "Undo",
            Summary = $"Undo -> Turn {state.Turn} (P{state.ActivePlayer})",
            StateHash = $"0x{stateHash:X16}"
        };
        _log.Commands.Add(entry);
        Flush();
    }

    public void RecordStopped(string reason, GridState state, ulong stateHash)
    {
        _log.StopReason = reason;
        _log.EndedAtUtc = DateTime.UtcNow.ToString("O");
        if (state != null && state.IsGameOver) _log.Winner = state.Winner;
        var entry = new CommandEntry
        {
            Index = _log.Commands.Count,
            TimestampUtc = DateTime.UtcNow.ToString("O"),
            Turn = state?.Turn ?? 0,
            ActivePlayer = state?.ActivePlayer ?? 0,
            IssuingPlayer = 0,
            Type = "SessionStopped",
            Summary = reason,
            StateHash = $"0x{stateHash:X16}"
        };
        _log.Commands.Add(entry);
        Flush();
    }

    private static CommandEntry BuildEntry(int index, Command command, GridState state, ulong stateHash, bool includeWire)
    {
        var details = ExtractDetails(command);
        string wireBase64 = null;
        if (includeWire && SupportsWireEncoding(command))
        {
            wireBase64 = Convert.ToBase64String(CommandCodec.Encode(command));
        }
        return new CommandEntry
        {
            Index = index,
            TimestampUtc = DateTime.UtcNow.ToString("O"),
            Turn = state?.Turn ?? 0,
            ActivePlayer = state?.ActivePlayer ?? 0,
            IssuingPlayer = command.IssuingPlayer,
            Type = command.GetType().Name,
            Summary = FormatSummary(command),
            Details = details,
            WireBase64 = wireBase64,
            StateHash = $"0x{stateHash:X16}"
        };
    }

    private static bool SupportsWireEncoding(Command command)
    {
        return command is AbilityCommand
            or EndTurnCommand
            or ForfeitCommand
            or SummonUnitCommand
            or ReorderRosterCommand
            or DrawUnitsCommand
            or RefreshHandCommand
            or MulliganCommand;
    }

    private static Dictionary<string, object> ExtractDetails(Command command)
    {
        switch (command)
        {
            case AbilityCommand ability:
                return new Dictionary<string, object>
                {
                    ["abilityId"] = ability.AbilityId,
                    ["sourcePosition"] = ability.SourcePosition,
                    ["targetPositions"] = ability.TargetPositions,
                    ["path"] = ability.Path,
                    ["elapsedMs"] = ability.ElapsedMs,
                    ["autoEndTurn"] = ability.AutoEndTurn
                };
            case SummonUnitCommand summon:
                return new Dictionary<string, object>
                {
                    ["unitId"] = summon.UnitId,
                    ["targetPosition"] = summon.TargetPosition,
                    ["facing"] = summon.Facing.ToString(),
                    ["elapsedMs"] = summon.ElapsedMs
                };
            case EndTurnCommand endTurn:
                return new Dictionary<string, object>
                {
                    ["elapsedMs"] = endTurn.ElapsedMs
                };
            case ReorderRosterCommand reorder:
                return new Dictionary<string, object>
                {
                    ["fromIndex"] = reorder.FromIndex,
                    ["toIndex"] = reorder.ToIndex
                };
            case DrawUnitsCommand draw:
                return new Dictionary<string, object>
                {
                    ["count"] = draw.Count,
                    ["seed"] = draw.Seed != null ? Convert.ToBase64String(draw.Seed) : null
                };
            case RefreshHandCommand refresh:
                return new Dictionary<string, object>
                {
                    ["seed"] = refresh.Seed != null ? Convert.ToBase64String(refresh.Seed) : null,
                    ["elapsedMs"] = refresh.ElapsedMs
                };
            case MulliganCommand mulligan:
                return new Dictionary<string, object>
                {
                    ["handIndices"] = mulligan.HandIndices,
                    ["seed"] = mulligan.Seed != null ? Convert.ToBase64String(mulligan.Seed) : null
                };
            case LoadTeamCommand loadTeam:
                var units = new List<Dictionary<string, object>>();
                if (loadTeam.TeamData?.UnitStartPositions != null)
                {
                    foreach (var unit in loadTeam.TeamData.UnitStartPositions)
                    {
                        units.Add(new Dictionary<string, object>
                        {
                            ["unitId"] = unit.UnitId,
                            ["position"] = unit.Position
                        });
                    }
                }
                return new Dictionary<string, object>
                {
                    ["player"] = loadTeam.Player,
                    ["teamId"] = loadTeam.TeamData?.Id,
                    ["units"] = units
                };
            case ForfeitCommand:
            case SpawnTeamsCommand:
                return null;
            default:
                return null;
        }
    }

    private static string FormatSummary(Command command)
    {
        switch (command)
        {
            case AbilityCommand ability:
                var targets = ability.TargetPositions != null ? string.Join(",", ability.TargetPositions) : "";
                return $"P{ability.IssuingPlayer} Cast {ability.AbilityId} from {ability.SourcePosition} -> [{targets}]";
            case SummonUnitCommand summon:
                return $"P{summon.IssuingPlayer} Summon {summon.UnitId} @ {summon.TargetPosition} ({summon.Facing})";
            case EndTurnCommand endTurn:
                return $"P{endTurn.IssuingPlayer} EndTurn ({endTurn.ElapsedMs}ms)";
            case ForfeitCommand forfeit:
                return $"P{forfeit.IssuingPlayer} Forfeit";
            case ReorderRosterCommand reorder:
                return $"P{reorder.IssuingPlayer} ReorderRoster {reorder.FromIndex} -> {reorder.ToIndex}";
            case DrawUnitsCommand draw:
                return $"P{draw.IssuingPlayer} DrawUnits ({draw.Count})";
            case RefreshHandCommand refresh:
                return $"P{refresh.IssuingPlayer} RefreshHand ({refresh.ElapsedMs}ms)";
            case MulliganCommand mulligan:
                var indices = mulligan.HandIndices != null ? string.Join(",", mulligan.HandIndices) : "";
                return $"P{mulligan.IssuingPlayer} Mulligan [{indices}]";
            case LoadTeamCommand loadTeam:
                return $"P{loadTeam.Player} LoadTeam '{loadTeam.TeamData?.Id}' ({loadTeam.TeamData?.UnitStartPositions?.Count ?? 0} units)";
            case SpawnTeamsCommand:
                return "SpawnTeams";
            default:
                return $"P{command.IssuingPlayer} {command.GetType().Name}";
        }
    }

    private static string SanitizeFileName(string value)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var chars = value.ToCharArray();
        for (var i = 0; i < chars.Length; i++)
        {
            if (Array.IndexOf(invalid, chars[i]) >= 0 || chars[i] == ' ') chars[i] = '_';
        }
        return new string(chars);
    }

    private static string ResolveLogFolder()
    {
#if UNITY_EDITOR
        return Path.GetFullPath(Path.Combine(Application.dataPath, "..", "MatchLogs"));
#else
        return Path.Combine(Application.persistentDataPath, "MatchLogs");
#endif
    }

    private void Flush()
    {
        try
        {
            File.WriteAllText(FilePath, JsonConvert.SerializeObject(_log, Formatting.Indented));
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[MatchAudit] Failed to write audit log: {ex.Message}");
        }
    }
}
