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

    public RectTransform Panel => (RectTransform)transform;
    public TooltipSide Side { get; private set; }
    public TooltipContent Content { get; private set; }
    public Sprite DelaySprite => _delaySprite;

    public void Show(TooltipContent content, Rect anchor, TooltipSide side)
    {
        Content = content;
        _title.text = content.Title;
        var extraHeaderWidth = 0f;
        var headerSpacing = _header.GetComponent<HorizontalLayoutGroup>().spacing;

        if (content.TitleIcon.HasValue)
        {
            extraHeaderWidth += AddHeaderIconBadge(content.TitleIcon.Value) + headerSpacing;
        }
        if (content.Cost.HasValue)
        {
            AddCounter(CounterStyle.Cost, content.Cost.Value);
            extraHeaderWidth += _counterSize + headerSpacing;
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

        var borderPalette = UIPalette.Active;
        var panelBorder = borderPalette != null ? borderPalette.ButtonBorder : new Color(160f / 255f, 160f / 255f, 160f / 255f, 1f);
        AddPanelBorder(Panel, panelBorder, 2f);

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

    private void FitWidth(float extraHeaderWidth, float tagRowWidth)
    {
        var padding = Panel.GetComponent<VerticalLayoutGroup>().padding.horizontal;
        var titleWidth = _title.GetPreferredValues(_title.text, float.PositiveInfinity, float.PositiveInfinity).x;
        var contentWidth = Mathf.Max(titleWidth + extraHeaderWidth, tagRowWidth);
        Panel.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, Mathf.Max(_minWidth, Mathf.Ceil(contentWidth) + padding));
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
        listLayout.spacing = 10f;
        listLayout.childAlignment = TextAnchor.UpperLeft;
        listLayout.childControlWidth = true;
        listLayout.childControlHeight = true;
        listLayout.childForceExpandWidth = true;
        listLayout.childForceExpandHeight = false;

        var firstLineHeight = FirstLineHeight();
        var pillTopPad = Mathf.RoundToInt(Mathf.Max(0f, (firstLineHeight - 40f) * 0.5f));
        var bodyTopPad = Mathf.RoundToInt(Mathf.Max(0f, (40f - firstLineHeight) * 0.5f));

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
            row.spacing = 10f;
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
                tagsLayout.spacing = row.spacing;
                tagsLayout.childAlignment = TextAnchor.UpperRight;
                tagsLayout.childControlWidth = true;
                tagsLayout.childControlHeight = true;
                tagsLayout.childForceExpandWidth = false;
                tagsLayout.childForceExpandHeight = false;

                for (var j = 0; j < section.Tags.Count; j++)
                {
                    if (j > 0) tagsWidth += row.spacing;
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

        if (hasBody)
        {
            return maxTagsWidth > 0f ? maxTagsWidth + 10f + 260f : 260f;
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
        row.spacing = 8f;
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

        var rowLayout = rowObj.GetComponent<LayoutElement>();
        rowLayout.preferredHeight = 40f;
        rowLayout.minHeight = 40f;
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
        listLayout.spacing = 8f;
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
        row.spacing = 10f;
        row.childAlignment = TextAnchor.UpperLeft;
        row.childControlWidth = true;
        row.childControlHeight = true;
        row.childForceExpandWidth = false;
        row.childForceExpandHeight = false;

        var firstLineHeight = FirstLineHeight();
        var numTopPad = Mathf.RoundToInt(Mathf.Max(0f, (firstLineHeight - 32f) * 0.5f));
        var textTopPad = Mathf.RoundToInt(Mathf.Max(0f, (32f - firstLineHeight) * 0.5f));

        var palette = UIPalette.Active;
        var boxFill = palette != null ? palette.StepNumberFill : new Color(50f / 255f, 52f / 255f, 58f / 255f, 1f);
        var boxBorder = palette != null ? palette.StepNumberBorder : new Color(120f / 255f, 122f / 255f, 128f / 255f, 1f);
        var numColor = new Color(200f / 255f, 202f / 255f, 208f / 255f, 1f);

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
        wrapLayout.minWidth = 32f;
        wrapLayout.preferredWidth = 32f;

        var inner = CreateBorderedBox(wrapRect, "StepNum", boxFill, boxBorder, 2, out var outerRect);
        outerRect.sizeDelta = new Vector2(32f, 32f);
        var outerLayout = outerRect.gameObject.AddComponent<LayoutElement>();
        outerLayout.minWidth = 32f;
        outerLayout.preferredWidth = 32f;
        outerLayout.minHeight = 32f;
        outerLayout.preferredHeight = 32f;

        var numObj = new GameObject("Number", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        var numRect = (RectTransform)numObj.transform;
        numRect.SetParent(inner, false);
        numRect.anchorMin = Vector2.zero;
        numRect.anchorMax = Vector2.one;
        numRect.offsetMin = Vector2.zero;
        numRect.offsetMax = Vector2.zero;
        var numLabel = numObj.GetComponent<TextMeshProUGUI>();
        numLabel.font = _title.font;
        numLabel.fontSize = 24f;
        numLabel.alignment = TextAlignmentOptions.Center;
        numLabel.color = numColor;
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
        var fill = FillColorForTiming(kind);
        var border = new Color(1f, 1f, 1f, 96f / 255f);

        var inner = CreateBorderedBox(_header, "HeaderIcon", fill, border, 2, out var outerRect);
        outerRect.sizeDelta = new Vector2(40f, 40f);
        var outerLayout = outerRect.gameObject.AddComponent<LayoutElement>();
        outerLayout.minWidth = 40f;
        outerLayout.preferredWidth = 40f;
        outerLayout.minHeight = 40f;
        outerLayout.preferredHeight = 40f;

        var iconObj = new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var iconRect = (RectTransform)iconObj.transform;
        iconRect.SetParent(inner, false);
        iconRect.anchorMin = new Vector2(0.5f, 0.5f);
        iconRect.anchorMax = new Vector2(0.5f, 0.5f);
        iconRect.pivot = new Vector2(0.5f, 0.5f);
        iconRect.sizeDelta = new Vector2(24f, 24f);
        var iconImg = iconObj.GetComponent<Image>();
        iconImg.sprite = sprite;
        iconImg.preserveAspect = true;
        iconImg.color = Color.white;
        iconImg.raycastTarget = false;

        return 40f;
    }

    private float AddTimingBadge(RectTransform parent, TooltipTagKind kind, string valueText, string linkId)
    {
        var sprite = SpriteForTiming(kind);
        var fill = FillColorForTiming(kind);
        var border = new Color(1f, 1f, 1f, 96f / 255f);

        var inner = CreateBorderedBox(parent, "TimingBadge", fill, border, 2, out var outerRect);
        var row = inner.gameObject.AddComponent<HorizontalLayoutGroup>();
        row.padding = new RectOffset(8, 10, 4, 4);
        row.spacing = 6f;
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
            iconRect.SetParent(inner, false);
            iconRect.sizeDelta = new Vector2(24f, 24f);
            var iconImg = iconObj.GetComponent<Image>();
            iconImg.sprite = sprite;
            iconImg.preserveAspect = true;
            iconImg.color = Color.white;
            iconImg.raycastTarget = false;
            var iconLayout = iconObj.GetComponent<LayoutElement>();
            iconLayout.minWidth = 24f;
            iconLayout.preferredWidth = 24f;
            iconLayout.minHeight = 24f;
            iconLayout.preferredHeight = 24f;
            iconWidth = 24f + row.spacing;
        }

        var textObj = new GameObject("Value", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI), typeof(LayoutElement));
        var textRect = (RectTransform)textObj.transform;
        textRect.SetParent(inner, false);
        var label = textObj.GetComponent<TextMeshProUGUI>();
        label.font = _title.font;
        label.fontSize = 26f;
        label.alignment = TextAlignmentOptions.Center;
        label.color = Color.white;
        label.text = valueText;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.raycastTarget = false;
        var textWidth = Mathf.Ceil(label.GetPreferredValues(label.text, float.PositiveInfinity, float.PositiveInfinity).x);
        var textLayout = textObj.GetComponent<LayoutElement>();
        textLayout.minWidth = Mathf.Max(16f, textWidth);
        textLayout.preferredWidth = Mathf.Max(16f, textWidth);
        textLayout.minHeight = 28f;
        textLayout.preferredHeight = 28f;

        var pillWidth = 4f + 8f + iconWidth + textLayout.preferredWidth + 10f;
        var pillHeight = 40f;
        outerRect.sizeDelta = new Vector2(pillWidth, pillHeight);
        var outerLayout = outerRect.gameObject.AddComponent<LayoutElement>();
        outerLayout.minWidth = pillWidth;
        outerLayout.preferredWidth = pillWidth;
        outerLayout.minHeight = pillHeight;
        outerLayout.preferredHeight = pillHeight;

        LayoutRebuilder.ForceRebuildLayoutImmediate(inner);

        if (!string.IsNullOrEmpty(linkId))
        {
            _badgeLinks.Add((outerRect, linkId));
        }

        return pillWidth;
    }

    private float AddTextPill(RectTransform parent, TooltipTag tag)
    {
        GetTagColors(tag.Kind, out var fill, out var border, out var textColor);

        var inner = CreateBorderedBox(parent, "TagPill", fill, border, 2, out var outerRect);
        var row = inner.gameObject.AddComponent<HorizontalLayoutGroup>();
        row.padding = new RectOffset(10, 10, 4, 4);
        row.childAlignment = TextAnchor.MiddleCenter;
        row.childControlWidth = true;
        row.childControlHeight = true;
        row.childForceExpandWidth = false;
        row.childForceExpandHeight = false;

        var textObj = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI), typeof(LayoutElement));
        var textRect = (RectTransform)textObj.transform;
        textRect.SetParent(inner, false);
        var label = textObj.GetComponent<TextMeshProUGUI>();
        label.font = _title.font;
        label.fontSize = 24f;
        label.alignment = TextAlignmentOptions.Center;
        label.color = textColor;
        label.text = tag.Label;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.raycastTarget = false;
        var textWidth = Mathf.Ceil(label.GetPreferredValues(label.text, float.PositiveInfinity, float.PositiveInfinity).x);
        var textLayout = textObj.GetComponent<LayoutElement>();
        textLayout.minWidth = textWidth;
        textLayout.preferredWidth = textWidth;
        textLayout.minHeight = 28f;
        textLayout.preferredHeight = 28f;

        var pillWidth = 4f + 20f + textWidth;
        var pillHeight = 40f;
        outerRect.sizeDelta = new Vector2(pillWidth, pillHeight);
        var outerLayout = outerRect.gameObject.AddComponent<LayoutElement>();
        outerLayout.minWidth = pillWidth;
        outerLayout.preferredWidth = pillWidth;
        outerLayout.minHeight = pillHeight;
        outerLayout.preferredHeight = pillHeight;

        if (!string.IsNullOrEmpty(tag.LinkId))
        {
            _badgeLinks.Add((outerRect, tag.LinkId));
        }

        return pillWidth;
    }

    private static RectTransform CreateBorderedBox(RectTransform parent, string name, Color fillColor, Color borderColor, int borderPx, out RectTransform outerRect)
    {
        var outerObj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        outerRect = (RectTransform)outerObj.transform;
        outerRect.SetParent(parent, false);
        var borderImg = outerObj.GetComponent<Image>();
        borderImg.color = borderColor;
        borderImg.raycastTarget = true;

        var innerObj = new GameObject("Fill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var innerRect = (RectTransform)innerObj.transform;
        innerRect.SetParent(outerRect, false);
        innerRect.anchorMin = Vector2.zero;
        innerRect.anchorMax = Vector2.one;
        innerRect.offsetMin = new Vector2(borderPx, borderPx);
        innerRect.offsetMax = new Vector2(-borderPx, -borderPx);
        var fillImg = innerObj.GetComponent<Image>();
        fillImg.color = fillColor;
        fillImg.raycastTarget = false;

        return innerRect;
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

    private static Color FillColorForTiming(TooltipTagKind kind)
    {
        var palette = UIPalette.Active;
        if (kind == TooltipTagKind.Cooldown)
        {
            return palette != null ? palette.CooldownBadge : new Color(176f / 255f, 96f / 255f, 24f / 255f, 1f);
        }
        return palette != null ? palette.DelayBadge : new Color(144f / 255f, 40f / 255f, 48f / 255f, 1f);
    }

    private static void GetTagColors(TooltipTagKind kind, out Color fill, out Color border, out Color text)
    {
        var palette = UIPalette.Active;
        if (kind == TooltipTagKind.Passive)
        {
            fill = palette != null ? palette.PassiveBadgeFill : new Color(58f / 255f, 90f / 255f, 68f / 255f, 1f);
            border = palette != null ? palette.TooltipPassive : new Color(128f / 255f, 232f / 255f, 128f / 255f, 1f);
            text = border;
            return;
        }
        if (kind == TooltipTagKind.Move)
        {
            fill = palette != null ? palette.MoveBadgeFill : new Color(62f / 255f, 66f / 255f, 74f / 255f, 1f);
            border = new Color(200f / 255f, 202f / 255f, 208f / 255f, 1f);
            text = Color.white;
            return;
        }
        if (kind == TooltipTagKind.Targeting)
        {
            fill = new Color(66f / 255f, 48f / 255f, 30f / 255f, 1f);
            border = new Color(232f / 255f, 178f / 255f, 92f / 255f, 1f);
            text = new Color(246f / 255f, 206f / 255f, 134f / 255f, 1f);
            return;
        }
        if (kind == TooltipTagKind.Keyword)
        {
            fill = palette != null ? palette.StepNumberFill : new Color(50f / 255f, 52f / 255f, 58f / 255f, 1f);
            border = palette != null ? palette.StepNumberBorder : new Color(120f / 255f, 122f / 255f, 128f / 255f, 1f);
            text = palette != null ? palette.TooltipLink : new Color(176f / 255f, 216f / 255f, 1f, 1f);
            return;
        }
        fill = palette != null ? palette.TriggerBadgeFill : new Color(58f / 255f, 79f / 255f, 102f / 255f, 1f);
        border = palette != null ? palette.TooltipTrigger : new Color(176f / 255f, 216f / 255f, 1f, 1f);
        text = border;
    }

    private void AddCounter(CounterStyle style, int value)
    {
        var counter = Instantiate(_prefab, _header);
        var rect = (RectTransform)counter.transform;
        rect.sizeDelta = new Vector2(_counterSize, _counterSize);
        counter.SetStyle(style);
        counter.SetValue(value);
        var layout = counter.gameObject.AddComponent<LayoutElement>();
        layout.preferredWidth = _counterSize;
        layout.preferredHeight = _counterSize;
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
        var sectionObj = new GameObject("RangeSection", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(VerticalLayoutGroup));
        var sectionRect = (RectTransform)sectionObj.transform;
        sectionRect.SetParent(parent, false);

        var palette = UIPalette.Active;
        var bg = sectionObj.GetComponent<Image>();
        bg.color = palette != null ? palette.RangePanelFace : new Color(96f / 255f, 96f / 255f, 104f / 255f, 1f);
        bg.raycastTarget = true;

        var col = sectionObj.GetComponent<VerticalLayoutGroup>();
        col.padding = new RectOffset(14, 14, 12, 12);
        col.spacing = 6f;
        col.childAlignment = TextAnchor.UpperCenter;
        col.childControlWidth = true;
        col.childControlHeight = true;
        col.childForceExpandWidth = false;
        col.childForceExpandHeight = false;

        var labelObj = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI), typeof(LayoutElement));
        var labelRect = (RectTransform)labelObj.transform;
        labelRect.SetParent(sectionRect, false);
        var label = labelObj.GetComponent<TextMeshProUGUI>();
        label.font = _title.font;
        label.fontSize = 24f;
        label.alignment = TextAlignmentOptions.Center;
        label.color = palette != null ? palette.TooltipKind : new Color(200f / 255f, 202f / 255f, 208f / 255f, 1f);
        label.text = shape.Label;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.raycastTarget = false;

        var glyph = Instantiate(_shapeGlyphPrefab, sectionRect);
        var glyphSize = glyph.Show(shape);
        var glyphLayout = glyph.gameObject.AddComponent<LayoutElement>();
        glyphLayout.preferredWidth = glyphSize.x;
        glyphLayout.preferredHeight = glyphSize.y;

        var borderColor = palette != null ? palette.ButtonBorder : new Color(160f / 255f, 160f / 255f, 160f / 255f, 1f);
        AddPanelBorder(sectionRect, borderColor, 2f);
    }

    private static void AddPanelBorder(RectTransform target, Color color, float thickness)
    {
        AddBorderEdge(target, "BorderTop", color, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -thickness), Vector2.zero);
        AddBorderEdge(target, "BorderBottom", color, Vector2.zero, new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, thickness));
        AddBorderEdge(target, "BorderLeft", color, Vector2.zero, new Vector2(0f, 1f), new Vector2(0f, thickness), new Vector2(thickness, -thickness));
        AddBorderEdge(target, "BorderRight", color, new Vector2(1f, 0f), Vector2.one, new Vector2(-thickness, thickness), new Vector2(0f, -thickness));
    }

    private static void AddBorderEdge(RectTransform parent, string name, Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        var edgeObj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
        var rect = (RectTransform)edgeObj.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
        var img = edgeObj.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        edgeObj.GetComponent<LayoutElement>().ignoreLayout = true;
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
