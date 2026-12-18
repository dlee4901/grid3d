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
    [SerializeField] private Color32 _panelFace = new(128, 128, 128, 128);
    [SerializeField] private Color32 _tooltipFace = new(128, 128, 128, 255);

    [Header("Button Frames & Active Highlights")]
    [SerializeField] private Color32 _buttonFill = new(64, 64, 64, 255);
    [SerializeField] private Color32 _buttonBorder = new(160, 160, 160, 255);
    [SerializeField] private Color32 _lit = new(255, 255, 255, 255);
    [SerializeField] private Color32 _controlsLit = new(255, 255, 255, 255);

    [Header("Portrait & Resource Counters")]
    [SerializeField] private Color32 _capturePipEmpty = new(255, 255, 255, 64);
    [SerializeField] private Color32 _counterDefault = new(128, 128, 128, 255);
    [SerializeField] private Color32 _counterCost = new(192, 144, 0, 255);
    [SerializeField] private Color32 _counterCooldown = new(255, 255, 255, 255);
    [SerializeField] private Color32 _counterDimmed = new(128, 128, 128, 255);

    [Header("Status & Cooldown Badges")]
    [SerializeField] private Color32 _buffBadge = new(40, 112, 64, 255);
    [SerializeField] private Color32 _debuffBadge = new(144, 40, 48, 255);
    [SerializeField] private Color32 _neutralBadge = new(48, 64, 80, 255);
    [SerializeField] private Color32 _cooldownBadge = new(176, 96, 24, 255);

    [Header("Player Header & Action Indicators")]
    [SerializeField] private Color32 _activeText = new(255, 255, 255, 255);
    [SerializeField] private Color32 _inactiveText = new(255, 255, 255, 128);
    [SerializeField] private Color32 _actionActive = new(255, 212, 64, 255);
    [SerializeField] private Color32 _actionInactive = new(160, 160, 160, 128);

    [Header("Interactive & Disabled States")]
    [SerializeField] private Color32 _disabledTint = new(255, 255, 255, 128);
    [SerializeField] private Color32 _emptySlotTint = new(255, 255, 255, 32);
    [SerializeField] private Color32 _placedTint = new(96, 96, 96, 255);
    [SerializeField] private Color32 _unavailableText = new(255, 255, 255, 64);
    [SerializeField] private Color32 _selectedText = new(255, 255, 255, 255);
    [SerializeField] private Color32 _unselectedText = new(255, 255, 255, 64);

    [Header("Tooltip Rich-Text Accents")]
    [SerializeField] private Color32 _tooltipBuffed = new(128, 232, 128, 255);
    [SerializeField] private Color32 _tooltipNerfed = new(255, 128, 112, 255);
    [SerializeField] private Color32 _tooltipLink = new(176, 216, 255, 255);
    [SerializeField] private Color32 _tooltipKind = new(160, 160, 168, 255);

    [Header("Ability Shape Preview Glyphs")]
    [SerializeField] private Color32 _glyphEmpty = new(255, 255, 255, 32);
    [SerializeField] private Color32 _glyphCaster = new(255, 192, 64, 255);
    [SerializeField] private Color32 _glyphDirection = new(255, 255, 255, 255);
    [SerializeField] private Color32 _glyphArea = new(255, 128, 96, 255);

    [Header("Team Builder Filter Chips")]
    [SerializeField] private Color32 _filterOn = new(255, 192, 64, 255);
    [SerializeField] private Color32 _filterOff = new(0, 0, 0, 64);
    [SerializeField] private Color32 _filterOnText = new(32, 32, 48, 255);
    [SerializeField] private Color32 _filterOffText = new(255, 255, 255, 255);

    public event Action Changed;

    public SharedPalette Shared => _shared;
    public Color32 ButtonFill => _buttonFill;
    public Color32 ButtonBorder => _buttonBorder;
    public Color32 Lit => _lit;
    public Color32 ControlsLit => _controlsLit;
    public Color32 CaptureCounter => _shared.Capture;
    public Color32 CapturePipEmpty => _capturePipEmpty;
    public Color32 CounterDefault => _counterDefault;
    public Color32 CounterCost => _counterCost;
    public Color32 CounterCooldown => _counterCooldown;
    public Color32 CounterDimmed => _counterDimmed;
    public Color32 CooldownBadge => _cooldownBadge;
    public Color32 ActiveText => _activeText;
    public Color32 InactiveText => _inactiveText;
    public Color32 ActionActive => _actionActive;
    public Color32 ActionInactive => _actionInactive;
    public Color32 DisabledTint => _disabledTint;
    public Color32 EmptySlotTint => _emptySlotTint;
    public Color32 PlacedTint => _placedTint;
    public Color32 UnavailableText => _unavailableText;
    public Color32 SelectedText => _selectedText;
    public Color32 UnselectedText => _unselectedText;
    public Color32 TooltipBuffed => _tooltipBuffed;
    public Color32 TooltipNerfed => _tooltipNerfed;
    public Color32 TooltipLink => _tooltipLink;
    public Color32 TooltipKind => _tooltipKind;
    public Color32 GlyphEmpty => _glyphEmpty;
    public Color32 GlyphCaster => _glyphCaster;
    public Color32 GlyphDirection => _glyphDirection;
    public Color32 GlyphArea => _glyphArea;
    public Color32 FilterOn => _filterOn;
    public Color32 FilterOff => _filterOff;
    public Color32 FilterOnText => _filterOnText;
    public Color32 FilterOffText => _filterOffText;

    public Color32 StatusBadgeColor(StatusPolarity polarity) => polarity switch
    {
        StatusPolarity.Buff => _buffBadge,
        StatusPolarity.Debuff => _debuffBadge,
        _ => _neutralBadge
    };

    public Color32 ColorFor(UIColorRole role) => role switch
    {
        UIColorRole.PanelFace => _panelFace,
        UIColorRole.TooltipFace => _tooltipFace,
        _ => throw new ArgumentOutOfRangeException(nameof(role), role, null)
    };

    public Color32 TeamColorFor(Entity entity, int viewerSide)
        => _shared.TeamColorFor(entity, viewerSide);

    public Color32 TeamColorForSide(int side, int viewerSide)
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
