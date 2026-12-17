public sealed class SummonUnitCommand : Command
{
    public override int IssuingPlayer { get; }
    public override bool RequiresActiveTurn => true;
    public string UnitId { get; }
    public int TargetPosition { get; }
    public GridDirectionFacing Facing { get; }
    public int ElapsedMs { get; }

    public SummonUnitCommand(int issuingPlayer, string unitId, int targetPosition, GridDirectionFacing facing, int elapsedMs = 0)
    {
        IssuingPlayer = issuingPlayer;
        UnitId = unitId;
        TargetPosition = targetPosition;
        Facing = facing;
        ElapsedMs = elapsedMs;
    }

    public static SummonUnitCommand From(int issuingPlayer, string unitId, GridPosition target, GridDirectionFacing facing, int elapsedMs = 0)
    {
        return new SummonUnitCommand(issuingPlayer, unitId, target.Dim1, facing, elapsedMs);
    }

    internal override bool ApplyTo(GridState state)
    {
        if (state.ActionPoints < 1) return false;
        var target = new GridPosition(state, TargetPosition);
        if (!state.SummonUnit(IssuingPlayer, UnitId, target, Facing)) return false;
        state.SpendActionPoints(1);
        state.SpendTime(IssuingPlayer, ElapsedMs);
        state.CheckEliminations();
        if (state.IsGameOver) return true;
        if (state.ActionPoints <= 0) state.AdvanceTurn();
        else state.ResolveForcedPasses();
        return true;
    }
}
