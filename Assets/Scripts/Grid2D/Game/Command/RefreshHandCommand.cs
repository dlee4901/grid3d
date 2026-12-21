public sealed class RefreshHandCommand : Command
{
    public override int IssuingPlayer { get; }
    public override bool RequiresActiveTurn => true;
    public byte[] Seed { get; }
    public int ElapsedMs { get; }

    public RefreshHandCommand(int issuingPlayer, byte[] seed = null, int elapsedMs = 0)
    {
        IssuingPlayer = issuingPlayer;
        Seed = seed != null ? (byte[])seed.Clone() : null;
        ElapsedMs = elapsedMs;
    }

    internal override bool ApplyTo(GridState state)
    {
        if (!state.RefreshHand(IssuingPlayer, Seed)) return false;
        state.SpendTime(IssuingPlayer, ElapsedMs);
        state.CheckEliminations();
        if (state.IsGameOver) return true;
        if (!state.HasRemainingTurnAction()) state.AdvanceTurn();
        else state.ResolveForcedPasses();
        return true;
    }
}
