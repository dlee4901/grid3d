using System.Collections.Generic;

public class AbilitySelectedState : AbilityInputState
{
    public AbilitySelectedState(PlayerInputContext ctx, Ability ability, GridSource source, List<GridPosition> targets = null)
        : base(ctx, ability, source, targets) {}

    public override void OnEnter()
    {
        if (Traceable && Targets.Count == 0)
        {
            Show(Targets, null, MovePath.NextSteps(Source, Ability, Selectable, new List<GridPosition>()));
            return;
        }
        base.OnEnter();
    }

    protected override void OnTargetSelected(GridPosition position)
    {
        if (IsDuplicate(position))
        {
            Show(Targets);
            return;
        }
        var targets = WithLast(position);
        Ctx.Controller.LogState($"Target selected: {position} ({targets.Count}/{TargetCount})");
        if (targets.Count == TargetCount)
        {
            Ctx.Controller.TransitionTo(new AbilityPreviewState(Ctx, Ability, Source, targets));
            return;
        }
        Ctx.Controller.TransitionTo(new AbilitySelectedState(Ctx, Ability, Source, targets));
    }

    public override void OnCancel()
    {
        if (Targets.Count > 0)
        {
            Ctx.Controller.TransitionTo(new AbilitySelectedState(Ctx, Ability, Source, WithoutLast()));
            return;
        }
        if (Ctx.Grid.Definition.RosterMode)
        {
            Ctx.Controller.TransitionTo(new IdleState(Ctx));
            return;
        }
        Ctx.Controller.TransitionTo(new PositionSelectedState(Ctx, Source));
    }
}
