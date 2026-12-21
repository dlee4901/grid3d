using System;
using System.Collections.Generic;

public sealed class MulliganCommand : Command
{
    public override int IssuingPlayer { get; }
    public override bool RequiresActiveTurn => false;
    public int[] HandIndices { get; }
    public byte[] Seed { get; }

    public MulliganCommand(int player, int[] handIndices = null, byte[] seed = null)
    {
        IssuingPlayer = player;
        HandIndices = handIndices != null ? (int[])handIndices.Clone() : Array.Empty<int>();
        Seed = seed != null ? (byte[])seed.Clone() : null;
    }

    internal override bool ApplyTo(GridState state)
    {
        return state.ApplyMulligan(IssuingPlayer, HandIndices, Seed);
    }
}
