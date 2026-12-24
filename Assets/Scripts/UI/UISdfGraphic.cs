using UnityEngine;
using UnityEngine.UI;

public enum UISdfShape
{
    RoundedRect = 0,
    Diamond = 1,
    RoundedFrame = 2,
    Heart = 3
}

[RequireComponent(typeof(CanvasRenderer))]
public class UISdfGraphic : MaskableGraphic
{
    private static Material _sharedMaterial;

    private Color _borderColor = Color.clear;
    private float _cornerRadius;
    private float _borderWidth;
    private UISdfShape _shape = UISdfShape.RoundedRect;

    public Color FillColor
    {
        get => color;
        set
        {
            if (color == value) return;
            color = value;
            SetVerticesDirty();
        }
    }

    public Color BorderColor
    {
        get => _borderColor;
        set
        {
            if (_borderColor == value) return;
            _borderColor = value;
            SetVerticesDirty();
        }
    }

    public float CornerRadius
    {
        get => _cornerRadius;
        set
        {
            if (Mathf.Approximately(_cornerRadius, value)) return;
            _cornerRadius = Mathf.Max(0f, value);
            SetVerticesDirty();
        }
    }

    public float BorderWidth
    {
        get => _borderWidth;
        set
        {
            if (Mathf.Approximately(_borderWidth, value)) return;
            _borderWidth = Mathf.Max(0f, value);
            SetVerticesDirty();
        }
    }

    public UISdfShape Shape
    {
        get => _shape;
        set
        {
            if (_shape == value) return;
            _shape = value;
            SetVerticesDirty();
        }
    }

    public override Material defaultMaterial => ResolveSharedMaterial();

    public void Configure(Color fillColor, Color borderColor, float borderWidth, float cornerRadius = 0f, UISdfShape shape = UISdfShape.RoundedRect)
    {
        color = fillColor;
        _borderColor = borderColor;
        _borderWidth = Mathf.Max(0f, borderWidth);
        _cornerRadius = Mathf.Max(0f, cornerRadius);
        _shape = shape;
        EnsureCanvasChannels();
        SetVerticesDirty();
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        EnsureCanvasChannels();
    }

    protected override void OnTransformParentChanged()
    {
        base.OnTransformParentChanged();
        EnsureCanvasChannels();
    }

    protected override void OnCanvasHierarchyChanged()
    {
        base.OnCanvasHierarchyChanged();
        EnsureCanvasChannels();
    }

    protected override void OnRectTransformDimensionsChange()
    {
        base.OnRectTransformDimensionsChange();
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        EnsureCanvasChannels();
        vh.Clear();
        var r = GetPixelAdjustedRect();
        if (r.width <= 0f || r.height <= 0f) return;

        var halfW = r.width * 0.5f;
        var halfH = r.height * 0.5f;
        var shapeVal = (float)_shape;
        var baseAlpha = color.a;
        var uv1 = new Vector4(_cornerRadius, _borderWidth, shapeVal, baseAlpha);
        var uv2 = new Vector4(_borderColor.r, _borderColor.g, _borderColor.b, _borderColor.a);
        Color32 fill32 = color;

        var v0 = UIVertex.simpleVert;
        v0.position = new Vector3(r.xMin, r.yMin, 0f);
        v0.color = fill32;
        v0.uv0 = new Vector4(-halfW, -halfH, halfW, halfH);
        v0.uv1 = uv1;
        v0.uv2 = uv2;

        var v1 = UIVertex.simpleVert;
        v1.position = new Vector3(r.xMin, r.yMax, 0f);
        v1.color = fill32;
        v1.uv0 = new Vector4(-halfW, halfH, halfW, halfH);
        v1.uv1 = uv1;
        v1.uv2 = uv2;

        var v2 = UIVertex.simpleVert;
        v2.position = new Vector3(r.xMax, r.yMax, 0f);
        v2.color = fill32;
        v2.uv0 = new Vector4(halfW, halfH, halfW, halfH);
        v2.uv1 = uv1;
        v2.uv2 = uv2;

        var v3 = UIVertex.simpleVert;
        v3.position = new Vector3(r.xMax, r.yMin, 0f);
        v3.color = fill32;
        v3.uv0 = new Vector4(halfW, -halfH, halfW, halfH);
        v3.uv1 = uv1;
        v3.uv2 = uv2;

        vh.AddVert(v0);
        vh.AddVert(v1);
        vh.AddVert(v2);
        vh.AddVert(v3);

        vh.AddTriangle(0, 1, 2);
        vh.AddTriangle(2, 3, 0);
    }

    private void EnsureCanvasChannels()
    {
        if (canvas == null) return;
        var required = AdditionalCanvasShaderChannels.TexCoord1 | AdditionalCanvasShaderChannels.TexCoord2;
        if ((canvas.additionalShaderChannels & required) != required)
        {
            canvas.additionalShaderChannels |= required;
        }
        var root = canvas.rootCanvas;
        if (root != null && root != canvas && (root.additionalShaderChannels & required) != required)
        {
            root.additionalShaderChannels |= required;
        }
    }

    private static Material ResolveSharedMaterial()
    {
        if (_sharedMaterial != null) return _sharedMaterial;
        var shader = Resources.Load<Shader>("Shaders/UI SDF Shape");
        if (shader == null) shader = Shader.Find("Grid3D/UI SDF Shape");
        if (shader == null) return Graphic.defaultGraphicMaterial;
        _sharedMaterial = new Material(shader)
        {
            name = "UISdfShape_Shared",
            hideFlags = HideFlags.HideAndDontSave
        };
        return _sharedMaterial;
    }
}
