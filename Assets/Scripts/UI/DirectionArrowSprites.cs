using System.Collections.Generic;
using UnityEngine;

public static class DirectionArrowSprites
{
    private const int Resolution = 128;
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

        var isDiagonalOnly = mask == 0xAA;
        var sampleMask = isDiagonalOnly ? 0x55 : mask;

        var isSingle = count == 1;
        float tail;
        float shaftEnd;
        float shaftHalfWidth;
        float headTip = 0f;
        float barbBack = 0f;
        float barbSpread = 0f;
        float barbHalfWidth = 0f;

        if (isSingle)
        {
            tail = -0.80f;
            shaftEnd = 0.78f;
            shaftHalfWidth = 0.11f;
            headTip = 0.86f;
            barbBack = 0.34f;
            barbSpread = 0.44f;
            barbHalfWidth = 0.10f;
        }
        else if (hasAdjacent45)
        {
            tail = 0f;
            shaftEnd = 0.86f;
            shaftHalfWidth = 0.095f;
        }
        else
        {
            tail = 0f;
            shaftEnd = 0.86f;
            shaftHalfWidth = 0.125f;
        }

        var bax = barbBack - headTip;
        var bay = barbSpread;
        var barbDenom = bax * bax + bay * bay;
        var aa = 1.6f / Resolution;

        var pixels = new Color32[Resolution * Resolution];
        for (var py = 0; py < Resolution; py++)
        {
            var ny = (py + 0.5f) / Resolution * 2f - 1f;
            for (var px = 0; px < Resolution; px++)
            {
                var nx = (px + 0.5f) / Resolution * 2f - 1f;
                var sx = nx;
                var sy = ny;
                if (isDiagonalOnly)
                {
                    sx = (nx + ny) * InvSqrt2 * 0.86f;
                    sy = (ny - nx) * InvSqrt2 * 0.86f;
                }

                var sdf = float.PositiveInfinity;

                for (var i = 0; i < 8; i++)
                {
                    if ((sampleMask & (1 << i)) == 0) continue;
                    var dir = UnitDirs[i];
                    var along = sx * dir.x + sy * dir.y;
                    var perp = Mathf.Abs(-sx * dir.y + sy * dir.x);

                    var sdx = Mathf.Max(tail - along, along - shaftEnd);
                    var sdy = perp - shaftHalfWidth;
                    var arrowSdf = Mathf.Sqrt(Mathf.Max(sdx, 0f) * Mathf.Max(sdx, 0f) + Mathf.Max(sdy, 0f) * Mathf.Max(sdy, 0f))
                        + Mathf.Min(Mathf.Max(sdx, sdy), 0f);

                    if (isSingle)
                    {
                        var pax = along - headTip;
                        var pay = perp;
                        var h = barbDenom > 0f ? Mathf.Clamp01((pax * bax + pay * bay) / barbDenom) : 0f;
                        var bdx = pax - bax * h;
                        var bdy = pay - bay * h;
                        var barbSdf = Mathf.Sqrt(bdx * bdx + bdy * bdy) - barbHalfWidth;
                        arrowSdf = Mathf.Min(arrowSdf, barbSdf);
                    }

                    if (arrowSdf < sdf) sdf = arrowSdf;
                }

                var alpha = Mathf.Clamp01(0.5f - sdf / aa);
                pixels[py * Resolution + px] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
            }
        }

        var texture = new Texture2D(Resolution, Resolution, TextureFormat.RGBA32, true);
        texture.name = $"DirectionArrow_{mask:X2}";
        texture.filterMode = FilterMode.Trilinear;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.SetPixels32(pixels);
        texture.Apply(true, true);

        return Sprite.Create(texture, new Rect(0, 0, Resolution, Resolution), new Vector2(0.5f, 0.5f), Resolution);
    }
}
