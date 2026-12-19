public sealed class DrawUnitsCommand : Command
{
    public override int IssuingPlayer { get; }
    public override bool RequiresActiveTurn => false;
    public int Count { get; }
    public byte[] Seed { get; }

    public DrawUnitsCommand(int player, int count, byte[] seed = null)
    {
        IssuingPlayer = player;
        Count = count;
        Seed = seed != null ? (byte[])seed.Clone() : null;
    }

    internal override bool ApplyTo(GridState state)
    {
        return state.ApplyDraw(IssuingPlayer, Count, Seed);
    }
}
