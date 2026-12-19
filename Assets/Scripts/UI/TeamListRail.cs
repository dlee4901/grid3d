using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public sealed class TeamListRail<T> where T : class
{
    private const float OverflowGap = 0f;

    private readonly LayoutGroup _container;
    private readonly LayoutGroup _overflowContainer;
    private readonly GameObject _overflowPanel;
    private readonly InteractableUI _expandButton;
    private readonly RectTransform _expandArrow;
    private readonly SquarePortrait _cardPrefab;
    private readonly int _columnCapacity;
    private readonly float _cardHoldTime;
    private readonly float _slideSmoothTime;
    private readonly Func<T, string> _unitIdOf;
    private readonly Action<int> _onHoldCard;

    private readonly List<SquarePortrait> _mainCards = new();
    private readonly List<SquarePortrait> _overflowCards = new();
    private readonly Dictionary<SquarePortrait, Vector2> _slideVelocities = new();

    private int _activeCapacity;
    private bool _expanded;
    private bool _wasOverflowing;
    private int _previousCount;

    public TeamListRail(
        LayoutGroup container,
        LayoutGroup overflowContainer,
        GameObject overflowPanel,
        InteractableUI expandButton,
        RectTransform expandArrow,
        SquarePortrait cardPrefab,
        int columnCapacity,
        float cardHoldTime,
        float slideSmoothTime,
        Func<T, string> unitIdOf,
        Action<int> onHoldCard)
    {
        _container = container;
        _overflowContainer = overflowContainer;
        _overflowPanel = overflowPanel;
        _expandButton = expandButton;
        _expandArrow = expandArrow;
        _cardPrefab = cardPrefab;
        _columnCapacity = Mathf.Max(1, columnCapacity);
        _activeCapacity = _columnCapacity;
        _cardHoldTime = cardHoldTime;
        _slideSmoothTime = slideSmoothTime;
        _unitIdOf = unitIdOf;
        _onHoldCard = onHoldCard;
    }

    public void Initialize()
    {
        if (_expandButton != null) _expandButton.OnClickCompleted += ToggleExpand;
        if (_container != null && _container.GetComponent<RectMask2D>() == null)
        {
            _container.gameObject.AddComponent<RectMask2D>();
        }
        ApplyExpandState();
    }

    public void Dispose()
    {
        if (_expandButton != null) _expandButton.OnClickCompleted -= ToggleExpand;
    }

    public void ResetForTeam(int itemCount)
    {
        ResetSlide();
        _previousCount = itemCount;
        _wasOverflowing = false;
        _expanded = false;
    }

    public void Refresh(IReadOnlyList<T> items, int activeCapacity, T selected, Color teamColor)
    {
        if (_container == null) return;
        _activeCapacity = Mathf.Max(1, activeCapacity);
        if (_overflowPanel == null || _overflowContainer == null)
        {
            RenderGroup(_mainCards, _container, items, 0, items.Count, selected, teamColor);
            _previousCount = items.Count;
            _wasOverflowing = false;
            _expanded = false;
            if (_expandButton != null) _expandButton.gameObject.SetActive(false);
            ApplyExpandState();
            return;
        }

        var mainCount = Mathf.Min(_activeCapacity, items.Count);
        var overflowCount = Mathf.Max(0, items.Count - mainCount);
        RenderGroup(_mainCards, _container, items, 0, mainCount, selected, teamColor);
        RenderGroup(_overflowCards, _overflowContainer, items, mainCount, overflowCount, selected, teamColor);

        if (overflowCount > 0)
        {
            PortraitRailUtil.ResizeOverflowPanelWidth(
                (RectTransform)_overflowPanel.transform,
                _overflowContainer,
                overflowCount,
                _columnCapacity);
            if (!_wasOverflowing || items.Count > _previousCount) _expanded = true;
        }
        else
        {
            _expanded = false;
        }

        _wasOverflowing = overflowCount > 0;
        _previousCount = items.Count;
        if (_expandButton != null) _expandButton.gameObject.SetActive(overflowCount > 0);
        ApplyExpandState();
    }

    public SquarePortrait CardAt(int index, int totalCount)
    {
        if (index < 0 || index >= totalCount) return null;
        if (_overflowPanel == null || _overflowContainer == null || index < _activeCapacity)
        {
            return index < _mainCards.Count ? _mainCards[index] : null;
        }
        var overflowIndex = index - _activeCapacity;
        return overflowIndex >= 0 && overflowIndex < _overflowCards.Count ? _overflowCards[overflowIndex] : null;
    }

    public bool IsPointerOver(Vector2 screenPoint)
    {
        if (_container != null && _container.gameObject.activeInHierarchy
            && RectTransformUtility.RectangleContainsScreenPoint((RectTransform)_container.transform, screenPoint))
        {
            return true;
        }
        if (_overflowPanel != null && _overflowPanel.activeInHierarchy
            && RectTransformUtility.RectangleContainsScreenPoint((RectTransform)_overflowPanel.transform, screenPoint))
        {
            return true;
        }
        return false;
    }

    public int DropIndex(int fromIndex, int totalCount, Vector2 screenPoint)
    {
        if (_overflowPanel != null && _overflowPanel.activeInHierarchy
            && RectTransformUtility.RectangleContainsScreenPoint((RectTransform)_overflowPanel.transform, screenPoint))
        {
            return PortraitRailUtil.DropIndexInColumn(_overflowCards, _activeCapacity, fromIndex, totalCount, screenPoint);
        }
        return PortraitRailUtil.DropIndexInColumn(_mainCards, 0, fromIndex, totalCount, screenPoint);
    }

    public Dictionary<T, int> CaptureIndices(IReadOnlyList<T> items)
    {
        var indices = new Dictionary<T, int>();
        for (var i = 0; i < items.Count; i++)
        {
            indices[items[i]] = i;
        }
        return indices;
    }

    public Dictionary<T, (Vector3 Pos, int TargetCol)> CaptureActivePortals()
    {
        return null;
    }

    public Dictionary<T, Vector3> CaptureVisualPositions(IReadOnlyList<T> items, T draggedItem, SquarePortrait dragPortrait)
    {
        var positions = new Dictionary<T, Vector3>();
        for (var i = 0; i < items.Count; i++)
        {
            var item = items[i];
            if (ReferenceEquals(item, draggedItem) && dragPortrait != null && dragPortrait.gameObject.activeSelf)
            {
                positions[item] = dragPortrait.transform.position;
                continue;
            }
            var card = CardAt(i, items.Count);
            if (card != null && card.Visual != null)
            {
                positions[item] = card.Visual.position;
            }
        }
        return positions;
    }

    public void ApplySlideFrom(
        IReadOnlyList<T> items,
        Dictionary<T, Vector3> previousPositions,
        Dictionary<T, int> previousIndices,
        T draggedItem,
        Dictionary<T, (Vector3 Pos, int TargetCol)> activePortals)
    {
        ResetSlide();
        var settleSq = PortraitRailUtil.SlideSettlePixels * PortraitRailUtil.SlideSettlePixels;
        for (var i = 0; i < items.Count; i++)
        {
            var item = items[i];
            var card = CardAt(i, items.Count);
            if (card == null || card.Visual == null || !card.gameObject.activeInHierarchy) continue;
            if (!previousPositions.TryGetValue(item, out var previousWorldPos)) continue;
            var localDelta = card.transform.InverseTransformPoint(previousWorldPos);
            var offset = new Vector2(localDelta.x, localDelta.y);
            if (offset.sqrMagnitude < settleSq) continue;
            card.Visual.anchoredPosition = offset;
        }
    }

    public void ResetSlide()
    {
        _slideVelocities.Clear();
        ResetCardOffsets(_mainCards);
        ResetCardOffsets(_overflowCards);
    }

    public void ClearPortalProxies()
    {
    }

    public void UpdateSlide(IReadOnlyList<T> items, int fromIndex, int dragPreviewIndex, T selected, Color teamColor)
    {
        if (_container == null) return;
        for (var i = 0; i < items.Count; i++)
        {
            var card = CardAt(i, items.Count);
            if (card == null || card.Visual == null || !card.gameObject.activeInHierarchy) continue;
            var targetOffset = SlideTargetOffset(i, fromIndex, dragPreviewIndex, items.Count, card);
            PortraitRailUtil.StepCardSlide(card, targetOffset, _slideVelocities, _slideSmoothTime);
        }
    }

    private bool ExpandsLeft => _overflowPanel != null && ((RectTransform)_overflowPanel.transform).anchorMin.x < 0.5f;

    private static void ResetCardOffsets(List<SquarePortrait> cards)
    {
        for (var i = 0; i < cards.Count; i++)
        {
            if (cards[i] == null || cards[i].Visual == null) continue;
            cards[i].Visual.anchoredPosition = Vector2.zero;
        }
    }

    private Vector2 SlideTargetOffset(int index, int fromIndex, int dragPreviewIndex, int totalCount, SquarePortrait card)
    {
        if (dragPreviewIndex < 0 || fromIndex < 0 || index == fromIndex) return Vector2.zero;
        var previewSlot = index;
        if (dragPreviewIndex > fromIndex && index > fromIndex && index <= dragPreviewIndex)
        {
            previewSlot = index - 1;
        }
        else if (dragPreviewIndex < fromIndex && index >= dragPreviewIndex && index < fromIndex)
        {
            previewSlot = index + 1;
        }
        if (previewSlot == index) return Vector2.zero;
        var targetCard = CardAt(previewSlot, totalCount);
        if (targetCard == null || !targetCard.gameObject.activeInHierarchy) return Vector2.zero;
        var localDelta = card.transform.InverseTransformPoint(targetCard.transform.position);
        return new Vector2(localDelta.x, localDelta.y);
    }

    private void RenderGroup(
        List<SquarePortrait> cards,
        LayoutGroup container,
        IReadOnlyList<T> items,
        int startIndex,
        int count,
        T selected,
        Color teamColor)
    {
        if (container == null) return;
        while (cards.Count < count)
        {
            var slotIndex = cards.Count;
            var isOverflow = container == _overflowContainer;
            var card = UnityEngine.Object.Instantiate(_cardPrefab, container.transform);
            card.Configure(PortraitElements.Health | PortraitElements.Cost);
            if (_onHoldCard != null)
            {
                card.Button.HoldTime = _cardHoldTime;
                card.Button.OnHoldTriggered += () => _onHoldCard.Invoke((isOverflow ? _activeCapacity : 0) + slotIndex);
            }
            else
            {
                card.Button.enabled = false;
            }
            cards.Add(card);
        }
        for (var i = 0; i < cards.Count; i++)
        {
            var active = i < count;
            cards[i].gameObject.SetActive(active);
            if (!active) continue;
            var item = items[startIndex + i];
            cards[i].BindUnit(_unitIdOf(item), teamColor, hideZeroCost: true);
            cards[i].SetArmed(ReferenceEquals(item, selected));
        }
    }

    private void ToggleExpand()
    {
        _expanded = !_expanded;
        ApplyExpandState();
    }

    private void ApplyExpandState()
    {
        var showOverflow = _expanded && _wasOverflowing;
        if (_overflowPanel != null) _overflowPanel.SetActive(showOverflow);
        var expandRect = _expandButton != null ? (RectTransform)_expandButton.transform : null;
        var overflowRect = _overflowPanel != null ? (RectTransform)_overflowPanel.transform : null;
        PortraitRailUtil.PositionExpandButton(expandRect, overflowRect, showOverflow, ExpandsLeft, OverflowGap);
        if (_expandArrow != null)
        {
            var angle = showOverflow == ExpandsLeft ? -90f : 90f;
            _expandArrow.localRotation = Quaternion.Euler(0f, 0f, angle);
        }
    }
}
