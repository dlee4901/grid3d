public sealed class ReorderRosterCommand : Command
{
    public override int IssuingPlayer { get; }
    public override bool RequiresActiveTurn => true;
    public int FromIndex { get; }
    public int ToIndex { get; }

    public ReorderRosterCommand(int issuingPlayer, int fromIndex, int toIndex)
    {
        IssuingPlayer = issuingPlayer;
        FromIndex = fromIndex;
        ToIndex = toIndex;
    }

    internal override bool ApplyTo(GridState state)
    {
        return state.ReorderRoster(IssuingPlayer, FromIndex, ToIndex);
    }
}
