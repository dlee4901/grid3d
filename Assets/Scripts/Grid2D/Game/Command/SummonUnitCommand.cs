public sealed class SummonUnitCommand : Command
{
    public override int IssuingPlayer { get; }
    public override bool RequiresActiveTurn => true;
    public string UnitId { get; }
    public int TargetPosition { get; }
    public int ElapsedMs { get; }

    public SummonUnitCommand(int issuingPlayer, string unitId, int targetPosition, int elapsedMs = 0)
    {
        IssuingPlayer = issuingPlayer;
        UnitId = unitId;
        TargetPosition = targetPosition;
        ElapsedMs = elapsedMs;
    }

    public static SummonUnitCommand From(int issuingPlayer, string unitId, GridPosition target, int elapsedMs = 0)
    {
        return new SummonUnitCommand(issuingPlayer, unitId, target.Dim1, elapsedMs);
    }

    internal override bool ApplyTo(GridState state)
    {
        if (state.ActionPoints < 1) return false;
        var target = new GridPosition(state, TargetPosition);
        if (!state.SummonUnit(IssuingPlayer, UnitId, target)) return false;
        state.SpendActionPoints(1);
        state.SpendTime(IssuingPlayer, ElapsedMs);
        state.CheckEliminations();
        if (state.IsGameOver) return true;
        if (state.ActionPoints <= 0) state.AdvanceTurn();
        else state.ResolveForcedPasses();
        return true;
    }
}
