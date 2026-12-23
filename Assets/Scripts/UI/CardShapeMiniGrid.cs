using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CardShapeMiniGrid : LoggableBehaviour
{
    private static readonly Color32 FallbackEmpty = new Color32(36, 41, 50, 255);
    private static readonly Color32 FallbackCaster = new Color32(255, 192, 64, 255);
    private static readonly Color32 FallbackMove = new Color32(232, 238, 248, 230);
    private static readonly Color32 FallbackTarget = new Color32(140, 198, 255, 150);
    private static readonly Color32 FallbackArea = new Color32(255, 124, 92, 255);
    private static readonly Color32 FallbackSpread = new Color32(118, 212, 255, 160);

    private static readonly Vector2[] DirectionVectors =
    {
        new Vector2(0f, 1f),
        new Vector2(0.70710678f, 0.70710678f),
        new Vector2(1f, 0f),
        new Vector2(0.70710678f, -0.70710678f),
        new Vector2(0f, -1f),
        new Vector2(-0.70710678f, -0.70710678f),
        new Vector2(-1f, 0f),
        new Vector2(-0.70710678f, 0.70710678f)
    };

    private static Sprite _dotSprite;

    public float TotalWidth { get; private set; }
    public float TotalHeight { get; private set; }

    public static CardShapeMiniGrid Create(Transform parent, IReadOnlyList<GlyphShape> shapes, TMP_FontAsset font, float maxHeight = 0f, float fixedCellSize = 0f)
    {
        var p = CardPalette.Resolve();
        var rootObj = new GameObject("MiniGridRow", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
        var rootRect = (RectTransform)rootObj.transform;
        rootRect.SetParent(parent, false);
        rootRect.anchorMin = new Vector2(0.5f, 0.5f);
        rootRect.anchorMax = new Vector2(0.5f, 0.5f);
        rootRect.pivot = new Vector2(0.5f, 0.5f);

        var row = rootObj.GetComponent<HorizontalLayoutGroup>();
        row.spacing = p.MiniGridDualSpacing;
        row.childAlignment = TextAnchor.MiddleRight;
        row.childControlWidth = true;
        row.childControlHeight = true;
        row.childForceExpandWidth = false;
        row.childForceExpandHeight = false;

        var mini = rootObj.AddComponent<CardShapeMiniGrid>();
        mini.Build(shapes, font, maxHeight, fixedCellSize);
        var rootElem = rootObj.GetComponent<LayoutElement>();
        rootElem.minWidth = mini.TotalWidth;
        rootElem.preferredWidth = mini.TotalWidth;
        rootElem.minHeight = mini.TotalHeight;
        rootElem.preferredHeight = mini.TotalHeight;
        rootElem.flexibleWidth = 0f;
        rootElem.flexibleHeight = 0f;
        return mini;
    }

    public static float MaxCellSize(float scale, CardPalette p)
    {
        var gap = UIPixelSnap.Snap(p.MiniGridCellGap, scale, 1f);
        var available = Mathf.Max(1f, p.MiniGridMaxSize - 2f * gap);
        var cell = available / 3f;
        if (p.MiniGridMaxCellSize > 0f) cell = Mathf.Min(cell, p.MiniGridMaxCellSize);
        return UIPixelSnap.SnapFloor(cell, scale, 1f);
    }

    public static float MaxCellSizeForHeight(IReadOnlyList<GlyphShape> shapes, float maxGridHeight, float scale, CardPalette p)
    {
        if (shapes == null || shapes.Count == 0) return 0f;
        var panelCount = Mathf.Min(shapes.Count, 2);
        var gap = UIPixelSnap.Snap(p.MiniGridCellGap, scale, 1f);
        var maxCell = p.MiniGridMaxCellSize > 0f ? p.MiniGridMaxCellSize : float.MaxValue;
        for (var i = 0; i < panelCount; i++)
        {
            var rows = Mathf.Max(1, shapes[i].Rows);
            var available = Mathf.Max(1f, maxGridHeight - Mathf.Max(0, rows - 1) * gap);
            maxCell = Mathf.Min(maxCell, available / rows);
        }
        return UIPixelSnap.SnapFloor(maxCell, scale, 1f);
    }

    public static float MeasureTotalWidth(IReadOnlyList<GlyphShape> shapes, float cellSize, float scale, CardPalette p)
    {
        if (shapes == null || shapes.Count == 0 || cellSize <= 0f) return 0f;
        var panelCount = Mathf.Min(shapes.Count, 2);
        var gap = UIPixelSnap.Snap(p.MiniGridCellGap, scale, 1f);
        var total = 0f;
        for (var i = 0; i < panelCount; i++)
        {
            if (i > 0)
            {
                total += p.MiniGridDualSpacing + p.MiniGridArrowWidth + p.MiniGridDualSpacing;
            }
            var cols = Mathf.Max(1, shapes[i].Columns);
            total += cols * cellSize + Mathf.Max(0, cols - 1) * gap;
        }
        return total;
    }

    public static float MeasureGridHeight(int rows, float cellSize, float scale, CardPalette p)
    {
        if (rows <= 0 || cellSize <= 0f) return 0f;
        var gap = UIPixelSnap.Snap(p.MiniGridCellGap, scale, 1f);
        return rows * cellSize + Mathf.Max(0, rows - 1) * gap;
    }

    public static float MeasureTotalHeight(IReadOnlyList<GlyphShape> shapes, float cellSize, float scale, CardPalette p)
    {
        if (shapes == null || shapes.Count == 0 || cellSize <= 0f) return 0f;
        var panelCount = Mathf.Min(shapes.Count, 2);
        var gap = UIPixelSnap.Snap(p.MiniGridCellGap, scale, 1f);
        var maxHeight = 0f;
        for (var i = 0; i < panelCount; i++)
        {
            if (i > 0)
            {
                maxHeight = Mathf.Max(maxHeight, p.MiniGridArrowHeight);
            }
            var rows = Mathf.Max(1, shapes[i].Rows);
            var h = rows * cellSize + Mathf.Max(0, rows - 1) * gap;
            maxHeight = Mathf.Max(maxHeight, h);
        }
        return maxHeight;
    }

    private void Build(IReadOnlyList<GlyphShape> shapes, TMP_FontAsset font, float maxHeight, float fixedCellSize)
    {
        TotalWidth = 0f;
        TotalHeight = 0f;
        if (shapes == null || shapes.Count == 0) return;

        var p = CardPalette.Resolve();
        var panelCount = Mathf.Min(shapes.Count, 2);
        var maxGridHeight = maxHeight > 0f ? maxHeight : p.TabRowHeight + p.BodyRowHeight;
        var scale = UIPixelSnap.ScaleOf(this);
        var gap = UIPixelSnap.Snap(p.MiniGridCellGap, scale, 1f);
        var cellSize = fixedCellSize > 0f
            ? UIPixelSnap.SnapFloor(fixedCellSize, scale, 1f)
            : MaxCellSizeForHeight(shapes, maxGridHeight, scale, p);

        for (var i = 0; i < panelCount; i++)
        {
            if (i > 0)
            {
                AddArrow(transform, font, p);
                TotalWidth += p.MiniGridDualSpacing + p.MiniGridArrowWidth + p.MiniGridDualSpacing;
                TotalHeight = Mathf.Max(TotalHeight, p.MiniGridArrowHeight);
            }
            var size = BuildSingleGrid(transform, shapes[i], cellSize, gap, p);
            TotalWidth += size.x;
            TotalHeight = Mathf.Max(TotalHeight, size.y);
        }
    }

    private Vector2 BuildSingleGrid(Transform parent, GlyphShape shape, float cellSize, float gap, CardPalette p)
    {
        var gridObj = new GameObject(
            "Grid",
            typeof(RectTransform),
            typeof(GridLayoutGroup),
            typeof(LayoutElement));
        var gridRect = (RectTransform)gridObj.transform;
        gridRect.SetParent(parent, false);

        var grid = gridObj.GetComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(cellSize, cellSize);
        grid.spacing = new Vector2(gap, gap);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = shape.Columns;
        grid.childAlignment = TextAnchor.MiddleCenter;

        for (var i = 0; i < shape.Cells.Length; i++)
        {
            var kind = shape.Cells[i];
            var baseColor = ColorOf(kind, p);
            var cellObj = new GameObject("Cell", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            cellObj.transform.SetParent(gridRect, false);
            var cellImg = cellObj.GetComponent<Image>();
            cellImg.color = baseColor;
            cellImg.raycastTarget = false;

            var directionMask = shape.DirectionMasks != null && i < shape.DirectionMasks.Length ? shape.DirectionMasks[i] : 0;
            AddCellOverlay(cellObj.transform, kind, directionMask, cellSize, p);
        }

        var width = shape.Columns * cellSize + Mathf.Max(0, shape.Columns - 1) * gap;
        var height = shape.Rows * cellSize + Mathf.Max(0, shape.Rows - 1) * gap;
        gridRect.sizeDelta = new Vector2(width, height);

        var layout = gridObj.GetComponent<LayoutElement>();
        layout.minWidth = width;
        layout.preferredWidth = width;
        layout.minHeight = height;
        layout.preferredHeight = height;

        return new Vector2(width, height);
    }

    private static void AddArrow(Transform parent, TMP_FontAsset font, CardPalette p)
    {
        var arrowObj = new GameObject("Arrow", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI), typeof(LayoutElement));
        arrowObj.transform.SetParent(parent, false);
        var text = arrowObj.GetComponent<TextMeshProUGUI>();
        if (font != null) text.font = font;
        text.text = "→";
        text.fontSize = p.BodyFontSize;
        text.color = p.MiniGridArrowColor;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;

        var layout = arrowObj.GetComponent<LayoutElement>();
        layout.minWidth = p.MiniGridArrowWidth;
        layout.preferredWidth = p.MiniGridArrowWidth;
        layout.preferredHeight = p.MiniGridArrowHeight;
    }

    private static void AddCellOverlay(Transform parent, ShapeCellKind kind, int directionMask, float cellSize, CardPalette p)
    {
        if (kind == ShapeCellKind.ProjectileExtend || kind == ShapeCellKind.WaveExtend || kind == ShapeCellKind.MoveExtend)
        {
            AddArrowOverlay(parent, directionMask, cellSize, p);
            return;
        }

        if (kind == ShapeCellKind.Wave)
        {
            AddWaveLineOverlay(parent, directionMask, cellSize, p);
            return;
        }

        if (kind == ShapeCellKind.Projectile || kind == ShapeCellKind.ProjectileEnd)
        {
            AddProjectileDotOverlay(parent, cellSize, p);
        }
    }

    private static void AddArrowOverlay(Transform parent, int directionMask, float cellSize, CardPalette p)
    {
        if (directionMask == 0) return;

        var sprite = DirectionArrowSprites.Get(directionMask);
        if (sprite == null) return;

        var overlayObj = new GameObject("ArrowOverlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var overlayRect = (RectTransform)overlayObj.transform;
        overlayRect.SetParent(parent, false);
        overlayRect.anchorMin = new Vector2(0.5f, 0.5f);
        overlayRect.anchorMax = new Vector2(0.5f, 0.5f);
        overlayRect.pivot = new Vector2(0.5f, 0.5f);
        var scale = DirectionArrowSprites.IsMultiDirection(directionMask)
            ? p.MiniGridMultiArrowScale
            : p.MiniGridSingleArrowScale;
        overlayRect.sizeDelta = new Vector2(cellSize * scale, cellSize * scale);

        var overlayImg = overlayObj.GetComponent<Image>();
        overlayImg.sprite = sprite;
        overlayImg.color = p.MiniGridMarkColor;
        overlayImg.raycastTarget = false;
    }

    private static void AddWaveLineOverlay(Transform parent, int directionMask, float cellSize, CardPalette p)
    {
        var dir = DominantDirection(directionMask);
        var thickness = Mathf.Max(1.5f, cellSize * p.MiniGridWaveLineThicknessRatio);
        var inset = cellSize * p.MiniGridWaveLineInsetRatio;

        var lineObj = new GameObject("WaveLineOverlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var lineRect = (RectTransform)lineObj.transform;
        lineRect.SetParent(parent, false);

        if (Mathf.Abs(dir.y) >= Mathf.Abs(dir.x))
        {
            var isTop = dir.y >= 0f;
            var anchorY = isTop ? 1f : 0f;
            lineRect.anchorMin = new Vector2(0f, anchorY);
            lineRect.anchorMax = new Vector2(1f, anchorY);
            lineRect.pivot = new Vector2(0.5f, anchorY);
            lineRect.offsetMin = new Vector2(inset, 0f);
            lineRect.offsetMax = new Vector2(-inset, 0f);
            lineRect.anchoredPosition = new Vector2(0f, isTop ? -inset : inset);
            lineRect.sizeDelta = new Vector2(-inset * 2f, thickness);
        }
        else
        {
            var isRight = dir.x >= 0f;
            var anchorX = isRight ? 1f : 0f;
            lineRect.anchorMin = new Vector2(anchorX, 0f);
            lineRect.anchorMax = new Vector2(anchorX, 1f);
            lineRect.pivot = new Vector2(anchorX, 0.5f);
            lineRect.offsetMin = new Vector2(0f, inset);
            lineRect.offsetMax = new Vector2(0f, -inset);
            lineRect.anchoredPosition = new Vector2(isRight ? -inset : inset, 0f);
            lineRect.sizeDelta = new Vector2(thickness, -inset * 2f);
        }

        var lineImg = lineObj.GetComponent<Image>();
        lineImg.color = p.MiniGridMarkColor;
        lineImg.raycastTarget = false;
    }

    private static void AddProjectileDotOverlay(Transform parent, float cellSize, CardPalette p)
    {
        var dotSize = Mathf.Max(2f, cellSize * p.MiniGridProjectileDotScale);
        var dotObj = new GameObject("ProjectileDotOverlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var dotRect = (RectTransform)dotObj.transform;
        dotRect.SetParent(parent, false);
        dotRect.anchorMin = new Vector2(0.5f, 0.5f);
        dotRect.anchorMax = new Vector2(0.5f, 0.5f);
        dotRect.pivot = new Vector2(0.5f, 0.5f);
        dotRect.anchoredPosition = Vector2.zero;
        dotRect.sizeDelta = new Vector2(dotSize, dotSize);

        var dotImg = dotObj.GetComponent<Image>();
        dotImg.sprite = GetDotSprite();
        dotImg.color = p.MiniGridMarkColor;
        dotImg.raycastTarget = false;
    }

    private static Vector2 DominantDirection(int directionMask)
    {
        var mask = directionMask & 0xFF;
        if (mask == 0) return Vector2.up;
        var sum = Vector2.zero;
        for (var i = 0; i < 8; i++)
        {
            if ((mask & (1 << i)) == 0) continue;
            sum += DirectionVectors[i];
        }
        if (sum.sqrMagnitude < 0.0001f) return Vector2.up;
        return sum.normalized;
    }

    private static Sprite GetDotSprite()
    {
        if (_dotSprite != null) return _dotSprite;
        const int size = 32;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            name = "MiniGridDot",
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        var pixels = new Color32[size * size];
        var aa = 2f / size;
        for (var py = 0; py < size; py++)
        {
            var ny = (py + 0.5f) / size * 2f - 1f;
            var rowOffset = py * size;
            for (var px = 0; px < size; px++)
            {
                var nx = (px + 0.5f) / size * 2f - 1f;
                var dist = Mathf.Sqrt(nx * nx + ny * ny) - 0.88f;
                var alpha = Mathf.Clamp01(0.5f - dist / aa);
                pixels[rowOffset + px] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
            }
        }
        tex.SetPixels32(pixels);
        tex.Apply(false, true);
        _dotSprite = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
        return _dotSprite;
    }

    private static Color ColorOf(ShapeCellKind kind, CardPalette p)
    {
        if (kind == ShapeCellKind.Origin) return p.MiniGridSpellCenterColor;
        var palette = UIPalette.Active;
        if (palette == null) return FallbackColorOf(kind, p);
        switch (kind)
        {
            case ShapeCellKind.Caster: return palette.GlyphCaster;
            case ShapeCellKind.Move: return palette.GlyphMove;
            case ShapeCellKind.MoveExtend: return new Color(1f, 1f, 1f, 112f / 255f);
            case ShapeCellKind.Target: return palette.GlyphTarget;
            case ShapeCellKind.Area:
            case ShapeCellKind.Wave:
            case ShapeCellKind.WaveExtend:
            case ShapeCellKind.Projectile:
            case ShapeCellKind.ProjectileEnd:
            case ShapeCellKind.ProjectileExtend: return palette.GlyphArea;
            case ShapeCellKind.Spread: return palette.GlyphSpread;
            default: return palette.GlyphEmpty;
        }
    }

    private static Color FallbackColorOf(ShapeCellKind kind, CardPalette p)
    {
        if (kind == ShapeCellKind.Origin) return p.MiniGridSpellCenterColor;
        switch (kind)
        {
            case ShapeCellKind.Caster: return FallbackCaster;
            case ShapeCellKind.Move: return FallbackMove;
            case ShapeCellKind.MoveExtend: return new Color(1f, 1f, 1f, 112f / 255f);
            case ShapeCellKind.Target: return FallbackTarget;
            case ShapeCellKind.Area:
            case ShapeCellKind.Wave:
            case ShapeCellKind.WaveExtend:
            case ShapeCellKind.Projectile:
            case ShapeCellKind.ProjectileEnd:
            case ShapeCellKind.ProjectileExtend: return FallbackArea;
            case ShapeCellKind.Spread: return FallbackSpread;
            default: return FallbackEmpty;
        }
    }
}
