using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class SummonPreviewState : PlayerInputState
{
    private const float DragLift = 0.25f;

    public string UnitId { get; }
    public GridPosition Target { get; }
    public GridDirectionFacing Facing { get; }

    public bool Summonable => Ctx.Dispatcher.Enabled && Ctx.Grid.CanSummon(Ctx.Dispatcher.LocalSeat, UnitId, Target, Facing);

    private HashSet<GridPosition> _summonable;
    private bool _holdingTarget;
    private bool _dragging;
    private Vector2 _pressPoint;
    private GameObject _ghost;
    private GridPosition? _hoveredCell;
    private bool _hoverInitialized;
    private GridDirectionFacing _dragFacing;

    public SummonPreviewState(PlayerInputContext ctx, string unitId, GridPosition target, GridDirectionFacing? facing = null) : base(ctx)
    {
        UnitId = unitId;
        Target = target;
        var preferred = facing ?? ctx.Grid.Definition.FacingOf(ctx.Dispatcher.LocalSeat);
        Facing = DirectionTargeting.DefaultFacing(target, preferred);
    }

    public override void OnEnter()
    {
        var seat = Ctx.Dispatcher.LocalSeat;
        _summonable = PositionTargeting.Summon(seat, UnitId).GetSelectableSteps(new GridSource(Ctx.Grid, Target)).GetPositions();
        Ctx.Display.ShowSummonPreview(UnitId, Target, Facing, _summonable);
    }

    public override void OnExit()
    {
        EndDrag();
    }

    public override void OnPress(GridSource pressed)
    {
        if (!pressed.Position.Equals(Target) || Pointer.current == null) return;
        _holdingTarget = true;
        _pressPoint = Pointer.current.position.ReadValue();
    }

    public override void OnUpdate()
    {
        if (!_holdingTarget || Pointer.current == null || !Pointer.current.press.isPressed) return;
        var pointerPos = Pointer.current.position.ReadValue();
        if (!_dragging)
        {
            var threshold = EventSystem.current != null ? EventSystem.current.pixelDragThreshold : 10f;
            if (Vector2.Distance(pointerPos, _pressPoint) <= threshold) return;
            StartDrag(pointerPos);
        }
        UpdateDrag(pointerPos);
    }

    public override void OnPositionSelected(GridSource clicked)
    {
        if (_dragging)
        {
            var seat = Ctx.Dispatcher.LocalSeat;
            if (!clicked.Position.Equals(Target) && Ctx.Grid.CanSummon(seat, UnitId, clicked.Position))
            {
                var nextFacing = DirectionTargeting.DefaultFacing(clicked.Position, Facing);
                Ctx.Controller.TransitionTo(new SummonPreviewState(Ctx, UnitId, clicked.Position, nextFacing));
                return;
            }
            EndDrag();
            OnEnter();
            return;
        }
        _holdingTarget = false;
        if (clicked.Position.Equals(Target))
        {
            Confirm();
            return;
        }
        if (DirectionTargeting.SummonFacing.CanSelect(new GridSource(Ctx.Grid, Target), clicked.Position)
            && DirectionTargeting.TryGetFacing(Target, clicked.Position, out var clickedFacing))
        {
            if (clickedFacing == Facing)
            {
                Confirm();
                return;
            }
            Ctx.Controller.TransitionTo(new SummonPreviewState(Ctx, UnitId, Target, clickedFacing));
            return;
        }
        var currentSeat = Ctx.Dispatcher.LocalSeat;
        if (Ctx.Grid.CanSummon(currentSeat, UnitId, clicked.Position))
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

    public override void OnReleasedOffGrid()
    {
        if (!_dragging)
        {
            _holdingTarget = false;
            return;
        }
        Ctx.Controller.TransitionTo(new IdleState(Ctx));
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
        var ok = Ctx.Dispatcher.Submit(seat => SummonUnitCommand.From(seat, UnitId, Target, Facing, Ctx.Turns.ElapsedMs(seat)));
        Ctx.Controller.LogState($"SummonUnitCommand: {UnitId} @ {Target} facing={Facing} ok={ok}");
        Ctx.Controller.TransitionTo(new IdleState(Ctx));
    }

    private void StartDrag(Vector2 pointerPos)
    {
        _dragging = true;
        _hoverInitialized = false;
        _hoveredCell = null;
        _dragFacing = Facing;
        if (IdRegistry<EntityAssets>.TryGet(UnitId, out var assets) && assets.Model3D != null)
        {
            _ghost = Object.Instantiate(assets.Model3D, Vector3.zero, EntityRenderer.RotationOf(_dragFacing));
            var colliders = _ghost.GetComponentsInChildren<Collider>(true);
            for (var i = 0; i < colliders.Length; i++) colliders[i].enabled = false;
        }
        MoveGhostToCursor(pointerPos);
    }

    private void UpdateDrag(Vector2 pointerPos)
    {
        MoveGhostToCursor(pointerPos);
        var seat = Ctx.Dispatcher.LocalSeat;
        var cell = Ctx.Input.CellUnderPointer();
        GridPosition? validHover = cell.HasValue && Ctx.Grid.CanSummon(seat, UnitId, cell.Value.Position)
            ? cell.Value.Position
            : null;
        if (_hoverInitialized && SameCell(_hoveredCell, validHover)) return;
        _hoverInitialized = true;
        _hoveredCell = validHover;
        _dragFacing = validHover.HasValue ? DirectionTargeting.DefaultFacing(validHover.Value, Facing) : Facing;
        if (_ghost != null) _ghost.transform.rotation = EntityRenderer.RotationOf(_dragFacing);
        Ctx.Display.ShowSummonDrag(UnitId, validHover, _dragFacing, _summonable);
    }

    private void MoveGhostToCursor(Vector2 pointerPos)
    {
        if (_ghost == null) return;
        var dragBase = Ctx.Manager.Renderer.CellCenter(new GridPosition(Ctx.Grid, 0), DragLift);
        var ray = Ctx.Manager.MainCamera.ScreenPointToRay(pointerPos);
        if (!new Plane(Vector3.up, dragBase).Raycast(ray, out var distance)) return;
        _ghost.transform.position = ray.GetPoint(distance);
    }

    private void EndDrag()
    {
        var wasDragging = _dragging;
        _holdingTarget = false;
        _dragging = false;
        _hoverInitialized = false;
        _hoveredCell = null;
        if (_ghost != null)
        {
            Object.Destroy(_ghost);
            _ghost = null;
        }
        if (wasDragging && Ctx.Manager != null && Ctx.Manager.Renderer != null && Ctx.Manager.Renderer.Entities != null)
        {
            Ctx.Manager.Renderer.Entities.HideModel(null);
        }
    }

    private static bool SameCell(GridPosition? a, GridPosition? b)
    {
        if (!a.HasValue && !b.HasValue) return true;
        if (!a.HasValue || !b.HasValue) return false;
        return a.Value.Equals(b.Value);
    }

    private void Back() => Ctx.Controller.TransitionTo(new SummonSelectedState(Ctx, UnitId));
}
