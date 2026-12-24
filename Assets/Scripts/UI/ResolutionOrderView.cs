using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class ResolutionOrderView : StateView
{
    [SerializeField] private HorizontalLayoutGroup _container;
    [SerializeField] private SquarePortrait _iconPrefab;
    [SerializeField] private PortraitElements _iconElements = PortraitElements.Health;
    [SerializeField] private float _iconSize = 112f;
    [SerializeField] private float _slideSmoothTime = 0.15f;
    [SerializeField] private int _dragSortingOrder = 10;

    [SerializeField] private GridPalette _palette;
    [SerializeField] private bool _reorderable;
    [SerializeField] private ScrollRect _scroll;
    [SerializeField] private InteractableUI _scrollToStart;

    public SquarePortrait IconPrefab => _iconPrefab;
    public float IconSize => _iconSize;

    public event Action<IReadOnlyList<int>> Reordered;

    private sealed class Icon
    {
        public SquarePortrait Portrait;
        public Entity Entity;
        public float SlideVelocity;
        public bool Dragging;
        public Canvas DragCanvas;
        public RectTransform Rect => (RectTransform)Portrait.transform;
    }

    private readonly List<Icon> _icons = new();
    private readonly List<int> _shownUids = new();
    private bool _shownPreview;
    private bool _outlinesDirty;
    private bool _returning;
    private float _returnVelocity;
    private bool _isVertical;
    private RectTransform _contentRect;
    private float _layoutSpacing;
    private RectOffset _layoutPadding;

    protected override void OnGameStarted()
    {
        _contentRect = _container != null ? (RectTransform)_container.transform : _scroll.content;
        _layoutSpacing = _container != null ? _container.spacing : 12f;
        _layoutPadding = _container != null ? new RectOffset(_container.padding.left, _container.padding.right, _container.padding.top, _container.padding.bottom) : new RectOffset();

        _gridManager.Player.SelectionChanged += OnSelectionChanged;
        _gridManager.Renderer.Highlights.HighlightsChanged += MarkOutlinesDirty;
        _gridManager.Restarted += ForgetShown;
        _scroll.onValueChanged.AddListener(ShowScrollToStart);
        _scrollToStart.OnClickCompleted += ReturnToStart;
        ShowScrollToStart(_scroll.normalizedPosition);
        base.OnGameStarted();
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        _scroll.onValueChanged.RemoveListener(ShowScrollToStart);
        _scrollToStart.OnClickCompleted -= ReturnToStart;
        if (_gridManager == null) return;
        _gridManager.Restarted -= ForgetShown;
        if (_gridManager.Player == null) return;
        _gridManager.Player.SelectionChanged -= OnSelectionChanged;
        if (_gridManager.Renderer != null) _gridManager.Renderer.Highlights.HighlightsChanged -= MarkOutlinesDirty;
    }

    protected override void Render(GridState shown)
    {
        if (shown != null && shown.Definition.CardManaMode && !_isVertical)
        {
            SwitchToLeftVerticalLayout();
        }

        var entities = shown.ResolutionOrder.Entities;
        var parentTransform = _contentRect != null ? (Transform)_contentRect : _container.transform;

        while (_icons.Count < entities.Count)
        {
            var icon = new Icon { Portrait = Instantiate(_iconPrefab, parentTransform) };
            if (_iconSize > 0f)
            {
                icon.Rect.sizeDelta = new Vector2(_iconSize, _iconSize);
            }
            icon.Portrait.Configure(_iconElements);
            icon.Portrait.PlaceHealth(PortraitCorner.BottomRight);
            icon.Portrait.Button.OnClickCompleted += () => OnIconSelected(icon.Entity);
            if (_reorderable) AddDragRelay(icon);
            _icons.Add(icon);
        }

        var previewing = _gridManager.IsPreviewing;
        var previous = new List<int>(_shownUids);
        var baseline = previewing ? _gridManager.GridState.ResolutionOrder.Entities.Select(entity => entity.Uid).ToList() : previous;
        var snap = !previewing && _shownPreview;
        _shownUids.Clear();
        for (var i = 0; i < _icons.Count; i++)
        {
            var active = i < entities.Count;
            _icons[i].Portrait.gameObject.SetActive(active);
            if (!active) continue;
            var uid = entities[i].Uid;
            _shownUids.Add(uid);
            Bind(_icons[i], entities[i]);
            if (i < previous.Count && previous[i] == uid) continue;
            var from = snap ? -1 : baseline.IndexOf(uid);
            var offset = from < 0 || from == i ? 0f : (from - i) * Stride(_icons[i]);
            SlideFrom(_icons[i], _isVertical ? -offset : offset);
        }
        _shownPreview = previewing;
        RefreshOutlines();
    }

    private void SwitchToLeftVerticalLayout()
    {
        _isVertical = true;

        var unitsPanel = FindAncestorByName("UnitsPanel");
        if (unitsPanel != null)
        {
            unitsPanel.anchorMin = new Vector2(0f, 0f);
            unitsPanel.anchorMax = new Vector2(0f, 1f);
            unitsPanel.pivot = new Vector2(0f, 0.5f);
            unitsPanel.offsetMin = Vector2.zero;
            unitsPanel.offsetMax = new Vector2(144f, 0f);
        }

        if (_contentRect != null)
        {
            var hlg = _contentRect.GetComponent<HorizontalLayoutGroup>();
            if (hlg != null)
            {
                DestroyImmediate(hlg);
            }
            _layoutSpacing = 12f;
            _layoutPadding = new RectOffset(0, 0, 0, 0);
            var vlg = _contentRect.GetComponent<VerticalLayoutGroup>();
            if (vlg == null) vlg = _contentRect.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = _layoutPadding;
            vlg.spacing = _layoutSpacing;
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = false;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = false;
            vlg.childForceExpandHeight = false;

            var fitter = _contentRect.GetComponent<ContentSizeFitter>();
            if (fitter == null) fitter = _contentRect.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            _contentRect.anchorMin = new Vector2(0f, 1f);
            _contentRect.anchorMax = new Vector2(1f, 1f);
            _contentRect.pivot = new Vector2(0.5f, 1f);
            _contentRect.anchoredPosition = Vector2.zero;
            _contentRect.sizeDelta = new Vector2(0f, _contentRect.sizeDelta.y);
        }

        if (_scroll != null)
        {
            _scroll.horizontal = false;
            _scroll.vertical = true;
            _scroll.content.anchoredPosition = Vector2.zero;
        }

        if (_scrollToStart != null)
        {
            var btnRect = (RectTransform)_scrollToStart.transform;
            btnRect.anchorMin = new Vector2(0.5f, 1f);
            btnRect.anchorMax = new Vector2(0.5f, 1f);
            btnRect.pivot = new Vector2(0.5f, 1f);
            btnRect.anchoredPosition = Vector2.zero;
            btnRect.localRotation = Quaternion.Euler(0f, 0f, -90f);
        }

        ShowScrollToStart(_scroll != null ? _scroll.normalizedPosition : Vector2.zero);
    }

    private RectTransform FindAncestorByName(string targetName)
    {
        var current = transform;
        while (current != null)
        {
            if (current.name == targetName) return current as RectTransform;
            current = current.parent;
        }
        return null;
    }

    private void ForgetShown() => _shownUids.Clear();

    private void Bind(Icon icon, Entity entity)
    {
        icon.Entity = entity;
        var portrait = icon.Portrait;
        portrait.Init(IdRegistry<EntityAssets>.TryGet(entity.Id, out var assets) ? assets.Model2D : null);
        var hasHealth = entity.TryGetComponent<HealthComponent>(out var health);
        portrait.SetHealthVisible(hasHealth);
        if (!hasHealth) return;
        portrait.Health.SetHealthCount(health.Current);
        portrait.Health.SetOwner(entity, _gridManager.ViewerSide);
    }

    private void SlideFrom(Icon icon, float offset)
    {
        icon.Portrait.Visual.anchoredPosition = _isVertical ? new Vector2(0f, offset) : new Vector2(offset, 0f);
        icon.SlideVelocity = 0f;
    }

    private void AddDragRelay(Icon icon)
    {
        var relay = icon.Portrait.gameObject.AddComponent<DragRelay>();
        relay.Began += _ => BeginDrag(icon);
        relay.Moved += data => DragIcon(icon, data);
        relay.Ended += _ => EndDrag(icon);
    }

    private void BeginDrag(Icon icon)
    {
        icon.Dragging = true;
        icon.DragCanvas = icon.Portrait.gameObject.AddComponent<Canvas>();
        icon.DragCanvas.overrideSorting = true;
        icon.DragCanvas.sortingOrder = _dragSortingOrder;
    }

    private void DragIcon(Icon icon, PointerEventData data)
    {
        var container = _contentRect != null ? _contentRect : (RectTransform)_container.transform;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(container, data.position, data.pressEventCamera, out var local)) return;
        var rect = icon.Rect;
        var stride = Stride(icon);
        var from = _icons.IndexOf(icon);
        int to;
        if (_isVertical)
        {
            to = Mathf.Clamp(Mathf.RoundToInt((-local.y - _layoutPadding.top - rect.rect.height / 2f) / stride), 0, _shownUids.Count - 1);
        }
        else
        {
            to = Mathf.Clamp(Mathf.RoundToInt((local.x - _layoutPadding.left - rect.rect.width / 2f) / stride), 0, _shownUids.Count - 1);
        }
        if (to != from)
        {
            var step = to > from ? 1 : -1;
            var slideSign = _isVertical ? -step : step;
            for (var i = from + step; i != to + step; i += step) SlideFrom(_icons[i], slideSign * stride);
            _icons.RemoveAt(from);
            _icons.Insert(to, icon);
            var uid = _shownUids[from];
            _shownUids.RemoveAt(from);
            _shownUids.Insert(to, uid);
            rect.SetSiblingIndex(to);
            LayoutRebuilder.ForceRebuildLayoutImmediate(container);
        }
        icon.Portrait.Visual.anchoredPosition = _isVertical
            ? new Vector2(0f, local.y - rect.anchoredPosition.y)
            : new Vector2(local.x - rect.anchoredPosition.x, 0f);
    }

    private void EndDrag(Icon icon)
    {
        icon.Dragging = false;
        Destroy(icon.DragCanvas);
        SlideFrom(icon, _isVertical ? icon.Portrait.Visual.anchoredPosition.y : icon.Portrait.Visual.anchoredPosition.x);
        Reordered?.Invoke(new List<int>(_shownUids));
    }

    private float Stride(Icon icon)
    {
        var dim = _isVertical ? icon.Rect.rect.height : icon.Rect.rect.width;
        return dim + _layoutSpacing;
    }

    private void LateUpdate()
    {
        foreach (var icon in _icons) Slide(icon);
        ReturnScroll();
        if (!_outlinesDirty) return;
        _outlinesDirty = false;
        RefreshOutlines();
    }

    private const float SlideSettlePixels = 0.5f;

    private void Slide(Icon icon)
    {
        if (icon.Dragging) return;
        var visual = icon.Portrait.Visual;
        var current = _isVertical ? visual.anchoredPosition.y : visual.anchoredPosition.x;
        if (current == 0f) return;
        var next = Mathf.SmoothDamp(current, 0f, ref icon.SlideVelocity, _slideSmoothTime);
        if (Mathf.Abs(next) < SlideSettlePixels)
        {
            next = 0f;
            icon.SlideVelocity = 0f;
        }
        visual.anchoredPosition = _isVertical ? new Vector2(0f, next) : new Vector2(next, 0f);
    }

    private void ShowScrollToStart(Vector2 position)
    {
        if (_scrollToStart == null || _scroll == null) return;
        var scrolledPast = _isVertical
            ? _scroll.content.anchoredPosition.y > FirstIconEnd()
            : -_scroll.content.anchoredPosition.x > FirstIconEnd();
        _scrollToStart.gameObject.SetActive(scrolledPast);
    }

    private float FirstIconEnd()
    {
        if (_isVertical)
        {
            var height = _icons.Count > 0 ? _icons[0].Rect.rect.height : 0f;
            return _layoutPadding.top + height;
        }
        var width = _icons.Count > 0 ? _icons[0].Rect.rect.width : 0f;
        return _layoutPadding.left + width;
    }

    private void ReturnToStart()
    {
        _scroll.StopMovement();
        _returnVelocity = 0f;
        _returning = true;
    }

    private void ReturnScroll()
    {
        if (!_returning) return;
        var content = _scroll.content;
        var current = _isVertical ? content.anchoredPosition.y : content.anchoredPosition.x;
        var next = Mathf.SmoothDamp(current, 0f, ref _returnVelocity, _slideSmoothTime);
        if (Mathf.Abs(next) < SlideSettlePixels)
        {
            next = 0f;
            _returning = false;
        }
        content.anchoredPosition = _isVertical
            ? new Vector2(content.anchoredPosition.x, next)
            : new Vector2(next, content.anchoredPosition.y);
    }

    private void MarkOutlinesDirty() => _outlinesDirty = true;

    private void OnSelectionChanged(GridSource? selection) => _outlinesDirty = true;

    private void RefreshOutlines()
    {
        var selected = _gridManager.Player.CurrentSelection?.Entity;

        foreach (var icon in _icons)
        {
            if (!icon.Portrait.gameObject.activeSelf || icon.Entity == null) continue;
            var isSelected = selected != null && icon.Entity.Uid == selected.Uid;
            icon.Portrait.SetBorderOverride(isSelected ? _palette.UIColorFor(HighlightType.PositionSelected) : HighlightColor(icon.Entity));
        }
    }

    private Color? HighlightColor(Entity entity)
    {
        if (!_gridManager.Renderer.Highlights.TryGetHighlight(entity.Position, out var type)) return null;
        if (!SyncsToStrip(type)) return null;
        return _palette.UIColorFor(type);
    }

    private static bool SyncsToStrip(HighlightType type)
        => type is HighlightType.AvailableSources or HighlightType.EffectArea or HighlightType.ConfirmTarget;

    private void OnIconSelected(Entity entity)
    {
        var real = entity == null ? null : _gridManager.GridState.GetEntityByUid(entity.Uid);
        if (real == null) return;
        _gridManager.Player.OnPositionSelected(new GridSource(_gridManager.GridState, real.Position, real));
    }
}
