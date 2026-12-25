using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class SummonPreviewState : PlayerInputState
{
    public string UnitId { get; }
    public GridPosition Target { get; }
    public GridDirectionFacing Facing { get; }

    public bool Summonable => Ctx.Dispatcher.Enabled && Ctx.Grid.CanSummon(Ctx.Dispatcher.LocalSeat, UnitId, Target, Facing);

    private readonly bool _canAimFacing;
    private HashSet<GridPosition> _summonable;
    private bool _holding;
    private bool _startedOnTarget;
    private bool _aiming;
    private GridPosition _pressCell;
    private float _pressTime;
    private GridDirectionFacing _aimFacing;

    private const float HoldDelay = 0.5f;

    public SummonPreviewState(PlayerInputContext ctx, string unitId, GridPosition target, GridDirectionFacing? facing = null) : base(ctx)
    {
        UnitId = unitId;
        Target = target;
        _canAimFacing = !IdRegistry<EntityConfig>.TryGet(unitId, out var config) || (!config.IsSpell && config.HasFacing);
        var preferred = facing ?? ctx.Manager.PlacementFacing(ctx.Dispatcher.LocalSeat);
        Facing = GridUtil.DefaultFacing(target, preferred);
        _aimFacing = Facing;
    }

    public override void OnEnter()
    {
        var seat = Ctx.Dispatcher.LocalSeat;
        _summonable = PositionTargeting.Summon(seat, UnitId).GetSelectableSteps(new GridSource(Ctx.Grid, Target)).GetPositions();
        Ctx.Display.ShowSummonPreview(UnitId, Target, Facing, _summonable);
    }

    public override void OnExit()
    {
        _holding = false;
        _aiming = false;
    }

    public override void OnPress(GridSource pressed)
    {
        if (Pointer.current == null) return;
        _holding = true;
        _startedOnTarget = pressed.Position.Equals(Target);
        _pressCell = pressed.Position;
        _pressTime = Time.unscaledTime;
        _aiming = false;
        _aimFacing = Facing;
    }

    public override void OnUpdate()
    {
        if (!_canAimFacing || !_holding || Pointer.current == null || !Pointer.current.press.isPressed) return;
        var pointerPos = Pointer.current.position.ReadValue();
        if (!_aiming)
        {
            var timedOut = Time.unscaledTime - _pressTime >= HoldDelay;
            if (_startedOnTarget)
            {
                var cell = Ctx.Input.CellUnderPointer();
                var leftTarget = !cell.HasValue || !cell.Value.Position.Equals(Target);
                if (!leftTarget && !timedOut) return;
                _aiming = true;
            }
            else
            {
                if (!timedOut) return;
                _aiming = true;
            }
        }
        UpdateAim(pointerPos);
    }

    public override void OnPositionSelected(GridSource clicked)
    {
        if (_aiming)
        {
            FinishAim();
            return;
        }
        var wasHolding = _holding;
        var pressedCell = _pressCell;
        _holding = false;
        if (wasHolding && !clicked.Position.Equals(pressedCell)) return;
        if (clicked.Position.Equals(Target))
        {
            Confirm();
            return;
        }
        var currentSeat = Ctx.Dispatcher.LocalSeat;
        if (Ctx.Grid.CanSummon(currentSeat, UnitId, clicked.Position))
        {
            Ctx.Controller.TransitionTo(new SummonPreviewState(Ctx, UnitId, clicked.Position, Facing));
            return;
        }
        if (clicked.Entity != null)
        {
            Ctx.Controller.TransitionTo(SelectPosition(clicked));
            return;
        }
        Ctx.Controller.TransitionTo(new IdleState(Ctx));
    }

    public override void OnReleasedOffGrid()
    {
        if (_aiming)
        {
            FinishAim();
            return;
        }
        _holding = false;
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

    public void Confirm()
    {
        if (!Summonable) return;
        var ok = Ctx.Dispatcher.Submit(seat => SummonUnitCommand.From(seat, UnitId, Target, Facing, Ctx.Turns.ElapsedMs(seat)));
        Ctx.Controller.LogState($"SummonUnitCommand: {UnitId} @ {Target} facing={Facing} ok={ok}");
        Ctx.Controller.TransitionTo(new IdleState(Ctx));
    }

    private void UpdateAim(Vector2 pointerPos)
    {
        var origin = Ctx.Manager.Renderer.CellCenter(Target);
        var ray = Ctx.Manager.MainCamera.ScreenPointToRay(pointerPos);
        if (!new Plane(Vector3.up, origin).Raycast(ray, out var distance)) return;
        var offset = ray.GetPoint(distance) - origin;
        if (offset.x * offset.x + offset.z * offset.z < 0.01f) return;
        var snapped = SnapOrthogonal(offset.x, offset.z);
        if (!GridUtil.IsValidFacing(Target, snapped) || snapped == _aimFacing) return;
        _aimFacing = snapped;
        Ctx.Display.ShowSummonPreview(UnitId, Target, _aimFacing, _summonable);
        Ctx.Controller.RefreshSummonAbilityRangePreview(UnitId, Target, _aimFacing);
    }

    private void FinishAim()
    {
        var chosen = _aimFacing;
        _holding = false;
        _aiming = false;
        if (chosen != Facing)
            Ctx.Controller.TransitionTo(new SummonPreviewState(Ctx, UnitId, Target, chosen));
    }

    private static GridDirectionFacing SnapOrthogonal(float dx, float dz)
    {
        if (Mathf.Abs(dx) >= Mathf.Abs(dz))
            return dx >= 0f ? GridDirectionFacing.East : GridDirectionFacing.West;
        return dz >= 0f ? GridDirectionFacing.North : GridDirectionFacing.South;
    }

}
