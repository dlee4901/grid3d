using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class Health : LoggableBehaviour
{
    private sealed class StatusBadge
    {
        public GameObject Root;
        public Image Background;
        public Image Icon;
        public TMP_Text Count;
    }

    private sealed class PipVisual
    {
        public GameObject Root;
        public Image Outline;
        public Image Fill;
    }

    [SerializeField] private Image _healthIcon;
    [SerializeField] private TMP_Text _counterText;
    [SerializeField] private Sprite _deathSprite;
    
    [SerializeField] private UIPalette _uiPalette;
    [SerializeField] private Image _border;
    [SerializeField] private int _borderAlpha = 64;
    [SerializeField] private bool _usePips;
    [SerializeField] private bool _alignPipsLeft;
    [SerializeField] private int _maxPips = 6;
    [SerializeField] private float _pipSize = 16f;
    [SerializeField] private float _pipSpacing = 0f;
    [SerializeField] private float _pipOutline = 2f;
    [SerializeField] private Color32 _pipOutlineColor = new Color32(16, 16, 16, 255);
    [SerializeField] private Color32 _pipLightOutlineColor = new Color32(224, 224, 224, 255);
    [SerializeField] private Color32 _pipDamageColor = new Color32(255, 64, 64, 255);
    [SerializeField] private Vector2 _pipLeftOffset = new Vector2(20f, 20f);

    private const float BorderSpriteMargin = 2f / 56f;
    private const float HeartTopOffset = 6f;
    private const float DelayBadgeHeight = 30f;
    private const float OverlayStackGap = 4f;
    private static readonly Color32 DefaultHeartFill = new Color32(238, 76, 42, 255);

    private int _current = int.MinValue;
    private int _previous = int.MinValue;
    private bool _hasPrevious;
    private float _alpha = 1f;
    private float _pulse;
    private Sprite _aliveSprite;
    private Color _ownerColor = Color.white;
    private bool _isAlly;
    private Color? _textColor;
    private RectTransform _pipContainer;
    private HorizontalLayoutGroup _pipLayout;
    private readonly List<PipVisual> _pips = new();
    private RectTransform _statusContainer;
    private CanvasGroup _statusGroup;
    private readonly List<StatusBadge> _statusBadges = new();
    private GameObject _cooldownBadge;
    private TMP_Text _cooldownText;
    private CanvasGroup _cooldownGroup;
    private GameObject _delayBadge;
    private TMP_Text _delayText;
    private CanvasGroup _delayGroup;
    private int? _delayTurns;
    private int _shownStatusCount;
    
    public bool ForceVisible { get; set; }
    public int Change { get; private set; }
    public bool Dead { get; private set; }
    public Color OwnerColor => _ownerColor;
    public bool UsePips => _usePips;

    private void Start()
    {
        _healthIcon.raycastTarget = false;
        _counterText.raycastTarget = false;
        _border.rectTransform.sizeDelta = Vector2.one * (Size * 2f * BorderSpriteMargin);
        _alpha = _healthIcon.color.a;
        ApplyDisplayMode();
    }

    private void OnValidate()
    {
        if (!Application.isPlaying) return;
        ApplyPipContainerAlignment();
        ApplyDisplayMode();
    }

    private float Size => ((RectTransform)transform).rect.height;

    private int TotalPipCount
    {
        get
        {
            var current = Mathf.Max(0, _current);
            if (!_hasPrevious) return current;
            return Mathf.Max(current, Mathf.Max(0, _previous));
        }
    }

    public bool ShowingPips => _usePips && !Dead && TotalPipCount > 0 && TotalPipCount <= _maxPips;
    public float PipRowWidth => TotalPipCount > 0 ? TotalPipCount * _pipSize + Mathf.Max(0, TotalPipCount - 1) * _pipSpacing : 0f;

    public void SetUsePips(bool usePips)
    {
        if (_usePips == usePips) return;
        _usePips = usePips;
        ApplyDisplayMode();
    }

    public void SetAlignPipsLeft(bool alignLeft)
    {
        if (_alignPipsLeft == alignLeft) return;
        _alignPipsLeft = alignLeft;
        ApplyPipContainerAlignment();
    }

    public void SetHealthCount(int health)
    {
        if (health == _current) return;
        _current = health;
        if (!_hasPrevious) _previous = health;
        Change = _current - _previous;
        var healthText = health.ToString();
        _counterText.rectTransform.offsetMin = new Vector2(_counterText.rectTransform.offsetMin.x, healthText.Length > 1 ? Size / 6f : Size / 12f);
        _counterText.text = healthText;
        ApplyDisplayMode();
    }
    
    public void SetPrevious(int previous)
    {
        var nextChange = _current - previous;
        if (_hasPrevious && _previous == previous && Change == nextChange) return;
        _previous = previous;
        _hasPrevious = true;
        Change = nextChange;
        ApplyDisplayMode();
    }

    public void SetPulse(float amount)
    {
        if (Mathf.Approximately(_pulse, amount)) return;
        _pulse = amount;
        _textColor ??= _counterText.color;
        var color = _textColor.Value;
        color.a *= 1f - amount;
        _counterText.color = color;
        if (ShowingPips) ApplyPipColors();
    }

    public void SetDead(bool dead)
    {
        if (dead == Dead) return;
        Dead = dead;
        if (_aliveSprite == null) _aliveSprite = _healthIcon.sprite;
        _healthIcon.sprite = dead ? _deathSprite : _aliveSprite;
        if (dead && _cooldownBadge != null) _cooldownBadge.SetActive(false);
        ApplyStatusVisibility();
        ApplyDelayBadgeState();
        ApplyDisplayMode();
        ApplyIconColor();
    }

    public void SetOwner(Entity entity, int viewerSide)
    {
        _isAlly = entity != null
            && entity.TryGetComponent<ControlComponent>(out var control)
            && control.PlayerController != 0
            && control.Side == viewerSide;
        _ownerColor = entity != null
            ? _uiPalette.Global.TeamColorFor(entity, viewerSide)
            : _uiPalette.Global.Neutral;
        ApplyIconColor();
    }

    public void SetTeamColor(Color color)
    {
        _ownerColor = color;
        _isAlly = _uiPalette != null && _uiPalette.Global != null && ColorsMatch(color, _uiPalette.Global.Ally);
        ApplyIconColor();
    }

    private static bool ColorsMatch(Color a, Color b)
    {
        return Mathf.Abs(a.r - b.r) < 0.01f
            && Mathf.Abs(a.g - b.g) < 0.01f
            && Mathf.Abs(a.b - b.b) < 0.01f;
    }

    public void SetStatuses(Entity entity)
    {
        if (Dead || entity == null || !entity.TryGetComponent<StatusComponent>(out var statusComponent) || statusComponent.Statuses.Count == 0)
        {
            _shownStatusCount = 0;
            ApplyStatusVisibility();
            return;
        }
        var statuses = statusComponent.Statuses;
        var shown = 0;
        for (var i = 0; i < statuses.Count; i++)
        {
            var status = statuses[i];
            if (!IdRegistry<StatusAssets>.TryGet(status.Id, out var assets) || assets.Icon == null) continue;
            EnsureStatusContainer();
            var badge = GetOrCreateStatusBadge(shown);
            badge.Root.SetActive(true);
            badge.Background.color = PolarityColor(status.Polarity);
            badge.Icon.sprite = assets.Icon;
            var label = FormatStatusCount(status);
            var hasLabel = !string.IsNullOrEmpty(label);
            badge.Count.gameObject.SetActive(hasLabel);
            if (hasLabel) badge.Count.text = label;
            shown++;
        }
        _shownStatusCount = shown;
        if (_statusContainer == null) return;
        for (var i = shown; i < _statusBadges.Count; i++) _statusBadges[i].Root.SetActive(false);
        ApplyStatusVisibility();
    }

    private void ApplyStatusVisibility()
    {
        if (_statusContainer == null) return;
        _statusContainer.gameObject.SetActive(!Dead && _shownStatusCount > 0);
        UpdateStatusContainerPosition();
    }

    private void EnsureStatusContainer()
    {
        if (_statusContainer != null) return;
        var containerObject = new GameObject("StatusBadges", typeof(RectTransform), typeof(CanvasGroup), typeof(HorizontalLayoutGroup));
        _statusContainer = containerObject.GetComponent<RectTransform>();
        _statusContainer.SetParent(transform, false);
        _statusContainer.anchorMin = new Vector2(0.5f, 1f);
        _statusContainer.anchorMax = new Vector2(0.5f, 1f);
        _statusContainer.pivot = new Vector2(0.5f, 0f);
        UpdateStatusContainerPosition();
        _statusContainer.sizeDelta = new Vector2(200f, BadgeSize());
        _statusGroup = containerObject.GetComponent<CanvasGroup>();
        _statusGroup.blocksRaycasts = false;
        _statusGroup.interactable = false;
        var layout = containerObject.GetComponent<HorizontalLayoutGroup>();
        layout.spacing = 4f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = false;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;
    }

    private StatusBadge GetOrCreateStatusBadge(int index)
    {
        while (_statusBadges.Count <= index)
        {
            var size = BadgeSize();
            var root = new GameObject("StatusBadge", typeof(RectTransform), typeof(Image));
            var rootRect = root.GetComponent<RectTransform>();
            rootRect.SetParent(_statusContainer, false);
            rootRect.sizeDelta = new Vector2(size, size);
            var background = root.GetComponent<Image>();
            background.raycastTarget = false;

            var iconObject = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            var iconRect = iconObject.GetComponent<RectTransform>();
            iconRect.SetParent(rootRect, false);
            iconRect.anchorMin = Vector2.zero;
            iconRect.anchorMax = Vector2.one;
            iconRect.offsetMin = new Vector2(2f, 2f);
            iconRect.offsetMax = new Vector2(-2f, -2f);
            var icon = iconObject.GetComponent<Image>();
            icon.raycastTarget = false;
            icon.preserveAspect = true;

            var countObject = new GameObject("Count", typeof(RectTransform), typeof(TextMeshProUGUI));
            var countRect = countObject.GetComponent<RectTransform>();
            countRect.SetParent(rootRect, false);
            countRect.anchorMin = Vector2.zero;
            countRect.anchorMax = Vector2.one;
            countRect.offsetMin = Vector2.zero;
            countRect.offsetMax = new Vector2(2f, 0f);
            var count = countObject.GetComponent<TextMeshProUGUI>();
            count.raycastTarget = false;
            if (_counterText != null) count.font = _counterText.font;
            count.fontSize = size * 0.56f;
            count.fontStyle = FontStyles.Bold;
            count.alignment = TextAlignmentOptions.BottomRight;
            count.color = Color.white;
            count.outlineWidth = 0.22f;
            count.outlineColor = Color.black;

            var badge = new StatusBadge
            {
                Root = root,
                Background = background,
                Icon = icon,
                Count = count
            };
            _statusBadges.Add(badge);
        }
        return _statusBadges[index];
    }

    private float BadgeSize() => Mathf.Max(22f, Size * 0.5f);

    private Color PolarityColor(StatusPolarity polarity) => _uiPalette.StatusBadgeColor(polarity);

    private static string FormatStatusCount(Status status)
    {
        if (status.Config.Counter == StatusCounter.None) return null;
        if (status.Config.Counter == StatusCounter.Signed)
            return status.Count > 0 && status.Id != "Speed" ? $"+{status.Count}" : status.Count.ToString();
        if (status.Config.Counter == StatusCounter.Value) return status.Count.ToString();
        return status.Count > 1 ? status.Count.ToString() : null;
    }

    public void SetTurnStartCooldown(int? cooldown)
    {
        if (_cooldownBadge != null) _cooldownBadge.SetActive(false);
    }

    public void SetDelay(int? turns)
    {
        _delayTurns = turns;
        ApplyDelayBadgeState();
    }

    private void ApplyDelayBadgeState()
    {
        var active = !Dead && _delayTurns.HasValue;
        if (!active)
        {
            if (_delayBadge != null) _delayBadge.SetActive(false);
            UpdateStatusContainerPosition();
            return;
        }
        EnsureDelayBadge();
        _delayText.text = _delayTurns.Value < 0 ? "-" : _delayTurns.Value.ToString();
        _delayBadge.SetActive(true);
        LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)_delayBadge.transform);
        UpdateStatusContainerPosition();
    }

    private void UpdateStatusContainerPosition()
    {
        if (_statusContainer == null) return;
        var hasDelay = _delayBadge != null && _delayBadge.activeSelf;
        var y = hasDelay ? HeartTopOffset + DelayBadgeHeight + OverlayStackGap : HeartTopOffset;
        _statusContainer.anchoredPosition = new Vector2(0f, y);
    }

    private void EnsureDelayBadge()
    {
        if (_delayBadge != null) return;
        var cardPalette = CardPalette.Resolve();
        var iconSize = 18f;
        _delayBadge = new GameObject(
            "DelayBadge",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(CanvasGroup),
            typeof(UISdfGraphic),
            typeof(HorizontalLayoutGroup),
            typeof(ContentSizeFitter));
        var rect = (RectTransform)_delayBadge.transform;
        rect.SetParent(transform, false);
        rect.anchorMin = new Vector2(0.5f, 1f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = new Vector2(0f, HeartTopOffset);
        rect.sizeDelta = new Vector2(DelayBadgeHeight, DelayBadgeHeight);

        _delayGroup = _delayBadge.GetComponent<CanvasGroup>();
        _delayGroup.blocksRaycasts = false;
        _delayGroup.interactable = false;
        _delayGroup.alpha = Mathf.Max(_alpha, 0.9f);

        var bg = _delayBadge.GetComponent<UISdfGraphic>();
        bg.Configure(cardPalette.StatBadgeFill, cardPalette.DelayIconColor, 2f, 6f, UISdfShape.RoundedRect);
        bg.raycastTarget = false;

        var layout = _delayBadge.GetComponent<HorizontalLayoutGroup>();
        layout.padding = new RectOffset(6, 7, 0, 0);
        layout.spacing = 4f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        var fitter = _delayBadge.GetComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.Unconstrained;

        var iconObj = new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
        iconObj.transform.SetParent(rect, false);
        var icon = iconObj.GetComponent<Image>();
        icon.sprite = TermIconSprites.ClockSprite;
        icon.preserveAspect = true;
        icon.color = cardPalette.DelayIconColor;
        icon.raycastTarget = false;
        var iconElem = iconObj.GetComponent<LayoutElement>();
        iconElem.minWidth = iconSize;
        iconElem.preferredWidth = iconSize;
        iconElem.minHeight = iconSize;
        iconElem.preferredHeight = iconSize;

        var textObj = new GameObject("Count", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        textObj.transform.SetParent(rect, false);
        _delayText = textObj.GetComponent<TextMeshProUGUI>();
        _delayText.raycastTarget = false;
        if (_counterText != null) _delayText.font = _counterText.font;
        _delayText.fontSize = 24f;
        _delayText.fontStyle = FontStyles.Bold;
        _delayText.alignment = TextAlignmentOptions.Center;
        _delayText.color = Color.white;
        _delayText.textWrappingMode = TextWrappingModes.NoWrap;
    }

    private void EnsureCooldownBadge()
    {
        if (_cooldownBadge != null) return;
        var height = Mathf.Max(20f, Size * 0.44f);
        _cooldownBadge = new GameObject("TurnStartCooldown", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
        var rect = _cooldownBadge.GetComponent<RectTransform>();
        rect.SetParent(transform, false);
        rect.anchorMin = new Vector2(0.5f, 0f);
        rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, -4f);
        rect.sizeDelta = new Vector2(height * 2.1f, height);
        _cooldownGroup = _cooldownBadge.GetComponent<CanvasGroup>();
        _cooldownGroup.blocksRaycasts = false;
        _cooldownGroup.interactable = false;
        var bg = _cooldownBadge.GetComponent<Image>();
        bg.raycastTarget = false;
        bg.color = _uiPalette.CooldownBadge;

        var textObj = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        var textRect = textObj.GetComponent<RectTransform>();
        textRect.SetParent(rect, false);
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;
        _cooldownText = textObj.GetComponent<TextMeshProUGUI>();
        _cooldownText.raycastTarget = false;
        if (_counterText != null) _cooldownText.font = _counterText.font;
        _cooldownText.fontSize = height * 0.62f;
        _cooldownText.fontStyle = FontStyles.Bold;
        _cooldownText.alignment = TextAlignmentOptions.Center;
        _cooldownText.color = Color.white;
        _cooldownText.outlineWidth = 0.2f;
        _cooldownText.outlineColor = Color.black;
    }

    private void ApplyDisplayMode()
    {
        var showPips = ShowingPips;
        if (_healthIcon != null) _healthIcon.gameObject.SetActive(!showPips);
        if (_counterText != null) _counterText.gameObject.SetActive(!showPips && !Dead);
        if (_border != null) _border.gameObject.SetActive(!showPips && !Dead);
        ApplyBorderColor();
        if (!showPips)
        {
            if (_pipContainer != null) _pipContainer.gameObject.SetActive(false);
            return;
        }
        EnsurePipContainer();
        var total = TotalPipCount;
        _pipContainer.gameObject.SetActive(true);
        for (var i = 0; i < total; i++)
        {
            var pip = GetOrCreatePip(i);
            pip.Root.SetActive(true);
            var rootRect = (RectTransform)pip.Root.transform;
            rootRect.sizeDelta = new Vector2(_pipSize, _pipSize);
            var fillRect = pip.Fill.rectTransform;
            fillRect.offsetMin = new Vector2(_pipOutline, _pipOutline);
            fillRect.offsetMax = new Vector2(-_pipOutline, -_pipOutline);
        }
        for (var i = total; i < _pips.Count; i++) _pips[i].Root.SetActive(false);
        ApplyPipContainerAlignment();
        ApplyPipColors();
    }

    private void EnsurePipContainer()
    {
        if (_pipContainer != null) return;
        var containerObject = new GameObject("HealthPips", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        _pipContainer = containerObject.GetComponent<RectTransform>();
        _pipContainer.SetParent(transform, false);
        _pipLayout = containerObject.GetComponent<HorizontalLayoutGroup>();
        _pipLayout.childControlWidth = false;
        _pipLayout.childControlHeight = false;
        _pipLayout.childForceExpandWidth = false;
        _pipLayout.childForceExpandHeight = false;
        ApplyPipContainerAlignment();
    }

    private void ApplyPipContainerAlignment()
    {
        if (_pipContainer == null) return;
        _pipLayout.spacing = _pipSpacing;
        var total = Mathf.Max(1, TotalPipCount);
        var width = total * _pipSize + Mathf.Max(0, total - 1) * _pipSpacing;
        _pipContainer.sizeDelta = new Vector2(width, _pipSize);
        if (_alignPipsLeft)
        {
            _pipContainer.anchorMin = Vector2.zero;
            _pipContainer.anchorMax = Vector2.zero;
            _pipContainer.pivot = Vector2.zero;
            _pipContainer.anchoredPosition = _pipLeftOffset;
            _pipLayout.childAlignment = TextAnchor.LowerLeft;
            return;
        }
        var center = new Vector2(0.5f, 0.5f);
        _pipContainer.anchorMin = center;
        _pipContainer.anchorMax = center;
        _pipContainer.pivot = center;
        _pipContainer.anchoredPosition = Vector2.zero;
        _pipLayout.childAlignment = TextAnchor.MiddleCenter;
    }

    private PipVisual GetOrCreatePip(int index)
    {
        while (_pips.Count <= index)
        {
            var root = new GameObject("Pip", typeof(RectTransform), typeof(Image));
            var rootRect = root.GetComponent<RectTransform>();
            rootRect.SetParent(_pipContainer, false);
            rootRect.sizeDelta = new Vector2(_pipSize, _pipSize);
            var outline = root.GetComponent<Image>();
            outline.raycastTarget = false;

            var fillObject = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            var fillRect = fillObject.GetComponent<RectTransform>();
            fillRect.SetParent(rootRect, false);
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = new Vector2(_pipOutline, _pipOutline);
            fillRect.offsetMax = new Vector2(-_pipOutline, -_pipOutline);
            var fill = fillObject.GetComponent<Image>();
            fill.raycastTarget = false;

            var pip = new PipVisual
            {
                Root = root,
                Outline = outline,
                Fill = fill
            };
            _pips.Add(pip);
        }
        return _pips[index];
    }

    private static bool IsDarkColor(Color color)
    {
        return color.r * 0.299f + color.g * 0.587f + color.b * 0.114f < 0.35f;
    }

    private void ApplyPipColors()
    {
        if (_pipContainer == null || !_pipContainer.gameObject.activeSelf) return;
        var total = TotalPipCount;
        var remaining = Mathf.Max(0, _current);
        Color outlineBase = IsDarkColor(_ownerColor) ? _pipLightOutlineColor : _pipOutlineColor;
        Color damageBase = _pipDamageColor;
        for (var i = 0; i < total && i < _pips.Count; i++)
        {
            var pip = _pips[i];
            var isDamaged = i >= remaining;
            var outlineColor = outlineBase;
            outlineColor.a *= _alpha;
            if (isDamaged) outlineColor.a *= 1f - _pulse * 0.5f;
            pip.Outline.color = outlineColor;

            var fillColor = isDamaged ? damageBase : _ownerColor;
            fillColor.a = _alpha;
            if (isDamaged) fillColor.a *= 1f - _pulse;
            pip.Fill.color = fillColor;
        }
    }

    private void ApplyIconColor()
    {
        Color heartColor = _isAlly
            ? (_uiPalette != null && _uiPalette.Global != null ? _uiPalette.Global.Ally : _ownerColor)
            : (_uiPalette != null && _uiPalette.Global != null ? _uiPalette.Global.Health : (Color)DefaultHeartFill);
        var color = Dead ? Color.white : heartColor;
        color.a = _alpha;
        _healthIcon.color = color;
        ApplyCounterTextColor();
        ApplyBorderColor();
        if (ShowingPips) ApplyPipColors();
    }

    private void ApplyCounterTextColor()
    {
        if (_counterText == null) return;
        var textBase = Color.white;
        textBase.a = _alpha;
        _textColor = textBase;
        var displayColor = textBase;
        displayColor.a *= 1f - _pulse;
        _counterText.color = displayColor;
        _counterText.outlineWidth = 0f;
    }

    public void SetAlpha(float alpha)
    {
        if (Mathf.Approximately(_alpha, alpha)) return;
        _alpha = alpha;
        var color = _healthIcon.color;
        color.a = alpha;
        _healthIcon.color = color;
        ApplyCounterTextColor();
        if (_statusGroup != null) _statusGroup.alpha = Mathf.Max(alpha, 0.85f);
        if (_cooldownGroup != null) _cooldownGroup.alpha = Mathf.Max(alpha, 0.9f);
        if (_delayGroup != null) _delayGroup.alpha = Mathf.Max(alpha, 0.9f);
        ApplyBorderColor();
        if (ShowingPips) ApplyPipColors();
    }

    private void ApplyBorderColor()
    {
        if (_border == null) return;
        _border.rectTransform.sizeDelta = Vector2.one * (Size * 2f * BorderSpriteMargin);
        var color = Color.white;
        color.a = _borderAlpha / 255f * _alpha;
        _border.color = color;
    }
}
