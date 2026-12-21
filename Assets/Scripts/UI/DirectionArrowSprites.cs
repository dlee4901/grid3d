using System.Collections.Generic;
using UnityEngine;

public static class DirectionArrowSprites
{
    private const int Resolution = 64;
    private const float InvSqrt2 = 0.70710678f;

    private static readonly Vector2[] UnitDirs =
    {
        new Vector2(0f, 1f),
        new Vector2(InvSqrt2, InvSqrt2),
        new Vector2(1f, 0f),
        new Vector2(InvSqrt2, -InvSqrt2),
        new Vector2(0f, -1f),
        new Vector2(-InvSqrt2, -InvSqrt2),
        new Vector2(-1f, 0f),
        new Vector2(-InvSqrt2, InvSqrt2)
    };

    private static readonly Dictionary<int, Sprite> Cache = new();

    public static Sprite Get(GridTraversal traversal)
    {
        if (traversal == null) return null;
        return Get(traversal.DirectionBitMask());
    }

    public static Sprite Get(GridDirection direction, bool[] custom = null)
    {
        return Get(GridTraversal.DirectionBitMask(direction, custom));
    }

    public static Sprite Get(int directionMask)
    {
        var mask = directionMask & 0xFF;
        if (mask == 0) return null;
        if (Cache.TryGetValue(mask, out var cached) && cached != null) return cached;

        var sprite = Build(mask);
        Cache[mask] = sprite;
        return sprite;
    }

    public static bool IsMultiDirection(int directionMask)
    {
        var mask = directionMask & 0xFF;
        return mask != 0 && (mask & (mask - 1)) != 0;
    }

    private static Sprite Build(int mask)
    {
        var count = 0;
        var hasAdjacent45 = false;
        for (var i = 0; i < 8; i++)
        {
            if ((mask & (1 << i)) == 0) continue;
            count++;
            if ((mask & (1 << ((i + 1) & 7))) != 0) hasAdjacent45 = true;
        }

        float tail;
        float shaftEnd;
        float shaftHalfWidth;
        float headBase;
        float headTip;
        float headHalfWidth;
        float hubRadius;

        if (count == 1)
        {
            tail = -0.78f;
            shaftEnd = 0.16f;
            shaftHalfWidth = 0.13f;
            headBase = 0.08f;
            headTip = 0.84f;
            headHalfWidth = 0.44f;
            hubRadius = 0f;
        }
        else if (hasAdjacent45)
        {
            tail = 0f;
            shaftEnd = 0.52f;
            shaftHalfWidth = 0.075f;
            headBase = 0.46f;
            headTip = 0.92f;
            headHalfWidth = 0.17f;
            hubRadius = 0.10f;
        }
        else
        {
            tail = 0f;
            shaftEnd = 0.48f;
            shaftHalfWidth = 0.095f;
            headBase = 0.40f;
            headTip = 0.92f;
            headHalfWidth = 0.27f;
            hubRadius = 0.12f;
        }

        var headHeight = headTip - headBase;
        var headHyp = Mathf.Sqrt(headHalfWidth * headHalfWidth + headHeight * headHeight);
        var aa = 2f / Resolution;

        var pixels = new Color32[Resolution * Resolution];
        for (var py = 0; py < Resolution; py++)
        {
            var ny = (py + 0.5f) / Resolution * 2f - 1f;
            for (var px = 0; px < Resolution; px++)
            {
                var nx = (px + 0.5f) / Resolution * 2f - 1f;
                var sdf = hubRadius > 0f ? Mathf.Sqrt(nx * nx + ny * ny) - hubRadius : float.PositiveInfinity;

                for (var i = 0; i < 8; i++)
                {
                    if ((mask & (1 << i)) == 0) continue;
                    var dir = UnitDirs[i];
                    var along = nx * dir.x + ny * dir.y;
                    var perp = Mathf.Abs(-nx * dir.y + ny * dir.x);

                    var sdx = Mathf.Max(tail - along, along - shaftEnd);
                    var sdy = perp - shaftHalfWidth;
                    var shaftSdf = Mathf.Sqrt(Mathf.Max(sdx, 0f) * Mathf.Max(sdx, 0f) + Mathf.Max(sdy, 0f) * Mathf.Max(sdy, 0f))
                        + Mathf.Min(Mathf.Max(sdx, sdy), 0f);

                    var sideSdf = ((along - headTip) * headHalfWidth + perp * headHeight) / headHyp;
                    var triSdf = Mathf.Max(sideSdf, headBase - along);

                    var arrowSdf = Mathf.Min(shaftSdf, triSdf);
                    if (arrowSdf < sdf) sdf = arrowSdf;
                }

                var alpha = Mathf.Clamp01(0.5f - sdf / aa);
                pixels[py * Resolution + px] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
            }
        }

        var texture = new Texture2D(Resolution, Resolution, TextureFormat.RGBA32, false)
        {
            name = $"DirectionArrow_{mask:X2}",
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        texture.SetPixels32(pixels);
        texture.Apply(false, true);

        return Sprite.Create(texture, new Rect(0, 0, Resolution, Resolution), new Vector2(0.5f, 0.5f), Resolution);
    }
}
