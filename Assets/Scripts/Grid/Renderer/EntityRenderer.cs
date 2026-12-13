using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

public class EntityRenderer : LoggableBehaviour
{
    private sealed class EntityView
    {
        public GameObject Model;
        public EntityModel Visual;
        public Health Counter;
        public Entity Entity;
        public bool Shown;
        public float Height;
        public GridPosition Cell;
        public bool PreviewMoved;
        public readonly Queue<Vector3> Waypoints = new();
        public float MoveStartTime;
        public bool ForcedMove;
        public bool ForcedStaggerPending;
        public Quaternion? ForcedFacing;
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
    [SerializeField] private float _turnSmoothTime = 0.12f;
    [SerializeField] private float _castFacingHold = 0.5f;
    [SerializeField] private float _dropHeight = 2f;
    [SerializeField] private float _dropGravity = 30f;
    [SerializeField] private float _dropStagger = 0.05f;
    [SerializeField] private float _deathHoldSeconds = 0.35f;

    private readonly Dictionary<int, EntityView> _views = new();
    private readonly List<(GameObject Model, float DestroyAt)> _dying = new();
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
        var caster = PreviewCaster();
        foreach (var view in _views.Values)
        {
            if (view.DropHeight > 0f)
            {
                Drop(view);
                continue;
            }
            if (HasStarted(view))
            {
                if (view.ForcedMove && view.ForcedStaggerPending)
                {
                    view.ForcedStaggerPending = false;
                    view.Visual?.PlayStagger();
                }
                view.Guide = Vector3.MoveTowards(view.Guide, view.Waypoints.Peek(), step);
                if (view.Guide == view.Waypoints.Peek()) view.Waypoints.Dequeue();
            }
            Follow(view);
            if (view.Visual != null) view.Visual.SetPose(PoseOf(view, caster), _secondsPerCell);
            if (view.ForcedMove && !view.ForcedStaggerPending && !IsMoving(view) && (view.Visual == null || !view.Visual.IsActing))
                ClearForcedMove(view);
            if (view.CastFacing != null && Time.time >= view.CastFacingUntil && (view.Visual == null || !view.Visual.IsActing)) view.CastFacing = null;
            Turn(view);
        }
        CleanupDying();
    }

    private static void ClearForcedMove(EntityView view)
    {
        view.ForcedMove = false;
        view.ForcedStaggerPending = false;
        view.ForcedFacing = null;
    }

    private static EntityModel.Pose PoseOf(EntityView view, (int Uid, EntityModel.Pose Pose) caster)
    {
        if (IsMoving(view)) return view.ForcedMove ? EntityModel.Pose.Idle : EntityModel.Pose.Moving;
        if (view.Entity.Uid == caster.Uid && caster.Pose == EntityModel.Pose.Casting) return EntityModel.Pose.Casting;
        return EntityModel.Pose.Idle;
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
        if (command is not AbilityCommand cast || !IdRegistry<AbilityVisuals>.TryGet(cast.AbilityId, out var visuals)) return;
        var caster = _gridManager.GridState.GetEntity(cast.SourcePosition);
        if (caster == null || !_views.TryGetValue(caster.Uid, out var view) || view.Visual == null) return;
        view.Visual.Play(visuals.CasterAction);
        if (!TryAim(cast, out _, out var rotation)) return;
        view.CastFacing = rotation;
        view.CastFacingUntil = Time.time + _castFacingHold;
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
        if (view.ForcedFacing != null && !view.ForcedStaggerPending) return view.ForcedFacing.Value;
        if (IsMoving(view))
        {
            var ahead = HasStarted(view) ? view.Waypoints.Peek() : view.Guide;
            var heading = ahead - view.Model.transform.position;
            heading.y = 0f;
            if (heading != Vector3.zero) return Quaternion.LookRotation(heading);
        }
        if (view.Aim != null) return view.Aim.Value;
        return RotationOf(view.Entity.Facing);
    }

    private const float SettleDistance = 0.01f;

    private static bool HasStarted(EntityView view) => view.Waypoints.Count > 0 && Time.time >= view.MoveStartTime;

    private static bool IsMoving(EntityView view)
        => HasStarted(view) || (view.Model.transform.position - view.Guide).sqrMagnitude > SettleDistance * SettleDistance;

    private void Follow(EntityView view)
    {
        var model = view.Model.transform;
        if (!IsMoving(view))
        {
            model.position = view.Guide;
            view.MoveVelocity = Vector3.zero;
            return;
        }
        model.position = Vector3.SmoothDamp(model.position, view.Guide, ref view.MoveVelocity, _moveSmoothTime);
    }

    private void Place(EntityView view, Vector3 position)
    {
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
            ClearForcedMove(view);
            view.PreviewMoved = previewing;
            Place(view, _gridRenderer.CellCenter(cell));
            return;
        }
        var moves = MovesTo(view, cell);
        var movePath = PathFromMoves(moves);
        view.Cell = cell;
        view.Waypoints.Clear();
        ClearForcedMove(view);
        if ((view.PreviewMoved && !previewing) || (previewing && movePath == null))
        {
            view.PreviewMoved = false;
            Place(view, _gridRenderer.CellCenter(cell));
            return;
        }
        if (moves != null && moves[^1].Forced)
        {
            view.ForcedMove = true;
            view.ForcedStaggerPending = true;
            view.ForcedFacing = ForcedFacingOf(moves);
        }
        if (movePath == null)
        {
            view.Waypoints.Enqueue(_gridRenderer.CellCenter(cell));
            return;
        }
        if (previewing)
        {
            view.PreviewMoved = true;
            Place(view, _gridRenderer.CellCenter(movePath[0]));
            view.MoveStartTime = Time.time + _previewMoveDelay;
        }
        for (var i = 1; i < movePath.Count; i++)
            view.Waypoints.Enqueue(_gridRenderer.CellCenter(movePath[i]));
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

    private static List<GridPosition> PathFromMoves(List<EntityMove> moves)
    {
        if (moves == null) return null;
        var path = new List<GridPosition>(moves.Count + 1) { moves[0].From };
        for (var i = 0; i < moves.Count; i++) path.Add(moves[i].To);
        return path;
    }

    private Quaternion? ForcedFacingOf(List<EntityMove> moves)
    {
        var firstIndex = -1;
        var lastIndex = -1;
        for (var i = 0; i < moves.Count; i++)
        {
            if (!moves[i].Forced) continue;
            if (firstIndex < 0) firstIndex = i;
            lastIndex = i;
        }
        if (firstIndex < 0) return null;
        var firstForced = moves[firstIndex];
        var lastForced = moves[lastIndex];
        var offset = firstForced.Source is { } source
            ? _gridRenderer.CellCenter(source) - _gridRenderer.CellCenter(firstForced.From)
            : Vector3.zero;
        offset.y = 0f;
        if (offset == Vector3.zero)
        {
            offset = _gridRenderer.CellCenter(firstForced.From) - _gridRenderer.CellCenter(lastForced.To);
            offset.y = 0f;
        }
        return offset == Vector3.zero ? null : Quaternion.LookRotation(offset);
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
    }

    public void RefreshEntities()
    {
        _shownUids.Clear();
        UpdateAim();
        foreach (var entity in Displayed.ResolutionOrder.Entities)
        {
            var position = entity.Position;
            if (!_views.TryGetValue(entity.Uid, out var view) && !TryCreateView(entity, out view)) continue;
            view.Entity = entity;
            view.Shown = entity.Uid != _hiddenUid;
            view.Model.SetActive(view.Shown && view.DropHeight <= 0f);
            view.Aim = entity.Uid == _aimUid ? _aimRotation : null;
            MoveTo(view, position);
            if (entity.TryGetComponent<HealthComponent>(out var health))
            {
                if (!_gridManager.IsPreviewing)
                {
                    if (view.LastRealHealth >= 0 && health.Current < view.LastRealHealth && !view.ForcedStaggerPending)
                        view.Visual?.PlayStagger();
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
            var deathSeconds = view.Visual != null ? view.Visual.PlayDeath() : 0f;
            if (deathSeconds > 0f) _dying.Add((view.Model, Time.time + deathSeconds + _deathHoldSeconds));
            else Destroy(view.Model);
        }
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
