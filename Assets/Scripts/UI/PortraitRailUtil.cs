using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public static class PortraitRailUtil
{
    public const float SlideSettlePixels = 0.5f;

    public static SquarePortrait CreateDragPortrait(
        SquarePortrait prefab,
        LayoutGroup container,
        Transform fallbackParent,
        PortraitElements elements,
        string unitId,
        Color teamColor,
        bool hideZeroCost = false)
    {
        var canvas = container != null ? container.GetComponentInParent<Canvas>() : null;
        var parent = canvas != null ? canvas.rootCanvas.transform : fallbackParent;
        var portrait = Object.Instantiate(prefab, parent);
        var rect = (RectTransform)portrait.transform;
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        if (container is GridLayoutGroup grid)
        {
            rect.sizeDelta = grid.cellSize;
        }
        var group = portrait.gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;
        portrait.Configure(elements);
        portrait.Button.enabled = false;
        portrait.BindUnit(unitId, teamColor, hideZeroCost);
        portrait.gameObject.SetActive(false);
        return portrait;
    }

    public static void ResizeRailHeight(RectTransform rail, LayoutGroup container, int slots)
    {
        if (rail == null || container is not GridLayoutGroup grid) return;
        var count = Mathf.Max(1, slots);
        var height = grid.padding.top + grid.padding.bottom + count * grid.cellSize.y + (count - 1) * grid.spacing.y;
        var size = rail.sizeDelta;
        if (!Mathf.Approximately(size.y, height))
        {
            rail.sizeDelta = new Vector2(size.x, height);
        }
    }

    public static int DropIndexInColumn(
        IReadOnlyList<SquarePortrait> cards,
        int baseIndex,
        int fromIndex,
        int totalCount,
        Vector2 screenPoint)
    {
        var targetIndex = baseIndex;
        var corners = new Vector3[4];
        for (var i = 0; i < cards.Count; i++)
        {
            if (!cards[i].gameObject.activeInHierarchy) continue;
            var rect = (RectTransform)cards[i].transform;
            rect.GetWorldCorners(corners);
            var midY = (corners[0].y + corners[1].y) * 0.5f;
            if (screenPoint.y < midY) targetIndex = baseIndex + i + 1;
        }
        if (targetIndex > fromIndex) targetIndex--;
        return Mathf.Clamp(targetIndex, 0, Mathf.Max(0, totalCount - 1));
    }

    public static void StepCardSlide(
        SquarePortrait card,
        Vector2 targetOffset,
        Dictionary<SquarePortrait, Vector2> velocities,
        float smoothTime)
    {
        var current = card.Visual.anchoredPosition;
        if (current == targetOffset) return;
        velocities.TryGetValue(card, out var velocity);
        var next = Vector2.SmoothDamp(current, targetOffset, ref velocity, smoothTime, Mathf.Infinity, Time.unscaledDeltaTime);
        var settleSq = SlideSettlePixels * SlideSettlePixels;
        if ((next - targetOffset).sqrMagnitude < settleSq)
        {
            next = targetOffset;
            velocity = Vector2.zero;
        }
        card.Visual.anchoredPosition = next;
        velocities[card] = velocity;
    }
}
