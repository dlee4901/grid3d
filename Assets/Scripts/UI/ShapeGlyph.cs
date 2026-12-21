using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class GlyphShape
{
    public string Label { get; }
    public int Columns { get; }
    public int Rows { get; }
    public ShapeCellKind[] Cells { get; }
    public int[] DirectionMasks { get; }
    public int[] WaveLayers { get; }

    private GlyphShape(string label, int columns, int rows)
    {
        Label = label;
        Columns = columns;
        Rows = rows;
        Cells = new ShapeCellKind[columns * rows];
        DirectionMasks = new int[columns * rows];
        WaveLayers = new int[columns * rows];
    }

    public static GlyphShape FromPanel(AbilityShapePanel panel)
    {
        var minX = panel.ShowCaster || panel.ShowOrigin ? 0 : int.MaxValue;
        var maxX = panel.ShowCaster || panel.ShowOrigin ? 0 : int.MinValue;
        var minY = minX;
        var maxY = maxX;

        foreach (var entry in panel.Cells)
        {
            if (entry.X < minX) minX = entry.X;
            if (entry.X > maxX) maxX = entry.X;
            if (entry.Y < minY) minY = entry.Y;
            if (entry.Y > maxY) maxY = entry.Y;
        }

        while (maxX - minX + 1 < 3)
        {
            if (minX == 0 && maxX == 0)
            {
                minX = -1;
                maxX = 1;
            }
            else if (Mathf.Abs(minX) <= Mathf.Abs(maxX))
            {
                minX--;
            }
            else
            {
                maxX++;
            }
        }

        while (maxY - minY + 1 < 3)
        {
            if (minY == 0 && maxY == 0)
            {
                minY = -1;
                maxY = 1;
            }
            else if (Mathf.Abs(minY) <= Mathf.Abs(maxY))
            {
                minY--;
            }
            else
            {
                maxY++;
            }
        }

        var cols = maxX - minX + 1;
        var rows = maxY - minY + 1;
        var shape = new GlyphShape(panel.Label, cols, rows);

        foreach (var entry in panel.Cells)
        {
            shape.Set(entry.X, entry.Y, minX, maxY, entry.Kind, entry.DirectionMask, entry.WaveLayer);
        }

        if (panel.ShowCaster)
        {
            shape.Set(0, 0, minX, maxY, ShapeCellKind.Caster, 0, 0);
        }
        else if (panel.ShowOrigin)
        {
            shape.Set(0, 0, minX, maxY, ShapeCellKind.Origin, 0, 0);
        }

        return shape;
    }

    private void Set(int x, int y, int left, int top, ShapeCellKind kind, int directionMask, int waveLayer)
    {
        var column = x - left;
        var row = top - y;
        if (column < 0 || column >= Columns || row < 0 || row >= Rows) return;
        var index = row * Columns + column;
        Cells[index] = kind;
        DirectionMasks[index] = directionMask;
        WaveLayers[index] = waveLayer;
    }
}

public class ShapeGlyph : MonoBehaviour
{
    [SerializeField] private GridLayoutGroup _grid;
    [SerializeField] private Image _cell;
    [SerializeField] private Sprite _arrowSprite;
    [SerializeField] private Sprite _chevronSprite;
    [SerializeField] private Sprite _originSprite;
    [SerializeField] private float _spacing = 3f;

    public Vector2 Show(GlyphShape shape)
    {
        var maxDim = Mathf.Max(shape.Columns, shape.Rows);
        var cellSize = CellSizeFor(maxDim);
        var gap = maxDim >= 7 ? 2f : _spacing;

        _grid.cellSize = new Vector2(cellSize, cellSize);
        _grid.spacing = new Vector2(gap, gap);
        _grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        _grid.constraintCount = shape.Columns;

        for (var i = 0; i < shape.Cells.Length; i++)
        {
            var kind = shape.Cells[i];
            var directionMask = shape.DirectionMasks[i];
            var image = Instantiate(_cell, _grid.transform);
            image.color = ColorOf(kind);
            image.gameObject.SetActive(true);
            AddOverlay(image.transform, kind, directionMask, cellSize);
        }

        var width = shape.Columns * cellSize + Mathf.Max(0, shape.Columns - 1) * gap;
        var height = shape.Rows * cellSize + Mathf.Max(0, shape.Rows - 1) * gap;
        var rect = (RectTransform)transform;
        rect.sizeDelta = new Vector2(width, height);
        return new Vector2(width, height);
    }

    private void AddOverlay(Transform parent, ShapeCellKind kind, int directionMask, float cellSize)
    {
        Sprite sprite = null;
        Color tint = Color.white;
        var scale = 0.65f;

        if (kind == ShapeCellKind.Caster)
        {
            sprite = _chevronSprite;
            tint = new Color(36f / 255f, 38f / 255f, 43f / 255f, 1f);
            scale = 0.6f;
        }
        else if (kind == ShapeCellKind.Origin)
        {
            sprite = _originSprite;
            tint = Color.white;
            scale = 0.65f;
        }
        else if (kind == ShapeCellKind.WaveExtend || kind == ShapeCellKind.ProjectileExtend || kind == ShapeCellKind.MoveExtend)
        {
            sprite = DirectionArrowSprites.Get(directionMask);
            tint = Color.white;
            scale = DirectionArrowSprites.IsMultiDirection(directionMask) ? 0.82f : 0.72f;
        }

        if (sprite == null) return;

        var overlayObj = new GameObject("Overlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var overlayRect = (RectTransform)overlayObj.transform;
        overlayRect.SetParent(parent, false);
        overlayRect.anchorMin = new Vector2(0.5f, 0.5f);
        overlayRect.anchorMax = new Vector2(0.5f, 0.5f);
        overlayRect.pivot = new Vector2(0.5f, 0.5f);
        overlayRect.sizeDelta = new Vector2(cellSize * scale, cellSize * scale);

        var overlayImg = overlayObj.GetComponent<Image>();
        overlayImg.sprite = sprite;
        overlayImg.color = tint;
        overlayImg.raycastTarget = false;
    }

    private static float CellSizeFor(int maxDim)
    {
        if (maxDim <= 5) return 24f;
        if (maxDim == 6) return 20f;
        if (maxDim == 7) return 18f;
        return 14f;
    }

    private static Color ColorOf(ShapeCellKind kind)
    {
        var palette = UIPalette.Active;
        if (palette == null) return Color.white;
        switch (kind)
        {
            case ShapeCellKind.Caster: return palette.GlyphCaster;
            case ShapeCellKind.Move: return palette.GlyphMove;
            case ShapeCellKind.MoveExtend: return new Color(1f, 1f, 1f, 96f / 255f);
            case ShapeCellKind.Target: return palette.GlyphTarget;
            case ShapeCellKind.Origin:
            case ShapeCellKind.Area:
            case ShapeCellKind.Wave: return palette.GlyphArea;
            case ShapeCellKind.WaveExtend: return new Color(palette.GlyphArea.r, palette.GlyphArea.g, palette.GlyphArea.b, 128f / 255f);
            case ShapeCellKind.Projectile:
            case ShapeCellKind.ProjectileEnd: return palette.GlyphProjectile;
            case ShapeCellKind.ProjectileExtend: return new Color(palette.GlyphArea.r, palette.GlyphArea.g, palette.GlyphArea.b, 144f / 255f);
            case ShapeCellKind.Spread: return palette.GlyphSpread;
            default: return palette.GlyphEmpty;
        }
    }
}
