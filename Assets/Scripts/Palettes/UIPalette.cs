using System;
using UnityEngine;

public enum UIColorRole { PanelFace, TooltipFace }

[CreateAssetMenu(fileName = "UIPalette", menuName = "Grid3D/UI Palette")]
public class UIPalette : ScriptableObject
{
    public static UIPalette Active { get; private set; }

    [Header("Shared Colors")]
    [SerializeField] private SharedPalette _shared;

    [Header("Panel & Tooltip Backgrounds")]
    [SerializeField] private Color _panelFace = new(128f / 255f, 128f / 255f, 128f / 255f, 128f / 255f);
    [SerializeField] private Color _tooltipFace = new(128f / 255f, 128f / 255f, 128f / 255f, 1f);

    [Header("Button Frames & Active Highlights")]
    [SerializeField] private Color _buttonFill = new(64f / 255f, 64f / 255f, 64f / 255f, 1f);
    [SerializeField] private Color _buttonBorder = new(160f / 255f, 160f / 255f, 160f / 255f, 1f);
    [SerializeField] private Color _lit = Color.white;
    [SerializeField] private Color _controlsLit = Color.white;

    [Header("Portrait & Resource Counters")]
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

    [Header("Ability Shape Preview Glyphs")]
    [SerializeField] private Color _glyphEmpty = new(1f, 1f, 1f, 32f / 255f);
    [SerializeField] private Color _glyphCaster = new(1f, 192f / 255f, 64f / 255f, 1f);
    [SerializeField] private Color _glyphDirection = Color.white;
    [SerializeField] private Color _glyphArea = new(1f, 128f / 255f, 96f / 255f, 1f);

    [Header("Team Builder Filter Chips")]
    [SerializeField] private Color _filterOn = new(1f, 192f / 255f, 64f / 255f, 1f);
    [SerializeField] private Color _filterOff = new(0f, 0f, 0f, 64f / 255f);
    [SerializeField] private Color _filterOnText = new(32f / 255f, 32f / 255f, 48f / 255f, 1f);
    [SerializeField] private Color _filterOffText = Color.white;

    public event Action Changed;

    public SharedPalette Shared => _shared;
    public Color ButtonFill => _buttonFill;
    public Color ButtonBorder => _buttonBorder;
    public Color Lit => _lit;
    public Color ControlsLit => _controlsLit;
    public Color CaptureCounter => _shared.Capture;
    public Color CapturePipEmpty => _capturePipEmpty;
    public Color CounterDefault => _counterDefault;
    public Color CounterCost => _counterCost;
    public Color CounterCooldown => _counterCooldown;
    public Color CounterDimmed => _counterDimmed;
    public Color CooldownBadge => _cooldownBadge;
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
    public Color GlyphEmpty => _glyphEmpty;
    public Color GlyphCaster => _glyphCaster;
    public Color GlyphDirection => _glyphDirection;
    public Color GlyphArea => _glyphArea;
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
        => _shared.TeamColorFor(entity, viewerSide);

    public Color TeamColorForSide(int side, int viewerSide)
        => _shared.TeamColorForSide(side, viewerSide);

    private void OnEnable()
    {
        Active = this;
        BindShared();
    }

    private void OnDisable()
    {
        if (_shared != null) _shared.Changed -= NotifyChanged;
    }

    private void OnValidate()
    {
        BindShared();
        NotifyChanged();
    }

    private void BindShared()
    {
        if (_shared == null) return;
        _shared.Changed -= NotifyChanged;
        _shared.Changed += NotifyChanged;
    }

    private void NotifyChanged() => Changed?.Invoke();
}
