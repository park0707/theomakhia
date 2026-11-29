using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Godot;
using SeedOfDivinity.Core.Civilization;
using SeedOfDivinity.Core.Deterministic;
using SeedOfDivinity.Core.Setup;

namespace SeedOfDivinity.Game.Scripts;

public partial class MainMenu
{
    private enum SetupTab
    {
        DivinityAndName = 0,
        Species = 1,
        WorldRules = 2
    }

    private readonly NewGameConfig _newGameConfig = new();
    private readonly List<GodCatalogEntry> _godCatalog = NewGameSetupCatalog.CreateDefaultGodCatalog();
    private readonly List<SpeciesCatalogEntry> _speciesCatalog = NewGameSetupCatalog.CreateDefaultSpeciesCatalog();
    private readonly DeterministicRng _setupRng = new((ulong)DateTime.UtcNow.Ticks);

    private SetupTab _activeSetupTab = SetupTab.DivinityAndName;
    private UnlockFilterMode _godFilterMode = UnlockFilterMode.All;
    private CatalogSortMode _godSortMode = CatalogSortMode.DefaultOrder;
    private UnlockFilterMode _speciesFilterMode = UnlockFilterMode.All;
    private CatalogSortMode _speciesSortMode = CatalogSortMode.DefaultOrder;

    private string _inspectedGodId = "god_war";
    private SpeciesType _inspectedSpecies = SpeciesType.Human;
    private bool _isSyncingSetupUi;

    // 최상위 세계 창조 오버레이 컨테이너 및 공통 헤더/탭/푸터
    private ColorRect? _newGameSetupBackdrop;
    private Button? _btnSetupBackToMenu;
    private Label? _setupTitleLabel;
    private Button? _btnTabDivinity;
    private Button? _btnTabSpecies;
    private Button? _btnTabWorld;

    private Control? _tabViewDivinity;
    private Control? _tabViewSpecies;
    private Control? _tabViewWorld;

    private Label? _setupFooterSummaryLabel;
    private Button? _btnSetupAllRandom;
    private Button? _btnSetupStartGame;

    // 탭 1: 신격 및 진명 컨트롤
    private Label? _trueNameTitleLabel;
    private LineEdit? _trueNameInput;
    private Button? _btnRandomTrueName;
    private Button? _btnRandomDivinityTab;
    private Label? _godFilterLabel;
    private Button? _btnGodFilterAll;
    private Button? _btnGodFilterUnlocked;
    private Button? _btnGodFilterLocked;
    private Label? _godSortLabel;
    private Button? _btnGodSortDefault;
    private Button? _btnGodSortAlpha;
    private GridContainer? _godCardsGrid;
    private Label? _godPreviewHeaderLabel;
    private Label? _godPreviewNameLabel;
    private Label? _godPreviewStatusLabel;
    private Label? _godPreviewTraitTitleLabel;
    private Label? _godPreviewTraitBodyLabel;
    private Label? _godPreviewPowerLabel;

    // 탭 2: 수호 종족 컨트롤
    private Label? _speciesSectionTitleLabel;
    private Button? _btnRandomSpeciesTab;
    private Label? _speciesFilterLabel;
    private Button? _btnSpeciesFilterAll;
    private Button? _btnSpeciesFilterUnlocked;
    private Button? _btnSpeciesFilterLocked;
    private Label? _speciesSortLabel;
    private Button? _btnSpeciesSortDefault;
    private Button? _btnSpeciesSortAlpha;
    private GridContainer? _speciesCardsGrid;
    private Label? _speciesPreviewHeaderLabel;
    private Label? _speciesPreviewNameLabel;
    private Label? _speciesPreviewStatusLabel;
    private Label? _speciesPreviewTraitTitleLabel;
    private Label? _speciesPreviewTraitBodyLabel;
    private Label? _speciesPreviewSpecialtyLabel;

    // 탭 3: 세계 규칙 컨트롤
    private Label? _worldSectionTitleLabel;
    private Button? _btnRandomWorldTab;
    private Label? _difficultyGroupLabel;
    private readonly Dictionary<DifficultyLevel, Button> _difficultyButtons = new();
    private Label? _worldSizeGroupLabel;
    private readonly Dictionary<WorldSizePreset, Button> _worldSizeButtons = new();
    private Label? _rivalCountGroupLabel;
    private readonly Dictionary<int, Button> _rivalCountButtons = new();
    private Label? _mapSeedGroupLabel;
    private LineEdit? _mapSeedInput;
    private Button? _btnRandomMapSeed;
    private Label? _worldPreviewHeaderLabel;
    private Label? _worldPreviewBodyLabel;

    /// <summary>
    /// [새로하기] 진입 시 표시되는 상단 3탭('1. 신격 및 진명', '2. 수호 종족', '3. 세계 규칙') 와이드 설정 화면을 구성합니다.
    /// </summary>
    private void SetupNewGameSetupModal()
    {
        _newGameSetupBackdrop = new ColorRect
        {
            Name = "NewGameSetupBackdrop",
            Visible = false,
            Color = new Color(0.025f, 0.035f, 0.065f, 0.90f),
            MouseFilter = MouseFilterEnum.Stop
        };
        _newGameSetupBackdrop.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(_newGameSetupBackdrop);

        var outerMargin = new MarginContainer();
        outerMargin.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        outerMargin.AddThemeConstantOverride("margin_left", 44);
        outerMargin.AddThemeConstantOverride("margin_top", 28);
        outerMargin.AddThemeConstantOverride("margin_right", 44);
        outerMargin.AddThemeConstantOverride("margin_bottom", 28);
        _newGameSetupBackdrop.AddChild(outerMargin);

        var mainFrame = new PanelContainer();
        mainFrame.AddThemeStyleboxOverride("panel", CreateTemplePanelStyle(paddingH: 32, paddingV: 24, bgAlpha: 0.96f));
        outerMargin.AddChild(mainFrame);

        var rootVBox = new VBoxContainer();
        rootVBox.AddThemeConstantOverride("separation", 14);
        mainFrame.AddChild(rootVBox);

        BuildSetupTopHeader(rootVBox);
        BuildSetupTopicTabsBar(rootVBox);

        var headerDivider = new ColorRect
        {
            CustomMinimumSize = new Vector2(0, 1),
            Color = new Color(0.82f, 0.68f, 0.34f, 0.45f)
        };
        rootVBox.AddChild(headerDivider);

        // 중앙 와이드 탭 전환 컨테이너
        var contentHost = new Control
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ExpandFill
        };
        rootVBox.AddChild(contentHost);

        _tabViewDivinity = BuildDivinityAndNameTab(contentHost);
        _tabViewSpecies = BuildSpeciesTab(contentHost);
        _tabViewWorld = BuildWorldRulesTab(contentHost);

        var footerDivider = new ColorRect
        {
            CustomMinimumSize = new Vector2(0, 1),
            Color = new Color(0.82f, 0.68f, 0.34f, 0.45f)
        };
        rootVBox.AddChild(footerDivider);

        BuildSetupBottomFooter(rootVBox);

        SwitchSetupTab(SetupTab.DivinityAndName);
    }

    private void BuildSetupTopHeader(VBoxContainer parent)
    {
        var headerRow = new HBoxContainer
        {
            Alignment = BoxContainer.AlignmentMode.Center
        };
        headerRow.AddThemeConstantOverride("separation", 16);
        parent.AddChild(headerRow);

        _btnSetupBackToMenu = new Button
        {
            CustomMinimumSize = new Vector2(180, 42),
            FocusMode = FocusModeEnum.None,
            MouseDefaultCursorShape = CursorShape.PointingHand
        };
        StyleModalButton(_btnSetupBackToMenu, isSelected: false);
        _btnSetupBackToMenu.Pressed += CloseNewGameSetupModal;
        headerRow.AddChild(_btnSetupBackToMenu);

        _setupTitleLabel = new Label
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        _setupTitleLabel.AddThemeColorOverride("font_color", new Color(0.97f, 0.86f, 0.50f, 1.0f));
        _setupTitleLabel.AddThemeColorOverride("font_shadow_color", new Color(0, 0, 0, 0.92f));
        _setupTitleLabel.AddThemeConstantOverride("shadow_offset_x", 1);
        _setupTitleLabel.AddThemeConstantOverride("shadow_offset_y", 2);
        _setupTitleLabel.AddThemeFontSizeOverride("font_size", 28);
        headerRow.AddChild(_setupTitleLabel);

        // 좌우 대칭용 빈 여백 컨트롤
        var rightSpacer = new Control
        {
            CustomMinimumSize = new Vector2(180, 42)
        };
        headerRow.AddChild(rightSpacer);
    }

    private void BuildSetupTopicTabsBar(VBoxContainer parent)
    {
        var tabBar = new HBoxContainer
        {
            Alignment = BoxContainer.AlignmentMode.Center
        };
        tabBar.AddThemeConstantOverride("separation", 16);
        parent.AddChild(tabBar);

        _btnTabDivinity = new Button
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            CustomMinimumSize = new Vector2(360, 48),
            FocusMode = FocusModeEnum.None,
            MouseDefaultCursorShape = CursorShape.PointingHand
        };
        _btnTabDivinity.Pressed += () => SwitchSetupTab(SetupTab.DivinityAndName);
        tabBar.AddChild(_btnTabDivinity);

        _btnTabSpecies = new Button
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            CustomMinimumSize = new Vector2(360, 48),
            FocusMode = FocusModeEnum.None,
            MouseDefaultCursorShape = CursorShape.PointingHand
        };
        _btnTabSpecies.Pressed += () => SwitchSetupTab(SetupTab.Species);
        tabBar.AddChild(_btnTabSpecies);

        _btnTabWorld = new Button
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            CustomMinimumSize = new Vector2(360, 48),
            FocusMode = FocusModeEnum.None,
            MouseDefaultCursorShape = CursorShape.PointingHand
        };
        _btnTabWorld.Pressed += () => SwitchSetupTab(SetupTab.WorldRules);
        tabBar.AddChild(_btnTabWorld);
    }

    private Control BuildDivinityAndNameTab(Control host)
    {
        var tabRoot = new VBoxContainer();
        tabRoot.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        tabRoot.AddThemeConstantOverride("separation", 12);
        host.AddChild(tabRoot);

        // 1행: 신으로서의 진명 입력 + 진명 랜덤 + 우측 상단 [신격·진명 랜덤]
        var topBar = new HBoxContainer();
        topBar.AddThemeConstantOverride("separation", 12);
        tabRoot.AddChild(topBar);

        _trueNameTitleLabel = new Label
        {
            VerticalAlignment = VerticalAlignment.Center
        };
        _trueNameTitleLabel.AddThemeColorOverride("font_color", new Color(0.95f, 0.84f, 0.48f, 1.0f));
        _trueNameTitleLabel.AddThemeFontSizeOverride("font_size", 19);
        topBar.AddChild(_trueNameTitleLabel);

        _trueNameInput = new LineEdit
        {
            CustomMinimumSize = new Vector2(240, 38),
            MaxLength = 16,
            Text = _newGameConfig.GodTrueName,
            SelectAllOnFocus = true,
            ContextMenuEnabled = false
        };
        StyleVolumeLineEdit(_trueNameInput);
        _trueNameInput.Alignment = HorizontalAlignment.Left;
        _trueNameInput.TextChanged += text =>
        {
            if (!_isSyncingSetupUi)
            {
                _newGameConfig.GodTrueName = text;
                RefreshSetupFooterAndWorldPreview();
            }
        };
        topBar.AddChild(_trueNameInput);

        _btnRandomTrueName = new Button
        {
            CustomMinimumSize = new Vector2(130, 38),
            FocusMode = FocusModeEnum.None,
            MouseDefaultCursorShape = CursorShape.PointingHand
        };
        StyleModalButton(_btnRandomTrueName, isSelected: false);
        _btnRandomTrueName.Pressed += OnRandomTrueNamePressed;
        topBar.AddChild(_btnRandomTrueName);

        var topSpacer = new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        topBar.AddChild(topSpacer);

        _btnRandomDivinityTab = new Button
        {
            CustomMinimumSize = new Vector2(220, 38),
            FocusMode = FocusModeEnum.None,
            MouseDefaultCursorShape = CursorShape.PointingHand
        };
        StyleModalButton(_btnRandomDivinityTab, isSelected: true);
        _btnRandomDivinityTab.Pressed += OnRandomDivinityTabPressed;
        topBar.AddChild(_btnRandomDivinityTab);

        // 2행: 해금 필터 (전체 / 해금됨 / 미해금) + 정렬 (기본순 / 가나다·A-Z순)
        var filterBar = new HBoxContainer();
        filterBar.AddThemeConstantOverride("separation", 10);
        tabRoot.AddChild(filterBar);

        _godFilterLabel = new Label { VerticalAlignment = VerticalAlignment.Center };
        _godFilterLabel.AddThemeColorOverride("font_color", new Color(0.84f, 0.86f, 0.92f));
        filterBar.AddChild(_godFilterLabel);

        _btnGodFilterAll = CreateFilterToggleButton(filterBar, () => SetGodFilterMode(UnlockFilterMode.All));
        _btnGodFilterUnlocked = CreateFilterToggleButton(filterBar, () => SetGodFilterMode(UnlockFilterMode.UnlockedOnly));
        _btnGodFilterLocked = CreateFilterToggleButton(filterBar, () => SetGodFilterMode(UnlockFilterMode.LockedOnly));

        var midSpacer = new Control { CustomMinimumSize = new Vector2(28, 0) };
        filterBar.AddChild(midSpacer);

        _godSortLabel = new Label { VerticalAlignment = VerticalAlignment.Center };
        _godSortLabel.AddThemeColorOverride("font_color", new Color(0.84f, 0.86f, 0.92f));
        filterBar.AddChild(_godSortLabel);

        _btnGodSortDefault = CreateFilterToggleButton(filterBar, () => SetGodSortMode(CatalogSortMode.DefaultOrder));
        _btnGodSortAlpha = CreateFilterToggleButton(filterBar, () => SetGodSortMode(CatalogSortMode.Alphabetical));

        // 3행: 좌측 와이드 3열 카드 그리드 + 우측 신격 특성 프리뷰 패널
        var splitRow = new HBoxContainer
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ExpandFill
        };
        splitRow.AddThemeConstantOverride("separation", 20);
        tabRoot.AddChild(splitRow);

        var gridPanel = new PanelContainer
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ExpandFill
        };
        gridPanel.AddThemeStyleboxOverride("panel", CreateTemplePanelStyle(paddingH: 18, paddingV: 18, bgAlpha: 0.72f));
        splitRow.AddChild(gridPanel);

        var scroll = new ScrollContainer
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled
        };
        gridPanel.AddChild(scroll);

        _godCardsGrid = new GridContainer
        {
            Columns = 3,
            SizeFlagsHorizontal = SizeFlags.ExpandFill
        };
        _godCardsGrid.AddThemeConstantOverride("h_separation", 14);
        _godCardsGrid.AddThemeConstantOverride("v_separation", 14);
        scroll.AddChild(_godCardsGrid);

        // 우측 신격 프리뷰 카드
        var previewPanel = new PanelContainer
        {
            CustomMinimumSize = new Vector2(440, 0),
            SizeFlagsVertical = SizeFlags.ExpandFill
        };
        previewPanel.AddThemeStyleboxOverride("panel", CreateTemplePanelStyle(paddingH: 24, paddingV: 22, bgAlpha: 0.92f));
        splitRow.AddChild(previewPanel);

        var previewVBox = new VBoxContainer();
        previewVBox.AddThemeConstantOverride("separation", 12);
        previewPanel.AddChild(previewVBox);

        _godPreviewHeaderLabel = new Label();
        _godPreviewHeaderLabel.AddThemeColorOverride("font_color", new Color(0.84f, 0.72f, 0.42f));
        _godPreviewHeaderLabel.AddThemeFontSizeOverride("font_size", 16);
        previewVBox.AddChild(_godPreviewHeaderLabel);

        _godPreviewNameLabel = new Label
        {
            AutowrapMode = TextServer.AutowrapMode.WordSmart
        };
        _godPreviewNameLabel.AddThemeColorOverride("font_color", new Color(0.98f, 0.88f, 0.52f));
        _godPreviewNameLabel.AddThemeFontSizeOverride("font_size", 24);
        previewVBox.AddChild(_godPreviewNameLabel);

        _godPreviewStatusLabel = new Label
        {
            AutowrapMode = TextServer.AutowrapMode.WordSmart
        };
        _godPreviewStatusLabel.AddThemeFontSizeOverride("font_size", 16);
        previewVBox.AddChild(_godPreviewStatusLabel);

        previewVBox.AddChild(new ColorRect
        {
            CustomMinimumSize = new Vector2(0, 1),
            Color = new Color(0.78f, 0.64f, 0.32f, 0.35f)
        });

        _godPreviewTraitTitleLabel = new Label();
        _godPreviewTraitTitleLabel.AddThemeColorOverride("font_color", new Color(0.95f, 0.84f, 0.48f));
        _godPreviewTraitTitleLabel.AddThemeFontSizeOverride("font_size", 18);
        previewVBox.AddChild(_godPreviewTraitTitleLabel);

        _godPreviewTraitBodyLabel = new Label
        {
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            SizeFlagsVertical = SizeFlags.ExpandFill
        };
        _godPreviewTraitBodyLabel.AddThemeColorOverride("font_color", new Color(0.90f, 0.92f, 0.96f));
        _godPreviewTraitBodyLabel.AddThemeFontSizeOverride("font_size", 18);
        previewVBox.AddChild(_godPreviewTraitBodyLabel);

        _godPreviewPowerLabel = new Label
        {
            AutowrapMode = TextServer.AutowrapMode.WordSmart
        };
        _godPreviewPowerLabel.AddThemeColorOverride("font_color", new Color(0.86f, 0.80f, 0.62f));
        _godPreviewPowerLabel.AddThemeFontSizeOverride("font_size", 16);
        previewVBox.AddChild(_godPreviewPowerLabel);

        return tabRoot;
    }

    private Control BuildSpeciesTab(Control host)
    {
        var tabRoot = new VBoxContainer
        {
            Visible = false
        };
        tabRoot.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        tabRoot.AddThemeConstantOverride("separation", 12);
        host.AddChild(tabRoot);

        // 1행: 상단 안내 라벨 + 우측 상단 [수호 종족 랜덤]
        var topBar = new HBoxContainer();
        topBar.AddThemeConstantOverride("separation", 12);
        tabRoot.AddChild(topBar);

        _speciesSectionTitleLabel = new Label
        {
            VerticalAlignment = VerticalAlignment.Center
        };
        _speciesSectionTitleLabel.AddThemeColorOverride("font_color", new Color(0.95f, 0.84f, 0.48f, 1.0f));
        _speciesSectionTitleLabel.AddThemeFontSizeOverride("font_size", 19);
        topBar.AddChild(_speciesSectionTitleLabel);

        topBar.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });

        _btnRandomSpeciesTab = new Button
        {
            CustomMinimumSize = new Vector2(220, 38),
            FocusMode = FocusModeEnum.None,
            MouseDefaultCursorShape = CursorShape.PointingHand
        };
        StyleModalButton(_btnRandomSpeciesTab, isSelected: true);
        _btnRandomSpeciesTab.Pressed += OnRandomSpeciesTabPressed;
        topBar.AddChild(_btnRandomSpeciesTab);

        // 2행: 해금 필터 (전체 / 해금됨 / 미해금) + 정렬 (기본순 / 가나다·A-Z순)
        var filterBar = new HBoxContainer();
        filterBar.AddThemeConstantOverride("separation", 10);
        tabRoot.AddChild(filterBar);

        _speciesFilterLabel = new Label { VerticalAlignment = VerticalAlignment.Center };
        _speciesFilterLabel.AddThemeColorOverride("font_color", new Color(0.84f, 0.86f, 0.92f));
        filterBar.AddChild(_speciesFilterLabel);

        _btnSpeciesFilterAll = CreateFilterToggleButton(filterBar, () => SetSpeciesFilterMode(UnlockFilterMode.All));
        _btnSpeciesFilterUnlocked = CreateFilterToggleButton(filterBar, () => SetSpeciesFilterMode(UnlockFilterMode.UnlockedOnly));
        _btnSpeciesFilterLocked = CreateFilterToggleButton(filterBar, () => SetSpeciesFilterMode(UnlockFilterMode.LockedOnly));

        filterBar.AddChild(new Control { CustomMinimumSize = new Vector2(28, 0) });

        _speciesSortLabel = new Label { VerticalAlignment = VerticalAlignment.Center };
        _speciesSortLabel.AddThemeColorOverride("font_color", new Color(0.84f, 0.86f, 0.92f));
        filterBar.AddChild(_speciesSortLabel);

        _btnSpeciesSortDefault = CreateFilterToggleButton(filterBar, () => SetSpeciesSortMode(CatalogSortMode.DefaultOrder));
        _btnSpeciesSortAlpha = CreateFilterToggleButton(filterBar, () => SetSpeciesSortMode(CatalogSortMode.Alphabetical));

        // 3행: 좌측 와이드 3열 종족 그리드 + 우측 종족 특성 프리뷰 패널
        var splitRow = new HBoxContainer
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ExpandFill
        };
        splitRow.AddThemeConstantOverride("separation", 20);
        tabRoot.AddChild(splitRow);

        var gridPanel = new PanelContainer
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ExpandFill
        };
        gridPanel.AddThemeStyleboxOverride("panel", CreateTemplePanelStyle(paddingH: 18, paddingV: 18, bgAlpha: 0.72f));
        splitRow.AddChild(gridPanel);

        var scroll = new ScrollContainer
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled
        };
        gridPanel.AddChild(scroll);

        _speciesCardsGrid = new GridContainer
        {
            Columns = 3,
            SizeFlagsHorizontal = SizeFlags.ExpandFill
        };
        _speciesCardsGrid.AddThemeConstantOverride("h_separation", 14);
        _speciesCardsGrid.AddThemeConstantOverride("v_separation", 14);
        scroll.AddChild(_speciesCardsGrid);

        // 우측 종족 프리뷰 카드
        var previewPanel = new PanelContainer
        {
            CustomMinimumSize = new Vector2(440, 0),
            SizeFlagsVertical = SizeFlags.ExpandFill
        };
        previewPanel.AddThemeStyleboxOverride("panel", CreateTemplePanelStyle(paddingH: 24, paddingV: 22, bgAlpha: 0.92f));
        splitRow.AddChild(previewPanel);

        var previewVBox = new VBoxContainer();
        previewVBox.AddThemeConstantOverride("separation", 12);
        previewPanel.AddChild(previewVBox);

        _speciesPreviewHeaderLabel = new Label();
        _speciesPreviewHeaderLabel.AddThemeColorOverride("font_color", new Color(0.84f, 0.72f, 0.42f));
        _speciesPreviewHeaderLabel.AddThemeFontSizeOverride("font_size", 16);
        previewVBox.AddChild(_speciesPreviewHeaderLabel);

        _speciesPreviewNameLabel = new Label
        {
            AutowrapMode = TextServer.AutowrapMode.WordSmart
        };
        _speciesPreviewNameLabel.AddThemeColorOverride("font_color", new Color(0.98f, 0.88f, 0.52f));
        _speciesPreviewNameLabel.AddThemeFontSizeOverride("font_size", 24);
        previewVBox.AddChild(_speciesPreviewNameLabel);

        _speciesPreviewStatusLabel = new Label
        {
            AutowrapMode = TextServer.AutowrapMode.WordSmart
        };
        _speciesPreviewStatusLabel.AddThemeFontSizeOverride("font_size", 16);
        previewVBox.AddChild(_speciesPreviewStatusLabel);

        previewVBox.AddChild(new ColorRect
        {
            CustomMinimumSize = new Vector2(0, 1),
            Color = new Color(0.78f, 0.64f, 0.32f, 0.35f)
        });

        _speciesPreviewTraitTitleLabel = new Label();
        _speciesPreviewTraitTitleLabel.AddThemeColorOverride("font_color", new Color(0.95f, 0.84f, 0.48f));
        _speciesPreviewTraitTitleLabel.AddThemeFontSizeOverride("font_size", 18);
        previewVBox.AddChild(_speciesPreviewTraitTitleLabel);

        _speciesPreviewTraitBodyLabel = new Label
        {
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            SizeFlagsVertical = SizeFlags.ExpandFill
        };
        _speciesPreviewTraitBodyLabel.AddThemeColorOverride("font_color", new Color(0.90f, 0.92f, 0.96f));
        _speciesPreviewTraitBodyLabel.AddThemeFontSizeOverride("font_size", 18);
        previewVBox.AddChild(_speciesPreviewTraitBodyLabel);

        _speciesPreviewSpecialtyLabel = new Label
        {
            AutowrapMode = TextServer.AutowrapMode.WordSmart
        };
        _speciesPreviewSpecialtyLabel.AddThemeColorOverride("font_color", new Color(0.86f, 0.80f, 0.62f));
        _speciesPreviewSpecialtyLabel.AddThemeFontSizeOverride("font_size", 16);
        previewVBox.AddChild(_speciesPreviewSpecialtyLabel);

        return tabRoot;
    }

    private Control BuildWorldRulesTab(Control host)
    {
        var tabRoot = new VBoxContainer
        {
            Visible = false
        };
        tabRoot.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        tabRoot.AddThemeConstantOverride("separation", 12);
        host.AddChild(tabRoot);

        // 1행: 상단 타이틀 + 우측 상단 [세계 규칙 랜덤]
        var topBar = new HBoxContainer();
        topBar.AddThemeConstantOverride("separation", 12);
        tabRoot.AddChild(topBar);

        _worldSectionTitleLabel = new Label
        {
            VerticalAlignment = VerticalAlignment.Center
        };
        _worldSectionTitleLabel.AddThemeColorOverride("font_color", new Color(0.95f, 0.84f, 0.48f, 1.0f));
        _worldSectionTitleLabel.AddThemeFontSizeOverride("font_size", 19);
        topBar.AddChild(_worldSectionTitleLabel);

        topBar.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });

        _btnRandomWorldTab = new Button
        {
            CustomMinimumSize = new Vector2(220, 38),
            FocusMode = FocusModeEnum.None,
            MouseDefaultCursorShape = CursorShape.PointingHand
        };
        StyleModalButton(_btnRandomWorldTab, isSelected: true);
        _btnRandomWorldTab.Pressed += OnRandomWorldTabPressed;
        topBar.AddChild(_btnRandomWorldTab);

        // 2행: 좌측 세계 규칙 선택 폼 + 우측 종합 프리뷰 패널
        var splitRow = new HBoxContainer
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ExpandFill
        };
        splitRow.AddThemeConstantOverride("separation", 20);
        tabRoot.AddChild(splitRow);

        var leftPanel = new PanelContainer
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ExpandFill
        };
        leftPanel.AddThemeStyleboxOverride("panel", CreateTemplePanelStyle(paddingH: 24, paddingV: 20, bgAlpha: 0.72f));
        splitRow.AddChild(leftPanel);

        var rulesVBox = new VBoxContainer();
        rulesVBox.AddThemeConstantOverride("separation", 18);
        leftPanel.AddChild(rulesVBox);

        // 1) 난이도 선택
        _difficultyGroupLabel = CreateRuleCategoryLabel(rulesVBox);
        var diffRow = new HBoxContainer();
        diffRow.AddThemeConstantOverride("separation", 10);
        rulesVBox.AddChild(diffRow);

        _difficultyButtons.Clear();
        foreach (DifficultyLevel level in Enum.GetValues<DifficultyLevel>())
        {
            var btn = new Button
            {
                SizeFlagsHorizontal = SizeFlags.ExpandFill,
                CustomMinimumSize = new Vector2(180, 44),
                FocusMode = FocusModeEnum.None,
                MouseDefaultCursorShape = CursorShape.PointingHand
            };
            DifficultyLevel captured = level;
            btn.Pressed += () =>
            {
                _newGameConfig.Difficulty = captured;
                RefreshWorldTabUi();
                RefreshSetupFooterAndWorldPreview();
            };
            diffRow.AddChild(btn);
            _difficultyButtons[level] = btn;
        }

        // 2) 월드 크기 선택
        _worldSizeGroupLabel = CreateRuleCategoryLabel(rulesVBox);
        var sizeRow = new HBoxContainer();
        sizeRow.AddThemeConstantOverride("separation", 12);
        rulesVBox.AddChild(sizeRow);

        _worldSizeButtons.Clear();
        foreach (WorldSizePreset sizePreset in new[] { WorldSizePreset.Small, WorldSizePreset.Standard, WorldSizePreset.Large })
        {
            var btn = new Button
            {
                SizeFlagsHorizontal = SizeFlags.ExpandFill,
                CustomMinimumSize = new Vector2(200, 44),
                FocusMode = FocusModeEnum.None,
                MouseDefaultCursorShape = CursorShape.PointingHand
            };
            WorldSizePreset captured = sizePreset;
            btn.Pressed += () =>
            {
                _newGameConfig.WorldSize = captured;
                RefreshWorldTabUi();
                RefreshSetupFooterAndWorldPreview();
            };
            sizeRow.AddChild(btn);
            _worldSizeButtons[sizePreset] = btn;
        }

        // 3) 경쟁 NPC 신의 수 (1 ~ 5)
        _rivalCountGroupLabel = CreateRuleCategoryLabel(rulesVBox);
        var rivalRow = new HBoxContainer();
        rivalRow.AddThemeConstantOverride("separation", 12);
        rulesVBox.AddChild(rivalRow);

        _rivalCountButtons.Clear();
        for (int count = 1; count <= 5; count++)
        {
            var btn = new Button
            {
                SizeFlagsHorizontal = SizeFlags.ExpandFill,
                CustomMinimumSize = new Vector2(110, 42),
                FocusMode = FocusModeEnum.None,
                MouseDefaultCursorShape = CursorShape.PointingHand
            };
            int capturedCount = count;
            btn.Pressed += () =>
            {
                _newGameConfig.RivalGodCount = capturedCount;
                RefreshWorldTabUi();
                RefreshSetupFooterAndWorldPreview();
            };
            rivalRow.AddChild(btn);
            _rivalCountButtons[count] = btn;
        }

        // 4) 월드 시드 입력 + 시드 랜덤 버튼
        _mapSeedGroupLabel = CreateRuleCategoryLabel(rulesVBox);
        var seedRow = new HBoxContainer();
        seedRow.AddThemeConstantOverride("separation", 12);
        rulesVBox.AddChild(seedRow);

        _mapSeedInput = new LineEdit
        {
            CustomMinimumSize = new Vector2(260, 40),
            MaxLength = 12,
            Text = _newGameConfig.MapSeed.ToString(),
            SelectAllOnFocus = true,
            ContextMenuEnabled = false
        };
        StyleVolumeLineEdit(_mapSeedInput);
        _mapSeedInput.TextChanged += OnMapSeedTextChanged;
        seedRow.AddChild(_mapSeedInput);

        _btnRandomMapSeed = new Button
        {
            CustomMinimumSize = new Vector2(180, 40),
            FocusMode = FocusModeEnum.None,
            MouseDefaultCursorShape = CursorShape.PointingHand
        };
        StyleModalButton(_btnRandomMapSeed, isSelected: false);
        _btnRandomMapSeed.Pressed += () =>
        {
            _newGameConfig.MapSeed = (ulong)_setupRng.NextInt(10000000, 99999999);
            RefreshWorldTabUi();
            RefreshSetupFooterAndWorldPreview();
        };
        seedRow.AddChild(_btnRandomMapSeed);

        // 우측 세계 규칙 & 초기 자원 종합 프리뷰 패널
        var previewPanel = new PanelContainer
        {
            CustomMinimumSize = new Vector2(440, 0),
            SizeFlagsVertical = SizeFlags.ExpandFill
        };
        previewPanel.AddThemeStyleboxOverride("panel", CreateTemplePanelStyle(paddingH: 24, paddingV: 22, bgAlpha: 0.92f));
        splitRow.AddChild(previewPanel);

        var previewVBox = new VBoxContainer();
        previewVBox.AddThemeConstantOverride("separation", 12);
        previewPanel.AddChild(previewVBox);

        _worldPreviewHeaderLabel = new Label();
        _worldPreviewHeaderLabel.AddThemeColorOverride("font_color", new Color(0.97f, 0.86f, 0.50f));
        _worldPreviewHeaderLabel.AddThemeFontSizeOverride("font_size", 22);
        previewVBox.AddChild(_worldPreviewHeaderLabel);

        previewVBox.AddChild(new ColorRect
        {
            CustomMinimumSize = new Vector2(0, 1),
            Color = new Color(0.78f, 0.64f, 0.32f, 0.35f)
        });

        _worldPreviewBodyLabel = new Label
        {
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            SizeFlagsVertical = SizeFlags.ExpandFill
        };
        _worldPreviewBodyLabel.AddThemeColorOverride("font_color", new Color(0.90f, 0.92f, 0.96f));
        _worldPreviewBodyLabel.AddThemeFontSizeOverride("font_size", 17);
        previewVBox.AddChild(_worldPreviewBodyLabel);

        return tabRoot;
    }

    private void BuildSetupBottomFooter(VBoxContainer parent)
    {
        var footerRow = new HBoxContainer
        {
            Alignment = BoxContainer.AlignmentMode.Center
        };
        footerRow.AddThemeConstantOverride("separation", 16);
        parent.AddChild(footerRow);

        _setupFooterSummaryLabel = new Label
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            VerticalAlignment = VerticalAlignment.Center,
            AutowrapMode = TextServer.AutowrapMode.WordSmart
        };
        _setupFooterSummaryLabel.AddThemeColorOverride("font_color", new Color(0.88f, 0.90f, 0.95f));
        _setupFooterSummaryLabel.AddThemeFontSizeOverride("font_size", 17);
        footerRow.AddChild(_setupFooterSummaryLabel);

        // START 바로 왼쪽에 [전부 랜덤] 배치
        _btnSetupAllRandom = new Button
        {
            CustomMinimumSize = new Vector2(210, 48),
            FocusMode = FocusModeEnum.None,
            MouseDefaultCursorShape = CursorShape.PointingHand
        };
        StyleModalButton(_btnSetupAllRandom, isSelected: false);
        _btnSetupAllRandom.Pressed += OnSetupAllRandomPressed;
        footerRow.AddChild(_btnSetupAllRandom);

        _btnSetupStartGame = new Button
        {
            CustomMinimumSize = new Vector2(250, 48),
            FocusMode = FocusModeEnum.None,
            MouseDefaultCursorShape = CursorShape.PointingHand
        };
        StyleModalButton(_btnSetupStartGame, isSelected: true);
        _btnSetupStartGame.Pressed += OnSetupStartGamePressed;
        footerRow.AddChild(_btnSetupStartGame);
    }

    private static Label CreateRuleCategoryLabel(VBoxContainer parent)
    {
        var label = new Label();
        label.AddThemeColorOverride("font_color", new Color(0.95f, 0.84f, 0.48f));
        label.AddThemeFontSizeOverride("font_size", 18);
        parent.AddChild(label);
        return label;
    }

    private static Button CreateFilterToggleButton(HBoxContainer parent, Action onClick)
    {
        var btn = new Button
        {
            CustomMinimumSize = new Vector2(138, 34),
            FocusMode = FocusModeEnum.None,
            MouseDefaultCursorShape = CursorShape.PointingHand
        };
        btn.Pressed += onClick;
        parent.AddChild(btn);
        return btn;
    }

    private static StyleBoxFlat CreateTemplePanelStyle(int paddingH, int paddingV, float bgAlpha) =>
        new()
        {
            ContentMarginLeft = paddingH,
            ContentMarginRight = paddingH,
            ContentMarginTop = paddingV,
            ContentMarginBottom = paddingV,
            BgColor = new Color(0.055f, 0.072f, 0.115f, bgAlpha),
            BorderWidthLeft = 1,
            BorderWidthTop = 1,
            BorderWidthRight = 1,
            BorderWidthBottom = 1,
            BorderColor = new Color(0.78f, 0.64f, 0.32f, 0.68f),
            CornerRadiusTopLeft = 4,
            CornerRadiusTopRight = 4,
            CornerRadiusBottomLeft = 4,
            CornerRadiusBottomRight = 4
        };

    private void SwitchSetupTab(SetupTab tab)
    {
        _activeSetupTab = tab;

        if (_tabViewDivinity != null)
        {
            _tabViewDivinity.Visible = tab == SetupTab.DivinityAndName;
        }

        if (_tabViewSpecies != null)
        {
            _tabViewSpecies.Visible = tab == SetupTab.Species;
        }

        if (_tabViewWorld != null)
        {
            _tabViewWorld.Visible = tab == SetupTab.WorldRules;
        }

        StyleModalButton(_btnTabDivinity, isSelected: tab == SetupTab.DivinityAndName);
        StyleModalButton(_btnTabSpecies, isSelected: tab == SetupTab.Species);
        StyleModalButton(_btnTabWorld, isSelected: tab == SetupTab.WorldRules);

        RefreshAllSetupTabsUi();
    }

    private void SetGodFilterMode(UnlockFilterMode mode)
    {
        _godFilterMode = mode;
        RefreshDivinityTabUi();
    }

    private void SetGodSortMode(CatalogSortMode mode)
    {
        _godSortMode = mode;
        RefreshDivinityTabUi();
    }

    private void SetSpeciesFilterMode(UnlockFilterMode mode)
    {
        _speciesFilterMode = mode;
        RefreshSpeciesTabUi();
    }

    private void SetSpeciesSortMode(CatalogSortMode mode)
    {
        _speciesSortMode = mode;
        RefreshSpeciesTabUi();
    }

    private void OnRandomTrueNamePressed()
    {
        _newGameConfig.GodTrueName = NewGameSetupCatalog.RollRandomTrueName(
            CurrentLanguage,
            _setupRng,
            _newGameConfig.GodTrueName);
        RefreshDivinityTabUi();
        RefreshSetupFooterAndWorldPreview();
    }

    private void OnRandomDivinityTabPressed()
    {
        _newGameConfig.GodTrueName = NewGameSetupCatalog.RollRandomTrueName(
            CurrentLanguage,
            _setupRng,
            _newGameConfig.GodTrueName);
        var rolledGod = NewGameSetupCatalog.RollRandomUnlockedGod(
            _godCatalog,
            _setupRng,
            _newGameConfig.SelectedGodId);
        _newGameConfig.SelectedGodId = rolledGod.Id;
        _inspectedGodId = rolledGod.Id;

        RefreshDivinityTabUi();
        RefreshSetupFooterAndWorldPreview();
    }

    private void OnRandomSpeciesTabPressed()
    {
        var rolledSpecies = NewGameSetupCatalog.RollRandomUnlockedSpecies(
            _speciesCatalog,
            _setupRng,
            _newGameConfig.SelectedSpecies);
        _newGameConfig.SelectedSpecies = rolledSpecies.Species;
        _inspectedSpecies = rolledSpecies.Species;

        RefreshSpeciesTabUi();
        RefreshSetupFooterAndWorldPreview();
    }

    private void OnRandomWorldTabPressed()
    {
        NewGameSetupCatalog.RollRandomWorldRules(_newGameConfig, _setupRng);
        RefreshWorldTabUi();
        RefreshSetupFooterAndWorldPreview();
    }

    private void OnSetupAllRandomPressed()
    {
        NewGameSetupCatalog.RollAllRandom(
            _newGameConfig,
            _godCatalog,
            _speciesCatalog,
            CurrentLanguage,
            _setupRng);
        _inspectedGodId = _newGameConfig.SelectedGodId;
        _inspectedSpecies = _newGameConfig.SelectedSpecies;

        RefreshAllSetupTabsUi();
    }

    private void OnMapSeedTextChanged(string rawText)
    {
        if (_isSyncingSetupUi || _mapSeedInput == null)
        {
            return;
        }

        var sb = new StringBuilder(rawText.Length);
        foreach (char ch in rawText)
        {
            if (ch >= '0' && ch <= '9')
            {
                sb.Append(ch);
            }
        }

        string digits = sb.ToString();
        if (digits != rawText)
        {
            _isSyncingSetupUi = true;
            _mapSeedInput.Text = digits;
            _mapSeedInput.CaretColumn = digits.Length;
            _isSyncingSetupUi = false;
        }

        if (ulong.TryParse(digits, out ulong parsedSeed) && parsedSeed > 0)
        {
            _newGameConfig.MapSeed = parsedSeed;
            RefreshSetupFooterAndWorldPreview();
        }
    }

    private void OpenNewGameSetupModal()
    {
        if (_newGameSetupBackdrop == null)
        {
            return;
        }

        CloseNewGameConfirmModal();
        RefreshAllSetupTabsUi();
        _newGameSetupBackdrop.Visible = true;
    }

    private void CloseNewGameSetupModal()
    {
        if (_newGameSetupBackdrop != null)
        {
            _newGameSetupBackdrop.Visible = false;
        }
    }

    private void OnSetupStartGamePressed()
    {
        string fallbackName = NewGameSetupCatalog.RollRandomTrueName(CurrentLanguage, _setupRng);
        var initialSave = _newGameConfig.ToInitialSaveData(fallbackName);

        SaveGameManager.DeleteSave();
        SaveGameManager.SaveGame(initialSave);
        SaveGameManager.PendingLoadData = initialSave;

        GD.Print($"[MainMenu] 세계 창조 완료: 진명={initialSave.GodTrueName}, 신격={initialSave.SelectedGodId}, 종족={(SpeciesType)initialSave.SelectedSpecies}, 난이도={(DifficultyLevel)initialSave.Difficulty}, 맵={initialSave.MapWidth}x{initialSave.MapHeight}");
        GetTree().ChangeSceneToFile("res://Main.tscn");
    }

    /// <summary>
    /// 언어 변경 또는 설정 변경 시 '세계 창조' 화면의 모든 탭·카드·프리뷰·푸터를 현재 언어로 동기화합니다.
    /// </summary>
    private void RefreshAllSetupTabsUi()
    {
        if (_newGameSetupBackdrop == null)
        {
            return;
        }

        bool isEn = string.Equals(CurrentLanguage, "en", StringComparison.OrdinalIgnoreCase);
        Font? activeFont = isEn ? _englishWithKoreanFallback : MenuFont;

        ApplySetupFontAndText(_btnSetupBackToMenu, GetLocalizedString("setup.back_to_menu"), activeFont, isEn ? 15 : 17);
        if (_setupTitleLabel != null)
        {
            _setupTitleLabel.Text = $"✦   {GetLocalizedString("setup.title")}   ✦";
            if (activeFont != null)
            {
                _setupTitleLabel.AddThemeFontOverride("font", activeFont);
            }
        }

        ApplySetupFontAndText(_btnTabDivinity, GetLocalizedString("setup.tab_divinity"), activeFont, isEn ? 17 : 19);
        ApplySetupFontAndText(_btnTabSpecies, GetLocalizedString("setup.tab_species"), activeFont, isEn ? 17 : 19);
        ApplySetupFontAndText(_btnTabWorld, GetLocalizedString("setup.tab_world"), activeFont, isEn ? 17 : 19);

        StyleModalButton(_btnTabDivinity, isSelected: _activeSetupTab == SetupTab.DivinityAndName);
        StyleModalButton(_btnTabSpecies, isSelected: _activeSetupTab == SetupTab.Species);
        StyleModalButton(_btnTabWorld, isSelected: _activeSetupTab == SetupTab.WorldRules);

        ApplySetupFontAndText(_btnSetupAllRandom, GetLocalizedString("setup.btn_all_random"), activeFont, isEn ? 16 : 18);
        ApplySetupFontAndText(_btnSetupStartGame, GetLocalizedString("setup.btn_start_game"), activeFont, isEn ? 17 : 19);

        RefreshDivinityTabUi();
        RefreshSpeciesTabUi();
        RefreshWorldTabUi();
        RefreshSetupFooterAndWorldPreview();
    }

    private void RefreshDivinityTabUi()
    {
        bool isEn = string.Equals(CurrentLanguage, "en", StringComparison.OrdinalIgnoreCase);
        Font? activeFont = isEn ? _englishWithKoreanFallback : MenuFont;

        ApplySetupLabelFontAndText(_trueNameTitleLabel, GetLocalizedString("setup.true_name_label"), activeFont, isEn ? 16 : 18);
        ApplySetupFontAndText(_btnRandomTrueName, GetLocalizedString("setup.btn_random_name"), activeFont, isEn ? 14 : 16);
        ApplySetupFontAndText(_btnRandomDivinityTab, GetLocalizedString("setup.btn_random_divinity_tab"), activeFont, isEn ? 15 : 17);

        if (_trueNameInput != null && _trueNameInput.Text != _newGameConfig.GodTrueName)
        {
            _isSyncingSetupUi = true;
            _trueNameInput.Text = _newGameConfig.GodTrueName;
            _isSyncingSetupUi = false;
        }

        if (_trueNameInput != null && activeFont != null)
        {
            _trueNameInput.AddThemeFontOverride("font", activeFont);
        }

        ApplySetupLabelFontAndText(_godFilterLabel, GetLocalizedString("setup.filter_label"), activeFont, isEn ? 15 : 16);
        ApplySetupFontAndText(_btnGodFilterAll, GetLocalizedString("setup.filter_all"), activeFont, isEn ? 14 : 15);
        ApplySetupFontAndText(_btnGodFilterUnlocked, GetLocalizedString("setup.filter_unlocked"), activeFont, isEn ? 14 : 15);
        ApplySetupFontAndText(_btnGodFilterLocked, GetLocalizedString("setup.filter_locked"), activeFont, isEn ? 14 : 15);

        StyleModalButton(_btnGodFilterAll, isSelected: _godFilterMode == UnlockFilterMode.All);
        StyleModalButton(_btnGodFilterUnlocked, isSelected: _godFilterMode == UnlockFilterMode.UnlockedOnly);
        StyleModalButton(_btnGodFilterLocked, isSelected: _godFilterMode == UnlockFilterMode.LockedOnly);

        ApplySetupLabelFontAndText(_godSortLabel, GetLocalizedString("setup.sort_label"), activeFont, isEn ? 15 : 16);
        ApplySetupFontAndText(_btnGodSortDefault, GetLocalizedString("setup.sort_default"), activeFont, isEn ? 14 : 15);
        ApplySetupFontAndText(_btnGodSortAlpha, GetLocalizedString("setup.sort_alpha"), activeFont, isEn ? 14 : 15);

        StyleModalButton(_btnGodSortDefault, isSelected: _godSortMode == CatalogSortMode.DefaultOrder);
        StyleModalButton(_btnGodSortAlpha, isSelected: _godSortMode == CatalogSortMode.Alphabetical);

        if (_godCardsGrid != null)
        {
            foreach (Node child in _godCardsGrid.GetChildren())
            {
                child.QueueFree();
            }

            var visibleGods = NewGameSetupCatalog.FilterAndSortGods(
                _godCatalog,
                _godFilterMode,
                _godSortMode,
                CurrentLanguage);

            foreach (var god in visibleGods)
            {
                bool isSelectedForPlay = string.Equals(god.Id, _newGameConfig.SelectedGodId, StringComparison.OrdinalIgnoreCase);
                bool isInspected = string.Equals(god.Id, _inspectedGodId, StringComparison.OrdinalIgnoreCase);
                var cardBtn = CreateCatalogCardButton(
                    icon: god.IsUnlocked ? god.IconSymbol : "🔒",
                    displayName: god.GetDisplayName(CurrentLanguage),
                    statusTag: GetCardStatusBadgeText(god.IsUnlocked, god.Visibility),
                    isUnlocked: god.IsUnlocked,
                    isSelectedForPlay: isSelectedForPlay,
                    isInspected: isInspected,
                    font: activeFont);

                GodCatalogEntry captured = god;
                cardBtn.Pressed += () =>
                {
                    _inspectedGodId = captured.Id;
                    if (captured.IsUnlocked)
                    {
                        _newGameConfig.SelectedGodId = captured.Id;
                    }

                    RefreshDivinityTabUi();
                    RefreshSetupFooterAndWorldPreview();
                };
                _godCardsGrid.AddChild(cardBtn);
            }
        }

        // 우측 신격 프리뷰 갱신
        var previewGod = _godCatalog.FirstOrDefault(g => string.Equals(g.Id, _inspectedGodId, StringComparison.OrdinalIgnoreCase))
                         ?? _godCatalog.First(g => string.Equals(g.Id, _newGameConfig.SelectedGodId, StringComparison.OrdinalIgnoreCase));

        ApplySetupLabelFontAndText(_godPreviewHeaderLabel, GetLocalizedString("setup.preview_divinity_header"), activeFont, 15);
        ApplySetupLabelFontAndText(_godPreviewNameLabel, $"{(previewGod.IsUnlocked ? previewGod.IconSymbol : "🔒")}  {previewGod.GetDisplayName(CurrentLanguage)}", activeFont, isEn ? 21 : 23);
        ApplySetupLabelFontAndText(_godPreviewStatusLabel, previewGod.GetUnlockConditionText(CurrentLanguage), activeFont, 15);
        _godPreviewStatusLabel?.AddThemeColorOverride("font_color", previewGod.IsUnlocked ? new Color(0.58f, 0.88f, 0.64f) : new Color(0.95f, 0.62f, 0.52f));

        ApplySetupLabelFontAndText(_godPreviewTraitTitleLabel, GetLocalizedString("setup.preview_trait_title"), activeFont, 17);
        ApplySetupLabelFontAndText(_godPreviewTraitBodyLabel, previewGod.GetTraitPreview(CurrentLanguage), activeFont, 17);
        ApplySetupLabelFontAndText(_godPreviewPowerLabel, $"{GetLocalizedString("setup.preview_starting_power")}: {previewGod.GetStartingPower(CurrentLanguage)}", activeFont, 15);
    }

    private void RefreshSpeciesTabUi()
    {
        bool isEn = string.Equals(CurrentLanguage, "en", StringComparison.OrdinalIgnoreCase);
        Font? activeFont = isEn ? _englishWithKoreanFallback : MenuFont;

        ApplySetupLabelFontAndText(_speciesSectionTitleLabel, GetLocalizedString("setup.species_section_title"), activeFont, isEn ? 16 : 18);
        ApplySetupFontAndText(_btnRandomSpeciesTab, GetLocalizedString("setup.btn_random_species_tab"), activeFont, isEn ? 15 : 17);

        ApplySetupLabelFontAndText(_speciesFilterLabel, GetLocalizedString("setup.filter_label"), activeFont, isEn ? 15 : 16);
        ApplySetupFontAndText(_btnSpeciesFilterAll, GetLocalizedString("setup.filter_all"), activeFont, isEn ? 14 : 15);
        ApplySetupFontAndText(_btnSpeciesFilterUnlocked, GetLocalizedString("setup.filter_unlocked"), activeFont, isEn ? 14 : 15);
        ApplySetupFontAndText(_btnSpeciesFilterLocked, GetLocalizedString("setup.filter_locked"), activeFont, isEn ? 14 : 15);

        StyleModalButton(_btnSpeciesFilterAll, isSelected: _speciesFilterMode == UnlockFilterMode.All);
        StyleModalButton(_btnSpeciesFilterUnlocked, isSelected: _speciesFilterMode == UnlockFilterMode.UnlockedOnly);
        StyleModalButton(_btnSpeciesFilterLocked, isSelected: _speciesFilterMode == UnlockFilterMode.LockedOnly);

        ApplySetupLabelFontAndText(_speciesSortLabel, GetLocalizedString("setup.sort_label"), activeFont, isEn ? 15 : 16);
        ApplySetupFontAndText(_btnSpeciesSortDefault, GetLocalizedString("setup.sort_default"), activeFont, isEn ? 14 : 15);
        ApplySetupFontAndText(_btnSpeciesSortAlpha, GetLocalizedString("setup.sort_alpha"), activeFont, isEn ? 14 : 15);

        StyleModalButton(_btnSpeciesSortDefault, isSelected: _speciesSortMode == CatalogSortMode.DefaultOrder);
        StyleModalButton(_btnSpeciesSortAlpha, isSelected: _speciesSortMode == CatalogSortMode.Alphabetical);

        if (_speciesCardsGrid != null)
        {
            foreach (Node child in _speciesCardsGrid.GetChildren())
            {
                child.QueueFree();
            }

            var visibleSpecies = NewGameSetupCatalog.FilterAndSortSpecies(
                _speciesCatalog,
                _speciesFilterMode,
                _speciesSortMode,
                CurrentLanguage);

            foreach (var sp in visibleSpecies)
            {
                bool isSelectedForPlay = sp.Species == _newGameConfig.SelectedSpecies;
                bool isInspected = sp.Species == _inspectedSpecies;
                var cardBtn = CreateCatalogCardButton(
                    icon: sp.IsUnlocked ? sp.IconSymbol : "🔒",
                    displayName: sp.GetDisplayName(CurrentLanguage),
                    statusTag: GetCardStatusBadgeText(sp.IsUnlocked, sp.Visibility),
                    isUnlocked: sp.IsUnlocked,
                    isSelectedForPlay: isSelectedForPlay,
                    isInspected: isInspected,
                    font: activeFont);

                SpeciesCatalogEntry captured = sp;
                cardBtn.Pressed += () =>
                {
                    _inspectedSpecies = captured.Species;
                    if (captured.IsUnlocked)
                    {
                        _newGameConfig.SelectedSpecies = captured.Species;
                    }

                    RefreshSpeciesTabUi();
                    RefreshSetupFooterAndWorldPreview();
                };
                _speciesCardsGrid.AddChild(cardBtn);
            }
        }

        // 우측 종족 프리뷰 갱신
        var previewSpecies = _speciesCatalog.FirstOrDefault(s => s.Species == _inspectedSpecies)
                             ?? _speciesCatalog.First(s => s.Species == _newGameConfig.SelectedSpecies);

        ApplySetupLabelFontAndText(_speciesPreviewHeaderLabel, GetLocalizedString("setup.preview_species_header"), activeFont, 15);
        ApplySetupLabelFontAndText(_speciesPreviewNameLabel, $"{(previewSpecies.IsUnlocked ? previewSpecies.IconSymbol : "🔒")}  {previewSpecies.GetDisplayName(CurrentLanguage)}", activeFont, isEn ? 21 : 23);
        ApplySetupLabelFontAndText(_speciesPreviewStatusLabel, previewSpecies.GetUnlockConditionText(CurrentLanguage), activeFont, 15);
        _speciesPreviewStatusLabel?.AddThemeColorOverride("font_color", previewSpecies.IsUnlocked ? new Color(0.58f, 0.88f, 0.64f) : new Color(0.95f, 0.62f, 0.52f));

        ApplySetupLabelFontAndText(_speciesPreviewTraitTitleLabel, GetLocalizedString("setup.preview_trait_title"), activeFont, 17);
        ApplySetupLabelFontAndText(_speciesPreviewTraitBodyLabel, previewSpecies.GetTraitPreview(CurrentLanguage), activeFont, 17);
        ApplySetupLabelFontAndText(_speciesPreviewSpecialtyLabel, previewSpecies.GetSpecialtySummary(CurrentLanguage), activeFont, 15);
    }

    private void RefreshWorldTabUi()
    {
        bool isEn = string.Equals(CurrentLanguage, "en", StringComparison.OrdinalIgnoreCase);
        Font? activeFont = isEn ? _englishWithKoreanFallback : MenuFont;

        ApplySetupLabelFontAndText(_worldSectionTitleLabel, GetLocalizedString("setup.world_section_title"), activeFont, isEn ? 16 : 18);
        ApplySetupFontAndText(_btnRandomWorldTab, GetLocalizedString("setup.btn_random_world_tab"), activeFont, isEn ? 15 : 17);

        ApplySetupLabelFontAndText(_difficultyGroupLabel, GetLocalizedString("setup.difficulty_label"), activeFont, isEn ? 16 : 18);
        foreach (var (level, btn) in _difficultyButtons)
        {
            var preset = NewGameSetupCatalog.GetDifficultyPreset(level);
            ApplySetupFontAndText(btn, preset.GetName(CurrentLanguage), activeFont, isEn ? 14 : 16);
            StyleModalButton(btn, isSelected: _newGameConfig.Difficulty == level);
        }

        ApplySetupLabelFontAndText(_worldSizeGroupLabel, GetLocalizedString("setup.world_size_label"), activeFont, isEn ? 16 : 18);
        foreach (var (sizePreset, btn) in _worldSizeButtons)
        {
            string key = sizePreset switch
            {
                WorldSizePreset.Small => "setup.size_small",
                WorldSizePreset.Large => "setup.size_large",
                _ => "setup.size_standard"
            };
            ApplySetupFontAndText(btn, GetLocalizedString(key), activeFont, isEn ? 15 : 16);
            StyleModalButton(btn, isSelected: _newGameConfig.WorldSize == sizePreset);
        }

        ApplySetupLabelFontAndText(_rivalCountGroupLabel, GetLocalizedString("setup.rival_count_label"), activeFont, isEn ? 16 : 18);
        foreach (var (count, btn) in _rivalCountButtons)
        {
            string label = isEn ? $"{count} God{(count > 1 ? "s" : "")}" : $"{count}명";
            ApplySetupFontAndText(btn, label, activeFont, isEn ? 15 : 16);
            StyleModalButton(btn, isSelected: _newGameConfig.RivalGodCount == count);
        }

        ApplySetupLabelFontAndText(_mapSeedGroupLabel, GetLocalizedString("setup.seed_label"), activeFont, isEn ? 16 : 18);
        ApplySetupFontAndText(_btnRandomMapSeed, GetLocalizedString("setup.btn_random_seed"), activeFont, isEn ? 14 : 16);

        if (_mapSeedInput != null && _mapSeedInput.Text != _newGameConfig.MapSeed.ToString())
        {
            _isSyncingSetupUi = true;
            _mapSeedInput.Text = _newGameConfig.MapSeed.ToString();
            _isSyncingSetupUi = false;
        }
    }

    private void RefreshSetupFooterAndWorldPreview()
    {
        bool isEn = string.Equals(CurrentLanguage, "en", StringComparison.OrdinalIgnoreCase);
        Font? activeFont = isEn ? _englishWithKoreanFallback : MenuFont;

        var selectedGod = _godCatalog.FirstOrDefault(g => string.Equals(g.Id, _newGameConfig.SelectedGodId, StringComparison.OrdinalIgnoreCase)) ?? _godCatalog[0];
        var selectedSpecies = _speciesCatalog.FirstOrDefault(s => s.Species == _newGameConfig.SelectedSpecies) ?? _speciesCatalog[0];
        var diffPreset = NewGameSetupCatalog.GetDifficultyPreset(_newGameConfig.Difficulty);
        int mapLen = (int)_newGameConfig.WorldSize;
        string trueName = string.IsNullOrWhiteSpace(_newGameConfig.GodTrueName) ? "—" : _newGameConfig.GodTrueName.Trim();

        string footerText = isEn
            ? $"True Name: [{trueName}]  |  Divinity: [{selectedGod.NameEn}]  |  Species: [{selectedSpecies.NameEn}]  |  Difficulty: [{diffPreset.NameEn}]  |  Map: [{mapLen}×{mapLen}, {_newGameConfig.RivalGodCount} Rivals]"
            : $"진명: [{trueName}]  |  신격: [{selectedGod.NameKo}]  |  종족: [{selectedSpecies.NameKo}]  |  난이도: [{diffPreset.NameKo}]  |  월드: [{mapLen}×{mapLen}, 경쟁 신 {_newGameConfig.RivalGodCount}명]";

        ApplySetupLabelFontAndText(_setupFooterSummaryLabel, footerText, activeFont, isEn ? 15 : 16);

        // 탭 3 우측 종합 프리뷰 갱신
        ApplySetupLabelFontAndText(_worldPreviewHeaderLabel, GetLocalizedString("setup.world_preview_header"), activeFont, isEn ? 19 : 21);

        int rivalPercent = diffPreset.RivalResourceMultiplierPermille / 10;
        string worldSummary = isEn
            ? $"• True Name : {trueName}\n" +
              $"• Divinity  : {selectedGod.NameEn}\n" +
              $"• Species   : {selectedSpecies.NameEn}\n\n" +
              $"[{diffPreset.NameEn}]\n" +
              $"{diffPreset.DescriptionEn}\n\n" +
              $"• Starting Divinity : {diffPreset.PlayerInitialCurrentDivinity} / {diffPreset.PlayerInitialMaxDivinity}\n" +
              $"• Starting Followers: {diffPreset.PlayerInitialFollowers}\n" +
              $"• Rival Resources   : {rivalPercent}%\n" +
              $"• World Map Size    : {mapLen} × {mapLen} (Seed: {_newGameConfig.MapSeed})\n" +
              $"• Rival NPC Gods    : {_newGameConfig.RivalGodCount}"
            : $"• 신의 진명 : {trueName}\n" +
              $"• 선택 신격 : {selectedGod.NameKo}\n" +
              $"• 수호 종족 : {selectedSpecies.NameKo}\n\n" +
              $"[{diffPreset.NameKo}]\n" +
              $"{diffPreset.DescriptionKo}\n\n" +
              $"• 초기 보유 신성력 : {diffPreset.PlayerInitialCurrentDivinity} / {diffPreset.PlayerInitialMaxDivinity}\n" +
              $"• 초기 시작 신도   : {diffPreset.PlayerInitialFollowers}명\n" +
              $"• 경쟁 세력 자원   : {rivalPercent}%\n" +
              $"• 월드 크기 및 시드: {mapLen} × {mapLen} (시드: {_newGameConfig.MapSeed})\n" +
              $"• 경쟁 NPC 신의 수 : {_newGameConfig.RivalGodCount}명";

        ApplySetupLabelFontAndText(_worldPreviewBodyLabel, worldSummary, activeFont, isEn ? 15 : 16);
    }

    private string GetCardStatusBadgeText(bool isUnlocked, UnlockVisibility visibility)
    {
        bool isEn = string.Equals(CurrentLanguage, "en", StringComparison.OrdinalIgnoreCase);
        if (isUnlocked)
        {
            return isEn ? "[Unlocked]" : "[해금됨]";
        }

        if (visibility == UnlockVisibility.HiddenMystery)
        {
            return isEn ? "[Locked - Rare]" : "[미해금 - 희귀]";
        }

        return isEn ? "[Locked]" : "[미해금]";
    }

    private static Button CreateCatalogCardButton(
        string icon,
        string displayName,
        string statusTag,
        bool isUnlocked,
        bool isSelectedForPlay,
        bool isInspected,
        Font? font)
    {
        var btn = new Button
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            CustomMinimumSize = new Vector2(260, 108),
            FocusMode = FocusModeEnum.None,
            MouseDefaultCursorShape = CursorShape.PointingHand,
            Text = $"{icon}  {displayName}\n{statusTag}"
        };

        if (font != null)
        {
            btn.AddThemeFontOverride("font", font);
        }
        btn.AddThemeFontSizeOverride("font_size", 18);

        var normalBox = new StyleBoxFlat
        {
            BgColor = isSelectedForPlay
                ? new Color(0.22f, 0.17f, 0.08f, 0.96f)
                : (isUnlocked ? new Color(0.09f, 0.11f, 0.17f, 0.92f) : new Color(0.06f, 0.07f, 0.10f, 0.85f)),
            BorderColor = isSelectedForPlay
                ? new Color(1.0f, 0.84f, 0.38f, 1.0f)
                : (isInspected
                    ? new Color(0.82f, 0.70f, 0.38f, 0.85f)
                    : (isUnlocked ? new Color(0.46f, 0.42f, 0.34f, 0.60f) : new Color(0.28f, 0.28f, 0.32f, 0.45f))),
            BorderWidthLeft = isSelectedForPlay ? 2 : 1,
            BorderWidthTop = isSelectedForPlay ? 2 : 1,
            BorderWidthRight = isSelectedForPlay ? 2 : 1,
            BorderWidthBottom = isSelectedForPlay ? 2 : 1,
            CornerRadiusTopLeft = 4,
            CornerRadiusTopRight = 4,
            CornerRadiusBottomLeft = 4,
            CornerRadiusBottomRight = 4
        };

        var hoverBox = (StyleBoxFlat)normalBox.Duplicate();
        hoverBox.BgColor = isUnlocked
            ? new Color(0.26f, 0.20f, 0.09f, 0.98f)
            : new Color(0.11f, 0.12f, 0.17f, 0.92f);
        hoverBox.BorderColor = isUnlocked
            ? new Color(1.0f, 0.88f, 0.46f, 1.0f)
            : new Color(0.55f, 0.52f, 0.46f, 0.75f);

        btn.AddThemeStyleboxOverride("normal", normalBox);
        btn.AddThemeStyleboxOverride("hover", hoverBox);
        btn.AddThemeStyleboxOverride("pressed", hoverBox);

        Color textColor = isSelectedForPlay
            ? new Color(1.0f, 0.90f, 0.50f, 1.0f)
            : (isUnlocked ? new Color(0.90f, 0.92f, 0.97f, 1.0f) : new Color(0.54f, 0.56f, 0.62f, 0.85f));
        btn.AddThemeColorOverride("font_color", textColor);
        btn.AddThemeColorOverride("font_hover_color", isUnlocked ? new Color(1.0f, 0.92f, 0.56f) : new Color(0.72f, 0.74f, 0.80f));

        return btn;
    }

    private static void ApplySetupFontAndText(Button? button, string text, Font? font, int fontSize)
    {
        if (button == null)
        {
            return;
        }

        button.Text = text;
        if (font != null)
        {
            button.AddThemeFontOverride("font", font);
        }
        button.AddThemeFontSizeOverride("font_size", fontSize);
    }

    private static void ApplySetupLabelFontAndText(Label? label, string text, Font? font, int fontSize)
    {
        if (label == null)
        {
            return;
        }

        label.Text = text;
        if (font != null)
        {
            label.AddThemeFontOverride("font", font);
        }
        label.AddThemeFontSizeOverride("font_size", fontSize);
    }
}
