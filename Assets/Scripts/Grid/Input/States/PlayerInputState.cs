public abstract class PlayerInputState
{
    protected readonly PlayerInputContext Ctx;
    protected PlayerInputState(PlayerInputContext ctx) { Ctx = ctx; }

    public virtual void OnEnter() {}
    public virtual void OnExit() {}
    public virtual void OnUpdate() {}
    public virtual void OnPress(GridSource pressed) {}
    public virtual void OnDrag(GridSource dragged) {}
    public virtual void OnPositionSelected(GridSource clicked) {}
    public virtual void OnReleasedOffGrid() {}
    public virtual void OnCancel() {}
    public virtual void OnAbilityActivate(Ability ability, GridSource source) {}

    public virtual void OnSummonUnitSelected(string unitId)
    {
        if (string.IsNullOrEmpty(unitId)) return;
        if (!Ctx.Controller.CanAct) return;
        if (!Ctx.Grid.HasRosterUnit(Ctx.Dispatcher.LocalSeat, unitId)) return;
        Ctx.Controller.TransitionTo(new SummonSelectedState(Ctx, unitId));
    }

    protected PlayerInputState Select(Ability ability, GridSource source) => new AbilitySelectedState(Ctx, ability, source);

    protected PlayerInputState SelectPosition(GridSource clicked)
    {
        if (Ctx.Grid.Definition.RosterMode && clicked.Entity != null && Ctx.Grid.IsAvailable(clicked.Position, Ctx.Dispatcher.LocalSeat))
        {
            var single = SingleCastableAbility(clicked.Entity, Ctx.Dispatcher.LocalSeat);
            if (single != null) return Select(single, clicked);
        }
        return new PositionSelectedState(Ctx, clicked);
    }

    private Ability SingleCastableAbility(Entity entity, int seat)
    {
        if (!entity.TryGetComponent<AbilityComponent>(out var abilities)) return null;
        Ability found = null;
        foreach (var ability in abilities.List)
        {
            if (!Ctx.Grid.CanCast(entity, ability, seat)) continue;
            if (found != null) return null;
            found = ability;
        }
        return found;
    }
}
