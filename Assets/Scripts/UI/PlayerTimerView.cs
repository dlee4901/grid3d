using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PlayerTimerView : LoggableBehaviour
{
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
            _captureCounter.SetIconColor(_palette.CaptureCounter);
            _captureCounter.SetText($"{holds}/{target}");
            return;
        }
        UpdateCapturePips(holds, target);
    }

    public void SetActionPoints(int actionPoints, bool active)
    {
        var color = active && actionPoints > 0 ? (Color)_palette.ActionActive : (Color)_palette.ActionInactive;
        if (_actionText != null)
        {
            _actionText.text = actionPoints.ToString();
            _actionText.color = color;
        }
        if (_actionIcon != null) _actionIcon.color = color;
    }

    public void SetActiveVisual(bool active)
    {
        if (_canvasGroup == null && !TryGetComponent(out _canvasGroup))
            _canvasGroup = gameObject.AddComponent<CanvasGroup>();
        _canvasGroup.alpha = active ? 1f : 0.5f;
        Color color = active ? _palette.ActiveText : _palette.InactiveText;
        if (_playerText != null) _playerText.color = color;
        if (_timeText != null) _timeText.color = color;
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
