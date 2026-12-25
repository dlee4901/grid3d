using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

public class CardItemView : LoggableBehaviour
{
    public static float CardWidth => Palette.CardWidth;
    public static float CardHeight => Palette.CardHeight;
    public static float DefaultPortraitSize => Palette.PortraitSize;
    public static float RestingPeekHeight => Palette.RestingPeekHeight;

    private static readonly Dictionary<int, Sprite> RoundedSpriteCache = new();
    private static readonly Dictionary<(int Height, int BottomRadius, int FlareRadius), Sprite> SmoothTabSpriteCache = new();
    private static readonly Dictionary<TMP_FontAsset, TMP_FontAsset> HintedBodyFontCache = new();

    private RectTransform _rootRect;
    private RectTransform _visualRect;
    private CanvasGroup _canvasGroup;
    private VerticalLayoutGroup _outerLayout;
    private Image _borderImage;
    private UISdfGraphic _frameOverlay;
    private Image _bodyImage;
    private Image _headerImage;
    private LayoutElement _headerElem;
    private HorizontalLayoutGroup _headerLayout;
    private HorizontalLayoutGroup _manaRowLayout;
    private LayoutElement _manaRowElem;
    private LayoutElement _manaSlotElem;
    private RectTransform _manaDiamondRect;
    private UISdfGraphic _manaDiamond;
    private TMP_Text _manaText;
    private GameObject _healthBadgeObj;
    private RectTransform _healthBadgeRect;
    private RectTransform _healthSquareRect;
    private UISdfGraphic _healthSquare;
    private TMP_Text _healthText;
    private TMP_Text _nameText;
    private RectTransform _portraitSlotRect;
    private SquarePortrait _squarePortrait;
    private Image _fallbackPortraitImage;
    private RawImage _livePortraitImage;
    private Image _mulliganGreyOutImage;
    private GameObject _mulliganGreyOut;
    private VerticalLayoutGroup _abilitiesLayout;
    private Transform _abilitiesContainer;
    private InteractableUI _button;
    private TMP_FontAsset _font;

    private readonly Dictionary<string, TooltipContent> _links = new();
    private readonly List<(RectTransform Rect, string LinkId)> _badgeLinks = new();
    private readonly List<(RectTransform Rect, string AbilityId, GameObject Brackets)> _miniGridTargets = new();
    private readonly List<(RectTransform Rect, string AbilityId, Image Background)> _abilitySections = new();
    private readonly Dictionary<string, Color32> _abilityAccents = new();
    private readonly HashSet<string> _activeMiniGridAbilityIds = new();
    private readonly List<TMP_Text> _bodyTexts = new();

    private string _boundUnitId;
    private GridState _lastState;
    private Color _teamColor = Color.white;
    private float _portraitSize;
    private float _fullHeight;
    private float _currentSlideY;
    private float _slideVelocity;
    private bool _spinningPortrait;
    private bool _isPlayable;
    private bool _hasHealth;
    private bool _healthHidden;

    public RectTransform RootRect => _rootRect;
    public RectTransform VisualRect => _visualRect;
    public InteractableUI Button => _button;
    public string UnitId => _boundUnitId;
    public float FullHeight => _fullHeight;

    private static CardPalette Palette => CardPalette.Resolve();

    public static CardItemView Create(Transform parent, TMP_FontAsset font, SquarePortrait portraitPrefab, float portraitSize)
    {
        var p = Palette;
        var slotObj = new GameObject("CardSlot", typeof(RectTransform), typeof(LayoutElement));
        var slotRect = (RectTransform)slotObj.transform;
        slotRect.SetParent(parent, false);
        slotRect.anchorMin = new Vector2(0.5f, 0f);
        slotRect.anchorMax = new Vector2(0.5f, 0f);
        slotRect.pivot = new Vector2(0.5f, 0f);
        slotRect.sizeDelta = new Vector2(p.CardWidth, p.RestingPeekHeight);

        var slotLayout = slotObj.GetComponent<LayoutElement>();
        slotLayout.minWidth = p.CardWidth;
        slotLayout.preferredWidth = p.CardWidth;
        slotLayout.minHeight = p.RestingPeekHeight;
        slotLayout.preferredHeight = p.RestingPeekHeight;

        var view = slotObj.AddComponent<CardItemView>();
        var size = portraitSize > 0f ? portraitSize : p.PortraitSize;
        view.Build(slotRect, font, portraitPrefab, size);
        return view;
    }

    private void OnEnable()
    {
        CardPalette.AnyChanged += OnPaletteChanged;
    }

    private void Build(RectTransform slotRect, TMP_FontAsset font, SquarePortrait portraitPrefab, float portraitSize)
    {
        _rootRect = slotRect;
        _font = font;
        _portraitSize = portraitSize;
        var p = Palette;
        _fullHeight = p.CardHeight;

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
        _visualRect.sizeDelta = new Vector2(p.CardWidth, p.CardHeight);

        _canvasGroup = visualObj.GetComponent<CanvasGroup>();
        _borderImage = visualObj.GetComponent<Image>();
        _borderImage.sprite = GetRoundedSprite(p.OuterCornerRadius);
        _borderImage.type = Image.Type.Sliced;
        _borderImage.color = Color.clear;
        _borderImage.raycastTarget = true;

        _button = visualObj.GetComponent<InteractableUI>();
        _button.OnHoldTriggered += OnCardHoldTriggered;

        var borderThick = Mathf.RoundToInt(p.BorderThickness);
        _outerLayout = visualObj.GetComponent<VerticalLayoutGroup>();
        _outerLayout.padding = new RectOffset(borderThick, borderThick, borderThick, borderThick);
        _outerLayout.childControlWidth = true;
        _outerLayout.childControlHeight = true;
        _outerLayout.childForceExpandWidth = true;
        _outerLayout.childForceExpandHeight = true;

        var bodyObj = new GameObject(
            "Body",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(Mask),
            typeof(VerticalLayoutGroup));
        bodyObj.transform.SetParent(_visualRect, false);
        _bodyImage = bodyObj.GetComponent<Image>();
        _bodyImage.sprite = GetRoundedSprite(Mathf.Max(0, p.OuterCornerRadius - borderThick));
        _bodyImage.type = Image.Type.Sliced;
        _bodyImage.color = p.CardBodyFill;
        _bodyImage.raycastTarget = false;

        var bodyMask = bodyObj.GetComponent<Mask>();
        bodyMask.showMaskGraphic = true;

        var bodyLayout = bodyObj.GetComponent<VerticalLayoutGroup>();
        bodyLayout.padding = new RectOffset(0, 0, 0, 0);
        bodyLayout.spacing = 0f;
        bodyLayout.childControlWidth = true;
        bodyLayout.childControlHeight = true;
        bodyLayout.childForceExpandWidth = true;
        bodyLayout.childForceExpandHeight = false;

        BuildTopSplit(bodyObj.transform, portraitPrefab, portraitSize);
        BuildAbilitiesContainer(bodyObj.transform);
        BuildCardFrameOverlay(_visualRect);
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

    private static Sprite GetSmoothTabSprite(int height, int bottomRadius, int flareRadius)
    {
        var h = Mathf.Max(4, height);
        var rBot = Mathf.Clamp(bottomRadius, 0, h - 2);
        var rFlare = Mathf.Clamp(flareRadius, 0, h - rBot);
        var key = (h, rBot, rFlare);
        if (SmoothTabSpriteCache.TryGetValue(key, out var cached) && cached != null) return cached;

        const int scale = 2;
        var sideSpan = rFlare + rBot;
        var logicalW = sideSpan * 2 + 4;
        var halfW = logicalW * 0.5f;
        var texW = logicalW * scale;
        var texH = h * scale;

        var tex = new Texture2D(texW, texH, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        var pixels = new Color32[texW * texH];
        for (var y = 0; y < texH; y++)
        {
            var py = (y + 0.5f) / scale;
            var rowOffset = y * texW;
            for (var x = 0; x < texW; x++)
            {
                var px = (x + 0.5f) / scale;
                var mx = px <= halfW ? px : logicalW - px;
                float dist;
                if (mx <= sideSpan)
                {
                    if (rFlare > 0 && py >= h - rFlare)
                    {
                        if (mx >= rFlare)
                        {
                            dist = -10f;
                        }
                        else
                        {
                            var dy = py - (h - rFlare);
                            dist = rFlare - Mathf.Sqrt(mx * mx + dy * dy);
                        }
                    }
                    else if (rBot > 0 && py < rBot)
                    {
                        var dx = sideSpan - mx;
                        var dy = rBot - py;
                        dist = Mathf.Sqrt(dx * dx + dy * dy) - rBot;
                    }
                    else
                    {
                        dist = rFlare - mx;
                    }
                }
                else
                {
                    dist = -10f;
                }
                var alpha = Mathf.Clamp01(0.5f - dist);
                pixels[rowOffset + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
            }
        }
        tex.SetPixels32(pixels);
        tex.Apply(false, true);
        var sideBorder = (sideSpan + 1) * scale;
        var sprite = Sprite.Create(
            tex,
            new Rect(0f, 0f, texW, texH),
            new Vector2(0.5f, 0.5f),
            100f * scale,
            0,
            SpriteMeshType.FullRect,
            new Vector4(sideBorder, 0f, sideBorder, 0f));
        SmoothTabSpriteCache[key] = sprite;
        return sprite;
    }

    private void BuildCardFrameOverlay(RectTransform parent)
    {
        var p = Palette;
        var frameObj = new GameObject(
            "CardFrameOverlay",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(UISdfGraphic),
            typeof(LayoutElement));
        var frameRect = (RectTransform)frameObj.transform;
        frameRect.SetParent(parent, false);
        frameRect.anchorMin = Vector2.zero;
        frameRect.anchorMax = Vector2.one;
        frameRect.offsetMin = Vector2.zero;
        frameRect.offsetMax = Vector2.zero;

        var elem = frameObj.GetComponent<LayoutElement>();
        elem.ignoreLayout = true;

        _frameOverlay = frameObj.GetComponent<UISdfGraphic>();
        _frameOverlay.Configure(p.CardNeutralBorder, Color.clear, p.BorderThickness, p.OuterCornerRadius, UISdfShape.RoundedFrame);
        _frameOverlay.raycastTarget = false;
    }

    private void BuildMulliganGreyOut(RectTransform parent)
    {
        var p = Palette;
        var overlayObj = new GameObject(
            "MulliganGreyOut",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(LayoutElement));
        var overlayRect = (RectTransform)overlayObj.transform;
        overlayRect.SetParent(parent, false);
        overlayRect.anchorMin = Vector2.zero;
        overlayRect.anchorMax = Vector2.one;
        overlayRect.offsetMin = Vector2.zero;
        overlayRect.offsetMax = Vector2.zero;

        var elem = overlayObj.GetComponent<LayoutElement>();
        elem.ignoreLayout = true;

        _mulliganGreyOutImage = overlayObj.GetComponent<Image>();
        _mulliganGreyOutImage.sprite = GetRoundedSprite(p.OuterCornerRadius);
        _mulliganGreyOutImage.type = Image.Type.Sliced;
        _mulliganGreyOutImage.color = p.MulliganGreyOverlay;
        _mulliganGreyOutImage.raycastTarget = false;

        _mulliganGreyOut = overlayObj;
        _mulliganGreyOut.SetActive(false);
    }

    private void BuildTopSplit(Transform parent, SquarePortrait portraitPrefab, float portraitSize)
    {
        var p = Palette;
        var borderPad = p.BorderPadding;
        var headerHeight = portraitSize + borderPad * 2f;
        var splitObj = new GameObject(
            "TopSplit",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(HorizontalLayoutGroup),
            typeof(LayoutElement));
        splitObj.transform.SetParent(parent, false);

        _headerImage = splitObj.GetComponent<Image>();
        _headerImage.color = p.HeaderFill;
        _headerImage.raycastTarget = false;

        _headerElem = splitObj.GetComponent<LayoutElement>();
        _headerElem.minHeight = headerHeight;
        _headerElem.preferredHeight = headerHeight;
        _headerElem.flexibleHeight = 0f;

        _headerLayout = splitObj.GetComponent<HorizontalLayoutGroup>();
        _headerLayout.padding = new RectOffset(borderPad, borderPad, borderPad, borderPad);
        _headerLayout.spacing = p.ColumnSpacing;
        _headerLayout.childAlignment = TextAnchor.MiddleLeft;
        _headerLayout.childControlWidth = true;
        _headerLayout.childControlHeight = true;
        _headerLayout.childForceExpandWidth = false;
        _headerLayout.childForceExpandHeight = false;

        BuildTopLeftColumn(splitObj.transform, portraitSize);
        BuildTopRightPortrait(splitObj.transform, portraitPrefab, portraitSize);
    }

    private void BuildTopLeftColumn(Transform parent, float portraitSize)
    {
        var p = Palette;
        var leftObj = new GameObject("TopLeft", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
        leftObj.transform.SetParent(parent, false);

        var leftLayout = leftObj.GetComponent<VerticalLayoutGroup>();
        leftLayout.padding = new RectOffset(0, 0, 0, 0);
        leftLayout.spacing = 0f;
        leftLayout.childAlignment = TextAnchor.UpperLeft;
        leftLayout.childControlWidth = true;
        leftLayout.childControlHeight = true;
        leftLayout.childForceExpandWidth = true;
        leftLayout.childForceExpandHeight = false;

        var leftElem = leftObj.GetComponent<LayoutElement>();
        leftElem.flexibleWidth = 1f;
        leftElem.minHeight = portraitSize;
        leftElem.preferredHeight = portraitSize;

        var manaRow = new GameObject("ManaRow", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
        manaRow.transform.SetParent(leftObj.transform, false);
        _manaRowElem = manaRow.GetComponent<LayoutElement>();
        _manaRowElem.minHeight = p.ManaDiamondSlotSize;
        _manaRowElem.preferredHeight = p.ManaDiamondSlotSize;
        _manaRowElem.flexibleHeight = 0f;

        _manaRowLayout = manaRow.GetComponent<HorizontalLayoutGroup>();
        _manaRowLayout.padding = new RectOffset(0, 0, 0, 0);
        _manaRowLayout.spacing = p.BorderPadding;
        _manaRowLayout.childAlignment = TextAnchor.MiddleLeft;
        _manaRowLayout.childControlWidth = true;
        _manaRowLayout.childControlHeight = true;
        _manaRowLayout.childForceExpandWidth = false;
        _manaRowLayout.childForceExpandHeight = false;

        var manaObj = new GameObject("ManaDiamond", typeof(RectTransform), typeof(LayoutElement));
        manaObj.transform.SetParent(manaRow.transform, false);
        _manaSlotElem = manaObj.GetComponent<LayoutElement>();
        _manaSlotElem.minWidth = p.ManaDiamondSlotSize;
        _manaSlotElem.preferredWidth = p.ManaDiamondSlotSize;
        _manaSlotElem.minHeight = p.ManaDiamondSlotSize;
        _manaSlotElem.preferredHeight = p.ManaDiamondSlotSize;

        var diamondDiag = Mathf.Min(p.ManaDiamondSlotSize, (p.ManaDiamondInnerSize + p.HeaderOutlineThickness * 2f) * 1.41421356f);
        var diamondObj = new GameObject(
            "DiamondBg",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(UISdfGraphic));
        _manaDiamondRect = (RectTransform)diamondObj.transform;
        _manaDiamondRect.SetParent(manaObj.transform, false);
        _manaDiamondRect.anchorMin = new Vector2(0.5f, 0.5f);
        _manaDiamondRect.anchorMax = new Vector2(0.5f, 0.5f);
        _manaDiamondRect.pivot = new Vector2(0.5f, 0.5f);
        _manaDiamondRect.anchoredPosition = Vector2.zero;
        _manaDiamondRect.sizeDelta = new Vector2(diamondDiag, diamondDiag);

        _manaDiamond = diamondObj.GetComponent<UISdfGraphic>();
        _manaDiamond.Configure(p.ManaFill, p.ManaBorder, p.HeaderOutlineThickness, 0f, UISdfShape.Diamond);
        _manaDiamond.raycastTarget = false;

        var manaTextObj = new GameObject("Cost", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        var manaTextRect = (RectTransform)manaTextObj.transform;
        manaTextRect.SetParent(manaObj.transform, false);
        manaTextRect.anchorMin = Vector2.zero;
        manaTextRect.anchorMax = Vector2.one;
        manaTextRect.offsetMin = Vector2.zero;
        manaTextRect.offsetMax = Vector2.zero;
        _manaText = manaTextObj.GetComponent<TextMeshProUGUI>();
        var manaFont = p.ResolveFont(p.ManaFont, _font);
        if (manaFont != null) _manaText.font = manaFont;
        _manaText.fontSize = p.ManaFontSize;
        _manaText.color = Color.white;
        _manaText.alignment = TextAlignmentOptions.Center;
        _manaText.raycastTarget = false;

        var nameObj = new GameObject("Name", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI), typeof(LayoutElement));
        nameObj.transform.SetParent(leftObj.transform, false);
        _nameText = nameObj.GetComponent<TextMeshProUGUI>();
        var titleFont = p.ResolveFont(p.TitleFont, _font);
        if (titleFont != null) _nameText.font = titleFont;
        _nameText.fontSize = p.HeaderFontSize;
        _nameText.enableAutoSizing = true;
        _nameText.fontSizeMin = Mathf.Min(p.PillFontSize, p.HeaderFontSize);
        _nameText.fontSizeMax = p.HeaderFontSize;
        _nameText.lineSpacing = p.HeaderLineSpacing;
        _nameText.color = p.TitleColor;
        _nameText.alignment = TextAlignmentOptions.BottomLeft;
        ApplyNameDescenderMargin(p);
        _nameText.overflowMode = TextOverflowModes.Ellipsis;
        _nameText.textWrappingMode = TextWrappingModes.Normal;
        _nameText.raycastTarget = false;

        var nameElem = nameObj.GetComponent<LayoutElement>();
        nameElem.flexibleWidth = 1f;
        nameElem.flexibleHeight = 1f;
    }

    private void ApplyNameDescenderMargin(CardPalette p)
    {
        if (_nameText == null) return;
        var bottomMargin = 0f;
        var titleFont = _nameText.font;
        if (titleFont != null && titleFont.faceInfo.pointSize > 0f && p.HeaderFontSize > 0f)
        {
            var face = titleFont.faceInfo;
            var faceScale = face.scale > 0f ? face.scale : 1f;
            var fontScale = p.HeaderFontSize / face.pointSize * faceScale;
            bottomMargin = Mathf.Min(0f, face.descentLine * fontScale);
        }
        _nameText.margin = new Vector4(0f, 0f, 0f, bottomMargin);
    }

    private void BuildTopRightPortrait(Transform parent, SquarePortrait portraitPrefab, float portraitSize)
    {
        var p = Palette;
        var slotObj = new GameObject("PortraitSlot", typeof(RectTransform), typeof(LayoutElement));
        var slotRect = (RectTransform)slotObj.transform;
        _portraitSlotRect = slotRect;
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
            _squarePortrait.SetBorderOverride(p.PortraitFrameBorder);
            _squarePortrait.SetFrameVisible(p.ShowPortraitFrame);
        }
        else
        {
            var imgObj = new GameObject("Portrait", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var imgRect = (RectTransform)imgObj.transform;
            imgRect.SetParent(slotRect, false);
            imgRect.anchorMin = Vector2.zero;
            imgRect.anchorMax = Vector2.one;
            imgRect.offsetMin = Vector2.zero;
            imgRect.offsetMax = Vector2.zero;

            _fallbackPortraitImage = imgObj.GetComponent<Image>();
            _fallbackPortraitImage.preserveAspect = true;
            _fallbackPortraitImage.raycastTarget = false;
        }

        var liveObj = new GameObject("LivePortrait", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
        var liveRect = (RectTransform)liveObj.transform;
        if (_squarePortrait != null && _squarePortrait.Image != null)
        {
            var portraitImageRect = _squarePortrait.Image.rectTransform;
            liveRect.SetParent(portraitImageRect.parent, false);
            liveRect.SetSiblingIndex(portraitImageRect.GetSiblingIndex() + 1);
            liveRect.anchorMin = portraitImageRect.anchorMin;
            liveRect.anchorMax = portraitImageRect.anchorMax;
            liveRect.pivot = portraitImageRect.pivot;
            liveRect.offsetMin = portraitImageRect.offsetMin;
            liveRect.offsetMax = portraitImageRect.offsetMax;
        }
        else
        {
            liveRect.SetParent(slotRect, false);
            liveRect.anchorMin = Vector2.zero;
            liveRect.anchorMax = Vector2.one;
            liveRect.offsetMin = Vector2.zero;
            liveRect.offsetMax = Vector2.zero;
        }
        _livePortraitImage = liveObj.GetComponent<RawImage>();
        _livePortraitImage.raycastTarget = false;
        _livePortraitImage.enabled = false;

        BuildPortraitHealthBadge(slotRect);
    }

    private void BuildPortraitHealthBadge(RectTransform slotRect)
    {
        var p = Palette;
        _healthBadgeObj = new GameObject("HealthSquare", typeof(RectTransform));
        _healthBadgeRect = (RectTransform)_healthBadgeObj.transform;
        _healthBadgeRect.SetParent(slotRect, false);
        _healthBadgeRect.anchorMin = new Vector2(1f, 0f);
        _healthBadgeRect.anchorMax = new Vector2(1f, 0f);
        _healthBadgeRect.pivot = new Vector2(1f, 0f);
        _healthBadgeRect.anchoredPosition = Vector2.zero;
        _healthBadgeRect.sizeDelta = new Vector2(p.HealthBadgeSize, p.HealthBadgeSize);

        var healthSquareObj = new GameObject(
            "SquareBg",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(UISdfGraphic));
        _healthSquareRect = (RectTransform)healthSquareObj.transform;
        _healthSquareRect.SetParent(_healthBadgeObj.transform, false);
        _healthSquareRect.anchorMin = new Vector2(0.5f, 0.5f);
        _healthSquareRect.anchorMax = new Vector2(0.5f, 0.5f);
        _healthSquareRect.pivot = new Vector2(0.5f, 0.5f);
        _healthSquareRect.anchoredPosition = Vector2.zero;
        _healthSquareRect.sizeDelta = new Vector2(p.HealthBadgeSize, p.HealthBadgeSize);

        _healthSquare = healthSquareObj.GetComponent<UISdfGraphic>();
        _healthSquare.Configure(p.HealthFill, p.HealthBorder, p.HeaderOutlineThickness, 0f, UISdfShape.Heart);
        _healthSquare.raycastTarget = false;

        var healthTextObj = new GameObject("Health", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        var healthTextRect = (RectTransform)healthTextObj.transform;
        healthTextRect.SetParent(_healthBadgeObj.transform, false);
        healthTextRect.anchorMin = Vector2.zero;
        healthTextRect.anchorMax = Vector2.one;
        healthTextRect.offsetMin = new Vector2(0f, p.HealthBadgeSize * 0.10f);
        healthTextRect.offsetMax = Vector2.zero;
        _healthText = healthTextObj.GetComponent<TextMeshProUGUI>();
        var manaFont = p.ResolveFont(p.ManaFont, _font);
        if (manaFont != null) _healthText.font = manaFont;
        _healthText.fontSize = p.HealthFontSize;
        _healthText.color = Color.white;
        _healthText.alignment = TextAlignmentOptions.Center;
        _healthText.raycastTarget = false;
        _healthBadgeObj.SetActive(false);
    }

    private void BuildAbilitiesContainer(Transform parent)
    {
        var listObj = new GameObject("Abilities", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
        listObj.transform.SetParent(parent, false);
        _abilitiesLayout = listObj.GetComponent<VerticalLayoutGroup>();
        _abilitiesLayout.padding = new RectOffset(0, 0, 0, 0);
        _abilitiesLayout.spacing = 0f;
        _abilitiesLayout.childControlWidth = true;
        _abilitiesLayout.childControlHeight = true;
        _abilitiesLayout.childForceExpandWidth = true;
        _abilitiesLayout.childForceExpandHeight = false;

        var elem = listObj.GetComponent<LayoutElement>();
        elem.flexibleHeight = 1f;

        _abilitiesContainer = listObj.transform;
    }

    private void OnPaletteChanged()
    {
        if (!isActiveAndEnabled || _visualRect == null) return;
        RefreshStyle();
    }

    public void RefreshStyle()
    {
        var p = Palette;
        var borderPad = p.BorderPadding;
        var borderThick = Mathf.RoundToInt(p.BorderThickness);

        _fullHeight = p.CardHeight;
        _visualRect.sizeDelta = new Vector2(p.CardWidth, p.CardHeight);

        if (_outerLayout != null)
        {
            _outerLayout.padding = new RectOffset(borderThick, borderThick, borderThick, borderThick);
        }
        if (_borderImage != null)
        {
            _borderImage.sprite = GetRoundedSprite(p.OuterCornerRadius);
            _borderImage.color = Color.clear;
        }
        if (_frameOverlay != null)
        {
            _frameOverlay.Configure(ResolveBorderColor(p), Color.clear, p.BorderThickness, p.OuterCornerRadius, UISdfShape.RoundedFrame);
        }
        if (_bodyImage != null)
        {
            _bodyImage.sprite = GetRoundedSprite(Mathf.Max(0, p.OuterCornerRadius - borderThick));
            _bodyImage.color = p.CardBodyFill;
        }
        if (_headerImage != null) _headerImage.color = p.HeaderFill;
        if (_headerElem != null)
        {
            var headerHeight = _portraitSize + borderPad * 2f;
            _headerElem.minHeight = headerHeight;
            _headerElem.preferredHeight = headerHeight;
        }
        if (_headerLayout != null)
        {
            _headerLayout.padding = new RectOffset(borderPad, borderPad, borderPad, borderPad);
            _headerLayout.spacing = p.ColumnSpacing;
        }
        if (_manaRowElem != null)
        {
            _manaRowElem.minHeight = p.ManaDiamondSlotSize;
            _manaRowElem.preferredHeight = p.ManaDiamondSlotSize;
        }
        if (_manaRowLayout != null)
        {
            _manaRowLayout.padding = new RectOffset(0, 0, 0, 0);
            _manaRowLayout.spacing = p.BorderPadding;
        }
        if (_manaSlotElem != null)
        {
            _manaSlotElem.minWidth = p.ManaDiamondSlotSize;
            _manaSlotElem.preferredWidth = p.ManaDiamondSlotSize;
            _manaSlotElem.minHeight = p.ManaDiamondSlotSize;
            _manaSlotElem.preferredHeight = p.ManaDiamondSlotSize;
        }
        if (_manaDiamondRect != null)
        {
            var diamondDiag = Mathf.Min(p.ManaDiamondSlotSize, (p.ManaDiamondInnerSize + p.HeaderOutlineThickness * 2f) * 1.41421356f);
            _manaDiamondRect.sizeDelta = new Vector2(diamondDiag, diamondDiag);
        }
        if (_manaDiamond != null)
        {
            _manaDiamond.Configure(p.ManaFill, p.ManaBorder, p.HeaderOutlineThickness, 0f, UISdfShape.Diamond);
        }
        if (_manaText != null)
        {
            var manaFont = p.ResolveFont(p.ManaFont, _font);
            if (manaFont != null) _manaText.font = manaFont;
            _manaText.fontSize = p.ManaFontSize;
        }
        if (_healthBadgeRect != null)
        {
            _healthBadgeRect.anchoredPosition = Vector2.zero;
            _healthBadgeRect.sizeDelta = new Vector2(p.HealthBadgeSize, p.HealthBadgeSize);
        }
        if (_healthSquareRect != null)
        {
            _healthSquareRect.sizeDelta = new Vector2(p.HealthBadgeSize, p.HealthBadgeSize);
        }
        if (_healthSquare != null)
        {
            _healthSquare.Configure(p.HealthFill, p.HealthBorder, p.HeaderOutlineThickness, 0f, UISdfShape.Heart);
        }
        if (_healthText != null)
        {
            var manaFont = p.ResolveFont(p.ManaFont, _font);
            if (manaFont != null) _healthText.font = manaFont;
            _healthText.fontSize = p.HealthFontSize;
            _healthText.rectTransform.offsetMin = new Vector2(0f, p.HealthBadgeSize * 0.10f);
        }
        if (_nameText != null)
        {
            var titleFont = p.ResolveFont(p.TitleFont, _font);
            if (titleFont != null) _nameText.font = titleFont;
            _nameText.fontSize = p.HeaderFontSize;
            _nameText.fontSizeMin = Mathf.Min(p.PillFontSize, p.HeaderFontSize);
            _nameText.fontSizeMax = p.HeaderFontSize;
            _nameText.lineSpacing = p.HeaderLineSpacing;
            _nameText.color = p.TitleColor;
            ApplyNameDescenderMargin(p);
        }
        if (_squarePortrait != null)
        {
            _squarePortrait.SetBorderOverride(p.PortraitFrameBorder);
            _squarePortrait.SetFrameVisible(p.ShowPortraitFrame);
            if (_livePortraitImage != null && _squarePortrait.Image != null)
            {
                var portraitImageRect = _squarePortrait.Image.rectTransform;
                var liveRect = _livePortraitImage.rectTransform;
                liveRect.anchorMin = portraitImageRect.anchorMin;
                liveRect.anchorMax = portraitImageRect.anchorMax;
                liveRect.pivot = portraitImageRect.pivot;
                liveRect.offsetMin = portraitImageRect.offsetMin;
                liveRect.offsetMax = portraitImageRect.offsetMax;
            }
        }

        if (_mulliganGreyOutImage != null)
        {
            _mulliganGreyOutImage.sprite = GetRoundedSprite(p.OuterCornerRadius);
            _mulliganGreyOutImage.color = p.MulliganGreyOverlay;
        }
        if (_abilitiesLayout != null)
        {
            _abilitiesLayout.padding = new RectOffset(0, 0, 0, 0);
            _abilitiesLayout.spacing = 0f;
        }

        if (!string.IsNullOrEmpty(_boundUnitId) && _lastState != null && IdRegistry<EntityConfig>.TryGet(_boundUnitId, out var config))
        {
            RebuildAbilities(config, _lastState);
        }
        LayoutRebuilder.ForceRebuildLayoutImmediate(_visualRect);
    }

    public void BindUnit(string unitId, GridState state, Color teamColor)
    {
        var unitChanged = _boundUnitId != unitId;
        var colorChanged = _teamColor != teamColor;
        _teamColor = teamColor;
        _lastState = state;

        if (!unitChanged && !colorChanged) return;

        _boundUnitId = unitId;
        if (!IdRegistry<EntityConfig>.TryGet(unitId, out var config)) return;

        var p = Palette;
        _manaText.text = config.Cost.ToString();
        _nameText.text = DisplayNames.Of(config).ToUpperInvariant();
        if (unitChanged)
        {
            _healthHidden = false;
            _abilityAccents.Clear();
            _activeMiniGridAbilityIds.Clear();
        }
        _hasHealth = !config.IsSpell && config.Health > 0;
        if (_healthBadgeObj != null)
        {
            if (_hasHealth && _healthText != null)
            {
                _healthText.text = config.Health.ToString();
            }
            UpdateHealthBadgeVisibility();
        }

        if (_squarePortrait != null)
        {
            _squarePortrait.Configure(PortraitElements.None);
            _squarePortrait.BindUnit(unitId, teamColor);
            _squarePortrait.SetArmed(false);
            _squarePortrait.SetBorderOverride(p.PortraitFrameBorder);
            _squarePortrait.SetFrameVisible(p.ShowPortraitFrame);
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

        _fullHeight = p.CardHeight;
        _visualRect.sizeDelta = new Vector2(p.CardWidth, p.CardHeight);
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

    private void Update()
    {
        if (!_healthHidden) return;
        if (_visualRect == null || !TryGetPointerPosition(out var pointerPos))
        {
            SetHealthHidden(false);
            return;
        }
        if (!RectTransformUtility.RectangleContainsScreenPoint(_visualRect, pointerPos, null))
        {
            SetHealthHidden(false);
            return;
        }
        if (WasPointerPressedThisFrame())
        {
            var insidePortrait = _portraitSlotRect != null
                && RectTransformUtility.RectangleContainsScreenPoint(_portraitSlotRect, pointerPos, null);
            if (!insidePortrait)
            {
                SetHealthHidden(false);
            }
        }
    }

    private void OnCardHoldTriggered()
    {
        if (!_hasHealth || _portraitSlotRect == null) return;
        if (!TryGetPointerPosition(out var pointerPos)) return;
        if (!RectTransformUtility.RectangleContainsScreenPoint(_portraitSlotRect, pointerPos, null)) return;
        SetHealthHidden(!_healthHidden);
    }

    private void SetHealthHidden(bool hidden)
    {
        if (_healthHidden == hidden) return;
        _healthHidden = hidden;
        UpdateHealthBadgeVisibility();
    }

    private void UpdateHealthBadgeVisibility()
    {
        if (_healthBadgeObj == null) return;
        _healthBadgeObj.SetActive(_hasHealth && !_healthHidden);
    }

    private static bool TryGetPointerPosition(out Vector2 position)
    {
        var touch = Touchscreen.current;
        if (touch != null && touch.primaryTouch.press.isPressed)
        {
            position = touch.primaryTouch.position.ReadValue();
            return true;
        }
        var mouse = Mouse.current;
        if (mouse != null)
        {
            position = mouse.position.ReadValue();
            return true;
        }
        if (touch != null)
        {
            position = touch.primaryTouch.position.ReadValue();
            return true;
        }
        if (Pointer.current != null)
        {
            position = Pointer.current.position.ReadValue();
            return true;
        }
        position = default;
        return false;
    }

    private static bool WasPointerPressedThisFrame()
    {
        var touch = Touchscreen.current;
        if (touch != null && touch.primaryTouch.press.wasPressedThisFrame)
        {
            return true;
        }
        var mouse = Mouse.current;
        if (mouse != null)
        {
            if (mouse.leftButton.wasPressedThisFrame) return true;
            if (mouse.rightButton.wasPressedThisFrame) return true;
            if (mouse.middleButton.wasPressedThisFrame) return true;
        }
        return Pointer.current != null && Pointer.current.press.wasPressedThisFrame;
    }

    private void OnDisable()
    {
        CardPalette.AnyChanged -= OnPaletteChanged;
        SetHealthHidden(false);
        if (_spinningPortrait)
        {
            _spinningPortrait = false;
            ApplySpinningPortrait(false);
        }
    }

    private void OnDestroy()
    {
        CardPalette.AnyChanged -= OnPaletteChanged;
        if (_button != null) _button.OnHoldTriggered -= OnCardHoldTriggered;
        SpinningPortraitPreview.Release(this);
    }

    public void BindEntity(Entity entity, GridState state, int viewerSide, Color teamColor)
    {
        if (entity == null || state == null) return;
        BindUnit(entity.Id, state, teamColor);
        _hasHealth = entity.TryGetComponent<HealthComponent>(out var health) && health.Current > 0;
        if (_healthBadgeObj != null)
        {
            if (_hasHealth && _healthText != null)
            {
                _healthText.text = health.Current.ToString();
            }
            UpdateHealthBadgeVisibility();
        }
        if (_squarePortrait != null)
        {
            _squarePortrait.Configure(PortraitElements.None);
            _squarePortrait.SetHealthVisible(false);
            _squarePortrait.SetArmed(false);
            _squarePortrait.SetBorderOverride(Palette.PortraitFrameBorder);
            _squarePortrait.SetFrameVisible(Palette.ShowPortraitFrame);
        }
        FitSlotToFullHeight();
    }

    public void FitSlotToFullHeight()
    {
        if (_rootRect == null || _visualRect == null) return;
        var p = Palette;
        _fullHeight = p.CardHeight;
        _visualRect.sizeDelta = new Vector2(p.CardWidth, p.CardHeight);
        LayoutRebuilder.ForceRebuildLayoutImmediate(_visualRect);
        _rootRect.sizeDelta = new Vector2(p.CardWidth, p.CardHeight);
        var elem = _rootRect.GetComponent<LayoutElement>();
        if (elem != null)
        {
            elem.minWidth = p.CardWidth;
            elem.preferredWidth = p.CardWidth;
            elem.minHeight = p.CardHeight;
            elem.preferredHeight = p.CardHeight;
        }
        _currentSlideY = 0f;
        _slideVelocity = 0f;
        _visualRect.anchoredPosition = Vector2.zero;
    }

    public void RestoreHandSlotHeight()
    {
        if (_rootRect == null) return;
        var p = Palette;
        _rootRect.sizeDelta = new Vector2(p.CardWidth, p.RestingPeekHeight);
        var elem = _rootRect.GetComponent<LayoutElement>();
        if (elem != null)
        {
            elem.minWidth = p.CardWidth;
            elem.preferredWidth = p.CardWidth;
            elem.minHeight = p.RestingPeekHeight;
            elem.preferredHeight = p.RestingPeekHeight;
        }
    }

    private Color32 ResolveBorderColor(CardPalette p)
    {
        return _isPlayable ? p.CardPlayableBorder : p.CardNeutralBorder;
    }

    public void SetVisualState(bool playable, bool mulliganReplace, bool hidden)
    {
        var p = Palette;
        _isPlayable = playable;
        _borderImage.color = Color.clear;
        if (_frameOverlay != null) _frameOverlay.FillColor = ResolveBorderColor(p);

        if (_manaDiamond != null)
        {
            _manaDiamond.FillColor = p.ManaFill;
            _manaDiamond.BorderColor = p.ManaBorder;
        }
        _manaText.color = Color.white;
        if (_healthSquare != null)
        {
            _healthSquare.FillColor = p.HealthFill;
            _healthSquare.BorderColor = p.HealthBorder;
        }
        if (_healthText != null)
        {
            _healthText.color = Color.white;
        }

        if (_mulliganGreyOut != null)
        {
            _mulliganGreyOut.SetActive(mulliganReplace);
            if (mulliganReplace) _mulliganGreyOut.transform.SetAsLastSibling();
        }
        if (hidden) SetHealthHidden(false);
        _canvasGroup.alpha = hidden ? 0f : (mulliganReplace ? p.MulliganAlpha : 1f);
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
        var p = Palette;
        return Mathf.Max(0f, _fullHeight - p.RestingPeekHeight + p.ExpandedSlideExtra);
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

    public bool TryGetAbilityGridAt(Vector2 screenPoint, out string abilityId)
    {
        for (var i = 0; i < _miniGridTargets.Count; i++)
        {
            var target = _miniGridTargets[i];
            if (target.Rect == null || !target.Rect.gameObject.activeInHierarchy) continue;
            if (!RectTransformUtility.RectangleContainsScreenPoint(target.Rect, screenPoint, null)) continue;
            abilityId = target.AbilityId;
            return true;
        }
        abilityId = null;
        return false;
    }

    public bool TryGetAbilitySectionAt(Vector2 screenPoint, out string abilityId)
    {
        for (var i = 0; i < _abilitySections.Count; i++)
        {
            var section = _abilitySections[i];
            if (section.Rect == null || !section.Rect.gameObject.activeInHierarchy) continue;
            if (!RectTransformUtility.RectangleContainsScreenPoint(section.Rect, screenPoint, null)) continue;
            abilityId = section.AbilityId;
            return true;
        }
        abilityId = null;
        return false;
    }

    public void SetActiveMiniGrids(IReadOnlyCollection<string> abilityIds)
    {
        _activeMiniGridAbilityIds.Clear();
        if (abilityIds != null)
        {
            foreach (var id in abilityIds)
            {
                if (!string.IsNullOrEmpty(id)) _activeMiniGridAbilityIds.Add(id);
            }
        }
        ApplyActiveMiniGrid();
    }

    private void ApplyActiveMiniGrid()
    {
        for (var i = 0; i < _miniGridTargets.Count; i++)
        {
            var target = _miniGridTargets[i];
            if (target.Brackets == null) continue;
            var active = _activeMiniGridAbilityIds.Contains(target.AbilityId);
            target.Brackets.SetActive(active);
        }
    }

    public void SetAbilityAccents(Dictionary<string, Color32> accents)
    {
        _abilityAccents.Clear();
        if (accents != null)
        {
            foreach (var pair in accents)
            {
                _abilityAccents[pair.Key] = pair.Value;
            }
        }
        ApplyAbilityAccents();
    }

    private void ApplyAbilityAccents()
    {
        var p = Palette;
        var fillBlend = p.SectionAccentFillBlend;
        for (var i = 0; i < _abilitySections.Count; i++)
        {
            var section = _abilitySections[i];
            var hasAccent = _abilityAccents.TryGetValue(section.AbilityId, out var accent);
            if (section.Background != null)
            {
                section.Background.color = hasAccent
                    ? Color32.Lerp(p.CardBodyFill, accent, fillBlend)
                    : p.CardBodyFill;
            }
        }
    }

    private sealed class PreparedAbilitySection
    {
        public string AbilityId;
        public TooltipContent Tooltip;
        public bool HasTabRow;
        public bool HasBadges;
        public string Body;
        public int LineCount;
        public Transform GridSlot;
        public LayoutElement GridSlotElem;
        public TextMeshProUGUI BodyText;
        public LayoutElement BodyElem;
    }

    private void RebuildAbilities(EntityConfig config, GridState state)
    {
        _links.Clear();
        _badgeLinks.Clear();
        _miniGridTargets.Clear();
        _abilitySections.Clear();
        _bodyTexts.Clear();

        for (var i = _abilitiesContainer.childCount - 1; i >= 0; i--)
        {
            Destroy(_abilitiesContainer.GetChild(i).gameObject);
        }

        var p = Palette;
        var previewEntity = state.Definition.CreateEntity(config, 1);
        Ability moveAbility = null;
        var otherAbilities = new List<Ability>();
        if (previewEntity.TryGetComponent<AbilityComponent>(out var abilityComponent))
        {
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
        }

        var scale = UIPixelSnap.ScaleOf(this);
        var maxCellSize = CardShapeMiniGrid.MaxCellSize(scale, p);
        var idRowHeight = ComputeIdRowHeight(maxCellSize, scale, p);

        var hasIdRow = BuildEntityHeaderSection(
            _abilitiesContainer,
            config,
            moveAbility,
            state,
            idRowHeight,
            out var moveShapes,
            out var moveGridSlot,
            out var moveGridSlotElem);

        var sections = new List<PreparedAbilitySection>(otherAbilities.Count);
        for (var i = 0; i < otherAbilities.Count; i++)
        {
            var tooltip = TooltipText.ForAbility(otherAbilities[i], state, null, config.IsSpell);
            RegisterLinks(tooltip.Links);
            var hasTabRow = HasTabRowTags(tooltip.Tags);
            var hasBadges = tooltip.CardBadges.Count > 0;
            var body = !string.IsNullOrEmpty(tooltip.CardBody) ? tooltip.CardBody : (hasBadges ? "" : tooltip.Body);
            var initialLines = hasBadges || !string.IsNullOrEmpty(body) ? 1 : 0;
            sections.Add(new PreparedAbilitySection
            {
                AbilityId = otherAbilities[i].Id,
                Tooltip = tooltip,
                HasTabRow = hasTabRow,
                HasBadges = hasBadges,
                Body = body,
                LineCount = initialLines
            });
        }

        var innerWidth = p.CardWidth - p.BorderThickness * 2f;
        var contentWidth = innerWidth - p.BorderPadding * 2f;

        for (var i = 0; i < sections.Count; i++)
        {
            var section = sections[i];
            var estimatedGridWidth = section.Tooltip.Shapes.Count > 0
                ? CardShapeMiniGrid.MeasureTotalWidth(section.Tooltip.Shapes, maxCellSize, scale, p)
                : 0f;
            BuildAbilitySection(_abilitiesContainer, section, contentWidth, estimatedGridWidth, scale, p);
        }

        var availableAbilitiesHeight = p.CardHeight - p.BorderThickness * 2f - (_portraitSize + p.BorderPadding * 2f);
        var cellSize = FitCellSizeToCardBody(sections, hasIdRow, idRowHeight, moveShapes, maxCellSize, availableAbilitiesHeight, scale, p);
        if (cellSize < maxCellSize - 0.01f)
        {
            for (var i = 0; i < sections.Count; i++)
            {
                var section = sections[i];
                if (section.BodyText == null || section.Tooltip.Shapes.Count == 0) continue;
                var gridWidth = CardShapeMiniGrid.MeasureTotalWidth(section.Tooltip.Shapes, cellSize, scale, p);
                var availableLeftWidth = Mathf.Max(1f, contentWidth - gridWidth - p.ColumnSpacing);
                var newLines = MeasureLineCount(section.BodyText, availableLeftWidth, p.BodyRowHeight);
                if (newLines != section.LineCount)
                {
                    section.LineCount = newLines;
                    var totalHeight = newLines * p.BodyRowHeight;
                    section.BodyElem.minHeight = totalHeight;
                    section.BodyElem.preferredHeight = totalHeight;
                    if (p.DebugPaintRowSections)
                    {
                        ClearEffectDebugStrips(section.BodyText.transform);
                        AddEffectDebugStrips(section.BodyText.transform, newLines, p);
                    }
                }
            }
        }

        var bodyFont = p.ResolveFont(p.BodyFont, _font);
        if (moveGridSlot != null && moveShapes != null && moveShapes.Count > 0)
        {
            var moveMini = CardShapeMiniGrid.Create(moveGridSlot, moveShapes, bodyFont, 0f, cellSize);
            if (moveAbility != null)
            {
                var brackets = BuildMiniGridBrackets((RectTransform)moveMini.transform, scale, p);
                _miniGridTargets.Add(((RectTransform)moveMini.transform, moveAbility.Id, brackets));
            }
            if (moveGridSlotElem != null)
            {
                moveGridSlotElem.minWidth = moveMini.TotalWidth;
                moveGridSlotElem.preferredWidth = moveMini.TotalWidth;
                moveGridSlotElem.minHeight = moveMini.TotalHeight;
                moveGridSlotElem.preferredHeight = moveMini.TotalHeight;
            }
        }

        for (var i = 0; i < sections.Count; i++)
        {
            var section = sections[i];
            if (section.GridSlot != null && section.Tooltip.Shapes.Count > 0)
            {
                var mini = CardShapeMiniGrid.Create(section.GridSlot, section.Tooltip.Shapes, bodyFont, 0f, cellSize);
                if (!string.IsNullOrEmpty(section.AbilityId))
                {
                    var brackets = BuildMiniGridBrackets((RectTransform)mini.transform, scale, p);
                    _miniGridTargets.Add(((RectTransform)mini.transform, section.AbilityId, brackets));
                }
                var topPad = ComputeGridTopPad(section.HasTabRow, section.LineCount, mini.TotalHeight, p);
                var bottomPad = ComputeGridBottomPad(topPad, p);
                var gridSlotLayout = section.GridSlot.GetComponent<VerticalLayoutGroup>();
                if (gridSlotLayout != null)
                {
                    gridSlotLayout.padding = new RectOffset(0, 0, topPad, bottomPad);
                }
                if (section.GridSlotElem != null)
                {
                    section.GridSlotElem.minWidth = mini.TotalWidth;
                    section.GridSlotElem.preferredWidth = mini.TotalWidth;
                    section.GridSlotElem.minHeight = topPad + mini.TotalHeight + bottomPad;
                    section.GridSlotElem.preferredHeight = topPad + mini.TotalHeight + bottomPad;
                }
            }
        }

        if (_bodyImage != null)
        {
            _bodyImage.color = p.CardBodyFill;
        }
        ApplyAbilityAccents();
        ApplyActiveMiniGrid();
    }

    private static GameObject BuildMiniGridBrackets(RectTransform miniGridRect, float scale, CardPalette p)
    {
        var outset = p.MiniGridBracketOutset > 0f
            ? UIPixelSnap.Snap(p.MiniGridBracketOutset, scale, 1f)
            : 0f;
        var thickness = UIPixelSnap.Snap(p.MiniGridBracketThickness, scale, 1f);
        var armLength = UIPixelSnap.Snap(p.MiniGridBracketLength, scale, 1f);
        var color = p.MiniGridBracketColor;

        var rootObj = new GameObject(
            "MiniGridBrackets",
            typeof(RectTransform),
            typeof(LayoutElement));
        var rootRect = (RectTransform)rootObj.transform;
        rootRect.SetParent(miniGridRect, false);
        rootRect.anchorMin = Vector2.zero;
        rootRect.anchorMax = Vector2.one;
        rootRect.offsetMin = new Vector2(-outset, -outset);
        rootRect.offsetMax = new Vector2(outset, outset);
        rootObj.GetComponent<LayoutElement>().ignoreLayout = true;

        AddCornerBracket(rootRect, new Vector2(0f, 0f), thickness, armLength, color);
        AddCornerBracket(rootRect, new Vector2(1f, 0f), thickness, armLength, color);
        AddCornerBracket(rootRect, new Vector2(0f, 1f), thickness, armLength, color);
        AddCornerBracket(rootRect, new Vector2(1f, 1f), thickness, armLength, color);

        rootObj.SetActive(false);
        return rootObj;
    }

    private static void AddCornerBracket(RectTransform parent, Vector2 corner, float thickness, float armLength, Color32 color)
    {
        AddBracketArm(parent, corner, new Vector2(armLength, thickness), color);
        AddBracketArm(parent, corner, new Vector2(thickness, armLength), color);
    }

    private static void AddBracketArm(RectTransform parent, Vector2 corner, Vector2 size, Color32 color)
    {
        var armObj = new GameObject(
            "BracketArm",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image));
        var armRect = (RectTransform)armObj.transform;
        armRect.SetParent(parent, false);
        armRect.anchorMin = corner;
        armRect.anchorMax = corner;
        armRect.pivot = corner;
        armRect.anchoredPosition = Vector2.zero;
        armRect.sizeDelta = size;
        var img = armObj.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
    }

    private static float ComputeIdRowHeight(float cellSize, float scale, CardPalette p)
    {
        var moveGridHeight = CardShapeMiniGrid.MeasureGridHeight(3, cellSize, scale, p);
        return moveGridHeight + p.BorderPadding * 2f;
    }

    private static float FitCellSizeToCardBody(
        List<PreparedAbilitySection> sections,
        bool hasIdRow,
        float idRowHeight,
        List<GlyphShape> moveShapes,
        float maxCellSize,
        float availableHeight,
        float scale,
        CardPalette p)
    {
        var step = scale > 0.0001f ? 1f / scale : 1f;
        var bestCell = maxCellSize;
        var bestHeight = MeasureAbilitiesHeight(sections, hasIdRow, idRowHeight, moveShapes, bestCell, scale, p);
        if (bestHeight <= availableHeight) return bestCell;

        for (var candidate = bestCell - step; candidate >= step - 0.0001f; candidate -= step)
        {
            var snapped = UIPixelSnap.SnapFloor(candidate, scale, 1f);
            var candidateHeight = MeasureAbilitiesHeight(sections, hasIdRow, idRowHeight, moveShapes, snapped, scale, p);
            if (candidateHeight < bestHeight - 0.01f)
            {
                bestCell = snapped;
                bestHeight = candidateHeight;
                if (bestHeight <= availableHeight) return bestCell;
            }
            else
            {
                break;
            }
        }
        return bestCell;
    }

    private static int ComputeGridTopPad(bool hasTabRow, int lineCount, float gridHeight, CardPalette p)
    {
        if (p.MiniGridAlignTop) return p.BorderPadding;
        var tabHeight = hasTabRow ? p.TabRowHeight : 0f;
        var bodyHeight = lineCount * p.BodyRowHeight;
        var centeredTopGap = tabHeight + (bodyHeight - gridHeight) * 0.5f;
        var minTopGap = hasTabRow ? p.BorderPadding : 0f;
        return Mathf.RoundToInt(Mathf.Max(minTopGap, centeredTopGap));
    }

    private static int ComputeGridBottomPad(int topPad, CardPalette p)
    {
        return Mathf.Max(0, topPad - p.SectionBottomPadding);
    }

    private static float MeasureAbilitiesHeight(
        List<PreparedAbilitySection> sections,
        bool hasIdRow,
        float idRowHeight,
        List<GlyphShape> moveShapes,
        float cellSize,
        float scale,
        CardPalette p)
    {
        var total = hasIdRow ? idRowHeight : 0f;
        for (var i = 0; i < sections.Count; i++)
        {
            var section = sections[i];
            var dividerHeight = section.HasTabRow ? UIPixelSnap.Snap(p.SectionDividerThickness, scale, 1f) : 0f;
            var leftHeight = (section.HasTabRow ? p.TabRowHeight : 0f) + section.LineCount * p.BodyRowHeight;
            var rawGridHeight = section.Tooltip.Shapes.Count > 0
                ? CardShapeMiniGrid.MeasureTotalHeight(section.Tooltip.Shapes, cellSize, scale, p)
                : 0f;
            var gridHeight = 0f;
            if (rawGridHeight > 0f)
            {
                var topPad = ComputeGridTopPad(section.HasTabRow, section.LineCount, rawGridHeight, p);
                var bottomPad = ComputeGridBottomPad(topPad, p);
                gridHeight = topPad + rawGridHeight + bottomPad;
            }
            total += dividerHeight + Mathf.Max(leftHeight, gridHeight) + p.SectionBottomPadding;
        }
        return total;
    }

    private bool BuildEntityHeaderSection(
        Transform parent,
        EntityConfig config,
        Ability moveAbility,
        GridState state,
        float idRowHeight,
        out List<GlyphShape> moveShapes,
        out Transform moveGridSlot,
        out LayoutElement moveGridSlotElem)
    {
        moveShapes = null;
        moveGridSlot = null;
        moveGridSlotElem = null;

        if (!config.IsSpell && moveAbility == null) return false;

        var p = Palette;
        var bandObj = new GameObject(
            "IdRow",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(HorizontalLayoutGroup),
            typeof(LayoutElement));
        bandObj.transform.SetParent(parent, false);
        var bandBg = bandObj.GetComponent<Image>();
        bandBg.color = p.CardBodyFill;
        bandBg.raycastTarget = false;
        var bandElem = bandObj.GetComponent<LayoutElement>();
        bandElem.minHeight = idRowHeight;
        bandElem.preferredHeight = idRowHeight;
        bandElem.flexibleHeight = 0f;

        var bandLayout = bandObj.GetComponent<HorizontalLayoutGroup>();
        bandLayout.padding = new RectOffset(p.BorderPadding, p.BorderPadding, 0, 0);
        bandLayout.spacing = p.ColumnSpacing;
        bandLayout.childAlignment = TextAnchor.MiddleLeft;
        bandLayout.childControlWidth = true;
        bandLayout.childControlHeight = true;
        bandLayout.childForceExpandWidth = false;
        bandLayout.childForceExpandHeight = false;

        var lineObj = new GameObject(
            "IdLine",
            typeof(RectTransform),
            typeof(HorizontalLayoutGroup),
            typeof(LayoutElement));
        lineObj.transform.SetParent(bandObj.transform, false);
        if (p.DebugPaintRowSections)
        {
            AddDebugBackground(lineObj, p.DebugIdRowColor);
        }

        var lineElem = lineObj.GetComponent<LayoutElement>();
        lineElem.minWidth = 0f;
        lineElem.preferredWidth = 0f;
        lineElem.minHeight = idRowHeight;
        lineElem.preferredHeight = idRowHeight;
        lineElem.flexibleWidth = 1f;
        lineElem.flexibleHeight = 0f;

        var lineLayout = lineObj.GetComponent<HorizontalLayoutGroup>();
        lineLayout.padding = new RectOffset(0, 0, 0, 0);
        lineLayout.spacing = p.InlineSpacing;
        lineLayout.childAlignment = TextAnchor.MiddleLeft;
        lineLayout.childControlWidth = true;
        lineLayout.childControlHeight = true;
        lineLayout.childForceExpandWidth = false;
        lineLayout.childForceExpandHeight = false;

        if (config.IsSpell)
        {
            CreateSharpTag(lineObj.transform, "SPELL", p.SpellTagFill, p.SpellTagText);
            return true;
        }

        var tooltip = TooltipText.ForAbility(moveAbility, state, null);
        RegisterLinks(tooltip.Links);
        _links["tr:move"] = tooltip;

        var dirMask = TargetingShape.DirectionMask(moveAbility.Targeting);
        var traversals = moveAbility.Targeting?.SelectableArea?.Traversals;
        var rangeText = "";
        if (traversals is { Count: > 0 })
        {
            var maxDist = traversals[0].MaxDistance;
            rangeText = maxDist == GridTraversal.Unlimited ? "" : maxDist.ToString();
        }

        List<CardBadgeParam> moveParams = null;
        if (tooltip.Tags != null)
        {
            var moveParamColor = ColorUtility.ToHtmlStringRGB(p.TabText);
            for (var i = 0; i < tooltip.Tags.Count; i++)
            {
                var tag = tooltip.Tags[i];
                if (tag.Kind == TooltipTagKind.Keyword || tag.Kind == TooltipTagKind.Cooldown || tag.Kind == TooltipTagKind.Move) continue;
                moveParams ??= new List<CardBadgeParam>();
                moveParams.Add(new CardBadgeParam(
                    FormatTagLabel(tag),
                    moveParamColor,
                    tag.LinkId));
            }
        }

        var shoeRect = CreateStatBadge(
            lineObj.transform,
            TermIconSprites.ShoeSprite,
            p.TabText,
            rangeText,
            p.StatBadgeText,
            p.StatBadgeFill,
            parameters: moveParams);
        _badgeLinks.Add((shoeRect, "tr:move"));

        var moveShape = BuildMoveDirectionShape(dirMask);
        if (moveShape != null)
        {
            moveShapes = new List<GlyphShape>
            {
                moveShape
            };
            var moveSlotObj = new GameObject(
                "MoveMiniGridSlot",
                typeof(RectTransform),
                typeof(VerticalLayoutGroup),
                typeof(LayoutElement));
            moveSlotObj.transform.SetParent(bandObj.transform, false);
            var moveSlotLayout = moveSlotObj.GetComponent<VerticalLayoutGroup>();
            moveSlotLayout.padding = new RectOffset(0, 0, 0, 0);
            moveSlotLayout.spacing = 0f;
            moveSlotLayout.childAlignment = TextAnchor.MiddleCenter;
            moveSlotLayout.childControlWidth = true;
            moveSlotLayout.childControlHeight = true;
            moveSlotLayout.childForceExpandWidth = false;
            moveSlotLayout.childForceExpandHeight = false;
            moveGridSlotElem = moveSlotObj.GetComponent<LayoutElement>();
            moveGridSlotElem.minWidth = 0f;
            moveGridSlotElem.preferredWidth = 0f;
            moveGridSlotElem.minHeight = 0f;
            moveGridSlotElem.preferredHeight = 0f;
            moveGridSlotElem.flexibleWidth = 0f;
            moveGridSlotElem.flexibleHeight = 0f;
            moveGridSlot = moveSlotObj.transform;
        }

        return true;
    }

    private static GlyphShape BuildMoveDirectionShape(int dirMask)
    {
        var mask = dirMask & 0xFF;
        if (mask == 0) return null;
        var dirs = new (int X, int Y)[]
        {
            (0, 1),
            (1, 1),
            (1, 0),
            (1, -1),
            (0, -1),
            (-1, -1),
            (-1, 0),
            (-1, 1)
        };
        var cells = new List<ShapeCellEntry>();
        for (var i = 0; i < dirs.Length; i++)
        {
            if ((mask & (1 << i)) == 0) continue;
            cells.Add(new ShapeCellEntry(dirs[i].X, dirs[i].Y, ShapeCellKind.Move));
        }
        var panel = new AbilityShapePanel("Move", true, false, cells);
        return GlyphShape.FromPanel(panel);
    }

    private void RegisterLinks(Dictionary<string, TooltipContent> source)
    {
        if (source == null) return;
        foreach (var pair in source)
        {
            _links[pair.Key] = pair.Value;
        }
    }

    private void BuildAbilitySection(Transform parent, PreparedAbilitySection section, float contentWidth, float miniGridWidth, float scale, CardPalette p)
    {
        var tooltip = section.Tooltip;

        var sectionObj = new GameObject(
            "AbilityBand",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(VerticalLayoutGroup),
            typeof(LayoutElement));
        sectionObj.transform.SetParent(parent, false);
        var sectionBg = sectionObj.GetComponent<Image>();
        sectionBg.color = p.CardBodyFill;
        sectionBg.raycastTarget = false;

        var sectionElem = sectionObj.GetComponent<LayoutElement>();
        sectionElem.flexibleHeight = 0f;

        var sectionLayout = sectionObj.GetComponent<VerticalLayoutGroup>();
        sectionLayout.padding = new RectOffset(0, 0, 0, 0);
        sectionLayout.spacing = 0f;
        sectionLayout.childAlignment = TextAnchor.UpperLeft;
        sectionLayout.childControlWidth = true;
        sectionLayout.childControlHeight = true;
        sectionLayout.childForceExpandWidth = true;
        sectionLayout.childForceExpandHeight = false;

        if (!string.IsNullOrEmpty(section.AbilityId))
        {
            _abilitySections.Add((
                (RectTransform)sectionObj.transform,
                section.AbilityId,
                sectionBg));
        }

        if (section.HasTabRow)
        {
            var dividerHeight = UIPixelSnap.Snap(p.SectionDividerThickness, scale, 1f);
            var dividerObj = new GameObject(
                "SectionDivider",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image),
                typeof(LayoutElement));
            dividerObj.transform.SetParent(sectionObj.transform, false);
            var dividerImg = dividerObj.GetComponent<Image>();
            dividerImg.color = p.TabFill;
            dividerImg.raycastTarget = false;
            var dividerElem = dividerObj.GetComponent<LayoutElement>();
            dividerElem.minHeight = dividerHeight;
            dividerElem.preferredHeight = dividerHeight;
            dividerElem.flexibleWidth = 1f;
            dividerElem.flexibleHeight = 0f;
        }

        var contentObj = new GameObject(
            "SectionContent",
            typeof(RectTransform),
            typeof(HorizontalLayoutGroup),
            typeof(LayoutElement));
        contentObj.transform.SetParent(sectionObj.transform, false);
        var contentElem = contentObj.GetComponent<LayoutElement>();
        contentElem.flexibleHeight = 0f;

        var contentLayout = contentObj.GetComponent<HorizontalLayoutGroup>();
        contentLayout.padding = new RectOffset(p.BorderPadding, p.BorderPadding, 0, p.SectionBottomPadding);
        contentLayout.spacing = p.ColumnSpacing;
        contentLayout.childAlignment = TextAnchor.UpperLeft;
        contentLayout.childControlWidth = true;
        contentLayout.childControlHeight = true;
        contentLayout.childForceExpandWidth = false;
        contentLayout.childForceExpandHeight = true;

        var leftObj = new GameObject("Left", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
        leftObj.transform.SetParent(contentObj.transform, false);
        var leftLayout = leftObj.GetComponent<VerticalLayoutGroup>();
        leftLayout.padding = new RectOffset(0, 0, 0, 0);
        leftLayout.spacing = 0f;
        leftLayout.childAlignment = TextAnchor.UpperLeft;
        leftLayout.childControlWidth = true;
        leftLayout.childControlHeight = true;
        leftLayout.childForceExpandWidth = true;
        leftLayout.childForceExpandHeight = false;

        var leftElem = leftObj.GetComponent<LayoutElement>();
        leftElem.minWidth = 0f;
        leftElem.preferredWidth = 0f;
        leftElem.flexibleWidth = 1f;
        leftElem.flexibleHeight = 0f;

        BuildTriggerMetaLine(leftObj.transform, tooltip.Tags);

        if (tooltip.Shapes.Count > 0)
        {
            var gridSlotObj = new GameObject(
                "MiniGridSlot",
                typeof(RectTransform),
                typeof(VerticalLayoutGroup),
                typeof(LayoutElement));
            gridSlotObj.transform.SetParent(contentObj.transform, false);
            var gridSlotLayout = gridSlotObj.GetComponent<VerticalLayoutGroup>();
            gridSlotLayout.padding = new RectOffset(0, 0, 0, 0);
            gridSlotLayout.spacing = 0f;
            gridSlotLayout.childAlignment = TextAnchor.UpperCenter;
            gridSlotLayout.childControlWidth = true;
            gridSlotLayout.childControlHeight = true;
            gridSlotLayout.childForceExpandWidth = false;
            gridSlotLayout.childForceExpandHeight = false;
            var gridSlotElem = gridSlotObj.GetComponent<LayoutElement>();
            gridSlotElem.flexibleWidth = 0f;
            gridSlotElem.flexibleHeight = 0f;
            gridSlotElem.minWidth = 0f;
            gridSlotElem.preferredWidth = 0f;
            gridSlotElem.minHeight = 0f;
            gridSlotElem.preferredHeight = 0f;
            section.GridSlot = gridSlotObj.transform;
            section.GridSlotElem = gridSlotElem;
        }

        var availableLeftWidth = miniGridWidth > 0f
            ? Mathf.Max(1f, contentWidth - miniGridWidth - p.ColumnSpacing)
            : contentWidth;

        var bodyRowHeight = p.BodyRowHeight;

        if (section.HasBadges && !string.IsNullOrEmpty(section.Body))
        {
            var bodyObj = new GameObject(
                "BodyRows",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(TextMeshProUGUI),
                typeof(LayoutElement));
            bodyObj.transform.SetParent(leftObj.transform, false);
            var bodyElem = bodyObj.GetComponent<LayoutElement>();
            var bodyText = bodyObj.GetComponent<TextMeshProUGUI>();

            var badgeX = 0f;
            for (var i = 0; i < tooltip.CardBadges.Count; i++)
            {
                var badge = tooltip.CardBadges[i];
                var badgeRect = CreateCardBadge(bodyObj.transform, badge, p);
                var badgeElem = badgeRect.GetComponent<LayoutElement>();
                var badgeWidth = badgeElem.preferredWidth;
                var badgeHeight = badgeElem.preferredHeight;

                badgeRect.anchorMin = new Vector2(0f, 1f);
                badgeRect.anchorMax = new Vector2(0f, 1f);
                badgeRect.pivot = new Vector2(0f, 0.5f);
                badgeRect.sizeDelta = new Vector2(badgeWidth, badgeHeight);
                badgeRect.anchoredPosition = new Vector2(badgeX, -bodyRowHeight * 0.5f);
                if (!string.IsNullOrEmpty(badge.LinkId))
                {
                    _badgeLinks.Add((badgeRect, badge.LinkId));
                }

                badgeX += badgeWidth + p.InlineSpacing;
            }

            var indentPx = Mathf.CeilToInt(badgeX);
            ConfigureBodyText(bodyText, $"<space={indentPx}px>{section.Body}", bodyRowHeight, bodyRowHeight);
            var lineCount = MeasureLineCount(bodyText, availableLeftWidth, bodyRowHeight);
            section.LineCount = lineCount;
            section.BodyText = bodyText;
            section.BodyElem = bodyElem;

            var totalHeight = lineCount * bodyRowHeight;
            bodyElem.minWidth = 0f;
            bodyElem.preferredWidth = 0f;
            bodyElem.flexibleWidth = 1f;
            bodyElem.minHeight = totalHeight;
            bodyElem.preferredHeight = totalHeight;
            bodyElem.flexibleHeight = 0f;
            if (p.DebugPaintRowSections)
            {
                AddEffectDebugStrips(bodyObj.transform, lineCount, p);
            }
        }
        else if (section.HasBadges)
        {
            var rowCount = 0;
            Transform currentRow = null;
            var currentRowWidth = 0f;
            for (var i = 0; i < tooltip.CardBadges.Count; i++)
            {
                if (currentRow == null)
                {
                    currentRow = CreateBadgeBodyRow(leftObj.transform, rowCount, p);
                    rowCount++;
                    currentRowWidth = 0f;
                }
                var badge = tooltip.CardBadges[i];
                var badgeRect = CreateCardBadge(currentRow, badge, p);
                var badgeWidth = badgeRect.GetComponent<LayoutElement>().preferredWidth;
                if (currentRowWidth > 0f && currentRowWidth + p.InlineSpacing + badgeWidth > availableLeftWidth)
                {
                    currentRow = CreateBadgeBodyRow(leftObj.transform, rowCount, p);
                    rowCount++;
                    badgeRect.SetParent(currentRow, false);
                    currentRowWidth = badgeWidth;
                }
                else
                {
                    currentRowWidth = currentRowWidth > 0f ? currentRowWidth + p.InlineSpacing + badgeWidth : badgeWidth;
                }
                if (!string.IsNullOrEmpty(badge.LinkId))
                {
                    _badgeLinks.Add((badgeRect, badge.LinkId));
                }
            }
            section.LineCount = Mathf.Max(1, rowCount);
        }
        else if (!string.IsNullOrEmpty(section.Body))
        {
            var bodyObj = new GameObject(
                "BodyRows",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(TextMeshProUGUI),
                typeof(LayoutElement));
            bodyObj.transform.SetParent(leftObj.transform, false);
            var bodyElem = bodyObj.GetComponent<LayoutElement>();
            var bodyText = bodyObj.GetComponent<TextMeshProUGUI>();
            ConfigureBodyText(bodyText, section.Body, bodyRowHeight, bodyRowHeight);

            var lineCount = MeasureLineCount(bodyText, availableLeftWidth, bodyRowHeight);
            section.LineCount = lineCount;
            section.BodyText = bodyText;
            section.BodyElem = bodyElem;
            var totalHeight = lineCount * bodyRowHeight;
            bodyElem.minWidth = 0f;
            bodyElem.preferredWidth = 0f;
            bodyElem.flexibleWidth = 1f;
            bodyElem.minHeight = totalHeight;
            bodyElem.preferredHeight = totalHeight;
            bodyElem.flexibleHeight = 0f;
            if (p.DebugPaintRowSections)
            {
                AddEffectDebugStrips(bodyObj.transform, lineCount, p);
            }
        }
    }

    private static Transform CreateBadgeBodyRow(Transform parent, int rowIndex, CardPalette p)
    {
        var rowObj = new GameObject("BodyRow", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
        rowObj.transform.SetParent(parent, false);
        if (p.DebugPaintRowSections)
        {
            AddDebugBackground(rowObj, rowIndex % 2 == 0 ? p.DebugBodyRowEvenColor : p.DebugBodyRowOddColor);
        }
        var rowElem = rowObj.GetComponent<LayoutElement>();
        rowElem.minWidth = 0f;
        rowElem.preferredWidth = 0f;
        rowElem.flexibleWidth = 1f;
        rowElem.minHeight = p.BodyRowHeight;
        rowElem.preferredHeight = p.BodyRowHeight;
        rowElem.flexibleHeight = 0f;
        var rowLayout = rowObj.GetComponent<HorizontalLayoutGroup>();
        rowLayout.padding = new RectOffset(0, 0, 0, 0);
        rowLayout.spacing = p.InlineSpacing;
        rowLayout.childAlignment = TextAnchor.MiddleLeft;
        rowLayout.childControlWidth = true;
        rowLayout.childControlHeight = true;
        rowLayout.childForceExpandWidth = false;
        rowLayout.childForceExpandHeight = false;
        return rowObj.transform;
    }

    private static bool HasTabRowTags(List<TooltipTag> tags)
    {
        if (tags == null) return false;
        for (var i = 0; i < tags.Count; i++)
        {
            var tag = tags[i];
            if (tag.Kind == TooltipTagKind.Keyword
                || tag.Kind == TooltipTagKind.Cooldown
                || tag.Kind == TooltipTagKind.Move
                || tag.Kind == TooltipTagKind.Targeting)
            {
                continue;
            }
            return true;
        }
        return false;
    }

    private static void AddDebugBackground(GameObject target, Color32 color)
    {
        if (target.GetComponent<CanvasRenderer>() == null) target.AddComponent<CanvasRenderer>();
        var img = target.GetComponent<Image>();
        if (img == null) img = target.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
    }

    private static void ClearEffectDebugStrips(Transform parent)
    {
        for (var i = parent.childCount - 1; i >= 0; i--)
        {
            var child = parent.GetChild(i);
            if (child.name == "DebugBodyRow") Destroy(child.gameObject);
        }
    }

    private static void AddEffectDebugStrips(Transform parent, int lineCount, CardPalette p)
    {
        var yOffset = 0f;
        for (var i = 0; i < lineCount; i++)
        {
            var lineHeight = p.BodyRowHeight;
            var color = i % 2 == 0 ? p.DebugBodyRowEvenColor : p.DebugBodyRowOddColor;

            var stripObj = new GameObject(
                "DebugBodyRow",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image),
                typeof(LayoutElement));
            var stripRect = (RectTransform)stripObj.transform;
            stripRect.SetParent(parent, false);
            stripRect.anchorMin = new Vector2(0f, 1f);
            stripRect.anchorMax = new Vector2(1f, 1f);
            stripRect.pivot = new Vector2(0.5f, 1f);
            stripRect.anchoredPosition = new Vector2(0f, -yOffset);
            stripRect.sizeDelta = new Vector2(0f, lineHeight);
            stripRect.SetAsFirstSibling();

            var elem = stripObj.GetComponent<LayoutElement>();
            elem.ignoreLayout = true;

            var img = stripObj.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;

            yOffset += lineHeight;
        }
    }

    private static int MeasureLineCount(TextMeshProUGUI text, float availableWidth, float subLineHeight)
    {
        var rect = text.rectTransform;
        rect.sizeDelta = new Vector2(availableWidth, subLineHeight * 8f);
        text.ForceMeshUpdate(true, true);
        var count = text.textInfo != null ? text.textInfo.lineCount : 1;
        return Mathf.Max(1, count);
    }

    private static TMP_FontAsset ResolveBodyFont(TMP_FontAsset baseFont)
    {
        if (baseFont == null) return null;
        if (HintedBodyFontCache.TryGetValue(baseFont, out var cached) && cached != null) return cached;
        var sourceFont = baseFont.sourceFontFile;
        if (sourceFont == null) return baseFont;
        var hinted = TMP_FontAsset.CreateFontAsset(
            sourceFont,
            48,
            5,
            GlyphRenderMode.SDFAA_HINTED,
            512,
            512,
            AtlasPopulationMode.Dynamic,
            true);
        if (hinted == null) return baseFont;
        hinted.hideFlags = HideFlags.DontSave;
        if (hinted.material != null)
        {
            hinted.material.hideFlags = HideFlags.DontSave;
            hinted.material.SetFloat(ShaderUtilities.ID_WeightNormal, baseFont.normalStyle);
            hinted.material.SetFloat(ShaderUtilities.ID_WeightBold, baseFont.boldStyle);
        }
        if (hinted.atlasTextures != null && hinted.atlasTextures.Length > 0 && hinted.atlasTextures[0] != null)
        {
            hinted.atlasTextures[0].hideFlags = HideFlags.DontSave;
        }
        hinted.normalStyle = baseFont.normalStyle;
        hinted.normalSpacingOffset = baseFont.normalSpacingOffset;
        hinted.boldStyle = baseFont.boldStyle;
        hinted.boldSpacing = baseFont.boldSpacing;
        hinted.italicStyle = baseFont.italicStyle;
        if (baseFont.fallbackFontAssetTable != null && baseFont.fallbackFontAssetTable.Count > 0)
        {
            hinted.fallbackFontAssetTable = new List<TMP_FontAsset>(baseFont.fallbackFontAssetTable);
        }
        if (baseFont.fontWeightTable != null && hinted.fontWeightTable != null)
        {
            var count = Mathf.Min(baseFont.fontWeightTable.Length, hinted.fontWeightTable.Length);
            for (var i = 0; i < count; i++)
            {
                hinted.fontWeightTable[i] = baseFont.fontWeightTable[i];
            }
        }
        HintedBodyFontCache[baseFont] = hinted;
        return hinted;
    }

    private void ConfigureBodyText(TextMeshProUGUI bodyText, string body, float firstLineHeight, float subLineHeight)
    {
        var p = Palette;
        var baseFont = p.ResolveFont(p.BodyFont, _font);
        var bodyFont = ResolveBodyFont(baseFont);
        if (bodyFont != null) bodyText.font = bodyFont;
        bodyText.spriteAsset = TermIconSprites.Asset;
        bodyText.text = body;
        bodyText.fontSize = p.BodyFontSize;
        bodyText.color = p.BodyTextColor;
        bodyText.alignment = TextAlignmentOptions.TopLeft;
        bodyText.textWrappingMode = TextWrappingModes.Normal;
        bodyText.raycastTarget = false;

        var lineSpacing = 0f;
        var topMargin = 0f;
        if (bodyFont != null && bodyFont.faceInfo.pointSize > 0f && p.BodyFontSize > 0f)
        {
            var face = bodyFont.faceInfo;
            var faceScale = face.scale > 0f ? face.scale : 1f;
            var fontScale = p.BodyFontSize / face.pointSize * faceScale;
            var emScale = p.BodyFontSize * 0.01f;
            var nativeLineHeight = face.lineHeight * fontScale;
            lineSpacing = (subLineHeight - nativeLineHeight) / emScale;

            var capLine = face.capLine;
            if (capLine <= 0f && baseFont != null && baseFont.faceInfo.pointSize > 0)
            {
                capLine = baseFont.faceInfo.capLine * ((float)face.pointSize / baseFont.faceInfo.pointSize);
            }
            var capCenterFromAscent = (face.ascentLine - capLine * 0.5f) * fontScale;
            topMargin = firstLineHeight * 0.5f - capCenterFromAscent;
        }

        bodyText.lineSpacing = lineSpacing;
        bodyText.margin = new Vector4(0f, topMargin, 0f, 0f);
        _bodyTexts.Add(bodyText);
    }

    private RectTransform CreateCardBadge(Transform parent, CardStatBadge badge, CardPalette p)
    {
        if (badge.Kind == CardStatBadgeKind.Damage)
        {
            return CreateStatBadge(
                parent,
                TermIconSprites.SwordSprite,
                p.DamageIconColor,
                badge.Value,
                p.StatBadgeText,
                p.StatBadgeFill);
        }

        var labelColor = ParseHexOrDefault(badge.ColorHex, p.KeywordBadgeLabelColor);
        return CreateLabeledStatBadge(
            parent,
            badge.Label,
            labelColor,
            badge.Value,
            p.StatBadgeText,
            p.StatBadgeFill,
            badge.Params);
    }

    private static Color32 ParseHexOrDefault(string colorHex, Color32 fallback)
    {
        if (!string.IsNullOrEmpty(colorHex) && ColorUtility.TryParseHtmlString($"#{colorHex}", out var parsed))
        {
            return parsed;
        }
        return fallback;
    }

    private RectTransform CreateLabeledStatBadge(
        Transform parent,
        string label,
        Color32 labelColor,
        string value,
        Color32 textColor,
        Color32 fillColor,
        IReadOnlyList<CardBadgeParam> parameters = null)
    {
        var p = Palette;
        var badgeHeight = p.RoundedPillHeight;
        var padH = p.RoundedPillPadHorizontal;
        var innerSpacing = p.PillInnerSpacing;
        var outerRadius = p.RoundedPillCornerRadius;
        var hasParams = parameters is { Count: > 0 };

        GameObject outerObj;
        if (hasParams)
        {
            outerObj = new GameObject(
                "StatBadge",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image),
                typeof(Mask),
                typeof(HorizontalLayoutGroup),
                typeof(LayoutElement));
            var outerImg = outerObj.GetComponent<Image>();
            outerImg.sprite = GetRoundedSprite(outerRadius);
            outerImg.type = Image.Type.Sliced;
            outerImg.color = fillColor;
            outerImg.raycastTarget = false;
            var outerMask = outerObj.GetComponent<Mask>();
            outerMask.showMaskGraphic = true;
        }
        else
        {
            outerObj = new GameObject(
                "StatBadge",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(UISdfGraphic),
                typeof(HorizontalLayoutGroup),
                typeof(LayoutElement));
            var badgeGraphic = outerObj.GetComponent<UISdfGraphic>();
            badgeGraphic.Configure(fillColor, Color.clear, 0f, outerRadius);
            badgeGraphic.raycastTarget = false;
        }

        outerObj.transform.SetParent(parent, false);
        var outerElem = outerObj.GetComponent<LayoutElement>();
        outerElem.minHeight = badgeHeight;
        outerElem.preferredHeight = badgeHeight;
        outerElem.flexibleWidth = 0f;
        outerElem.flexibleHeight = 0f;

        var outerLayout = outerObj.GetComponent<HorizontalLayoutGroup>();
        outerLayout.padding = hasParams
            ? new RectOffset(0, 0, 0, 0)
            : new RectOffset(padH, padH, 0, 0);
        outerLayout.spacing = hasParams ? 0f : innerSpacing;
        outerLayout.childAlignment = TextAnchor.MiddleCenter;
        outerLayout.childControlWidth = true;
        outerLayout.childControlHeight = true;
        outerLayout.childForceExpandWidth = false;
        outerLayout.childForceExpandHeight = hasParams;

        Transform headParent = outerObj.transform;
        if (hasParams)
        {
            var headWrap = new GameObject(
                "HeadWrap",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image),
                typeof(HorizontalLayoutGroup),
                typeof(LayoutElement));
            headWrap.transform.SetParent(outerObj.transform, false);
            var headBg = headWrap.GetComponent<Image>();
            headBg.color = Color32.Lerp(fillColor, labelColor, 0.18f);
            headBg.raycastTarget = false;
            var headLayout = headWrap.GetComponent<HorizontalLayoutGroup>();
            headLayout.padding = new RectOffset(padH, padH, 0, 0);
            headLayout.spacing = innerSpacing;
            headLayout.childAlignment = TextAnchor.MiddleCenter;
            headLayout.childControlWidth = true;
            headLayout.childControlHeight = true;
            headLayout.childForceExpandWidth = false;
            headLayout.childForceExpandHeight = false;
            headParent = headWrap.transform;
        }

        var headContentWidth = 0f;
        var hasLabel = !string.IsNullOrEmpty(label);
        var hasValue = !string.IsNullOrEmpty(value);
        var pillFont = p.ResolveFont(p.PillFont, _font);

        if (hasLabel)
        {
            var labelObj = new GameObject(
                "Label",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(TextMeshProUGUI),
                typeof(LayoutElement));
            labelObj.transform.SetParent(headParent, false);
            var labelText = labelObj.GetComponent<TextMeshProUGUI>();
            if (pillFont != null) labelText.font = pillFont;
            labelText.text = label;
            labelText.fontSize = p.PillFontSize;
            labelText.color = labelColor;
            labelText.alignment = TextAlignmentOptions.Center;
            labelText.margin = Vector4.zero;
            labelText.textWrappingMode = TextWrappingModes.NoWrap;
            labelText.raycastTarget = false;
            var labelWidth = Mathf.Ceil(labelText.GetPreferredValues(label).x);
            var labelElem = labelObj.GetComponent<LayoutElement>();
            labelElem.minWidth = labelWidth;
            labelElem.preferredWidth = labelWidth;
            labelElem.minHeight = badgeHeight;
            labelElem.preferredHeight = badgeHeight;
            labelElem.flexibleWidth = 0f;
            labelElem.flexibleHeight = 0f;
            headContentWidth += labelWidth;
        }

        if (hasValue)
        {
            var valObj = new GameObject(
                "Value",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(TextMeshProUGUI),
                typeof(LayoutElement));
            valObj.transform.SetParent(headParent, false);
            var valText = valObj.GetComponent<TextMeshProUGUI>();
            var bodyFont = p.ResolveFont(p.BodyFont, _font);
            if (bodyFont != null) valText.font = bodyFont;
            valText.text = value;
            valText.fontSize = p.StatBadgeFontSize;
            valText.color = textColor;
            valText.alignment = TextAlignmentOptions.Capline;
            valText.margin = Vector4.zero;
            valText.textWrappingMode = TextWrappingModes.NoWrap;
            valText.raycastTarget = false;
            var valWidth = Mathf.Ceil(valText.GetPreferredValues(value).x);
            var valElem = valObj.GetComponent<LayoutElement>();
            valElem.minWidth = valWidth;
            valElem.preferredWidth = valWidth;
            valElem.minHeight = badgeHeight;
            valElem.preferredHeight = badgeHeight;
            valElem.flexibleWidth = 0f;
            valElem.flexibleHeight = 0f;
            headContentWidth += valWidth;
        }

        if (hasLabel && hasValue)
        {
            headContentWidth += innerSpacing;
        }

        var totalWidth = headContentWidth + padH * 2f;
        if (hasParams)
        {
            var headElem = headParent.GetComponent<LayoutElement>();
            headElem.minWidth = totalWidth;
            headElem.preferredWidth = totalWidth;
            headElem.minHeight = badgeHeight;
            headElem.preferredHeight = badgeHeight;
            totalWidth += AppendDividerParams(outerObj.transform, parameters, pillFont, textColor, badgeHeight, padH, p, leadingDivider: false);
        }

        outerElem.minWidth = totalWidth;
        outerElem.preferredWidth = totalWidth;

        return (RectTransform)outerObj.transform;
    }

    private float AppendDividerParams(
        Transform parent,
        IReadOnlyList<CardBadgeParam> parameters,
        TMP_FontAsset pillFont,
        Color32 fallbackColor,
        float badgeHeight,
        int padH,
        CardPalette p,
        bool leadingDivider = true)
    {
        var addedWidth = 0f;
        for (var i = 0; i < parameters.Count; i++)
        {
            var param = parameters[i];
            if (leadingDivider || i > 0)
            {
                var dividerObj = new GameObject(
                    "Divider",
                    typeof(RectTransform),
                    typeof(CanvasRenderer),
                    typeof(Image),
                    typeof(LayoutElement));
                dividerObj.transform.SetParent(parent, false);
                var dividerImg = dividerObj.GetComponent<Image>();
                dividerImg.color = p.StatBadgeDivider;
                dividerImg.raycastTarget = false;
                var dividerWidth = UIPixelSnap.Snap(1f, UIPixelSnap.ScaleOf(this), 1f);
                var dividerElem = dividerObj.GetComponent<LayoutElement>();
                dividerElem.minWidth = dividerWidth;
                dividerElem.preferredWidth = dividerWidth;
                dividerElem.minHeight = badgeHeight;
                dividerElem.preferredHeight = badgeHeight;
                addedWidth += dividerWidth;
            }

            var paramWrap = new GameObject(
                "ParamWrap",
                typeof(RectTransform),
                typeof(HorizontalLayoutGroup),
                typeof(LayoutElement));
            paramWrap.transform.SetParent(parent, false);
            var paramLayout = paramWrap.GetComponent<HorizontalLayoutGroup>();
            paramLayout.padding = new RectOffset(padH, padH, 0, 0);
            paramLayout.spacing = 0f;
            paramLayout.childAlignment = TextAnchor.MiddleCenter;
            paramLayout.childControlWidth = true;
            paramLayout.childControlHeight = true;
            paramLayout.childForceExpandWidth = false;
            paramLayout.childForceExpandHeight = false;

            var paramTextObj = new GameObject(
                "Param",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(TextMeshProUGUI),
                typeof(LayoutElement));
            paramTextObj.transform.SetParent(paramWrap.transform, false);
            var paramText = paramTextObj.GetComponent<TextMeshProUGUI>();
            if (pillFont != null) paramText.font = pillFont;
            paramText.text = param.Text;
            paramText.fontSize = p.PillFontSize;
            paramText.color = ParseHexOrDefault(param.ColorHex, fallbackColor);
            paramText.alignment = TextAlignmentOptions.Center;
            paramText.margin = Vector4.zero;
            paramText.textWrappingMode = TextWrappingModes.NoWrap;
            paramText.raycastTarget = false;
            var paramTextWidth = Mathf.Ceil(paramText.GetPreferredValues(param.Text).x);
            var paramTextElem = paramTextObj.GetComponent<LayoutElement>();
            paramTextElem.minWidth = paramTextWidth;
            paramTextElem.preferredWidth = paramTextWidth;
            paramTextElem.minHeight = badgeHeight;
            paramTextElem.preferredHeight = badgeHeight;

            var segWidth = paramTextWidth + padH * 2f;
            var wrapElem = paramWrap.GetComponent<LayoutElement>();
            wrapElem.minWidth = segWidth;
            wrapElem.preferredWidth = segWidth;
            wrapElem.minHeight = badgeHeight;
            wrapElem.preferredHeight = badgeHeight;
            addedWidth += segWidth;

            if (!string.IsNullOrEmpty(param.LinkId))
            {
                _badgeLinks.Add(((RectTransform)paramWrap.transform, param.LinkId));
            }
        }
        return addedWidth;
    }

    private RectTransform CreateStatBadge(
        Transform parent,
        Sprite icon,
        Color32 iconColor,
        string value,
        Color32 textColor,
        Color32 fillColor,
        float iconRotationDeg = 0f,
        IReadOnlyList<CardBadgeParam> parameters = null)
    {
        var p = Palette;
        var fontSize = p.StatBadgeFontSize;
        var badgeHeight = p.RoundedPillHeight;
        var iconSize = p.RoundedPillIconSize;
        var padH = p.RoundedPillPadHorizontal;
        var innerSpacing = p.PillInnerSpacing;
        var outerRadius = p.RoundedPillCornerRadius;
        var useDividers = parameters is { Count: > 0 };

        var outerObj = new GameObject(
            "StatBadge",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(UISdfGraphic),
            typeof(HorizontalLayoutGroup),
            typeof(LayoutElement));
        outerObj.transform.SetParent(parent, false);
        var outerElem = outerObj.GetComponent<LayoutElement>();
        outerElem.minHeight = badgeHeight;
        outerElem.preferredHeight = badgeHeight;
        outerElem.flexibleWidth = 0f;
        outerElem.flexibleHeight = 0f;

        var badgeGraphic = outerObj.GetComponent<UISdfGraphic>();
        badgeGraphic.Configure(fillColor, Color.clear, 0f, outerRadius);
        badgeGraphic.raycastTarget = false;

        var outerLayout = outerObj.GetComponent<HorizontalLayoutGroup>();
        outerLayout.padding = useDividers
            ? new RectOffset(0, 0, 0, 0)
            : new RectOffset(padH, padH, 0, 0);
        outerLayout.spacing = useDividers ? 0f : innerSpacing;
        outerLayout.childAlignment = TextAnchor.MiddleCenter;
        outerLayout.childControlWidth = true;
        outerLayout.childControlHeight = true;
        outerLayout.childForceExpandWidth = false;
        outerLayout.childForceExpandHeight = useDividers;

        Transform headParent = outerObj.transform;
        if (useDividers)
        {
            var headWrap = new GameObject("HeadWrap", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            headWrap.transform.SetParent(outerObj.transform, false);
            var headLayout = headWrap.GetComponent<HorizontalLayoutGroup>();
            headLayout.padding = new RectOffset(padH, padH, 0, 0);
            headLayout.spacing = innerSpacing;
            headLayout.childAlignment = TextAnchor.MiddleCenter;
            headLayout.childControlWidth = true;
            headLayout.childControlHeight = true;
            headLayout.childForceExpandWidth = false;
            headLayout.childForceExpandHeight = false;
            headParent = headWrap.transform;
        }

        var contentWidth = 0f;
        var hasIcon = icon != null;
        var hasValue = !string.IsNullOrEmpty(value);

        if (hasIcon)
        {
            var iconObj = new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
            iconObj.transform.SetParent(headParent, false);
            var iconImg = iconObj.GetComponent<Image>();
            iconImg.sprite = icon;
            iconImg.preserveAspect = true;
            iconImg.color = iconColor;
            iconImg.raycastTarget = false;
            if (Mathf.Abs(iconRotationDeg) > 0.01f)
            {
                iconObj.transform.localRotation = Quaternion.Euler(0f, 0f, iconRotationDeg);
            }
            var iconElem = iconObj.GetComponent<LayoutElement>();
            iconElem.minWidth = iconSize;
            iconElem.preferredWidth = iconSize;
            iconElem.minHeight = iconSize;
            iconElem.preferredHeight = iconSize;
            iconElem.flexibleWidth = 0f;
            contentWidth += iconSize;
        }

        if (hasValue)
        {
            var valObj = new GameObject("Value", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI), typeof(LayoutElement));
            valObj.transform.SetParent(headParent, false);
            var valText = valObj.GetComponent<TextMeshProUGUI>();
            var bodyFont = p.ResolveFont(p.BodyFont, _font);
            if (bodyFont != null) valText.font = bodyFont;
            valText.text = value;
            valText.fontSize = fontSize;
            valText.color = textColor;
            valText.alignment = TextAlignmentOptions.Capline;
            valText.margin = Vector4.zero;
            valText.textWrappingMode = TextWrappingModes.NoWrap;
            valText.raycastTarget = false;
            var valWidth = Mathf.Ceil(valText.GetPreferredValues(value).x);
            var valElem = valObj.GetComponent<LayoutElement>();
            valElem.minWidth = valWidth;
            valElem.preferredWidth = valWidth;
            valElem.minHeight = badgeHeight;
            valElem.preferredHeight = badgeHeight;
            valElem.flexibleWidth = 0f;
            valElem.flexibleHeight = 0f;
            contentWidth += valWidth;
        }

        if (hasIcon && hasValue)
        {
            contentWidth += innerSpacing;
        }

        var totalWidth = contentWidth + padH * 2f;
        if (useDividers)
        {
            var headElem = headParent.GetComponent<LayoutElement>();
            headElem.minWidth = totalWidth;
            headElem.preferredWidth = totalWidth;
            headElem.minHeight = badgeHeight;
            headElem.preferredHeight = badgeHeight;
            var pillFont = p.ResolveFont(p.PillFont, _font);
            totalWidth += AppendDividerParams(outerObj.transform, parameters, pillFont, textColor, badgeHeight, padH, p);
        }

        outerElem.minWidth = totalWidth;
        outerElem.preferredWidth = totalWidth;

        return (RectTransform)outerObj.transform;
    }

    private bool BuildTriggerMetaLine(Transform parent, List<TooltipTag> tags)
    {
        var triggers = new List<TooltipTag>();
        var delays = new List<TooltipTag>();
        if (tags != null)
        {
            for (var i = 0; i < tags.Count; i++)
            {
                var tag = tags[i];
                if (tag.Kind == TooltipTagKind.Keyword
                    || tag.Kind == TooltipTagKind.Cooldown
                    || tag.Kind == TooltipTagKind.Move
                    || tag.Kind == TooltipTagKind.Targeting)
                {
                    continue;
                }
                if (tag.Kind == TooltipTagKind.Delay)
                {
                    delays.Add(tag);
                }
                else
                {
                    triggers.Add(tag);
                }
            }
        }
        if (triggers.Count == 0 && delays.Count == 0) return false;

        var p = Palette;
        var rowHeight = p.TabRowHeight;

        var stripObj = new GameObject("TabRow", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
        stripObj.transform.SetParent(parent, false);
        if (p.DebugPaintRowSections)
        {
            AddDebugBackground(stripObj, p.DebugTabRowColor);
        }
        var stripElem = stripObj.GetComponent<LayoutElement>();
        stripElem.minHeight = rowHeight;
        stripElem.preferredHeight = rowHeight;
        stripElem.flexibleHeight = 0f;

        var layout = stripObj.GetComponent<HorizontalLayoutGroup>();
        layout.padding = new RectOffset(0, 0, 0, 0);
        layout.spacing = p.InlineSpacing;
        layout.childAlignment = TextAnchor.MiddleLeft;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        for (var i = 0; i < triggers.Count; i++)
        {
            var tag = triggers[i];
            var itemRect = CreateTriggerTab(
                stripObj.transform,
                FormatTagLabel(tag),
                p.TabFill,
                p.TabText,
                fontOverride: p.TriggerFont);
            if (!string.IsNullOrEmpty(tag.LinkId)) _badgeLinks.Add((itemRect, tag.LinkId));
        }

        for (var i = 0; i < delays.Count; i++)
        {
            var tag = delays[i];
            var itemRect = CreateTriggerTab(
                stripObj.transform,
                FormatTagLabel(tag),
                p.TabFill,
                p.TabText,
                icon: ResolveDelaySprite(),
                iconColor: p.DelayIconColor,
                fontOverride: p.TriggerFont);
            if (!string.IsNullOrEmpty(tag.LinkId)) _badgeLinks.Add((itemRect, tag.LinkId));
        }

        return true;
    }

    private RectTransform CreateTriggerTab(
        Transform parent,
        string label,
        Color32 fill,
        Color32 textColor,
        Sprite icon = null,
        Color32? iconColor = null,
        TMP_FontAsset fontOverride = null)
    {
        var p = Palette;
        var tabHeight = p.TriggerTabHeight;
        var tabHeightInt = Mathf.Max(4, Mathf.RoundToInt(tabHeight));
        var rBot = Mathf.Clamp(p.TriggerTabCornerRadius, 0, tabHeightInt - 2);
        var rFlare = Mathf.Clamp(p.TriggerTabFlareRadius, 0, tabHeightInt - rBot);

        var slotObj = new GameObject(
            "TabSlot",
            typeof(RectTransform),
            typeof(VerticalLayoutGroup),
            typeof(LayoutElement));
        slotObj.transform.SetParent(parent, false);
        var slotElem = slotObj.GetComponent<LayoutElement>();
        slotElem.minHeight = p.TabRowHeight;
        slotElem.preferredHeight = p.TabRowHeight;
        slotElem.flexibleHeight = 0f;

        var slotLayout = slotObj.GetComponent<VerticalLayoutGroup>();
        slotLayout.padding = new RectOffset(0, 0, 0, 0);
        slotLayout.spacing = 0f;
        slotLayout.childAlignment = TextAnchor.UpperLeft;
        slotLayout.childControlWidth = true;
        slotLayout.childControlHeight = true;
        slotLayout.childForceExpandWidth = false;
        slotLayout.childForceExpandHeight = false;

        var tabObj = new GameObject(
            "TriggerTab",
            typeof(RectTransform),
            typeof(HorizontalLayoutGroup),
            typeof(LayoutElement));
        tabObj.transform.SetParent(slotObj.transform, false);

        var tabElem = tabObj.GetComponent<LayoutElement>();
        tabElem.minHeight = tabHeight;
        tabElem.preferredHeight = tabHeight;
        tabElem.flexibleHeight = 0f;

        var bgObj = new GameObject(
            "TabBg",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(LayoutElement));
        var bgRect = (RectTransform)bgObj.transform;
        bgRect.SetParent(tabObj.transform, false);
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.offsetMin = new Vector2(-rFlare, 0f);
        bgRect.offsetMax = new Vector2(rFlare, 0f);
        bgObj.GetComponent<LayoutElement>().ignoreLayout = true;

        var tabBg = bgObj.GetComponent<Image>();
        tabBg.sprite = GetSmoothTabSprite(tabHeightInt, rBot, rFlare);
        tabBg.type = Image.Type.Sliced;
        tabBg.color = fill;
        tabBg.raycastTarget = false;

        var dividerCompensation = Mathf.RoundToInt(p.SectionDividerThickness);
        var tabLayout = tabObj.GetComponent<HorizontalLayoutGroup>();
        tabLayout.padding = new RectOffset(
            p.TriggerTabPadHorizontal,
            p.TriggerTabPadHorizontal,
            p.TriggerTabPadTop,
            p.TriggerTabPadBottom + dividerCompensation);
        tabLayout.spacing = icon != null ? p.PillInnerSpacing : 0f;
        tabLayout.childAlignment = TextAnchor.MiddleCenter;
        tabLayout.childControlWidth = true;
        tabLayout.childControlHeight = true;
        tabLayout.childForceExpandWidth = false;
        tabLayout.childForceExpandHeight = false;

        if (icon != null)
        {
            var iconObj = new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
            iconObj.transform.SetParent(tabObj.transform, false);
            var iconImg = iconObj.GetComponent<Image>();
            iconImg.sprite = icon;
            iconImg.preserveAspect = true;
            iconImg.color = iconColor ?? textColor;
            iconImg.raycastTarget = false;
            var iconElem = iconObj.GetComponent<LayoutElement>();
            iconElem.minWidth = p.SharpPillIconSize;
            iconElem.preferredWidth = p.SharpPillIconSize;
            iconElem.minHeight = p.SharpPillIconSize;
            iconElem.preferredHeight = p.SharpPillIconSize;
        }

        var pillFont = p.ResolveFont(p.PillFont, _font);
        var labelFont = p.ResolveFont(fontOverride, pillFont);

        var textObj = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        textObj.transform.SetParent(tabObj.transform, false);
        var text = textObj.GetComponent<TextMeshProUGUI>();
        if (labelFont != null) text.font = labelFont;
        text.text = label;
        text.fontSize = p.PillFontSize;
        text.fontWeight = FontWeight.Regular;
        text.color = textColor;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.raycastTarget = false;

        return (RectTransform)tabObj.transform;
    }

    private RectTransform CreateSharpTag(Transform parent, string label, Color32 fill, Color32 textColor)
    {
        var p = Palette;
        var pillHeight = p.SharpPillHeight;
        var chipObj = new GameObject(
            "SharpTag",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(UISdfGraphic),
            typeof(HorizontalLayoutGroup),
            typeof(LayoutElement));
        chipObj.transform.SetParent(parent, false);
        var chipElem = chipObj.GetComponent<LayoutElement>();
        chipElem.minHeight = pillHeight;
        chipElem.preferredHeight = pillHeight;
        chipElem.flexibleHeight = 0f;

        var chipGraphic = chipObj.GetComponent<UISdfGraphic>();
        chipGraphic.Configure(fill, Color.clear, 0f);
        chipGraphic.raycastTarget = false;

        var chipLayout = chipObj.GetComponent<HorizontalLayoutGroup>();
        chipLayout.padding = new RectOffset(p.SharpPillPadHorizontal, p.SharpPillPadHorizontal, 0, 0);
        chipLayout.spacing = 0f;
        chipLayout.childAlignment = TextAnchor.MiddleCenter;
        chipLayout.childControlWidth = true;
        chipLayout.childControlHeight = true;
        chipLayout.childForceExpandWidth = false;
        chipLayout.childForceExpandHeight = false;

        var pillFont = p.ResolveFont(p.PillFont, _font);
        var textObj = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        textObj.transform.SetParent(chipObj.transform, false);
        var text = textObj.GetComponent<TextMeshProUGUI>();
        if (pillFont != null) text.font = pillFont;
        text.text = label;
        text.fontSize = p.PillFontSize;
        text.color = textColor;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.raycastTarget = false;

        return (RectTransform)chipObj.transform;
    }

    private static Sprite ResolveDelaySprite()
    {
        return TermIconSprites.ClockSprite;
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
}
