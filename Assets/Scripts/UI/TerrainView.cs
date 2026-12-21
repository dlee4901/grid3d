using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

public class TerrainView : StateView
{
    [SerializeField] private RectTransform _swatchSlot;
    [SerializeField] private SquarePortrait _swatchPrefab;
    [SerializeField] private PortraitElements _swatchElements = PortraitElements.Counter;
    [SerializeField] private TooltipStack _tooltips;
    [SerializeField] private int _snapshotResolution = 256;
    [SerializeField] private Vector3 _studioPosition = new(0f, -1000f, 0f);

    private readonly Dictionary<TerrainType, Texture2D> _snapshots = new();
    private SquarePortrait _swatch;
    private RawImage _swatchTexture;
    private GridPosition? _tooltipCell;
    private bool _inCardPreviewStack;

    private GridPosition? ShownCell =>
        _gridManager.Player.CurrentSelection?.Position
        ?? (_gridManager.Player.State as SummonPreviewState)?.Target;

    protected override void OnGameStarted()
    {
        _swatch = Instantiate(_swatchPrefab, _swatchSlot);
        var swatchRect = (RectTransform)_swatch.transform;
        swatchRect.anchorMin = Vector2.zero;
        swatchRect.anchorMax = Vector2.one;
        swatchRect.offsetMin = Vector2.zero;
        swatchRect.offsetMax = Vector2.zero;
        _swatch.Configure(_swatchElements);
        _swatchTexture = new GameObject("Texture", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
        var textureRect = _swatchTexture.rectTransform;
        textureRect.SetParent(_swatch.Image.rectTransform, false);
        textureRect.anchorMin = Vector2.zero;
        textureRect.anchorMax = Vector2.one;
        textureRect.offsetMin = Vector2.zero;
        textureRect.offsetMax = Vector2.zero;
        _swatchTexture.raycastTarget = false;
        _swatch.Button.OnClickCompleted += ToggleTooltip;
        _gridManager.Player.SelectionChanged += OnSelectionChanged;
        _gridManager.Player.TargetingChanged += RenderShown;
        base.OnGameStarted();
    }

    public void AttachToCardPreviewHost(RectTransform host, float size)
    {
        if (host == null || _swatchSlot == null) return;
        _swatchSlot.SetParent(host, false);
        _swatchSlot.anchorMin = new Vector2(0f, 1f);
        _swatchSlot.anchorMax = new Vector2(0f, 1f);
        _swatchSlot.pivot = new Vector2(0f, 1f);
        _swatchSlot.anchoredPosition = Vector2.zero;
        _swatchSlot.sizeDelta = new Vector2(size, size);
        var elem = _swatchSlot.GetComponent<LayoutElement>();
        if (elem == null) elem = _swatchSlot.gameObject.AddComponent<LayoutElement>();
        elem.minWidth = size;
        elem.preferredWidth = size;
        elem.minHeight = size;
        elem.preferredHeight = size;
        _inCardPreviewStack = true;
        RenderShown();
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        foreach (var snapshot in _snapshots.Values) Destroy(snapshot);
        if (_gridManager == null) return;
        if (_gridManager.Player != null)
        {
            _gridManager.Player.SelectionChanged -= OnSelectionChanged;
            _gridManager.Player.TargetingChanged -= RenderShown;
        }
    }

    private void OnSelectionChanged(GridSource? source) => RenderShown();

    protected override void Render(GridState shown)
    {
        if (_swatch == null) return;
        var cell = shown != null && shown.IsMulliganPhase ? null : ShownCell;
        if (!Equals(cell, _tooltipCell)) CloseTooltip();
        var visible = cell.HasValue;
        if (_inCardPreviewStack && _swatchSlot != null) _swatchSlot.gameObject.SetActive(visible);
        _swatch.gameObject.SetActive(visible);
        if (!visible) return;

        shown.TryGetTerrain(cell.Value, out var terrain);
        _swatchTexture.texture = SnapshotFor(terrain);
        _swatch.Init(null);
        _swatch.SetImageColor(Color.black);
        _swatch.SetCount(null);
    }

    private void ToggleTooltip()
    {
        var rect = (RectTransform)_swatch.transform;
        if (_tooltips.IsOpenFor(this, rect) || ShownCell is not { } cell)
        {
            CloseTooltip();
            return;
        }
        _gridManager.Player.DeselectAbility();
        var shown = _gridManager.DisplayedState;
        shown.TryGetTerrain(cell, out var terrain);
        var panelRect = _inCardPreviewStack ? rect : (_swatchSlot != null && _swatchSlot.parent is RectTransform parent ? parent : rect);
        var panelCorners = new Vector3[4];
        panelRect.GetWorldCorners(panelCorners);
        var swatchCorners = new Vector3[4];
        rect.GetWorldCorners(swatchCorners);
        var anchor = Rect.MinMaxRect(panelCorners[0].x, swatchCorners[0].y, panelCorners[2].x, swatchCorners[2].y);
        _tooltips.OpenRoot(this, TooltipText.ForTerrain(terrain, shown), rect, anchor, _inCardPreviewStack ? TooltipSide.Right : TooltipSide.RightBottom);
        _tooltipCell = cell;
    }

    private void CloseTooltip()
    {
        _tooltips.Close(this);
        _tooltipCell = null;
    }

    private Texture2D SnapshotFor(TerrainType terrain)
    {
        if (_snapshots.TryGetValue(terrain, out var cached)) return cached;
        var snapshot = new Texture2D(_snapshotResolution, _snapshotResolution, TextureFormat.RGBA32, false);
        _snapshots[terrain] = snapshot;
        StartCoroutine(RenderSnapshot(snapshot, terrain));
        return snapshot;
    }

    private IEnumerator RenderSnapshot(Texture2D snapshot, TerrainType terrain)
    {
        PositionCube cube = null;
        var top = _studioPosition + Vector3.up * 0.5f;
        if (terrain != TerrainType.Chasm)
        {
            cube = Instantiate(_gridManager.Renderer.PositionCubePrefab, _studioPosition, Quaternion.identity);
            cube.SetTerrain(terrain);
            top = _studioPosition + Vector3.up * (cube.transform.localScale.y * 0.5f);
        }
        var target = new RenderTexture(_snapshotResolution, _snapshotResolution, 24);

        var camera = new GameObject("TerrainSnapshotCamera").AddComponent<Camera>();
        camera.orthographic = true;
        camera.orthographicSize = 0.5f;
        camera.nearClipPlane = 0.1f;
        camera.farClipPlane = 4f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Color.black;
        camera.transform.SetPositionAndRotation(top + Vector3.up * 2f, Quaternion.Euler(90f, 0f, 0f));
        camera.GetUniversalAdditionalCameraData().renderShadows = false;
        camera.targetTexture = target;
        camera.aspect = 1f;

        yield return null;

        var previous = RenderTexture.active;
        RenderTexture.active = target;
        snapshot.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
        snapshot.Apply();
        RenderTexture.active = previous;

        camera.targetTexture = null;
        Destroy(camera.gameObject);
        if (cube != null) Destroy(cube.gameObject);
        target.Release();
        Destroy(target);
    }
}
