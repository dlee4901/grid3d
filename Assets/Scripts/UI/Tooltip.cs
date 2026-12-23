using System.Collections.Generic;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public enum TooltipSide { Right, Left, Below, Above, RightBottom }

public class Tooltip : MonoBehaviour
{
    private static readonly Regex NumberedLinePattern = new(@"^(\d+)\.\s+(.*)$");
    private const float RangePanelGap = 4f;

    [SerializeField] private TMP_Text _title;
    [SerializeField] private RectTransform _header;
    [SerializeField] private TMP_Text _body;
    [SerializeField] private Counter _prefab;
    [SerializeField] private ShapeGlyph _shapeGlyphPrefab;
    [SerializeField] private Sprite _cooldownSprite;
    [SerializeField] private Sprite _delaySprite;
    [SerializeField] private float _counterSize = 48f;
    [SerializeField] private float _gap;
    [SerializeField] private float _frameInset;
    [SerializeField] private float _minWidth = 384f;

    private readonly List<(RectTransform Rect, string LinkId)> _badgeLinks = new();
    private readonly List<TMP_Text> _bodyTexts = new();
    private RectTransform _rangePanel;
    private CardPalette _palette;

    public RectTransform Panel => (RectTransform)transform;
    public TooltipSide Side { get; private set; }
    public TooltipContent Content { get; private set; }
    public Sprite DelaySprite => _delaySprite;

    public void Show(TooltipContent content, Rect anchor, TooltipSide side)
    {
        Content = content;
        _palette = CardPalette.Resolve();
        ApplyCardStyle();

        _title.text = content.Title;
        var extraHeaderWidth = 0f;
        var headerSpacing = _header.GetComponent<HorizontalLayoutGroup>().spacing;

        if (content.TitleIcon.HasValue)
        {
            extraHeaderWidth += AddHeaderIconBadge(content.TitleIcon.Value) + headerSpacing;
        }
        if (content.Cost.HasValue)
        {
            var counterSize = Mathf.Min(_counterSize, _palette.ManaDiamondInnerSize);
            AddCounter(CounterStyle.Cost, content.Cost.Value, counterSize);
            extraHeaderWidth += counterSize + headerSpacing;
        }

        var divider = Panel.Find("Divider");
        if (divider != null)
        {
            var hasBelowHeader = content.Sections.Count > 0 || content.Tags.Count > 0 || !string.IsNullOrEmpty(content.Body);
            divider.gameObject.SetActive(!content.HideDivider && hasBelowHeader);
        }

        var tagRowWidth = 0f;
        if (content.Sections.Count > 0)
        {
            tagRowWidth = BuildSections(content.Sections);
        }
        else
        {
            if (content.Tags.Count > 0)
            {
                tagRowWidth = BuildTagRow(content.Tags, _header.GetSiblingIndex() + 1);
            }
            BuildBody(content.Body);
        }
        FitWidth(extraHeaderWidth, tagRowWidth);
        Side = side;
        LayoutRebuilder.ForceRebuildLayoutImmediate(Panel);

        if (content.Shapes.Count > 0 && _shapeGlyphPrefab != null)
        {
            BuildRangePanel(content.Shapes);
        }

        Place(anchor, side);
    }

    public bool Contains(Vector2 screenPoint)
    {
        if (RectTransformUtility.RectangleContainsScreenPoint(Panel, screenPoint, null)) return true;
        if (_rangePanel != null && RectTransformUtility.RectangleContainsScreenPoint(_rangePanel, screenPoint, null)) return true;
        return false;
    }

    public bool TryGetLink(Vector2 screenPoint, out string id, out Rect bounds)
    {
        for (var i = 0; i < _badgeLinks.Count; i++)
        {
            var badge = _badgeLinks[i];
            if (!RectTransformUtility.RectangleContainsScreenPoint(badge.Rect, screenPoint, null)) continue;
            id = badge.LinkId;
            bounds = ScreenRectOf(badge.Rect);
            return true;
        }
        for (var i = 0; i < _bodyTexts.Count; i++)
        {
            if (TryGetLink(_bodyTexts[i], screenPoint, out id, out bounds)) return true;
        }
        id = null;
        bounds = default;
        return false;
    }

    private void ApplyCardStyle()
    {
        var borderWidth = Mathf.Max(2f, _palette.BorderThickness);
        var pad = Mathf.RoundToInt(borderWidth) + _palette.BorderPadding;

        var rootLayout = Panel.GetComponent<VerticalLayoutGroup>();
        if (rootLayout != null)
        {
            rootLayout.padding = new RectOffset(pad, pad, pad, pad);
            rootLayout.spacing = _palette.ColumnSpacing;
        }

        var legacyFill = Panel.Find("Fill");
        if (legacyFill != null)
        {
            legacyFill.gameObject.SetActive(false);
        }

        var frameTransform = Panel.Find("CardFrame");
        UISdfGraphic frameSdf;
        if (frameTransform == null)
        {
            var frameObj = new GameObject("CardFrame", typeof(RectTransform), typeof(CanvasRenderer), typeof(UISdfGraphic), typeof(LayoutElement));
            var frameRect = (RectTransform)frameObj.transform;
            frameRect.SetParent(Panel, false);
            frameRect.SetSiblingIndex(0);
            frameRect.anchorMin = Vector2.zero;
            frameRect.anchorMax = Vector2.one;
            frameRect.offsetMin = Vector2.zero;
            frameRect.offsetMax = Vector2.zero;
            frameObj.GetComponent<LayoutElement>().ignoreLayout = true;
            frameSdf = frameObj.GetComponent<UISdfGraphic>();
        }
        else
        {
            frameSdf = frameTransform.GetComponent<UISdfGraphic>();
        }

        frameSdf.Configure(_palette.CardBodyFill, _palette.CardNeutralBorder, borderWidth, _palette.OuterCornerRadius, UISdfShape.RoundedRect);
        frameSdf.raycastTarget = true;

        var headerLayout = _header.GetComponent<HorizontalLayoutGroup>();
        if (headerLayout != null)
        {
            headerLayout.spacing = _palette.InlineSpacing;
        }

        _title.font = _palette.ResolveFont(_palette.TitleFont, _title.font);
        _title.fontSize = _palette.HeaderFontSize;
        _title.color = _palette.TitleColor;

        _body.font = _palette.ResolveFont(_palette.BodyFont, _body.font);
        _body.fontSize = _palette.BodyFontSize;
        _body.color = _palette.BodyTextColor;

        var divider = Panel.Find("Divider");
        if (divider != null)
        {
            var dividerImg = divider.GetComponent<Image>();
            if (dividerImg != null)
            {
                dividerImg.color = _palette.PortraitFrameBorder;
            }
            var dividerLayout = divider.GetComponent<LayoutElement>();
            if (dividerLayout != null)
            {
                dividerLayout.minHeight = _palette.SectionDividerThickness;
                dividerLayout.preferredHeight = _palette.SectionDividerThickness;
            }
        }
    }

    private void FitWidth(float extraHeaderWidth, float tagRowWidth)
    {
        var padding = Panel.GetComponent<VerticalLayoutGroup>().padding.horizontal;
        var titleWidth = _title.GetPreferredValues(_title.text, float.PositiveInfinity, float.PositiveInfinity).x;
        var contentWidth = Mathf.Max(titleWidth + extraHeaderWidth, tagRowWidth);
        var baseMinWidth = Mathf.Min(_minWidth, _palette.CardWidth);
        Panel.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, Mathf.Max(baseMinWidth, Mathf.Ceil(contentWidth) + padding));
    }

    private float PillHeight()
    {
        return Mathf.Max(22f, _palette.SharpPillHeight + 2f);
    }

    private float BuildSections(List<TooltipSection> sections)
    {
        _bodyTexts.Clear();
        _body.text = "";
        _body.gameObject.SetActive(false);

        var listObj = new GameObject("SectionsList", typeof(RectTransform), typeof(VerticalLayoutGroup));
        var listRect = (RectTransform)listObj.transform;
        listRect.SetParent(Panel, false);
        listRect.SetSiblingIndex(_body.transform.GetSiblingIndex());

        var listLayout = listObj.GetComponent<VerticalLayoutGroup>();
        listLayout.spacing = _palette.ColumnSpacing;
        listLayout.childAlignment = TextAnchor.UpperLeft;
        listLayout.childControlWidth = true;
        listLayout.childControlHeight = true;
        listLayout.childForceExpandWidth = true;
        listLayout.childForceExpandHeight = false;

        var pillHeight = PillHeight();
        var firstLineHeight = FirstLineHeight();
        var pillTopPad = Mathf.RoundToInt(Mathf.Max(0f, (firstLineHeight - pillHeight) * 0.5f));
        var bodyTopPad = Mathf.RoundToInt(Mathf.Max(0f, (pillHeight - firstLineHeight) * 0.5f));

        var tagWraps = new List<LayoutElement>();
        var maxTagsWidth = 0f;
        var hasBody = false;
        for (var i = 0; i < sections.Count; i++)
        {
            var section = sections[i];
            var rowObj = new GameObject("SectionRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            var rowRect = (RectTransform)rowObj.transform;
            rowRect.SetParent(listRect, false);

            var row = rowObj.GetComponent<HorizontalLayoutGroup>();
            row.spacing = _palette.ColumnSpacing;
            row.childAlignment = TextAnchor.UpperLeft;
            row.childControlWidth = true;
            row.childControlHeight = true;
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = false;

            var tagsWidth = 0f;
            if (section.Tags.Count > 0)
            {
                var tagsWrap = new GameObject("SectionTagsWrap", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
                var tagsRect = (RectTransform)tagsWrap.transform;
                tagsRect.SetParent(rowRect, false);
                var tagsLayout = tagsWrap.GetComponent<HorizontalLayoutGroup>();
                tagsLayout.padding = new RectOffset(0, 0, pillTopPad, 0);
                tagsLayout.spacing = _palette.InlineSpacing;
                tagsLayout.childAlignment = TextAnchor.UpperRight;
                tagsLayout.childControlWidth = true;
                tagsLayout.childControlHeight = true;
                tagsLayout.childForceExpandWidth = false;
                tagsLayout.childForceExpandHeight = false;

                for (var j = 0; j < section.Tags.Count; j++)
                {
                    if (j > 0) tagsWidth += tagsLayout.spacing;
                    var tag = section.Tags[j];
                    tagsWidth += IsTimingKind(tag.Kind)
                        ? AddTimingBadge(tagsRect, tag.Kind, tag.Label, tag.LinkId)
                        : AddTextPill(tagsRect, tag);
                }

                tagWraps.Add(tagsWrap.GetComponent<LayoutElement>());
                if (tagsWidth > maxTagsWidth) maxTagsWidth = tagsWidth;
            }

            if (!string.IsNullOrEmpty(section.Body))
            {
                hasBody = true;
                var bodyWrap = new GameObject("SectionBodyWrap", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
                var wrapRect = (RectTransform)bodyWrap.transform;
                wrapRect.SetParent(rowRect, false);
                var wrapCol = bodyWrap.GetComponent<VerticalLayoutGroup>();
                wrapCol.padding = new RectOffset(0, 0, bodyTopPad, 0);
                wrapCol.childAlignment = TextAnchor.UpperLeft;
                wrapCol.childControlWidth = true;
                wrapCol.childControlHeight = true;
                wrapCol.childForceExpandWidth = true;
                wrapCol.childForceExpandHeight = false;
                var wrapLayout = bodyWrap.GetComponent<LayoutElement>();
                wrapLayout.flexibleWidth = 1f;

                var textObj = new GameObject("SectionBody", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI), typeof(LayoutElement));
                var textRect = (RectTransform)textObj.transform;
                textRect.SetParent(wrapRect, false);
                var text = textObj.GetComponent<TextMeshProUGUI>();
                text.font = _body.font;
                text.fontSize = _body.fontSize;
                text.alignment = TextAlignmentOptions.TopLeft;
                text.color = _body.color;
                text.spriteAsset = TermIconSprites.Asset;
                text.text = section.Body;
                text.textWrappingMode = TextWrappingModes.Normal;
                text.raycastTarget = true;
                var textLayout = textObj.GetComponent<LayoutElement>();
                textLayout.flexibleWidth = 1f;
                _bodyTexts.Add(text);
            }
        }

        for (var i = 0; i < tagWraps.Count; i++)
        {
            tagWraps[i].minWidth = maxTagsWidth;
            tagWraps[i].preferredWidth = maxTagsWidth;
        }

        var bodyEstimate = Mathf.Max(180f, _palette.CardWidth - 88f);
        if (hasBody)
        {
            return maxTagsWidth > 0f ? maxTagsWidth + _palette.ColumnSpacing + bodyEstimate : bodyEstimate;
        }
        return maxTagsWidth;
    }

    private float BuildTagRow(List<TooltipTag> tags, int siblingIndex)
    {
        var rowObj = new GameObject("TagRow", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
        var rowRect = (RectTransform)rowObj.transform;
        rowRect.SetParent(Panel, false);
        rowRect.SetSiblingIndex(siblingIndex);

        var row = rowObj.GetComponent<HorizontalLayoutGroup>();
        row.spacing = _palette.InlineSpacing;
        row.childAlignment = TextAnchor.MiddleLeft;
        row.childControlWidth = true;
        row.childControlHeight = false;
        row.childForceExpandWidth = false;
        row.childForceExpandHeight = false;

        var totalWidth = 0f;
        for (var i = 0; i < tags.Count; i++)
        {
            if (i > 0) totalWidth += row.spacing;
            var tag = tags[i];
            if (IsTimingKind(tag.Kind))
            {
                totalWidth += AddTimingBadge(rowRect, tag.Kind, tag.Label, tag.LinkId);
            }
            else
            {
                totalWidth += AddTextPill(rowRect, tag);
            }
        }

        var pillHeight = PillHeight();
        var rowLayout = rowObj.GetComponent<LayoutElement>();
        rowLayout.preferredHeight = pillHeight;
        rowLayout.minHeight = pillHeight;
        return totalWidth;
    }

    private void BuildBody(string body)
    {
        _bodyTexts.Clear();
        if (string.IsNullOrEmpty(body))
        {
            _body.text = "";
            _body.gameObject.SetActive(false);
            return;
        }

        var lines = body.Split('\n');
        var steps = new List<(string Number, string Text)>();
        var allNumbered = lines.Length > 0;
        for (var i = 0; i < lines.Length; i++)
        {
            var match = NumberedLinePattern.Match(lines[i]);
            if (!match.Success)
            {
                allNumbered = false;
                break;
            }
            steps.Add((match.Groups[1].Value, match.Groups[2].Value));
        }

        if (!allNumbered)
        {
            _body.gameObject.SetActive(true);
            _body.spriteAsset = TermIconSprites.Asset;
            _body.text = body;
            _bodyTexts.Add(_body);
            return;
        }

        _body.gameObject.SetActive(false);
        var listObj = new GameObject("EffectsList", typeof(RectTransform), typeof(VerticalLayoutGroup));
        var listRect = (RectTransform)listObj.transform;
        listRect.SetParent(Panel, false);
        listRect.SetSiblingIndex(_body.transform.GetSiblingIndex());

        var listLayout = listObj.GetComponent<VerticalLayoutGroup>();
        listLayout.spacing = _palette.SectionBottomPadding;
        listLayout.childAlignment = TextAnchor.UpperLeft;
        listLayout.childControlWidth = true;
        listLayout.childControlHeight = true;
        listLayout.childForceExpandWidth = true;
        listLayout.childForceExpandHeight = false;

        for (var i = 0; i < steps.Count; i++)
        {
            AddEffectStepRow(listRect, steps[i].Number, steps[i].Text);
        }
    }

    private float FirstLineHeight()
    {
        return _body.GetPreferredValues("Ag", float.PositiveInfinity, float.PositiveInfinity).y;
    }

    private void AddEffectStepRow(RectTransform parent, string numberText, string stepText)
    {
        var rowObj = new GameObject("EffectRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        var rowRect = (RectTransform)rowObj.transform;
        rowRect.SetParent(parent, false);

        var row = rowObj.GetComponent<HorizontalLayoutGroup>();
        row.spacing = _palette.ColumnSpacing;
        row.childAlignment = TextAnchor.UpperLeft;
        row.childControlWidth = true;
        row.childControlHeight = true;
        row.childForceExpandWidth = false;
        row.childForceExpandHeight = false;

        var boxSize = PillHeight();
        var firstLineHeight = FirstLineHeight();
        var numTopPad = Mathf.RoundToInt(Mathf.Max(0f, (firstLineHeight - boxSize) * 0.5f));
        var textTopPad = Mathf.RoundToInt(Mathf.Max(0f, (boxSize - firstLineHeight) * 0.5f));

        var boxWrap = new GameObject("StepNumWrap", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
        var wrapRect = (RectTransform)boxWrap.transform;
        wrapRect.SetParent(rowRect, false);
        var wrapCol = boxWrap.GetComponent<VerticalLayoutGroup>();
        wrapCol.padding = new RectOffset(0, 0, numTopPad, 0);
        wrapCol.childAlignment = TextAnchor.UpperCenter;
        wrapCol.childControlWidth = false;
        wrapCol.childControlHeight = false;
        wrapCol.childForceExpandWidth = false;
        wrapCol.childForceExpandHeight = false;
        var wrapLayout = boxWrap.GetComponent<LayoutElement>();
        wrapLayout.minWidth = boxSize;
        wrapLayout.preferredWidth = boxSize;

        var boxRect = CreateSdfBox(wrapRect, "StepNum", _palette.StatBadgeFill, _palette.PortraitFrameBorder, 1.5f, _palette.RoundedPillCornerRadius, false);
        boxRect.sizeDelta = new Vector2(boxSize, boxSize);
        var boxLayout = boxRect.gameObject.AddComponent<LayoutElement>();
        boxLayout.minWidth = boxSize;
        boxLayout.preferredWidth = boxSize;
        boxLayout.minHeight = boxSize;
        boxLayout.preferredHeight = boxSize;

        var numObj = new GameObject("Number", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        var numRect = (RectTransform)numObj.transform;
        numRect.SetParent(boxRect, false);
        numRect.anchorMin = Vector2.zero;
        numRect.anchorMax = Vector2.one;
        numRect.offsetMin = Vector2.zero;
        numRect.offsetMax = Vector2.zero;
        var numLabel = numObj.GetComponent<TextMeshProUGUI>();
        numLabel.font = _palette.ResolveFont(_palette.PillFont, _title.font);
        numLabel.fontSize = _palette.StatBadgeFontSize;
        numLabel.alignment = TextAlignmentOptions.Center;
        numLabel.color = _palette.StatBadgeText;
        numLabel.text = numberText;
        numLabel.textWrappingMode = TextWrappingModes.NoWrap;
        numLabel.raycastTarget = false;

        var textWrap = new GameObject("StepTextWrap", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
        var textWrapRect = (RectTransform)textWrap.transform;
        textWrapRect.SetParent(rowRect, false);
        var textWrapCol = textWrap.GetComponent<VerticalLayoutGroup>();
        textWrapCol.padding = new RectOffset(0, 0, textTopPad, 0);
        textWrapCol.childAlignment = TextAnchor.UpperLeft;
        textWrapCol.childControlWidth = true;
        textWrapCol.childControlHeight = true;
        textWrapCol.childForceExpandWidth = true;
        textWrapCol.childForceExpandHeight = false;
        var textWrapLayout = textWrap.GetComponent<LayoutElement>();
        textWrapLayout.flexibleWidth = 1f;

        var textObj = new GameObject("StepText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI), typeof(LayoutElement));
        var textRect = (RectTransform)textObj.transform;
        textRect.SetParent(textWrapRect, false);
        var text = textObj.GetComponent<TextMeshProUGUI>();
        text.font = _body.font;
        text.fontSize = _body.fontSize;
        text.alignment = TextAlignmentOptions.TopLeft;
        text.color = _body.color;
        text.spriteAsset = TermIconSprites.Asset;
        text.text = stepText;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.raycastTarget = true;
        var textLayout = textObj.GetComponent<LayoutElement>();
        textLayout.flexibleWidth = 1f;

        _bodyTexts.Add(text);
    }

    private float AddHeaderIconBadge(TooltipTagKind kind)
    {
        var sprite = SpriteForTiming(kind);
        GetTimingColors(kind, out var fill, out var border, out var iconColor);
        var badgeSize = PillHeight();
        var iconSize = _palette.RoundedPillIconSize;

        var boxRect = CreateSdfBox(_header, "HeaderIcon", fill, border, 1.5f, _palette.RoundedPillCornerRadius, false);
        boxRect.sizeDelta = new Vector2(badgeSize, badgeSize);
        var boxLayout = boxRect.gameObject.AddComponent<LayoutElement>();
        boxLayout.minWidth = badgeSize;
        boxLayout.preferredWidth = badgeSize;
        boxLayout.minHeight = badgeSize;
        boxLayout.preferredHeight = badgeSize;

        var iconObj = new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var iconRect = (RectTransform)iconObj.transform;
        iconRect.SetParent(boxRect, false);
        iconRect.anchorMin = new Vector2(0.5f, 0.5f);
        iconRect.anchorMax = new Vector2(0.5f, 0.5f);
        iconRect.pivot = new Vector2(0.5f, 0.5f);
        iconRect.sizeDelta = new Vector2(iconSize, iconSize);
        var iconImg = iconObj.GetComponent<Image>();
        iconImg.sprite = sprite;
        iconImg.preserveAspect = true;
        iconImg.color = iconColor;
        iconImg.raycastTarget = false;

        return badgeSize;
    }

    private float AddTimingBadge(RectTransform parent, TooltipTagKind kind, string valueText, string linkId)
    {
        var sprite = SpriteForTiming(kind);
        GetTimingColors(kind, out var fill, out var border, out var iconColor);
        var padH = _palette.RoundedPillPadHorizontal + 2;
        var pillHeight = PillHeight();
        var iconSize = _palette.RoundedPillIconSize;

        var boxRect = CreateSdfBox(parent, "TimingBadge", fill, border, 1.5f, _palette.RoundedPillCornerRadius, !string.IsNullOrEmpty(linkId));
        var row = boxRect.gameObject.AddComponent<HorizontalLayoutGroup>();
        row.padding = new RectOffset(padH, padH, 2, 2);
        row.spacing = _palette.PillInnerSpacing + 1f;
        row.childAlignment = TextAnchor.MiddleCenter;
        row.childControlWidth = true;
        row.childControlHeight = true;
        row.childForceExpandWidth = false;
        row.childForceExpandHeight = false;

        var iconWidth = 0f;
        if (sprite != null)
        {
            var iconObj = new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
            var iconRect = (RectTransform)iconObj.transform;
            iconRect.SetParent(boxRect, false);
            iconRect.sizeDelta = new Vector2(iconSize, iconSize);
            var iconImg = iconObj.GetComponent<Image>();
            iconImg.sprite = sprite;
            iconImg.preserveAspect = true;
            iconImg.color = iconColor;
            iconImg.raycastTarget = false;
            var iconLayout = iconObj.GetComponent<LayoutElement>();
            iconLayout.minWidth = iconSize;
            iconLayout.preferredWidth = iconSize;
            iconLayout.minHeight = iconSize;
            iconLayout.preferredHeight = iconSize;
            iconWidth = iconSize + row.spacing;
        }

        var textObj = new GameObject("Value", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI), typeof(LayoutElement));
        var textRect = (RectTransform)textObj.transform;
        textRect.SetParent(boxRect, false);
        var label = textObj.GetComponent<TextMeshProUGUI>();
        label.font = _palette.ResolveFont(_palette.PillFont, _title.font);
        label.fontSize = _palette.StatBadgeFontSize;
        label.alignment = TextAlignmentOptions.Center;
        label.color = _palette.StatBadgeText;
        label.text = valueText;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.raycastTarget = false;
        var textWidth = Mathf.Ceil(label.GetPreferredValues(label.text, float.PositiveInfinity, float.PositiveInfinity).x);
        var textLayout = textObj.GetComponent<LayoutElement>();
        textLayout.minWidth = Mathf.Max(10f, textWidth);
        textLayout.preferredWidth = Mathf.Max(10f, textWidth);
        textLayout.minHeight = pillHeight - 4f;
        textLayout.preferredHeight = pillHeight - 4f;

        var pillWidth = padH * 2f + iconWidth + textLayout.preferredWidth;
        boxRect.sizeDelta = new Vector2(pillWidth, pillHeight);
        var boxLayout = boxRect.gameObject.AddComponent<LayoutElement>();
        boxLayout.minWidth = pillWidth;
        boxLayout.preferredWidth = pillWidth;
        boxLayout.minHeight = pillHeight;
        boxLayout.preferredHeight = pillHeight;

        LayoutRebuilder.ForceRebuildLayoutImmediate(boxRect);

        if (!string.IsNullOrEmpty(linkId))
        {
            _badgeLinks.Add((boxRect, linkId));
        }

        return pillWidth;
    }

    private float AddTextPill(RectTransform parent, TooltipTag tag)
    {
        GetTagColors(tag.Kind, out var fill, out var border, out var textColor);
        var padH = _palette.RoundedPillPadHorizontal + 2;
        var pillHeight = PillHeight();

        var boxRect = CreateSdfBox(parent, "TagPill", fill, border, 1.5f, _palette.RoundedPillCornerRadius, !string.IsNullOrEmpty(tag.LinkId));
        var row = boxRect.gameObject.AddComponent<HorizontalLayoutGroup>();
        row.padding = new RectOffset(padH, padH, 2, 2);
        row.childAlignment = TextAnchor.MiddleCenter;
        row.childControlWidth = true;
        row.childControlHeight = true;
        row.childForceExpandWidth = false;
        row.childForceExpandHeight = false;

        var textObj = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI), typeof(LayoutElement));
        var textRect = (RectTransform)textObj.transform;
        textRect.SetParent(boxRect, false);
        var label = textObj.GetComponent<TextMeshProUGUI>();
        label.font = _palette.ResolveFont(_palette.PillFont, _title.font);
        label.fontSize = _palette.PillFontSize;
        label.alignment = TextAlignmentOptions.Center;
        label.color = textColor;
        label.text = tag.Parameters is { Count: > 0 }
            ? $"{tag.Label} ({string.Join(" ", tag.Parameters)})"
            : tag.Label;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.raycastTarget = false;
        var textWidth = Mathf.Ceil(label.GetPreferredValues(label.text, float.PositiveInfinity, float.PositiveInfinity).x);
        var textLayout = textObj.GetComponent<LayoutElement>();
        textLayout.minWidth = textWidth;
        textLayout.preferredWidth = textWidth;
        textLayout.minHeight = pillHeight - 4f;
        textLayout.preferredHeight = pillHeight - 4f;

        var pillWidth = padH * 2f + textWidth;
        boxRect.sizeDelta = new Vector2(pillWidth, pillHeight);
        var boxLayout = boxRect.gameObject.AddComponent<LayoutElement>();
        boxLayout.minWidth = pillWidth;
        boxLayout.preferredWidth = pillWidth;
        boxLayout.minHeight = pillHeight;
        boxLayout.preferredHeight = pillHeight;

        if (!string.IsNullOrEmpty(tag.LinkId))
        {
            _badgeLinks.Add((boxRect, tag.LinkId));
        }

        return pillWidth;
    }

    private static RectTransform CreateSdfBox(RectTransform parent, string name, Color fillColor, Color borderColor, float borderWidth, float cornerRadius, bool raycastTarget)
    {
        var obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(UISdfGraphic));
        var rect = (RectTransform)obj.transform;
        rect.SetParent(parent, false);
        var sdf = obj.GetComponent<UISdfGraphic>();
        sdf.Configure(fillColor, borderColor, borderWidth, cornerRadius, UISdfShape.RoundedRect);
        sdf.raycastTarget = raycastTarget;
        return rect;
    }

    private Sprite SpriteForTiming(TooltipTagKind kind)
    {
        if (kind == TooltipTagKind.Cooldown) return _cooldownSprite;
        if (kind == TooltipTagKind.Delay) return _delaySprite;
        return null;
    }

    private static bool IsTimingKind(TooltipTagKind kind)
    {
        return kind is TooltipTagKind.Cooldown or TooltipTagKind.Delay;
    }

    private void GetTimingColors(TooltipTagKind kind, out Color fill, out Color border, out Color iconColor)
    {
        fill = _palette.StatBadgeFill;
        border = _palette.PortraitFrameBorder;
        if (kind == TooltipTagKind.Cooldown)
        {
            iconColor = new Color32(235, 146, 66, 255);
            return;
        }
        iconColor = _palette.DelayIconColor;
    }

    private void GetTagColors(TooltipTagKind kind, out Color fill, out Color border, out Color text)
    {
        if (kind == TooltipTagKind.Passive)
        {
            fill = new Color32(34, 52, 42, 255);
            border = new Color32(94, 158, 110, 255);
            text = new Color32(182, 236, 194, 255);
            return;
        }
        if (kind == TooltipTagKind.Move)
        {
            fill = _palette.StatBadgeFill;
            border = _palette.PortraitFrameBorder;
            text = _palette.StatBadgeText;
            return;
        }
        if (kind == TooltipTagKind.Targeting)
        {
            fill = new Color32(52, 40, 26, 255);
            border = new Color32(176, 134, 68, 255);
            text = _palette.KeywordBadgeLabelColor;
            return;
        }
        if (kind == TooltipTagKind.Keyword)
        {
            fill = _palette.StatBadgeFill;
            border = _palette.PortraitFrameBorder;
            text = _palette.KeywordBadgeLabelColor;
            return;
        }
        fill = _palette.TabFill;
        border = _palette.PortraitFrameBorder;
        text = _palette.TabText;
    }

    private void AddCounter(CounterStyle style, int value, float counterSize)
    {
        var counter = Instantiate(_prefab, _header);
        var rect = (RectTransform)counter.transform;
        rect.sizeDelta = new Vector2(counterSize, counterSize);
        counter.SetStyle(style);
        counter.SetValue(value);
        var layout = counter.gameObject.AddComponent<LayoutElement>();
        layout.preferredWidth = counterSize;
        layout.preferredHeight = counterSize;
    }

    private void BuildRangePanel(List<GlyphShape> shapes)
    {
        var panelObj = new GameObject("RangePanel", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter), typeof(LayoutElement));
        _rangePanel = (RectTransform)panelObj.transform;
        _rangePanel.SetParent(Panel, false);
        _rangePanel.anchorMin = new Vector2(1f, 1f);
        _rangePanel.anchorMax = new Vector2(1f, 1f);
        _rangePanel.pivot = new Vector2(0f, 1f);
        _rangePanel.anchoredPosition = new Vector2(RangePanelGap, 0f);

        var ignoreLayout = panelObj.GetComponent<LayoutElement>();
        ignoreLayout.ignoreLayout = true;

        var col = panelObj.GetComponent<VerticalLayoutGroup>();
        col.spacing = RangePanelGap;
        col.childAlignment = TextAnchor.UpperLeft;
        col.childControlWidth = true;
        col.childControlHeight = true;
        col.childForceExpandWidth = true;
        col.childForceExpandHeight = false;

        var fitter = panelObj.GetComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        for (var i = 0; i < shapes.Count; i++)
        {
            AddRangeSection(_rangePanel, shapes[i]);
        }

        LayoutRebuilder.ForceRebuildLayoutImmediate(_rangePanel);
    }

    private void AddRangeSection(RectTransform parent, GlyphShape shape)
    {
        var borderWidth = Mathf.Max(2f, _palette.BorderThickness);
        var pad = Mathf.RoundToInt(borderWidth) + _palette.BorderPadding;

        var sectionObj = new GameObject("RangeSection", typeof(RectTransform), typeof(CanvasRenderer), typeof(UISdfGraphic), typeof(VerticalLayoutGroup));
        var sectionRect = (RectTransform)sectionObj.transform;
        sectionRect.SetParent(parent, false);

        var bg = sectionObj.GetComponent<UISdfGraphic>();
        bg.Configure(_palette.CardBodyFill, _palette.CardNeutralBorder, borderWidth, _palette.OuterCornerRadius, UISdfShape.RoundedRect);
        bg.raycastTarget = true;

        var col = sectionObj.GetComponent<VerticalLayoutGroup>();
        col.padding = new RectOffset(pad, pad, pad, pad);
        col.spacing = _palette.SectionBottomPadding;
        col.childAlignment = TextAnchor.UpperCenter;
        col.childControlWidth = true;
        col.childControlHeight = true;
        col.childForceExpandWidth = false;
        col.childForceExpandHeight = false;

        var labelObj = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI), typeof(LayoutElement));
        var labelRect = (RectTransform)labelObj.transform;
        labelRect.SetParent(sectionRect, false);
        var label = labelObj.GetComponent<TextMeshProUGUI>();
        label.font = _palette.ResolveFont(_palette.TitleFont, _title.font);
        label.fontSize = _palette.PillFontSize;
        label.alignment = TextAlignmentOptions.Center;
        label.color = _palette.TabText;
        label.text = shape.Label;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.raycastTarget = false;

        var glyph = Instantiate(_shapeGlyphPrefab, sectionRect);
        var glyphSize = glyph.Show(shape);
        var glyphLayout = glyph.gameObject.AddComponent<LayoutElement>();
        glyphLayout.preferredWidth = glyphSize.x;
        glyphLayout.preferredHeight = glyphSize.y;
    }

    private void Place(Rect anchor, TooltipSide side)
    {
        var scale = GetComponentInParent<Canvas>().rootCanvas.scaleFactor;
        var mainSize = Panel.rect.size * scale;
        var extraWidth = _rangePanel != null ? (_rangePanel.rect.width + RangePanelGap) * scale : 0f;
        var totalWidth = mainSize.x + extraWidth;
        var totalHeight = _rangePanel != null ? Mathf.Max(mainSize.y, _rangePanel.rect.height * scale) : mainSize.y;
        var gap = _gap * scale;
        var inset = _frameInset * scale;

        Vector2 topLeft;
        switch (side)
        {
            case TooltipSide.Right:
                topLeft = new Vector2(anchor.xMax + gap - inset, anchor.yMax + inset);
                break;
            case TooltipSide.RightBottom:
                topLeft = new Vector2(anchor.xMax + gap - inset, anchor.yMin - inset + totalHeight);
                break;
            case TooltipSide.Left:
                topLeft = new Vector2(anchor.xMin - gap - totalWidth + inset, anchor.yMax + inset);
                break;
            case TooltipSide.Above:
                topLeft = new Vector2(anchor.xMin - inset, anchor.yMax + gap + totalHeight - inset);
                break;
            default:
                topLeft = new Vector2(anchor.xMin - inset, anchor.yMin - gap + inset);
                break;
        }

        if (side is TooltipSide.Right or TooltipSide.Left && topLeft.y - totalHeight < 0f)
        {
            topLeft.y = anchor.yMin - inset + totalHeight;
        }
        topLeft.x = Mathf.Clamp(topLeft.x, 0f, Mathf.Max(0f, Screen.width - totalWidth));
        topLeft.y = Mathf.Clamp(topLeft.y, Mathf.Min(totalHeight, Screen.height), Screen.height);
        Panel.position = topLeft;
    }

    private static Rect ScreenRectOf(RectTransform rect)
    {
        var corners = new Vector3[4];
        rect.GetWorldCorners(corners);
        return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
    }

    private static bool TryGetLink(TMP_Text text, Vector2 screenPoint, out string id, out Rect bounds)
    {
        id = null;
        bounds = default;
        if (!text.gameObject.activeInHierarchy) return false;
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
}
