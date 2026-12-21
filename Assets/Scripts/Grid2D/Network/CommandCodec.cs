using System;
using System.IO;
using System.Text;

public static class CommandCodec
{
    public const byte Version = 9;
    public const int MaxTargets = 64;

    private const byte AbilityTag = 1;
    private const byte EndTurnTag = 2;
    private const byte ForfeitTag = 3;
    private const byte SummonUnitTag = 4;
    private const byte ReorderRosterTag = 5;
    private const byte DrawUnitsTag = 6;
    private const byte RefreshHandTag = 7;
    private const byte MulliganTag = 8;

    public static byte[] Encode(Command command)
    {
        using var stream = new MemoryStream();
        using (var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true))
        {
            writer.Write(Version);
            switch (command)
            {
                case AbilityCommand ability:
                    writer.Write(AbilityTag);
                    WireFormat.WriteId(writer, ability.AbilityId);
                    writer.Write(ability.SourcePosition);
                    writer.Write(ability.TargetPositions.Length);
                    foreach (var target in ability.TargetPositions) writer.Write(target);
                    var path = ability.Path ?? System.Array.Empty<int>();
                    writer.Write(path.Length);
                    foreach (var position in path) writer.Write(position);
                    writer.Write(ability.ElapsedMs);
                    writer.Write(ability.AutoEndTurn);
                    break;
                case EndTurnCommand endTurn:
                    writer.Write(EndTurnTag);
                    writer.Write(endTurn.ElapsedMs);
                    break;
                case ForfeitCommand:
                    writer.Write(ForfeitTag);
                    break;
                case SummonUnitCommand summon:
                    writer.Write(SummonUnitTag);
                    WireFormat.WriteId(writer, summon.UnitId);
                    writer.Write(summon.TargetPosition);
                    writer.Write((byte)summon.Facing);
                    writer.Write(summon.ElapsedMs);
                    break;
                case ReorderRosterCommand reorder:
                    writer.Write(ReorderRosterTag);
                    writer.Write(reorder.FromIndex);
                    writer.Write(reorder.ToIndex);
                    break;
                case DrawUnitsCommand draw:
                    writer.Write(DrawUnitsTag);
                    writer.Write(draw.Count);
                    WriteSeed(writer, draw.Seed);
                    break;
                case RefreshHandCommand refresh:
                    writer.Write(RefreshHandTag);
                    WriteSeed(writer, refresh.Seed);
                    writer.Write(refresh.ElapsedMs);
                    break;
                case MulliganCommand mulligan:
                    writer.Write(MulliganTag);
                    writer.Write(mulligan.HandIndices.Length);
                    foreach (var idx in mulligan.HandIndices) writer.Write(idx);
                    WriteSeed(writer, mulligan.Seed);
                    break;
                default:
                    throw new NotSupportedException($"{command.GetType().Name} has no wire format");
            }
        }
        return stream.ToArray();
    }

    public static bool TryDecode(byte[] bytes, int issuer, out Command command)
        => WireFormat.TryRead(bytes, reader => Read(reader, issuer), out command);

    private static Command Read(BinaryReader reader, int issuer)
    {
        if (reader.ReadByte() != Version) return null;
        return reader.ReadByte() switch
        {
            AbilityTag => ReadAbility(reader, issuer),
            EndTurnTag => new EndTurnCommand(issuer, reader.ReadInt32()),
            ForfeitTag => new ForfeitCommand(issuer),
            SummonUnitTag => ReadSummonUnit(reader, issuer),
            ReorderRosterTag => new ReorderRosterCommand(issuer, reader.ReadInt32(), reader.ReadInt32()),
            DrawUnitsTag => ReadDrawUnits(reader, issuer),
            RefreshHandTag => ReadRefreshHand(reader, issuer),
            MulliganTag => ReadMulligan(reader, issuer),
            _ => null
        };
    }

    private static Command ReadAbility(BinaryReader reader, int issuer)
    {
        var abilityId = WireFormat.ReadId(reader);
        if (abilityId == null) return null;
        var source = reader.ReadInt32();
        var count = reader.ReadInt32();
        if (count < 0 || count > MaxTargets) return null;
        var targets = new int[count];
        for (var i = 0; i < count; i++) targets[i] = reader.ReadInt32();
        var pathCount = reader.ReadInt32();
        if (pathCount < 0 || pathCount > MaxTargets) return null;
        var path = new int[pathCount];
        for (var i = 0; i < pathCount; i++) path[i] = reader.ReadInt32();
        var elapsedMs = reader.ReadInt32();
        return new AbilityCommand(issuer, abilityId, source, targets, path, elapsedMs, reader.ReadBoolean());
    }

    private static Command ReadSummonUnit(BinaryReader reader, int issuer)
    {
        var unitId = WireFormat.ReadId(reader);
        if (unitId == null) return null;
        var target = reader.ReadInt32();
        var facingByte = reader.ReadByte();
        if (facingByte > (byte)GridDirectionFacing.West) return null;
        var elapsedMs = reader.ReadInt32();
        return new SummonUnitCommand(issuer, unitId, target, (GridDirectionFacing)facingByte, elapsedMs);
    }

    private static Command ReadDrawUnits(BinaryReader reader, int issuer)
    {
        var count = reader.ReadInt32();
        if (count <= 0) return null;
        if (!TryReadSeed(reader, out var seed)) return null;
        return new DrawUnitsCommand(issuer, count, seed);
    }

    private static Command ReadRefreshHand(BinaryReader reader, int issuer)
    {
        if (!TryReadSeed(reader, out var seed)) return null;
        var elapsedMs = reader.ReadInt32();
        return new RefreshHandCommand(issuer, seed, elapsedMs);
    }

    private static Command ReadMulligan(BinaryReader reader, int issuer)
    {
        var count = reader.ReadInt32();
        if (count < 0 || count > MaxTargets) return null;
        var indices = new int[count];
        for (var i = 0; i < count; i++) indices[i] = reader.ReadInt32();
        if (!TryReadSeed(reader, out var seed)) return null;
        return new MulliganCommand(issuer, indices, seed);
    }

    private static void WriteSeed(BinaryWriter writer, byte[] seed)
    {
        if (seed == null || seed.Length == 0)
        {
            writer.Write((byte)0);
            return;
        }
        writer.Write((byte)seed.Length);
        writer.Write(seed);
    }

    private static bool TryReadSeed(BinaryReader reader, out byte[] seed)
    {
        var length = reader.ReadByte();
        if (length == 0)
        {
            seed = null;
            return true;
        }
        if (length != DeckRng.SeedSize)
        {
            seed = null;
            return false;
        }
        seed = reader.ReadBytes(length);
        return seed.Length == DeckRng.SeedSize;
    }
}
