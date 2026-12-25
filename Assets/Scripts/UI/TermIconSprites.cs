using System;
using System.Collections.Generic;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore;

public static class TermIconSprites
{
    private const int CellSize = 64;
    private const int Columns = 1;

    private static readonly (string Key, Func<float, float, float> Sdf)[] Definitions =
    {
        ("damage", SdfSword)
    };

    private static readonly HashSet<string> IconKeys = BuildKeySet();
    private static TMP_SpriteAsset _asset;
    private static Sprite _swordSprite;
    private static Sprite _shoeSprite;
    private static Sprite _clockSprite;
    private static Sprite _heartSprite;

    public static TMP_SpriteAsset Asset
    {
        get
        {
            if (_asset == null) _asset = BuildSpriteAsset();
            return _asset;
        }
    }

    public static Sprite SwordSprite
    {
        get
        {
            if (_swordSprite == null) _swordSprite = BuildSingleSprite("TermIconSword", SdfSword);
            return _swordSprite;
        }
    }

    public static Sprite ShoeSprite
    {
        get
        {
            if (_shoeSprite == null) _shoeSprite = BuildSingleSprite("TermIconShoe", SdfShoe);
            return _shoeSprite;
        }
    }

    public static Sprite ClockSprite
    {
        get
        {
            if (_clockSprite == null) _clockSprite = BuildSingleSprite("TermIconClock", SdfClock);
            return _clockSprite;
        }
    }

    public static Sprite HeartSprite
    {
        get
        {
            if (_heartSprite == null) _heartSprite = BuildSingleSprite("TermIconHeart", SdfHeart);
            return _heartSprite;
        }
    }

    public static bool HasIcon(string key)
    {
        if (string.IsNullOrEmpty(key)) return false;
        return IconKeys.Contains(key);
    }

    public static bool IsCardSymbol(string key)
    {
        return HasIcon(key);
    }

    private static HashSet<string> BuildKeySet()
    {
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < Definitions.Length; i++)
        {
            set.Add(Definitions[i].Key);
        }
        return set;
    }

    private static Sprite BuildSingleSprite(string name, Func<float, float, float> sdfFunc)
    {
        var pixels = new Color32[CellSize * CellSize];
        var aa = 2.2f / CellSize;
        for (var py = 0; py < CellSize; py++)
        {
            var ny = (py + 0.5f) / CellSize * 2f - 1f;
            var rowOffset = py * CellSize;
            for (var px = 0; px < CellSize; px++)
            {
                var nx = (px + 0.5f) / CellSize * 2f - 1f;
                var dist = sdfFunc(nx, ny);
                var alpha = Mathf.Clamp01(0.5f - dist / aa);
                pixels[rowOffset + px] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
            }
        }
        var tex = new Texture2D(CellSize, CellSize, TextureFormat.RGBA32, false);
        tex.name = name;
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.SetPixels32(pixels);
        tex.Apply(false, true);
        return Sprite.Create(tex, new Rect(0f, 0f, CellSize, CellSize), new Vector2(0.5f, 0.5f), CellSize);
    }

    private static TMP_SpriteAsset BuildSpriteAsset()
    {
        var rows = (Definitions.Length + Columns - 1) / Columns;
        var width = Columns * CellSize;
        var height = rows * CellSize;
        var pixels = new Color32[width * height];
        var aa = 2.2f / CellSize;

        for (var i = 0; i < Definitions.Length; i++)
        {
            var col = i % Columns;
            var row = rows - 1 - (i / Columns);
            var ox = col * CellSize;
            var oy = row * CellSize;
            var sdfFunc = Definitions[i].Sdf;

            for (var py = 0; py < CellSize; py++)
            {
                var ny = (py + 0.5f) / CellSize * 2f - 1f;
                var rowOffset = (oy + py) * width + ox;
                for (var px = 0; px < CellSize; px++)
                {
                    var nx = (px + 0.5f) / CellSize * 2f - 1f;
                    var dist = sdfFunc(nx, ny);
                    var alpha = Mathf.Clamp01(0.5f - dist / aa);
                    pixels[rowOffset + px] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }
        }

        var atlas = new Texture2D(width, height, TextureFormat.RGBA32, false);
        atlas.name = "TermIconAtlas";
        atlas.filterMode = FilterMode.Bilinear;
        atlas.wrapMode = TextureWrapMode.Clamp;
        atlas.SetPixels32(pixels);
        atlas.Apply(false, true);

        var shader = Shader.Find("TextMeshPro/Sprite");
        var material = new Material(shader);
        material.name = "TermIconSpriteMat";
        material.mainTexture = atlas;

        var asset = ScriptableObject.CreateInstance<TMP_SpriteAsset>();
        var versionField = typeof(TMP_Asset).GetField("m_Version", BindingFlags.Instance | BindingFlags.NonPublic);
        if (versionField != null)
        {
            versionField.SetValue(asset, "1.1.0");
        }
        asset.name = "TermIconSprites";
        asset.hashCode = TMP_TextUtilities.GetSimpleHashCode(asset.name);
        asset.spriteSheet = atlas;
        asset.material = material;

        for (var i = 0; i < Definitions.Length; i++)
        {
            var col = i % Columns;
            var row = rows - 1 - (i / Columns);
            var metrics = new GlyphMetrics(CellSize, CellSize, 0f, CellSize * 0.80f, CellSize * 1.12f);
            var rect = new GlyphRect(col * CellSize, row * CellSize, CellSize, CellSize);
            var glyph = new TMP_SpriteGlyph((uint)i, metrics, rect, 1.08f, 0);
            asset.spriteGlyphTable.Add(glyph);

            var character = new TMP_SpriteCharacter(0xFFFE, glyph);
            character.name = Definitions[i].Key;
            character.scale = 1f;
            asset.spriteCharacterTable.Add(character);
        }

        asset.UpdateLookupTables();
        return asset;
    }

    private static float SdfSword(float x, float y)
    {
        var inv = 0.70710678f;
        var u = (x + y) * inv;
        var v = (y - x) * inv;
        var av = Mathf.Abs(v);

        var bladeBody = SdfBox(u - 0.14f, v, 0.50f, 0.125f);
        var tipSlope = ((u - 0.86f) * 0.125f + av * 0.24f) / 0.2706f;
        var bladeTip = Mathf.Max(tipSlope, 0.60f - u);
        var blade = Mathf.Min(bladeBody, bladeTip);

        var guard = SdfBox(u + 0.34f, v, 0.085f, 0.38f);
        var grip = SdfBox(u + 0.58f, v, 0.20f, 0.085f);
        var pommel = SdfCircle(u + 0.78f, v, 0.135f);

        return Mathf.Min(Mathf.Min(blade, guard), Mathf.Min(grip, pommel));
    }

    private static float SdfShoe(float x, float y)
    {
        var shaft = SdfBox(x + 0.28f, y - 0.10f, 0.22f, 0.44f) - 0.06f;
        var cuff = SdfBox(x + 0.28f, y - 0.54f, 0.27f, 0.09f) - 0.05f;
        var sole = SdfBox(x - 0.02f, y + 0.42f, 0.50f, 0.15f) - 0.06f;
        var toe = SdfCircle(x - 0.52f, y + 0.42f, 0.21f);
        return Mathf.Min(Mathf.Min(shaft, cuff), Mathf.Min(sole, toe));
    }

    private static float SdfClock(float x, float y)
    {
        var ring = Mathf.Abs(SdfCircle(x, y, 0.72f)) - 0.11f;
        var minuteHand = SdfSegment(x, y, 0f, 0f, 0f, 0.42f, 0.095f);
        var hourHand = SdfSegment(x, y, 0f, 0f, 0.32f, -0.18f, 0.095f);
        return Mathf.Min(ring, Mathf.Min(minuteHand, hourHand));
    }

    private static float SdfHeart(float x, float y)
    {
        const float scale = 0.76f;
        var px = Mathf.Abs(x) * scale;
        var py = y * scale + 0.5518f;
        if (py + px > 1f)
        {
            var dx = px - 0.25f;
            var dy = py - 0.75f;
            return (Mathf.Sqrt(dx * dx + dy * dy) - 0.35355339f) / scale;
        }
        var d1x = px;
        var d1y = py - 1f;
        var d1 = d1x * d1x + d1y * d1y;
        var m = 0.5f * Mathf.Max(px + py, 0f);
        var d2x = px - m;
        var d2y = py - m;
        var d2 = d2x * d2x + d2y * d2y;
        return Mathf.Sqrt(Mathf.Min(d1, d2)) * Mathf.Sign(px - py) / scale;
    }

    private static float SdfSegment(float px, float py, float ax, float ay, float bx, float by, float radius)
    {
        var pax = px - ax;
        var pay = py - ay;
        var bax = bx - ax;
        var bay = by - ay;
        var denom = bax * bax + bay * bay;
        var h = denom > 0f ? Mathf.Clamp01((pax * bax + pay * bay) / denom) : 0f;
        var dx = pax - bax * h;
        var dy = pay - bay * h;
        return Mathf.Sqrt(dx * dx + dy * dy) - radius;
    }

    private static float SdfBox(float x, float y, float hx, float hy)
    {
        var dx = Mathf.Abs(x) - hx;
        var dy = Mathf.Abs(y) - hy;
        return Mathf.Sqrt(Mathf.Max(dx, 0f) * Mathf.Max(dx, 0f) + Mathf.Max(dy, 0f) * Mathf.Max(dy, 0f))
            + Mathf.Min(Mathf.Max(dx, dy), 0f);
    }

    private static float SdfCircle(float x, float y, float r)
    {
        return Mathf.Sqrt(x * x + y * y) - r;
    }
}
