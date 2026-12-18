using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public sealed class TeamListRail<T> where T : class
{
    private sealed class Column
    {
        public GameObject Panel;
        public LayoutGroup Container;
        public readonly List<SquarePortrait> Cards = new();
    }

    private sealed class PortalState
    {
        public SquarePortrait Proxy;
        public T Item;
        public T DisplayedItem;
        public int SourceIndex = -1;
        public int TargetIndex = -1;
    }

    private const float OverflowColumnGap = 8f;

    private readonly LayoutGroup _container;
    private readonly LayoutGroup _overflowContainer;
    private readonly GameObject _overflowPanel;
    private readonly InteractableUI _expandButton;
    private readonly RectTransform _expandArrow;
    private readonly SquarePortrait _cardPrefab;
    private readonly int _backupCapacity;
    private readonly float _cardHoldTime;
    private readonly float _slideSmoothTime;
    private readonly Func<T, string> _unitIdOf;
    private readonly Action<int> _onHoldCard;

    private readonly List<Column> _columns = new();
    private readonly Dictionary<SquarePortrait, Vector2> _slideVelocities = new();
    private readonly Dictionary<int, PortalState> _portals = new();

    private int _activeCapacity;
    private int _activeOverflowColumns;
    private bool _expanded;
    private int _previousCount;

    public TeamListRail(
        LayoutGroup container,
        LayoutGroup overflowContainer,
        GameObject overflowPanel,
        InteractableUI expandButton,
        RectTransform expandArrow,
        SquarePortrait cardPrefab,
        int backupCapacity,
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
        _backupCapacity = Mathf.Max(1, backupCapacity);
        _activeCapacity = _backupCapacity;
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
        _columns.Clear();
        if (_container != null)
        {
            _columns.Add(new Column
            {
                Panel = _container.gameObject,
                Container = _container
            });
            if (_overflowPanel != null && _overflowContainer != null)
            {
                _columns.Add(new Column
                {
                    Panel = _overflowPanel,
                    Container = _overflowContainer
                });
            }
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
        _expanded = false;
    }

    public void Refresh(IReadOnlyList<T> items, int activeCapacity, T selected, Color teamColor)
    {
        if (_columns.Count == 0) return;
        _activeCapacity = Mathf.Max(1, activeCapacity);
        var rail = _container != null ? _container.transform.parent as RectTransform : null;
        PortraitRailUtil.ResizeRailHeight(rail, _container, _activeCapacity);
        if (_overflowPanel == null || _overflowContainer == null)
        {
            _activeOverflowColumns = 0;
            RenderColumn(_columns[0], 0, items, 0, items.Count, selected, teamColor);
            _previousCount = items.Count;
            if (_expandButton != null) _expandButton.gameObject.SetActive(false);
            ApplyExpandState();
            return;
        }
        var overflowCount = Mathf.Max(0, items.Count - _activeCapacity);
        var overflowColumns = overflowCount > 0 ? (overflowCount + _backupCapacity - 1) / _backupCapacity : 0;
        EnsureColumns(1 + overflowColumns);
        _activeOverflowColumns = overflowColumns;
        for (var c = 0; c < _columns.Count; c++)
        {
            var startIndex = ColumnStartIndex(c);
            var count = Mathf.Clamp(items.Count - startIndex, 0, ColumnCapacity(c));
            RenderColumn(_columns[c], c, items, startIndex, count, selected, teamColor);
        }
        if (overflowCount > 0 && items.Count > _previousCount) _expanded = true;
        if (overflowCount == 0) _expanded = false;
        _previousCount = items.Count;
        if (_expandButton != null) _expandButton.gameObject.SetActive(overflowCount > 0);
        ApplyExpandState();
    }

    public SquarePortrait CardAt(int index, int totalCount)
    {
        if (index < 0 || index >= totalCount || _columns.Count == 0) return null;
        if (_columns.Count == 1)
        {
            var mainCards = _columns[0].Cards;
            if (index >= mainCards.Count) return null;
            return mainCards[index];
        }
        var col = ColumnOf(index);
        var slot = index - ColumnStartIndex(col);
        if (col < 0 || col >= _columns.Count) return null;
        var cards = _columns[col].Cards;
        if (slot < 0 || slot >= cards.Count) return null;
        return cards[slot];
    }

    public bool IsPointerOver(Vector2 screenPoint)
    {
        foreach (var column in _columns)
        {
            if (column.Panel == null || !column.Panel.activeInHierarchy) continue;
            if (RectTransformUtility.RectangleContainsScreenPoint((RectTransform)column.Panel.transform, screenPoint))
            {
                return true;
            }
        }
        return false;
    }

    public int DropIndex(int fromIndex, int totalCount, Vector2 screenPoint)
    {
        var targetColumn = 0;
        for (var c = 1; c < _columns.Count; c++)
        {
            var panel = _columns[c].Panel;
            if (panel == null || !panel.activeInHierarchy) continue;
            if (!RectTransformUtility.RectangleContainsScreenPoint((RectTransform)panel.transform, screenPoint)) continue;
            targetColumn = c;
            break;
        }
        var cards = _columns[targetColumn].Cards;
        var baseIndex = Mathf.Min(ColumnStartIndex(targetColumn), totalCount);
        return PortraitRailUtil.DropIndexInColumn(cards, baseIndex, fromIndex, totalCount, screenPoint);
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
        var active = new Dictionary<T, (Vector3 Pos, int TargetCol)>();
        foreach (var portal in _portals.Values)
        {
            if (portal.Item == null || portal.Proxy == null) continue;
            if (!portal.Proxy.gameObject.activeSelf || portal.Proxy.Visual == null) continue;
            active[portal.Item] = (portal.Proxy.Visual.position, ColumnOf(portal.TargetIndex));
        }
        return active;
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
            var currentCol = ColumnOf(i);
            Vector3 previousWorldPos;
            if (activePortals != null && activePortals.TryGetValue(item, out var portal) && portal.TargetCol == currentCol)
            {
                previousWorldPos = portal.Pos;
            }
            else
            {
                if (!ReferenceEquals(item, draggedItem) && previousIndices != null && previousIndices.TryGetValue(item, out var oldIndex))
                {
                    var oldCol = ColumnOf(oldIndex);
                    if (oldCol != currentCol)
                    {
                        var stride = PortalStride();
                        if (stride > 0f)
                        {
                            card.Visual.anchoredPosition = new Vector2(0f, currentCol > oldCol ? stride : -stride);
                        }
                        continue;
                    }
                }
                if (!previousPositions.TryGetValue(item, out previousWorldPos)) continue;
            }
            var localDelta = card.transform.InverseTransformPoint(previousWorldPos);
            var offset = new Vector2(localDelta.x, localDelta.y);
            if (offset.sqrMagnitude < settleSq) continue;
            card.Visual.anchoredPosition = offset;
        }
    }

    public void ResetSlide()
    {
        _slideVelocities.Clear();
        ClearPortalProxies();
        foreach (var column in _columns)
        {
            foreach (var card in column.Cards)
            {
                if (card == null || card.Visual == null) continue;
                card.Visual.anchoredPosition = Vector2.zero;
            }
        }
    }

    public void ClearPortalProxies()
    {
        foreach (var portal in _portals.Values)
        {
            ClearPortalState(portal);
        }
    }

    public void UpdateSlide(IReadOnlyList<T> items, int fromIndex, int dragPreviewIndex, T selected, Color teamColor)
    {
        if (_container == null) return;
        UpdatePortalAssignments(items, fromIndex, dragPreviewIndex);
        for (var i = 0; i < items.Count; i++)
        {
            var card = CardAt(i, items.Count);
            if (card == null || card.Visual == null || !card.gameObject.activeInHierarchy) continue;
            var targetOffset = SlideTargetOffset(i, fromIndex, dragPreviewIndex, items.Count, card);
            PortraitRailUtil.StepCardSlide(card, targetOffset, _slideVelocities, _slideSmoothTime);
        }
        UpdatePortalProxies(items.Count, fromIndex, dragPreviewIndex, selected, teamColor);
    }

    private bool ExpandsLeft => _overflowPanel != null && ((RectTransform)_overflowPanel.transform).anchorMin.x < 0.5f;

    private void EnsureColumns(int totalColumns)
    {
        if (_overflowPanel == null || _overflowContainer == null) return;
        var templateRect = (RectTransform)_overflowPanel.transform;
        var baseX = templateRect.anchoredPosition.x;
        var strideX = templateRect.sizeDelta.x + OverflowColumnGap;
        var stepX = ExpandsLeft ? -strideX : strideX;
        while (_columns.Count < totalColumns)
        {
            var colIndex = _columns.Count;
            var panel = UnityEngine.Object.Instantiate(_overflowPanel, templateRect.parent);
            panel.name = $"OverflowPanel_{colIndex}";
            var panelRect = (RectTransform)panel.transform;
            panelRect.anchoredPosition = new Vector2(baseX + (colIndex - 1) * stepX, templateRect.anchoredPosition.y);
            var container = panel.GetComponentInChildren<LayoutGroup>(true);
            if (container != null)
            {
                for (var i = container.transform.childCount - 1; i >= 0; i--)
                {
                    var child = container.transform.GetChild(i);
                    child.SetParent(null);
                    UnityEngine.Object.Destroy(child.gameObject);
                }
            }
            panel.SetActive(false);
            _columns.Add(new Column
            {
                Panel = panel,
                Container = container
            });
        }
    }

    private int ColumnStartIndex(int column)
    {
        if (column <= 0) return 0;
        return _activeCapacity + (column - 1) * _backupCapacity;
    }

    private int ColumnCapacity(int column) => column <= 0 ? _activeCapacity : _backupCapacity;

    private int ColumnOf(int index)
    {
        if (_columns.Count <= 1) return 0;
        if (index < _activeCapacity) return 0;
        return 1 + (index - _activeCapacity) / _backupCapacity;
    }

    private float PortalStride()
    {
        if (_container is not GridLayoutGroup mainGrid) return 0f;
        var overflowTop = _overflowContainer is GridLayoutGroup overflowGrid
            ? overflowGrid.padding.top
            : mainGrid.padding.top;
        return mainGrid.cellSize.y + mainGrid.padding.bottom + overflowTop;
    }

    private static void ClearPortalState(PortalState portal)
    {
        portal.Item = null;
        portal.DisplayedItem = null;
        portal.SourceIndex = -1;
        portal.TargetIndex = -1;
        if (portal.Proxy != null) portal.Proxy.gameObject.SetActive(false);
    }

    private void UpdatePortalAssignments(IReadOnlyList<T> items, int fromIndex, int dragPreviewIndex)
    {
        if (_columns.Count <= 1 || dragPreviewIndex < 0 || fromIndex < 0) return;
        var fromCol = ColumnOf(fromIndex);
        var toCol = ColumnOf(dragPreviewIndex);
        if (fromCol == toCol) return;
        if (dragPreviewIndex > fromIndex)
        {
            for (var b = fromCol; b < toCol; b++)
            {
                var sourceIndex = ColumnStartIndex(b + 1);
                var targetIndex = sourceIndex - 1;
                if (sourceIndex >= items.Count) continue;
                AssignPortal(b, sourceIndex, targetIndex, items[sourceIndex]);
            }
            return;
        }
        for (var b = toCol; b < fromCol; b++)
        {
            var sourceIndex = ColumnStartIndex(b + 1) - 1;
            var targetIndex = sourceIndex + 1;
            if (sourceIndex >= items.Count || targetIndex >= items.Count) continue;
            AssignPortal(b, sourceIndex, targetIndex, items[sourceIndex]);
        }
    }

    private void AssignPortal(int boundary, int sourceIndex, int targetIndex, T item)
    {
        if (!_portals.TryGetValue(boundary, out var portal))
        {
            portal = new PortalState();
            _portals[boundary] = portal;
        }
        portal.SourceIndex = sourceIndex;
        portal.TargetIndex = targetIndex;
        portal.Item = item;
    }

    private void UpdatePortalProxies(int totalCount, int fromIndex, int dragPreviewIndex, T selected, Color teamColor)
    {
        foreach (var portal in _portals.Values)
        {
            UpdatePortalProxy(portal, totalCount, fromIndex, dragPreviewIndex, selected, teamColor);
        }
    }

    private void UpdatePortalProxy(PortalState portal, int totalCount, int fromIndex, int dragPreviewIndex, T selected, Color teamColor)
    {
        if (portal.Item == null || portal.SourceIndex < 0 || portal.TargetIndex < 0)
        {
            if (portal.Proxy != null) portal.Proxy.gameObject.SetActive(false);
            return;
        }
        var sourceCard = CardAt(portal.SourceIndex, totalCount);
        var targetCard = CardAt(portal.TargetIndex, totalCount);
        if (sourceCard == null || sourceCard.Visual == null || !sourceCard.gameObject.activeInHierarchy
            || targetCard == null || !targetCard.gameObject.activeInHierarchy)
        {
            ClearPortalState(portal);
            return;
        }
        var realY = sourceCard.Visual.anchoredPosition.y;
        if (Mathf.Abs(realY) < PortraitRailUtil.SlideSettlePixels)
        {
            var targetOffset = SlideTargetOffset(portal.SourceIndex, fromIndex, dragPreviewIndex, totalCount, sourceCard);
            if (targetOffset == Vector2.zero)
            {
                ClearPortalState(portal);
                return;
            }
            if (portal.Proxy != null) portal.Proxy.gameObject.SetActive(false);
            return;
        }
        EnsurePortalProxy(portal, portal.Item, selected, teamColor);
        var sourceCol = ColumnOf(portal.SourceIndex);
        var targetCol = ColumnOf(portal.TargetIndex);
        if (targetCol < 0 || targetCol >= _columns.Count || _columns[targetCol].Container == null)
        {
            ClearPortalState(portal);
            return;
        }
        var targetContainer = _columns[targetCol].Container;
        var proxyRect = (RectTransform)portal.Proxy.transform;
        if (proxyRect.parent != targetContainer.transform)
        {
            proxyRect.SetParent(targetContainer.transform, false);
        }
        var targetRect = (RectTransform)targetCard.transform;
        proxyRect.anchorMin = targetRect.anchorMin;
        proxyRect.anchorMax = targetRect.anchorMax;
        proxyRect.pivot = targetRect.pivot;
        proxyRect.sizeDelta = targetRect.sizeDelta;
        proxyRect.anchoredPosition = targetRect.anchoredPosition;
        proxyRect.SetAsLastSibling();
        var stride = PortalStride();
        var proxyY = targetCol > sourceCol ? realY + stride : realY - stride;
        portal.Proxy.Visual.anchoredPosition = new Vector2(0f, proxyY);
        portal.Proxy.gameObject.SetActive(true);
    }

    private void EnsurePortalProxy(PortalState portal, T item, T selected, Color teamColor)
    {
        if (portal.Proxy == null)
        {
            portal.Proxy = UnityEngine.Object.Instantiate(_cardPrefab, _container.transform);
            var layout = portal.Proxy.gameObject.AddComponent<LayoutElement>();
            layout.ignoreLayout = true;
            var group = portal.Proxy.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            portal.Proxy.Configure(PortraitElements.Health | PortraitElements.Cost);
            portal.Proxy.Button.enabled = false;
        }
        if (ReferenceEquals(portal.DisplayedItem, item)) return;
        portal.DisplayedItem = item;
        portal.Proxy.BindUnit(_unitIdOf(item), teamColor, hideZeroCost: true);
        portal.Proxy.SetArmed(ReferenceEquals(item, selected));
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
        var sourceCol = ColumnOf(index);
        var targetCol = ColumnOf(previewSlot);
        if (sourceCol != targetCol)
        {
            var stride = PortalStride();
            return new Vector2(0f, targetCol > sourceCol ? -stride : stride);
        }
        var targetCard = CardAt(previewSlot, totalCount);
        if (targetCard == null || !targetCard.gameObject.activeInHierarchy) return Vector2.zero;
        var localDelta = card.transform.InverseTransformPoint(targetCard.transform.position);
        return new Vector2(localDelta.x, localDelta.y);
    }

    private void RenderColumn(
        Column column,
        int columnIndex,
        IReadOnlyList<T> items,
        int startIndex,
        int count,
        T selected,
        Color teamColor)
    {
        if (column.Container == null) return;
        var cards = column.Cards;
        while (cards.Count < count)
        {
            var slotIndex = cards.Count;
            var card = UnityEngine.Object.Instantiate(_cardPrefab, column.Container.transform);
            card.Configure(PortraitElements.Health | PortraitElements.Cost);
            if (_onHoldCard != null)
            {
                card.Button.HoldTime = _cardHoldTime;
                var cardColumn = columnIndex;
                var cardSlot = slotIndex;
                card.Button.OnHoldTriggered += () => _onHoldCard.Invoke(ColumnStartIndex(cardColumn) + cardSlot);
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
        for (var i = 1; i < _columns.Count; i++)
        {
            var panel = _columns[i].Panel;
            if (panel == null) continue;
            panel.SetActive(_expanded && i <= _activeOverflowColumns);
        }
        if (_expandArrow != null)
        {
            var angle = _expanded == ExpandsLeft ? -90f : 90f;
            _expandArrow.localRotation = Quaternion.Euler(0f, 0f, angle);
        }
    }
}
