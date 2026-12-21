using System.Collections.Generic;

public class AbilityPreviewState : AbilityInputState
{
    public AbilityPreviewState(PlayerInputContext ctx, Ability ability, GridSource source, List<GridPosition> targets,
                        List<GridPosition> path = null)
        : base(ctx, ability, source, targets, path) {}

    public override void OnEnter()
    {
        if (!Traceable)
        {
            base.OnEnter();
            return;
        }
        var currentPath = EffectivePath();
        Show(Targets, currentPath.Count > 0 ? currentPath : null, MovePath.NextSteps(Source, Ability, Selectable, currentPath));
    }

    public override void OnPress(GridSource pressed)
    {
        if (StartsTrace(pressed.Position)) base.OnPress(pressed);
    }

    public override void OnPositionSelected(GridSource clicked)
    {
        if (TryFinishTrace()) return;
        var position = clicked.Position;
        if (Targets.Count > 0 && position.Equals(Targets[Targets.Count - 1]))
        {
            Confirm();
            return;
        }
        if (Traceable && TryStepClick(position)) return;
        if (IsValidTarget(position) && !IsDuplicate(position))
            Ctx.Controller.TransitionTo(new AbilityPreviewState(Ctx, Ability, Source, WithLast(position)));
        else if (!position.Equals(Source.Position) && Ctx.Grid.GetEntity(position) != null)
            Ctx.Controller.TransitionTo(SelectPosition(clicked));
        else Back();
    }

    private List<GridPosition> EffectivePath()
    {
        if (Path is { Count: > 0 }) return new List<GridPosition>(Path);
        if (Targets.Count == 1)
        {
            var auto = MovePath.ShortestPath(Source, Ability, Selectable, Targets[0]);
            if (auto != null) return auto;
        }
        return new List<GridPosition>();
    }

    private bool TryStepClick(GridPosition position)
    {
        var currentPath = EffectivePath();
        var extended = MovePath.ExtendFromTraced(Source, Ability, Selectable, currentPath, position);
        if (extended == null) return false;
        Ctx.Controller.TransitionTo(new AbilityPreviewState(Ctx, Ability, Source, new List<GridPosition> { position }, extended));
        return true;
    }

    protected override void OnTargetSelected(GridPosition position) => Back();

    public override void OnAbilityActivate(Ability ability, GridSource source)
    {
        if (ability.Id == Ability.Id)
        {
            Back();
            return;
        }
        base.OnAbilityActivate(ability, source);
    }

    public override void OnCancel() => Back();

    public void Confirm()
    {
        if (!Castable) return;
        var ok = Ctx.Dispatcher.Submit(seat => AbilityCommand.From(seat, Ability.Id, Source.Position, Targets, Path,
                                                                   Ctx.Turns.ElapsedMs(seat), Ctx.Manager.AutoEndTurn));
        Ctx.Controller.LogState($"AbilityCommand: {Ability.Id} ok={ok}");
        Ctx.Controller.TransitionTo(new IdleState(Ctx));
    }

    private void Back() => Ctx.Controller.TransitionTo(new AbilitySelectedState(Ctx, Ability, Source, WithoutLast()));
}
