using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CardItemView : LoggableBehaviour
{
    public const float CardWidth = 288f;
    public const float CardHeight = CardWidth * 1.5f;
    public const float BorderThickness = 4f;
    public const int OuterCornerRadius = 8;
    public const int InnerCornerRadius = 8;
    public const float DefaultPortraitSize = 112f;
    public const float RestingPeekHeight = 131f;

    private static readonly Color32 CardBodyFill = new Color32(32, 36, 44, 255);
    private static readonly Color32 BandEvenFill = new Color32(43, 48, 58, 255);
    private static readonly Color32 BandOddFill = new Color32(32, 36, 44, 255);
    private static readonly Color32 HeaderFill = new Color32(26, 29, 35, 255);
    private static readonly Color32 PortraitRecessFill = new Color32(19, 22, 27, 255);
    private static readonly Color32 PortraitFrameBorder = new Color32(47, 53, 66, 255);
    private static readonly Color32 TitleColor = new Color32(246, 248, 252, 255);
    private static readonly Color32 BodyTextColor = new Color32(226, 231, 240, 255);
    private static readonly Color32 MoveBadgeFill = new Color32(34, 41, 52, 255);
    private static readonly Color32 MoveBadgeBorder = new Color32(82, 96, 118, 255);
    private static readonly Color32 MoveBadgeText = new Color32(228, 236, 248, 255);
    private static readonly Color32 ManaFill = new Color32(24, 106, 214, 255);
    private static readonly Color32 ManaBorder = new Color32(106, 190, 255, 255);
    private static readonly Color32 HealthPipOutlineColor = new Color32(16, 16, 16, 255);
    private const float ManaDiamondSlotSize = 44f;
    private const float ManaDiamondInnerSize = 29f;
    private const float HealthPipSize = 16f;
    private const float HealthPipOutline = 2f;
    private static readonly Color32 CardNeutralBorder = new Color32(58, 65, 78, 255);
    private static readonly Color32 PlayableBorder = new Color32(106, 190, 255, 255);
    private static readonly Color32 SelectedGoldBorder = new Color32(255, 192, 0, 255);
    private static readonly Color32 MulliganGreyOverlay = new Color32(18, 21, 27, 150);
    private static readonly Color32 TriggerPillFill = new Color32(30, 38, 48, 255);
    private static readonly Color32 TriggerPillBorder = new Color32(92, 134, 182, 255);
    private static readonly Color32 TriggerPillText = new Color32(142, 197, 255, 255);
    private static readonly Color32 PassivePillFill = new Color32(28, 44, 34, 255);
    private static readonly Color32 PassivePillBorder = new Color32(84, 152, 102, 255);
    private static readonly Color32 PassivePillText = new Color32(124, 227, 139, 255);
    private static readonly Color32 StatePillText = new Color32(255, 156, 122, 255);
    private static readonly Color32 CooldownPillFill = new Color32(64, 40, 22, 255);
    private static readonly Color32 CooldownPillBorder = new Color32(198, 120, 48, 255);
    private static readonly Color32 CooldownPillText = new Color32(255, 200, 126, 255);
    private static readonly Color32 DelayPillFill = new Color32(64, 26, 32, 255);
    private static readonly Color32 DelayPillBorder = new Color32(188, 72, 82, 255);
    private static readonly Color32 DelayPillText = new Color32(255, 148, 156, 255);
    private static readonly Color32 TargetingPillFill = new Color32(54, 42, 24, 255);
    private static readonly Color32 TargetingPillBorder = new Color32(196, 148, 72, 255);
    private static readonly Color32 TargetingPillText = new Color32(240, 192, 108, 255);
    private static readonly Color32 SpellTagFill = new Color32(46, 34, 68, 255);
    private static readonly Color32 SpellTagBorder = new Color32(154, 114, 224, 255);
    private static readonly Color32 SpellTagText = new Color32(222, 202, 255, 255);
    private static readonly Color32 EffectPillValueFill = new Color32(14, 16, 22, 115);
    private static readonly Color32 DamagePillFill = new Color32(74, 32, 36, 255);
    private static readonly Color32 DamagePillBorder = new Color32(217, 100, 95, 255);
    private static readonly Color32 DamagePillText = new Color32(255, 199, 195, 255);
    private static readonly Color32 PushPillFill = new Color32(74, 48, 25, 255);
    private static readonly Color32 PushPillBorder = new Color32(217, 140, 69, 255);
    private static readonly Color32 PushPillText = new Color32(255, 217, 179, 255);
    private static readonly Color32 StatusPillFill = new Color32(29, 53, 71, 255);
    private static readonly Color32 StatusPillBorder = new Color32(90, 169, 230, 255);
    private static readonly Color32 StatusPillText = new Color32(199, 231, 255, 255);
    private static readonly Color32 StatBuffPillFill = new Color32(52, 36, 71, 255);
    private static readonly Color32 StatBuffPillBorder = new Color32(169, 123, 232, 255);
    private static readonly Color32 StatBuffPillText = new Color32(226, 204, 255, 255);
    private static readonly Color32 DrawPillFill = new Color32(28, 56, 38, 255);
    private static readonly Color32 DrawPillBorder = new Color32(86, 194, 113, 255);
    private static readonly Color32 DrawPillText = new Color32(199, 247, 211, 255);
    private static readonly Color32 TerrainPillFill = new Color32(26, 54, 62, 255);
    private static readonly Color32 TerrainPillBorder = new Color32(82, 184, 206, 255);
    private static readonly Color32 TerrainPillText = new Color32(194, 240, 250, 255);


    private static Sprite _cachedDelaySprite;
    private static readonly Dictionary<int, Sprite> RoundedSpriteCache = new();

    private RectTransform _rootRect;
    private RectTransform _visualRect;
    private CanvasGroup _canvasGroup;
    private Image _borderImage;
    private Image _manaBadgeBg;
    private UnityEngine.UI.Outline _manaBadgeOutline;
    private TMP_Text _manaText;
    private RectTransform _healthPipsContainer;
    private GameObject _spellTag;
    private TMP_Text _nameText;
    private SquarePortrait _squarePortrait;
    private Image _fallbackPortraitImage;
    private RawImage _livePortraitImage;
    private GameObject _mulliganGreyOut;
    private Transform _abilitiesContainer;
    private InteractableUI _button;
    private TMP_FontAsset _font;

    private readonly Dictionary<string, TooltipContent> _links = new();
    private readonly List<(RectTransform Rect, string LinkId)> _badgeLinks = new();
    private readonly List<TMP_Text> _bodyTexts = new();
    private readonly List<(GameObject Root, Image Fill)> _healthPips = new();

    private string _boundUnitId;
    private Color _teamColor = Color.white;
    private float _fullHeight = CardHeight;
    private float _currentSlideY;
    private float _slideVelocity;
    private bool _spinningPortrait;

    public RectTransform RootRect => _rootRect;
    public RectTransform VisualRect => _visualRect;
    public InteractableUI Button => _button;
    public string UnitId => _boundUnitId;
    public float FullHeight => _fullHeight;

    public static CardItemView Create(Transform parent, TMP_FontAsset font, SquarePortrait portraitPrefab, float portraitSize)
    {
        var slotObj = new GameObject("CardSlot", typeof(RectTransform), typeof(LayoutElement));
        var slotRect = (RectTransform)slotObj.transform;
        slotRect.SetParent(parent, false);
        slotRect.anchorMin = new Vector2(0.5f, 0f);
        slotRect.anchorMax = new Vector2(0.5f, 0f);
        slotRect.pivot = new Vector2(0.5f, 0f);
        slotRect.sizeDelta = new Vector2(CardWidth, RestingPeekHeight);

        var slotLayout = slotObj.GetComponent<LayoutElement>();
        slotLayout.minWidth = CardWidth;
        slotLayout.preferredWidth = CardWidth;
        slotLayout.minHeight = RestingPeekHeight;
        slotLayout.preferredHeight = RestingPeekHeight;

        var view = slotObj.AddComponent<CardItemView>();
        var size = portraitSize > 0f ? portraitSize : DefaultPortraitSize;
        view.Build(slotRect, font, portraitPrefab, size);
        return view;
    }

    private void Build(RectTransform slotRect, TMP_FontAsset font, SquarePortrait portraitPrefab, float portraitSize)
    {
        _rootRect = slotRect;
        _font = font;

        var visualObj = new GameObject(
            "CardVisual",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(CanvasGroup),
            typeof(Image),
            typeof(VerticalLayoutGroup),
            typeof(InteractableUI));
        _visualRect = (RectTransform)visualObj.transform;
        _visualRect.SetParent(slotRect, false);
        _visualRect.anchorMin = new Vector2(0.5f, 1f);
        _visualRect.anchorMax = new Vector2(0.5f, 1f);
        _visualRect.pivot = new Vector2(0.5f, 1f);
        _visualRect.anchoredPosition = Vector2.zero;
        _visualRect.sizeDelta = new Vector2(CardWidth, CardHeight);

        _canvasGroup = visualObj.GetComponent<CanvasGroup>();
        _borderImage = visualObj.GetComponent<Image>();
        _borderImage.sprite = GetRoundedSprite(OuterCornerRadius);
        _borderImage.type = Image.Type.Sliced;
        _borderImage.color = CardNeutralBorder;
        _borderImage.raycastTarget = true;

        _button = visualObj.GetComponent<InteractableUI>();

        var outerLayout = visualObj.GetComponent<VerticalLayoutGroup>();
        outerLayout.padding = new RectOffset(
            (int)BorderThickness,
            (int)BorderThickness,
            (int)BorderThickness,
            (int)BorderThickness);
        outerLayout.childControlWidth = true;
        outerLayout.childControlHeight = true;
        outerLayout.childForceExpandWidth = true;
        outerLayout.childForceExpandHeight = true;

        var bodyObj = new GameObject(
            "Body",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(Mask),
            typeof(VerticalLayoutGroup));
        bodyObj.transform.SetParent(_visualRect, false);
        var bodyImg = bodyObj.GetComponent<Image>();
        bodyImg.sprite = GetRoundedSprite(InnerCornerRadius);
        bodyImg.type = Image.Type.Sliced;
        bodyImg.color = CardBodyFill;
        bodyImg.raycastTarget = false;

        var bodyMask = bodyObj.GetComponent<Mask>();
        bodyMask.showMaskGraphic = true;

        var bodyLayout = bodyObj.GetComponent<VerticalLayoutGroup>();
        bodyLayout.spacing = 0f;
        bodyLayout.childControlWidth = true;
        bodyLayout.childControlHeight = true;
        bodyLayout.childForceExpandWidth = true;
        bodyLayout.childForceExpandHeight = false;

        BuildTopSplit(bodyObj.transform, portraitPrefab, portraitSize);
        BuildAbilitiesContainer(bodyObj.transform);
        BuildMulliganGreyOut(_visualRect);
    }

    private static Sprite GetRoundedSprite(int radius)
    {
        if (RoundedSpriteCache.TryGetValue(radius, out var cached) && cached != null) return cached;
        var size = radius * 2 + 4;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        var pixels = new Color32[size * size];
        var half = size * 0.5f;
        var innerHalf = half - radius;
        for (var y = 0; y < size; y++)
        {
            var py = Mathf.Abs((y + 0.5f) - half) - innerHalf;
            for (var x = 0; x < size; x++)
            {
                var px = Mathf.Abs((x + 0.5f) - half) - innerHalf;
                var outside = new Vector2(Mathf.Max(px, 0f), Mathf.Max(py, 0f)).magnitude;
                var inside = Mathf.Min(Mathf.Max(px, py), 0f);
                var dist = outside + inside - radius;
                var alpha = Mathf.Clamp01(0.5f - dist);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
            }
        }
        tex.SetPixels32(pixels);
        tex.Apply(false, true);
        var border = radius + 1;
        var sprite = Sprite.Create(
            tex,
            new Rect(0f, 0f, size, size),
            new Vector2(0.5f, 0.5f),
            100f,
            0,
            SpriteMeshType.FullRect,
            new Vector4(border, border, border, border));
        RoundedSpriteCache[radius] = sprite;
        return sprite;
    }

    private void BuildMulliganGreyOut(RectTransform parent)
    {
        var overlayObj = new GameObject("MulliganGreyOut", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
        var overlayRect = (RectTransform)overlayObj.transform;
        overlayRect.SetParent(parent, false);
        overlayRect.anchorMin = Vector2.zero;
        overlayRect.anchorMax = Vector2.one;
        overlayRect.offsetMin = Vector2.zero;
        overlayRect.offsetMax = Vector2.zero;

        var elem = overlayObj.GetComponent<LayoutElement>();
        elem.ignoreLayout = true;

        var img = overlayObj.GetComponent<Image>();
        img.sprite = GetRoundedSprite(OuterCornerRadius);
        img.type = Image.Type.Sliced;
        img.color = MulliganGreyOverlay;
        img.raycastTarget = false;

        _mulliganGreyOut = overlayObj;
        _mulliganGreyOut.SetActive(false);
    }

    private void BuildTopSplit(Transform parent, SquarePortrait portraitPrefab, float portraitSize)
    {
        const int headerPad = 8;
        var headerHeight = portraitSize + headerPad * 2f;
        var splitObj = new GameObject(
            "TopSplit",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(HorizontalLayoutGroup),
            typeof(LayoutElement));
        splitObj.transform.SetParent(parent, false);

        var splitImg = splitObj.GetComponent<Image>();
        splitImg.color = HeaderFill;
        splitImg.raycastTarget = false;

        var splitElem = splitObj.GetComponent<LayoutElement>();
        splitElem.minHeight = headerHeight;
        splitElem.preferredHeight = headerHeight;
        splitElem.flexibleHeight = 0f;

        var splitLayout = splitObj.GetComponent<HorizontalLayoutGroup>();
        splitLayout.padding = new RectOffset(headerPad, headerPad, headerPad, headerPad);
        splitLayout.spacing = headerPad;
        splitLayout.childAlignment = TextAnchor.MiddleLeft;
        splitLayout.childControlWidth = true;
        splitLayout.childControlHeight = true;
        splitLayout.childForceExpandWidth = false;
        splitLayout.childForceExpandHeight = false;

        BuildTopLeftColumn(splitObj.transform, portraitSize);
        BuildTopRightPortrait(splitObj.transform, portraitPrefab, portraitSize);
    }

    private void BuildTopLeftColumn(Transform parent, float portraitSize)
    {
        var leftObj = new GameObject("TopLeft", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
        leftObj.transform.SetParent(parent, false);

        var leftLayout = leftObj.GetComponent<VerticalLayoutGroup>();
        leftLayout.spacing = 4f;
        leftLayout.childAlignment = TextAnchor.UpperLeft;
        leftLayout.childControlWidth = true;
        leftLayout.childControlHeight = true;
        leftLayout.childForceExpandWidth = true;
        leftLayout.childForceExpandHeight = false;

        var leftElem = leftObj.GetComponent<LayoutElement>();
        leftElem.flexibleWidth = 1f;
        leftElem.minWidth = 120f;
        leftElem.minHeight = portraitSize;
        leftElem.preferredHeight = portraitSize;

        var manaRow = new GameObject("ManaRow", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
        manaRow.transform.SetParent(leftObj.transform, false);
        var manaRowElem = manaRow.GetComponent<LayoutElement>();
        manaRowElem.minHeight = ManaDiamondSlotSize;
        manaRowElem.preferredHeight = ManaDiamondSlotSize;
        manaRowElem.flexibleHeight = 0f;

        var manaRowLayout = manaRow.GetComponent<HorizontalLayoutGroup>();
        manaRowLayout.padding = new RectOffset(2, 0, 0, 0);
        manaRowLayout.spacing = 8f;
        manaRowLayout.childAlignment = TextAnchor.MiddleLeft;
        manaRowLayout.childControlWidth = true;
        manaRowLayout.childControlHeight = true;
        manaRowLayout.childForceExpandWidth = false;
        manaRowLayout.childForceExpandHeight = false;

        var manaObj = new GameObject("ManaDiamond", typeof(RectTransform), typeof(LayoutElement));
        manaObj.transform.SetParent(manaRow.transform, false);
        var manaElem = manaObj.GetComponent<LayoutElement>();
        manaElem.minWidth = ManaDiamondSlotSize;
        manaElem.preferredWidth = ManaDiamondSlotSize;
        manaElem.minHeight = ManaDiamondSlotSize;
        manaElem.preferredHeight = ManaDiamondSlotSize;

        var diamondObj = new GameObject("DiamondBg", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(UnityEngine.UI.Outline));
        var diamondRect = (RectTransform)diamondObj.transform;
        diamondRect.SetParent(manaObj.transform, false);
        diamondRect.anchorMin = new Vector2(0.5f, 0.5f);
        diamondRect.anchorMax = new Vector2(0.5f, 0.5f);
        diamondRect.pivot = new Vector2(0.5f, 0.5f);
        diamondRect.anchoredPosition = Vector2.zero;
        diamondRect.sizeDelta = new Vector2(ManaDiamondInnerSize, ManaDiamondInnerSize);
        diamondRect.localRotation = Quaternion.Euler(0f, 0f, 45f);

        _manaBadgeBg = diamondObj.GetComponent<Image>();
        _manaBadgeBg.color = ManaFill;
        _manaBadgeBg.raycastTarget = false;

        _manaBadgeOutline = diamondObj.GetComponent<UnityEngine.UI.Outline>();
        _manaBadgeOutline.effectColor = ManaBorder;
        _manaBadgeOutline.effectDistance = new Vector2(1.5f, -1.5f);

        var manaTextObj = new GameObject("Cost", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        var manaTextRect = (RectTransform)manaTextObj.transform;
        manaTextRect.SetParent(manaObj.transform, false);
        manaTextRect.anchorMin = Vector2.zero;
        manaTextRect.anchorMax = Vector2.one;
        manaTextRect.offsetMin = Vector2.zero;
        manaTextRect.offsetMax = Vector2.zero;
        _manaText = manaTextObj.GetComponent<TextMeshProUGUI>();
        if (_font != null) _manaText.font = _font;
        _manaText.fontSize = 22f;
        _manaText.fontStyle = FontStyles.Bold;
        _manaText.color = Color.white;
        _manaText.alignment = TextAlignmentOptions.Center;
        _manaText.raycastTarget = false;

        var pipsObj = new GameObject("HealthPips", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
        _healthPipsContainer = (RectTransform)pipsObj.transform;
        _healthPipsContainer.SetParent(manaRow.transform, false);
        var pipsElem = pipsObj.GetComponent<LayoutElement>();
        pipsElem.flexibleWidth = 1f;
        pipsElem.minHeight = HealthPipSize;
        pipsElem.preferredHeight = HealthPipSize;

        var pipsLayout = pipsObj.GetComponent<HorizontalLayoutGroup>();
        pipsLayout.spacing = 0f;
        pipsLayout.childAlignment = TextAnchor.MiddleLeft;
        pipsLayout.childControlWidth = false;
        pipsLayout.childControlHeight = false;
        pipsLayout.childForceExpandWidth = false;
        pipsLayout.childForceExpandHeight = false;

        var spellTagRect = CreatePill(manaRow.transform, "SPELL", SpellTagFill, SpellTagBorder, SpellTagText);
        _spellTag = spellTagRect.gameObject;
        _spellTag.SetActive(false);

        var nameObj = new GameObject("Name", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI), typeof(LayoutElement));
        nameObj.transform.SetParent(leftObj.transform, false);
        _nameText = nameObj.GetComponent<TextMeshProUGUI>();
        if (_font != null) _nameText.font = _font;
        _nameText.fontSize = 21f;
        _nameText.enableAutoSizing = true;
        _nameText.fontSizeMin = 14f;
        _nameText.fontSizeMax = 21f;
        _nameText.fontStyle = FontStyles.Bold;
        _nameText.color = TitleColor;
        _nameText.alignment = TextAlignmentOptions.BottomLeft;
        _nameText.overflowMode = TextOverflowModes.Ellipsis;
        _nameText.textWrappingMode = TextWrappingModes.Normal;
        _nameText.raycastTarget = false;

        var nameElem = nameObj.GetComponent<LayoutElement>();
        nameElem.flexibleWidth = 1f;
        nameElem.flexibleHeight = 1f;
        nameElem.minWidth = 48f;
        nameElem.minHeight = 60f;
    }

    private void BuildTopRightPortrait(Transform parent, SquarePortrait portraitPrefab, float portraitSize)
    {
        var slotObj = new GameObject("PortraitSlot", typeof(RectTransform), typeof(LayoutElement));
        var slotRect = (RectTransform)slotObj.transform;
        slotRect.SetParent(parent, false);

        var slotElem = slotObj.GetComponent<LayoutElement>();
        slotElem.minWidth = portraitSize;
        slotElem.preferredWidth = portraitSize;
        slotElem.minHeight = portraitSize;
        slotElem.preferredHeight = portraitSize;

        if (portraitPrefab != null)
        {
            _squarePortrait = Instantiate(portraitPrefab, slotRect);
            var portraitRect = (RectTransform)_squarePortrait.transform;
            portraitRect.anchorMin = new Vector2(0.5f, 0.5f);
            portraitRect.anchorMax = new Vector2(0.5f, 0.5f);
            portraitRect.pivot = new Vector2(0.5f, 0.5f);
            portraitRect.anchoredPosition = Vector2.zero;
            portraitRect.sizeDelta = new Vector2(portraitSize, portraitSize);
            _squarePortrait.Configure(PortraitElements.None);

            var group = _squarePortrait.GetComponent<CanvasGroup>();
            if (group == null) group = _squarePortrait.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            if (_squarePortrait.Button != null) _squarePortrait.Button.enabled = false;
            _squarePortrait.SetArmed(false);
            _squarePortrait.SetBorderOverride(PortraitFrameBorder);
        }
        else
        {
            var frameImg = slotObj.AddComponent<Image>();
            frameImg.color = PortraitRecessFill;
            frameImg.raycastTarget = false;

            var outline = slotObj.AddComponent<UnityEngine.UI.Outline>();
            outline.effectColor = PortraitFrameBorder;
            outline.effectDistance = new Vector2(1.5f, -1.5f);

            var imgObj = new GameObject("Portrait", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var imgRect = (RectTransform)imgObj.transform;
            imgRect.SetParent(slotRect, false);
            imgRect.anchorMin = Vector2.zero;
            imgRect.anchorMax = Vector2.one;
            imgRect.offsetMin = new Vector2(2f, 2f);
            imgRect.offsetMax = new Vector2(-2f, -2f);

            _fallbackPortraitImage = imgObj.GetComponent<Image>();
            _fallbackPortraitImage.preserveAspect = true;
            _fallbackPortraitImage.raycastTarget = false;
        }

        var liveObj = new GameObject("LivePortrait", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
        var liveRect = (RectTransform)liveObj.transform;
        liveRect.SetParent(slotRect, false);
        liveRect.anchorMin = Vector2.zero;
        liveRect.anchorMax = Vector2.one;
        liveRect.offsetMin = new Vector2(3f, 3f);
        liveRect.offsetMax = new Vector2(-3f, -3f);
        _livePortraitImage = liveObj.GetComponent<RawImage>();
        _livePortraitImage.raycastTarget = false;
        _livePortraitImage.enabled = false;
    }

    private void BuildAbilitiesContainer(Transform parent)
    {
        var listObj = new GameObject("Abilities", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
        listObj.transform.SetParent(parent, false);
        var layout = listObj.GetComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(0, 0, 0, 0);
        layout.spacing = 0f;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        var elem = listObj.GetComponent<LayoutElement>();
        elem.flexibleHeight = 1f;

        _abilitiesContainer = listObj.transform;
    }

    public void BindUnit(string unitId, GridState state, Color teamColor)
    {
        var unitChanged = _boundUnitId != unitId;
        var colorChanged = _teamColor != teamColor;
        _teamColor = teamColor;

        if (!unitChanged && !colorChanged) return;

        _boundUnitId = unitId;
        if (!IdRegistry<EntityConfig>.TryGet(unitId, out var config)) return;

        _manaText.text = config.Cost.ToString();
        var healthCount = !config.IsSpell && config.Health > 0 ? config.Health : 0;
        SetHealthPips(healthCount, teamColor);
        if (_spellTag != null) _spellTag.SetActive(config.IsSpell);
        _nameText.text = DisplayNames.Of(config).ToUpperInvariant();

        if (_squarePortrait != null)
        {
            _squarePortrait.Configure(PortraitElements.None);
            _squarePortrait.BindUnit(unitId, teamColor);
            _squarePortrait.SetHealthVisible(false);
            _squarePortrait.SetArmed(false);
            _squarePortrait.SetBorderOverride(PortraitFrameBorder);
        }
        else if (_fallbackPortraitImage != null)
        {
            if (IdRegistry<EntityAssets>.TryGet(unitId, out var assets) && assets.Model2D != null)
            {
                _fallbackPortraitImage.sprite = assets.Model2D;
                _fallbackPortraitImage.enabled = true;
            }
            else
            {
                _fallbackPortraitImage.sprite = null;
                _fallbackPortraitImage.enabled = false;
            }
        }

        if (unitChanged)
        {
            RebuildAbilities(config, state);
            if (_spinningPortrait) ApplySpinningPortrait(true);
        }

        _fullHeight = CardHeight;
        _visualRect.sizeDelta = new Vector2(CardWidth, CardHeight);
        LayoutRebuilder.ForceRebuildLayoutImmediate(_visualRect);
    }

    public void SetSpinningPortrait(bool enabled)
    {
        if (_spinningPortrait == enabled) return;
        _spinningPortrait = enabled;
        ApplySpinningPortrait(enabled);
    }

    private void ApplySpinningPortrait(bool enabled)
    {
        if (_livePortraitImage == null) return;
        if (enabled && !string.IsNullOrEmpty(_boundUnitId))
        {
            var texture = SpinningPortraitPreview.Bind(_boundUnitId, this);
            if (texture != null)
            {
                _livePortraitImage.texture = texture;
                _livePortraitImage.enabled = true;
                if (_squarePortrait != null && _squarePortrait.Image != null) _squarePortrait.Image.enabled = false;
                if (_fallbackPortraitImage != null) _fallbackPortraitImage.enabled = false;
                return;
            }
        }
        SpinningPortraitPreview.Release(this);
        _livePortraitImage.enabled = false;
        _livePortraitImage.texture = null;
        if (_squarePortrait != null && _squarePortrait.Image != null) _squarePortrait.Image.enabled = true;
        if (_fallbackPortraitImage != null) _fallbackPortraitImage.enabled = _fallbackPortraitImage.sprite != null;
    }

    private void OnDisable()
    {
        if (_spinningPortrait)
        {
            _spinningPortrait = false;
            ApplySpinningPortrait(false);
        }
    }

    private void OnDestroy()
    {
        SpinningPortraitPreview.Release(this);
    }

    private void SetHealthPips(int count, Color teamColor)
    {
        if (_healthPipsContainer == null) return;
        var visible = count > 0;
        _healthPipsContainer.gameObject.SetActive(visible);
        if (!visible) return;

        var pipSize = count > 5 ? Mathf.Floor(82f / count) : HealthPipSize;
        for (var i = 0; i < count; i++)
        {
            while (_healthPips.Count <= i)
            {
                var root = new GameObject("Pip", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                var rootRect = (RectTransform)root.transform;
                rootRect.SetParent(_healthPipsContainer, false);
                var outline = root.GetComponent<Image>();
                outline.color = HealthPipOutlineColor;
                outline.raycastTarget = false;

                var fillObj = new GameObject("Fill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                var fillRect = (RectTransform)fillObj.transform;
                fillRect.SetParent(rootRect, false);
                fillRect.anchorMin = Vector2.zero;
                fillRect.anchorMax = Vector2.one;
                fillRect.offsetMin = new Vector2(HealthPipOutline, HealthPipOutline);
                fillRect.offsetMax = new Vector2(-HealthPipOutline, -HealthPipOutline);
                var fill = fillObj.GetComponent<Image>();
                fill.raycastTarget = false;

                _healthPips.Add((root, fill));
            }

            var pip = _healthPips[i];
            pip.Root.SetActive(true);
            ((RectTransform)pip.Root.transform).sizeDelta = new Vector2(pipSize, pipSize);
            pip.Fill.color = teamColor;
        }

        for (var i = count; i < _healthPips.Count; i++)
        {
            _healthPips[i].Root.SetActive(false);
        }
    }

    public void BindEntity(Entity entity, GridState state, int viewerSide, Color teamColor)
    {
        if (entity == null || state == null) return;
        BindUnit(entity.Id, state, teamColor);
        var healthCount = entity.TryGetComponent<HealthComponent>(out var health) ? health.Current : 0;
        SetHealthPips(healthCount, teamColor);
        if (_squarePortrait != null)
        {
            _squarePortrait.Configure(PortraitElements.None);
            _squarePortrait.SetHealthVisible(false);
            _squarePortrait.SetArmed(false);
            _squarePortrait.SetBorderOverride(PortraitFrameBorder);
        }
        FitSlotToFullHeight();
    }

    public void FitSlotToFullHeight()
    {
        if (_rootRect == null || _visualRect == null) return;
        _fullHeight = CardHeight;
        _visualRect.sizeDelta = new Vector2(CardWidth, CardHeight);
        LayoutRebuilder.ForceRebuildLayoutImmediate(_visualRect);
        _rootRect.sizeDelta = new Vector2(CardWidth, CardHeight);
        var elem = _rootRect.GetComponent<LayoutElement>();
        if (elem != null)
        {
            elem.minHeight = CardHeight;
            elem.preferredHeight = CardHeight;
        }
        _currentSlideY = 0f;
        _slideVelocity = 0f;
        _visualRect.anchoredPosition = Vector2.zero;
    }

    public void RestoreHandSlotHeight()
    {
        if (_rootRect == null) return;
        _rootRect.sizeDelta = new Vector2(CardWidth, RestingPeekHeight);
        var elem = _rootRect.GetComponent<LayoutElement>();
        if (elem != null)
        {
            elem.minHeight = RestingPeekHeight;
            elem.preferredHeight = RestingPeekHeight;
        }
    }

    public void SetVisualState(bool playable, bool selected, bool mulliganReplace, bool hidden)
    {
        _borderImage.color = CardNeutralBorder;

        _manaBadgeBg.color = ManaFill;
        _manaBadgeOutline.effectColor = ManaBorder;
        _manaText.color = Color.white;

        if (_mulliganGreyOut != null)
        {
            _mulliganGreyOut.SetActive(mulliganReplace);
            if (mulliganReplace) _mulliganGreyOut.transform.SetAsLastSibling();
        }
        _canvasGroup.alpha = hidden ? 0f : (mulliganReplace ? 0.52f : 1f);
        _canvasGroup.blocksRaycasts = !hidden;
    }

    public void StepSlide(float targetSlideY, float smoothTime)
    {
        if (Mathf.Abs(_currentSlideY - targetSlideY) < 0.25f)
        {
            _currentSlideY = targetSlideY;
            _slideVelocity = 0f;
        }
        else
        {
            _currentSlideY = Mathf.SmoothDamp(_currentSlideY, targetSlideY, ref _slideVelocity, smoothTime, Mathf.Infinity, Time.unscaledDeltaTime);
        }
        _visualRect.anchoredPosition = new Vector2(0f, _currentSlideY);
    }

    public float ExpandedSlideOffset()
    {
        return Mathf.Max(0f, _fullHeight - RestingPeekHeight + 12f);
    }

    public bool TryGetKeywordAt(Vector2 screenPoint, out TooltipContent content, out Rect bounds)
    {
        for (var i = 0; i < _badgeLinks.Count; i++)
        {
            var badge = _badgeLinks[i];
            if (badge.Rect == null || !badge.Rect.gameObject.activeInHierarchy) continue;
            if (!RectTransformUtility.RectangleContainsScreenPoint(badge.Rect, screenPoint, null)) continue;
            if (!_links.TryGetValue(badge.LinkId, out content)) continue;
            bounds = ScreenRectOf(badge.Rect);
            return true;
        }
        for (var i = 0; i < _bodyTexts.Count; i++)
        {
            if (TryGetTextLink(_bodyTexts[i], screenPoint, out var id, out bounds) && _links.TryGetValue(id, out content))
            {
                return true;
            }
        }
        content = null;
        bounds = default;
        return false;
    }

    private void RebuildAbilities(EntityConfig config, GridState state)
    {
        _links.Clear();
        _badgeLinks.Clear();
        _bodyTexts.Clear();

        for (var i = _abilitiesContainer.childCount - 1; i >= 0; i--)
        {
            Destroy(_abilitiesContainer.GetChild(i).gameObject);
        }

        var previewEntity = state.Definition.CreateEntity(config, 1);
        if (!previewEntity.TryGetComponent<AbilityComponent>(out var abilityComponent) || abilityComponent.List.Count == 0)
        {
            return;
        }

        Ability moveAbility = null;
        var otherAbilities = new List<Ability>();
        for (var i = 0; i < abilityComponent.List.Count; i++)
        {
            var ability = abilityComponent.List[i];
            if (moveAbility == null && ability.Targeting != null)
            {
                moveAbility = ability;
            }
            else
            {
                otherAbilities.Add(ability);
            }
        }

        var bandIndex = 0;
        if (moveAbility != null)
        {
            BuildMoveSection(_abilitiesContainer, moveAbility, state, bandIndex++);
        }

        for (var i = 0; i < otherAbilities.Count; i++)
        {
            BuildAbilitySection(_abilitiesContainer, otherAbilities[i], state, bandIndex++, config.IsSpell);
        }
    }

    private void BuildMoveSection(Transform parent, Ability moveAbility, GridState state, int bandIndex)
    {
        var tooltip = TooltipText.ForAbility(moveAbility, state, null);
        RegisterLinks(tooltip.Links);
        _links["tr:move"] = tooltip;

        var rowObj = new GameObject("MoveRow", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(HorizontalLayoutGroup));
        rowObj.transform.SetParent(parent, false);
        var rowBg = rowObj.GetComponent<Image>();
        rowBg.color = bandIndex % 2 == 0 ? BandEvenFill : BandOddFill;
        rowBg.raycastTarget = false;

        var rowLayout = rowObj.GetComponent<HorizontalLayoutGroup>();
        rowLayout.padding = new RectOffset(10, 10, 7, 7);
        rowLayout.spacing = 6f;
        rowLayout.childAlignment = TextAnchor.MiddleLeft;
        rowLayout.childControlWidth = true;
        rowLayout.childControlHeight = true;
        rowLayout.childForceExpandWidth = false;
        rowLayout.childForceExpandHeight = false;

        var leftObj = new GameObject("MoveTags", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
        leftObj.transform.SetParent(rowObj.transform, false);
        var leftLayout = leftObj.GetComponent<HorizontalLayoutGroup>();
        leftLayout.childAlignment = TextAnchor.MiddleLeft;
        leftLayout.childControlWidth = true;
        leftLayout.childControlHeight = true;
        leftLayout.childForceExpandWidth = false;
        leftLayout.childForceExpandHeight = false;
        var leftElem = leftObj.GetComponent<LayoutElement>();
        leftElem.flexibleWidth = 1f;

        BuildTagStrip(leftObj.transform, tooltip.Tags, includeMove: true);

        var rangeObj = new GameObject("MoveRange", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        rangeObj.transform.SetParent(rowObj.transform, false);
        var rangeLayout = rangeObj.GetComponent<HorizontalLayoutGroup>();
        rangeLayout.spacing = 4f;
        rangeLayout.childAlignment = TextAnchor.MiddleRight;
        rangeLayout.childControlWidth = true;
        rangeLayout.childControlHeight = true;
        rangeLayout.childForceExpandWidth = false;
        rangeLayout.childForceExpandHeight = false;

        var dirMask = TargetingShape.DirectionMask(moveAbility.Targeting);
        var dirSprite = DirectionArrowSprites.Get(dirMask);
        if (dirSprite != null)
        {
            var iconObj = new GameObject("DirIcon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
            iconObj.transform.SetParent(rangeObj.transform, false);
            var iconImg = iconObj.GetComponent<Image>();
            iconImg.sprite = dirSprite;
            iconImg.preserveAspect = true;
            iconImg.color = MoveBadgeText;
            iconImg.raycastTarget = false;
            var iconElem = iconObj.GetComponent<LayoutElement>();
            iconElem.minWidth = 18f;
            iconElem.preferredWidth = 18f;
            iconElem.minHeight = 18f;
            iconElem.preferredHeight = 18f;
        }

        var traversals = moveAbility.Targeting?.SelectableArea?.Traversals;
        var rangeText = "";
        if (traversals is { Count: > 0 })
        {
            var maxDist = traversals[0].MaxDistance;
            rangeText = maxDist == GridTraversal.Unlimited ? "∞" : maxDist.ToString();
        }
        if (!string.IsNullOrEmpty(rangeText))
        {
            var distObj = new GameObject("Range", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            distObj.transform.SetParent(rangeObj.transform, false);
            var distLabel = distObj.GetComponent<TextMeshProUGUI>();
            if (_font != null) distLabel.font = _font;
            distLabel.text = rangeText;
            distLabel.fontSize = 17f;
            distLabel.fontStyle = FontStyles.Bold;
            distLabel.color = MoveBadgeText;
            distLabel.alignment = TextAlignmentOptions.MidlineRight;
            distLabel.textWrappingMode = TextWrappingModes.NoWrap;
            distLabel.raycastTarget = false;
        }
    }

    private void RegisterLinks(Dictionary<string, TooltipContent> source)
    {
        if (source == null) return;
        foreach (var pair in source)
        {
            _links[pair.Key] = pair.Value;
        }
    }


    private void BuildAbilitySection(Transform parent, Ability ability, GridState state, int bandIndex, bool isSpell)
    {
        var tooltip = TooltipText.ForAbility(ability, state, null, isSpell);
        RegisterLinks(tooltip.Links);
        var rowObj = new GameObject("AbilityRow", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
        rowObj.transform.SetParent(parent, false);
        var rowBg = rowObj.GetComponent<Image>();
        rowBg.color = bandIndex % 2 == 0 ? BandEvenFill : BandOddFill;
        rowBg.raycastTarget = false;

        var rowElem = rowObj.GetComponent<LayoutElement>();
        rowElem.flexibleHeight = 0f;

        var rowLayout = rowObj.GetComponent<HorizontalLayoutGroup>();
        rowLayout.padding = new RectOffset(10, 10, 8, 8);
        rowLayout.spacing = 8f;
        rowLayout.childAlignment = TextAnchor.UpperLeft;
        rowLayout.childControlWidth = true;
        rowLayout.childControlHeight = true;
        rowLayout.childForceExpandWidth = false;
        rowLayout.childForceExpandHeight = false;

        var leftObj = new GameObject("Left", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
        leftObj.transform.SetParent(rowObj.transform, false);
        var leftLayout = leftObj.GetComponent<VerticalLayoutGroup>();
        leftLayout.spacing = 5f;
        leftLayout.childAlignment = TextAnchor.UpperLeft;
        leftLayout.childControlWidth = true;
        leftLayout.childControlHeight = true;
        leftLayout.childForceExpandWidth = true;
        leftLayout.childForceExpandHeight = false;

        var leftElem = leftObj.GetComponent<LayoutElement>();
        leftElem.flexibleWidth = 1f;
        leftElem.flexibleHeight = 0f;
        leftElem.minWidth = 84f;

        BuildTriggerMetaLine(leftObj.transform, tooltip.Tags);
        BuildEffectPills(leftObj.transform, tooltip.EffectPills);

        var body = tooltip.EffectPills.Count > 0 ? tooltip.CardBody : (!string.IsNullOrEmpty(tooltip.CardBody) ? tooltip.CardBody : tooltip.Body);
        if (!string.IsNullOrEmpty(body))
        {
            var bodyObj = new GameObject("Effect", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            bodyObj.transform.SetParent(leftObj.transform, false);
            var bodyText = bodyObj.GetComponent<TextMeshProUGUI>();
            if (_font != null) bodyText.font = _font;
            bodyText.text = body;
            bodyText.fontSize = 18.5f;
            bodyText.color = BodyTextColor;
            bodyText.alignment = TextAlignmentOptions.TopLeft;
            bodyText.textWrappingMode = TextWrappingModes.Normal;
            bodyText.raycastTarget = false;
            _bodyTexts.Add(bodyText);
        }

        if (tooltip.Shapes.Count > 0)
        {
            CardShapeMiniGrid.Create(rowObj.transform, tooltip.Shapes, _font);
        }
    }

    private void BuildTriggerMetaLine(Transform parent, List<TooltipTag> tags)
    {
        if (tags == null || tags.Count == 0) return;

        var hasVisible = false;
        for (var i = 0; i < tags.Count; i++)
        {
            var kind = tags[i].Kind;
            if (kind != TooltipTagKind.Keyword && kind != TooltipTagKind.Cooldown && kind != TooltipTagKind.Move)
            {
                hasVisible = true;
                break;
            }
        }
        if (!hasVisible) return;

        var stripObj = new GameObject("TriggerMeta", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
        stripObj.transform.SetParent(parent, false);
        var stripElem = stripObj.GetComponent<LayoutElement>();
        stripElem.flexibleHeight = 0f;
        var layout = stripObj.GetComponent<HorizontalLayoutGroup>();
        layout.spacing = 5f;
        layout.childAlignment = TextAnchor.MiddleLeft;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        var triggers = new List<TooltipTag>();
        var delays = new List<TooltipTag>();
        var targetings = new List<TooltipTag>();
        for (var i = 0; i < tags.Count; i++)
        {
            var tag = tags[i];
            if (tag.Kind == TooltipTagKind.Keyword || tag.Kind == TooltipTagKind.Cooldown || tag.Kind == TooltipTagKind.Move) continue;
            if (tag.Kind == TooltipTagKind.Delay) delays.Add(tag);
            else if (tag.Kind == TooltipTagKind.Targeting) targetings.Add(tag);
            else triggers.Add(tag);
        }

        for (var i = 0; i < triggers.Count; i++)
        {
            var tag = triggers[i];
            var (_, _, textColor) = ColorsForTag(tag.Kind);
            var itemRect = CreateFlatMetaLabel(stripObj.transform, FormatTagLabel(tag), textColor);
            if (!string.IsNullOrEmpty(tag.LinkId)) _badgeLinks.Add((itemRect, tag.LinkId));
        }

        if (delays.Count > 0 || targetings.Count > 0)
        {
            var spacerObj = new GameObject("Spacer", typeof(RectTransform), typeof(LayoutElement));
            spacerObj.transform.SetParent(stripObj.transform, false);
            var spacerElem = spacerObj.GetComponent<LayoutElement>();
            spacerElem.flexibleWidth = 1f;
            spacerElem.minWidth = 4f;
        }

        for (var i = 0; i < delays.Count; i++)
        {
            var tag = delays[i];
            var (fill, border, textColor) = ColorsForTag(tag.Kind);
            var itemRect = CreateParamChip(stripObj.transform, FormatTagLabel(tag), fill, border, textColor, ResolveDelaySprite());
            if (!string.IsNullOrEmpty(tag.LinkId)) _badgeLinks.Add((itemRect, tag.LinkId));
        }

        for (var i = 0; i < targetings.Count; i++)
        {
            var tag = targetings[i];
            var (fill, border, textColor) = ColorsForTag(tag.Kind);
            var itemRect = CreateParamChip(stripObj.transform, FormatTagLabel(tag), fill, border, textColor);
            if (!string.IsNullOrEmpty(tag.LinkId)) _badgeLinks.Add((itemRect, tag.LinkId));
        }
    }

    private RectTransform CreateParamChip(Transform parent, string label, Color32 fill, Color32 border, Color32 textColor, Sprite icon = null)
    {
        var chipObj = new GameObject(
            "ParamChip",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(UnityEngine.UI.Outline),
            typeof(HorizontalLayoutGroup),
            typeof(ContentSizeFitter));
        chipObj.transform.SetParent(parent, false);

        var chipImg = chipObj.GetComponent<Image>();
        chipImg.color = fill;
        chipImg.raycastTarget = false;

        var outline = chipObj.GetComponent<UnityEngine.UI.Outline>();
        outline.effectColor = border;
        outline.effectDistance = new Vector2(1f, -1f);

        var chipLayout = chipObj.GetComponent<HorizontalLayoutGroup>();
        chipLayout.padding = new RectOffset(5, 5, 1, 1);
        chipLayout.spacing = 3f;
        chipLayout.childAlignment = TextAnchor.MiddleCenter;
        chipLayout.childControlWidth = true;
        chipLayout.childControlHeight = true;
        chipLayout.childForceExpandWidth = false;
        chipLayout.childForceExpandHeight = false;

        var fitter = chipObj.GetComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        if (icon != null)
        {
            var iconObj = new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
            iconObj.transform.SetParent(chipObj.transform, false);
            var iconImg = iconObj.GetComponent<Image>();
            iconImg.sprite = icon;
            iconImg.preserveAspect = true;
            iconImg.color = textColor;
            iconImg.raycastTarget = false;
            var iconElem = iconObj.GetComponent<LayoutElement>();
            iconElem.minWidth = 12f;
            iconElem.preferredWidth = 12f;
            iconElem.minHeight = 12f;
            iconElem.preferredHeight = 12f;
        }

        var textObj = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        textObj.transform.SetParent(chipObj.transform, false);
        var text = textObj.GetComponent<TextMeshProUGUI>();
        if (_font != null) text.font = _font;
        text.text = label;
        text.fontSize = 11.5f;
        text.fontStyle = FontStyles.Bold;
        text.color = textColor;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.raycastTarget = false;
        return (RectTransform)chipObj.transform;
    }

    private RectTransform CreateFlatMetaLabel(Transform parent, string label, Color32 textColor, Sprite icon = null)
    {
        var itemObj = new GameObject(
            "MetaItem",
            typeof(RectTransform),
            typeof(HorizontalLayoutGroup),
            typeof(ContentSizeFitter));
        itemObj.transform.SetParent(parent, false);

        var itemLayout = itemObj.GetComponent<HorizontalLayoutGroup>();
        itemLayout.spacing = 3f;
        itemLayout.childAlignment = TextAnchor.MiddleLeft;
        itemLayout.childControlWidth = true;
        itemLayout.childControlHeight = true;
        itemLayout.childForceExpandWidth = false;
        itemLayout.childForceExpandHeight = false;

        var fitter = itemObj.GetComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        if (icon != null)
        {
            var iconObj = new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
            iconObj.transform.SetParent(itemObj.transform, false);
            var iconImg = iconObj.GetComponent<Image>();
            iconImg.sprite = icon;
            iconImg.preserveAspect = true;
            iconImg.color = textColor;
            iconImg.raycastTarget = false;
            var iconElem = iconObj.GetComponent<LayoutElement>();
            iconElem.minWidth = 13f;
            iconElem.preferredWidth = 13f;
            iconElem.minHeight = 13f;
            iconElem.preferredHeight = 13f;
        }

        var textObj = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        textObj.transform.SetParent(itemObj.transform, false);
        var text = textObj.GetComponent<TextMeshProUGUI>();
        if (_font != null) text.font = _font;
        text.text = label;
        text.fontSize = 12.5f;
        text.fontStyle = FontStyles.Bold;
        text.color = textColor;
        text.alignment = TextAlignmentOptions.MidlineLeft;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.raycastTarget = false;
        return (RectTransform)itemObj.transform;
    }

    private void BuildEffectPills(Transform parent, List<TooltipEffectPill> pills)
    {
        if (pills == null || pills.Count == 0) return;

        var groupObj = new GameObject("EffectPills", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
        groupObj.transform.SetParent(parent, false);
        var groupElem = groupObj.GetComponent<LayoutElement>();
        groupElem.flexibleHeight = 0f;
        var groupLayout = groupObj.GetComponent<VerticalLayoutGroup>();
        groupLayout.spacing = 4f;
        groupLayout.childAlignment = TextAnchor.UpperLeft;
        groupLayout.childControlWidth = true;
        groupLayout.childControlHeight = true;
        groupLayout.childForceExpandWidth = false;
        groupLayout.childForceExpandHeight = false;

        const int maxPerRow = 2;
        for (var start = 0; start < pills.Count; start += maxPerRow)
        {
            var rowObj = new GameObject("EffectPillRow", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            rowObj.transform.SetParent(groupObj.transform, false);
            var rowElem = rowObj.GetComponent<LayoutElement>();
            rowElem.flexibleHeight = 0f;
            var layout = rowObj.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 5f;
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            var end = Mathf.Min(start + maxPerRow, pills.Count);
            for (var i = start; i < end; i++)
            {
                var pill = pills[i];
                var (fill, border, textColor) = ColorsForEffectPill(pill.Kind);
                var pillRect = CreateEffectCounterPill(rowObj.transform, pill.Label, pill.Value, fill, border, textColor);
                if (!string.IsNullOrEmpty(pill.LinkId))
                {
                    _badgeLinks.Add((pillRect, pill.LinkId));
                }
            }
        }
    }

    private RectTransform CreateEffectCounterPill(Transform parent, string label, string value, Color32 fill, Color32 border, Color32 textColor)
    {
        var pillObj = new GameObject(
            "EffectPill",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(UnityEngine.UI.Outline),
            typeof(HorizontalLayoutGroup),
            typeof(ContentSizeFitter),
            typeof(LayoutElement));
        pillObj.transform.SetParent(parent, false);

        var pillElem = pillObj.GetComponent<LayoutElement>();
        pillElem.flexibleHeight = 0f;

        var pillImg = pillObj.GetComponent<Image>();
        pillImg.color = fill;
        pillImg.raycastTarget = false;

        var outline = pillObj.GetComponent<UnityEngine.UI.Outline>();
        outline.effectColor = border;
        outline.effectDistance = new Vector2(1f, -1f);

        var pillLayout = pillObj.GetComponent<HorizontalLayoutGroup>();
        pillLayout.padding = new RectOffset(0, 0, 0, 0);
        pillLayout.spacing = 0f;
        pillLayout.childAlignment = TextAnchor.MiddleCenter;
        pillLayout.childControlWidth = true;
        pillLayout.childControlHeight = true;
        pillLayout.childForceExpandWidth = false;
        pillLayout.childForceExpandHeight = false;

        var fitter = pillObj.GetComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var labelWrap = new GameObject("LabelWrap", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        labelWrap.transform.SetParent(pillObj.transform, false);
        var labelWrapLayout = labelWrap.GetComponent<HorizontalLayoutGroup>();
        labelWrapLayout.padding = new RectOffset(7, 7, 3, 3);
        labelWrapLayout.childAlignment = TextAnchor.MiddleCenter;
        labelWrapLayout.childControlWidth = true;
        labelWrapLayout.childControlHeight = true;
        labelWrapLayout.childForceExpandWidth = false;
        labelWrapLayout.childForceExpandHeight = false;

        var labelObj = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        labelObj.transform.SetParent(labelWrap.transform, false);
        var labelText = labelObj.GetComponent<TextMeshProUGUI>();
        if (_font != null) labelText.font = _font;
        labelText.text = label;
        labelText.fontSize = 14f;
        labelText.fontStyle = FontStyles.Bold;
        labelText.color = textColor;
        labelText.alignment = TextAlignmentOptions.Center;
        labelText.textWrappingMode = TextWrappingModes.NoWrap;
        labelText.raycastTarget = false;

        if (!string.IsNullOrEmpty(value))
        {
            var valWrap = new GameObject("ValueWrap", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(HorizontalLayoutGroup));
            valWrap.transform.SetParent(pillObj.transform, false);
            var valBg = valWrap.GetComponent<Image>();
            valBg.color = EffectPillValueFill;
            valBg.raycastTarget = false;
            var valWrapLayout = valWrap.GetComponent<HorizontalLayoutGroup>();
            valWrapLayout.padding = new RectOffset(7, 7, 3, 3);
            valWrapLayout.childAlignment = TextAnchor.MiddleCenter;
            valWrapLayout.childControlWidth = true;
            valWrapLayout.childControlHeight = true;
            valWrapLayout.childForceExpandWidth = false;
            valWrapLayout.childForceExpandHeight = false;

            var valObj = new GameObject("Value", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            valObj.transform.SetParent(valWrap.transform, false);
            var valText = valObj.GetComponent<TextMeshProUGUI>();
            if (_font != null) valText.font = _font;
            valText.text = value;
            valText.fontSize = 14f;
            valText.fontStyle = FontStyles.Bold;
            valText.color = Color.white;
            valText.alignment = TextAlignmentOptions.Center;
            valText.textWrappingMode = TextWrappingModes.NoWrap;
            valText.raycastTarget = false;
        }

        return (RectTransform)pillObj.transform;
    }

    private static (Color32 Fill, Color32 Border, Color32 Text) ColorsForEffectPill(EffectPillKind kind)
    {
        switch (kind)
        {
            case EffectPillKind.Damage:
            case EffectPillKind.Kill:
                return (DamagePillFill, DamagePillBorder, DamagePillText);
            case EffectPillKind.Push:
            case EffectPillKind.Pull:
                return (PushPillFill, PushPillBorder, PushPillText);
            case EffectPillKind.StatBuff:
                return (StatBuffPillFill, StatBuffPillBorder, StatBuffPillText);
            case EffectPillKind.Draw:
                return (DrawPillFill, DrawPillBorder, DrawPillText);
            case EffectPillKind.Terrain:
                return (TerrainPillFill, TerrainPillBorder, TerrainPillText);
            default:
                return (StatusPillFill, StatusPillBorder, StatusPillText);
        }
    }

    private void BuildTagStrip(Transform parent, List<TooltipTag> tags, bool includeMove = false)
    {
        if (tags == null || tags.Count == 0) return;

        var stripObj = new GameObject("Tags", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        stripObj.transform.SetParent(parent, false);
        var layout = stripObj.GetComponent<HorizontalLayoutGroup>();
        layout.spacing = 5f;
        layout.childAlignment = TextAnchor.MiddleLeft;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        for (var i = 0; i < tags.Count; i++)
        {
            var tag = tags[i];
            if (tag.Kind == TooltipTagKind.Keyword || tag.Kind == TooltipTagKind.Cooldown) continue;
            if (tag.Kind == TooltipTagKind.Move && !includeMove) continue;
            var label = FormatTagLabel(tag);
            var (fill, border, textColor) = ColorsForTag(tag.Kind);
            var icon = tag.Kind == TooltipTagKind.Delay ? ResolveDelaySprite() : null;
            var pillRect = CreatePill(stripObj.transform, label, fill, border, textColor, icon);
            if (!string.IsNullOrEmpty(tag.LinkId))
            {
                _badgeLinks.Add((pillRect, tag.LinkId));
            }
        }
    }

    private static Sprite ResolveDelaySprite()
    {
        if (_cachedDelaySprite != null) return _cachedDelaySprite;
        var stack = FindAnyObjectByType<TooltipStack>(FindObjectsInactive.Include);
        if (stack != null && stack.DelaySprite != null)
        {
            _cachedDelaySprite = stack.DelaySprite;
            return _cachedDelaySprite;
        }
        var tooltip = FindAnyObjectByType<Tooltip>(FindObjectsInactive.Include);
        if (tooltip != null && tooltip.DelaySprite != null)
        {
            _cachedDelaySprite = tooltip.DelaySprite;
            return _cachedDelaySprite;
        }
        return null;
    }

    private RectTransform CreatePill(Transform parent, string label, Color32 fill, Color32 border, Color32 textColor, Sprite icon = null)
    {
        var pillObj = new GameObject(
            "Pill",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(UnityEngine.UI.Outline),
            typeof(HorizontalLayoutGroup),
            typeof(ContentSizeFitter));
        pillObj.transform.SetParent(parent, false);

        var pillImg = pillObj.GetComponent<Image>();
        pillImg.color = fill;
        pillImg.raycastTarget = false;

        var outline = pillObj.GetComponent<UnityEngine.UI.Outline>();
        outline.effectColor = border;
        outline.effectDistance = new Vector2(1f, -1f);

        var pillLayout = pillObj.GetComponent<HorizontalLayoutGroup>();
        pillLayout.padding = new RectOffset(6, 7, 2, 2);
        pillLayout.spacing = 4f;
        pillLayout.childAlignment = TextAnchor.MiddleCenter;
        pillLayout.childControlWidth = true;
        pillLayout.childControlHeight = true;
        pillLayout.childForceExpandWidth = false;
        pillLayout.childForceExpandHeight = false;

        var fitter = pillObj.GetComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        if (icon != null)
        {
            var iconObj = new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
            iconObj.transform.SetParent(pillObj.transform, false);
            var iconImg = iconObj.GetComponent<Image>();
            iconImg.sprite = icon;
            iconImg.preserveAspect = true;
            iconImg.color = textColor;
            iconImg.raycastTarget = false;
            var iconElem = iconObj.GetComponent<LayoutElement>();
            iconElem.minWidth = 14f;
            iconElem.preferredWidth = 14f;
            iconElem.minHeight = 14f;
            iconElem.preferredHeight = 14f;
        }

        var textObj = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        textObj.transform.SetParent(pillObj.transform, false);
        var text = textObj.GetComponent<TextMeshProUGUI>();
        if (_font != null) text.font = _font;
        text.text = label;
        text.fontSize = 13.5f;
        text.fontStyle = FontStyles.Bold;
        text.color = textColor;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.raycastTarget = false;
        return (RectTransform)pillObj.transform;
    }

    private static Rect ScreenRectOf(RectTransform rect)
    {
        var corners = new Vector3[4];
        rect.GetWorldCorners(corners);
        return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
    }

    private static bool TryGetTextLink(TMP_Text text, Vector2 screenPoint, out string id, out Rect bounds)
    {
        id = null;
        bounds = default;
        if (text == null || !text.gameObject.activeInHierarchy) return false;
        var index = TMP_TextUtilities.FindIntersectingLink(text, screenPoint, null);
        if (index < 0) return false;
        var link = text.textInfo.linkInfo[index];
        id = link.GetLinkID();
        var min = new Vector2(float.MaxValue, float.MaxValue);
        var max = new Vector2(float.MinValue, float.MinValue);
        for (var i = link.linkTextfirstCharacterIndex; i < link.linkTextfirstCharacterIndex + link.linkTextLength; i++)
        {
            var character = text.textInfo.characterInfo[i];
            var bottomLeft = (Vector2)text.transform.TransformPoint(character.bottomLeft);
            var topRight = (Vector2)text.transform.TransformPoint(character.topRight);
            min = Vector2.Min(min, bottomLeft);
            max = Vector2.Max(max, topRight);
        }
        bounds = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        return true;
    }

    private static string FormatTagLabel(TooltipTag tag)
    {
        if (tag.Kind == TooltipTagKind.Delay) return tag.Label;
        return tag.Label.ToUpperInvariant();
    }

    private static (Color32 Fill, Color32 Border, Color32 Text) ColorsForTag(TooltipTagKind kind)
    {
        switch (kind)
        {
            case TooltipTagKind.Move:
                return (MoveBadgeFill, MoveBadgeBorder, MoveBadgeText);
            case TooltipTagKind.Passive:
                return (PassivePillFill, PassivePillBorder, PassivePillText);
            case TooltipTagKind.State:
                return (TriggerPillFill, TriggerPillBorder, StatePillText);
            case TooltipTagKind.Targeting:
                return (TargetingPillFill, TargetingPillBorder, TargetingPillText);
            case TooltipTagKind.Cooldown:
                return (CooldownPillFill, CooldownPillBorder, CooldownPillText);
            case TooltipTagKind.Delay:
                return (DelayPillFill, DelayPillBorder, DelayPillText);
            default:
                return (TriggerPillFill, TriggerPillBorder, TriggerPillText);
        }
    }


}
