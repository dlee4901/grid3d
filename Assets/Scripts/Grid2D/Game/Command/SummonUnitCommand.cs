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
        if (state.Definition.RosterMode && !state.Definition.CardManaMode && state.SummonsRemaining < 1) return false;
        if (!IdRegistry<EntityConfig>.TryGet(UnitId, out var config)) return false;
        var target = new GridPosition(state, TargetPosition);
        if (!state.SummonUnit(IssuingPlayer, UnitId, target, Facing)) return false;
        if (state.Definition.CardManaMode) state.SpendMana(IssuingPlayer, config.Cost);
        else if (state.Definition.RosterMode) state.SpendSummon();
        state.SpendTime(IssuingPlayer, ElapsedMs);
        state.CheckEliminations();
        if (state.IsGameOver) return true;
        if (!state.HasRemainingTurnAction()) state.AdvanceTurn();
        else state.ResolveForcedPasses();
        return true;
    }
}
