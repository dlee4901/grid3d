using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class TooltipStack : MonoBehaviour
{
    private const string UnitLinkPrefix = "unit:";
    private const float CardGap = 8f;

    private sealed class StackEntry
    {
        public GameObject Root;
        public Tooltip Tooltip;
        public CardItemView Card;
        public TooltipSide Side;

        public bool Contains(Vector2 screenPoint)
        {
            if (Tooltip != null) return Tooltip.Contains(screenPoint);
            if (Card != null) return RectTransformUtility.RectangleContainsScreenPoint(Card.VisualRect, screenPoint, null);
            return false;
        }

        public bool TryGetLink(Vector2 screenPoint, out string id, out TooltipContent content, out Rect bounds)
        {
            if (Tooltip != null && Tooltip.TryGetLink(screenPoint, out id, out bounds))
            {
                if (Tooltip.Content.Links.TryGetValue(id, out content)) return true;
            }
            if (Card != null && Card.TryGetKeywordAt(screenPoint, out content, out bounds))
            {
                id = !string.IsNullOrEmpty(content.EntityCardUnitId) ? $"{UnitLinkPrefix}{content.EntityCardUnitId}" : "";
                return true;
            }
            id = null;
            content = null;
            bounds = default;
            return false;
        }
    }

    [SerializeField] private Tooltip _tooltipPrefab;
    [SerializeField] private float _linkHoldTime = 0.3f;

    private readonly List<StackEntry> _open = new();
    private Object _owner;
    private RectTransform _rootSource;
    private StackEntry _heldEntry;
    private string _heldLinkId;
    private TooltipContent _heldLinkContent;
    private Rect _heldLinkBounds;
    private float _heldAt;

    private GridManager _gridManager;
    private TMP_FontAsset _font;
    private SquarePortrait _portraitPrefab;

    public event System.Action Closed;
    public event System.Action<string> EntityLinkHeld;
    public Sprite DelaySprite => _tooltipPrefab != null ? _tooltipPrefab.DelaySprite : null;

    public void OpenRoot(Object owner, TooltipContent content, RectTransform source, TooltipSide side)
    {
        OpenRoot(owner, content, source, VisibleRect(source), side);
    }

    public void OpenRoot(Object owner, TooltipContent content, RectTransform source, Rect anchor, TooltipSide side)
    {
        CloseFrom(0);
        _owner = owner;
        _rootSource = source;
        Open(content, anchor, side);
    }

    public bool IsOpenFor(Object owner, RectTransform source)
        => _open.Count > 0 && _owner == owner && ReferenceEquals(_rootSource, source);

    public bool IsOpenFor(Object owner)
        => _open.Count > 0 && _owner == owner;

    public bool ContainsPoint(Vector2 screenPoint)
    {
        for (var i = 0; i < _open.Count; i++)
        {
            if (_open[i].Contains(screenPoint)) return true;
        }
        return false;
    }

    public void Close(Object owner)
    {
        if (_open.Count > 0 && _owner == owner) CloseFrom(0);
    }

    private void Open(TooltipContent content, Rect anchor, TooltipSide side)
    {
        transform.SetAsLastSibling();
        if (!string.IsNullOrEmpty(content.EntityCardUnitId) && TryOpenEntityCard(content.EntityCardUnitId, anchor, side))
        {
            return;
        }
        var tooltip = Instantiate(_tooltipPrefab, transform);
        _open.Add(new StackEntry
        {
            Root = tooltip.gameObject,
            Tooltip = tooltip,
            Side = side
        });
        tooltip.Show(content, anchor, side);
    }

    private bool TryOpenEntityCard(string unitId, Rect anchor, TooltipSide side)
    {
        if (!IdRegistry<EntityConfig>.TryGet(unitId, out _)) return false;
        ResolveCardDependencies();
        if (_gridManager == null || !_gridManager.IsGameStarted || _gridManager.GridState == null) return false;

        var state = _gridManager.GridState;
        var teamColor = UIPalette.Active != null
            ? UIPalette.Active.TeamColorForSide(state.Definition.SideOf(_gridManager.LocalSeat), _gridManager.ViewerSide)
            : Color.white;

        var card = CardItemView.Create(transform, _font, _portraitPrefab, CardItemView.DefaultPortraitSize);
        card.RootRect.anchorMin = new Vector2(0f, 1f);
        card.RootRect.anchorMax = new Vector2(0f, 1f);
        card.RootRect.pivot = new Vector2(0f, 1f);
        card.BindUnit(unitId, state, teamColor);
        card.FitSlotToFullHeight();
        card.SetVisualState(playable: false, mulliganReplace: false, hidden: false);
        PlaceCard(card.RootRect, anchor, side);

        _open.Add(new StackEntry
        {
            Root = card.gameObject,
            Card = card,
            Side = side
        });
        return true;
    }

    private void PlaceCard(RectTransform cardRect, Rect anchor, TooltipSide side)
    {
        var canvas = GetComponentInParent<Canvas>();
        var scale = canvas != null && canvas.rootCanvas != null ? canvas.rootCanvas.scaleFactor : 1f;
        var size = cardRect.rect.size * scale;
        var gap = CardGap * scale;

        Vector2 topLeft;
        switch (side)
        {
            case TooltipSide.Right:
                topLeft = new Vector2(anchor.xMax + gap, anchor.yMax);
                if (topLeft.x + size.x > Screen.width)
                {
                    topLeft.x = anchor.xMin - gap - size.x;
                }
                break;
            case TooltipSide.RightBottom:
                topLeft = new Vector2(anchor.xMax + gap, anchor.yMin + size.y);
                if (topLeft.x + size.x > Screen.width)
                {
                    topLeft.x = anchor.xMin - gap - size.x;
                }
                break;
            case TooltipSide.Left:
                topLeft = new Vector2(anchor.xMin - gap - size.x, anchor.yMax);
                if (topLeft.x < 0f)
                {
                    topLeft.x = anchor.xMax + gap;
                }
                break;
            case TooltipSide.Above:
                topLeft = new Vector2(anchor.xMin, anchor.yMax + gap + size.y);
                if (topLeft.y > Screen.height)
                {
                    topLeft = new Vector2(anchor.xMax + gap, anchor.yMax);
                    if (topLeft.x + size.x > Screen.width)
                    {
                        topLeft.x = anchor.xMin - gap - size.x;
                    }
                }
                break;
            default:
                topLeft = new Vector2(anchor.xMin, anchor.yMin - gap);
                break;
        }

        if (side is TooltipSide.Right or TooltipSide.Left && topLeft.y - size.y < 0f)
        {
            topLeft.y = anchor.yMin + size.y;
        }
        topLeft.x = Mathf.Clamp(topLeft.x, 0f, Mathf.Max(0f, Screen.width - size.x));
        topLeft.y = Mathf.Clamp(topLeft.y, Mathf.Min(size.y, Screen.height), Screen.height);
        cardRect.position = topLeft;
    }

    private void ResolveCardDependencies()
    {
        if (_gridManager == null)
        {
            _gridManager = FindAnyObjectByType<GridManager>();
        }
        if (_font == null)
        {
            var canvas = GetComponentInParent<Canvas>();
            if (canvas != null)
            {
                var existing = canvas.rootCanvas.GetComponentInChildren<TMP_Text>(true);
                if (existing != null && existing.font != null) _font = existing.font;
            }
            if (_font == null) _font = TMP_Settings.defaultFontAsset;
        }
        if (_portraitPrefab == null)
        {
            var orderView = FindAnyObjectByType<ResolutionOrderView>(FindObjectsInactive.Include);
            if (orderView != null) _portraitPrefab = orderView.IconPrefab;
        }
    }

    private void OnLinkPressed(StackEntry parent, TooltipContent content, Rect anchor)
    {
        if (content == null) return;
        if (MatchesRootSource(content))
        {
            CloseFrom(0);
            return;
        }
        for (var i = 0; i < _open.Count; i++)
        {
            if (MatchesContent(_open[i], content))
            {
                CloseFrom(i + 1);
                return;
            }
        }
        CloseFrom(_open.IndexOf(parent) + 1);
        Open(content, anchor, parent.Side);
    }

    private bool MatchesRootSource(TooltipContent content)
    {
        if (_rootSource == null || string.IsNullOrEmpty(content.EntityCardUnitId)) return false;
        var rootCard = _rootSource.GetComponentInParent<CardItemView>();
        return rootCard != null && rootCard.UnitId == content.EntityCardUnitId;
    }

    private static bool MatchesContent(StackEntry entry, TooltipContent content)
    {
        if (!string.IsNullOrEmpty(content.EntityCardUnitId))
        {
            if (entry.Card != null && entry.Card.UnitId == content.EntityCardUnitId) return true;
            if (entry.Tooltip != null
                && entry.Tooltip.Content != null
                && entry.Tooltip.Content.EntityCardUnitId == content.EntityCardUnitId)
            {
                return true;
            }
            return false;
        }
        if (entry.Tooltip == null || entry.Tooltip.Content == null) return false;
        return entry.Tooltip.Content.Title == content.Title
            && entry.Tooltip.Content.Body == content.Body;
    }

    private void Update()
    {
        if (_open.Count == 0)
        {
            ClearHold();
            return;
        }
        var pointer = Pointer.current;
        if (pointer == null) return;
        var position = pointer.position.ReadValue();

        if (_heldLinkId != null)
        {
            if (!pointer.press.isPressed)
            {
                var entry = _heldEntry;
                var content = _heldLinkContent;
                var bounds = _heldLinkBounds;
                ClearHold();
                if (entry != null && _open.Contains(entry))
                {
                    OnLinkPressed(entry, content, bounds);
                }
                return;
            }
            if (_heldEntry == null
                || !_open.Contains(_heldEntry)
                || !_heldEntry.TryGetLink(position, out var activeId, out _, out _)
                || activeId != _heldLinkId)
            {
                ClearHold();
                return;
            }
            if (Time.unscaledTime - _heldAt >= _linkHoldTime)
            {
                var unitId = _heldLinkId.Substring(UnitLinkPrefix.Length);
                ClearHold();
                EntityLinkHeld?.Invoke(unitId);
            }
            return;
        }

        if (!pointer.press.wasPressedThisFrame) return;
        var deepest = -1;
        for (var i = _open.Count - 1; i >= 0; i--)
        {
            if (!_open[i].Contains(position)) continue;
            deepest = i;
            break;
        }
        CloseFrom(Mathf.Max(1, deepest + 1));
        if (deepest < 0 || !_open[deepest].TryGetLink(position, out var id, out var linkContent, out var linkBounds)) return;
        if (_open[deepest].Tooltip != null && id.StartsWith(UnitLinkPrefix) && EntityLinkHeld != null)
        {
            _heldEntry = _open[deepest];
            _heldLinkId = id;
            _heldLinkContent = linkContent;
            _heldLinkBounds = linkBounds;
            _heldAt = Time.unscaledTime;
            return;
        }
        OnLinkPressed(_open[deepest], linkContent, linkBounds);
    }

    private void ClearHold()
    {
        _heldEntry = null;
        _heldLinkId = null;
        _heldLinkContent = null;
        _heldLinkBounds = default;
    }

    private void CloseFrom(int index)
    {
        ClearHold();
        var hadOpen = _open.Count > 0;
        for (var i = _open.Count - 1; i >= index; i--)
        {
            if (_open[i].Root != null) Destroy(_open[i].Root);
            _open.RemoveAt(i);
        }
        if (_open.Count > 0) return;
        _owner = null;
        _rootSource = null;
        if (hadOpen) Closed?.Invoke();
    }

    private static Rect VisibleRect(RectTransform source)
    {
        if (source.TryGetComponent<SquarePortrait>(out var portrait)) return portrait.TooltipAnchor;
        var corners = new Vector3[4];
        var min = new Vector2(float.MaxValue, float.MaxValue);
        var max = new Vector2(float.MinValue, float.MinValue);
        foreach (var graphic in source.GetComponentsInChildren<Graphic>())
        {
            if (!graphic.enabled || graphic.color.a <= 0f) continue;
            graphic.rectTransform.GetWorldCorners(corners);
            min = Vector2.Min(min, corners[0]);
            max = Vector2.Max(max, corners[2]);
        }
        if (min.x > max.x)
        {
            source.GetWorldCorners(corners);
            min = corners[0];
            max = corners[2];
        }
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }
}
