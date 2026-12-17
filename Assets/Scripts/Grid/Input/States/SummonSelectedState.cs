public class SummonSelectedState : PlayerInputState
{
    public string UnitId { get; }

    public SummonSelectedState(PlayerInputContext ctx, string unitId) : base(ctx)
    {
        UnitId = unitId;
    }

    public override void OnEnter()
    {
        var seat = Ctx.Dispatcher.LocalSeat;
        var origin = new GridSource(Ctx.Grid, new GridPosition(Ctx.Grid, 0));
        var summonable = PositionTargeting.Summon(seat, UnitId).GetSelectableSteps(origin).GetPositions();
        Ctx.Display.ShowSummon(summonable);
    }

    public override void OnPositionSelected(GridSource clicked)
    {
        var seat = Ctx.Dispatcher.LocalSeat;
        var origin = new GridSource(Ctx.Grid, clicked.Position);
        if (PositionTargeting.Summon(seat, UnitId).CanSelect(origin, clicked.Position))
        {
            Ctx.Controller.TransitionTo(new SummonPreviewState(Ctx, UnitId, clicked.Position));
            return;
        }
        if (clicked.Entity != null)
        {
            Ctx.Controller.TransitionTo(SelectPosition(clicked));
            return;
        }
        Ctx.Controller.TransitionTo(new IdleState(Ctx));
    }

    public override void OnSummonUnitSelected(string unitId)
    {
        if (unitId == UnitId)
        {
            Ctx.Controller.TransitionTo(new IdleState(Ctx));
            return;
        }
        base.OnSummonUnitSelected(unitId);
    }

    public override void OnCancel() => Ctx.Controller.TransitionTo(new IdleState(Ctx));
}
