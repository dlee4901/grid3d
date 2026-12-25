using System;
using TMPro;
using UnityEngine;

[CreateAssetMenu(fileName = "CardPalette", menuName = "Grid3D/Card Palette")]
public class CardPalette : ScriptableObject
{
    public static CardPalette Active { get; private set; }
    public static event Action AnyChanged;
    private static CardPalette _fallback;

    [Header("Global Colors")]
    [SerializeField] private GlobalPalette _global;

    [Header("Card Dimensions & Frame")]
    [SerializeField] private float _cardWidth = 288f;
    [SerializeField] private float _cardAspectRatio = 1.5f;
    [SerializeField] private float _borderThickness = 4f;
    [SerializeField] private int _outerCornerRadius = 8;
    [SerializeField] private float _portraitSize = 112f;
    [SerializeField] private float _restingPeekHeight = 131f;
    [SerializeField] private float _expandedSlideExtra = 12f;
    [SerializeField] private float _mulliganAlpha = 0.52f;
    [SerializeField] private float _headerOutlineThickness = 2f;
    [SerializeField] private bool _showPortraitFrame;

    [Header("Card Frame & Surfaces")]
    [SerializeField] private Color32 _cardBodyFill = new Color32(32, 36, 44, 255);
    [SerializeField] private Color32 _headerFill = new Color32(26, 29, 35, 255);
    [SerializeField] private float _sectionDividerThickness = 2f;
    [SerializeField, Range(0f, 1f)] private float _sectionAccentFillBlend = 0.125f;
    [SerializeField] private Color32 _portraitFrameBorder = new Color32(47, 53, 66, 255);
    [SerializeField] private Color32 _cardNeutralBorder = new Color32(58, 65, 78, 255);
    [SerializeField] private Color32 _cardPlayableBorder = new Color32(255, 255, 255, 255);
    [SerializeField] private Color32 _mulliganGreyOverlay = new Color32(18, 21, 27, 150);

    [Header("Header & Mana")]
    [SerializeField] private Color32 _titleColor = new Color32(246, 248, 252, 255);
    [SerializeField] private Color32 _bodyTextColor = new Color32(226, 231, 240, 255);
    [SerializeField] private Color32 _manaFill = new Color32(24, 106, 214, 255);
    [SerializeField] private Color32 _manaBorder = new Color32(106, 190, 255, 255);
    [SerializeField] private float _manaDiamondSlotSize = 54f;
    [SerializeField] private float _manaDiamondInnerSize = 34f;
    [SerializeField] private Color32 _healthFill = new Color32(238, 76, 42, 255);
    [SerializeField] private Color32 _healthBorder = new Color32(255, 134, 142, 255);
    [SerializeField] private float _healthBadgeSize = 40f;

    [Header("Fonts (Optional Per-Section Overrides)")]
    [SerializeField] private TMP_FontAsset _titleFont;
    [SerializeField] private TMP_FontAsset _manaFont;
    [SerializeField] private TMP_FontAsset _triggerFont;
    [SerializeField] private TMP_FontAsset _bodyFont;
    [SerializeField] private TMP_FontAsset _pillFont;

    [Header("Font Sizes")]
    [SerializeField] private float _headerFontSize = 22f;
    [SerializeField] private float _headerLineSpacing = -35f;
    [SerializeField] private float _manaFontSize = 28f;
    [SerializeField] private float _healthFontSize = 22f;
    [SerializeField] private float _pillFontSize = 16f;
    [SerializeField] private float _statBadgeFontSize = 16f;
    [SerializeField] private float _bodyFontSize = 18f;

    [Header("Row Heights & Padding")]
    [SerializeField] private int _borderPadding = 8;
    [SerializeField] private int _sectionBottomPadding = 6;
    [SerializeField] private float _tabRowHeight = 26f;
    [SerializeField] private float _bodyRowHeight = 24f;
    [SerializeField] private float _sharpPillHeight = 22f;
    [SerializeField] private float _roundedPillHeight = 20f;
    [SerializeField] private float _columnSpacing = 8f;
    [SerializeField] private float _inlineSpacing = 5f;
    [SerializeField] private int _sharpPillPadHorizontal = 5;
    [SerializeField] private int _roundedPillPadHorizontal = 6;
    [SerializeField] private float _pillInnerSpacing = 3f;
    [SerializeField] private float _sharpPillIconSize = 11f;
    [SerializeField] private float _roundedPillIconSize = 14f;
    [SerializeField] private int _roundedPillCornerRadius = 5;
    [SerializeField] private float _triggerTabHeight = 20f;
    [SerializeField] private int _triggerTabCornerRadius = 4;
    [SerializeField] private int _triggerTabFlareRadius = 5;
    [SerializeField] private int _triggerTabPadHorizontal = 7;
    [SerializeField] private int _triggerTabPadTop = 2;
    [SerializeField] private int _triggerTabPadBottom = 2;

    [Header("Mini Grid")]
    [SerializeField] private Color32 _miniGridArrowColor = new Color32(150, 160, 178, 255);
    [SerializeField] private Color32 _miniGridMarkColor = new Color32(246, 248, 252, 255);
    [SerializeField] private Color32 _miniGridSpellCenterColor = new Color32(246, 248, 252, 255);
    [SerializeField] private float _miniGridWaveLineThicknessRatio = 0.18f;
    [SerializeField] private float _miniGridWaveLineInsetRatio = 0.12f;
    [SerializeField] private float _miniGridProjectileDotScale = 0.42f;
    [SerializeField] private float _miniGridCellGap = 2f;
    [SerializeField] private float _miniGridDualSpacing = 4f;
    [SerializeField] private float _miniGridMaxCellSize = 24f;
    [SerializeField] private float _miniGridMaxSizePortraitRatio = 0.4f;
    [SerializeField] private float _miniGridArrowWidth = 12f;
    [SerializeField] private float _miniGridArrowHeight = 16f;
    [SerializeField] private float _miniGridMultiArrowScale = 0.92f;
    [SerializeField] private float _miniGridSingleArrowScale = 0.86f;
    [SerializeField] private bool _miniGridAlignTop = true;
    [SerializeField] private Color32 _miniGridBracketColor = new Color32(255, 255, 255, 255);
    [SerializeField] private float _miniGridBracketThickness = 2f;
    [SerializeField] private float _miniGridBracketLength = 8f;
    [SerializeField] private float _miniGridBracketOutset = 4f;

    [Header("Tabs & Stat Badges")]
    [SerializeField] private Color32 _tabFill = new Color32(34, 41, 52, 255);
    [SerializeField] private Color32 _tabText = new Color32(228, 236, 248, 255);
    [SerializeField] private Color32 _spellTagFill = new Color32(84, 52, 128, 255);
    [SerializeField] private Color32 _spellTagText = new Color32(238, 224, 255, 255);
    [SerializeField] private Color32 _delayIconColor = new Color32(245, 176, 82, 255);
    [SerializeField] private Color32 _statBadgeFill = new Color32(19, 22, 27, 255);
    [SerializeField] private Color32 _statBadgeText = new Color32(255, 255, 255, 255);
    [SerializeField] private Color32 _statBadgeDivider = new Color32(49, 55, 67, 255);
    [SerializeField] private Color32 _damageIconColor = new Color32(255, 123, 114, 255);
    [SerializeField] private Color32 _keywordBadgeLabelColor = new Color32(240, 192, 108, 255);

    [Header("Debug")]
    [SerializeField] private bool _debugPaintRowSections;
    [SerializeField] private Color32 _debugIdRowColor = new Color32(196, 152, 64, 96);
    [SerializeField] private Color32 _debugTabRowColor = new Color32(196, 88, 64, 96);
    [SerializeField] private Color32 _debugBodyRowEvenColor = new Color32(64, 136, 196, 96);
    [SerializeField] private Color32 _debugBodyRowOddColor = new Color32(64, 176, 128, 96);

    public float CardWidth => Mathf.Max(1f, _cardWidth);
    public float CardAspectRatio => Mathf.Max(0.1f, _cardAspectRatio);
    public float CardHeight => CardWidth * CardAspectRatio;
    public float BorderThickness => Mathf.Max(0f, _borderThickness);
    public int OuterCornerRadius => Mathf.Max(0, _outerCornerRadius);
    public float PortraitSize => Mathf.Max(1f, _portraitSize);
    public float RestingPeekHeight => Mathf.Max(1f, _restingPeekHeight);
    public float ExpandedSlideExtra => _expandedSlideExtra;
    public float MulliganAlpha => Mathf.Clamp01(_mulliganAlpha);
    public float HeaderOutlineThickness => Mathf.Max(2f, _headerOutlineThickness);
    public bool ShowPortraitFrame => _showPortraitFrame;

    public Color32 CardBodyFill => _cardBodyFill;
    public Color32 HeaderFill => _headerFill;
    public float SectionDividerThickness => Mathf.Max(1f, _sectionDividerThickness);
    public float SectionAccentFillBlend => Mathf.Clamp01(_sectionAccentFillBlend);
    public Color32 PortraitFrameBorder => _portraitFrameBorder;
    public Color32 CardNeutralBorder => _cardNeutralBorder;
    public Color32 CardPlayableBorder => _cardPlayableBorder;
    public Color32 MulliganGreyOverlay => _mulliganGreyOverlay;

    public Color32 TitleColor => _titleColor;
    public Color32 BodyTextColor => _bodyTextColor;
    public Color32 ManaFill => _global != null ? (Color32)_global.Mana : _manaFill;
    public Color32 ManaBorder => _manaBorder;
    public float ManaDiamondSlotSize => Mathf.Max(1f, _manaDiamondSlotSize);
    public float ManaDiamondInnerSize => Mathf.Max(1f, _manaDiamondInnerSize);
    public Color32 HealthFill => _global != null ? (Color32)_global.Health : _healthFill;
    public Color32 HealthBorder => _healthBorder;
    public float HealthBadgeSize => Mathf.Max(1f, _healthBadgeSize);

    public TMP_FontAsset TitleFont => _titleFont;
    public TMP_FontAsset ManaFont => _manaFont;
    public TMP_FontAsset TriggerFont => _triggerFont;
    public TMP_FontAsset BodyFont => _bodyFont;
    public TMP_FontAsset PillFont => _pillFont;

    public float HeaderFontSize => Mathf.Max(1f, _headerFontSize);
    public float HeaderLineSpacing => _headerLineSpacing;
    public float ManaFontSize => Mathf.Max(1f, _manaFontSize);
    public float HealthFontSize => Mathf.Max(1f, _healthFontSize);
    public float PillFontSize => Mathf.Max(1f, _pillFontSize);
    public float StatBadgeFontSize => Mathf.Max(1f, _statBadgeFontSize);
    public float BodyFontSize => Mathf.Max(1f, _bodyFontSize);

    public int BorderPadding => Mathf.Max(0, _borderPadding);
    public int SectionBottomPadding => Mathf.Max(0, _sectionBottomPadding);
    public float TabRowHeight => Mathf.Max(1f, _tabRowHeight);
    public float BodyRowHeight => Mathf.Max(1f, _bodyRowHeight);
    public float SharpPillHeight => Mathf.Max(1f, _sharpPillHeight);
    public float RoundedPillHeight => Mathf.Max(1f, _roundedPillHeight);
    public float ColumnSpacing => Mathf.Max(0f, _columnSpacing);
    public float InlineSpacing => Mathf.Max(0f, _inlineSpacing);
    public int SharpPillPadHorizontal => Mathf.Max(0, _sharpPillPadHorizontal);
    public int RoundedPillPadHorizontal => Mathf.Max(0, _roundedPillPadHorizontal);
    public float PillInnerSpacing => Mathf.Max(0f, _pillInnerSpacing);
    public float SharpPillIconSize => Mathf.Max(1f, _sharpPillIconSize);
    public float RoundedPillIconSize => Mathf.Max(1f, _roundedPillIconSize);
    public int RoundedPillCornerRadius => Mathf.Max(1, _roundedPillCornerRadius);
    public float TriggerTabHeight => Mathf.Max(1f, _triggerTabHeight);
    public int TriggerTabCornerRadius => Mathf.Max(0, _triggerTabCornerRadius);
    public int TriggerTabFlareRadius => Mathf.Max(0, _triggerTabFlareRadius);
    public int TriggerTabPadHorizontal => Mathf.Max(0, _triggerTabPadHorizontal);
    public int TriggerTabPadTop => Mathf.Max(0, _triggerTabPadTop);
    public int TriggerTabPadBottom => Mathf.Max(0, _triggerTabPadBottom);

    public Color32 MiniGridArrowColor => _miniGridArrowColor;
    public Color32 MiniGridMarkColor => _miniGridMarkColor;
    public Color32 MiniGridSpellCenterColor => _miniGridSpellCenterColor;
    public float MiniGridWaveLineThicknessRatio => Mathf.Clamp(_miniGridWaveLineThicknessRatio, 0.05f, 0.5f);
    public float MiniGridWaveLineInsetRatio => Mathf.Clamp(_miniGridWaveLineInsetRatio, 0f, 0.4f);
    public float MiniGridProjectileDotScale => Mathf.Clamp(_miniGridProjectileDotScale, 0.1f, 0.9f);
    public float MiniGridCellGap => Mathf.Max(2f, _miniGridCellGap);
    public float MiniGridDualSpacing => Mathf.Max(0f, _miniGridDualSpacing);
    public float MiniGridMaxCellSize => Mathf.Max(1f, _miniGridMaxCellSize);
    public float MiniGridMaxSizePortraitRatio => Mathf.Clamp01(_miniGridMaxSizePortraitRatio);
    public float MiniGridMaxSize => PortraitSize * MiniGridMaxSizePortraitRatio;
    public float MiniGridArrowWidth => Mathf.Max(1f, _miniGridArrowWidth);
    public float MiniGridArrowHeight => Mathf.Max(1f, _miniGridArrowHeight);
    public float MiniGridMultiArrowScale => Mathf.Clamp01(_miniGridMultiArrowScale);
    public float MiniGridSingleArrowScale => Mathf.Clamp01(_miniGridSingleArrowScale);
    public bool MiniGridAlignTop => _miniGridAlignTop;
    public Color32 MiniGridBracketColor => _miniGridBracketColor;
    public float MiniGridBracketThickness => Mathf.Max(1f, _miniGridBracketThickness);
    public float MiniGridBracketLength => Mathf.Max(1f, _miniGridBracketLength);
    public float MiniGridBracketOutset => Mathf.Max(0f, _miniGridBracketOutset);

    public Color32 TabFill => _tabFill;
    public Color32 TabText => _tabText;
    public Color32 SpellTagFill => _spellTagFill;
    public Color32 SpellTagText => _spellTagText;
    public Color32 DelayIconColor => _delayIconColor;
    public Color32 StatBadgeFill => _statBadgeFill;
    public Color32 StatBadgeText => _statBadgeText;
    public Color32 StatBadgeDivider => _statBadgeDivider;
    public Color32 DamageIconColor => _damageIconColor;
    public Color32 KeywordBadgeLabelColor => _keywordBadgeLabelColor;

    public bool DebugPaintRowSections => _debugPaintRowSections;
    public Color32 DebugIdRowColor => _debugIdRowColor;
    public Color32 DebugTabRowColor => _debugTabRowColor;
    public Color32 DebugBodyRowEvenColor => _debugBodyRowEvenColor;
    public Color32 DebugBodyRowOddColor => _debugBodyRowOddColor;

    public static CardPalette Resolve()
    {
        if (Active != null) return Active;
        if (UIPalette.Active != null && UIPalette.Active.Card != null)
        {
            Active = UIPalette.Active.Card;
            return Active;
        }
#if UNITY_EDITOR
        var editorAsset = UnityEditor.AssetDatabase.LoadAssetAtPath<CardPalette>("Assets/ScriptableObjects/Palettes/CardPalette.asset");
        if (editorAsset != null)
        {
            Active = editorAsset;
            return Active;
        }
#endif
        if (_fallback == null) _fallback = CreateInstance<CardPalette>();
        return _fallback;
    }

    public TMP_FontAsset ResolveFont(TMP_FontAsset overrideFont, TMP_FontAsset fallbackFont)
    {
        return overrideFont != null ? overrideFont : fallbackFont;
    }

    private void OnEnable()
    {
        Active = this;
        BindGlobal();
    }

    private void OnDisable()
    {
        if (_global != null) _global.Changed -= NotifyGlobalChanged;
    }

    private void OnValidate()
    {
        Active = this;
        BindGlobal();
        AnyChanged?.Invoke();
    }

    private void BindGlobal()
    {
        if (_global == null) return;
        _global.Changed -= NotifyGlobalChanged;
        _global.Changed += NotifyGlobalChanged;
    }

    private void NotifyGlobalChanged() => AnyChanged?.Invoke();
}
