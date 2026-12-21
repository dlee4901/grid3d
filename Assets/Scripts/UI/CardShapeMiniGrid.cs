using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CardShapeMiniGrid : LoggableBehaviour
{
    private static readonly Color32 FrameBackground = new Color32(20, 23, 29, 255);
    private static readonly Color32 FrameBorder = new Color32(49, 55, 67, 255);
    private static readonly Color32 ArrowTint = new Color32(150, 160, 178, 255);
    private static readonly Color32 FallbackEmpty = new Color32(36, 41, 50, 255);
    private static readonly Color32 FallbackCaster = new Color32(255, 192, 64, 255);
    private static readonly Color32 FallbackMove = new Color32(232, 238, 248, 230);
    private static readonly Color32 FallbackTarget = new Color32(140, 198, 255, 150);
    private static readonly Color32 FallbackArea = new Color32(255, 124, 92, 255);
    private static readonly Color32 FallbackProjectile = new Color32(255, 134, 96, 170);
    private static readonly Color32 FallbackSpread = new Color32(118, 212, 255, 160);

    public static CardShapeMiniGrid Create(Transform parent, IReadOnlyList<GlyphShape> shapes, TMP_FontAsset font)
    {
        var rootObj = new GameObject("MiniGridRow", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter));
        var rootRect = (RectTransform)rootObj.transform;
        rootRect.SetParent(parent, false);
        rootRect.anchorMin = new Vector2(0.5f, 0.5f);
        rootRect.anchorMax = new Vector2(0.5f, 0.5f);
        rootRect.pivot = new Vector2(0.5f, 0.5f);

        var row = rootObj.GetComponent<HorizontalLayoutGroup>();
        row.spacing = 4f;
        row.childAlignment = TextAnchor.MiddleRight;
        row.childControlWidth = true;
        row.childControlHeight = true;
        row.childForceExpandWidth = false;
        row.childForceExpandHeight = false;

        var fitter = rootObj.GetComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var mini = rootObj.AddComponent<CardShapeMiniGrid>();
        mini.Build(shapes, font);
        return mini;
    }

    private void Build(IReadOnlyList<GlyphShape> shapes, TMP_FontAsset font)
    {
        if (shapes == null || shapes.Count == 0) return;

        var panelCount = Mathf.Min(shapes.Count, 2);
        var compactDual = panelCount > 1;
        for (var i = 0; i < panelCount; i++)
        {
            if (i > 0) AddArrow(transform, font);
            BuildSingleGrid(transform, shapes[i], compactDual);
        }
    }

    private void BuildSingleGrid(Transform parent, GlyphShape shape, bool compactDual)
    {
        var maxDim = Mathf.Max(shape.Columns, shape.Rows);
        var cellSize = CellSizeFor(maxDim, compactDual);
        var gap = maxDim >= 7 ? 1f : 1.5f;
        var pad = 3;

        var frameObj = new GameObject("GridFrame", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(UnityEngine.UI.Outline), typeof(LayoutElement));
        var frameRect = (RectTransform)frameObj.transform;
        frameRect.SetParent(parent, false);

        var frameImg = frameObj.GetComponent<Image>();
        frameImg.color = FrameBackground;
        frameImg.raycastTarget = false;

        var outline = frameObj.GetComponent<UnityEngine.UI.Outline>();
        outline.effectColor = FrameBorder;
        outline.effectDistance = new Vector2(1f, -1f);

        var gridObj = new GameObject("Grid", typeof(RectTransform), typeof(GridLayoutGroup));
        var gridRect = (RectTransform)gridObj.transform;
        gridRect.SetParent(frameRect, false);
        gridRect.anchorMin = new Vector2(0.5f, 0.5f);
        gridRect.anchorMax = new Vector2(0.5f, 0.5f);
        gridRect.pivot = new Vector2(0.5f, 0.5f);
        gridRect.anchoredPosition = Vector2.zero;

        var grid = gridObj.GetComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(cellSize, cellSize);
        grid.spacing = new Vector2(gap, gap);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = shape.Columns;
        grid.childAlignment = TextAnchor.MiddleCenter;

        for (var i = 0; i < shape.Cells.Length; i++)
        {
            var kind = shape.Cells[i];
            var baseColor = ColorOf(kind);
            var cellObj = new GameObject("Cell", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            cellObj.transform.SetParent(gridRect, false);
            var cellImg = cellObj.GetComponent<Image>();
            cellImg.color = baseColor;
            cellImg.raycastTarget = false;

            var directionMask = shape.DirectionMasks != null && i < shape.DirectionMasks.Length ? shape.DirectionMasks[i] : 0;
            AddArrowOverlay(cellObj.transform, kind, directionMask, cellSize);
        }

        var width = shape.Columns * cellSize + Mathf.Max(0, shape.Columns - 1) * gap;
        var height = shape.Rows * cellSize + Mathf.Max(0, shape.Rows - 1) * gap;
        gridRect.sizeDelta = new Vector2(width, height);

        var totalW = width + pad * 2f;
        var totalH = height + pad * 2f;
        frameRect.sizeDelta = new Vector2(totalW, totalH);

        var layout = frameObj.GetComponent<LayoutElement>();
        layout.minWidth = totalW;
        layout.preferredWidth = totalW;
        layout.minHeight = totalH;
        layout.preferredHeight = totalH;
    }

    private static void AddArrow(Transform parent, TMP_FontAsset font)
    {
        var arrowObj = new GameObject("Arrow", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI), typeof(LayoutElement));
        arrowObj.transform.SetParent(parent, false);
        var text = arrowObj.GetComponent<TextMeshProUGUI>();
        if (font != null) text.font = font;
        text.text = "→";
        text.fontSize = 15f;
        text.color = ArrowTint;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;

        var layout = arrowObj.GetComponent<LayoutElement>();
        layout.minWidth = 12f;
        layout.preferredWidth = 12f;
        layout.preferredHeight = 16f;
    }

    private static void AddArrowOverlay(Transform parent, ShapeCellKind kind, int directionMask, float cellSize)
    {
        if (directionMask == 0) return;
        var isExtend = kind == ShapeCellKind.ProjectileExtend
            || kind == ShapeCellKind.WaveExtend
            || kind == ShapeCellKind.MoveExtend;
        if (!isExtend) return;

        var sprite = DirectionArrowSprites.Get(directionMask);
        if (sprite == null) return;

        var overlayObj = new GameObject("ArrowOverlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var overlayRect = (RectTransform)overlayObj.transform;
        overlayRect.SetParent(parent, false);
        overlayRect.anchorMin = new Vector2(0.5f, 0.5f);
        overlayRect.anchorMax = new Vector2(0.5f, 0.5f);
        overlayRect.pivot = new Vector2(0.5f, 0.5f);
        var scale = DirectionArrowSprites.IsMultiDirection(directionMask) ? 0.92f : 0.86f;
        overlayRect.sizeDelta = new Vector2(cellSize * scale, cellSize * scale);

        var overlayImg = overlayObj.GetComponent<Image>();
        overlayImg.sprite = sprite;
        overlayImg.color = Color.white;
        overlayImg.raycastTarget = false;
    }

    private static float CellSizeFor(int maxDim, bool compactDual)
    {
        if (compactDual)
        {
            if (maxDim <= 3) return 9.5f;
            if (maxDim <= 5) return 7.5f;
            if (maxDim <= 7) return 6f;
            return 5f;
        }
        if (maxDim <= 3) return 11f;
        if (maxDim <= 5) return 9f;
        if (maxDim <= 7) return 7.5f;
        return 6f;
    }

    private static Color ColorOf(ShapeCellKind kind)
    {
        var palette = UIPalette.Active;
        if (palette == null) return FallbackColorOf(kind);
        switch (kind)
        {
            case ShapeCellKind.Caster: return palette.GlyphCaster;
            case ShapeCellKind.Move: return palette.GlyphMove;
            case ShapeCellKind.MoveExtend: return new Color(1f, 1f, 1f, 112f / 255f);
            case ShapeCellKind.Target: return palette.GlyphTarget;
            case ShapeCellKind.Origin:
            case ShapeCellKind.Area:
            case ShapeCellKind.Wave: return palette.GlyphArea;
            case ShapeCellKind.WaveExtend: return new Color(palette.GlyphArea.r, palette.GlyphArea.g, palette.GlyphArea.b, 148f / 255f);
            case ShapeCellKind.Projectile:
            case ShapeCellKind.ProjectileEnd: return palette.GlyphProjectile;
            case ShapeCellKind.ProjectileExtend: return new Color(palette.GlyphArea.r, palette.GlyphArea.g, palette.GlyphArea.b, 176f / 255f);
            case ShapeCellKind.Spread: return palette.GlyphSpread;
            default: return palette.GlyphEmpty;
        }
    }

    private static Color FallbackColorOf(ShapeCellKind kind)
    {
        switch (kind)
        {
            case ShapeCellKind.Caster: return FallbackCaster;
            case ShapeCellKind.Move: return FallbackMove;
            case ShapeCellKind.MoveExtend: return new Color(1f, 1f, 1f, 112f / 255f);
            case ShapeCellKind.Target: return FallbackTarget;
            case ShapeCellKind.Origin:
            case ShapeCellKind.Area:
            case ShapeCellKind.Wave: return FallbackArea;
            case ShapeCellKind.WaveExtend: return new Color(1f, 124f / 255f, 92f / 255f, 148f / 255f);
            case ShapeCellKind.Projectile:
            case ShapeCellKind.ProjectileEnd: return FallbackProjectile;
            case ShapeCellKind.ProjectileExtend: return new Color(1f, 124f / 255f, 92f / 255f, 176f / 255f);
            case ShapeCellKind.Spread: return FallbackSpread;
            default: return FallbackEmpty;
        }
    }
}
