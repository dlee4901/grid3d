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

    [SerializeField] private Image _healthIcon;
    [SerializeField] private TMP_Text _counterText;
    [SerializeField] private Sprite _deathSprite;
    
    [SerializeField] private UIPalette _uiPalette;
    [SerializeField] private Image _border;
    [SerializeField] private int _borderAlpha = 64;

    private const float BorderSpriteMargin = 2f / 56f;

    private int _current = int.MinValue;
    private Transform _counterTextTransform;
    private Sprite _aliveSprite;
    private Color _ownerColor = Color.white;
    private Color? _textColor;
    private RectTransform _statusContainer;
    private CanvasGroup _statusGroup;
    private readonly List<StatusBadge> _statusBadges = new();
    private GameObject _cooldownBadge;
    private TMP_Text _cooldownText;
    private CanvasGroup _cooldownGroup;
    
    public bool ForceVisible { get; set; }
    public int Change { get; private set; }
    public bool Dead { get; private set; }
    public Color OwnerColor => _ownerColor;

    private void Start()
    {
        _healthIcon.raycastTarget = false;
        _counterText.raycastTarget = false;
        _border.rectTransform.sizeDelta = Vector2.one * (Size * 2f * BorderSpriteMargin);
    }

    private float Size => ((RectTransform)transform).rect.height;

    public void SetHealthCount(int health)
    {
        if (health == _current) return;
        _current = health;
        var healthText = health.ToString();
        _counterText.rectTransform.offsetMin = new Vector2(_counterText.rectTransform.offsetMin.x, healthText.Length > 1 ? Size / 6f : Size / 12f);
        _counterText.text = health.ToString();
    }
    
    public void SetPrevious(int previous)
    {
        Change = _current - previous;
    }

    public void SetPulse(float amount)
    {
        _textColor ??= _counterText.color;
        var color = _textColor.Value;
        color.a *= 1f - amount;
        _counterText.color = color;
    }

    public void SetDead(bool dead)
    {
        if (dead == Dead) return;
        Dead = dead;
        if (_aliveSprite == null) _aliveSprite = _healthIcon.sprite;
        _healthIcon.sprite = dead ? _deathSprite : _aliveSprite;
        _counterText.gameObject.SetActive(!dead);
        _border.gameObject.SetActive(!dead);
        if (dead && _statusContainer != null) _statusContainer.gameObject.SetActive(false);
        if (dead && _cooldownBadge != null) _cooldownBadge.SetActive(false);
        ApplyIconColor();
    }

    public void SetOwner(Entity entity, int viewerSide)
    {
        var isAlly = entity != null
            && entity.TryGetComponent<ControlComponent>(out var control)
            && control.PlayerController != 0
            && control.Side == viewerSide;
        _ownerColor = isAlly ? _uiPalette.Shared.Ally : _uiPalette.Shared.Enemy;
        ApplyIconColor();
    }

    public void SetTeamColor(Color color)
    {
        _ownerColor = color;
        ApplyIconColor();
    }

    public void SetStatuses(Entity entity)
    {
        if (Dead || entity == null || !entity.TryGetComponent<StatusComponent>(out var statusComponent) || statusComponent.Statuses.Count == 0)
        {
            if (_statusContainer != null) _statusContainer.gameObject.SetActive(false);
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
        if (_statusContainer == null) return;
        for (var i = shown; i < _statusBadges.Count; i++) _statusBadges[i].Root.SetActive(false);
        _statusContainer.gameObject.SetActive(shown > 0);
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
        _statusContainer.anchoredPosition = new Vector2(0f, 6f);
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
            return status.Count > 0 ? $"+{status.Count}" : status.Count.ToString();
        if (status.Config.Counter == StatusCounter.Value) return status.Count.ToString();
        return status.Count > 1 ? status.Count.ToString() : null;
    }

    public void SetTurnStartCooldown(int? cooldown)
    {
        if (Dead || !cooldown.HasValue || cooldown.Value <= 0)
        {
            if (_cooldownBadge != null) _cooldownBadge.SetActive(false);
            return;
        }
        EnsureCooldownBadge();
        _cooldownText.text = $"CD {cooldown.Value}";
        _cooldownBadge.SetActive(true);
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

    private void ApplyIconColor()
    {
        var color = Dead ? Color.white : _ownerColor;
        color.a = _healthIcon.color.a;
        _healthIcon.color = color;
        ApplyBorderColor();
    }

    public void SetAlpha(float alpha)
    {
        var color = _healthIcon.color;
        color.a = alpha;
        _healthIcon.color = color;
        if (_statusGroup != null) _statusGroup.alpha = Mathf.Max(alpha, 0.85f);
        if (_cooldownGroup != null) _cooldownGroup.alpha = Mathf.Max(alpha, 0.9f);
        ApplyBorderColor();
    }

    private void ApplyBorderColor()
    {
        var color = _ownerColor;
        color.a = _borderAlpha / 255f * _healthIcon.color.a;
        _border.color = color;
    }
}
