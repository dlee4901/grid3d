public class SummonPreviewState : PlayerInputState
{
    public string UnitId { get; }
    public GridPosition Target { get; }

    public bool Summonable => Ctx.Dispatcher.Enabled && Ctx.Grid.CanSummon(Ctx.Dispatcher.LocalSeat, UnitId, Target);

    public SummonPreviewState(PlayerInputContext ctx, string unitId, GridPosition target) : base(ctx)
    {
        UnitId = unitId;
        Target = target;
    }

    public override void OnEnter()
    {
        var summonable = Ctx.Grid.GetSummonablePositions(Ctx.Dispatcher.LocalSeat);
        Ctx.Display.ShowSummonPreview(UnitId, Target, summonable);
    }

    public override void OnPositionSelected(GridSource clicked)
    {
        if (clicked.Position.Equals(Target))
        {
            Confirm();
            return;
        }
        var seat = Ctx.Dispatcher.LocalSeat;
        if (Ctx.Grid.CanSummon(seat, UnitId, clicked.Position))
        {
            Ctx.Controller.TransitionTo(new SummonPreviewState(Ctx, UnitId, clicked.Position));
            return;
        }
        if (clicked.Entity != null)
        {
            Ctx.Controller.TransitionTo(SelectPosition(clicked));
            return;
        }
        Back();
    }

    public override void OnSummonUnitSelected(string unitId)
    {
        if (unitId == UnitId)
        {
            Back();
            return;
        }
        base.OnSummonUnitSelected(unitId);
    }

    public override void OnCancel() => Back();

    public void Confirm()
    {
        if (!Summonable) return;
        var ok = Ctx.Dispatcher.Submit(seat => SummonUnitCommand.From(seat, UnitId, Target, Ctx.Turns.ElapsedMs(seat)));
        Ctx.Controller.LogState($"SummonUnitCommand: {UnitId} @ {Target} ok={ok}");
        Ctx.Controller.TransitionTo(new IdleState(Ctx));
    }

    private void Back() => Ctx.Controller.TransitionTo(new SummonSelectedState(Ctx, UnitId));
}
