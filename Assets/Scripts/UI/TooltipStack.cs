using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class TooltipStack : MonoBehaviour
{
    private const string UnitLinkPrefix = "unit:";

    [SerializeField] private Tooltip _tooltipPrefab;
    [SerializeField] private float _linkHoldTime = 0.3f;

    private readonly List<Tooltip> _open = new();
    private Object _owner;
    private RectTransform _rootSource;
    private Tooltip _heldTooltip;
    private string _heldLinkId;
    private Rect _heldLinkBounds;
    private float _heldAt;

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
        var tooltip = Instantiate(_tooltipPrefab, transform);
        _open.Add(tooltip);
        tooltip.Show(content, anchor, side);
    }

    private void OnLinkPressed(Tooltip parent, string link, Rect anchor)
    {
        if (!parent.Content.Links.TryGetValue(link, out var content)) return;
        CloseFrom(_open.IndexOf(parent) + 1);
        Open(content, anchor, parent.Side);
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
                var tooltip = _heldTooltip;
                var linkId = _heldLinkId;
                var bounds = _heldLinkBounds;
                ClearHold();
                if (tooltip != null && _open.Contains(tooltip))
                {
                    OnLinkPressed(tooltip, linkId, bounds);
                }
                return;
            }
            if (_heldTooltip == null
                || !_open.Contains(_heldTooltip)
                || !_heldTooltip.TryGetLink(position, out var activeId, out _)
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
        if (deepest < 0 || !_open[deepest].TryGetLink(position, out var id, out var linkBounds)) return;
        if (id.StartsWith(UnitLinkPrefix) && EntityLinkHeld != null)
        {
            _heldTooltip = _open[deepest];
            _heldLinkId = id;
            _heldLinkBounds = linkBounds;
            _heldAt = Time.unscaledTime;
            return;
        }
        OnLinkPressed(_open[deepest], id, linkBounds);
    }

    private void ClearHold()
    {
        _heldTooltip = null;
        _heldLinkId = null;
        _heldLinkBounds = default;
    }

    private void CloseFrom(int index)
    {
        ClearHold();
        var hadOpen = _open.Count > 0;
        for (var i = _open.Count - 1; i >= index; i--)
        {
            Destroy(_open[i].gameObject);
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
