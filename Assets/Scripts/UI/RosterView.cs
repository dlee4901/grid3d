using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class RosterView : StateView
{
    [SerializeField] private LayoutGroup _container;
    [SerializeField] private LayoutGroup _overflowContainer;
    [SerializeField] private GameObject _overflowPanel;
    [SerializeField] private InteractableUI _expandButton;
    [SerializeField] private RectTransform _expandArrow;
    [SerializeField] private SquarePortrait _iconPrefab;
    [SerializeField] private PortraitElements _iconElements = PortraitElements.Health;
    [SerializeField] private GridPalette _palette;
    [SerializeField] private UIPalette _uiPalette;
    [SerializeField] private int _playerSeat;
    [SerializeField] private int _summonWindow = 3;
    [SerializeField] private Color32 _lockedTint = new Color32(128, 128, 128, 180);

    private readonly List<SquarePortrait> _activeIcons = new();
    private readonly List<SquarePortrait> _overflowIcons = new();
    private readonly List<string> _activeUnitIds = new();
    private readonly List<string> _overflowUnitIds = new();
    private bool _expanded;

    public int SummonWindow => _summonWindow;

    public void SetSummonWindow(int count)
    {
        var clamped = Mathf.Max(0, count);
        if (_summonWindow == clamped) return;
        _summonWindow = clamped;
        RenderShown();
    }

    protected override void OnGameStarted()
    {
        _gridManager.Player.TargetingChanged += RenderShown;
        if (_expandButton != null) _expandButton.OnClickCompleted += ToggleExpand;
        ApplyExpandState();
        base.OnGameStarted();
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (_expandButton != null) _expandButton.OnClickCompleted -= ToggleExpand;
        if (_gridManager != null && _gridManager.Player != null)
        {
            _gridManager.Player.TargetingChanged -= RenderShown;
        }
    }

    protected override void Render(GridState shown)
    {
        var visible = shown.Definition.RosterMode;
        if (_container != null) _container.gameObject.SetActive(visible);
        if (!visible)
        {
            if (_overflowPanel != null) _overflowPanel.SetActive(false);
            if (_expandButton != null) _expandButton.gameObject.SetActive(false);
            return;
        }

        var seat = ResolveSeat();
        var roster = shown.GetRoster(seat);
        var isLocalOwner = seat == _gridManager.LocalSeat;
        var activeUnitId = isLocalOwner ? _gridManager.Player.ActiveSummonUnitId : null;
        var teamColor = Color.white;
        if (_uiPalette != null)
        {
            teamColor = _uiPalette.TeamColorForSide(shown.Definition.SideOf(seat), _gridManager.ViewerSide);
        }

        var splitCount = _overflowContainer != null
            ? Mathf.Min(_summonWindow, roster.Count)
            : roster.Count;
        var overflowCount = _overflowContainer != null
            ? Mathf.Max(0, roster.Count - splitCount)
            : 0;

        RenderSlotGroup(_activeIcons, _activeUnitIds, _container, roster, 0, splitCount, teamColor, activeUnitId, isLocalOwner, false);
        if (_overflowContainer != null)
        {
            RenderSlotGroup(_overflowIcons, _overflowUnitIds, _overflowContainer, roster, splitCount, overflowCount, teamColor, null, false, true);
        }

        if (_expandButton != null) _expandButton.gameObject.SetActive(overflowCount > 0);
        if (overflowCount == 0 && _expanded) _expanded = false;
        ApplyExpandState();
    }

    private void RenderSlotGroup(
        List<SquarePortrait> icons,
        List<string> unitIds,
        LayoutGroup container,
        IReadOnlyList<string> roster,
        int startIndex,
        int count,
        Color teamColor,
        string activeUnitId,
        bool canSummon,
        bool locked)
    {
        if (container == null) return;

        while (icons.Count < count)
        {
            var slotIndex = icons.Count;
            var portrait = Instantiate(_iconPrefab, container.transform);
            portrait.Configure(_iconElements);
            if (canSummon)
            {
                portrait.Button.OnClickCompleted += () => OnActiveIconClicked(slotIndex);
            }
            icons.Add(portrait);
        }

        unitIds.Clear();
        var armedAssigned = false;
        for (var i = 0; i < icons.Count; i++)
        {
            var active = i < count;
            icons[i].gameObject.SetActive(active);
            if (!active) continue;

            var unitId = roster[startIndex + i];
            unitIds.Add(unitId);

            Sprite sprite = null;
            if (IdRegistry<EntityAssets>.TryGet(unitId, out var assets)) sprite = assets.Model2D;
            icons[i].Init(sprite);

            if (IdRegistry<EntityConfig>.TryGet(unitId, out var config))
            {
                if ((_iconElements & PortraitElements.Cost) != 0) icons[i].SetCost(config.Cost);
                var hasHealth = config.Health > 0;
                icons[i].SetHealthVisible(hasHealth);
                if (hasHealth)
                {
                    icons[i].Health.SetHealthCount(config.Health);
                    icons[i].Health.SetTeamColor(teamColor);
                }
            }

            if (locked)
            {
                icons[i].SetImageColor(_lockedTint);
                icons[i].SetArmed(false);
                icons[i].SetBorderOverride(null);
                continue;
            }

            var isArmed = canSummon && !armedAssigned && activeUnitId == unitId;
            if (isArmed) armedAssigned = true;
            icons[i].SetArmed(isArmed);
            if (_palette != null)
            {
                var border = isArmed
                    ? _palette.UIColorFor(HighlightType.PositionSelected)
                    : (Color?)teamColor;
                icons[i].SetBorderOverride(border);
            }
        }
    }

    private int ResolveSeat()
    {
        if (_playerSeat > 0) return _playerSeat;
        return _gridManager.LocalSeat;
    }

    private void ToggleExpand()
    {
        _expanded = !_expanded;
        ApplyExpandState();
    }

    private void ApplyExpandState()
    {
        if (_overflowPanel != null) _overflowPanel.SetActive(_expanded);
        if (_expandArrow != null)
        {
            var scale = _expandArrow.localScale;
            scale.x = _expanded ? -Mathf.Abs(scale.x) : Mathf.Abs(scale.x);
            _expandArrow.localScale = scale;
        }
    }

    private void OnActiveIconClicked(int index)
    {
        if (index < 0 || index >= _activeUnitIds.Count) return;
        if (ResolveSeat() != _gridManager.LocalSeat) return;
        _gridManager.Player.OnSummonUnitSelected(_activeUnitIds[index]);
    }
}
