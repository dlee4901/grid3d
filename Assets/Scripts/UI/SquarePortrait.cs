using System;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

[Flags]
public enum PortraitElements
{
    None = 0,
    Health = 1,
    Cost = 4,
    Counter = 8,
    Cooldown = 16,
}

public enum PortraitCorner { TopLeft, TopRight, BottomLeft, BottomRight }

public class SquarePortrait : LoggableBehaviour
{
    [SerializeField] private PortraitElements _elements = PortraitElements.Cost;
    [SerializeField] private InteractableUI _button;
    [SerializeField] private RectTransform _visual;
    [SerializeField] private Image _portrait;
    [SerializeField] private Image _border;
    [SerializeField] private Health _health;
    [SerializeField] private bool _useHealthPips;
    [FormerlySerializedAs("_topCounter")] [SerializeField] private Counter _counter;
    [SerializeField] private GameObject _cooldown;
    [SerializeField] private TMP_Text _cooldownText;

    private bool _portraitOffsetsCaptured;
    private Vector2 _defaultPortraitOffsetMin;
    private Vector2 _defaultPortraitOffsetMax;

    public InteractableUI Button => _button;
    public RectTransform Visual => _visual;
    public Health Health => _health;
    public Image Image => _portrait;

    public bool UseHealthPips
    {
        get => _useHealthPips;
        set
        {
            if (_useHealthPips == value) return;
            _useHealthPips = value;
            ApplyHealthStyle();
        }
    }

    private void Awake() => ApplyHealthStyle();

    private void OnValidate()
    {
        if (Application.isPlaying) ApplyHealthStyle();
    }

    private void ApplyHealthStyle()
    {
        if (_health == null) return;
        _health.SetUsePips(_useHealthPips);
        _health.SetAlignPipsLeft(true);
    }

    public Rect TooltipAnchor
    {
        get
        {
            var rect = (RectTransform)transform;
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            var counter = (RectTransform)_counter.transform;
            var reachX = Mathf.Max(0f, counter.anchoredPosition.x * Outward(counter.anchorMin.x)) * rect.lossyScale.x;
            return Rect.MinMaxRect(corners[0].x - reachX, corners[0].y, corners[2].x + reachX, corners[2].y);
        }
    }

    public void Configure(PortraitElements elements) => _elements = elements;

    public void PlaceCounter(PortraitCorner corner) => Place((RectTransform)_counter.transform, corner);

    public void PlaceHealth(PortraitCorner corner) => Place((RectTransform)_health.transform, corner);

    public void Init(Sprite sprite)
    {
        SetImage(sprite);
        SetImageColor(Color.white);
        SetHealthVisible(false);
        SetCost(null);
        SetCount(null);
        SetCooldown(null);
    }

    public void BindUnit(string unitId, Color teamColor, bool hideZeroCost = false)
    {
        Sprite sprite = null;
        if (IdRegistry<EntityAssets>.TryGet(unitId, out var assets)) sprite = assets.Model2D;
        Init(sprite);
        if (!IdRegistry<EntityConfig>.TryGet(unitId, out var config)) return;
        if (Shows(PortraitElements.Cost))
        {
            int? cost = hideZeroCost && config.Cost <= 0 ? null : config.Cost;
            SetCost(cost);
        }
        var hasHealth = config.Health > 0;
        SetHealthVisible(hasHealth);
        if (hasHealth)
        {
            _health.SetHealthCount(config.Health);
            _health.SetTeamColor(teamColor);
        }
    }

    public void SetVisible(bool visible, bool toggleRaycasts = true)
    {
        var group = GetComponent<CanvasGroup>();
        if (group == null)
        {
            if (visible) return;
            group = gameObject.AddComponent<CanvasGroup>();
        }
        group.alpha = visible ? 1f : 0f;
        if (toggleRaycasts)
        {
            group.blocksRaycasts = visible;
            group.interactable = visible;
        }
    }

    public void SetImage(Sprite sprite) => _portrait.sprite = sprite;

    public void SetImageColor(Color color) => _portrait.color = color;

    public void SetHealthVisible(bool visible)
    {
        ApplyHealthStyle();
        _health.gameObject.SetActive(Shows(PortraitElements.Health) && visible);
    }

    public void SetCost(int? cost) => SetBadge(_counter, PortraitElements.Cost, CounterStyle.Cost, cost);

    public void SetCount(int? count, bool signed = false)
    {
        var visible = Shows(PortraitElements.Counter) && count.HasValue;
        _counter.gameObject.SetActive(visible);
        if (!visible) return;
        _counter.SetStyle(CounterStyle.Default);
        if (signed && count.Value > 0) _counter.SetText($"+{count.Value}");
        else _counter.SetValue(count.Value);
    }

    public void SetCooldownCounter(int? turns) => SetBadge(_counter, PortraitElements.Counter, CounterStyle.Clock, turns);

    public void SetCooldown(int? turns)
    {
        var visible = Shows(PortraitElements.Cooldown) && turns.HasValue;
        _cooldown.SetActive(visible);
        if (visible) _cooldownText.text = turns.Value.ToString();
    }

    private ButtonFrame Frame => _border != null ? _border.GetComponentInParent<ButtonFrame>(true) : null;

    public void SetBorderOverride(Color? color)
    {
        var frame = Frame;
        if (frame != null) frame.SetBorderOverride(color);
    }

    public void SetFrameVisible(bool visible)
    {
        var frame = Frame;
        if (frame != null)
        {
            frame.gameObject.SetActive(visible);
        }
        else if (_border != null)
        {
            _border.gameObject.SetActive(visible);
        }
        if (_portrait == null) return;
        var rect = _portrait.rectTransform;
        if (!_portraitOffsetsCaptured)
        {
            _defaultPortraitOffsetMin = rect.offsetMin;
            _defaultPortraitOffsetMax = rect.offsetMax;
            _portraitOffsetsCaptured = true;
        }
        if (visible)
        {
            rect.offsetMin = _defaultPortraitOffsetMin;
            rect.offsetMax = _defaultPortraitOffsetMax;
        }
        else
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }

    public void SetArmed(bool armed)
    {
        var frame = Frame;
        if (frame != null) frame.SetOn(armed);
    }

    public void SetPlaced(bool placed)
    {
        var palette = UIPalette.Active;
        _portrait.color = placed && palette != null ? (Color)palette.PlacedTint : Color.white;
        _counter.SetDimmed(placed);
    }

    private bool Shows(PortraitElements element) => (_elements & element) != 0;

    private static void Place(RectTransform rect, PortraitCorner corner)
    {
        var from = rect.anchorMin;
        var outward = new Vector2(rect.anchoredPosition.x * Outward(from.x), rect.anchoredPosition.y * Outward(from.y));
        var to = new Vector2(corner is PortraitCorner.TopRight or PortraitCorner.BottomRight ? 1f : 0f,
                             corner is PortraitCorner.TopLeft or PortraitCorner.TopRight ? 1f : 0f);
        rect.anchorMin = rect.anchorMax = rect.pivot = to;
        rect.anchoredPosition = new Vector2(outward.x * Outward(to.x), outward.y * Outward(to.y));
    }

    private static float Outward(float anchor) => anchor > 0.5f ? 1f : -1f;

    private void SetBadge(Counter badge, PortraitElements element, CounterStyle style, int? value)
    {
        var visible = Shows(element) && value.HasValue;
        badge.gameObject.SetActive(visible);
        if (!visible) return;
        badge.SetStyle(style);
        badge.SetValue(value.Value);
    }
}
