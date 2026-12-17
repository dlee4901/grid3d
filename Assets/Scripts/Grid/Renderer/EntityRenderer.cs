using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

public class EntityRenderer : LoggableBehaviour
{
    private enum FlightPhase { None, Ascent, Cruise, Descent }

    private readonly struct Waypoint
    {
        public Vector3 Position { get; }
        public bool Flying { get; }
        public bool Passing { get; }

        public Waypoint(Vector3 position, bool flying = false, bool passing = false)
        {
            Position = position;
            Flying = flying;
            Passing = passing;
        }
    }

    private sealed class EntityView
    {
        public GameObject Model;
        public EntityModel Visual;
        public Health Counter;
        public Entity Entity;
        public bool Shown;
        public float Height;
        public GridPosition Cell;
        public bool PreviewOnly;
        public bool PreviewMoved;
        public readonly Queue<Waypoint> Waypoints = new();
        public float MoveStartTime;
        public bool Flying;
        public bool Passing;
        public FlightPhase Flight;
        public float FlightTime;
        public float FlightHeight;
        public bool ForcedMove;
        public bool ForcedStaggerPending;
        public EntityModel.HitDirection ForcedHitDirection;
        public Quaternion? CastFacing;
        public float CastFacingUntil;
        public Quaternion? Aim;
        public float TurnVelocity;
        public Vector3 Guide;
        public Vector3 MoveVelocity;
        public float DropHeight;
        public float DropSpeed;
        public float DropStart;
        public int LastRealHealth = -1;
    }

    [SerializeField] private GridManager _gridManager;
    [SerializeField] private GridRenderer _gridRenderer;
    [SerializeField] private Health _healthPrefab;
    [SerializeField] private float _overlayHeight = 1.5f;
    [SerializeField] private int _overlaySortingOrder = -1;
    [SerializeField] private float _referenceDistance = 10f;
    [SerializeField] private float _minScale = 0.6f;
    [SerializeField] private bool _showHealthCounters = true;
    [SerializeField] private float _pulseStrength = 0.35f;
    [SerializeField] private float _pulseFrequency = 1f;
    [SerializeField] private float _secondsPerCell = 0.1f;
    [SerializeField] private float _moveSmoothTime = 0.08f;
    [SerializeField] private float _previewMoveDelay = 1f;
    [SerializeField] private float _flyHeight = 1.5f;
    [SerializeField] private float _flyAscentSeconds = 0.3f;
    [SerializeField] private float _flyDescentSeconds = 0.3f;
    [SerializeField] private float _flySecondsPerCell = 0.18f;
    [SerializeField] private float _turnSmoothTime = 0.12f;
    [SerializeField] private float _castFacingHold = 0.5f;
    [SerializeField] private float _dropHeight = 2f;
    [SerializeField] private float _dropGravity = 30f;
    [SerializeField] private float _dropStagger = 0.05f;
    [SerializeField] private float _deathHoldSeconds = 0.35f;
    [SerializeField] private Color32 _shadowColor = new(14, 16, 26, 115);

    private readonly Dictionary<int, EntityView> _views = new();
    private readonly List<(GameObject Model, float DestroyAt)> _dying = new();
    private readonly List<GameObject> _activeVfx = new();
    private readonly HashSet<int> _shownUids = new();
    private readonly List<int> _removedUids = new();
    private Canvas _overlayCanvas;
    private Camera _camera;
    private int _hiddenUid = -1;
    private int _aimUid = -1;
    private Quaternion _aimRotation;
    private bool _previewMode;
    private int _dropsQueued;
    private readonly HashSet<string> _landed = new();
    private string _viewsMapId;
    private string _landedMapId;
    private GameObject _destinationShadow;
    private string _destinationShadowEntityId;
    private Material _shadowMaterial;

    private GridState Displayed => _gridManager.DisplayedState;

    public bool ShowHealthCounters
    {
        get => _showHealthCounters;
        set
        {
            if (_showHealthCounters == value) return;
            _showHealthCounters = value;
            foreach (var view in _views.Values) ApplyCounterVisibility(view);
        }
    }

    public bool PreviewMode
    {
        get => _previewMode;
        set
        {
            _previewMode = value;
            foreach (var view in _views.Values) ApplyCounterVisibility(view);
        }
    }

    public void SetHealthCounterVisible(GridPosition position, bool visible)
    {
        var entity = Displayed.GetEntity(position);
        if (entity == null || !_views.TryGetValue(entity.Uid, out var view)) return;
        view.Counter.ForceVisible = visible;
        ApplyCounterVisibility(view);
    }

    public void ClearHealthCounterOverrides()
    {
        foreach (var view in _views.Values)
        {
            view.Counter.ForceVisible = false;
            ApplyCounterVisibility(view);
        }
    }

    public void HideModel(GridPosition? position)
    {
        _hiddenUid = position is { } cell && Displayed.GetEntity(cell) is { } entity ? entity.Uid : -1;
        RefreshEntities();
    }

    public void Build()
    {
        _camera = _gridManager.MainCamera;
        _overlayCanvas = CreateOverlayCanvas();
        RefreshEntities();
        _gridManager.DisplayChanged += RefreshEntities;
        _gridManager.Restarted += ClearViews;
        _gridManager.CommandApplied += PlayCast;
        RenderPipelineManager.beginCameraRendering += ProjectCounters;
    }

    private void OnDestroy()
    {
        RenderPipelineManager.beginCameraRendering -= ProjectCounters;
        if (_gridManager != null)
        {
            _gridManager.DisplayChanged -= RefreshEntities;
            _gridManager.Restarted -= ClearViews;
            _gridManager.CommandApplied -= PlayCast;
        }
        ClearDying();
        ClearActiveVfx();
        ClearDestinationShadow();
        if (_shadowMaterial != null) Destroy(_shadowMaterial);
        if (_overlayCanvas != null) Destroy(_overlayCanvas.gameObject);
    }

    private Canvas CreateOverlayCanvas()
    {
        var canvas = new GameObject("EntityOverlayCanvas").AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = _overlaySortingOrder;
        var scaler = canvas.gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0f;
        return canvas;
    }

    private void ProjectCounters(ScriptableRenderContext context, Camera renderingCamera)
    {
        if (renderingCamera != _camera) return;
        var pulse = Pulse();
        foreach (var view in _views.Values)
        {
            if (!view.Counter.gameObject.activeSelf) continue;
            var world = view.Model.transform.position + Vector3.up * (view.Height + _overlayHeight);
            var screen = renderingCamera.WorldToScreenPoint(world);
            var counterTransform = (RectTransform)view.Counter.transform;
            if (screen.z <= 0f)
            {
                counterTransform.localScale = Vector3.zero;
                continue;
            }
            var steepness = Mathf.Abs(Vector3.Dot((world - renderingCamera.transform.position).normalized, Vector3.down));
            counterTransform.pivot = new Vector2(0.5f, 0.5f * steepness);
            counterTransform.position = new Vector3(screen.x, screen.y, 0f);
            counterTransform.localScale = Vector3.one * Mathf.Clamp(_referenceDistance / screen.z, _minScale, 1f);
            view.Counter.SetPulse(view.Counter.Change != 0 ? pulse : 0f);
            view.Counter.SetAlpha(view.Counter.Change != 0 ? 1f : 0.5f);
        }
    }

    private void Update()
    {
        var step = Time.deltaTime / _secondsPerCell;
        var flyStep = Time.deltaTime / _flySecondsPerCell;
        var caster = PreviewCaster();
        foreach (var view in _views.Values)
        {
            if (view.DropHeight > 0f)
            {
                Drop(view);
                continue;
            }
            AdvanceMovement(view, step, flyStep);
            Follow(view);
            if (!IsMoving(view))
            {
                view.Flying = false;
                view.Passing = false;
            }
            if (view.Visual != null)
            {
                var pose = PoseOf(view, caster);
                var phaseSeconds = FlightPhaseSeconds(pose);
                view.Visual.SetPose(pose, _secondsPerCell, phaseSeconds);
            }
            if (view.ForcedMove && !view.ForcedStaggerPending && !IsMoving(view) && (view.Visual == null || !view.Visual.IsActing))
                ClearForcedMove(view);
            if (view.CastFacing != null && Time.time >= view.CastFacingUntil && (view.Visual == null || !view.Visual.IsActing)) view.CastFacing = null;
            Turn(view);
        }
        CleanupDying();
    }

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

    private bool IsPureMovePreview()
    {
        if (_gridManager.PreviewCommand is not AbilityCommand cast) return false;
        if (!IdRegistry<AbilityConfig>.TryGet(cast.AbilityId, out var config)) return false;
        return config.IsPureMove;
    }

    private bool IsShadowedPreviewCaster(int uid, out GridPosition realPosition)
    {
        realPosition = default;
        if (!_gridManager.IsPreviewing) return false;
        if (IsPureMovePreview()) return false;
        if (_gridManager.PreviewCommand is not AbilityCommand cast) return false;
        var realCaster = _gridManager.GridState.GetEntity(cast.SourcePosition);
        if (realCaster == null || realCaster.Uid != uid) return false;
        realPosition = realCaster.Position;
        return true;
    }

    private (int Uid, EntityModel.Pose Pose) PreviewCaster()
    {
        if (_gridManager.Player?.State is not AbilityPreviewState) return (-1, EntityModel.Pose.Idle);
        if (_gridManager.PreviewCommand is not AbilityCommand cast) return (-1, EntityModel.Pose.Idle);
        var caster = _gridManager.GridState.GetEntity(cast.SourcePosition);
        if (caster == null) return (-1, EntityModel.Pose.Idle);
        return (caster.Uid, PreviewPose(caster.Uid));
    }

    private EntityModel.Pose PreviewPose(int casterUid)
    {
        if (!IsPureMovePreview()) return EntityModel.Pose.Casting;
        var moves = Displayed.Moves;
        for (var i = 0; i < moves.Count; i++)
        {
            var move = moves[i];
            if (move.Uid == casterUid && !move.Forced) return EntityModel.Pose.Moving;
        }
        return EntityModel.Pose.Casting;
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

    private void PlayCast(Command command)
    {
        if (command is not AbilityCommand cast) return;
        if (!IdRegistry<AbilityVisuals>.TryGet(cast.AbilityId, out var visuals)) return;
        var caster = ResolveCaster(cast);
        if (caster != null && _views.TryGetValue(caster.Uid, out var view) && view.Visual != null)
        {
            view.Visual.PlayAbility(cast.AbilityId, visuals.CasterAction);
            if (TryAimFromSource(cast, out var aimRotation))
            {
                view.CastFacing = aimRotation;
                view.CastFacingUntil = Time.time + _castFacingHold;
            }
        }
        SpawnAbilityVfx(cast, caster, visuals);
    }

    private Entity ResolveCaster(AbilityCommand cast)
    {
        var direct = _gridManager.GridState.GetEntity(cast.SourcePosition);
        if (direct != null) return direct;
        var moves = _gridManager.GridState.Moves;
        for (var i = 0; i < moves.Count; i++)
        {
            var move = moves[i];
            if (move.Forced || move.From.Dim1 != cast.SourcePosition) continue;
            var moved = _gridManager.GridState.GetEntityByUid(move.Uid);
            if (moved != null) return moved;
        }
        return null;
    }

    private void SpawnAbilityVfx(AbilityCommand cast, Entity caster, AbilityVisuals visuals)
    {
        if (visuals.Vfx == null) return;
        var state = _gridManager.GridState;
        var sourceCell = new GridPosition(state, cast.SourcePosition);
        var sourceWorld = _gridRenderer.CellCenter(sourceCell);
        var targetWorld = sourceWorld;
        if (cast.TargetPositions.Length > 0)
        {
            var targetCell = new GridPosition(state, cast.TargetPositions[0]);
            targetWorld = _gridRenderer.CellCenter(targetCell);
        }
        var offset = targetWorld - sourceWorld;
        offset.y = 0f;
        Quaternion rotation;
        if (offset != Vector3.zero) rotation = Quaternion.LookRotation(offset);
        else if (caster != null) rotation = RotationOf(caster.Facing);
        else rotation = Quaternion.identity;

        rotation *= Quaternion.Euler(0f, 180f, 0f);
        var spawnPosition = visuals.VfxAnchor == VfxAnchor.Target ? targetWorld : sourceWorld;
        var instance = Instantiate(visuals.Vfx, spawnPosition, rotation, transform);
        PruneDestroyedVfx();
        _activeVfx.Add(instance);
    }

    private void PruneDestroyedVfx()
    {
        for (var i = _activeVfx.Count - 1; i >= 0; i--)
            if (_activeVfx[i] == null) _activeVfx.RemoveAt(i);
    }

    private void ClearActiveVfx()
    {
        for (var i = 0; i < _activeVfx.Count; i++)
            if (_activeVfx[i] != null) Destroy(_activeVfx[i]);
        _activeVfx.Clear();
    }

    private bool TryAimFromSource(AbilityCommand cast, out Quaternion rotation)
    {
        rotation = Quaternion.identity;
        if (cast.TargetPositions.Length == 0) return false;
        var source = new GridPosition(_gridManager.GridState, cast.SourcePosition);
        var target = new GridPosition(_gridManager.GridState, cast.TargetPositions[0]);
        var offset = _gridRenderer.CellCenter(target) - _gridRenderer.CellCenter(source);
        offset.y = 0f;
        if (offset == Vector3.zero) return false;
        rotation = Quaternion.LookRotation(offset);
        return true;
    }

    private bool TryAim(AbilityCommand cast, out Entity caster, out Quaternion rotation)
    {
        rotation = Quaternion.identity;
        caster = _gridManager.GridState.GetEntity(cast.SourcePosition);
        if (caster == null || cast.TargetPositions.Length == 0) return false;
        var target = new GridPosition(_gridManager.GridState, cast.TargetPositions[0]);
        var offset = _gridRenderer.CellCenter(target) - _gridRenderer.CellCenter(caster.Position);
        offset.y = 0f;
        if (offset == Vector3.zero) return false;
        rotation = Quaternion.LookRotation(offset);
        return true;
    }

    private void UpdateAim()
    {
        _aimUid = -1;
        if (_gridManager.PreviewCommand is not AbilityCommand cast) return;
        if (!TryAim(cast, out var caster, out _aimRotation)) return;
        if (PreviewPose(caster.Uid) != EntityModel.Pose.Casting) return;
        _aimUid = caster.Uid;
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

    private const float SettleDistance = 0.01f;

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
            if (!previewing) view.PreviewMoved = false;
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
            Place(view, _gridRenderer.CellCenter(cell));
            return;
        }
        var moves = MovesTo(view, cell);
        view.Cell = cell;
        view.Waypoints.Clear();
        ResetFlight(view);
        view.Passing = false;
        ClearForcedMove(view);
        if ((view.PreviewMoved && !previewing) || (previewing && moves == null))
        {
            view.PreviewMoved = false;
            Place(view, _gridRenderer.CellCenter(cell));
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
            view.Waypoints.Enqueue(new Waypoint(_gridRenderer.CellCenter(cell)));
            return;
        }
        if (previewing)
        {
            view.PreviewMoved = true;
            Place(view, _gridRenderer.CellCenter(moves[0].From));
            view.MoveStartTime = Time.time + _previewMoveDelay;
        }
        for (var i = 0; i < moves.Count; i++)
        {
            var move = moves[i];
            view.Waypoints.Enqueue(new Waypoint(_gridRenderer.CellCenter(move.To), move.Flying, move.Passing));
        }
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

    private Vector3? LastCommandSourceWorld()
    {
        if (_gridManager.LastCommand is not AbilityCommand cast) return null;
        var source = new GridPosition(Displayed, cast.SourcePosition);
        if (!source.IsValid()) return null;
        return _gridRenderer.CellCenter(source);
    }

    private static EntityModel.HitDirection HitDirectionOf(EntityView view, Vector3? sourceWorld)
    {
        if (sourceWorld == null) return EntityModel.HitDirection.Back;
        var travel = view.Model.transform.position - sourceWorld.Value;
        return HitDirectionFromTravel(view, travel);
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

    private float Pulse() => _pulseStrength * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * _pulseFrequency * 2f * Mathf.PI));

    private void ClearViews()
    {
        _hiddenUid = -1;
        _dropsQueued = 0;
        _landed.Clear();
        _landedMapId = _viewsMapId;
        foreach (var view in _views.Values)
            if (view.DropHeight <= 0f) _landed.Add(LandingKey(view.Entity));
        foreach (var view in _views.Values)
        {
            Destroy(view.Model);
            Destroy(view.Counter.gameObject);
        }
        _views.Clear();
        ClearDying();
        ClearActiveVfx();
        ClearDestinationShadow();
    }

    public void RefreshEntities()
    {
        _shownUids.Clear();
        UpdateAim();
        var hitSource = _gridManager.IsPreviewing ? null : LastCommandSourceWorld();
        Entity shadowEntity = null;
        foreach (var entity in Displayed.ResolutionOrder.Entities)
        {
            var position = entity.Position;
            var renderCell = position;
            if (IsShadowedPreviewCaster(entity.Uid, out var realPosition) && !realPosition.Equals(position))
            {
                renderCell = realPosition;
                shadowEntity = entity;
            }
            if (!_views.TryGetValue(entity.Uid, out var view) && !TryCreateView(entity, out view)) continue;
            if (!_gridManager.IsPreviewing) view.PreviewOnly = false;
            view.Entity = entity;
            view.Shown = entity.Uid != _hiddenUid;
            view.Model.SetActive(view.Shown && view.DropHeight <= 0f);
            view.Aim = entity.Uid == _aimUid ? _aimRotation : null;
            MoveTo(view, renderCell);
            if (entity.TryGetComponent<HealthComponent>(out var health))
            {
                if (!_gridManager.IsPreviewing)
                {
                    if (view.LastRealHealth >= 0 && health.Current < view.LastRealHealth && !view.ForcedStaggerPending)
                        view.Visual?.PlayStagger(HitDirectionOf(view, hitSource));
                    view.LastRealHealth = health.Current;
                }
                view.Counter.SetHealthCount(health.Current);
                view.Counter.SetOwner(entity, _gridManager.ViewerSide);
                view.Counter.SetPrevious(RealHealth(entity.Uid, health.Current));
                view.Counter.SetDead(false);
            }
            ApplyCounterVisibility(view);
            _shownUids.Add(entity.Uid);
        }
        _removedUids.Clear();
        foreach (var uid in _views.Keys)
        {
            if (!_shownUids.Contains(uid)) _removedUids.Add(uid);
        }
        for (var i = 0; i < _removedUids.Count; i++)
        {
            var uid = _removedUids[i];
            var view = _views[uid];
            if (view.PreviewOnly)
            {
                Destroy(view.Counter.gameObject);
                _views.Remove(uid);
                Destroy(view.Model);
                continue;
            }
            if (_gridManager.IsPreviewing)
            {
                var real = _gridManager.GridState.GetEntityByUid(uid);
                view.Shown = real != null;
                view.Model.SetActive(view.Shown);
                if (view.Shown) ShowDeath(view, real);
                ApplyCounterVisibility(view);
                continue;
            }
            Destroy(view.Counter.gameObject);
            _views.Remove(uid);
            var deathSeconds = view.Visual != null ? view.Visual.PlayDeath(HitDirectionOf(view, hitSource)) : 0f;
            if (deathSeconds > 0f) _dying.Add((view.Model, Time.time + deathSeconds + _deathHoldSeconds));
            else Destroy(view.Model);
        }
        UpdateDestinationShadow(shadowEntity);
    }

    private void UpdateDestinationShadow(Entity projected)
    {
        if (projected == null)
        {
            if (_destinationShadow != null) _destinationShadow.SetActive(false);
            return;
        }
        if (_destinationShadow == null || _destinationShadowEntityId != projected.Id)
        {
            ClearDestinationShadow();
            _destinationShadow = CreateDestinationShadow(projected.Id);
            _destinationShadowEntityId = _destinationShadow != null ? projected.Id : null;
        }
        if (_destinationShadow == null) return;
        var shadowTransform = _destinationShadow.transform;
        shadowTransform.position = _gridRenderer.CellCenter(projected.Position);
        shadowTransform.rotation = RotationOf(projected.Facing);
        _destinationShadow.SetActive(true);
    }

    private GameObject CreateDestinationShadow(string entityId)
    {
        if (!IdRegistry<EntityAssets>.TryGet(entityId, out var assets) || assets.Model3D == null) return null;
        var shadow = Instantiate(assets.Model3D, transform);
        shadow.name = $"{entityId}_PreviewShadow";
        if (shadow.TryGetComponent<EntityModel>(out var entityModel)) Destroy(entityModel);
        var material = GetOrCreateShadowMaterial();
        var renderers = shadow.GetComponentsInChildren<Renderer>(true);
        for (var i = 0; i < renderers.Length; i++)
        {
            var renderer = renderers[i];
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            if (material == null) continue;
            var slots = renderer.sharedMaterials.Length;
            var materials = new Material[slots];
            for (var j = 0; j < slots; j++) materials[j] = material;
            renderer.sharedMaterials = materials;
        }
        return shadow;
    }

    private Material GetOrCreateShadowMaterial()
    {
        if (_shadowMaterial != null) return _shadowMaterial;
        var shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Sprites/Default");
        if (shader == null) return null;
        var material = new Material(shader);
        material.name = "PreviewDestinationShadow";
        material.SetFloat("_Surface", 1f);
        material.SetFloat("_Blend", 0f);
        material.SetFloat("_ZWrite", 0f);
        material.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
        material.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.renderQueue = (int)RenderQueue.Transparent;
        var color = (Color)_shadowColor;
        material.SetColor("_BaseColor", color);
        material.color = color;
        _shadowMaterial = material;
        return _shadowMaterial;
    }

    private void ClearDestinationShadow()
    {
        if (_destinationShadow != null) Destroy(_destinationShadow);
        _destinationShadow = null;
        _destinationShadowEntityId = null;
    }

    private void CleanupDying()
    {
        for (var i = _dying.Count - 1; i >= 0; i--)
        {
            if (_dying[i].Model != null && Time.time < _dying[i].DestroyAt) continue;
            if (_dying[i].Model != null) Destroy(_dying[i].Model);
            _dying.RemoveAt(i);
        }
    }

    private void ClearDying()
    {
        foreach (var (model, _) in _dying) if (model != null) Destroy(model);
        _dying.Clear();
    }

    private void ShowDeath(EntityView view, Entity real)
    {
        view.Entity = real;
        MoveTo(view, real.Position);
        if (!real.TryGetComponent<HealthComponent>(out var health)) return;
        view.Counter.SetHealthCount(0);
        view.Counter.SetPrevious(health.Current);
        view.Counter.SetDead(true);
    }

    private int RealHealth(int uid, int fallback)
    {
        if (!_gridManager.IsPreviewing) return fallback;
        var real = _gridManager.GridState.GetEntityByUid(uid);
        return real != null && real.TryGetComponent<HealthComponent>(out var health) ? health.Current : fallback;
    }

    public static Quaternion RotationOf(GridDirectionFacing facing) => Quaternion.Euler(0f, 90f * (int)facing, 0f);

    private bool TryCreateView(Entity entity, out EntityView view)
    {
        view = null;
        if (!IdRegistry<EntityAssets>.TryGet(entity.Id, out var assets) || assets.Model3D == null)
        {
            LogError($"Entity '{entity.Id}' is missing EntityAssets or Model3D");
            return false;
        }

        var rotation = RotationOf(entity.Facing);
        view = new EntityView
        {
            Model = Instantiate(assets.Model3D, _gridRenderer.CellCenter(entity.Position), rotation, transform),
            Counter = Instantiate(_healthPrefab, _overlayCanvas.transform),
            Entity = entity,
            Cell = entity.Position,
            PreviewOnly = _gridManager.IsPreviewing,
            LastRealHealth = entity.TryGetComponent<HealthComponent>(out var health) ? health.Current : -1
        };
        view.Guide = view.Model.transform.position;
        var landed = _landedMapId == Displayed.Definition.Id && _landed.Contains(LandingKey(entity));
        _viewsMapId = Displayed.Definition.Id;
        if (_previewMode && !landed) QueueDrop(view);
        if (!view.Model.TryGetComponent(out view.Visual)) LogError($"Model for '{entity.Id}' has no EntityModel component");
        view.Height = ModelHeight(view.Model);
        _views[entity.Uid] = view;
        return true;
    }

    private static string LandingKey(Entity entity)
    {
        var player = entity.TryGetComponent<ControlComponent>(out var control) ? control.PlayerController : 0;
        return $"{player}:{entity.Id}:{entity.Position.Dim1}";
    }

    private void QueueDrop(EntityView view)
    {
        view.DropHeight = _dropHeight;
        view.DropSpeed = 0f;
        view.DropStart = Mathf.Max(Time.time, _gridRenderer.TilesLandedAt) + _dropsQueued * _dropStagger;
        _dropsQueued++;
        view.Model.transform.position = view.Guide + Vector3.up * _dropHeight;
        view.Model.SetActive(false);
    }

    public static float ModelHeight(GameObject model)
    {
        var renderers = model.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return 0f;
        var bounds = renderers[0].bounds;
        for (var i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
        return bounds.max.y - model.transform.position.y;
    }

    private void ApplyCounterVisibility(EntityView view)
    {
        var hasHealth = view.Entity.TryGetComponent<HealthComponent>(out HealthComponent _);
        view.Counter.gameObject.SetActive(!_previewMode && view.Shown && hasHealth
                                          && (_showHealthCounters || view.Counter.ForceVisible || view.Counter.Change != 0));
    }
}
