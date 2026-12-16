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
    [SerializeField] private Color _activeColor = Color.white;
    [SerializeField] private Color _inactiveColor = new Color(1f, 1f, 1f, 0.4f);
    [SerializeField] private Color32 _actionActiveColor = new Color32(255, 212, 64, 255);
    [SerializeField] private Color32 _actionInactiveColor = new Color32(160, 160, 160, 110);

    private int _shownSeconds = int.MinValue;
    private Color _teamColor = Color.white;

    public void SetLabel(string label)
    {
        if (_playerText != null) _playerText.text = label;
    }

    public void SetTeamColor(Color color)
    {
        _teamColor = color;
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
        if (_captureCounter == null) return;
        _captureCounter.SetIconColor(_palette.CaptureCounter);
        _captureCounter.SetText($"{holds}/{target}");
    }

    public void SetActionPoints(int actionPoints, bool active)
    {
        var color = active && actionPoints > 0 ? (Color)_actionActiveColor : (Color)_actionInactiveColor;
        if (_actionText != null)
        {
            _actionText.text = actionPoints.ToString();
            _actionText.color = color;
        }
        if (_actionIcon != null) _actionIcon.color = color;
    }

    public void SetActiveVisual(bool active)
    {
        var color = active ? _activeColor : _inactiveColor;
        if (_playerText != null) _playerText.color = new Color(_teamColor.r, _teamColor.g, _teamColor.b, color.a);
        if (_timeText != null) _timeText.color = color;
    }
}
