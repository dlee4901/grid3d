using System;
using UnityEngine;

public enum UIColorRole { PanelFace, TooltipFace }

[CreateAssetMenu(fileName = "UIPalette", menuName = "Grid3D/UI Palette")]
public class UIPalette : ScriptableObject
{
    public static UIPalette Active { get; private set; }

    [Header("Global Colors")]
    [SerializeField] private GlobalPalette _global;
    [SerializeField] private CardPalette _cardPalette;

    [Header("Panel & Tooltip Backgrounds")]
    [SerializeField] private Color _panelFace = new(128f / 255f, 128f / 255f, 128f / 255f, 128f / 255f);
    [SerializeField] private Color _tooltipFace = new(128f / 255f, 128f / 255f, 128f / 255f, 1f);

    [Header("Button Frames & Active Highlights")]
    [SerializeField] private Color _buttonFill = new(64f / 255f, 64f / 255f, 64f / 255f, 1f);
    [SerializeField] private Color _buttonBorder = new(160f / 255f, 160f / 255f, 160f / 255f, 1f);
    [SerializeField] private Color _lit = Color.white;
    [SerializeField] private Color _controlsLit = Color.white;

    [Header("Portrait & Resource Counters")]
    [SerializeField] private Color _captureCounter = new(56f / 255f, 224f / 255f, 152f / 255f, 1f);
    [SerializeField] private Color _capturePipEmpty = new(1f, 1f, 1f, 64f / 255f);
    [SerializeField] private Color _counterDefault = new(128f / 255f, 128f / 255f, 128f / 255f, 1f);
    [SerializeField] private Color _counterCost = new(192f / 255f, 144f / 255f, 0f, 1f);
    [SerializeField] private Color _counterCooldown = Color.white;
    [SerializeField] private Color _counterDimmed = new(128f / 255f, 128f / 255f, 128f / 255f, 1f);

    [Header("Status & Cooldown Badges")]
    [SerializeField] private Color _buffBadge = new(40f / 255f, 112f / 255f, 64f / 255f, 1f);
    [SerializeField] private Color _debuffBadge = new(144f / 255f, 40f / 255f, 48f / 255f, 1f);
    [SerializeField] private Color _neutralBadge = new(48f / 255f, 64f / 255f, 80f / 255f, 1f);
    [SerializeField] private Color _cooldownBadge = new(176f / 255f, 96f / 255f, 24f / 255f, 1f);
    [SerializeField] private Color _delayBadge = new(144f / 255f, 40f / 255f, 48f / 255f, 1f);
    [SerializeField] private Color _startCooldownBadge = new(72f / 255f, 84f / 255f, 104f / 255f, 1f);
    [SerializeField] private Color _rangePanelFace = new(96f / 255f, 96f / 255f, 104f / 255f, 1f);

    [Header("Player Header & Action Indicators")]
    [SerializeField] private Color _activeText = Color.white;
    [SerializeField] private Color _inactiveText = new(1f, 1f, 1f, 128f / 255f);
    [SerializeField] private Color _actionActive = new(1f, 212f / 255f, 64f / 255f, 1f);
    [SerializeField] private Color _actionInactive = new(160f / 255f, 160f / 255f, 160f / 255f, 128f / 255f);

    [Header("Interactive & Disabled States")]
    [SerializeField] private Color _disabledTint = new(1f, 1f, 1f, 128f / 255f);
    [SerializeField] private Color _emptySlotTint = new(1f, 1f, 1f, 32f / 255f);
    [SerializeField] private Color _placedTint = new(96f / 255f, 96f / 255f, 96f / 255f, 1f);
    [SerializeField] private Color _unavailableText = new(1f, 1f, 1f, 64f / 255f);
    [SerializeField] private Color _selectedText = Color.white;
    [SerializeField] private Color _unselectedText = new(1f, 1f, 1f, 64f / 255f);

    [Header("Tooltip Rich-Text Accents")]
    [SerializeField] private Color _tooltipBuffed = new(128f / 255f, 232f / 255f, 128f / 255f, 1f);
    [SerializeField] private Color _tooltipNerfed = new(1f, 128f / 255f, 112f / 255f, 1f);
    [SerializeField] private Color _tooltipLink = new(176f / 255f, 216f / 255f, 1f, 1f);
    [SerializeField] private Color _tooltipKind = new(160f / 255f, 160f / 255f, 168f / 255f, 1f);
    [SerializeField] private Color _tooltipTrigger = new(176f / 255f, 216f / 255f, 1f, 1f);
    [SerializeField] private Color _tooltipPassive = new(128f / 255f, 232f / 255f, 128f / 255f, 1f);
    [SerializeField] private Color _triggerBadgeFill = new(58f / 255f, 79f / 255f, 102f / 255f, 1f);
    [SerializeField] private Color _passiveBadgeFill = new(58f / 255f, 90f / 255f, 68f / 255f, 1f);
    [SerializeField] private Color _moveBadgeFill = new(62f / 255f, 66f / 255f, 74f / 255f, 1f);
    [SerializeField] private Color _stepNumberFill = new(50f / 255f, 52f / 255f, 58f / 255f, 1f);
    [SerializeField] private Color _stepNumberBorder = new(120f / 255f, 122f / 255f, 128f / 255f, 1f);

    [Header("Ability Shape Preview Glyphs")]
    [SerializeField] private Color _glyphEmpty = new(1f, 1f, 1f, 32f / 255f);
    [SerializeField] private Color _glyphCaster = new(1f, 192f / 255f, 64f / 255f, 1f);
    [SerializeField] private Color _glyphDirection = Color.white;
    [SerializeField] private Color _glyphArea = new(1f, 128f / 255f, 96f / 255f, 1f);
    [SerializeField] private Color _glyphTarget = new(176f / 255f, 216f / 255f, 1f, 112f / 255f);
    [SerializeField] private Color _glyphProjectile = new(1f, 128f / 255f, 96f / 255f, 80f / 255f);
    [SerializeField] private Color _glyphSpread = new(128f / 255f, 220f / 255f, 1f, 80f / 255f);
    [SerializeField] private Color _glyphMove = new(1f, 1f, 1f, 224f / 255f);

    [Header("Team Builder Filter Chips")]
    [SerializeField] private Color _filterOn = new(1f, 192f / 255f, 64f / 255f, 1f);
    [SerializeField] private Color _filterOff = new(0f, 0f, 0f, 64f / 255f);
    [SerializeField] private Color _filterOnText = new(32f / 255f, 32f / 255f, 48f / 255f, 1f);
    [SerializeField] private Color _filterOffText = Color.white;

    public event Action Changed;

    public GlobalPalette Global => _global;
    public CardPalette Card => _cardPalette;
    public Color ButtonFill => _buttonFill;
    public Color ButtonBorder => _buttonBorder;
    public Color Lit => _lit;
    public Color ControlsLit => _global != null ? _global.Selection : _controlsLit;
    public Color CaptureCounter => _captureCounter;
    public Color CapturePipEmpty => _capturePipEmpty;
    public Color CounterDefault => _counterDefault;
    public Color CounterCost => _counterCost;
    public Color CounterCooldown => _counterCooldown;
    public Color CounterDimmed => _counterDimmed;
    public Color CooldownBadge => _cooldownBadge;
    public Color DelayBadge => _delayBadge;
    public Color StartCooldownBadge => _startCooldownBadge;
    public Color RangePanelFace => _rangePanelFace;
    public Color ActiveText => _activeText;
    public Color InactiveText => _inactiveText;
    public Color ActionActive => _actionActive;
    public Color ActionInactive => _actionInactive;
    public Color DisabledTint => _disabledTint;
    public Color EmptySlotTint => _emptySlotTint;
    public Color PlacedTint => _placedTint;
    public Color UnavailableText => _unavailableText;
    public Color SelectedText => _selectedText;
    public Color UnselectedText => _unselectedText;
    public Color TooltipBuffed => _tooltipBuffed;
    public Color TooltipNerfed => _tooltipNerfed;
    public Color TooltipLink => _tooltipLink;
    public Color TooltipKind => _tooltipKind;
    public Color TooltipTrigger => _tooltipTrigger;
    public Color TooltipPassive => _tooltipPassive;
    public Color TriggerBadgeFill => _triggerBadgeFill;
    public Color PassiveBadgeFill => _passiveBadgeFill;
    public Color MoveBadgeFill => _moveBadgeFill;
    public Color StepNumberFill => _stepNumberFill;
    public Color StepNumberBorder => _stepNumberBorder;
    public Color GlyphEmpty => _glyphEmpty;
    public Color GlyphCaster => _glyphCaster;
    public Color GlyphDirection => _glyphDirection;
    public Color GlyphArea => _glyphArea;
    public Color GlyphTarget => _glyphTarget;
    public Color GlyphProjectile => _glyphProjectile;
    public Color GlyphSpread => _glyphSpread;
    public Color GlyphMove => _glyphMove;
    public Color FilterOn => _filterOn;
    public Color FilterOff => _filterOff;
    public Color FilterOnText => _filterOnText;
    public Color FilterOffText => _filterOffText;

    public Color StatusBadgeColor(StatusPolarity polarity) => polarity switch
    {
        StatusPolarity.Buff => _buffBadge,
        StatusPolarity.Debuff => _debuffBadge,
        _ => _neutralBadge
    };

    public Color ColorFor(UIColorRole role) => role switch
    {
        UIColorRole.PanelFace => _panelFace,
        UIColorRole.TooltipFace => _tooltipFace,
        _ => throw new ArgumentOutOfRangeException(nameof(role), role, null)
    };

    public Color TeamColorFor(Entity entity, int viewerSide)
        => _global.TeamColorFor(entity, viewerSide);

    public Color TeamColorForSide(int side, int viewerSide)
        => _global.TeamColorForSide(side, viewerSide);

    private void OnEnable()
    {
        Active = this;
        BindGlobal();
    }

    private void OnDisable()
    {
        if (_global != null) _global.Changed -= NotifyChanged;
    }

    private void OnValidate()
    {
        BindGlobal();
        NotifyChanged();
    }

    private void BindGlobal()
    {
        if (_global == null) return;
        _global.Changed -= NotifyChanged;
        _global.Changed += NotifyChanged;
    }

    private void NotifyChanged() => Changed?.Invoke();
}
