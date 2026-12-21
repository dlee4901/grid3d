using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public partial class EntityRenderer : LoggableBehaviour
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
        public string EntityId;
        public bool Shown;
        public float Height;
        public GridPosition Cell;
        public bool PreviewOnly;
        public bool PreviewMoved;
        public List<GridPosition> PreviewPath;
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
        public readonly EntityOverlayRenderer.EntityMarkers Markers = new();
    }

    [SerializeField] private GridManager _gridManager;
    [SerializeField] private GridRenderer _gridRenderer;
    [SerializeField] private Health _healthPrefab;
    [SerializeField] private float _overlayHeight = 1.5f;
    [SerializeField] private int _overlaySortingOrder = -1;
    [SerializeField] private float _referenceDistance = 10f;
    [SerializeField] private float _minScale = 0.6f;
    [SerializeField] private bool _showHealthCounters = true;
    [SerializeField] private bool _useHealthPips = true;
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
    private sealed class ChasmFall
    {
        public GameObject Model;
        public readonly Queue<Vector3> Waypoints = new();
        public Vector3 Guide;
        public Vector3 Velocity;
        public bool Falling;
        public float FallSpeed;
        public float DestroyY;
    }

    private sealed class TreeFall
    {
        public GameObject Model;
        public Quaternion StartRotation;
        public Quaternion EndRotation;
        public float Elapsed;
    }

    [SerializeField] private float _dropHeight = 2f;
    [SerializeField] private float _dropGravity = 30f;
    [SerializeField] private float _dropStagger = 0.05f;
    [SerializeField] private float _deathHoldSeconds = 0.35f;
    [SerializeField] private float _chasmFallGravity = 30f;
    [SerializeField] private float _chasmFallDepth = 3.5f;
    [SerializeField] private float _waterSinkDepth = 0.18f;
    [SerializeField] private float _treeFallSeconds = 0.45f;
    [SerializeField] private float _treeFallHoldSeconds = 0.35f;

    private readonly Dictionary<int, EntityView> _views = new();
    private readonly List<(GameObject Model, float DestroyAt)> _dying = new();
    private readonly List<ChasmFall> _chasmFalls = new();
    private readonly List<TreeFall> _treeFalls = new();
    private readonly HashSet<int> _shownUids = new();
    private readonly List<int> _removedUids = new();
    private readonly HashSet<string> _landed = new();

    private EntityOverlayRenderer _overlay;
    private EntityCastVfxPlayer _castVfx;
    private Camera _camera;
    private int _hiddenUid = -1;
    private bool _previewMode;
    private bool _showTriggerCooldowns;
    private int _dropsQueued;
    private string _viewsMapId;
    private string _landedMapId;
    private GameObject _destinationShadow;
    private string _destinationShadowEntityId;
    private Material _shadowMaterial;

    private const float SettleDistance = 0.01f;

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

    public bool UseHealthPips
    {
        get => _useHealthPips;
        set
        {
            if (_useHealthPips == value) return;
            _useHealthPips = value;
            foreach (var view in _views.Values) view.Counter.SetUsePips(_useHealthPips);
        }
    }

    private void OnValidate()
    {
        if (!Application.isPlaying) return;
        foreach (var view in _views.Values) view.Counter.SetUsePips(_useHealthPips);
    }

    public bool ShowTriggerCooldowns
    {
        get => _showTriggerCooldowns;
        set
        {
            if (_showTriggerCooldowns == value) return;
            _showTriggerCooldowns = value;
            foreach (var view in _views.Values)
            {
                view.Counter.SetTurnStartCooldown(_showTriggerCooldowns ? EntityOverlayRenderer.TriggerCooldown(view.Entity) : null);
                ApplyCounterVisibility(view);
            }
        }
    }

    public bool PreviewMode
    {
        get => _previewMode;
        set
        {
            _previewMode = value;
            foreach (var view in _views.Values)
            {
                ApplyCounterVisibility(view);
                UpdateMarkers(view);
            }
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
        _overlay = new EntityOverlayRenderer(
            _gridManager,
            _gridRenderer,
            transform,
            _overlaySortingOrder,
            _overlayHeight,
            _referenceDistance,
            _minScale);
        _castVfx = new EntityCastVfxPlayer(_gridManager, _gridRenderer, transform);
        RefreshEntities();
        _gridManager.DisplayChanged += RefreshEntities;
        _gridManager.Restarted += ClearViews;
        _gridManager.CommandApplied += OnCommandApplied;
        RenderPipelineManager.beginCameraRendering += ProjectCounters;
    }

    private void OnDestroy()
    {
        RenderPipelineManager.beginCameraRendering -= ProjectCounters;
        if (_gridManager != null)
        {
            _gridManager.DisplayChanged -= RefreshEntities;
            _gridManager.Restarted -= ClearViews;
            _gridManager.CommandApplied -= OnCommandApplied;
        }
        ClearDying();
        _castVfx?.ClearActiveVfx();
        ClearDestinationShadow();
        if (_shadowMaterial != null) Destroy(_shadowMaterial);
        _overlay?.Dispose();
    }

    private void OnCommandApplied(Command command)
    {
        _castVfx.PlayCast(command, (casterUid, visuals, aimRotation) =>
        {
            if (!_views.TryGetValue(casterUid, out var view) || view.Visual == null) return;
            if (command is AbilityCommand cast)
            {
                view.Visual.PlayAbility(cast.AbilityId, visuals.CasterAction);
            }
            if (aimRotation.HasValue)
            {
                view.CastFacing = aimRotation.Value;
                view.CastFacingUntil = Time.time + _castFacingHold;
            }
        });
    }

    private void ProjectCounters(ScriptableRenderContext context, Camera renderingCamera)
    {
        if (renderingCamera != _camera || _overlay == null) return;
        var pulse = Pulse();
        foreach (var view in _views.Values)
        {
            _overlay.ProjectCounter(renderingCamera, view.Counter, view.Model.transform.position, view.Height, pulse);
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
            {
                ClearForcedMove(view);
            }
            if (view.CastFacing != null && Time.time >= view.CastFacingUntil && (view.Visual == null || !view.Visual.IsActing))
            {
                view.CastFacing = null;
            }
            Turn(view);
            _overlay.SyncMarkers(view.Markers, view.Entity, view.Model.transform, view.Guide, view.PreviewMoved);
        }
        UpdateChasmFalls(step);
        UpdateTreeFalls();
        CleanupDying();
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

    private float Pulse() => _pulseStrength * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * _pulseFrequency * 2f * Mathf.PI));

    private void ClearViews()
    {
        _hiddenUid = -1;
        _dropsQueued = 0;
        _landed.Clear();
        _landedMapId = _viewsMapId;
        foreach (var view in _views.Values)
        {
            if (view.DropHeight <= 0f) _landed.Add(LandingKey(view.Entity));
        }
        foreach (var view in _views.Values)
        {
            Destroy(view.Model);
            Destroy(view.Counter.gameObject);
            EntityOverlayRenderer.DestroyMarkers(view.Markers);
        }
        _views.Clear();
        ClearDying();
        _castVfx?.ClearActiveVfx();
        ClearDestinationShadow();
    }

    public void RefreshEntities()
    {
        _shownUids.Clear();
        _castVfx.UpdateAim(PreviewPose);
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
            if (_views.TryGetValue(entity.Uid, out var view) && view.EntityId != entity.Id)
            {
                DestroyView(entity.Uid, view);
                view = null;
            }
            if (view == null && !TryCreateView(entity, out view)) continue;
            if (!_gridManager.IsPreviewing) view.PreviewOnly = false;
            view.Entity = entity;
            view.Shown = entity.Uid != _hiddenUid;
            view.Model.SetActive(view.Shown && view.DropHeight <= 0f);
            view.Aim = entity.Uid == _castVfx.AimUid ? _castVfx.AimRotation : null;
            MoveTo(view, renderCell);
            if (entity.TryGetComponent<HealthComponent>(out var health))
            {
                if (!_gridManager.IsPreviewing)
                {
                    if (view.LastRealHealth >= 0 && health.Current < view.LastRealHealth && !view.ForcedStaggerPending)
                    {
                        view.Visual?.PlayStagger(RecordedHitDirection(view));
                    }
                    view.LastRealHealth = health.Current;
                }
                view.Counter.SetHealthCount(health.Current);
                view.Counter.SetOwner(entity, _gridManager.ViewerSide);
                view.Counter.SetPrevious(RealHealth(entity.Uid, health.Current));
                view.Counter.SetDead(false);
                view.Counter.SetStatuses(entity);
                view.Counter.SetTurnStartCooldown(_showTriggerCooldowns ? EntityOverlayRenderer.TriggerCooldown(entity) : null);
            }
            ApplyCounterVisibility(view);
            UpdateMarkers(view);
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
                EntityOverlayRenderer.DestroyMarkers(view.Markers);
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
            EntityOverlayRenderer.DestroyMarkers(view.Markers);
            _views.Remove(uid);
            if (TryQueueChasmFall(view)) continue;
            if (TryQueueTreeFall(view)) continue;
            var deathSeconds = view.Visual != null ? view.Visual.PlayDeath(RecordedHitDirection(view)) : 0f;
            if (deathSeconds > 0f) _dying.Add((view.Model, Time.time + deathSeconds + _deathHoldSeconds));
            else Destroy(view.Model);
        }
        UpdateDestinationShadow(shadowEntity);
    }

    private void ApplyCounterVisibility(EntityView view)
    {
        EntityOverlayRenderer.ApplyCounterVisibility(
            view.Counter,
            view.Entity,
            _previewMode,
            view.Shown,
            _showHealthCounters,
            _showTriggerCooldowns);
    }

    private void UpdateMarkers(EntityView view)
    {
        _overlay.UpdateMarkers(
            view.Markers,
            view.Entity,
            view.Counter,
            view.Model.transform,
            view.Guide,
            _previewMode,
            view.Shown,
            view.DropHeight,
            view.PreviewMoved);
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
        shadowTransform.position = CellPosition(projected.Position, projected);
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
        var color = (Color)_gridRenderer.Palette.PreviewShadow;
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
        foreach (var (model, _) in _dying)
        {
            if (model != null) Destroy(model);
        }
        _dying.Clear();
        foreach (var fall in _chasmFalls)
        {
            if (fall.Model != null) Destroy(fall.Model);
        }
        _chasmFalls.Clear();
        foreach (var fall in _treeFalls)
        {
            if (fall.Model != null) Destroy(fall.Model);
        }
        _treeFalls.Clear();
    }

    private void ShowDeath(EntityView view, Entity real)
    {
        view.Entity = real;
        MoveTo(view, real.Position);
        if (!real.TryGetComponent<HealthComponent>(out var health)) return;
        view.Counter.SetHealthCount(0);
        view.Counter.SetPrevious(health.Current);
        view.Counter.SetDead(true);
        view.Counter.SetStatuses(null);
        view.Counter.SetTurnStartCooldown(null);
        EntityOverlayRenderer.HideMarkers(view.Markers);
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
            Model = Instantiate(assets.Model3D, CellPosition(entity.Position, entity), rotation, transform),
            Counter = Instantiate(_healthPrefab, _overlay.Canvas.transform),
            Entity = entity,
            EntityId = entity.Id,
            Cell = entity.Position,
            PreviewOnly = _gridManager.IsPreviewing,
            LastRealHealth = entity.TryGetComponent<HealthComponent>(out var health) ? health.Current : -1
        };
        view.Counter.SetUsePips(_useHealthPips);
        view.Counter.SetAlignPipsLeft(false);
        view.Guide = view.Model.transform.position;
        var landed = _landedMapId == Displayed.Definition.Id && _landed.Contains(LandingKey(entity));
        _viewsMapId = Displayed.Definition.Id;
        if (_previewMode && !landed) QueueDrop(view);
        if (!view.Model.TryGetComponent(out view.Visual)) LogError($"Model for '{entity.Id}' has no EntityModel component");
        view.Height = ModelHeight(view.Model);
        _views[entity.Uid] = view;
        return true;
    }

    private void DestroyView(int uid, EntityView view)
    {
        Destroy(view.Model);
        Destroy(view.Counter.gameObject);
        EntityOverlayRenderer.DestroyMarkers(view.Markers);
        _views.Remove(uid);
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
}
