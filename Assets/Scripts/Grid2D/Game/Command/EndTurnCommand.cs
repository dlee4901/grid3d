public sealed class EndTurnCommand : Command
{
    public override int IssuingPlayer { get; }
    public override bool RequiresActiveTurn => true;
    public int ElapsedMs { get; }

    public EndTurnCommand(int issuingPlayer, int elapsedMs = 0)
    {
        IssuingPlayer = issuingPlayer;
        ElapsedMs = elapsedMs;
    }

    internal override bool ApplyTo(GridState state)
    {
        if (state.Definition.RosterMode && !state.Definition.CardManaMode) return false;
        state.SpendTime(IssuingPlayer, ElapsedMs);
        state.AdvanceTurn();
        return true;
    }
}
