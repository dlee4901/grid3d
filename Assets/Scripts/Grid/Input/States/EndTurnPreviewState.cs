public class EndTurnPreviewState : PlayerInputState
{
    public EndTurnPreviewState(PlayerInputContext ctx) : base(ctx) {}

    public bool Confirmable => Ctx.Dispatcher.Enabled && Ctx.Grid.CanPlayerAct(Ctx.Dispatcher.LocalSeat);

    public override void OnEnter()
    {
        Ctx.Display.ShowSources(null, null);
        Ctx.Manager.Preview(seat => new EndTurnCommand(seat));
    }

    public override void OnPositionSelected(GridSource clicked)
        => Ctx.Controller.TransitionTo(new PositionSelectedState(Ctx, clicked));

    public override void OnAbilityActivate(Ability ability, GridSource source)
        => Ctx.Controller.TransitionTo(Select(ability, source));

    public override void OnCancel() => Ctx.Controller.TransitionTo(new IdleState(Ctx));

    public void Confirm()
    {
        if (!Confirmable) return;
        var ok = Ctx.Dispatcher.Submit(seat => new EndTurnCommand(seat, Ctx.Turns.ElapsedMs(seat)));
        Ctx.Controller.LogState($"EndTurnCommand ok={ok}");
        Ctx.Controller.TransitionTo(new IdleState(Ctx));
    }
}
