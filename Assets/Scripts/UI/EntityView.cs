using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class EntityView : StateView
{
    [FormerlySerializedAs("_label")] [SerializeField] private RectTransform _container;
    [SerializeField] private GameObject _unit;
    [SerializeField] private SquarePortrait _portrait;
    [SerializeField] private TMP_Text _unitName;
    [FormerlySerializedAs("_abilityIcon")] [SerializeField] private SquarePortrait _abilityIconPrefab;
    [SerializeField] private PortraitElements _abilityElements = PortraitElements.Counter | PortraitElements.Cooldown;
    [SerializeField] private PortraitCorner _abilityCounterCorner = PortraitCorner.BottomRight;
    [SerializeField] private RectTransform _statusContainer;
    [SerializeField] private SquarePortrait _statusIconPrefab;
    [SerializeField] private PortraitElements _statusElements = PortraitElements.Counter;
    [SerializeField] private PortraitCorner _statusCounterCorner = PortraitCorner.BottomLeft;
    [SerializeField] private TooltipStack _tooltips;
    [SerializeField] private bool _useTriggerSlots;
    [SerializeField] private int _maxAbilitySlots = 4;
    [SerializeField] private Sprite _moveIcon;
    [SerializeField] private Sprite _onMoveIcon;
    [SerializeField] private Sprite _onTurnEndIcon;
    [SerializeField] private Sprite _onDeathIcon;
    [SerializeField] private Sprite _passiveIcon;
    [SerializeField] private Sprite _specialIcon;

    private sealed class Icon
    {
        public SquarePortrait Portrait;
        public Ability Ability;
        public Status Status;
        public GridSource Source;
    }

    private readonly List<Icon> _icons = new();
    private readonly List<Icon> _statusIcons = new();
    private Icon _tooltipIcon;
    private RectTransform _tooltipSource;
    private int _labelUid;
    private Entity _detached;
    private string _summonUnitId;
    private GameObject _panelFill;
    private bool _holdingRangePreview;

    protected override void Start()
    {
        base.Start();
        if (_unit != null && _unit.transform.parent != null)
        {
            var fill = _unit.transform.parent.Find("Fill");
            if (fill != null) _panelFill = fill.gameObject;
        }
        _portrait.Button.OnClickCompleted += TogglePortraitTooltip;
        if (_tooltips != null)
        {
            _tooltips.Closed += OnTooltipClosed;
            _tooltips.EntityLinkHeld += OnEntityLinkHeld;
        }
        _gridManager.Player.SelectionChanged += OnInputChanged;
        _gridManager.Player.OnActiveAbilityChanged += OnActiveAbilityChanged;
        _gridManager.Player.TargetingChanged += OnTargetingChanged;
        _gridManager.StateChanged += Rebuild;
        ClearMenu();
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        EndRangePreview();
        if (_portrait != null) _portrait.Button.OnClickCompleted -= TogglePortraitTooltip;
        if (_tooltips != null)
        {
            _tooltips.Closed -= OnTooltipClosed;
            _tooltips.EntityLinkHeld -= OnEntityLinkHeld;
        }
        if (_gridManager == null) return;
        _gridManager.StateChanged -= Rebuild;
        if (_gridManager.Player != null)
        {
            _gridManager.Player.SelectionChanged -= OnInputChanged;
            _gridManager.Player.OnActiveAbilityChanged -= OnActiveAbilityChanged;
            _gridManager.Player.TargetingChanged -= OnTargetingChanged;
        }
    }

    private void Rebuild() => OnInputChanged(_gridManager.Player.CurrentSelection);

    public void ShowDetached(Entity entity)
    {
        ClearMenu();
        if (IsCardManaMode()) return;
        if (entity == null) return;
        _detached = entity;
        DisplayEntityInfo(new GridSource(_gridManager.GridState, default, entity));
        SetPanelVisible(true);
    }

    protected override void Render(GridState shown)
    {
        if (!_unit.activeSelf) return;
        var real = _detached ?? _gridManager.GridState.GetEntityByUid(_labelUid);
        var entity = _detached ?? shown.GetEntityByUid(_labelUid);
        RenderHealth(real, entity);
        RenderAbilities(real, entity ?? real);
        RenderStatuses(entity ?? real);
    }

    private void OnActiveAbilityChanged(string activeId)
    {
        RefreshPortraitBorders();
        RefreshAbilityTooltip();
    }

    private void OnTargetingChanged()
    {
        SyncSummonSelection();
        RefreshAbilityTooltip();
    }

    private void SyncSummonSelection()
    {
        if (IsCardManaMode())
        {
            ClearMenu();
            return;
        }
        var player = _gridManager.Player;
        if (player.CurrentSelection.HasValue)
        {
            _summonUnitId = null;
            return;
        }
        var summonUnitId = player.ActiveSummonUnitId ?? player.InspectedRosterUnitId;
        if (summonUnitId == _summonUnitId) return;
        if (string.IsNullOrEmpty(summonUnitId))
        {
            ClearMenu();
            return;
        }
        if (!IdRegistry<EntityConfig>.TryGet(summonUnitId, out var config))
        {
            ClearMenu();
            return;
        }
        var seat = player.ActiveSummonUnitId != null ? _gridManager.LocalSeat : player.InspectedRosterSeat;
        var entity = _gridManager.GridState.Definition.CreateEntity(config, seat);
        ShowDetached(entity);
        _summonUnitId = summonUnitId;
    }

    private void RefreshAbilityTooltip()
    {
        if (_detached != null) return;
        var player = _gridManager.Player;
        var selectedId = (player.State as AbilitySelectedState)?.AbilityId;
        var active = selectedId == null ? null : _icons.Find(icon => icon.Ability.Id == selectedId);
        if (active != null)
        {
            if (!IsShowing(active)) ShowTooltip(active);
        }
        else if (!ReferenceEquals(_tooltipIcon, null) && _tooltipIcon.Ability != null) HideTooltip();
    }

    private void OnIconClicked(Icon icon)
    {
        if (icon.Ability != null && _detached == null)
        {
            var canActivate = !icon.Ability.IsCastable
                || _gridManager.GridState.CanCastAt(icon.Source.Position, icon.Ability, _gridManager.LocalSeat);
            if (canActivate)
            {
                _gridManager.Player.OnAbilityActivate(icon.Ability, icon.Source);
                return;
            }
        }
        if (IsShowing(icon)) HideTooltip();
        else ShowTooltip(icon);
    }

    private void BeginRangePreview(Icon icon)
    {
        if (icon.Ability == null || _detached != null || _gridManager?.Player == null) return;
        var entity = _gridManager.GridState.GetEntityByUid(_labelUid);
        if (entity == null) return;
        _holdingRangePreview = true;
        _gridManager.Player.BeginAbilityRangePreview(icon.Ability, new GridSource(_gridManager.GridState, entity.Position, entity));
    }

    private void EndRangePreview()
    {
        if (!_holdingRangePreview) return;
        _holdingRangePreview = false;
        _gridManager?.Player?.EndAbilityRangePreview();
    }

    private Rect PanelTooltipAnchor(RectTransform fallback)
    {
        var panelRect = _unit != null && _unit.transform.parent is RectTransform parent ? parent : fallback;
        var panelCorners = new Vector3[4];
        panelRect.GetWorldCorners(panelCorners);
        return Rect.MinMaxRect(panelCorners[0].x, panelCorners[0].y, panelCorners[2].x, panelCorners[2].y);
    }

    private void ShowTooltip(Icon icon)
    {
        var state = _gridManager.GridState;
        var content = icon.Ability != null ? TooltipText.ForAbility(icon.Ability, state, icon.Source.Entity)
            : TooltipText.ForStatus(icon.Status, state);
        var sourceRect = (RectTransform)icon.Portrait.transform;
        if (_useTriggerSlots) _tooltips.OpenRoot(this, content, sourceRect, PanelTooltipAnchor(sourceRect), TooltipSide.Above);
        else _tooltips.OpenRoot(this, content, sourceRect, TooltipSide.Right);
        _tooltipIcon = icon;
        _tooltipSource = sourceRect;
        RefreshPortraitBorders();
    }

    private void TogglePortraitTooltip()
    {
        var rect = (RectTransform)_portrait.transform;
        var entity = _detached ?? _gridManager.GridState.GetEntityByUid(_labelUid);
        if (_tooltips.IsOpenFor(this, rect) || entity == null)
        {
            HideTooltip();
            return;
        }
        if (_useTriggerSlots) _tooltips.OpenRoot(this, TooltipText.ForEntity(entity), rect, PanelTooltipAnchor(rect), TooltipSide.Above);
        else _tooltips.OpenRoot(this, TooltipText.ForEntity(entity), rect, TooltipSide.Right);
        _tooltipIcon = null;
        _tooltipSource = rect;
        RefreshPortraitBorders();
    }

    private void HideTooltip()
    {
        _tooltips.Close(this);
        _tooltipIcon = null;
        _tooltipSource = null;
        RefreshPortraitBorders();
    }

    private void OnTooltipClosed()
    {
        _tooltipIcon = null;
        _tooltipSource = null;
        RefreshPortraitBorders();
    }

    private void OnEntityLinkHeld(string unitId)
    {
        if (!IdRegistry<EntityConfig>.TryGet(unitId, out var config))
        {
            return;
        }
        var current = _detached ?? _gridManager.GridState.GetEntityByUid(_labelUid);
        var seat = current != null && current.TryGetComponent<ControlComponent>(out var control) && control.PlayerController > 0
            ? control.PlayerController
            : _gridManager.LocalSeat;
        var entity = _gridManager.GridState.Definition.CreateEntity(config, seat);
        ShowDetached(entity);
    }

    private void RefreshPortraitBorders()
    {
        var activeId = _gridManager != null && _gridManager.Player != null ? _gridManager.Player.ActiveAbilityId : null;
        if (_portrait != null)
            _portrait.SetArmed(_tooltips != null && _tooltips.IsOpenFor(this, (RectTransform)_portrait.transform));
        foreach (var icon in _icons)
            icon.Portrait.SetArmed(icon.Ability.Id == activeId || IsShowing(icon));
        foreach (var icon in _statusIcons)
        {
            var armed = (icon.Status.Config.ExpireAfterTriggered && icon.Status.Param != 0) || IsShowing(icon);
            icon.Portrait.SetArmed(armed);
        }
    }

    private bool IsShowing(Icon icon) => ReferenceEquals(_tooltipIcon, icon) && _tooltips.IsOpenFor(this, _tooltipSource);

    private void OnInputChanged(GridSource? source)
    {
        ClearMenu();
        if (IsCardManaMode()) return;
        if (source?.Entity != null)
        {
            DisplayEntityInfo(source.Value);
            SetPanelVisible(true);
            return;
        }
        if (!source.HasValue)
        {
            SyncSummonSelection();
            return;
        }
        SetPanelVisible(true);
    }

    private bool IsCardManaMode()
    {
        return _gridManager != null
            && _gridManager.IsGameStarted
            && _gridManager.GridState != null
            && _gridManager.GridState.Definition.CardManaMode;
    }

    private void SetPanelVisible(bool panelVisible)
    {
        if (_panelFill != null) _panelFill.SetActive(panelVisible);
    }

    private void DisplayEntityInfo(GridSource source)
    {
        var entity = source.Entity;
        if (entity == null)
            return;
        if (!IdRegistry<EntityAssets>.TryGet(entity.Id, out var entityAssets))
            return;
        _unit.SetActive(true);
        if (_unitName != null)
        {
            _unitName.gameObject.SetActive(_useTriggerSlots || _detached != null);
            _unitName.text = DisplayNames.Of(entity);
        }
        var hasHealth = entity.TryGetComponent<HealthComponent>(out _);
        _portrait.Init(entityAssets.Model2D);
        _portrait.SetCost(_useTriggerSlots ? null : IdRegistry<EntityConfig>.TryGet(entity.Id, out var config) ? config.Cost : 0);
        _portrait.SetHealthVisible(hasHealth);
        _portrait.Health.SetOwner(entity, _gridManager.ViewerSide);
        _labelUid = entity.Uid;

        if (entity.TryGetComponent<AbilityComponent>(out var abilities))
            AddAbilityIcons(abilities, source);
        RenderShown();
    }

    private void AddAbilityIcons(AbilityComponent abilities, GridSource source)
    {
        Log($"Selection info: {source.Entity.Id}, abilities={abilities.List.Count}");
        var limit = _useTriggerSlots ? Mathf.Min(abilities.List.Count, _maxAbilitySlots) : abilities.List.Count;
        for (var i = 0; i < limit; i++)
        {
            var ability = abilities.List[i];
            var portrait = Instantiate(_abilityIconPrefab, _container);
            var icon = new Icon
            {
                Portrait = portrait,
                Ability = ability,
                Source = source,
            };
            icon.Portrait.Configure(_abilityElements);
            icon.Portrait.PlaceCounter(_abilityCounterCorner);
            icon.Portrait.Init(ResolveAbilityIcon(ability));
            icon.Portrait.Button.OnClickCompleted += () => OnIconClicked(icon);
            icon.Portrait.Button.OnHoldTriggered += () => BeginRangePreview(icon);
            icon.Portrait.Button.OnHoldEnded += EndRangePreview;
            _icons.Add(icon);
        }
        LayoutRebuilder.ForceRebuildLayoutImmediate(_container);
        RefreshPortraitBorders();
    }

    private Sprite ResolveAbilityIcon(Ability ability)
    {
        if (!_useTriggerSlots)
        {
            return IdRegistry<AbilityVisuals>.TryGet(ability.Id, out var visuals) ? visuals.Icon : null;
        }
        if (ability.IsCastable && _moveIcon != null) return _moveIcon;
        var trigger = ability.Trigger;
        if (trigger != null)
        {
            if (trigger.On == GameEvent.Moved && _onMoveIcon != null) return _onMoveIcon;
            if (trigger.On is GameEvent.TurnStart or GameEvent.TurnEnd && _onTurnEndIcon != null) return _onTurnEndIcon;
            if (trigger.On == GameEvent.Died && _onDeathIcon != null) return _onDeathIcon;
            if (trigger.On is GameEvent.DamageDealt or GameEvent.DamageTaken or GameEvent.DamageBlocked or GameEvent.HealthReduced && _passiveIcon != null) return _passiveIcon;
            if (_specialIcon != null) return _specialIcon;
        }
        if (_passiveIcon != null) return _passiveIcon;
        return IdRegistry<AbilityVisuals>.TryGet(ability.Id, out var fallback) ? fallback.Icon : null;
    }

    private void RenderAbilities(Entity real, Entity shown)
    {
        if (real == null || shown == null) return;
        if (!real.TryGetComponent<AbilityComponent>(out var realAbilities)
            || !shown.TryGetComponent<AbilityComponent>(out var shownAbilities)) return;
        var seat = _gridManager.LocalSeat;
        for (var i = 0; i < _icons.Count; i++)
        {
            var castable = _detached != null || !realAbilities.List[i].IsCastable
                || _gridManager.GridState.CanCastAt(real.Position, realAbilities.List[i], seat);
            RenderAbility(_icons[i].Portrait, shown, shownAbilities.List[i], castable);
        }
    }

    private void RenderAbility(SquarePortrait portrait, Entity holder, Ability shown, bool castable)
    {
        if (shown.HasCounter) portrait.SetCount(shown.CounterFor(holder));
        portrait.SetCooldown(shown.IsDelayed ? shown.DelayRemaining : null);
        var disabledTint = UIPalette.Active != null ? UIPalette.Active.DisabledTint : new Color(1f, 1f, 1f, 128f / 255f);
        portrait.SetImageColor(castable || !shown.IsCastable ? Color.white : disabledTint);
    }

    private void RenderStatuses(Entity shown)
    {
        UnityUtil.DestroyAllChildren(_statusContainer.gameObject);
        _statusIcons.Clear();
        if (shown == null || !shown.TryGetComponent<StatusComponent>(out var statuses)) return;
        foreach (var status in statuses.Statuses)
        {
            var sprite = ResolveStatusIcon(status);
            if (sprite == null) continue;
            var icon = new Icon { Portrait = Instantiate(_statusIconPrefab, _statusContainer), Status = status };
            icon.Portrait.Configure(_statusElements);
            icon.Portrait.PlaceCounter(_statusCounterCorner);
            icon.Portrait.Init(sprite);
            var signed = status.Config.Counter == StatusCounter.Signed;
            icon.Portrait.SetCount(signed || status.Count > 0 ? status.Count : null, signed && status.Id != "Speed");
            icon.Portrait.Button.OnClickCompleted += () => OnIconClicked(icon);
            _statusIcons.Add(icon);
        }
        RefreshPortraitBorders();
    }

    private static Sprite ResolveStatusIcon(Status status)
    {
        if (IdRegistry<StatusAssets>.TryGet(status.Id, out var statusAssets)) return statusAssets.Icon;
        var sourceAbility = status.Config.SourceAbility;
        if (!string.IsNullOrEmpty(sourceAbility) && IdRegistry<AbilityVisuals>.TryGet(sourceAbility, out var abilityVisuals))
            return abilityVisuals.Icon;
        return null;
    }

    private void RenderHealth(Entity real, Entity shown)
    {
        if (real == null || !real.TryGetComponent<HealthComponent>(out var health)) return;
        var next = shown != null && shown.TryGetComponent<HealthComponent>(out var shownHealth) ? shownHealth.Current : 0;
        _portrait.Health.SetHealthCount(next);
        _portrait.Health.SetPrevious(health.Current);
        _portrait.Health.SetDead(shown == null);
    }

    private void ClearMenu()
    {
        EndRangePreview();
        HideTooltip();
        _unit.SetActive(false);
        SetPanelVisible(false);
        foreach (var icon in _icons)
        {
            icon.Portrait.gameObject.SetActive(false);
            Destroy(icon.Portrait.gameObject);
        }
        _detached = null;
        _summonUnitId = null;
        _icons.Clear();
        _statusIcons.Clear();
        if (_statusContainer != null) UnityUtil.DestroyAllChildren(_statusContainer.gameObject);
    }
}
