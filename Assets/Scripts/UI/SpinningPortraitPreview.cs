using UnityEngine;

public class SpinningPortraitPreview : MonoBehaviour
{
    private const int TextureSize = 256;
    private const float SpinSpeed = 48f;
    private const float Padding = 1.12f;
    private static readonly Vector3 StageOrigin = new Vector3(0f, 10000f, 0f);

    private static SpinningPortraitPreview _instance;

    private RenderTexture _renderTexture;
    private Camera _camera;
    private Transform _pivot;
    private GameObject _model;
    private string _unitId;
    private object _owner;
    private float _yaw;

    public static Texture Bind(string unitId, object owner)
    {
        if (string.IsNullOrEmpty(unitId) || owner == null) return null;
        if (!IdRegistry<EntityAssets>.TryGet(unitId, out var assets) || assets.Model3D == null) return null;

        var inst = EnsureInstance();
        inst.BindInternal(unitId, assets.Model3D, owner);
        return inst._renderTexture;
    }

    public static void Release(object owner)
    {
        if (_instance == null || owner == null) return;
        if (!ReferenceEquals(_instance._owner, owner)) return;
        _instance._owner = null;
        if (_instance._model != null)
        {
            _instance._model.SetActive(false);
        }
    }

    private static SpinningPortraitPreview EnsureInstance()
    {
        if (_instance != null) return _instance;
        var host = new GameObject("SpinningPortraitStage");
        host.transform.position = StageOrigin;
        _instance = host.AddComponent<SpinningPortraitPreview>();
        _instance.Initialize();
        return _instance;
    }

    private void Initialize()
    {
        _renderTexture = new RenderTexture(TextureSize, TextureSize, 24, RenderTextureFormat.ARGB32)
        {
            name = "SpinningPortraitRT",
            filterMode = FilterMode.Bilinear,
            antiAliasing = 2
        };
        _renderTexture.Create();

        var pivotObj = new GameObject("Pivot");
        _pivot = pivotObj.transform;
        _pivot.SetParent(transform, false);
        _pivot.localPosition = Vector3.zero;

        var camObj = new GameObject("PortraitCamera");
        camObj.transform.SetParent(transform, false);
        _camera = camObj.AddComponent<Camera>();
        _camera.clearFlags = CameraClearFlags.SolidColor;
        _camera.backgroundColor = new Color(0f, 0f, 0f, 0f);
        _camera.orthographic = true;
        _camera.targetTexture = _renderTexture;
        _camera.enabled = false;

        var lightObj = new GameObject("PortraitKeyLight");
        lightObj.transform.SetParent(camObj.transform, false);
        lightObj.transform.localPosition = new Vector3(1.5f, 2.2f, 0.5f);
        var light = lightObj.AddComponent<Light>();
        light.type = LightType.Point;
        light.range = 40f;
        light.intensity = 12f;
        light.color = Color.white;
        light.shadows = LightShadows.None;

        var fillObj = new GameObject("PortraitFillLight");
        fillObj.transform.SetParent(camObj.transform, false);
        fillObj.transform.localPosition = new Vector3(-1.8f, 0.6f, 0.8f);
        var fill = fillObj.AddComponent<Light>();
        fill.type = LightType.Point;
        fill.range = 40f;
        fill.intensity = 5f;
        fill.color = new Color(0.85f, 0.9f, 1f, 1f);
        fill.shadows = LightShadows.None;
    }

    private void BindInternal(string unitId, GameObject prefab, object owner)
    {
        var changedUnit = _unitId != unitId || _model == null;
        _owner = owner;

        if (changedUnit)
        {
            if (_model != null)
            {
                Destroy(_model);
                _model = null;
            }
            _unitId = unitId;
            _yaw = 0f;
            _pivot.localRotation = Quaternion.identity;

            _model = Instantiate(prefab, _pivot);
            _model.transform.localPosition = Vector3.zero;
            _model.transform.localRotation = Quaternion.identity;

            foreach (var col in _model.GetComponentsInChildren<Collider>(true))
            {
                col.enabled = false;
            }
            foreach (var skinned in _model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                skinned.updateWhenOffscreen = true;
            }

            FrameModel();
        }
        else if (_model != null && !_model.activeSelf)
        {
            _model.SetActive(true);
        }

        if (_camera != null)
        {
            _camera.Render();
        }
    }

    private void FrameModel()
    {
        if (_model == null || _camera == null) return;
        var renderers = _model.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return;

        var bounds = renderers[0].bounds;
        for (var i = 1; i < renderers.Length; i++)
        {
            bounds.Encapsulate(renderers[i].bounds);
        }

        var centerOffset = bounds.center - _pivot.position;
        _model.transform.position -= centerOffset;

        var horizontalRadius = Mathf.Max(bounds.extents.x, bounds.extents.z);
        var orthoSize = Mathf.Max(bounds.extents.y, horizontalRadius) * Padding;
        var dist = bounds.extents.magnitude * 2f + 2f;

        _camera.orthographicSize = Mathf.Max(0.25f, orthoSize);
        _camera.nearClipPlane = 0.05f;
        _camera.farClipPlane = dist * 3f + 10f;
        _camera.transform.localPosition = new Vector3(0f, 0f, dist);
        _camera.transform.LookAt(_pivot.position);
    }

    private void Update()
    {
        if (_owner == null || _model == null || !_model.activeSelf || _camera == null) return;
        _yaw = (_yaw + SpinSpeed * Time.unscaledDeltaTime) % 360f;
        _pivot.localRotation = Quaternion.Euler(0f, _yaw, 0f);
        _camera.Render();
    }

    private void OnDestroy()
    {
        if (_instance == this) _instance = null;
        if (_camera != null) _camera.targetTexture = null;
        if (_renderTexture != null)
        {
            _renderTexture.Release();
            Destroy(_renderTexture);
            _renderTexture = null;
        }
    }
}
