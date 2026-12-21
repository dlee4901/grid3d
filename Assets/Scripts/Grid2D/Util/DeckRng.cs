using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

public readonly struct PendingDraw : IEquatable<PendingDraw>
{
    public int Player { get; }
    public int Count { get; }
    public bool OpeningHandOnly { get; }

    public PendingDraw(int player, int count, bool openingHandOnly = false)
    {
        Player = player;
        Count = count;
        OpeningHandOnly = openingHandOnly;
    }

    public bool Equals(PendingDraw other)
    {
        return Player == other.Player && Count == other.Count && OpeningHandOnly == other.OpeningHandOnly;
    }

    public override bool Equals(object obj)
    {
        return obj is PendingDraw other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Player, Count, OpeningHandOnly);
    }

    public static bool operator ==(PendingDraw left, PendingDraw right) => left.Equals(right);
    public static bool operator !=(PendingDraw left, PendingDraw right) => !left.Equals(right);
}

public static class DeckRng
{
    public const int SeedSize = 32;

    public static byte[] CreateLocalSeed()
    {
        var seed = new byte[SeedSize];
        RandomNumberGenerator.Fill(seed);
        return seed;
    }

    public static byte[] ComputeCommitHash(string matchId, int sequence, int seat, byte[] nonce)
    {
        if (nonce == null || nonce.Length != SeedSize)
        {
            throw new ArgumentException($"Nonce must be {SeedSize} bytes", nameof(nonce));
        }
        var idBytes = Encoding.UTF8.GetBytes(matchId ?? "");
        var buffer = new byte[idBytes.Length + 1 + 4 + 4 + SeedSize];
        Buffer.BlockCopy(idBytes, 0, buffer, 0, idBytes.Length);
        var offset = idBytes.Length + 1;
        WriteInt32LE(buffer, offset, sequence);
        offset += 4;
        WriteInt32LE(buffer, offset, seat);
        offset += 4;
        Buffer.BlockCopy(nonce, 0, buffer, offset, SeedSize);
        using var sha = SHA256.Create();
        return sha.ComputeHash(buffer);
    }

    public static byte[] CombineNonces(byte[] seat1Nonce, byte[] seat2Nonce, int sequence)
    {
        if (seat1Nonce == null || seat1Nonce.Length != SeedSize)
        {
            throw new ArgumentException($"Seat 1 nonce must be {SeedSize} bytes", nameof(seat1Nonce));
        }
        if (seat2Nonce == null || seat2Nonce.Length != SeedSize)
        {
            throw new ArgumentException($"Seat 2 nonce must be {SeedSize} bytes", nameof(seat2Nonce));
        }
        var buffer = new byte[SeedSize + SeedSize + 4];
        Buffer.BlockCopy(seat1Nonce, 0, buffer, 0, SeedSize);
        Buffer.BlockCopy(seat2Nonce, 0, buffer, SeedSize, SeedSize);
        WriteInt32LE(buffer, SeedSize + SeedSize, sequence);
        using var sha = SHA256.Create();
        return sha.ComputeHash(buffer);
    }

    public static int NextIndex(byte[] seed, int drawIndex, int count)
    {
        if (count <= 0) throw new ArgumentOutOfRangeException(nameof(count));
        if (count == 1) return 0;
        if (seed == null || seed.Length != SeedSize)
        {
            throw new ArgumentException($"Seed must be {SeedSize} bytes", nameof(seed));
        }

        var modulo = (ulong)count;
        var limit = 0x1_0000_0000UL - (0x1_0000_0000UL % modulo);
        var input = new byte[SeedSize + 8];
        Buffer.BlockCopy(seed, 0, input, 0, SeedSize);
        WriteInt32LE(input, SeedSize, drawIndex);

        using var sha = SHA256.Create();
        for (var attempt = 0; ; attempt++)
        {
            WriteInt32LE(input, SeedSize + 4, attempt);
            var hash = sha.ComputeHash(input);
            var value = ReadUInt32LE(hash, 0);
            if (value < limit) return (int)(value % (uint)count);
        }
    }

    public static void SortCanonical(List<string> reserves)
    {
        reserves.Sort(StringComparer.Ordinal);
    }

    public static void Draw(List<string> reserves, List<string> hand, int count, byte[] seed)
    {
        var drawCount = Math.Min(count, reserves.Count);
        if (drawCount <= 0) return;

        if (reserves.Count <= drawCount)
        {
            for (var i = 0; i < reserves.Count; i++) hand.Add(reserves[i]);
            reserves.Clear();
            return;
        }

        for (var i = 0; i < drawCount; i++)
        {
            var index = NextIndex(seed, i, reserves.Count);
            hand.Add(reserves[index]);
            reserves.RemoveAt(index);
        }
    }

    public static void RefreshHand(List<string> reserves, List<string> hand, byte[] seed)
    {
        var drawCount = hand.Count;
        if (drawCount <= 0 || reserves.Count <= 0) return;

        var setAside = new List<string>(hand);
        hand.Clear();

        if (reserves.Count < drawCount)
        {
            for (var i = 0; i < reserves.Count; i++) hand.Add(reserves[i]);
            reserves.Clear();
            for (var i = 0; i < setAside.Count; i++) reserves.Add(setAside[i]);
            SortCanonical(reserves);
            var remaining = drawCount - hand.Count;
            Draw(reserves, hand, remaining, seed);
            return;
        }

        Draw(reserves, hand, drawCount, seed);
        for (var i = 0; i < setAside.Count; i++) reserves.Add(setAside[i]);
        SortCanonical(reserves);
    }

    public static void Mulligan(List<string> reserves, List<string> hand, IReadOnlyList<int> handIndices, byte[] seed)
    {
        if (handIndices == null || handIndices.Count == 0 || hand.Count == 0 || reserves.Count == 0) return;

        var sorted = new List<int>(handIndices.Count);
        for (var i = 0; i < handIndices.Count; i++) sorted.Add(handIndices[i]);
        sorted.Sort();

        var setAside = new List<string>(sorted.Count);
        for (var i = sorted.Count - 1; i >= 0; i--)
        {
            var idx = sorted[i];
            setAside.Add(hand[idx]);
            hand.RemoveAt(idx);
        }

        var replaceCount = setAside.Count;
        if (reserves.Count < replaceCount)
        {
            for (var i = 0; i < reserves.Count; i++) hand.Add(reserves[i]);
            var drawnFromReserves = reserves.Count;
            reserves.Clear();
            for (var i = 0; i < setAside.Count; i++) reserves.Add(setAside[i]);
            SortCanonical(reserves);
            var remaining = replaceCount - drawnFromReserves;
            Draw(reserves, hand, remaining, seed);
            return;
        }

        Draw(reserves, hand, replaceCount, seed);
        for (var i = 0; i < setAside.Count; i++) reserves.Add(setAside[i]);
        SortCanonical(reserves);
    }

    private static void WriteInt32LE(byte[] buffer, int offset, int value)
    {
        buffer[offset] = (byte)value;
        buffer[offset + 1] = (byte)(value >> 8);
        buffer[offset + 2] = (byte)(value >> 16);
        buffer[offset + 3] = (byte)(value >> 24);
    }

    private static uint ReadUInt32LE(byte[] buffer, int offset)
    {
        return (uint)buffer[offset]
            | ((uint)buffer[offset + 1] << 8)
            | ((uint)buffer[offset + 2] << 16)
            | ((uint)buffer[offset + 3] << 24);
    }
}
