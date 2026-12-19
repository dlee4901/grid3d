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

    public static void ResizeOverflowPanelWidth(
        RectTransform overflowPanel,
        LayoutGroup container,
        int itemCount,
        int rowsPerColumn)
    {
        if (overflowPanel == null || container is not GridLayoutGroup grid) return;
        var rows = Mathf.Max(1, rowsPerColumn);
        var columns = Mathf.Max(1, Mathf.CeilToInt(itemCount / (float)rows));
        var width = grid.padding.left + grid.padding.right + columns * grid.cellSize.x + (columns - 1) * grid.spacing.x;
        var size = overflowPanel.sizeDelta;
        if (!Mathf.Approximately(size.x, width))
        {
            overflowPanel.sizeDelta = new Vector2(width, size.y);
        }
    }

    public static int ResizeOverflowPanelToFit(
        RectTransform overflowPanel,
        LayoutGroup container,
        int itemCount,
        IReadOnlyList<RectTransform> bottomObstacles,
        float bottomMargin)
    {
        if (overflowPanel == null || container is not GridLayoutGroup grid) return 1;
        var parent = overflowPanel.parent as RectTransform;
        if (parent == null) return 1;

        var corners = new Vector3[4];
        var overflowTopY = MaxLocalY(overflowPanel, parent, corners);
        var hasFloor = false;
        var floorY = float.NegativeInfinity;

        var canvas = overflowPanel.GetComponentInParent<Canvas>();
        var rootRect = canvas != null ? canvas.rootCanvas.transform as RectTransform : null;
        if (rootRect != null)
        {
            floorY = MinLocalY(rootRect, parent, corners);
            hasFloor = true;
        }

        if (bottomObstacles != null)
        {
            for (var i = 0; i < bottomObstacles.Count; i++)
            {
                var obstacle = bottomObstacles[i];
                if (obstacle == null) continue;
                var obstacleTopY = MaxLocalY(obstacle, parent, corners);
                if (!hasFloor || obstacleTopY > floorY)
                {
                    floorY = obstacleTopY;
                    hasFloor = true;
                }
            }
        }

        var availableHeight = hasFloor ? overflowTopY - (floorY + bottomMargin) : overflowPanel.sizeDelta.y;
        var verticalPad = grid.padding.top + grid.padding.bottom;
        var cellY = grid.cellSize.y;
        var spacingY = grid.spacing.y;
        var strideY = cellY + spacingY;
        var maxRows = 1;
        if (strideY > 0f)
        {
            var computed = Mathf.FloorToInt((availableHeight - verticalPad + spacingY + 0.01f) / strideY);
            maxRows = Mathf.Max(1, computed);
        }

        grid.constraint = GridLayoutGroup.Constraint.FixedRowCount;
        grid.constraintCount = maxRows;

        var count = Mathf.Max(1, itemCount);
        var usedRows = Mathf.Min(count, maxRows);
        var columns = Mathf.Max(1, Mathf.CeilToInt(count / (float)maxRows));
        var width = grid.padding.left + grid.padding.right + columns * grid.cellSize.x + (columns - 1) * grid.spacing.x;
        var height = verticalPad + usedRows * cellY + (usedRows - 1) * spacingY;
        var size = overflowPanel.sizeDelta;
        if (!Mathf.Approximately(size.x, width) || !Mathf.Approximately(size.y, height))
        {
            overflowPanel.sizeDelta = new Vector2(width, height);
        }
        return maxRows;
    }

    private static float MaxLocalY(RectTransform target, RectTransform referenceSpace, Vector3[] corners)
    {
        target.GetWorldCorners(corners);
        var maxY = float.NegativeInfinity;
        for (var i = 0; i < 4; i++)
        {
            var localY = referenceSpace.InverseTransformPoint(corners[i]).y;
            if (localY > maxY) maxY = localY;
        }
        return maxY;
    }

    private static float MinLocalY(RectTransform target, RectTransform referenceSpace, Vector3[] corners)
    {
        target.GetWorldCorners(corners);
        var minY = float.PositiveInfinity;
        for (var i = 0; i < 4; i++)
        {
            var localY = referenceSpace.InverseTransformPoint(corners[i]).y;
            if (localY < minY) minY = localY;
        }
        return minY;
    }

    public static void PositionExpandButton(
        RectTransform expandButton,
        RectTransform overflowPanel,
        bool overflowOpen,
        bool expandsLeft,
        float gap)
    {
        if (expandButton == null) return;
        var offsetX = 0f;
        if (overflowOpen && overflowPanel != null)
        {
            var distance = gap + overflowPanel.sizeDelta.x;
            offsetX = expandsLeft ? -distance : distance;
        }
        var pos = expandButton.anchoredPosition;
        if (!Mathf.Approximately(pos.x, offsetX))
        {
            expandButton.anchoredPosition = new Vector2(offsetX, pos.y);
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
        var bestDistSq = float.PositiveInfinity;
        var multiColumn = false;
        var firstX = 0f;
        var firstSet = false;
        for (var i = 0; i < cards.Count; i++)
        {
            if (!cards[i].gameObject.activeInHierarchy) continue;
            var rect = (RectTransform)cards[i].transform;
            rect.GetWorldCorners(corners);
            var midX = (corners[0].x + corners[2].x) * 0.5f;
            if (!firstSet)
            {
                firstX = midX;
                firstSet = true;
            }
            else if (Mathf.Abs(midX - firstX) > 1f)
            {
                multiColumn = true;
                break;
            }
        }
        if (multiColumn)
        {
            for (var i = 0; i < cards.Count; i++)
            {
                if (!cards[i].gameObject.activeInHierarchy) continue;
                var rect = (RectTransform)cards[i].transform;
                rect.GetWorldCorners(corners);
                var center = new Vector2((corners[0].x + corners[2].x) * 0.5f, (corners[0].y + corners[1].y) * 0.5f);
                var distSq = (screenPoint - center).sqrMagnitude;
                if (distSq < bestDistSq)
                {
                    bestDistSq = distSq;
                    targetIndex = baseIndex + i;
                }
            }
            return Mathf.Clamp(targetIndex, 0, Mathf.Max(0, totalCount - 1));
        }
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
