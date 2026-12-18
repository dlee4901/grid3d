using System.Collections.Generic;
using UnityEngine;

public class GridLineRenderer
{
    private readonly GridRenderer _gridRenderer;
    private readonly LinePool _pool;
    private readonly float _defaultWidth;
    private readonly float _defaultHeight;

    public GridLineRenderer(GridRenderer gridRenderer, Transform parent, Material material,
                            float defaultWidth = 0.08f, float defaultHeight = 0.05f, int sortingOrder = 95)
    {
        _gridRenderer = gridRenderer;
        _pool = new LinePool(parent, material, sortingOrder);
        _defaultWidth = defaultWidth;
        _defaultHeight = defaultHeight;
    }

    public void Clear() => _pool.HideAll();

    public void Draw(GridPosition from, GridPosition to, Color color, float? width = null, float? height = null)
        => Draw(from, to, color, color, width, height);

    public void Draw(GridPosition from, GridPosition to, Color startColor, Color endColor, float? width = null, float? height = null)
    {
        var y = height ?? _defaultHeight;
        var points = new List<Vector3>
        {
            _gridRenderer.CellCenter(from, y),
            _gridRenderer.CellCenter(to, y)
        };
        _pool.Show(points, width ?? _defaultWidth, startColor, endColor);
    }

    public void DrawPath(IReadOnlyList<GridPosition> positions, Color color, float? width = null, float? height = null)
        => DrawPath(positions, color, color, width, height);

    public void DrawPath(IReadOnlyList<GridPosition> positions, Color startColor, Color endColor, float? width = null, float? height = null)
    {
        if (positions == null || positions.Count < 2) return;
        var y = height ?? _defaultHeight;
        var points = new List<Vector3>(positions.Count);
        for (var i = 0; i < positions.Count; i++) points.Add(_gridRenderer.CellCenter(positions[i], y));
        _pool.Show(points, width ?? _defaultWidth, startColor, endColor);
    }
}
