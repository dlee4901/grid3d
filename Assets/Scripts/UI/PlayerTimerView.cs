using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PlayerTimerView : LoggableBehaviour
{
    private static readonly Color32 ManaAvailableFill = new Color32(42, 162, 255, 255);
    private static readonly Color32 ManaAvailableBorder = new Color32(142, 220, 255, 255);
    private static readonly Color32 ManaUsedFill = new Color32(30, 50, 78, 255);
    private static readonly Color32 ManaUsedBorder = new Color32(76, 118, 168, 255);
    private static readonly Color32 ManaInactiveFill = new Color32(20, 24, 30, 255);
    private static readonly Color32 ManaInactiveBorder = new Color32(52, 58, 70, 255);
    private static readonly Color32 ManaCountColor = new Color32(138, 212, 255, 255);

    [SerializeField] private UIPalette _palette;
    [SerializeField] private TMP_Text _playerText;
    [SerializeField] private TMP_Text _timeText;
    [SerializeField] private Counter _captureCounter;
    [SerializeField] private TMP_Text _actionText;
    [SerializeField] private Image _actionIcon;
    [SerializeField] private Image _accentBar;

    private int _shownSeconds = int.MinValue;
    private CanvasGroup _canvasGroup;
    private RectTransform _capturePipContainer;
    private readonly List<Image> _capturePips = new();

    private RectTransform _manaBarContainer;
    private readonly List<(Image Fill, UnityEngine.UI.Outline Border, GameObject Slot)> _manaDiamonds = new();
    private TMP_Text _manaCountText;

    public void SetLabel(string label)
    {
        if (_playerText != null) _playerText.text = string.IsNullOrEmpty(label) ? label : label.ToUpperInvariant();
    }

    public void SetTeamColor(Color color)
    {
        if (_accentBar != null) _accentBar.color = color;
    }

    public void SetTimeMs(int ms)
    {
        var seconds = ms / 1000;
        if (seconds == _shownSeconds) return;
        _shownSeconds = seconds;
        if (_timeText != null) _timeText.text = TimerClock.Format(ms);
    }

    public void SetCaptureHold(int holds, int target)
    {
        if (_captureCounter != null)
        {
            var visible = target > 0;
            _captureCounter.gameObject.SetActive(visible);
            if (!visible) return;
            _captureCounter.SetIconColor(_palette.CaptureCounter);
            _captureCounter.SetText($"{holds}/{target}");
            return;
        }
        UpdateCapturePips(holds, target);
    }

    public void HideActionPoints()
    {
        if (_actionText != null) _actionText.gameObject.SetActive(false);
        if (_actionIcon != null) _actionIcon.gameObject.SetActive(false);
    }

    public void ConfigureCardModeLayout(bool manaOnTop)
    {
        if (_capturePipContainer != null) _capturePipContainer.gameObject.SetActive(false);
        if (_captureCounter != null) _captureCounter.gameObject.SetActive(false);
        HideActionPoints();

        if (_accentBar != null)
        {
            var accentRect = _accentBar.rectTransform;
            accentRect.anchorMin = new Vector2(0f, 0f);
            accentRect.anchorMax = new Vector2(0f, 1f);
            accentRect.pivot = new Vector2(0f, 0.5f);
            accentRect.anchoredPosition = Vector2.zero;
            accentRect.sizeDelta = new Vector2(5f, 0f);
        }

        var infoAnchorY = manaOnTop ? 0f : 1f;
        var infoOffsetY = manaOnTop ? 10f : -10f;

        if (_playerText != null)
        {
            var rect = _playerText.rectTransform;
            rect.anchorMin = new Vector2(0f, infoAnchorY);
            rect.anchorMax = new Vector2(0f, infoAnchorY);
            rect.pivot = new Vector2(0f, infoAnchorY);
            rect.anchoredPosition = new Vector2(16f, infoOffsetY);
            rect.sizeDelta = new Vector2(168f, 30f);
            _playerText.alignment = TextAlignmentOptions.MidlineLeft;
        }

        if (_timeText != null)
        {
            var rect = _timeText.rectTransform;
            rect.anchorMin = new Vector2(1f, infoAnchorY);
            rect.anchorMax = new Vector2(1f, infoAnchorY);
            rect.pivot = new Vector2(1f, infoAnchorY);
            rect.anchoredPosition = new Vector2(-12f, infoOffsetY);
            rect.sizeDelta = new Vector2(86f, 30f);
            _timeText.alignment = TextAlignmentOptions.MidlineRight;
        }

        EnsureManaBar(manaOnTop);
    }

    public void SetMana(int current, int max, int cap)
    {
        if (_manaBarContainer == null) return;
        var clampedCap = Mathf.Clamp(cap, 1, 10);
        for (var i = 0; i < _manaDiamonds.Count; i++)
        {
            var active = i < clampedCap;
            _manaDiamonds[i].Slot.SetActive(active);
            if (!active) continue;

            if (i < current)
            {
                _manaDiamonds[i].Fill.color = ManaAvailableFill;
                _manaDiamonds[i].Border.effectColor = ManaAvailableBorder;
            }
            else if (i < max)
            {
                _manaDiamonds[i].Fill.color = ManaUsedFill;
                _manaDiamonds[i].Border.effectColor = ManaUsedBorder;
            }
            else
            {
                _manaDiamonds[i].Fill.color = ManaInactiveFill;
                _manaDiamonds[i].Border.effectColor = ManaInactiveBorder;
            }
        }
        if (_manaCountText != null)
        {
            _manaCountText.text = $"{current}/{max}";
        }
    }

    public void SetActiveVisual(bool active)
    {
        if (_canvasGroup == null && !TryGetComponent(out _canvasGroup))
            _canvasGroup = gameObject.AddComponent<CanvasGroup>();
        _canvasGroup.alpha = active ? 1f : 0.65f;
        Color color = active ? _palette.ActiveText : _palette.InactiveText;
        if (_playerText != null) _playerText.color = color;
        if (_timeText != null) _timeText.color = color;
    }

    private void EnsureManaBar(bool manaOnTop)
    {
        if (_manaBarContainer == null)
        {
            var barObj = new GameObject("ManaBar", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            _manaBarContainer = (RectTransform)barObj.transform;
            _manaBarContainer.SetParent(transform, false);

            var layout = barObj.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 2f;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            var countObj = new GameObject("ManaCount", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            var countRect = (RectTransform)countObj.transform;
            countRect.SetParent(_manaBarContainer, false);
            countRect.sizeDelta = new Vector2(50f, 26f);

            _manaCountText = countObj.GetComponent<TextMeshProUGUI>();
            if (_playerText != null && _playerText.font != null) _manaCountText.font = _playerText.font;
            _manaCountText.fontSize = 22f;
            _manaCountText.enableAutoSizing = true;
            _manaCountText.fontSizeMin = 17f;
            _manaCountText.fontSizeMax = 22f;
            _manaCountText.fontStyle = FontStyles.Bold;
            _manaCountText.color = ManaCountColor;
            _manaCountText.alignment = TextAlignmentOptions.MidlineLeft;
            _manaCountText.textWrappingMode = TextWrappingModes.NoWrap;
            _manaCountText.raycastTarget = false;

            _manaDiamonds.Clear();
            for (var i = 0; i < 10; i++)
            {
                var slotObj = new GameObject($"ManaTick{i + 1}", typeof(RectTransform));
                var slotRect = (RectTransform)slotObj.transform;
                slotRect.SetParent(_manaBarContainer, false);
                slotRect.sizeDelta = new Vector2(18f, 18f);

                var diamondObj = new GameObject("Diamond", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(UnityEngine.UI.Outline));
                var diamondRect = (RectTransform)diamondObj.transform;
                diamondRect.SetParent(slotRect, false);
                diamondRect.anchorMin = new Vector2(0.5f, 0.5f);
                diamondRect.anchorMax = new Vector2(0.5f, 0.5f);
                diamondRect.pivot = new Vector2(0.5f, 0.5f);
                diamondRect.anchoredPosition = Vector2.zero;
                diamondRect.sizeDelta = new Vector2(11.5f, 11.5f);
                diamondRect.localRotation = Quaternion.Euler(0f, 0f, 45f);

                var fill = diamondObj.GetComponent<Image>();
                fill.color = ManaInactiveFill;
                fill.raycastTarget = false;

                var outline = diamondObj.GetComponent<UnityEngine.UI.Outline>();
                outline.effectColor = ManaInactiveBorder;
                outline.effectDistance = new Vector2(1.25f, -1.25f);

                _manaDiamonds.Add((fill, outline, slotObj));
            }
        }

        var barAnchorY = manaOnTop ? 1f : 0f;
        var barOffsetY = manaOnTop ? -8f : 8f;
        _manaBarContainer.anchorMin = new Vector2(0f, barAnchorY);
        _manaBarContainer.anchorMax = new Vector2(1f, barAnchorY);
        _manaBarContainer.pivot = new Vector2(0.5f, barAnchorY);
        _manaBarContainer.anchoredPosition = new Vector2(0f, barOffsetY);
        _manaBarContainer.offsetMin = new Vector2(16f, _manaBarContainer.offsetMin.y);
        _manaBarContainer.offsetMax = new Vector2(-12f, _manaBarContainer.offsetMax.y);
        _manaBarContainer.sizeDelta = new Vector2(_manaBarContainer.sizeDelta.x, 26f);
        _manaBarContainer.gameObject.SetActive(true);
    }

    private void UpdateCapturePips(int holds, int target)
    {
        if (target <= 0)
        {
            if (_capturePipContainer != null) _capturePipContainer.gameObject.SetActive(false);
            return;
        }
        EnsureCapturePipContainer();
        _capturePipContainer.gameObject.SetActive(true);
        while (_capturePips.Count < target)
        {
            var pipObj = new GameObject($"CapturePip{_capturePips.Count + 1}");
            pipObj.transform.SetParent(_capturePipContainer, false);
            var rect = pipObj.AddComponent<RectTransform>();
            rect.sizeDelta = new Vector2(18f, 10f);
            var img = pipObj.AddComponent<Image>();
            img.raycastTarget = false;
            _capturePips.Add(img);
        }
        Color filled = _palette.CaptureCounter;
        Color empty = _palette.CapturePipEmpty;
        for (var i = 0; i < _capturePips.Count; i++)
        {
            var active = i < target;
            _capturePips[i].gameObject.SetActive(active);
            if (!active) continue;
            _capturePips[i].color = i < holds ? filled : empty;
        }
    }

    private void EnsureCapturePipContainer()
    {
        if (_capturePipContainer != null) return;
        var containerObj = new GameObject("CapturePips");
        containerObj.transform.SetParent(transform, false);
        _capturePipContainer = containerObj.AddComponent<RectTransform>();
        var mirrored = ((RectTransform)transform).pivot.x > 0.5f;
        var anchorX = mirrored ? 0f : 1f;
        _capturePipContainer.anchorMin = new Vector2(anchorX, 0.5f);
        _capturePipContainer.anchorMax = new Vector2(anchorX, 0.5f);
        _capturePipContainer.pivot = new Vector2(anchorX, 0.5f);
        _capturePipContainer.anchoredPosition = new Vector2(mirrored ? 78f : -78f, 0f);
        _capturePipContainer.sizeDelta = new Vector2(88f, 16f);
        var layout = containerObj.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 6f;
        layout.childAlignment = mirrored ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight;
        layout.childControlWidth = false;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;
    }
}
