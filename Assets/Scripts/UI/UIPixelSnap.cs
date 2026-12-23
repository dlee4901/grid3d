using UnityEngine;

public static class UIPixelSnap
{
    public static float ScaleOf(Component context)
    {
        if (context == null) return 1f;
        var canvas = context.GetComponentInParent<Canvas>();
        if (canvas == null) return 1f;
        var root = canvas.rootCanvas != null ? canvas.rootCanvas : canvas;
        return root.scaleFactor > 0.0001f ? root.scaleFactor : 1f;
    }

    public static float Snap(float logicalPx, float scale, float minPhysicalPx = 1f)
    {
        if (logicalPx <= 0f) return 0f;
        var s = scale > 0.0001f ? scale : 1f;
        var physical = Mathf.Max(minPhysicalPx, Mathf.Round(logicalPx * s));
        return physical / s;
    }

    public static float SnapFloor(float logicalPx, float scale, float minPhysicalPx = 1f)
    {
        if (logicalPx <= 0f) return 0f;
        var s = scale > 0.0001f ? scale : 1f;
        var physical = Mathf.Max(minPhysicalPx, Mathf.Floor(logicalPx * s));
        return physical / s;
    }

    public static float Snap(float logicalPx, Component context, float minPhysicalPx = 1f)
    {
        return Snap(logicalPx, ScaleOf(context), minPhysicalPx);
    }

    public static float SnapFloor(float logicalPx, Component context, float minPhysicalPx = 1f)
    {
        return SnapFloor(logicalPx, ScaleOf(context), minPhysicalPx);
    }
}
