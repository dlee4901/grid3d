using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MultiplayerMenu : LoggableBehaviour
{
    [Serializable]
    private struct TeamRow
    {
        public GameObject Root;
        public Image ColorMark;
        public TMP_Text Label;
        public TMP_Dropdown Dropdown;
    }

    [Serializable]
    private struct TeamListSlot
    {
        public GameObject Root;
        public LayoutGroup Container;
        public LayoutGroup OverflowContainer;
        public GameObject OverflowPanel;
        public InteractableUI ExpandButton;
        public RectTransform ExpandArrow;
    }

    private sealed class DeckRowView
    {
        public int SeatIndex;
        public string UnitId;
        public GameObject Root;
        public UISdfGraphic Background;
    }

    private sealed class DeckSlotView
    {
        public RectTransform RootRect;
        public Image HeaderAccent;
        public TMP_Text HeaderTitle;
        public TMP_Text HeaderCount;
        public ScrollRect Scroll;
        public RectTransform Content;
        public readonly List<DeckRowView> Rows = new();
    }

    private const int MinutesPerStep = 5;
    private const int MsPerMinute = 60_000;
    private const int SideCount = 2;
    private const float ScreenMargin = 16f;
    private const float PanelGap = 16f;
    private const float SetupPanelRightEdge = 336f;
    private const float DeckPanelWidth = 280f;
    private const float DeckHeaderHeight = 46f;
    private const float DeckViewportVerticalChrome = 4f;
    private const float DeckRowHeight = 44f;

    private static readonly Color32 PanelFill = new Color32(22, 26, 33, 244);
    private static readonly Color32 PanelBorder = new Color32(66, 76, 94, 255);
    private static readonly Color32 HeaderFill = new Color32(18, 21, 27, 255);
    private static readonly Color32 RowFill = new Color32(32, 37, 46, 255);
    private static readonly Color32 RowSelectedFill = new Color32(44, 52, 66, 255);
    private static readonly Color32 RowBorder = new Color32(62, 72, 88, 255);
    private static readonly Color32 RowSelectedBorder = new Color32(255, 192, 0, 255);
    private static readonly Color32 ManaFill = new Color32(24, 106, 214, 255);
    private static readonly Color32 ManaBorder = new Color32(106, 190, 255, 255);
    private static readonly Color32 MutedText = new Color32(170, 178, 194, 255);

    [SerializeField] private GameBootstrap _bootstrap;
    [SerializeField] private GridManager _gridManager;
    [SerializeField] private CameraRig _cameraRig;
    [SerializeField] private InteractableUI _back;
    [SerializeField] private InteractableUI _onlineButton;
    [SerializeField] private InteractableUI _localButton;
    [SerializeField] private TMP_Dropdown _mapDropdown;
    [SerializeField] private RangeSlider _timeRange;
    [SerializeField] private TMP_Text _timeText;
    [SerializeField] private TeamRow[] _teamRows;
    [SerializeField] private InteractableUI _startButton;
    [SerializeField] private UIPalette _uiPalette;
    [SerializeField] private GameObject _teamListsPanel;
    [SerializeField] private TeamListSlot[] _teamListSlots;
    [SerializeField] private int _teamListColumnCapacity = 4;
    [SerializeField] private int _teamListMainColumns = 2;
    [SerializeField] private SquarePortrait _unitCardPrefab;

    private static bool _online;
    private static string _mapId;
    private static int _lowSteps = 2;
    private static int _highSteps = 4;
    private static int _localSteps = 2;
    private static readonly string[] _teamIds = new string[SideCount];

    private readonly List<GridDefinition> _maps = new();
    private readonly List<SavedTeam> _validTeams = new();
    private readonly Vector3[] _previewCorners = new Vector3[4];
    private DeckSlotView[] _deckSlots;
    private TMP_FontAsset _font;
    private TooltipStack _tooltipStack;
    private GameObject _cardPreviewHost;
    private CardItemView _cardPreview;
    private int _previewSeat = -1;
    private string _previewUnitId;
    private float _lastCanvasHeight = -1f;
    private bool _startReady;

    private GridDefinition Map => _mapId != null && IdRegistry<GridDefinition>.TryGet(_mapId, out var map) ? map : null;
    private int ShownRows => Map == null ? 0 : _online ? 1 : SideCount;

    private void Start()
    {
        _bootstrap.RegisterContent();
        _back.OnClickCompleted += () => SceneManager.LoadScene(SceneNames.MainMenu);
        _onlineButton.OnClickCompleted += () => SetOnline(true);
        _localButton.OnClickCompleted += () => SetOnline(false);
        _mapDropdown.onValueChanged.AddListener(SelectMap);
        _timeRange.Changed += SetTime;
        for (var i = 0; i < _teamRows.Length; i++)
        {
            var seat = i;
            _teamRows[i].Dropdown.onValueChanged.AddListener(index => SelectTeam(seat, index));
        }

        ResolveFont();
        _tooltipStack = FindAnyObjectByType<TooltipStack>(FindObjectsInactive.Include);
        InitializeDeckSlots();
        BuildCardPreviewHost();

        _startButton.OnClickCompleted += StartMatch;
        ApplyTimeMode();
        RefreshMaps();
    }

    private void OnDestroy()
    {
        CloseKeywordTooltip();
        if (_cardPreview != null && _cardPreview.Button != null)
        {
            _cardPreview.Button.OnClickCompleted -= OnCardPreviewClicked;
        }
    }

    private void Update()
    {
        if (_tooltipStack != null && _tooltipStack.IsOpenFor(this) && WasPointerPressedThisFrame() && TryGetPointerPosition(out var pointerPos))
        {
            if (!IsPointerInsideTooltipSource(pointerPos))
            {
                CloseKeywordTooltip();
            }
        }

        var canvasHeight = ResolveCanvasHeight();
        if (Mathf.Abs(canvasHeight - _lastCanvasHeight) > 0.5f)
        {
            _lastCanvasHeight = canvasHeight;
            UpdateAllDeckSlotHeights(false);
        }

        if (_cardPreviewHost != null && _cardPreviewHost.activeSelf)
        {
            PositionCardPreview();
        }
    }

    private void SetOnline(bool online)
    {
        if (online == _online) return;
        _online = online;
        ClearCardPreview();
        ApplyTimeMode();
        RefreshMaps();
    }

    private void SelectMap(int index)
    {
        _mapId = _maps[index].Id;
        ClearCardPreview();
        RefreshTeams();
    }

    private void ApplyTimeMode()
    {
        _timeRange.Single = !_online;
        if (_online) _timeRange.SetValues(_lowSteps, _highSteps);
        else _timeRange.SetValues(_localSteps, _localSteps);
        ShowTime();
    }

    private void SetTime()
    {
        if (_online)
        {
            _lowSteps = _timeRange.Low;
            _highSteps = _timeRange.High;
        }
        else
        {
            _localSteps = _timeRange.High;
        }
        ShowTime();
    }

    private void ShowTime()
    {
        if (!_online)
        {
            _timeText.text = $"{_localSteps * MinutesPerStep} min";
            return;
        }
        var low = _lowSteps * MinutesPerStep;
        var high = _highSteps * MinutesPerStep;
        _timeText.text = low == high ? $"{low} min" : $"{low}–{high} min";
    }

    private void SelectTeam(int seat, int index)
    {
        if (index == _validTeams.Count)
        {
            CreateTeam();
            return;
        }
        _teamIds[seat] = index >= 0 && index < _validTeams.Count ? _validTeams[index].Id : null;
        if (_previewSeat == seat) ClearCardPreview();
        RefreshTeamLists();
        RefreshStart();
        ShowBoard();
    }

    private void RefreshMaps()
    {
        Tint(_onlineButton, _online);
        Tint(_localButton, !_online);
        _maps.Clear();
        foreach (var map in IdRegistry<GridDefinition>.All)
            if (!_online || map.Format == MatchFormat.OneVsOne) _maps.Add(map);
        _maps.Sort(CompareMaps);
        if (_maps.FindIndex(map => map.Id == _mapId) < 0) _mapId = _maps.Count > 0 ? _maps[0].Id : null;
        _mapDropdown.ClearOptions();
        _mapDropdown.AddOptions(_maps.ConvertAll(map => $"{DisplayNames.Of(map)} · {map.Format.Label()}"));
        _mapDropdown.SetValueWithoutNotify(_maps.FindIndex(map => map.Id == _mapId));
        RefreshTeams();
    }

    private static int CompareMaps(GridDefinition a, GridDefinition b)
    {
        if (a.Format != b.Format) return a.Format.CompareTo(b.Format);
        if (a.Size != b.Size) return a.Size.CompareTo(b.Size);
        return string.Compare(DisplayNames.Of(a), DisplayNames.Of(b), StringComparison.Ordinal);
    }

    private void RefreshTeams()
    {
        LoadValidTeams();
        RefreshTeamRows();
        RefreshTeamLists();
        RefreshStart();
        ShowBoard();
    }

    private void ShowBoard()
    {
        var map = Map;
        if (map == null) return;
        if (!_gridManager.IsGameStarted)
        {
            _gridManager.StartGame(map, PreviewSeeds());
            return;
        }
        _gridManager.Restart(map, PreviewSeeds());
    }

    private List<Command> PreviewSeeds()
    {
        var seeds = new List<Command>();
        var map = Map;
        for (var seat = 1; seat <= map.PlayerCount; seat++)
        {
            var side = map.SideOf(seat);
            if (side > ShownRows) continue;
            var team = _validTeams.Find(saved => saved.Id == _teamIds[side - 1]);
            if (team == null) continue;
            seeds.Add(new LoadTeamCommand(seat, team.ForSeat(seat)));
        }
        seeds.Add(new SpawnTeamsCommand());
        return seeds;
    }

    private void LoadValidTeams()
    {
        _validTeams.Clear();
        var map = Map;
        if (map == null) return;
        foreach (var id in JsonHandler.Ids())
        {
            var team = JsonHandler.LoadData<SavedTeam>(id);
            if (team.Validate(map) == null) _validTeams.Add(team);
        }
        _validTeams.Sort((a, b) => string.Compare(a.Id, b.Id, StringComparison.OrdinalIgnoreCase));
    }

    private void RefreshTeamRows()
    {
        var options = _validTeams.ConvertAll(team => team.Id);
        options.Add(TeamBuilder.NewTeamOption);
        for (var i = 0; i < _teamRows.Length; i++)
        {
            var row = _teamRows[i];
            var shown = i < ShownRows;
            row.Root.SetActive(shown);
            if (!shown) continue;
            row.Label.text = _online ? "Team" : $"Player {i + 1}";
            row.Label.color = Color.white;
            if (row.ColorMark != null) row.ColorMark.color = SideColor(i);
            row.Dropdown.ClearOptions();
            row.Dropdown.AddOptions(options);
            var index = _validTeams.FindIndex(team => team.Id == _teamIds[i]);
            if (index < 0) _teamIds[i] = null;
            row.Dropdown.SetValueWithoutNotify(index);
        }
    }

    private void InitializeDeckSlots()
    {
        if (_teamListSlots == null) return;
        _deckSlots = new DeckSlotView[_teamListSlots.Length];
        for (var i = 0; i < _teamListSlots.Length; i++)
        {
            var slot = _teamListSlots[i];
            if (slot.OverflowPanel != null) slot.OverflowPanel.SetActive(false);
            if (slot.ExpandButton != null) slot.ExpandButton.gameObject.SetActive(false);
            if (slot.Container != null) slot.Container.gameObject.SetActive(false);
            if (slot.Root == null) continue;

            var rootRect = (RectTransform)slot.Root.transform;
            var view = BuildDeckSlotView(rootRect);
            _deckSlots[i] = view;
            ApplyDeckSlotAnchor(view, i);
            rootRect.sizeDelta = new Vector2(DeckPanelWidth, DeckHeaderHeight + DeckViewportVerticalChrome);
        }
    }

    private DeckSlotView BuildDeckSlotView(RectTransform parent)
    {
        var panelObj = new GameObject("DeckListPanel", typeof(RectTransform), typeof(CanvasRenderer), typeof(UISdfGraphic));
        var panelRect = (RectTransform)panelObj.transform;
        panelRect.SetParent(parent, false);
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;

        var panelGraphic = panelObj.GetComponent<UISdfGraphic>();
        panelGraphic.Configure(PanelFill, PanelBorder, 1.5f);
        panelGraphic.raycastTarget = true;

        var headerObj = new GameObject("Header", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var headerRect = (RectTransform)headerObj.transform;
        headerRect.SetParent(panelRect, false);
        headerRect.anchorMin = new Vector2(0f, 1f);
        headerRect.anchorMax = new Vector2(1f, 1f);
        headerRect.pivot = new Vector2(0.5f, 1f);
        headerRect.anchoredPosition = Vector2.zero;
        headerRect.sizeDelta = new Vector2(0f, DeckHeaderHeight);
        var headerImg = headerObj.GetComponent<Image>();
        headerImg.color = HeaderFill;
        headerImg.raycastTarget = false;

        var accentObj = new GameObject("Accent", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var accentRect = (RectTransform)accentObj.transform;
        accentRect.SetParent(headerRect, false);
        accentRect.anchorMin = new Vector2(0f, 0f);
        accentRect.anchorMax = new Vector2(0f, 1f);
        accentRect.pivot = new Vector2(0f, 0.5f);
        accentRect.anchoredPosition = Vector2.zero;
        accentRect.sizeDelta = new Vector2(5f, 0f);
        var accentImg = accentObj.GetComponent<Image>();
        accentImg.color = Color.white;
        accentImg.raycastTarget = false;

        var titleObj = new GameObject("Title", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        var titleRect = (RectTransform)titleObj.transform;
        titleRect.SetParent(headerRect, false);
        titleRect.anchorMin = Vector2.zero;
        titleRect.anchorMax = Vector2.one;
        titleRect.offsetMin = new Vector2(14f, 0f);
        titleRect.offsetMax = new Vector2(-78f, 0f);
        var titleText = titleObj.GetComponent<TextMeshProUGUI>();
        if (_font != null) titleText.font = _font;
        titleText.fontSize = 20f;
        titleText.fontStyle = FontStyles.Bold;
        titleText.color = Color.white;
        titleText.alignment = TextAlignmentOptions.MidlineLeft;
        titleText.overflowMode = TextOverflowModes.Ellipsis;
        titleText.textWrappingMode = TextWrappingModes.NoWrap;
        titleText.raycastTarget = false;

        var countObj = new GameObject("Count", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        var countRect = (RectTransform)countObj.transform;
        countRect.SetParent(headerRect, false);
        countRect.anchorMin = new Vector2(1f, 0f);
        countRect.anchorMax = new Vector2(1f, 1f);
        countRect.pivot = new Vector2(1f, 0.5f);
        countRect.anchoredPosition = new Vector2(-12f, 0f);
        countRect.sizeDelta = new Vector2(64f, 0f);
        var countText = countObj.GetComponent<TextMeshProUGUI>();
        if (_font != null) countText.font = _font;
        countText.fontSize = 18f;
        countText.fontStyle = FontStyles.Bold;
        countText.color = MutedText;
        countText.alignment = TextAlignmentOptions.MidlineRight;
        countText.textWrappingMode = TextWrappingModes.NoWrap;
        countText.raycastTarget = false;

        var scrollObj = new GameObject("Scroll", typeof(RectTransform), typeof(RectMask2D), typeof(ScrollRect), typeof(CanvasRenderer), typeof(Image));
        var scrollRectTransform = (RectTransform)scrollObj.transform;
        scrollRectTransform.SetParent(panelRect, false);
        scrollRectTransform.anchorMin = Vector2.zero;
        scrollRectTransform.anchorMax = Vector2.one;
        scrollRectTransform.offsetMin = new Vector2(2f, 2f);
        scrollRectTransform.offsetMax = new Vector2(-2f, -(DeckHeaderHeight + 2f));
        var scrollBg = scrollObj.GetComponent<Image>();
        scrollBg.color = new Color32(0, 0, 0, 0);
        scrollBg.raycastTarget = true;

        var contentObj = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        var contentRect = (RectTransform)contentObj.transform;
        contentRect.SetParent(scrollRectTransform, false);
        contentRect.anchorMin = new Vector2(0f, 1f);
        contentRect.anchorMax = new Vector2(1f, 1f);
        contentRect.pivot = new Vector2(0.5f, 1f);
        contentRect.anchoredPosition = Vector2.zero;
        contentRect.sizeDelta = Vector2.zero;

        var contentLayout = contentObj.GetComponent<VerticalLayoutGroup>();
        contentLayout.padding = new RectOffset(8, 8, 8, 8);
        contentLayout.spacing = 6f;
        contentLayout.childAlignment = TextAnchor.UpperCenter;
        contentLayout.childControlWidth = true;
        contentLayout.childControlHeight = true;
        contentLayout.childForceExpandWidth = true;
        contentLayout.childForceExpandHeight = false;

        var contentFitter = contentObj.GetComponent<ContentSizeFitter>();
        contentFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        contentFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var scroll = scrollObj.GetComponent<ScrollRect>();
        scroll.content = contentRect;
        scroll.viewport = scrollRectTransform;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.scrollSensitivity = 40f;
        scroll.movementType = ScrollRect.MovementType.Clamped;

        return new DeckSlotView
        {
            RootRect = parent,
            HeaderAccent = accentImg,
            HeaderTitle = titleText,
            HeaderCount = countText,
            Scroll = scroll,
            Content = contentRect
        };
    }

    private void RefreshTeamLists()
    {
        if (_teamListsPanel == null || _teamListSlots == null || _deckSlots == null) return;
        var map = Map;
        var shownRows = ShownRows;
        var anyShown = false;

        for (var i = 0; i < _teamListSlots.Length; i++)
        {
            var slot = _teamListSlots[i];
            var view = _deckSlots[i];
            var team = i < shownRows ? _validTeams.Find(saved => saved.Id == _teamIds[i]) : null;
            var shown = team != null && view != null;
            if (slot.Root != null) slot.Root.SetActive(shown);
            if (!shown)
            {
                if (_previewSeat == i) ClearCardPreview();
                continue;
            }

            anyShown = true;
            ApplyDeckSlotAnchor(view, i);

            view.HeaderAccent.color = SideColor(i);
            view.HeaderTitle.text = team.Id;
            var totalCards = team.Units != null ? team.Units.Count : 0;
            view.HeaderCount.text = map != null && map.DeckSize > 0
                ? $"{totalCards}/{map.DeckSize}"
                : totalCards.ToString();

            RebuildDeckSlotRows(view, i, team);
        }

        _teamListsPanel.SetActive(anyShown);
        _lastCanvasHeight = ResolveCanvasHeight();
        if (anyShown) UpdateAllDeckSlotHeights(true);
        if (!anyShown) ClearCardPreview();
        else RefreshCardPreview();
    }

    private bool IsRightAlignedSlot(int seatIndex)
    {
        return !_online && seatIndex == 1;
    }

    private void ApplyDeckSlotAnchor(DeckSlotView view, int seatIndex)
    {
        if (view == null || view.RootRect == null) return;
        if (IsRightAlignedSlot(seatIndex))
        {
            view.RootRect.anchorMin = new Vector2(1f, 1f);
            view.RootRect.anchorMax = new Vector2(1f, 1f);
            view.RootRect.pivot = new Vector2(1f, 1f);
            view.RootRect.anchoredPosition = new Vector2(-ScreenMargin, -ScreenMargin);
            return;
        }

        view.RootRect.anchorMin = new Vector2(0f, 1f);
        view.RootRect.anchorMax = new Vector2(0f, 1f);
        view.RootRect.pivot = new Vector2(0f, 1f);
        view.RootRect.anchoredPosition = new Vector2(SetupPanelRightEdge + PanelGap, -ScreenMargin);
    }

    private void UpdateAllDeckSlotHeights(bool resetScroll)
    {
        if (_deckSlots == null) return;
        for (var i = 0; i < _deckSlots.Length; i++)
        {
            var view = _deckSlots[i];
            if (view == null || view.RootRect == null || !view.RootRect.gameObject.activeInHierarchy) continue;
            UpdateDeckSlotHeight(view, resetScroll);
        }
    }

    private void UpdateDeckSlotHeight(DeckSlotView view, bool resetScroll)
    {
        if (view == null || view.RootRect == null || view.Content == null) return;
        LayoutRebuilder.ForceRebuildLayoutImmediate(view.Content);
        var contentHeight = LayoutUtility.GetPreferredHeight(view.Content);
        var chromeHeight = DeckHeaderHeight + DeckViewportVerticalChrome;
        var desiredHeight = chromeHeight + contentHeight;
        var maxHeight = Mathf.Max(chromeHeight, ResolveCanvasHeight() - ScreenMargin * 2f);
        var panelHeight = Mathf.Min(desiredHeight, maxHeight);
        view.RootRect.sizeDelta = new Vector2(DeckPanelWidth, panelHeight);
        var needsScroll = desiredHeight > maxHeight + 0.5f;
        if (view.Scroll != null)
        {
            view.Scroll.vertical = needsScroll;
            if (resetScroll || !needsScroll)
            {
                view.Scroll.verticalNormalizedPosition = 1f;
            }
        }
    }

    private float ResolveCanvasHeight()
    {
        if (_teamListsPanel != null && _teamListsPanel.activeInHierarchy)
        {
            var parentRect = _teamListsPanel.transform as RectTransform;
            if (parentRect != null && parentRect.rect.height > 0f) return parentRect.rect.height;
        }
        var canvas = ResolveCanvas();
        if (canvas != null)
        {
            var canvasRect = canvas.transform as RectTransform;
            if (canvasRect != null && canvasRect.rect.height > 0f) return canvasRect.rect.height;
            var scale = canvas.scaleFactor > 0f ? canvas.scaleFactor : 1f;
            return Screen.height / scale;
        }
        return Screen.height;
    }

    private void RebuildDeckSlotRows(DeckSlotView view, int seatIndex, SavedTeam team)
    {
        for (var i = 0; i < view.Rows.Count; i++)
        {
            if (view.Rows[i].Root == null) continue;
            view.Rows[i].Root.SetActive(false);
            view.Rows[i].Root.transform.SetParent(null, false);
            Destroy(view.Rows[i].Root);
        }
        view.Rows.Clear();

        var grouped = new Dictionary<string, int>(StringComparer.Ordinal);
        if (team.Units != null)
        {
            for (var i = 0; i < team.Units.Count; i++)
            {
                var id = team.Units[i].UnitId;
                grouped[id] = grouped.GetValueOrDefault(id, 0) + 1;
            }
        }

        var entries = new List<(EntityConfig Config, int Count)>();
        foreach (var pair in grouped)
        {
            if (IdRegistry<EntityConfig>.TryGet(pair.Key, out var config))
            {
                entries.Add((config, pair.Value));
            }
        }
        entries.Sort((a, b) => a.Config.Cost != b.Config.Cost
            ? a.Config.Cost.CompareTo(b.Config.Cost)
            : string.Compare(DisplayNames.Of(a.Config), DisplayNames.Of(b.Config), StringComparison.Ordinal));

        var previewStillPresent = false;
        for (var i = 0; i < entries.Count; i++)
        {
            var (config, count) = entries[i];
            if (_previewSeat == seatIndex && _previewUnitId == config.Id) previewStillPresent = true;
            var row = CreateDeckRow(view.Content, seatIndex, config, count);
            view.Rows.Add(row);
        }

        if (_previewSeat == seatIndex && !previewStillPresent)
        {
            ClearCardPreview();
        }

        LayoutRebuilder.ForceRebuildLayoutImmediate(view.Content);
    }

    private DeckRowView CreateDeckRow(RectTransform parent, int seatIndex, EntityConfig config, int count)
    {
        var isSelected = _previewSeat == seatIndex && _previewUnitId == config.Id;
        var rowObj = new GameObject(
            $"DeckRow_{config.Id}",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(UISdfGraphic),
            typeof(HorizontalLayoutGroup),
            typeof(LayoutElement),
            typeof(InteractableUI));
        rowObj.transform.SetParent(parent, false);

        var rowElem = rowObj.GetComponent<LayoutElement>();
        rowElem.minHeight = DeckRowHeight;
        rowElem.preferredHeight = DeckRowHeight;

        var bg = rowObj.GetComponent<UISdfGraphic>();
        bg.Configure(isSelected ? RowSelectedFill : RowFill, isSelected ? RowSelectedBorder : RowBorder, 1.5f);
        bg.raycastTarget = true;

        var layout = rowObj.GetComponent<HorizontalLayoutGroup>();
        layout.padding = new RectOffset(8, 8, 4, 4);
        layout.spacing = 8f;
        layout.childAlignment = TextAnchor.MiddleLeft;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        var manaSlot = new GameObject("Mana", typeof(RectTransform), typeof(LayoutElement));
        manaSlot.transform.SetParent(rowObj.transform, false);
        var manaElem = manaSlot.GetComponent<LayoutElement>();
        manaElem.minWidth = 30f;
        manaElem.preferredWidth = 30f;
        manaElem.minHeight = 30f;
        manaElem.preferredHeight = 30f;

        var diamondObj = new GameObject("Diamond", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(UnityEngine.UI.Outline));
        var diamondRect = (RectTransform)diamondObj.transform;
        diamondRect.SetParent(manaSlot.transform, false);
        diamondRect.anchorMin = new Vector2(0.5f, 0.5f);
        diamondRect.anchorMax = new Vector2(0.5f, 0.5f);
        diamondRect.pivot = new Vector2(0.5f, 0.5f);
        diamondRect.anchoredPosition = Vector2.zero;
        diamondRect.sizeDelta = new Vector2(20f, 20f);
        diamondRect.localRotation = Quaternion.Euler(0f, 0f, 45f);
        var diamondImg = diamondObj.GetComponent<Image>();
        diamondImg.color = ManaFill;
        diamondImg.raycastTarget = false;
        var diamondOutline = diamondObj.GetComponent<UnityEngine.UI.Outline>();
        diamondOutline.effectColor = ManaBorder;
        diamondOutline.effectDistance = new Vector2(2f, -2f);

        var manaTextObj = new GameObject("Cost", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        var manaTextRect = (RectTransform)manaTextObj.transform;
        manaTextRect.SetParent(manaSlot.transform, false);
        manaTextRect.anchorMin = Vector2.zero;
        manaTextRect.anchorMax = Vector2.one;
        manaTextRect.offsetMin = Vector2.zero;
        manaTextRect.offsetMax = Vector2.zero;
        var manaText = manaTextObj.GetComponent<TextMeshProUGUI>();
        if (_font != null) manaText.font = _font;
        manaText.text = config.Cost.ToString();
        manaText.fontSize = 17f;
        manaText.fontStyle = FontStyles.Bold;
        manaText.color = Color.white;
        manaText.alignment = TextAlignmentOptions.Center;
        manaText.raycastTarget = false;

        var nameObj = new GameObject("Name", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI), typeof(LayoutElement));
        nameObj.transform.SetParent(rowObj.transform, false);
        var nameElem = nameObj.GetComponent<LayoutElement>();
        nameElem.flexibleWidth = 1f;
        nameElem.minWidth = 64f;
        nameElem.preferredHeight = 32f;
        var nameText = nameObj.GetComponent<TextMeshProUGUI>();
        if (_font != null) nameText.font = _font;
        nameText.text = DisplayNames.Of(config);
        nameText.fontSize = 20f;
        nameText.color = Color.white;
        nameText.alignment = TextAlignmentOptions.MidlineLeft;
        nameText.overflowMode = TextOverflowModes.Ellipsis;
        nameText.textWrappingMode = TextWrappingModes.NoWrap;
        nameText.raycastTarget = false;

        var countObj = new GameObject("Amount", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI), typeof(LayoutElement));
        countObj.transform.SetParent(rowObj.transform, false);
        var countElem = countObj.GetComponent<LayoutElement>();
        countElem.minWidth = 34f;
        countElem.preferredWidth = 34f;
        countElem.preferredHeight = 32f;
        var countText = countObj.GetComponent<TextMeshProUGUI>();
        if (_font != null) countText.font = _font;
        countText.text = $"x{count}";
        countText.fontSize = 18f;
        countText.fontStyle = FontStyles.Bold;
        countText.color = MutedText;
        countText.alignment = TextAlignmentOptions.Center;
        countText.textWrappingMode = TextWrappingModes.NoWrap;
        countText.raycastTarget = false;

        var unitId = config.Id;
        var rowButton = rowObj.GetComponent<InteractableUI>();
        rowButton.HoldTime = float.PositiveInfinity;
        rowButton.OnClickCompleted += () => OnDeckRowClicked(seatIndex, unitId);

        return new DeckRowView
        {
            SeatIndex = seatIndex,
            UnitId = unitId,
            Root = rowObj,
            Background = bg
        };
    }

    private void OnDeckRowClicked(int seatIndex, string unitId)
    {
        CloseKeywordTooltip();
        if (_previewSeat == seatIndex && _previewUnitId == unitId)
        {
            _previewSeat = -1;
            _previewUnitId = null;
        }
        else
        {
            _previewSeat = seatIndex;
            _previewUnitId = unitId;
        }
        UpdateDeckRowSelectionVisuals();
        RefreshCardPreview();
    }

    private void ClearCardPreview()
    {
        CloseKeywordTooltip();
        _previewSeat = -1;
        _previewUnitId = null;
        UpdateDeckRowSelectionVisuals();
        if (_cardPreview != null) _cardPreview.SetSpinningPortrait(false);
        if (_cardPreviewHost != null) _cardPreviewHost.SetActive(false);
    }

    private void UpdateDeckRowSelectionVisuals()
    {
        if (_deckSlots == null) return;
        for (var s = 0; s < _deckSlots.Length; s++)
        {
            var slot = _deckSlots[s];
            if (slot == null) continue;
            for (var i = 0; i < slot.Rows.Count; i++)
            {
                var row = slot.Rows[i];
                var isSelected = row.SeatIndex == _previewSeat && row.UnitId == _previewUnitId;
                if (row.Background != null)
                {
                    row.Background.FillColor = isSelected ? RowSelectedFill : RowFill;
                    row.Background.BorderColor = isSelected ? RowSelectedBorder : RowBorder;
                }
            }
        }
    }

    private void BuildCardPreviewHost()
    {
        var canvas = ResolveCanvas();
        if (canvas == null) return;

        _cardPreviewHost = new GameObject("MenuCardPreview", typeof(RectTransform));
        var hostRect = (RectTransform)_cardPreviewHost.transform;
        hostRect.SetParent(canvas.transform, false);
        hostRect.anchorMin = new Vector2(0f, 1f);
        hostRect.anchorMax = new Vector2(0f, 1f);
        hostRect.pivot = new Vector2(0f, 1f);
        hostRect.anchoredPosition = new Vector2(SetupPanelRightEdge + DeckPanelWidth + PanelGap * 2f, -ScreenMargin);
        hostRect.sizeDelta = new Vector2(CardItemView.CardWidth, CardItemView.RestingPeekHeight);

        if (_tooltipStack != null && _tooltipStack.transform.parent == canvas.transform)
        {
            hostRect.SetSiblingIndex(Mathf.Max(0, _tooltipStack.transform.GetSiblingIndex()));
        }
        else
        {
            hostRect.SetAsLastSibling();
        }

        _cardPreview = CardItemView.Create(hostRect, _font, _unitCardPrefab, CardItemView.DefaultPortraitSize);
        _cardPreview.RootRect.anchorMin = new Vector2(0f, 1f);
        _cardPreview.RootRect.anchorMax = new Vector2(0f, 1f);
        _cardPreview.RootRect.pivot = new Vector2(0f, 1f);
        _cardPreview.RootRect.anchoredPosition = Vector2.zero;
        _cardPreview.Button.OnClickCompleted += OnCardPreviewClicked;
        _cardPreviewHost.SetActive(false);
    }

    private void RefreshCardPreview()
    {
        if (_cardPreviewHost == null || _cardPreview == null) return;
        if (_previewSeat < 0 || string.IsNullOrEmpty(_previewUnitId) || !IdRegistry<EntityConfig>.TryGet(_previewUnitId, out _))
        {
            _cardPreview.SetSpinningPortrait(false);
            _cardPreviewHost.SetActive(false);
            return;
        }

        _cardPreviewHost.SetActive(true);
        var state = _gridManager != null && _gridManager.IsGameStarted ? _gridManager.GridState : null;
        _cardPreview.BindUnit(_previewUnitId, state, SideColor(_previewSeat));
        _cardPreview.FitSlotToFullHeight();
        _cardPreview.SetVisualState(playable: false, selected: false, mulliganReplace: false, hidden: false);
        _cardPreview.SetSpinningPortrait(true);
        var hostRect = (RectTransform)_cardPreviewHost.transform;
        hostRect.sizeDelta = new Vector2(CardItemView.CardWidth, _cardPreview.FullHeight);
        PositionCardPreview();
    }

    private void PositionCardPreview()
    {
        if (_cardPreviewHost == null || _cardPreview == null || _deckSlots == null) return;
        var canvas = ResolveCanvas();
        var scale = canvas != null ? canvas.scaleFactor : 1f;
        var margin = ScreenMargin * scale;
        var gap = PanelGap * 0.5f * scale;
        var previewWidth = CardItemView.CardWidth * scale;
        var previewHeight = _cardPreview.FullHeight * scale;

        var leftX = (SetupPanelRightEdge + PanelGap + DeckPanelWidth) * scale + gap;
        if (_previewSeat >= 0 && _previewSeat < _deckSlots.Length)
        {
            var activeSlot = _deckSlots[_previewSeat];
            if (activeSlot != null && activeSlot.RootRect != null && activeSlot.RootRect.gameObject.activeInHierarchy)
            {
                activeSlot.RootRect.GetWorldCorners(_previewCorners);
                if (IsRightAlignedSlot(_previewSeat))
                {
                    leftX = _previewCorners[0].x - gap - previewWidth;
                }
                else
                {
                    leftX = _previewCorners[2].x + gap;
                }
            }
        }

        leftX = Mathf.Clamp(leftX, margin, Mathf.Max(margin, Screen.width - previewWidth - margin));

        var topY = Screen.height - margin;
        if (_previewSeat >= 0 && _previewSeat < _deckSlots.Length && _deckSlots[_previewSeat] != null)
        {
            var rows = _deckSlots[_previewSeat].Rows;
            for (var i = 0; i < rows.Count; i++)
            {
                if (rows[i].UnitId != _previewUnitId || rows[i].Root == null) continue;
                var rowRect = (RectTransform)rows[i].Root.transform;
                rowRect.GetWorldCorners(_previewCorners);
                var rowTop = _previewCorners[1].y;
                var rowBottom = _previewCorners[0].y;
                topY = rowTop;
                if (topY - previewHeight < margin)
                {
                    topY = rowBottom + previewHeight;
                }
                break;
            }
        }

        var maxTop = Screen.height - margin;
        var minTop = Mathf.Min(maxTop, previewHeight + margin);
        topY = Mathf.Clamp(topY, minTop, maxTop);

        var hostRect = (RectTransform)_cardPreviewHost.transform;
        hostRect.position = new Vector3(leftX, topY, hostRect.position.z);
    }

    private void OnCardPreviewClicked()
    {
        if (_cardPreview == null || !TryGetPointerPosition(out var pointerPos)) return;
        if (!_cardPreview.TryGetKeywordAt(pointerPos, out var content, out var bounds))
        {
            CloseKeywordTooltip();
            return;
        }
        if (_tooltipStack == null) _tooltipStack = FindAnyObjectByType<TooltipStack>(FindObjectsInactive.Include);
        if (_tooltipStack == null) return;
        var side = IsRightAlignedSlot(_previewSeat) ? TooltipSide.Left : TooltipSide.Right;
        _tooltipStack.OpenRoot(this, content, _cardPreview.VisualRect, bounds, side);
    }

    private void CloseKeywordTooltip()
    {
        if (_tooltipStack != null) _tooltipStack.Close(this);
    }

    private bool IsPointerInsideTooltipSource(Vector2 pointerPos)
    {
        if (_tooltipStack.ContainsPoint(pointerPos)) return true;
        if (_cardPreviewHost != null
            && _cardPreviewHost.activeInHierarchy
            && _cardPreview != null
            && RectTransformUtility.RectangleContainsScreenPoint(_cardPreview.VisualRect, pointerPos, null))
        {
            return true;
        }
        return false;
    }

    private Canvas ResolveCanvas()
    {
        if (_teamListsPanel != null)
        {
            var canvas = _teamListsPanel.GetComponentInParent<Canvas>();
            if (canvas != null) return canvas.rootCanvas;
        }
        return FindAnyObjectByType<Canvas>();
    }

    private void ResolveFont()
    {
        if (_timeText != null && _timeText.font != null)
        {
            _font = _timeText.font;
            return;
        }
        var canvas = ResolveCanvas();
        if (canvas != null)
        {
            var existing = canvas.GetComponentInChildren<TMP_Text>(true);
            if (existing != null && existing.font != null)
            {
                _font = existing.font;
                return;
            }
        }
        _font = TMP_Settings.defaultFontAsset;
    }

    private static bool TryGetPointerPosition(out Vector2 position)
    {
        if (Mouse.current != null)
        {
            position = Mouse.current.position.ReadValue();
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
        if (Mouse.current != null) return Mouse.current.leftButton.wasPressedThisFrame;
        return Pointer.current != null && Pointer.current.press.wasPressedThisFrame;
    }

    private Color SideColor(int seatIndex)
    {
        if (_uiPalette == null) return Color.white;
        return _uiPalette.TeamColorForSide(seatIndex + 1, 1);
    }

    private void RefreshStart()
    {
        var ready = ShownRows > 0;
        for (var i = 0; i < ShownRows; i++)
            if (_teamIds[i] == null) ready = false;
        _startReady = ready;
        Tint(_startButton, ready);
    }

    private void Tint(InteractableUI button, bool selected)
    {
        button.GetComponentInChildren<TMP_Text>().color = selected ? _uiPalette.SelectedText : _uiPalette.UnselectedText;
    }

    private void CreateTeam()
    {
        if (Map == null) return;
        TeamBuilder.OpenFor(_mapId, true);
    }

    private void StartMatch()
    {
        if (!_startReady) return;
        var teamIds = new List<string>();
        for (var i = 0; i < ShownRows; i++) teamIds.Add(_teamIds[i]);
        var low = _online ? _lowSteps : _localSteps;
        var high = _online ? _highSteps : _localSteps;
        var range = new TimeRange(low * MinutesPerStep * MsPerMinute, high * MinutesPerStep * MsPerMinute);
        MatchRequest.Current = new MatchRequest(_mapId, teamIds, range, _online);
        MatchRequest.Current.Remember();
        _cameraRig.HandOff();
        SceneManager.LoadScene(SceneNames.Game);
    }
}
