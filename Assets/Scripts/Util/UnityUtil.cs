using UnityEngine;
using UnityEngine.InputSystem;

public static class UnityUtil
{
    public static readonly int MaterialBaseColorId = Shader.PropertyToID("_BaseColor");

    public static void GetMouseWorldPosition(Camera mainCamera, out Vector3 mouseWorldPosition, out bool error)
    {
        if (!mainCamera)
        {
            mouseWorldPosition = Vector3.zero;
            error = true;
            return;
        }
        var ray = mainCamera.ScreenPointToRay(Mouse.current.position.ReadValue());
        if (Physics.Raycast(ray, out var hit))
        {
            mouseWorldPosition = hit.point;
            error = false;
            return;
        }
        mouseWorldPosition = Vector3.zero;
        error = true;
    }

    public static void DestroyAllChildren(GameObject parent)
    {
        var t = parent.transform;
        for (var i = t.childCount - 1; i >= 0; i--)
        {
            Object.Destroy(t.GetChild(i).gameObject);
        }
    }

    public static void SetRectMargins(RectTransform rectTransform, float left, float top, float right, float bottom)
    {
        rectTransform.offsetMin = new Vector2(left, bottom);
        rectTransform.offsetMax = new Vector2(-right, -top);
    }
}
