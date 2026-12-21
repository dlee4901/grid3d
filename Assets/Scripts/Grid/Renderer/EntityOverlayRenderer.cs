using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

public sealed class EntityOverlayRenderer
{
    public sealed class EntityMarkers
    {
        public GameObject FacingMarker;
        public MeshRenderer FacingRenderer;
        public GameObject ShieldMarker;
        public GridDirectionFacing? ShieldFacing;
    }

    private readonly GridManager _gridManager;
    private readonly GridRenderer _gridRenderer;
    private readonly Transform _markerParent;
    private readonly float _overlayHeight;
    private readonly float _referenceDistance;
    private readonly float _minScale;

    private Canvas _overlayCanvas;
    private Material _markerMaterial;
    private Mesh _facingOutlineMesh;
    private Mesh _facingFillMesh;
    private Mesh _shieldMesh;
    private MaterialPropertyBlock _markerBlock;

    public Canvas Canvas => _overlayCanvas;

    public EntityOverlayRenderer(
        GridManager gridManager,
        GridRenderer gridRenderer,
        Transform markerParent,
        int overlaySortingOrder,
        float overlayHeight,
        float referenceDistance,
        float minScale)
    {
        _gridManager = gridManager;
        _gridRenderer = gridRenderer;
        _markerParent = markerParent;
        _overlayHeight = overlayHeight;
        _referenceDistance = referenceDistance;
        _minScale = minScale;
        _overlayCanvas = CreateOverlayCanvas(overlaySortingOrder);
    }

    public void Dispose()
    {
        if (_markerMaterial != null) Object.Destroy(_markerMaterial);
        if (_facingOutlineMesh != null) Object.Destroy(_facingOutlineMesh);
        if (_facingFillMesh != null) Object.Destroy(_facingFillMesh);
        if (_shieldMesh != null) Object.Destroy(_shieldMesh);
        if (_overlayCanvas != null) Object.Destroy(_overlayCanvas.gameObject);
        _markerMaterial = null;
        _facingOutlineMesh = null;
        _facingFillMesh = null;
        _shieldMesh = null;
        _overlayCanvas = null;
    }

    private const float PipDomeBaseOffset = 0.24f;
    private const float PipTopDownBaseOffset = 0.36f;
    private const float PipSteepnessMin = 0.5f;
    private const float PipTileHalfWidth = 0.44f;
    private const float PipIdleAlpha = 0.75f;

    public void ProjectCounter(Camera renderingCamera, Health counter, Vector3 modelPosition, float modelHeight, float pulse)
    {
        if (!counter.gameObject.activeSelf) return;
        var counterTransform = (RectTransform)counter.transform;
        if (counter.ShowingPips)
        {
            ProjectPipsAtBase(renderingCamera, counter, counterTransform, modelPosition, pulse);
            return;
        }
        var world = modelPosition + Vector3.up * (modelHeight + _overlayHeight);
        var screen = renderingCamera.WorldToScreenPoint(world);
        if (screen.z <= 0f)
        {
            counterTransform.localScale = Vector3.zero;
            return;
        }
        var steepness = Mathf.Abs(Vector3.Dot((world - renderingCamera.transform.position).normalized, Vector3.down));
        counterTransform.pivot = new Vector2(0.5f, 0.5f * steepness);
        counterTransform.position = new Vector3(screen.x, screen.y, 0f);
        counterTransform.localScale = Vector3.one * Mathf.Clamp(_referenceDistance / screen.z, _minScale, 1f);
        counter.SetPulse(counter.Change != 0 ? pulse : 0f);
        counter.SetAlpha(counter.Change != 0 ? 1f : 0.5f);
    }

    private void ProjectPipsAtBase(Camera renderingCamera, Health counter, RectTransform counterTransform, Vector3 modelPosition, float pulse)
    {
        var boardUp = Vector3.ProjectOnPlane(renderingCamera.transform.up, Vector3.up);
        if (boardUp.sqrMagnitude < 0.0001f) boardUp = Vector3.ProjectOnPlane(renderingCamera.transform.forward, Vector3.up);
        boardUp.Normalize();
        var steepness = Mathf.Abs(Vector3.Dot((modelPosition - renderingCamera.transform.position).normalized, Vector3.down));
        var topDownFactor = Mathf.InverseLerp(PipSteepnessMin, 1f, steepness);
        var baseOffset = Mathf.Lerp(PipDomeBaseOffset, PipTopDownBaseOffset, topDownFactor);
        var world = modelPosition - boardUp * baseOffset;
        var screen = renderingCamera.WorldToScreenPoint(world);
        if (screen.z <= 0f)
        {
            counterTransform.localScale = Vector3.zero;
            return;
        }
        var scale = Mathf.Clamp(_referenceDistance / screen.z, _minScale, 1f);
        var leftScreen = renderingCamera.WorldToScreenPoint(world - renderingCamera.transform.right * PipTileHalfWidth);
        var rightScreen = renderingCamera.WorldToScreenPoint(world + renderingCamera.transform.right * PipTileHalfWidth);
        var tileScreenWidth = Mathf.Abs(rightScreen.x - leftScreen.x);
        var canvasScale = _overlayCanvas != null && _overlayCanvas.scaleFactor > 0f ? _overlayCanvas.scaleFactor : 1f;
        var pipScreenWidth = counter.PipRowWidth * canvasScale;
        if (pipScreenWidth > 0f && tileScreenWidth > 0f)
        {
            scale = Mathf.Min(scale, tileScreenWidth / pipScreenWidth);
        }
        counterTransform.pivot = new Vector2(0.5f, 0.5f);
        counterTransform.position = new Vector3(screen.x, screen.y, 0f);
        counterTransform.localScale = Vector3.one * scale;
        counter.SetPulse(counter.Change != 0 ? pulse : 0f);
        counter.SetAlpha(counter.Change != 0 ? 1f : PipIdleAlpha);
    }

    public static void ApplyCounterVisibility(
        Health counter,
        Entity entity,
        bool previewMode,
        bool shown,
        bool showHealthCounters,
        bool showTriggerCooldowns)
    {
        var hasHealth = entity.TryGetComponent<HealthComponent>(out _);
        var hasCooldown = showTriggerCooldowns && TriggerCooldown(entity).HasValue;
        counter.gameObject.SetActive(
            !previewMode
            && shown
            && hasHealth
            && (showHealthCounters || counter.ForceVisible || counter.Change != 0 || hasCooldown));
    }

    public static int? TriggerCooldown(Entity entity)
    {
        if (entity == null || !entity.TryGetComponent<AbilityComponent>(out var abilities)) return null;
        int? lowest = null;
        for (var i = 0; i < abilities.List.Count; i++)
        {
            var ability = abilities.List[i];
            if (ability.Trigger == null || ability.Locked || ability.Cooldown <= 0) continue;
            var isTrackedTrigger = ability.Trigger.On == GameEvent.Moved
                || ability.Trigger.On == GameEvent.TurnStart
                || ability.Trigger.On == GameEvent.TurnEnd;
            if (!isTrackedTrigger) continue;
            if (!lowest.HasValue || ability.Cooldown < lowest.Value) lowest = ability.Cooldown;
        }
        return lowest;
    }

    public void UpdateMarkers(
        EntityMarkers markers,
        Entity entity,
        Health counter,
        Transform modelTransform,
        Vector3 guide,
        bool previewMode,
        bool shown,
        float dropHeight,
        bool previewMoved)
    {
        var visible = !previewMode && shown && dropHeight <= 0f;
        var hasHealth = entity.TryGetComponent<HealthComponent>(out _);
        if (visible && hasHealth && HasFacing(entity))
        {
            if (markers.FacingMarker == null)
            {
                markers.FacingMarker = CreateMarkerObject("FacingMarker", GetOrCreateFacingOutlineMesh(), out _);
                var fill = CreateMarkerObject("FacingFill", GetOrCreateFacingFillMesh(), out markers.FacingRenderer);
                fill.transform.SetParent(markers.FacingMarker.transform, false);
            }
            _markerBlock ??= new MaterialPropertyBlock();
            var color = counter.OwnerColor;
            color.a = 1f;
            _markerBlock.SetColor("_Color", color);
            markers.FacingRenderer.SetPropertyBlock(_markerBlock);
            markers.FacingMarker.SetActive(true);
        }
        else if (markers.FacingMarker != null)
        {
            markers.FacingMarker.SetActive(false);
        }

        if (visible && TryGetShieldFacing(entity, out var shieldFacing))
        {
            if (markers.ShieldMarker == null)
            {
                markers.ShieldMarker = CreateMarkerObject("ShieldMarker", GetOrCreateShieldMesh(), out _);
            }
            markers.ShieldFacing = shieldFacing;
            markers.ShieldMarker.SetActive(true);
        }
        else
        {
            markers.ShieldFacing = null;
            if (markers.ShieldMarker != null) markers.ShieldMarker.SetActive(false);
        }
        SyncMarkers(markers, entity, modelTransform, guide, previewMoved);
    }

    public void SyncMarkers(EntityMarkers markers, Entity entity, Transform modelTransform, Vector3 guide, bool previewMoved)
    {
        var position = modelTransform.position;
        position.y = guide.y;
        if (markers.FacingMarker != null && markers.FacingMarker.activeSelf)
        {
            markers.FacingMarker.transform.position = position;
            markers.FacingMarker.transform.rotation = _gridManager.IsPreviewing && previewMoved
                ? Quaternion.Euler(0f, modelTransform.eulerAngles.y, 0f)
                : EntityRenderer.RotationOf(entity.Facing);
        }
        if (markers.ShieldMarker != null && markers.ShieldMarker.activeSelf && markers.ShieldFacing is { } shieldFacing)
        {
            markers.ShieldMarker.transform.position = position;
            markers.ShieldMarker.transform.rotation = EntityRenderer.RotationOf(shieldFacing);
        }
    }

    public static void HideMarkers(EntityMarkers markers)
    {
        if (markers.FacingMarker != null) markers.FacingMarker.SetActive(false);
        if (markers.ShieldMarker != null) markers.ShieldMarker.SetActive(false);
    }

    public static void DestroyMarkers(EntityMarkers markers)
    {
        if (markers.FacingMarker != null) Object.Destroy(markers.FacingMarker);
        if (markers.ShieldMarker != null) Object.Destroy(markers.ShieldMarker);
        markers.FacingMarker = null;
        markers.FacingRenderer = null;
        markers.ShieldMarker = null;
        markers.ShieldFacing = null;
    }

    private static Canvas CreateOverlayCanvas(int sortingOrder)
    {
        var canvas = new GameObject("EntityOverlayCanvas").AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = Mathf.Min(sortingOrder, -2);
        var scaler = canvas.gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0f;
        return canvas;
    }

    private static bool TryGetShieldFacing(Entity entity, out GridDirectionFacing facing)
    {
        facing = default;
        if (!entity.TryGetComponent<StatusComponent>(out var statusComponent)) return false;
        var statuses = statusComponent.Statuses;
        for (var i = 0; i < statuses.Count; i++)
        {
            if (statuses[i].Config.Param != StatusParam.Direction) continue;
            switch ((GridDirection)statuses[i].Param)
            {
                case GridDirection.North:
                    facing = GridDirectionFacing.North;
                    return true;
                case GridDirection.East:
                    facing = GridDirectionFacing.East;
                    return true;
                case GridDirection.South:
                    facing = GridDirectionFacing.South;
                    return true;
                case GridDirection.West:
                    facing = GridDirectionFacing.West;
                    return true;
            }
        }
        return false;
    }

    private GameObject CreateMarkerObject(string markerName, Mesh mesh, out MeshRenderer renderer)
    {
        var obj = new GameObject(markerName);
        obj.transform.SetParent(_markerParent, false);
        var filter = obj.AddComponent<MeshFilter>();
        filter.sharedMesh = mesh;
        renderer = obj.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = GetOrCreateMarkerMaterial();
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        return obj;
    }

    private Material GetOrCreateMarkerMaterial()
    {
        if (_markerMaterial != null) return _markerMaterial;
        var shader = Shader.Find("Grid3D/Sprite Overlay") ?? Shader.Find("Sprites/Default");
        _markerMaterial = new Material(shader);
        _markerMaterial.color = Color.white;
        _markerMaterial.renderQueue = 4005;
        return _markerMaterial;
    }

    private static bool HasFacing(Entity entity)
    {
        return !IdRegistry<EntityConfig>.TryGet(entity.Id, out var config) || config.HasFacing;
    }

    private Mesh GetOrCreateFacingOutlineMesh()
    {
        if (_facingOutlineMesh != null) return _facingOutlineMesh;
        var mesh = new Mesh();
        mesh.name = "UnitFacingOutline";
        mesh.vertices = new[]
        {
            new Vector3(0f, 0.054f, 0.50f),
            new Vector3(-0.169f, 0.054f, 0.319f),
            new Vector3(0.169f, 0.054f, 0.319f)
        };
        mesh.triangles = new[] { 0, 2, 1 };
        Color outline = _gridRenderer.Palette.FacingOutline;
        mesh.colors = new[] { outline, outline, outline };
        mesh.RecalculateBounds();
        _facingOutlineMesh = mesh;
        return _facingOutlineMesh;
    }

    private Mesh GetOrCreateFacingFillMesh()
    {
        if (_facingFillMesh != null) return _facingFillMesh;
        var mesh = new Mesh();
        mesh.name = "UnitFacingFill";
        mesh.vertices = new[]
        {
            new Vector3(0f, 0.056f, 0.476f),
            new Vector3(-0.131f, 0.056f, 0.335f),
            new Vector3(0.131f, 0.056f, 0.335f)
        };
        mesh.triangles = new[] { 0, 2, 1 };
        mesh.colors = new[] { Color.white, Color.white, Color.white };
        mesh.RecalculateBounds();
        _facingFillMesh = mesh;
        return _facingFillMesh;
    }

    private Mesh GetOrCreateShieldMesh()
    {
        if (_shieldMesh != null) return _shieldMesh;
        var mesh = new Mesh();
        mesh.name = "DirectionalShieldMarker";
        mesh.vertices = new[]
        {
            new Vector3(-0.34f, 0.052f, 0.40f),
            new Vector3(-0.34f, 0.052f, 0.48f),
            new Vector3(0.34f, 0.052f, 0.48f),
            new Vector3(0.34f, 0.052f, 0.40f)
        };
        mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
        var shieldColor = _gridRenderer.Palette.ShieldBar;
        mesh.colors = new[] { shieldColor, shieldColor, shieldColor, shieldColor };
        mesh.RecalculateBounds();
        _shieldMesh = mesh;
        return _shieldMesh;
    }
}
