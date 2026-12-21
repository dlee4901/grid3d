using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

public partial class EntityRenderer : LoggableBehaviour
{
    private void AdvanceMovement(EntityView view, float step, float flyStep)
    {
        if (view.Flight == FlightPhase.Ascent)
        {
            view.FlightTime += Time.deltaTime;
            var progress = _flyAscentSeconds > 0f ? Mathf.Clamp01(view.FlightTime / _flyAscentSeconds) : 1f;
            view.FlightHeight = _flyHeight * Mathf.SmoothStep(0f, 1f, progress);
            if (progress >= 1f)
            {
                view.Flight = FlightPhase.Cruise;
                view.FlightTime = 0f;
                view.FlightHeight = _flyHeight;
            }
            return;
        }
        if (view.Flight == FlightPhase.Descent)
        {
            view.FlightTime += Time.deltaTime;
            var progress = _flyDescentSeconds > 0f ? Mathf.Clamp01(view.FlightTime / _flyDescentSeconds) : 1f;
            view.FlightHeight = _flyHeight * (1f - Mathf.SmoothStep(0f, 1f, progress));
            if (progress >= 1f)
            {
                ResetFlight(view);
            }
            return;
        }
        if (!HasStarted(view)) return;
        if (view.ForcedMove && view.ForcedStaggerPending)
        {
            view.ForcedStaggerPending = false;
            view.Visual?.PlayStagger(view.ForcedHitDirection);
        }
        var next = view.Waypoints.Peek();
        if (next.Flying && view.Flight == FlightPhase.None)
        {
            view.Flying = true;
            view.Passing = false;
            view.Flight = FlightPhase.Ascent;
            view.FlightTime = 0f;
            view.FlightHeight = 0f;
            return;
        }
        view.Flying = next.Flying;
        view.Passing = next.Passing;
        var moveStep = next.Flying ? flyStep : step;
        view.Guide = Vector3.MoveTowards(view.Guide, next.Position, moveStep);
        if (view.Guide == next.Position)
        {
            view.Waypoints.Dequeue();
            var moreFlying = view.Waypoints.Count > 0 && view.Waypoints.Peek().Flying;
            if (view.Flight == FlightPhase.Cruise && !moreFlying)
            {
                view.Flying = false;
                view.Flight = FlightPhase.Descent;
                view.FlightTime = 0f;
            }
        }
    }

    private static void ResetFlight(EntityView view)
    {
        view.Flying = false;
        view.Flight = FlightPhase.None;
        view.FlightTime = 0f;
        view.FlightHeight = 0f;
    }

    private float FlightPhaseSeconds(EntityModel.Pose pose)
    {
        if (pose == EntityModel.Pose.Ascending) return _flyAscentSeconds;
        if (pose == EntityModel.Pose.Descending) return _flyDescentSeconds;
        return 0f;
    }

    private static void ClearForcedMove(EntityView view)
    {
        view.ForcedMove = false;
        view.ForcedStaggerPending = false;
        view.ForcedHitDirection = EntityModel.HitDirection.Back;
    }

    private static EntityModel.Pose PoseOf(EntityView view, (int Uid, EntityModel.Pose Pose) caster)
    {
        if (view.Flight == FlightPhase.Ascent) return EntityModel.Pose.Ascending;
        if (view.Flight == FlightPhase.Cruise) return EntityModel.Pose.Flying;
        if (view.Flight == FlightPhase.Descent) return EntityModel.Pose.Descending;
        if (IsMoving(view))
        {
            if (view.ForcedMove) return EntityModel.Pose.Idle;
            if (view.Flying) return EntityModel.Pose.Flying;
            if (view.Passing) return EntityModel.Pose.Passing;
            return EntityModel.Pose.Moving;
        }
        if (view.Entity.Uid == caster.Uid && caster.Pose == EntityModel.Pose.Casting) return EntityModel.Pose.Casting;
        return EntityModel.Pose.Idle;
    }

    private void Drop(EntityView view)
    {
        var started = Time.time >= view.DropStart;
        view.Model.SetActive(view.Shown && started);
        if (!started) return;
        view.DropSpeed += _dropGravity * Time.deltaTime;
        view.DropHeight = Mathf.Max(0f, view.DropHeight - view.DropSpeed * Time.deltaTime);
        view.Model.transform.position = view.Guide + Vector3.up * view.DropHeight;
    }

    private void Turn(EntityView view)
    {
        var model = view.Model.transform;
        var current = model.eulerAngles.y;
        var wanted = WantedRotation(view).eulerAngles.y;
        var yaw = Mathf.SmoothDampAngle(current, wanted, ref view.TurnVelocity, _turnSmoothTime);
        model.rotation = Quaternion.Euler(0f, yaw, 0f);
    }

    private Quaternion WantedRotation(EntityView view)
    {
        if (view.CastFacing != null) return view.CastFacing.Value;
        if (_gridManager.IsPreviewing && view.PreviewMoved && view.Waypoints.Count > 0 && !HasStarted(view))
            return RotationOf(RealFacing(view.Entity.Uid, view.Entity.Facing));
        if (IsMoving(view) && !view.ForcedMove)
        {
            var ahead = HasStarted(view) ? view.Waypoints.Peek().Position : view.Guide;
            var heading = ahead - view.Model.transform.position;
            heading.y = 0f;
            if (heading != Vector3.zero) return Quaternion.LookRotation(heading);
        }
        if (view.Aim != null) return view.Aim.Value;
        return RotationOf(view.Entity.Facing);
    }

    private GridDirectionFacing RealFacing(int uid, GridDirectionFacing fallback)
    {
        var real = _gridManager.GridState.GetEntityByUid(uid);
        return real != null ? real.Facing : fallback;
    }

    private static bool HasStarted(EntityView view) => view.Waypoints.Count > 0 && Time.time >= view.MoveStartTime;

    private static Vector3 TargetPosition(EntityView view)
    {
        return view.Guide + Vector3.up * view.FlightHeight;
    }

    private static bool IsMoving(EntityView view)
    {
        if (view.Flight != FlightPhase.None) return true;
        if (HasStarted(view)) return true;
        var delta = view.Model.transform.position - TargetPosition(view);
        return delta.sqrMagnitude > SettleDistance * SettleDistance;
    }

    private void Follow(EntityView view)
    {
        var model = view.Model.transform;
        var target = TargetPosition(view);
        if (!IsMoving(view))
        {
            model.position = target;
            view.MoveVelocity = Vector3.zero;
            return;
        }
        var smoothed = Vector3.SmoothDamp(model.position, target, ref view.MoveVelocity, _moveSmoothTime);
        if (view.Flight != FlightPhase.None)
        {
            smoothed.y = target.y;
            view.MoveVelocity.y = 0f;
        }
        model.position = smoothed;
    }

    private Vector3 CellPosition(GridPosition cell, Entity entity, bool flying = false)
    {
        var offset = !flying && Displayed.IsWater(cell) && !Displayed.IsFlying(entity)
            ? -_gridRenderer.WaterDepth - _waterSinkDepth
            : 0f;
        return _gridRenderer.CellCenter(cell, offset);
    }

    private void Place(EntityView view, Vector3 position)
    {
        ResetFlight(view);
        view.Model.transform.position = position;
        view.Guide = position;
        view.MoveVelocity = Vector3.zero;
    }

    private void MoveTo(EntityView view, GridPosition cell)
    {
        var previewing = _gridManager.IsPreviewing;
        if (!previewing) view.MoveStartTime = 0f;
        if (view.Cell.Equals(cell))
        {
            if (!previewing)
            {
                view.PreviewMoved = false;
                view.PreviewPath = null;
            }
            return;
        }
        if (TeleportedTo(view, cell))
        {
            view.Cell = cell;
            view.Waypoints.Clear();
            ResetFlight(view);
            view.Passing = false;
            ClearForcedMove(view);
            view.PreviewMoved = previewing;
            view.PreviewPath = null;
            Place(view, CellPosition(cell, view.Entity));
            return;
        }
        var moves = MovesTo(view, cell);
        view.Cell = cell;
        if (previewing && view.PreviewMoved && moves != null && TryContinuePreviewMove(view, moves))
            return;
        view.Waypoints.Clear();
        ResetFlight(view);
        view.Passing = false;
        ClearForcedMove(view);
        if ((view.PreviewMoved && !previewing) || (previewing && moves == null))
        {
            view.PreviewMoved = false;
            view.PreviewPath = null;
            Place(view, CellPosition(cell, view.Entity));
            view.Model.transform.rotation = RotationOf(view.Entity.Facing);
            view.TurnVelocity = 0f;
            return;
        }
        if (moves != null && moves[^1].Forced)
        {
            view.ForcedMove = true;
            view.ForcedStaggerPending = true;
            view.ForcedHitDirection = ForcedHitDirectionOf(view, moves);
        }
        if (moves == null)
        {
            view.PreviewPath = null;
            view.Waypoints.Enqueue(new Waypoint(CellPosition(cell, view.Entity)));
            return;
        }
        if (previewing)
        {
            view.PreviewMoved = true;
            view.PreviewPath = BuildPreviewPath(moves);
            Place(view, CellPosition(moves[0].From, view.Entity));
            view.MoveStartTime = Time.time + _previewMoveDelay;
        }
        else
        {
            view.PreviewPath = null;
        }
        for (var i = 0; i < moves.Count; i++)
        {
            var move = moves[i];
            view.Waypoints.Enqueue(new Waypoint(CellPosition(move.To, view.Entity, move.Flying), move.Flying, move.Passing));
        }
    }

    private static List<GridPosition> BuildPreviewPath(List<EntityMove> moves)
    {
        var path = new List<GridPosition>(moves.Count + 1) { moves[0].From };
        for (var i = 0; i < moves.Count; i++) path.Add(moves[i].To);
        return path;
    }

    private bool TryContinuePreviewMove(EntityView view, List<EntityMove> moves)
    {
        if (moves.Count == 0 || moves[^1].Forced || view.PreviewPath == null || view.PreviewPath.Count == 0) return false;
        var newPath = BuildPreviewPath(moves);
        var oldPath = view.PreviewPath;
        var commonLen = 0;
        var limit = Mathf.Min(oldPath.Count, newPath.Count);
        while (commonLen < limit && oldPath[commonLen].Equals(newPath[commonLen])) commonLen++;
        var divergeIndex = commonLen - 1;
        if (divergeIndex < 0) return false;
        view.PreviewPath = newPath;
        if (divergeIndex == oldPath.Count - 1 && newPath.Count > oldPath.Count)
        {
            view.MoveStartTime = 0f;
            for (var i = divergeIndex; i < moves.Count; i++)
            {
                var move = moves[i];
                view.Waypoints.Enqueue(new Waypoint(CellPosition(move.To, view.Entity, move.Flying), move.Flying, move.Passing));
            }
            return true;
        }
        view.Waypoints.Clear();
        ResetFlight(view);
        view.Passing = false;
        ClearForcedMove(view);
        var divergeCell = newPath[divergeIndex];
        Place(view, CellPosition(divergeCell, view.Entity));
        var facingRotation = divergeIndex == 0
            ? RotationOf(RealFacing(view.Entity.Uid, view.Entity.Facing))
            : HeadingRotation(newPath[divergeIndex - 1], divergeCell, RealFacing(view.Entity.Uid, view.Entity.Facing));
        view.Model.transform.rotation = facingRotation;
        view.TurnVelocity = 0f;
        view.MoveStartTime = 0f;
        for (var i = divergeIndex; i < moves.Count; i++)
        {
            var move = moves[i];
            view.Waypoints.Enqueue(new Waypoint(CellPosition(move.To, view.Entity, move.Flying), move.Flying, move.Passing));
        }
        return true;
    }

    private Quaternion HeadingRotation(GridPosition from, GridPosition to, GridDirectionFacing fallback)
    {
        var heading = _gridRenderer.CellCenter(to) - _gridRenderer.CellCenter(from);
        heading.y = 0f;
        return heading.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(heading) : RotationOf(fallback);
    }

    private bool TeleportedTo(EntityView view, GridPosition cell)
    {
        var uid = view.Entity.Uid;
        var moves = Displayed.Moves;
        for (var i = 0; i < moves.Count; i++)
        {
            var move = moves[i];
            if (move.Uid == uid && move.Teleport && move.To.Equals(cell)) return true;
        }
        return false;
    }

    private List<EntityMove> MovesTo(EntityView view, GridPosition cell)
    {
        var uid = view.Entity.Uid;
        var allMoves = Displayed.Moves;
        List<EntityMove> moves = null;
        for (var i = 0; i < allMoves.Count; i++)
        {
            var move = allMoves[i];
            if (move.Uid != uid) continue;
            moves ??= new List<EntityMove>();
            moves.Add(move);
        }
        if (moves == null || !moves[^1].To.Equals(cell)) return null;
        if (!_gridManager.IsPreviewing && !moves[0].From.Equals(view.Cell)) return null;
        return moves;
    }

    private EntityModel.HitDirection ForcedHitDirectionOf(EntityView view, List<EntityMove> moves)
    {
        var firstIndex = -1;
        var lastIndex = -1;
        for (var i = 0; i < moves.Count; i++)
        {
            if (!moves[i].Forced) continue;
            if (firstIndex < 0) firstIndex = i;
            lastIndex = i;
        }
        if (firstIndex < 0) return EntityModel.HitDirection.Back;
        var firstForced = moves[firstIndex];
        var lastForced = moves[lastIndex];
        var travel = _gridRenderer.CellCenter(lastForced.To) - _gridRenderer.CellCenter(firstForced.From);
        travel.y = 0f;
        if (travel.sqrMagnitude < 0.0001f && firstForced.Source is { } source)
        {
            travel = _gridRenderer.CellCenter(firstForced.From) - _gridRenderer.CellCenter(source);
            travel.y = 0f;
        }
        return HitDirectionFromTravel(view, travel);
    }

    private EntityModel.HitDirection RecordedHitDirection(EntityView view)
    {
        var incoming = Displayed.HitDirectionOf(view.Entity.Uid);
        if (!incoming.HasValue) return EntityModel.HitDirection.Back;
        var relative = ((int)incoming.Value - (int)view.Entity.Facing * 2 + 8) % 8;
        switch (relative)
        {
            case 0: return EntityModel.HitDirection.Forward;
            case 1: return EntityModel.HitDirection.ForwardRight;
            case 2: return EntityModel.HitDirection.Right;
            case 3: return EntityModel.HitDirection.BackRight;
            case 5: return EntityModel.HitDirection.BackLeft;
            case 6: return EntityModel.HitDirection.Left;
            case 7: return EntityModel.HitDirection.ForwardLeft;
            default: return EntityModel.HitDirection.Back;
        }
    }

    private static EntityModel.HitDirection HitDirectionFromTravel(EntityView view, Vector3 travel)
    {
        travel.y = 0f;
        if (travel.sqrMagnitude < 0.0001f) return EntityModel.HitDirection.Back;
        var facingRotation = RotationOf(view.Entity.Facing);
        var forward = facingRotation * Vector3.forward;
        var right = facingRotation * Vector3.right;
        var dotForward = Vector3.Dot(forward, travel);
        var dotRight = Vector3.Dot(right, travel);
        var angle = Mathf.Atan2(dotRight, dotForward) * Mathf.Rad2Deg;
        if (angle >= -22.5f && angle < 22.5f) return EntityModel.HitDirection.Forward;
        if (angle >= 22.5f && angle < 67.5f) return EntityModel.HitDirection.ForwardRight;
        if (angle >= 67.5f && angle < 112.5f) return EntityModel.HitDirection.Right;
        if (angle >= 112.5f && angle < 157.5f) return EntityModel.HitDirection.BackRight;
        if (angle >= -157.5f && angle < -112.5f) return EntityModel.HitDirection.BackLeft;
        if (angle >= -112.5f && angle < -67.5f) return EntityModel.HitDirection.Left;
        if (angle >= -67.5f && angle < -22.5f) return EntityModel.HitDirection.ForwardLeft;
        return EntityModel.HitDirection.Back;
    }

    private bool TryQueueChasmFall(EntityView view)
    {
        var uid = view.Entity.Uid;
        var allMoves = Displayed.Moves;
        List<EntityMove> moves = null;
        for (var i = 0; i < allMoves.Count; i++)
        {
            var move = allMoves[i];
            if (move.Uid != uid) continue;
            moves ??= new List<EntityMove>();
            moves.Add(move);
        }
        if (moves == null || !Displayed.IsChasm(moves[^1].To)) return false;
        if (moves[^1].Forced)
        {
            view.Visual?.PlayStagger(ForcedHitDirectionOf(view, moves));
        }
        var fall = new ChasmFall
        {
            Model = view.Model,
            Guide = view.Model.transform.position,
            Velocity = view.MoveVelocity,
            DestroyY = _gridRenderer.CellCenter(moves[^1].To).y - _chasmFallDepth
        };
        for (var i = 0; i < moves.Count; i++)
        {
            fall.Waypoints.Enqueue(_gridRenderer.CellCenter(moves[i].To));
        }
        _chasmFalls.Add(fall);
        return true;
    }

    private bool TryQueueTreeFall(EntityView view)
    {
        var fallDirection = Displayed.FallDirectionOf(view.Entity.Uid);
        if (!fallDirection.HasValue) return false;
        var vector = DirectionVector(fallDirection.Value);
        if (vector.sqrMagnitude < 0.0001f) return false;
        var axis = Vector3.Cross(Vector3.up, vector).normalized;
        var start = view.Model.transform.rotation;
        _treeFalls.Add(new TreeFall
        {
            Model = view.Model,
            StartRotation = start,
            EndRotation = Quaternion.AngleAxis(90f, axis) * start
        });
        return true;
    }

    private void UpdateChasmFalls(float step)
    {
        for (var i = _chasmFalls.Count - 1; i >= 0; i--)
        {
            var fall = _chasmFalls[i];
            if (fall.Model == null)
            {
                _chasmFalls.RemoveAt(i);
                continue;
            }
            if (!fall.Falling)
            {
                if (fall.Waypoints.Count > 0)
                {
                    var next = fall.Waypoints.Peek();
                    fall.Guide = Vector3.MoveTowards(fall.Guide, next, step);
                    if (fall.Guide == next) fall.Waypoints.Dequeue();
                }
                fall.Model.transform.position = Vector3.SmoothDamp(fall.Model.transform.position, fall.Guide, ref fall.Velocity, _moveSmoothTime);
                var delta = fall.Model.transform.position - fall.Guide;
                if (fall.Waypoints.Count == 0 && delta.sqrMagnitude <= 0.04f)
                {
                    fall.Model.transform.position = fall.Guide;
                    fall.Falling = true;
                }
                continue;
            }
            fall.FallSpeed += _chasmFallGravity * Time.deltaTime;
            var pos = fall.Model.transform.position;
            pos.y -= fall.FallSpeed * Time.deltaTime;
            fall.Model.transform.position = pos;
            if (pos.y <= fall.DestroyY)
            {
                Destroy(fall.Model);
                _chasmFalls.RemoveAt(i);
            }
        }
    }

    private void UpdateTreeFalls()
    {
        for (var i = _treeFalls.Count - 1; i >= 0; i--)
        {
            var fall = _treeFalls[i];
            if (fall.Model == null)
            {
                _treeFalls.RemoveAt(i);
                continue;
            }
            fall.Elapsed += Time.deltaTime;
            var t = _treeFallSeconds > 0f ? Mathf.Clamp01(fall.Elapsed / _treeFallSeconds) : 1f;
            fall.Model.transform.rotation = Quaternion.Slerp(fall.StartRotation, fall.EndRotation, t * t);
            if (fall.Elapsed >= _treeFallSeconds + _treeFallHoldSeconds)
            {
                Destroy(fall.Model);
                _treeFalls.RemoveAt(i);
            }
        }
    }

    private static Vector3 DirectionVector(GridDirection direction)
    {
        switch (direction)
        {
            case GridDirection.North: return Vector3.forward;
            case GridDirection.NorthEast: return new Vector3(1f, 0f, 1f).normalized;
            case GridDirection.East: return Vector3.right;
            case GridDirection.SouthEast: return new Vector3(1f, 0f, -1f).normalized;
            case GridDirection.South: return Vector3.back;
            case GridDirection.SouthWest: return new Vector3(-1f, 0f, -1f).normalized;
            case GridDirection.West: return Vector3.left;
            case GridDirection.NorthWest: return new Vector3(-1f, 0f, 1f).normalized;
            default: return Vector3.zero;
        }
    }
}
