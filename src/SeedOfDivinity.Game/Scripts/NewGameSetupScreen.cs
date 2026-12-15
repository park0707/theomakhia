using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using Godot;
using SeedOfDivinity.Core.Audio;
using SeedOfDivinity.Core.Civilization;
using SeedOfDivinity.Core.Deterministic;
using SeedOfDivinity.Core.Setup;

namespace SeedOfDivinity.Game.Scripts;

/// <summary>
/// '세계 창조 (New Game Setup)' 독립 씬(<c>res://NewGameSetup.tscn</c>)을 제어하는 전담 화면 컨트롤러입니다.
/// 씬 노드의 배치·여백·글자 크기는 Godot 에디터(<c>.tscn</c>) 설정을 그대로 존중하며,
/// 카탈로그 필터/정렬, 카드 호버·선택 암막 오버레이, 다국어 동기화, 한글 연속 IME 보정 및 초기 세이브 생성을 담당합니다.
/// </summary>
public partial class NewGameSetupScreen : Control
{
    private const int VkBack = 0x08;
    private const int VkEscape = 0x1B;

    [DllImport("user32.dll")]
    private static extern short GetKeyState(int nVirtKey);

    [DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int nVirtKey);

    private enum SetupTab
    {
        DivinityAndName = 0,
        Species = 1,
        WorldRules = 2
    }

    [ExportGroup("1. 프리팹 및 서체 설정")]
    /// <summary>신격·종족 그리드에 인스턴스화되는 개별 카드 프리팹 씬(<c>CatalogCard.tscn</c>)입니다.</summary>
    [Export]
    public PackedScene? CardScene { get; set; }

    /// <summary>한국어 기본 서체입니다. 비워두면 시작 화면과 동일한 <c>ChosunMyeongjo.ttf</c>를 자동 로드합니다.</summary>
    [Export]
    public Font? KoreanFont { get; set; }

    /// <summary>본문·컨트롤 보조 서체입니다. 비워두면 <see cref="KoreanFont"/>(<c>ChosunMyeongjo.ttf</c>)로 통일됩니다.</summary>
    [Export]
    public Font? KoreanBodyFont { get; set; }

    /// <summary>영문 타이틀 표시 서체입니다. 비워두면 <c>Cinzel-Bold.ttf</c>를 자동 로드합니다.</summary>
    [Export]
    public Font? EnglishDisplayFont { get; set; }

    [ExportGroup("2. 카드 오버레이 및 시각 연출 설정")]
    /// <summary>카드를 선택하거나 마우스를 올렸을 때 하단 그라데이션 스크림의 최대 불투명도입니다.</summary>
    [Export(PropertyHint.Range, "0.2,0.98,0.02")]
    public float CardDimAlpha { get; set; } = 0.86f;

    /// <summary>카드 마우스 호버 확대 배율입니다. (기본값 1.0 = 영역 및 배경 이미지 크기 완전 고정)</summary>
    [Export(PropertyHint.Range, "1.0,1.10,0.005")]
    public float CardHoverScale { get; set; } = 1.0f;

    /// <summary>카드 호버 트윈 전환 시간(초)입니다.</summary>
    [Export(PropertyHint.Range, "0.03,0.4,0.01")]
    public float CardHoverDuration { get; set; } = 0.12f;

    /// <summary>상단 탭 전환 페이드인 시간(초)입니다. (0 = 흔들림 없이 즉시 전환)</summary>
    [Export(PropertyHint.Range, "0.0,0.5,0.01")]
    public float TabFadeDuration { get; set; } = 0.0f;

    /// <summary>신격 카테고리별 강조 색상입니다. [0] 자연·천체, [1] 물질·기술, [2] 생명·죽음, [3] 정신·사회·추상</summary>
    [Export]
    public Color[] GodCategoryAccentColors { get; set; } =
    [
        new Color(0.40f, 0.64f, 0.96f),
        new Color(0.88f, 0.55f, 0.28f),
        new Color(0.86f, 0.32f, 0.38f),
        new Color(0.68f, 0.48f, 0.94f)
    ];

    /// <summary>종족 계통별 강조 색상입니다. [0] 인간형, [1] 수인·조인·파충류, [2] 요정·지하·아인종, [3] 몬스터·이형·인공체</summary>
    [Export]
    public Color[] SpeciesCategoryAccentColors { get; set; } =
    [
        new Color(0.92f, 0.78f, 0.42f),
        new Color(0.52f, 0.78f, 0.40f),
        new Color(0.32f, 0.78f, 0.74f),
        new Color(0.84f, 0.38f, 0.60f)
    ];

    [ExportGroup("3. 사운드 설정")]
    /// <summary>화면 클릭 효과음입니다.</summary>
    [Export]
    public AudioStream? ClickSound { get; set; }

    /// <summary>버튼 및 카드 마우스 호버 효과음입니다.</summary>
    [Export]
    public AudioStream? HoverSound { get; set; }

    /// <summary>세계 창조 화면 배경 음악(BGM)입니다.</summary>
    [Export]
    public AudioStream? BackgroundMusic { get; set; }

    /// <summary>배경 음악(BGM) 볼륨(dB)입니다.</summary>
    [Export(PropertyHint.Range, "-40.0,6.0,0.5")]
    public float BackgroundMusicVolumeDb { get; set; } = -8.0f;

    private readonly NewGameConfig _newGameConfig = new();
    private readonly List<GodCatalogEntry> _godCatalog = NewGameSetupCatalog.CreateDefaultGodCatalog();
    private readonly List<SpeciesCatalogEntry> _speciesCatalog = NewGameSetupCatalog.CreateDefaultSpeciesCatalog();
    private readonly DeterministicRng _setupRng = new((ulong)DateTime.UtcNow.Ticks);
    private readonly Queue<string> _pendingTrueNameImeCommits = new();
    private readonly Dictionary<string, Texture2D?> _setupTextureCache = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, Dictionary<string, string>> _i18nTable = new(StringComparer.OrdinalIgnoreCase);

    private SetupTab _activeSetupTab = SetupTab.DivinityAndName;
    private UnlockFilterMode _godFilterMode = UnlockFilterMode.All;
    private CatalogSortMode _godSortMode = CatalogSortMode.DefaultOrder;
    private UnlockFilterMode _speciesFilterMode = UnlockFilterMode.All;
    private CatalogSortMode _speciesSortMode = CatalogSortMode.DefaultOrder;

    private string _currentLanguage = "ko";
    private string _inspectedGodId = "god_war";
    private SpeciesType _inspectedSpecies = SpeciesType.Human;
    private bool _isSyncingSetupUi;

    private Font? _englishWithKoreanFallback;
    private Font? _trueNameFont;
    private Font? _setupIconFont;
    private string _lastTrueNameImeText = string.Empty;
    private int _textLengthBeforePendingIme;
    private bool _isTrueNameImeFlushQueued;

    private AudioStreamPlayer? _clickAudioPlayer;
    private AudioStreamPlayer? _hoverAudioPlayer;
    private AudioStreamPlayer? _bgmAudioPlayer;

    // 공통 헤더 · 탭 · 푸터 노드 참조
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

    // 탭 1: 신격 및 진명 노드 참조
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
    private ScrollContainer? _godScrollContainer;
    private GridContainer? _godCardsGrid;
    private TextureRect? _godEmblemBand;
    private TextureRect? _godPreviewBgArt;
    private Panel? _godEmblemBack;
    private Gradient? _godPreviewEmblemGradient;
    private StyleBoxFlat? _godPreviewEmblemRing;
    private TextureRect? _godPreviewIconRect;
    private Label? _godPreviewIconLabel;
    private Label? _godPreviewHeaderLabel;
    private Label? _godPreviewNameLabel;
    private Label? _godPreviewStatusLabel;
    private Label? _godPreviewTraitTitleLabel;
    private Label? _godPreviewTraitBodyLabel;
    private Label? _godPreviewPowerLabel;

    // 탭 2: 수호 종족 노드 참조
    private Label? _speciesSectionTitleLabel;
    private Button? _btnRandomSpeciesTab;
    private Label? _speciesFilterLabel;
    private Button? _btnSpeciesFilterAll;
    private Button? _btnSpeciesFilterUnlocked;
    private Button? _btnSpeciesFilterLocked;
    private Label? _speciesSortLabel;
    private Button? _btnSpeciesSortDefault;
    private Button? _btnSpeciesSortAlpha;
    private ScrollContainer? _speciesScrollContainer;
    private GridContainer? _speciesCardsGrid;
    private TextureRect? _speciesEmblemBand;
    private TextureRect? _speciesPreviewBgArt;
    private Panel? _speciesEmblemBack;
    private Gradient? _speciesPreviewEmblemGradient;
    private StyleBoxFlat? _speciesPreviewEmblemRing;
    private TextureRect? _speciesPreviewIconRect;
    private Label? _speciesPreviewIconLabel;
    private Label? _speciesPreviewHeaderLabel;
    private Label? _speciesPreviewNameLabel;
    private Label? _speciesPreviewStatusLabel;
    private Label? _speciesPreviewTraitTitleLabel;
    private Label? _speciesPreviewTraitBodyLabel;
    private Label? _speciesPreviewSpecialtyLabel;

    // 탭 3: 세계 규칙 노드 참조
    private Label? _worldSectionTitleLabel;
    private Button? _btnRandomWorldTab;
    private Label? _difficultyGroupLabel;
    private HBoxContainer? _difficultyRow;
    private readonly Dictionary<DifficultyLevel, Button> _difficultyButtons = new();
    private Label? _worldSizeGroupLabel;
    private HBoxContainer? _worldSizeRow;
    private readonly Dictionary<WorldSizePreset, Button> _worldSizeButtons = new();
    private Label? _rivalCountGroupLabel;
    private HBoxContainer? _rivalCountRow;
    private readonly Dictionary<int, Button> _rivalCountButtons = new();
    private Label? _mapSeedGroupLabel;
    private LineEdit? _mapSeedInput;
    private Button? _btnRandomMapSeed;
    private Label? _worldPreviewHeaderLabel;
    private Label? _worldPreviewBodyLabel;

    public override void _Ready()
    {
        _currentLanguage = ResolveInitialLanguage();

        LoadLocalizationTable();
        InitializeFonts();

        CardScene ??= GD.Load<PackedScene>("res://CatalogCard.tscn");

        AudioSettingsData audioSettings = AudioSettingsManager.LoadOrCreate(AudioSettingsData.DefaultVolume);
        AudioSettingsManager.ApplyToAudioServer(audioSettings);
        SetupAudioPlayers();

        BindSceneNodes();
        BindWorldRuleOptionButtons();
        SetupEmblemResources();

        SwitchSetupTab(SetupTab.DivinityAndName);
    }

    public override void _ExitTree()
    {
        _setupTextureCache.Clear();
        _englishWithKoreanFallback = null;
        _trueNameFont = null;
        _setupIconFont = null;
        base._ExitTree();
    }

    private static string ResolveInitialLanguage()
    {
        if (!string.IsNullOrWhiteSpace(MainMenu.ActiveLanguage))
        {
            return string.Equals(MainMenu.ActiveLanguage, "en", StringComparison.OrdinalIgnoreCase) ? "en" : "ko";
        }

        string locale = TranslationServer.GetLocale();
        return locale.StartsWith("en", StringComparison.OrdinalIgnoreCase) ? "en" : "ko";
    }

    private void InitializeFonts()
    {
        KoreanFont ??= GD.Load<Font>("res://Assets/Fonts/ChosunMyeongjo.ttf");
        KoreanBodyFont ??= KoreanFont;
        EnglishDisplayFont ??= GD.Load<Font>("res://Assets/Fonts/Cinzel-Bold.ttf");

        if (EnglishDisplayFont != null && KoreanFont != null)
        {
            var variation = new FontVariation { BaseFont = EnglishDisplayFont };
            variation.Fallbacks.Add(KoreanFont);
            _englishWithKoreanFallback = variation;
        }
        else
        {
            _englishWithKoreanFallback = EnglishDisplayFont ?? KoreanFont;
        }

        _trueNameFont = BuildKoreanCapableInputFont();
        _setupIconFont = BuildSetupIconFont();
    }

    private void BindSceneNodes()
    {
        _btnSetupBackToMenu = GetNodeOrNull<Button>("%BtnSetupBackToMenu");
        _setupTitleLabel = GetNodeOrNull<Label>("%SetupTitleLabel");
        _btnTabDivinity = GetNodeOrNull<Button>("%BtnTabDivinity");
        _btnTabSpecies = GetNodeOrNull<Button>("%BtnTabSpecies");
        _btnTabWorld = GetNodeOrNull<Button>("%BtnTabWorld");

        _tabViewDivinity = GetNodeOrNull<Control>("%TabViewDivinity");
        _tabViewSpecies = GetNodeOrNull<Control>("%TabViewSpecies");
        _tabViewWorld = GetNodeOrNull<Control>("%TabViewWorld");

        _setupFooterSummaryLabel = GetNodeOrNull<Label>("%SetupFooterSummaryLabel");
        _btnSetupAllRandom = GetNodeOrNull<Button>("%BtnSetupAllRandom");
        _btnSetupStartGame = GetNodeOrNull<Button>("%BtnSetupStartGame");

        // 탭 1 서브 씬(SetupTabDivinity.tscn) 내부 노드 바인딩
        Node divScope = (Node?)_tabViewDivinity ?? this;
        _trueNameTitleLabel = divScope.GetNodeOrNull<Label>("%TrueNameTitleLabel");
        _trueNameInput = divScope.GetNodeOrNull<LineEdit>("%TrueNameInput");
        _btnRandomTrueName = divScope.GetNodeOrNull<Button>("%BtnRandomTrueName");
        _btnRandomDivinityTab = divScope.GetNodeOrNull<Button>("%BtnRandomDivinityTab");
        _godFilterLabel = divScope.GetNodeOrNull<Label>("%GodFilterLabel");
        _btnGodFilterAll = divScope.GetNodeOrNull<Button>("%BtnGodFilterAll");
        _btnGodFilterUnlocked = divScope.GetNodeOrNull<Button>("%BtnGodFilterUnlocked");
        _btnGodFilterLocked = divScope.GetNodeOrNull<Button>("%BtnGodFilterLocked");
        _godSortLabel = divScope.GetNodeOrNull<Label>("%GodSortLabel");
        _btnGodSortDefault = divScope.GetNodeOrNull<Button>("%BtnGodSortDefault");
        _btnGodSortAlpha = divScope.GetNodeOrNull<Button>("%BtnGodSortAlpha");
        _godScrollContainer = divScope.GetNodeOrNull<ScrollContainer>("%GodScrollContainer");
        _godCardsGrid = divScope.GetNodeOrNull<GridContainer>("%GodCardsGrid");

        _godEmblemBand = divScope.GetNodeOrNull<TextureRect>("%GodEmblemBand");
        _godPreviewBgArt = divScope.GetNodeOrNull<TextureRect>("%GodPreviewBgArt");
        _godEmblemBack = divScope.GetNodeOrNull<Panel>("%GodEmblemBack");
        _godPreviewIconRect = divScope.GetNodeOrNull<TextureRect>("%GodPreviewIconRect");
        _godPreviewIconLabel = divScope.GetNodeOrNull<Label>("%GodPreviewIconLabel");
        _godPreviewHeaderLabel = divScope.GetNodeOrNull<Label>("%GodPreviewHeaderLabel");
        _godPreviewNameLabel = divScope.GetNodeOrNull<Label>("%GodPreviewNameLabel");
        _godPreviewStatusLabel = divScope.GetNodeOrNull<Label>("%GodPreviewStatusLabel");
        _godPreviewTraitTitleLabel = divScope.GetNodeOrNull<Label>("%GodPreviewTraitTitleLabel");
        _godPreviewTraitBodyLabel = divScope.GetNodeOrNull<Label>("%GodPreviewTraitBodyLabel");
        _godPreviewPowerLabel = divScope.GetNodeOrNull<Label>("%GodPreviewPowerLabel");

        // 탭 2 서브 씬(SetupTabSpecies.tscn) 내부 노드 바인딩
        Node spScope = (Node?)_tabViewSpecies ?? this;
        _speciesSectionTitleLabel = spScope.GetNodeOrNull<Label>("%SpeciesSectionTitleLabel");
        _btnRandomSpeciesTab = spScope.GetNodeOrNull<Button>("%BtnRandomSpeciesTab");
        _speciesFilterLabel = spScope.GetNodeOrNull<Label>("%SpeciesFilterLabel");
        _btnSpeciesFilterAll = spScope.GetNodeOrNull<Button>("%BtnSpeciesFilterAll");
        _btnSpeciesFilterUnlocked = spScope.GetNodeOrNull<Button>("%BtnSpeciesFilterUnlocked");
        _btnSpeciesFilterLocked = spScope.GetNodeOrNull<Button>("%BtnSpeciesFilterLocked");
        _speciesSortLabel = spScope.GetNodeOrNull<Label>("%SpeciesSortLabel");
        _btnSpeciesSortDefault = spScope.GetNodeOrNull<Button>("%BtnSpeciesSortDefault");
        _btnSpeciesSortAlpha = spScope.GetNodeOrNull<Button>("%BtnSpeciesSortAlpha");
        _speciesScrollContainer = spScope.GetNodeOrNull<ScrollContainer>("%SpeciesScrollContainer");
        _speciesCardsGrid = spScope.GetNodeOrNull<GridContainer>("%SpeciesCardsGrid");

        _speciesEmblemBand = spScope.GetNodeOrNull<TextureRect>("%SpeciesEmblemBand");
        _speciesPreviewBgArt = spScope.GetNodeOrNull<TextureRect>("%SpeciesPreviewBgArt");
        _speciesEmblemBack = spScope.GetNodeOrNull<Panel>("%SpeciesEmblemBack");
        _speciesPreviewIconRect = spScope.GetNodeOrNull<TextureRect>("%SpeciesPreviewIconRect");
        _speciesPreviewIconLabel = spScope.GetNodeOrNull<Label>("%SpeciesPreviewIconLabel");
        _speciesPreviewHeaderLabel = spScope.GetNodeOrNull<Label>("%SpeciesPreviewHeaderLabel");
        _speciesPreviewNameLabel = spScope.GetNodeOrNull<Label>("%SpeciesPreviewNameLabel");
        _speciesPreviewStatusLabel = spScope.GetNodeOrNull<Label>("%SpeciesPreviewStatusLabel");
        _speciesPreviewTraitTitleLabel = spScope.GetNodeOrNull<Label>("%SpeciesPreviewTraitTitleLabel");
        _speciesPreviewTraitBodyLabel = spScope.GetNodeOrNull<Label>("%SpeciesPreviewTraitBodyLabel");
        _speciesPreviewSpecialtyLabel = spScope.GetNodeOrNull<Label>("%SpeciesPreviewSpecialtyLabel");

        // 탭 3 서브 씬(SetupTabWorldRules.tscn) 내부 노드 바인딩
        Node worldScope = (Node?)_tabViewWorld ?? this;
        _worldSectionTitleLabel = worldScope.GetNodeOrNull<Label>("%WorldSectionTitleLabel");
        _btnRandomWorldTab = worldScope.GetNodeOrNull<Button>("%BtnRandomWorldTab");
        _difficultyGroupLabel = worldScope.GetNodeOrNull<Label>("%DifficultyGroupLabel");
        _difficultyRow = worldScope.GetNodeOrNull<HBoxContainer>("%DifficultyRow");
        _worldSizeGroupLabel = worldScope.GetNodeOrNull<Label>("%WorldSizeGroupLabel");
        _worldSizeRow = worldScope.GetNodeOrNull<HBoxContainer>("%WorldSizeRow");
        _rivalCountGroupLabel = worldScope.GetNodeOrNull<Label>("%RivalCountGroupLabel");
        _rivalCountRow = worldScope.GetNodeOrNull<HBoxContainer>("%RivalCountRow");
        _mapSeedGroupLabel = worldScope.GetNodeOrNull<Label>("%MapSeedGroupLabel");
        _mapSeedInput = worldScope.GetNodeOrNull<LineEdit>("%MapSeedInput");
        _btnRandomMapSeed = worldScope.GetNodeOrNull<Button>("%BtnRandomMapSeed");
        _worldPreviewHeaderLabel = worldScope.GetNodeOrNull<Label>("%WorldPreviewHeaderLabel");
        _worldPreviewBodyLabel = worldScope.GetNodeOrNull<Label>("%WorldPreviewBodyLabel");

        // 시그널 연결
        if (_btnSetupBackToMenu != null)
        {
            StyleFilterPillButton(_btnSetupBackToMenu, isSelected: false);
            _btnSetupBackToMenu.Pressed += ReturnToMainMenu;
        }

        if (_btnTabDivinity != null)
        {
            _btnTabDivinity.Pressed += () => SwitchSetupTab(SetupTab.DivinityAndName);
        }
        if (_btnTabSpecies != null)
        {
            _btnTabSpecies.Pressed += () => SwitchSetupTab(SetupTab.Species);
        }
        if (_btnTabWorld != null)
        {
            _btnTabWorld.Pressed += () => SwitchSetupTab(SetupTab.WorldRules);
        }

        if (_btnSetupAllRandom != null)
        {
            StyleSetupButton(_btnSetupAllRandom, isSelected: false);
            _btnSetupAllRandom.Pressed += OnSetupAllRandomPressed;
        }
        if (_btnSetupStartGame != null)
        {
            StyleSetupButton(_btnSetupStartGame, isSelected: false);
            _btnSetupStartGame.Pressed += OnSetupStartGamePressed;
        }

        if (_trueNameInput != null)
        {
            // Godot 내부 max_length가 8번째 한글 음절 조합(ime_text)을 차단하지 않도록 0으로 두고 C#에서 8글자 클램핑을 수행합니다.
            _trueNameInput.MaxLength = 0;
            _trueNameInput.Text = _newGameConfig.GodTrueName;
            if (_trueNameFont != null)
            {
                _trueNameInput.AddThemeFontOverride("font", _trueNameFont);
            }
            _trueNameInput.FocusEntered += OnTrueNameInputFocusEntered;
            _trueNameInput.FocusExited += CommitActiveTrueNameImeComposition;
            _trueNameInput.TextChanged += OnTrueNameInputTextChanged;
        }

        if (_btnRandomTrueName != null)
        {
            StyleFilterPillButton(_btnRandomTrueName, isSelected: false);
            _btnRandomTrueName.Pressed += OnRandomTrueNamePressed;
        }
        if (_btnRandomDivinityTab != null)
        {
            StyleSetupButton(_btnRandomDivinityTab, isSelected: false);
            _btnRandomDivinityTab.Pressed += OnRandomDivinityTabPressed;
        }

        if (_btnGodFilterAll != null) _btnGodFilterAll.Pressed += () => SetGodFilterMode(UnlockFilterMode.All);
        if (_btnGodFilterUnlocked != null) _btnGodFilterUnlocked.Pressed += () => SetGodFilterMode(UnlockFilterMode.UnlockedOnly);
        if (_btnGodFilterLocked != null) _btnGodFilterLocked.Pressed += () => SetGodFilterMode(UnlockFilterMode.LockedOnly);
        if (_btnGodSortDefault != null) _btnGodSortDefault.Pressed += () => SetGodSortMode(CatalogSortMode.DefaultOrder);
        if (_btnGodSortAlpha != null) _btnGodSortAlpha.Pressed += () => SetGodSortMode(CatalogSortMode.Alphabetical);

        if (_btnRandomSpeciesTab != null)
        {
            StyleSetupButton(_btnRandomSpeciesTab, isSelected: false);
            _btnRandomSpeciesTab.Pressed += OnRandomSpeciesTabPressed;
        }

        if (_btnSpeciesFilterAll != null) _btnSpeciesFilterAll.Pressed += () => SetSpeciesFilterMode(UnlockFilterMode.All);
        if (_btnSpeciesFilterUnlocked != null) _btnSpeciesFilterUnlocked.Pressed += () => SetSpeciesFilterMode(UnlockFilterMode.UnlockedOnly);
        if (_btnSpeciesFilterLocked != null) _btnSpeciesFilterLocked.Pressed += () => SetSpeciesFilterMode(UnlockFilterMode.LockedOnly);
        if (_btnSpeciesSortDefault != null) _btnSpeciesSortDefault.Pressed += () => SetSpeciesSortMode(CatalogSortMode.DefaultOrder);
        if (_btnSpeciesSortAlpha != null) _btnSpeciesSortAlpha.Pressed += () => SetSpeciesSortMode(CatalogSortMode.Alphabetical);

        if (_btnRandomWorldTab != null)
        {
            StyleSetupButton(_btnRandomWorldTab, isSelected: false);
            _btnRandomWorldTab.Pressed += OnRandomWorldTabPressed;
        }

        if (_mapSeedInput != null)
        {
            _mapSeedInput.Text = _newGameConfig.MapSeed.ToString();
            if (EnglishDisplayFont != null)
            {
                _mapSeedInput.AddThemeFontOverride("font", EnglishDisplayFont);
            }
            _mapSeedInput.TextChanged += OnMapSeedTextChanged;
        }

        if (_btnRandomMapSeed != null)
        {
            StyleFilterPillButton(_btnRandomMapSeed, isSelected: false);
            _btnRandomMapSeed.Pressed += () =>
            {
                _newGameConfig.MapSeed = (ulong)_setupRng.NextInt(10000000, 99999999);
                RefreshWorldTabUi();
                RefreshSetupFooterAndWorldPreview();
            };
        }
    }

    /// <summary>
    /// <c>SetupTabWorldRules.tscn</c>에 배치된 난이도·월드 크기·경쟁 신 개수 버튼을 바인딩합니다.
    /// (노드가 없을 경우에만 동적 생성으로 안전하게 폴백합니다.)
    /// </summary>
    private void BindWorldRuleOptionButtons()
    {
        Node worldScope = (Node?)_tabViewWorld ?? this;

        _difficultyButtons.Clear();
        (DifficultyLevel Level, string NodeName)[] diffMap =
        [
            (DifficultyLevel.Mortal, "%BtnDiffMortal"),
            (DifficultyLevel.Demigod, "%BtnDiffDemigod"),
            (DifficultyLevel.Theomakhia, "%BtnDiffTheomakhia"),
            (DifficultyLevel.Twilight, "%BtnDiffTwilight")
        ];
        foreach (var (level, nodeName) in diffMap)
        {
            Button? btn = worldScope.GetNodeOrNull<Button>(nodeName);
            if (btn == null && _difficultyRow != null)
            {
                btn = new Button
                {
                    SizeFlagsHorizontal = SizeFlags.ExpandFill,
                    CustomMinimumSize = new Vector2(160, 44),
                    FocusMode = FocusModeEnum.None,
                    MouseDefaultCursorShape = CursorShape.PointingHand
                };
                _difficultyRow.AddChild(btn);
            }

            if (btn != null)
            {
                DifficultyLevel captured = level;
                btn.Pressed += () =>
                {
                    _newGameConfig.Difficulty = captured;
                    RefreshWorldTabUi();
                    RefreshSetupFooterAndWorldPreview();
                };
                _difficultyButtons[level] = btn;
            }
        }

        _worldSizeButtons.Clear();
        (WorldSizePreset Preset, string NodeName)[] sizeMap =
        [
            (WorldSizePreset.Small, "%BtnSizeSmall"),
            (WorldSizePreset.Standard, "%BtnSizeStandard"),
            (WorldSizePreset.Large, "%BtnSizeLarge")
        ];
        foreach (var (sizePreset, nodeName) in sizeMap)
        {
            Button? btn = worldScope.GetNodeOrNull<Button>(nodeName);
            if (btn == null && _worldSizeRow != null)
            {
                btn = new Button
                {
                    SizeFlagsHorizontal = SizeFlags.ExpandFill,
                    CustomMinimumSize = new Vector2(180, 44),
                    FocusMode = FocusModeEnum.None,
                    MouseDefaultCursorShape = CursorShape.PointingHand
                };
                _worldSizeRow.AddChild(btn);
            }

            if (btn != null)
            {
                WorldSizePreset captured = sizePreset;
                btn.Pressed += () =>
                {
                    _newGameConfig.WorldSize = captured;
                    RefreshWorldTabUi();
                    RefreshSetupFooterAndWorldPreview();
                };
                _worldSizeButtons[sizePreset] = btn;
            }
        }

        _rivalCountButtons.Clear();
        for (int count = 1; count <= 5; count++)
        {
            Button? btn = worldScope.GetNodeOrNull<Button>($"%BtnRival{count}");
            if (btn == null && _rivalCountRow != null)
            {
                btn = new Button
                {
                    SizeFlagsHorizontal = SizeFlags.ExpandFill,
                    CustomMinimumSize = new Vector2(100, 42),
                    FocusMode = FocusModeEnum.None,
                    MouseDefaultCursorShape = CursorShape.PointingHand
                };
                _rivalCountRow.AddChild(btn);
            }

            if (btn != null)
            {
                int capturedCount = count;
                btn.Pressed += () =>
                {
                    _newGameConfig.RivalGodCount = capturedCount;
                    RefreshWorldTabUi();
                    RefreshSetupFooterAndWorldPreview();
                };
                _rivalCountButtons[count] = btn;
            }
        }
    }

    private void SetupEmblemResources()
    {
        _godPreviewEmblemGradient = CreateEmblemBandGradient();
        if (_godEmblemBand != null)
        {
            _godEmblemBand.Texture = new GradientTexture2D { Gradient = _godPreviewEmblemGradient, Width = 256, Height = 8 };
        }
        _godPreviewEmblemRing = PrepareEmblemBackRing(_godEmblemBack);
        if (_godPreviewIconLabel != null && _setupIconFont != null)
        {
            _godPreviewIconLabel.AddThemeFontOverride("font", _setupIconFont);
        }

        _speciesPreviewEmblemGradient = CreateEmblemBandGradient();
        if (_speciesEmblemBand != null)
        {
            _speciesEmblemBand.Texture = new GradientTexture2D { Gradient = _speciesPreviewEmblemGradient, Width = 256, Height = 8 };
        }
        _speciesPreviewEmblemRing = PrepareEmblemBackRing(_speciesEmblemBack);
        if (_speciesPreviewIconLabel != null && _setupIconFont != null)
        {
            _speciesPreviewIconLabel.AddThemeFontOverride("font", _setupIconFont);
        }
    }

    private static Gradient CreateEmblemBandGradient() => new()
    {
        Offsets = [0.0f, 0.5f, 1.0f],
        Colors = [new Color(0, 0, 0, 0), new Color(0.82f, 0.70f, 0.38f, 0.35f), new Color(0, 0, 0, 0)]
    };

    private StyleBoxFlat PrepareEmblemBackRing(Panel? panel)
    {
        bool hasRingTex = LoadCachedTexture("res://Assets/Images/Ui/emblem_ring.png") != null;
        var ring = new StyleBoxFlat
        {
            BgColor = new Color(0.04f, 0.05f, 0.09f, 0.92f),
            BorderColor = new Color(0.82f, 0.70f, 0.38f, 0.9f),
            BorderWidthLeft = hasRingTex ? 0 : 2,
            BorderWidthTop = hasRingTex ? 0 : 2,
            BorderWidthRight = hasRingTex ? 0 : 2,
            BorderWidthBottom = hasRingTex ? 0 : 2,
            CornerRadiusTopLeft = 56,
            CornerRadiusTopRight = 56,
            CornerRadiusBottomLeft = 56,
            CornerRadiusBottomRight = 56,
            ShadowColor = new Color(0.82f, 0.70f, 0.38f, 0.35f),
            ShadowSize = 14
        };
        panel?.AddThemeStyleboxOverride("panel", ring);
        return ring;
    }

    private void SwitchSetupTab(SetupTab tab)
    {
        CommitActiveTrueNameImeComposition();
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

        StyleSetupButton(_btnTabDivinity, isSelected: tab == SetupTab.DivinityAndName);
        StyleSetupButton(_btnTabSpecies, isSelected: tab == SetupTab.Species);
        StyleSetupButton(_btnTabWorld, isSelected: tab == SetupTab.WorldRules);

        RefreshAllSetupTabsUi();

        Control? activeView = tab switch
        {
            SetupTab.DivinityAndName => _tabViewDivinity,
            SetupTab.Species => _tabViewSpecies,
            _ => _tabViewWorld
        };
        if (activeView != null && TabFadeDuration > 0.0f && activeView.IsInsideTree())
        {
            activeView.Modulate = new Color(1, 1, 1, 0);
            var fadeTween = activeView.CreateTween();
            fadeTween.SetTrans(Tween.TransitionType.Sine);
            fadeTween.SetEase(Tween.EaseType.Out);
            fadeTween.TweenProperty(activeView, "modulate:a", 1.0f, TabFadeDuration);
        }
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
        ResetTrueNameImeState();
        _newGameConfig.GodTrueName = NewGameSetupCatalog.RollRandomTrueName(
            _currentLanguage,
            _setupRng,
            _newGameConfig.GodTrueName);
        RefreshDivinityTabUi();
        RefreshSetupFooterAndWorldPreview();
    }

    private void OnRandomDivinityTabPressed()
    {
        ResetTrueNameImeState();
        _newGameConfig.GodTrueName = NewGameSetupCatalog.RollRandomTrueName(
            _currentLanguage,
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
        ResetTrueNameImeState();
        NewGameSetupCatalog.RollAllRandom(
            _newGameConfig,
            _godCatalog,
            _speciesCatalog,
            _currentLanguage,
            _setupRng);
        _inspectedGodId = _newGameConfig.SelectedGodId;
        _inspectedSpecies = _newGameConfig.SelectedSpecies;

        RefreshAllSetupTabsUi();
    }

    private void ReturnToMainMenu()
    {
        CommitActiveTrueNameImeComposition();
        MainMenu.ActiveLanguage = _currentLanguage;
        GetTree().ChangeSceneToFile("res://MainMenu.tscn");
    }

    private void OnSetupStartGamePressed()
    {
        CommitActiveTrueNameImeComposition();
        string fallbackName = NewGameSetupCatalog.RollRandomTrueName(_currentLanguage, _setupRng);
        var initialSave = _newGameConfig.ToInitialSaveData(fallbackName);

        SaveGameManager.DeleteSave();
        SaveGameManager.SaveGame(initialSave);
        SaveGameManager.PendingLoadData = initialSave;

        GD.Print($"[NewGameSetup] 세계 창조 완료: 진명={initialSave.GodTrueName}, 신격={initialSave.SelectedGodId}, 종족={(SpeciesType)initialSave.SelectedSpecies}, 난이도={(DifficultyLevel)initialSave.Difficulty}, 맵={initialSave.MapWidth}x{initialSave.MapHeight}");
        GetTree().ChangeSceneToFile("res://Main.tscn");
    }

    /// <summary>
    /// 현재 표시 언어에 맞춰 모든 탭·카드·프리뷰·푸터 텍스트와 서체를 갱신합니다.
    /// 에디터(<c>.tscn</c>)에서 지정한 노드 위치·영역 크기·글자 크기(<c>font_size</c>)는 덮어쓰지 않고 그대로 보존합니다.
    /// </summary>
    private void RefreshAllSetupTabsUi()
    {
        bool isEn = string.Equals(_currentLanguage, "en", StringComparison.OrdinalIgnoreCase);
        Font? displayFont = isEn ? _englishWithKoreanFallback : KoreanFont;
        Font? bodyFont = isEn ? _englishWithKoreanFallback : (KoreanBodyFont ?? KoreanFont);

        ApplyButtonTextAndFont(_btnSetupBackToMenu, GetLocalizedString("setup.back_to_menu"), bodyFont);
        ApplyLabelTextAndFont(_setupTitleLabel, GetLocalizedString("setup.title"), displayFont);

        ApplyButtonTextAndFont(_btnTabDivinity, GetLocalizedString("setup.tab_divinity"), displayFont);
        ApplyButtonTextAndFont(_btnTabSpecies, GetLocalizedString("setup.tab_species"), displayFont);
        ApplyButtonTextAndFont(_btnTabWorld, GetLocalizedString("setup.tab_world"), displayFont);

        StyleSetupButton(_btnTabDivinity, isSelected: _activeSetupTab == SetupTab.DivinityAndName);
        StyleSetupButton(_btnTabSpecies, isSelected: _activeSetupTab == SetupTab.Species);
        StyleSetupButton(_btnTabWorld, isSelected: _activeSetupTab == SetupTab.WorldRules);

        ApplyButtonTextAndFont(_btnSetupAllRandom, GetLocalizedString("setup.btn_all_random"), bodyFont);
        ApplyButtonTextAndFont(_btnSetupStartGame, GetLocalizedString("setup.btn_start_game"), displayFont);

        RefreshDivinityTabUi();
        RefreshSpeciesTabUi();
        RefreshWorldTabUi();
        RefreshSetupFooterAndWorldPreview();
    }

    private void RefreshDivinityTabUi()
    {
        bool isEn = string.Equals(_currentLanguage, "en", StringComparison.OrdinalIgnoreCase);
        Font? displayFont = isEn ? _englishWithKoreanFallback : KoreanFont;
        Font? bodyFont = isEn ? _englishWithKoreanFallback : (KoreanBodyFont ?? KoreanFont);

        ApplyLabelTextAndFont(_trueNameTitleLabel, GetLocalizedString("setup.true_name_label"), bodyFont);
        ApplyButtonTextAndFont(_btnRandomTrueName, GetLocalizedString("setup.btn_random_name"), bodyFont);
        ApplyButtonTextAndFont(_btnRandomDivinityTab, GetLocalizedString("setup.btn_random_divinity_tab"), bodyFont);

        if (_trueNameInput != null && _trueNameInput.Text != _newGameConfig.GodTrueName)
        {
            _isSyncingSetupUi = true;
            _trueNameInput.Text = _newGameConfig.GodTrueName;
            _isSyncingSetupUi = false;
        }

        ApplyLabelTextAndFont(_godFilterLabel, GetLocalizedString("setup.filter_label"), bodyFont);
        ApplyButtonTextAndFont(_btnGodFilterAll, GetLocalizedString("setup.filter_all"), bodyFont);
        ApplyButtonTextAndFont(_btnGodFilterUnlocked, GetLocalizedString("setup.filter_unlocked"), bodyFont);
        ApplyButtonTextAndFont(_btnGodFilterLocked, GetLocalizedString("setup.filter_locked"), bodyFont);

        StyleFilterPillButton(_btnGodFilterAll, isSelected: _godFilterMode == UnlockFilterMode.All);
        StyleFilterPillButton(_btnGodFilterUnlocked, isSelected: _godFilterMode == UnlockFilterMode.UnlockedOnly);
        StyleFilterPillButton(_btnGodFilterLocked, isSelected: _godFilterMode == UnlockFilterMode.LockedOnly);

        ApplyLabelTextAndFont(_godSortLabel, GetLocalizedString("setup.sort_label"), bodyFont);
        ApplyButtonTextAndFont(_btnGodSortDefault, GetLocalizedString("setup.sort_default"), bodyFont);
        ApplyButtonTextAndFont(_btnGodSortAlpha, GetLocalizedString("setup.sort_alpha"), bodyFont);

        StyleFilterPillButton(_btnGodSortDefault, isSelected: _godSortMode == CatalogSortMode.DefaultOrder);
        StyleFilterPillButton(_btnGodSortAlpha, isSelected: _godSortMode == CatalogSortMode.Alphabetical);

        if (_godCardsGrid != null)
        {
            int prevScroll = _godScrollContainer?.ScrollVertical ?? 0;

            foreach (Node child in _godCardsGrid.GetChildren())
            {
                _godCardsGrid.RemoveChild(child);
                child.QueueFree();
            }

            var visibleGods = NewGameSetupCatalog.FilterAndSortGods(
                _godCatalog,
                _godFilterMode,
                _godSortMode,
                _currentLanguage);

            foreach (var god in visibleGods)
            {
                bool isSelectedForPlay = string.Equals(god.Id, _newGameConfig.SelectedGodId, StringComparison.OrdinalIgnoreCase);
                bool isInspected = string.Equals(god.Id, _inspectedGodId, StringComparison.OrdinalIgnoreCase);
                bool hideArt = !god.IsUnlocked && god.Visibility == UnlockVisibility.HiddenMystery;

                var cardBtn = CreateCatalogCardInstance(
                    displayName: god.GetDisplayName(_currentLanguage),
                    isUnlocked: god.IsUnlocked,
                    isSelectedForPlay: isSelectedForPlay,
                    isInspected: isInspected,
                    font: displayFont,
                    iconSymbol: GetCardIconSymbol(god.IconSymbol, god.IsUnlocked, god.Visibility),
                    accentColor: GetGodAccentColor(god),
                    cardBgTexture: hideArt ? null : LoadCachedTexture($"res://Assets/Images/Gods/card_{god.Id}.png"),
                    iconTexture: hideArt ? null : LoadCachedTexture($"res://Assets/Images/Gods/icon_{god.Id}.png"));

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

            if (_godScrollContainer != null)
            {
                int targetScroll = prevScroll;
                Callable.From(() =>
                {
                    if (_godScrollContainer != null && IsInstanceValid(_godScrollContainer))
                    {
                        _godScrollContainer.ScrollVertical = targetScroll;
                    }
                }).CallDeferred();
            }
        }

        var previewGod = _godCatalog.FirstOrDefault(g => string.Equals(g.Id, _inspectedGodId, StringComparison.OrdinalIgnoreCase))
                         ?? _godCatalog.First(g => string.Equals(g.Id, _newGameConfig.SelectedGodId, StringComparison.OrdinalIgnoreCase));

        ApplyLabelTextAndFont(_godPreviewHeaderLabel, GetLocalizedString("setup.preview_divinity_header"), bodyFont);
        bool hidePreviewGodArt = !previewGod.IsUnlocked && previewGod.Visibility == UnlockVisibility.HiddenMystery;
        UpdatePreviewEmblem(
            _godPreviewIconLabel,
            _godPreviewIconRect,
            _godPreviewEmblemGradient,
            _godPreviewEmblemRing,
            GetCardIconSymbol(previewGod.IconSymbol, previewGod.IsUnlocked, previewGod.Visibility),
            GetGodAccentColor(previewGod),
            previewGod.IsUnlocked,
            hidePreviewGodArt ? null : LoadCachedTexture($"res://Assets/Images/Gods/icon_{previewGod.Id}.png"),
            _godPreviewBgArt,
            hidePreviewGodArt ? null : LoadCachedTexture($"res://Assets/Images/Gods/card_{previewGod.Id}.png"));

        ApplyLabelTextAndFont(_godPreviewNameLabel, previewGod.GetDisplayName(_currentLanguage), displayFont);
        ApplyLabelTextAndFont(_godPreviewStatusLabel, previewGod.GetUnlockConditionText(_currentLanguage), bodyFont);
        _godPreviewStatusLabel?.AddThemeColorOverride("font_color", previewGod.IsUnlocked ? new Color(0.58f, 0.88f, 0.64f) : new Color(0.95f, 0.62f, 0.52f));

        ApplyLabelTextAndFont(_godPreviewTraitTitleLabel, GetLocalizedString("setup.preview_trait_title"), displayFont);
        ApplyLabelTextAndFont(_godPreviewTraitBodyLabel, previewGod.GetTraitPreview(_currentLanguage), bodyFont);
        ApplyLabelTextAndFont(_godPreviewPowerLabel, $"{GetLocalizedString("setup.preview_starting_power")}: {previewGod.GetStartingPower(_currentLanguage)}", bodyFont);
    }

    private void RefreshSpeciesTabUi()
    {
        bool isEn = string.Equals(_currentLanguage, "en", StringComparison.OrdinalIgnoreCase);
        Font? displayFont = isEn ? _englishWithKoreanFallback : KoreanFont;
        Font? bodyFont = isEn ? _englishWithKoreanFallback : (KoreanBodyFont ?? KoreanFont);

        ApplyLabelTextAndFont(_speciesSectionTitleLabel, GetLocalizedString("setup.species_section_title"), bodyFont);
        ApplyButtonTextAndFont(_btnRandomSpeciesTab, GetLocalizedString("setup.btn_random_species_tab"), bodyFont);

        ApplyLabelTextAndFont(_speciesFilterLabel, GetLocalizedString("setup.filter_label"), bodyFont);
        ApplyButtonTextAndFont(_btnSpeciesFilterAll, GetLocalizedString("setup.filter_all"), bodyFont);
        ApplyButtonTextAndFont(_btnSpeciesFilterUnlocked, GetLocalizedString("setup.filter_unlocked"), bodyFont);
        ApplyButtonTextAndFont(_btnSpeciesFilterLocked, GetLocalizedString("setup.filter_locked"), bodyFont);

        StyleFilterPillButton(_btnSpeciesFilterAll, isSelected: _speciesFilterMode == UnlockFilterMode.All);
        StyleFilterPillButton(_btnSpeciesFilterUnlocked, isSelected: _speciesFilterMode == UnlockFilterMode.UnlockedOnly);
        StyleFilterPillButton(_btnSpeciesFilterLocked, isSelected: _speciesFilterMode == UnlockFilterMode.LockedOnly);

        ApplyLabelTextAndFont(_speciesSortLabel, GetLocalizedString("setup.sort_label"), bodyFont);
        ApplyButtonTextAndFont(_btnSpeciesSortDefault, GetLocalizedString("setup.sort_default"), bodyFont);
        ApplyButtonTextAndFont(_btnSpeciesSortAlpha, GetLocalizedString("setup.sort_alpha"), bodyFont);

        StyleFilterPillButton(_btnSpeciesSortDefault, isSelected: _speciesSortMode == CatalogSortMode.DefaultOrder);
        StyleFilterPillButton(_btnSpeciesSortAlpha, isSelected: _speciesSortMode == CatalogSortMode.Alphabetical);

        if (_speciesCardsGrid != null)
        {
            int prevScroll = _speciesScrollContainer?.ScrollVertical ?? 0;

            foreach (Node child in _speciesCardsGrid.GetChildren())
            {
                _speciesCardsGrid.RemoveChild(child);
                child.QueueFree();
            }

            var visibleSpecies = NewGameSetupCatalog.FilterAndSortSpecies(
                _speciesCatalog,
                _speciesFilterMode,
                _speciesSortMode,
                _currentLanguage);

            foreach (var sp in visibleSpecies)
            {
                bool isSelectedForPlay = sp.Species == _newGameConfig.SelectedSpecies;
                bool isInspected = sp.Species == _inspectedSpecies;
                bool hideArt = !sp.IsUnlocked && sp.Visibility == UnlockVisibility.HiddenMystery;
                string speciesKey = sp.Species.ToString().ToLowerInvariant();

                var cardBtn = CreateCatalogCardInstance(
                    displayName: sp.GetDisplayName(_currentLanguage),
                    isUnlocked: sp.IsUnlocked,
                    isSelectedForPlay: isSelectedForPlay,
                    isInspected: isInspected,
                    font: displayFont,
                    iconSymbol: GetCardIconSymbol(sp.IconSymbol, sp.IsUnlocked, sp.Visibility),
                    accentColor: GetSpeciesAccentColor(sp),
                    cardBgTexture: hideArt ? null : LoadCachedTexture($"res://Assets/Images/Species/card_{speciesKey}.png"),
                    iconTexture: hideArt ? null : LoadCachedTexture($"res://Assets/Images/Species/icon_{speciesKey}.png"));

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

            if (_speciesScrollContainer != null)
            {
                int targetScroll = prevScroll;
                Callable.From(() =>
                {
                    if (_speciesScrollContainer != null && IsInstanceValid(_speciesScrollContainer))
                    {
                        _speciesScrollContainer.ScrollVertical = targetScroll;
                    }
                }).CallDeferred();
            }
        }

        var previewSpecies = _speciesCatalog.FirstOrDefault(s => s.Species == _inspectedSpecies)
                             ?? _speciesCatalog.First(s => s.Species == _newGameConfig.SelectedSpecies);

        ApplyLabelTextAndFont(_speciesPreviewHeaderLabel, GetLocalizedString("setup.preview_species_header"), bodyFont);
        bool hidePreviewSpeciesArt = !previewSpecies.IsUnlocked && previewSpecies.Visibility == UnlockVisibility.HiddenMystery;
        string previewSpeciesKey = previewSpecies.Species.ToString().ToLowerInvariant();
        UpdatePreviewEmblem(
            _speciesPreviewIconLabel,
            _speciesPreviewIconRect,
            _speciesPreviewEmblemGradient,
            _speciesPreviewEmblemRing,
            GetCardIconSymbol(previewSpecies.IconSymbol, previewSpecies.IsUnlocked, previewSpecies.Visibility),
            GetSpeciesAccentColor(previewSpecies),
            previewSpecies.IsUnlocked,
            hidePreviewSpeciesArt ? null : LoadCachedTexture($"res://Assets/Images/Species/icon_{previewSpeciesKey}.png"),
            _speciesPreviewBgArt,
            hidePreviewSpeciesArt ? null : LoadCachedTexture($"res://Assets/Images/Species/card_{previewSpeciesKey}.png"));

        ApplyLabelTextAndFont(_speciesPreviewNameLabel, previewSpecies.GetDisplayName(_currentLanguage), displayFont);
        ApplyLabelTextAndFont(_speciesPreviewStatusLabel, previewSpecies.GetUnlockConditionText(_currentLanguage), bodyFont);
        _speciesPreviewStatusLabel?.AddThemeColorOverride("font_color", previewSpecies.IsUnlocked ? new Color(0.58f, 0.88f, 0.64f) : new Color(0.95f, 0.62f, 0.52f));

        ApplyLabelTextAndFont(_speciesPreviewTraitTitleLabel, GetLocalizedString("setup.preview_trait_title"), displayFont);
        ApplyLabelTextAndFont(_speciesPreviewTraitBodyLabel, previewSpecies.GetTraitPreview(_currentLanguage), bodyFont);
        ApplyLabelTextAndFont(_speciesPreviewSpecialtyLabel, previewSpecies.GetSpecialtySummary(_currentLanguage), bodyFont);
    }

    private void RefreshWorldTabUi()
    {
        bool isEn = string.Equals(_currentLanguage, "en", StringComparison.OrdinalIgnoreCase);
        Font? displayFont = isEn ? _englishWithKoreanFallback : KoreanFont;
        Font? bodyFont = isEn ? _englishWithKoreanFallback : (KoreanBodyFont ?? KoreanFont);

        ApplyLabelTextAndFont(_worldSectionTitleLabel, GetLocalizedString("setup.world_section_title"), bodyFont);
        ApplyButtonTextAndFont(_btnRandomWorldTab, GetLocalizedString("setup.btn_random_world_tab"), bodyFont);

        ApplyLabelTextAndFont(_difficultyGroupLabel, GetLocalizedString("setup.difficulty_label"), displayFont);
        foreach (var (level, btn) in _difficultyButtons)
        {
            var preset = NewGameSetupCatalog.GetDifficultyPreset(level);
            ApplyButtonTextAndFont(btn, preset.GetName(_currentLanguage), bodyFont);
            StyleFilterPillButton(btn, isSelected: _newGameConfig.Difficulty == level);
        }

        ApplyLabelTextAndFont(_worldSizeGroupLabel, GetLocalizedString("setup.world_size_label"), displayFont);
        foreach (var (sizePreset, btn) in _worldSizeButtons)
        {
            string key = sizePreset switch
            {
                WorldSizePreset.Small => "setup.size_small",
                WorldSizePreset.Large => "setup.size_large",
                _ => "setup.size_standard"
            };
            ApplyButtonTextAndFont(btn, GetLocalizedString(key), bodyFont);
            StyleFilterPillButton(btn, isSelected: _newGameConfig.WorldSize == sizePreset);
        }

        ApplyLabelTextAndFont(_rivalCountGroupLabel, GetLocalizedString("setup.rival_count_label"), displayFont);
        foreach (var (count, btn) in _rivalCountButtons)
        {
            string label = isEn ? $"{count} God{(count > 1 ? "s" : "")}" : $"{count}명";
            ApplyButtonTextAndFont(btn, label, bodyFont);
            StyleFilterPillButton(btn, isSelected: _newGameConfig.RivalGodCount == count);
        }

        ApplyLabelTextAndFont(_mapSeedGroupLabel, GetLocalizedString("setup.seed_label"), displayFont);
        ApplyButtonTextAndFont(_btnRandomMapSeed, GetLocalizedString("setup.btn_random_seed"), bodyFont);

        if (_mapSeedInput != null && _mapSeedInput.Text != _newGameConfig.MapSeed.ToString())
        {
            _isSyncingSetupUi = true;
            _mapSeedInput.Text = _newGameConfig.MapSeed.ToString();
            _isSyncingSetupUi = false;
        }
    }

    private void RefreshSetupFooterAndWorldPreview()
    {
        bool isEn = string.Equals(_currentLanguage, "en", StringComparison.OrdinalIgnoreCase);
        Font? displayFont = isEn ? _englishWithKoreanFallback : KoreanFont;
        Font? bodyFont = isEn ? _englishWithKoreanFallback : (KoreanBodyFont ?? KoreanFont);

        var selectedGod = _godCatalog.FirstOrDefault(g => string.Equals(g.Id, _newGameConfig.SelectedGodId, StringComparison.OrdinalIgnoreCase)) ?? _godCatalog[0];
        var selectedSpecies = _speciesCatalog.FirstOrDefault(s => s.Species == _newGameConfig.SelectedSpecies) ?? _speciesCatalog[0];
        var diffPreset = NewGameSetupCatalog.GetDifficultyPreset(_newGameConfig.Difficulty);
        int mapLen = (int)_newGameConfig.WorldSize;
        string trueName = string.IsNullOrWhiteSpace(_newGameConfig.GodTrueName) ? "—" : _newGameConfig.GodTrueName.Trim();

        string footerText = isEn
            ? $"True Name: {trueName}   ·   Divinity: {selectedGod.NameEn}   ·   Species: {selectedSpecies.NameEn}   ·   Difficulty: {diffPreset.NameEn}   ·   Map: {mapLen}×{mapLen} ({_newGameConfig.RivalGodCount} Rivals)"
            : $"진명: {trueName}   ·   신격: {selectedGod.NameKo}   ·   종족: {selectedSpecies.NameKo}   ·   난이도: {diffPreset.NameKo}   ·   월드: {mapLen}×{mapLen} (경쟁 신 {_newGameConfig.RivalGodCount}명)";

        ApplyLabelTextAndFont(_setupFooterSummaryLabel, footerText, bodyFont);
        ApplyLabelTextAndFont(_worldPreviewHeaderLabel, GetLocalizedString("setup.world_preview_header"), displayFont);

        int rivalPercent = diffPreset.RivalResourceMultiplierPermille / 10;
        string worldSummary = isEn
            ? $"• True Name : {trueName}\n" +
              $"• Divinity  : {selectedGod.NameEn}\n" +
              $"• Species   : {selectedSpecies.NameEn}\n\n" +
              $"{diffPreset.NameEn}\n" +
              $"{diffPreset.DescriptionEn}\n\n" +
              $"• Starting Divinity : {diffPreset.PlayerInitialCurrentDivinity} / {diffPreset.PlayerInitialMaxDivinity}\n" +
              $"• Starting Followers: {diffPreset.PlayerInitialFollowers}\n" +
              $"• Rival Resources   : {rivalPercent}%\n" +
              $"• World Map Size    : {mapLen} × {mapLen} (Seed: {_newGameConfig.MapSeed})\n" +
              $"• Rival NPC Gods    : {_newGameConfig.RivalGodCount}"
            : $"• 신의 진명 : {trueName}\n" +
              $"• 선택 신격 : {selectedGod.NameKo}\n" +
              $"• 수호 종족 : {selectedSpecies.NameKo}\n\n" +
              $"{diffPreset.NameKo}\n" +
              $"{diffPreset.DescriptionKo}\n\n" +
              $"• 초기 보유 신성력 : {diffPreset.PlayerInitialCurrentDivinity} / {diffPreset.PlayerInitialMaxDivinity}\n" +
              $"• 초기 시작 신도   : {diffPreset.PlayerInitialFollowers}명\n" +
              $"• 경쟁 세력 자원   : {rivalPercent}%\n" +
              $"• 월드 크기 및 시드: {mapLen} × {mapLen} (시드: {_newGameConfig.MapSeed})\n" +
              $"• 경쟁 NPC 신의 수 : {_newGameConfig.RivalGodCount}명";

        ApplyLabelTextAndFont(_worldPreviewBodyLabel, worldSummary, bodyFont);
    }

    /// <summary>
    /// <c>CatalogCard.tscn</c>을 인스턴스화하여 신격·종족 선택 카드를 구성합니다.
    /// 평상시에는 배경 이미지(미보유 시 순수 검은 화면)만 노출하고,
    /// 선택(<paramref name="isSelectedForPlay"/>)되거나 마우스를 올렸을 때만 배경이 어두워지며 아이콘과 이름이 표시됩니다.
    /// </summary>
    private Button CreateCatalogCardInstance(
        string displayName,
        bool isUnlocked,
        bool isSelectedForPlay,
        bool isInspected,
        Font? font,
        string iconSymbol,
        Color accentColor,
        Texture2D? cardBgTexture,
        Texture2D? iconTexture)
    {
        Button btn = CardScene?.InstantiateOrNull<Button>() ?? CreateFallbackCardButton();
        btn.Text = string.Empty;

        // 상시 고정 두께 테두리 및 옵시디언 블랙 배경 (크기 흔들림 방지 + 선택/호버 시 세련된 금빛 글로우)
        int borderW = isSelectedForPlay ? 2 : 1;
        var normalBox = new StyleBoxFlat
        {
            BgColor = new Color(0.02f, 0.025f, 0.045f, 1.0f),
            BorderColor = isSelectedForPlay
                ? new Color(0.96f, 0.80f, 0.38f, 0.98f)
                : (isInspected
                    ? new Color(0.82f, 0.70f, 0.38f, 0.82f)
                    : (isUnlocked ? new Color(0.52f, 0.44f, 0.28f, 0.45f) : new Color(0.24f, 0.25f, 0.30f, 0.42f))),
            BorderWidthLeft = borderW,
            BorderWidthTop = borderW,
            BorderWidthRight = borderW,
            BorderWidthBottom = borderW,
            CornerRadiusTopLeft = 6,
            CornerRadiusTopRight = 6,
            CornerRadiusBottomLeft = 6,
            CornerRadiusBottomRight = 6
        };

        var hoverBox = (StyleBoxFlat)normalBox.Duplicate();
        hoverBox.BorderColor = isUnlocked
            ? new Color(0.98f, 0.86f, 0.48f, 0.98f)
            : new Color(0.55f, 0.52f, 0.46f, 0.72f);

        if (isSelectedForPlay)
        {
            normalBox.ShadowColor = new Color(0.96f, 0.78f, 0.32f, 0.30f);
            normalBox.ShadowSize = 8;
        }
        hoverBox.ShadowColor = isUnlocked ? new Color(0.96f, 0.80f, 0.36f, 0.32f) : new Color(0.5f, 0.5f, 0.6f, 0.14f);
        hoverBox.ShadowSize = isUnlocked ? 9 : 4;

        btn.AddThemeStyleboxOverride("normal", normalBox);
        btn.AddThemeStyleboxOverride("hover", hoverBox);
        btn.AddThemeStyleboxOverride("pressed", hoverBox);
        btn.AddThemeStyleboxOverride("focus", normalBox);

        var bgArt = btn.GetNodeOrNull<TextureRect>("%CardBgArt");
        var dimOverlay = btn.GetNodeOrNull<ColorRect>("%DimOverlay");
        var overlayContent = btn.GetNodeOrNull<Control>("%OverlayContent");
        var iconRect = btn.GetNodeOrNull<TextureRect>("%CardIconRect");
        var iconLabel = btn.GetNodeOrNull<Label>("%CardIconLabel");
        var nameLabel = btn.GetNodeOrNull<Label>("%CardNameLabel");

        if (bgArt != null)
        {
            bgArt.Visible = cardBgTexture != null;
            bgArt.Texture = cardBgTexture;
            bgArt.Modulate = isUnlocked ? Colors.White : new Color(0.38f, 0.38f, 0.42f, 1.0f);
        }

        if (dimOverlay != null)
        {
            Color baseDim = dimOverlay.Color;
            dimOverlay.Color = new Color(baseDim.R, baseDim.G, baseDim.B, CardDimAlpha);
        }

        bool useIconTexture = iconTexture != null && iconRect != null;
        if (iconRect != null)
        {
            iconRect.Visible = useIconTexture;
            iconRect.Texture = iconTexture;
            iconRect.Modulate = isUnlocked ? Colors.White : new Color(1, 1, 1, 0.45f);
        }

        if (iconLabel != null)
        {
            iconLabel.Visible = !useIconTexture;
            iconLabel.Text = iconSymbol;
            if (_setupIconFont != null)
            {
                iconLabel.AddThemeFontOverride("font", _setupIconFont);
            }
            iconLabel.AddThemeColorOverride("font_color", accentColor);
            iconLabel.Modulate = isUnlocked ? Colors.White : new Color(1, 1, 1, 0.42f);
        }

        Color textColor = isSelectedForPlay
            ? new Color(1.0f, 0.90f, 0.50f, 1.0f)
            : (isUnlocked ? new Color(0.94f, 0.95f, 0.98f, 1.0f) : new Color(0.62f, 0.64f, 0.70f, 0.90f));

        if (nameLabel != null)
        {
            nameLabel.Text = displayName;
            if (font != null)
            {
                nameLabel.AddThemeFontOverride("font", font);
            }
            nameLabel.AddThemeColorOverride("font_color", textColor);
        }

        void SetOverlayVisible(bool isHovered)
        {
            // 요구사항 6: 기본 상태에서는 배경(또는 검은 화면)만 표시하고, 선택(Selected) 또는 마우스 호버(Hover) 시에만 어두워지며 아이콘·이름 표시
            bool showOverlay = isSelectedForPlay || isHovered;

            if (dimOverlay != null)
            {
                dimOverlay.Visible = showOverlay;
            }
            if (overlayContent != null)
            {
                overlayContent.Visible = showOverlay;
            }
        }

        SetOverlayVisible(isHovered: false);

        Tween? hoverTween = null;
        Tween? artGlowTween = null;
        if (CardHoverScale > 1.0f)
        {
            btn.Resized += () => btn.PivotOffset = btn.Size * 0.5f;
        }

        Color idleArtSelfModulate = isSelectedForPlay
            ? new Color(1.04f, 1.02f, 1.0f, 1.0f)
            : new Color(0.95f, 0.95f, 0.97f, 1.0f);
        if (bgArt != null)
        {
            bgArt.SelfModulate = idleArtSelfModulate;
        }

        void AnimateCardHover(bool hovered)
        {
            if (!btn.IsInsideTree())
            {
                return;
            }

            if (bgArt != null && isUnlocked)
            {
                artGlowTween?.Kill();
                artGlowTween = btn.CreateTween();
                artGlowTween.SetTrans(Tween.TransitionType.Cubic);
                artGlowTween.SetEase(Tween.EaseType.Out);
                Color targetMod = hovered
                    ? new Color(1.08f, 1.06f, 1.02f, 1.0f)
                    : idleArtSelfModulate;
                artGlowTween.TweenProperty(bgArt, "self_modulate", targetMod, CardHoverDuration);
            }

            if (CardHoverScale > 1.0f)
            {
                float target = hovered ? CardHoverScale : 1.0f;
                hoverTween?.Kill();
                hoverTween = btn.CreateTween();
                hoverTween.SetTrans(Tween.TransitionType.Cubic);
                hoverTween.SetEase(Tween.EaseType.Out);
                hoverTween.TweenProperty(btn, "scale", new Vector2(target, target), CardHoverDuration);
            }
        }

        btn.MouseEntered += () =>
        {
            PlayHoverSound();
            SetOverlayVisible(isHovered: true);
            AnimateCardHover(hovered: true);
        };

        btn.MouseExited += () =>
        {
            SetOverlayVisible(isHovered: false);
            AnimateCardHover(hovered: false);
        };

        return btn;
    }

    private static Button CreateFallbackCardButton()
    {
        var btn = new Button
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            CustomMinimumSize = new Vector2(260, 132),
            FocusMode = FocusModeEnum.None,
            MouseDefaultCursorShape = CursorShape.PointingHand,
            ClipContents = true
        };

        var bgArt = new TextureRect
        {
            Name = "CardBgArt",
            UniqueNameInOwner = true,
            Visible = false,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
            MouseFilter = MouseFilterEnum.Ignore
        };
        bgArt.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        bgArt.OffsetLeft = 2;
        bgArt.OffsetTop = 2;
        bgArt.OffsetRight = -2;
        bgArt.OffsetBottom = -2;
        btn.AddChild(bgArt);

        var dim = new ColorRect
        {
            Name = "DimOverlay",
            UniqueNameInOwner = true,
            Visible = false,
            Color = new Color(0.015f, 0.02f, 0.04f, 0.68f),
            MouseFilter = MouseFilterEnum.Ignore
        };
        dim.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        dim.OffsetLeft = 2;
        dim.OffsetTop = 2;
        dim.OffsetRight = -2;
        dim.OffsetBottom = -2;
        btn.AddChild(dim);

        var content = new VBoxContainer
        {
            Name = "OverlayContent",
            UniqueNameInOwner = true,
            Visible = false,
            Alignment = BoxContainer.AlignmentMode.Center,
            MouseFilter = MouseFilterEnum.Ignore
        };
        content.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        content.AddThemeConstantOverride("separation", 6);
        btn.AddChild(content);

        var center = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
        content.AddChild(center);

        var iconRect = new TextureRect
        {
            Name = "CardIconRect",
            UniqueNameInOwner = true,
            Visible = false,
            CustomMinimumSize = new Vector2(54, 54),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            MouseFilter = MouseFilterEnum.Ignore
        };
        center.AddChild(iconRect);

        var iconLabel = new Label
        {
            Name = "CardIconLabel",
            UniqueNameInOwner = true,
            HorizontalAlignment = HorizontalAlignment.Center,
            MouseFilter = MouseFilterEnum.Ignore
        };
        iconLabel.AddThemeFontSizeOverride("font_size", 36);
        center.AddChild(iconLabel);

        var nameLabel = new Label
        {
            Name = "CardNameLabel",
            UniqueNameInOwner = true,
            HorizontalAlignment = HorizontalAlignment.Center,
            MouseFilter = MouseFilterEnum.Ignore
        };
        nameLabel.AddThemeFontSizeOverride("font_size", 22);
        content.AddChild(nameLabel);

        return btn;
    }

    private void StyleSetupButton(Button? button, bool isSelected)
    {
        if (button == null)
        {
            return;
        }

        Texture2D? normalTex = LoadCachedTexture("res://Assets/Images/Ui/button_normal.png");
        Texture2D? selectedTex = LoadCachedTexture("res://Assets/Images/Ui/button_selected.png");
        Texture2D? activeTex = isSelected ? (selectedTex ?? normalTex) : normalTex;

        if (activeTex != null)
        {
            static StyleBoxTexture CreateBtnBox(Texture2D tex, Color modulate) => new()
            {
                Texture = tex,
                TextureMarginLeft = 16,
                TextureMarginTop = 12,
                TextureMarginRight = 16,
                TextureMarginBottom = 12,
                ContentMarginLeft = 14,
                ContentMarginRight = 14,
                ContentMarginTop = 5,
                ContentMarginBottom = 5,
                AxisStretchHorizontal = StyleBoxTexture.AxisStretchMode.TileFit,
                AxisStretchVertical = StyleBoxTexture.AxisStretchMode.TileFit,
                ModulateColor = modulate
            };

            button.AddThemeStyleboxOverride("normal", CreateBtnBox(activeTex, Colors.White));
            button.AddThemeStyleboxOverride("hover", CreateBtnBox(selectedTex ?? activeTex, new Color(1.14f, 1.08f, 1.0f)));
            button.AddThemeStyleboxOverride("pressed", CreateBtnBox(selectedTex ?? activeTex, new Color(0.92f, 0.88f, 0.82f)));

            button.AddThemeColorOverride("font_color", isSelected ? new Color(1.0f, 0.93f, 0.60f) : new Color(0.92f, 0.94f, 0.98f));
            button.AddThemeColorOverride("font_hover_color", new Color(1.0f, 0.95f, 0.66f));
            button.AddThemeColorOverride("font_pressed_color", new Color(1.0f, 0.88f, 0.48f));
        }

        button.AddThemeColorOverride("font_shadow_color", new Color(0.0f, 0.0f, 0.0f, 0.92f));
        button.AddThemeConstantOverride("shadow_offset_x", 1);
        button.AddThemeConstantOverride("shadow_offset_y", 2);
    }

    /// <summary>
    /// 필터·정렬·보조 토글 버튼을 현대적인 옵시디언-골드 필(Pill) 스타일로 렌더링하여
    /// 메인 탭·주요 액션 버튼과의 시각적 위계를 명확히 분리합니다.
    /// </summary>
    private static void StyleFilterPillButton(Button? button, bool isSelected)
    {
        if (button == null)
        {
            return;
        }

        var normalBox = new StyleBoxFlat
        {
            BgColor = isSelected
                ? new Color(0.17f, 0.135f, 0.075f, 0.94f)
                : new Color(0.055f, 0.07f, 0.115f, 0.82f),
            BorderColor = isSelected
                ? new Color(0.92f, 0.76f, 0.38f, 0.92f)
                : new Color(0.50f, 0.44f, 0.32f, 0.38f),
            BorderWidthLeft = 1,
            BorderWidthTop = 1,
            BorderWidthRight = 1,
            BorderWidthBottom = 1,
            CornerRadiusTopLeft = 5,
            CornerRadiusTopRight = 5,
            CornerRadiusBottomLeft = 5,
            CornerRadiusBottomRight = 5,
            ContentMarginLeft = 12,
            ContentMarginRight = 12,
            ContentMarginTop = 3,
            ContentMarginBottom = 3
        };

        if (isSelected)
        {
            normalBox.ShadowColor = new Color(0.92f, 0.74f, 0.30f, 0.20f);
            normalBox.ShadowSize = 6;
        }

        var hoverBox = (StyleBoxFlat)normalBox.Duplicate();
        hoverBox.BgColor = isSelected
            ? new Color(0.22f, 0.17f, 0.095f, 0.98f)
            : new Color(0.17f, 0.135f, 0.075f, 0.95f);
        hoverBox.BorderColor = new Color(0.95f, 0.80f, 0.42f, 0.94f);
        hoverBox.ShadowColor = new Color(0.92f, 0.74f, 0.30f, 0.22f);
        hoverBox.ShadowSize = 6;

        var pressedBox = (StyleBoxFlat)normalBox.Duplicate();
        pressedBox.BgColor = new Color(0.14f, 0.11f, 0.065f, 0.98f);
        pressedBox.BorderColor = new Color(0.98f, 0.84f, 0.46f, 1.0f);

        button.AddThemeStyleboxOverride("normal", normalBox);
        button.AddThemeStyleboxOverride("hover", hoverBox);
        button.AddThemeStyleboxOverride("pressed", pressedBox);
        button.AddThemeStyleboxOverride("focus", normalBox);

        button.AddThemeColorOverride("font_color", isSelected ? new Color(0.99f, 0.91f, 0.62f) : new Color(0.84f, 0.87f, 0.93f));
        button.AddThemeColorOverride("font_hover_color", new Color(1.0f, 0.94f, 0.68f));
        button.AddThemeColorOverride("font_pressed_color", new Color(1.0f, 0.88f, 0.50f));
        button.AddThemeColorOverride("font_shadow_color", new Color(0.0f, 0.0f, 0.0f, 0.85f));
        button.AddThemeConstantOverride("shadow_offset_x", 1);
        button.AddThemeConstantOverride("shadow_offset_y", 1);
    }

    private static void UpdatePreviewEmblem(
        Label? iconLabel,
        TextureRect? iconRect,
        Gradient? gradient,
        StyleBoxFlat? ring,
        string iconSymbol,
        Color accent,
        bool isUnlocked,
        Texture2D? iconTexture = null,
        TextureRect? bgArtRect = null,
        Texture2D? bgArtTexture = null)
    {
        float strength = isUnlocked ? 1.0f : 0.45f;
        bool useImage = iconTexture != null && iconRect != null;

        if (bgArtRect != null)
        {
            bgArtRect.Visible = bgArtTexture != null;
            bgArtRect.Texture = bgArtTexture;
            bgArtRect.Modulate = isUnlocked ? Colors.White : new Color(0.40f, 0.40f, 0.44f, 1.0f);
        }

        if (iconRect != null)
        {
            iconRect.Visible = useImage;
            iconRect.Texture = iconTexture;
            iconRect.Modulate = new Color(1, 1, 1, isUnlocked ? 1.0f : 0.45f);
        }

        if (iconLabel != null)
        {
            iconLabel.Visible = !useImage;
            iconLabel.Text = iconSymbol;
            iconLabel.AddThemeColorOverride("font_color", accent);
            iconLabel.Modulate = new Color(1, 1, 1, isUnlocked ? 1.0f : 0.45f);
        }

        if (gradient != null)
        {
            gradient.Colors =
            [
                new Color(accent.R, accent.G, accent.B, 0.0f),
                new Color(accent.R, accent.G, accent.B, 0.38f * strength),
                new Color(accent.R, accent.G, accent.B, 0.0f)
            ];
        }

        if (ring != null)
        {
            ring.BorderColor = new Color(accent.R, accent.G, accent.B, 0.95f * strength);
            ring.ShadowColor = new Color(accent.R, accent.G, accent.B, 0.40f * strength);
        }
    }

    // ============================================================
    // 한글 연속 타이핑 OS IME 음절 복원 및 입력 제어
    // ============================================================

    public override void _Notification(int what)
    {
        base._Notification(what);

        if (what == MainLoop.NotificationOsImeUpdate &&
            IsInsideTree() &&
            _trueNameInput != null &&
            _trueNameInput.IsInsideTree() &&
            _trueNameInput.HasFocus())
        {
            HandleTrueNameImeUpdate();
        }
    }

    private void OnTrueNameInputFocusEntered()
    {
        DisplayServer.WindowSetImeActive(true);
        _lastTrueNameImeText = string.Empty;
    }

    private void OnTrueNameInputTextChanged(string text)
    {
        if (_isSyncingSetupUi || _trueNameInput == null)
        {
            return;
        }

        string clamped = text.Length > NewGameConfig.MaxTrueNameLength
            ? text[..NewGameConfig.MaxTrueNameLength]
            : text;

        if (clamped != text)
        {
            _isSyncingSetupUi = true;
            _trueNameInput.Text = clamped;
            _trueNameInput.CaretColumn = clamped.Length;
            _isSyncingSetupUi = false;
        }

        string activeIme = _trueNameInput.HasFocus() ? _lastTrueNameImeText : string.Empty;
        _newGameConfig.GodTrueName = KoreanImeHelper.ClampTrueName(clamped, activeIme, NewGameConfig.MaxTrueNameLength);
        RefreshSetupFooterAndWorldPreview();
    }

    private void HandleTrueNameImeUpdate()
    {
        if (_trueNameInput == null || _isSyncingSetupUi)
        {
            return;
        }

        string currentIme = DisplayServer.ImeGetText() ?? string.Empty;
        bool isBackspace = IsBackspacePressedNow();

        string? committedSyllable = KoreanImeHelper.DetectCommittedSyllable(
            _lastTrueNameImeText,
            currentIme,
            isBackspace);

        _lastTrueNameImeText = currentIme;

        if (!string.IsNullOrEmpty(committedSyllable))
        {
            if (_pendingTrueNameImeCommits.Count == 0)
            {
                _textLengthBeforePendingIme = _trueNameInput.Text.Length;
            }

            _pendingTrueNameImeCommits.Enqueue(committedSyllable);

            if (!_isTrueNameImeFlushQueued)
            {
                _isTrueNameImeFlushQueued = true;
                Callable.From(FlushPendingTrueNameImeCommits).CallDeferred();
            }
        }
        else
        {
            if (_trueNameInput.Text.Length >= NewGameConfig.MaxTrueNameLength && !string.IsNullOrEmpty(currentIme))
            {
                _lastTrueNameImeText = string.Empty;
                DisplayServer.WindowSetImeActive(false);
                DisplayServer.WindowSetImeActive(true);
                currentIme = string.Empty;
            }

            _newGameConfig.GodTrueName = KoreanImeHelper.ClampTrueName(
                _trueNameInput.Text,
                currentIme,
                NewGameConfig.MaxTrueNameLength);
            RefreshSetupFooterAndWorldPreview();
        }
    }

    private void FlushPendingTrueNameImeCommits()
    {
        _isTrueNameImeFlushQueued = false;

        if (_trueNameInput == null || _pendingTrueNameImeCommits.Count == 0)
        {
            return;
        }

        var sb = new StringBuilder();
        while (_pendingTrueNameImeCommits.Count > 0)
        {
            sb.Append(_pendingTrueNameImeCommits.Dequeue());
        }

        string pendingCommitted = sb.ToString();
        string currentText = _trueNameInput.Text ?? string.Empty;

        if (currentText.Length <= _textLengthBeforePendingIme &&
            currentText.Length < NewGameConfig.MaxTrueNameLength)
        {
            int available = NewGameConfig.MaxTrueNameLength - currentText.Length;
            string toInsert = pendingCommitted.Length <= available
                ? pendingCommitted
                : pendingCommitted[..available];

            int caret = Math.Clamp(_trueNameInput.CaretColumn, 0, currentText.Length);
            string updatedText = currentText.Insert(caret, toInsert);

            _isSyncingSetupUi = true;
            _trueNameInput.Text = updatedText;
            _trueNameInput.CaretColumn = caret + toInsert.Length;
            _isSyncingSetupUi = false;

            currentText = updatedText;
        }

        string activeIme = _trueNameInput.HasFocus() ? _lastTrueNameImeText : string.Empty;
        if (currentText.Length >= NewGameConfig.MaxTrueNameLength && !string.IsNullOrEmpty(activeIme))
        {
            _lastTrueNameImeText = string.Empty;
            DisplayServer.WindowSetImeActive(false);
            DisplayServer.WindowSetImeActive(true);
            activeIme = string.Empty;
        }

        _newGameConfig.GodTrueName = KoreanImeHelper.ClampTrueName(
            currentText,
            activeIme,
            NewGameConfig.MaxTrueNameLength);
        RefreshSetupFooterAndWorldPreview();
    }

    private void CommitActiveTrueNameImeComposition()
    {
        if (_trueNameInput == null)
        {
            return;
        }

        if (_pendingTrueNameImeCommits.Count > 0)
        {
            FlushPendingTrueNameImeCommits();
        }

        string activeIme = _lastTrueNameImeText;
        _lastTrueNameImeText = string.Empty;

        string currentText = _trueNameInput.Text ?? string.Empty;
        if (!string.IsNullOrEmpty(activeIme) && currentText.Length < NewGameConfig.MaxTrueNameLength)
        {
            string merged = KoreanImeHelper.ClampTrueName(currentText, activeIme, NewGameConfig.MaxTrueNameLength);
            _isSyncingSetupUi = true;
            _trueNameInput.Text = merged;
            _trueNameInput.CaretColumn = merged.Length;
            _isSyncingSetupUi = false;
            currentText = merged;

            DisplayServer.WindowSetImeActive(false);
            if (_trueNameInput.HasFocus())
            {
                DisplayServer.WindowSetImeActive(true);
            }
        }

        _newGameConfig.GodTrueName = currentText.Length > NewGameConfig.MaxTrueNameLength
            ? currentText[..NewGameConfig.MaxTrueNameLength]
            : currentText;
        RefreshSetupFooterAndWorldPreview();
    }

    private void ResetTrueNameImeState()
    {
        _pendingTrueNameImeCommits.Clear();
        _lastTrueNameImeText = string.Empty;
        if (_trueNameInput != null && _trueNameInput.HasFocus())
        {
            DisplayServer.WindowSetImeActive(false);
            DisplayServer.WindowSetImeActive(true);
        }
    }

    private static bool IsBackspacePressedNow()
    {
        if (Input.IsKeyPressed(Key.Backspace) || Input.IsKeyPressed(Key.Escape))
        {
            return true;
        }

        if (OperatingSystem.IsWindows())
        {
            return (GetKeyState(VkBack) & 0x8000) != 0 ||
                   (GetAsyncKeyState(VkBack) & 0x8000) != 0 ||
                   (GetKeyState(VkEscape) & 0x8000) != 0 ||
                   (GetAsyncKeyState(VkEscape) & 0x8000) != 0;
        }

        return false;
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

    // ============================================================
    // 다국어 로드 · 오디오 · 유틸리티
    // ============================================================

    private void LoadLocalizationTable()
    {
        _i18nTable["ko"] = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["setup.back_to_menu"] = "← 메인 메뉴",
            ["setup.title"] = "세계 창조",
            ["setup.tab_divinity"] = "1. 신격 및 진명",
            ["setup.tab_species"] = "2. 수호 종족",
            ["setup.tab_world"] = "3. 세계 규칙",
            ["setup.true_name_label"] = "신으로서의 진명",
            ["setup.btn_random_name"] = "진명 랜덤",
            ["setup.btn_random_divinity_tab"] = "신격·진명 랜덤",
            ["setup.btn_random_species_tab"] = "수호 종족 랜덤",
            ["setup.btn_random_world_tab"] = "세계 규칙 랜덤",
            ["setup.filter_label"] = "필터",
            ["setup.filter_all"] = "전체 보기",
            ["setup.filter_unlocked"] = "해금됨",
            ["setup.filter_locked"] = "미해금",
            ["setup.sort_label"] = "정렬",
            ["setup.sort_default"] = "기본순",
            ["setup.sort_alpha"] = "가나다순",
            ["setup.preview_divinity_header"] = "선택된 신격",
            ["setup.preview_species_header"] = "선택된 수호 종족",
            ["setup.preview_trait_title"] = "특성 요약",
            ["setup.preview_starting_power"] = "시작 권능",
            ["setup.species_section_title"] = "수호할 필멸자 종족을 선택하세요 (미해금 항목 클릭 시 해금 조건 확인)",
            ["setup.world_section_title"] = "세계의 난이도, 규모, 경쟁 신의 수 및 시드를 설정하세요",
            ["setup.difficulty_label"] = "1. 난이도 선택",
            ["setup.world_size_label"] = "2. 월드 크기",
            ["setup.size_small"] = "소형 (100 × 100)",
            ["setup.size_standard"] = "표준 (200 × 200)",
            ["setup.size_large"] = "대형 (300 × 300)",
            ["setup.rival_count_label"] = "3. 경쟁 NPC 신의 수",
            ["setup.seed_label"] = "4. 세계의 씨앗 (Seed)",
            ["setup.btn_random_seed"] = "시드 무작위 생성",
            ["setup.world_preview_header"] = "세계 창조 브리핑",
            ["setup.btn_all_random"] = "전부 랜덤",
            ["setup.btn_start_game"] = "창세 시작"
        };

        _i18nTable["en"] = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["setup.back_to_menu"] = "← MAIN MENU",
            ["setup.title"] = "WORLD CREATION",
            ["setup.tab_divinity"] = "1. DIVINITY & TRUE NAME",
            ["setup.tab_species"] = "2. GUARDIAN SPECIES",
            ["setup.tab_world"] = "3. WORLD RULES",
            ["setup.true_name_label"] = "True Name of Divinity",
            ["setup.btn_random_name"] = "Random Name",
            ["setup.btn_random_divinity_tab"] = "Random God & Name",
            ["setup.btn_random_species_tab"] = "Random Species",
            ["setup.btn_random_world_tab"] = "Random World Rules",
            ["setup.filter_label"] = "Filter",
            ["setup.filter_all"] = "All",
            ["setup.filter_unlocked"] = "Unlocked",
            ["setup.filter_locked"] = "Locked",
            ["setup.sort_label"] = "Sort",
            ["setup.sort_default"] = "Default",
            ["setup.sort_alpha"] = "A - Z",
            ["setup.preview_divinity_header"] = "SELECTED DIVINITY",
            ["setup.preview_species_header"] = "GUARDIAN SPECIES",
            ["setup.preview_trait_title"] = "TRAIT SUMMARY",
            ["setup.preview_starting_power"] = "Starting Power",
            ["setup.species_section_title"] = "Choose a mortal species to guide (Click locked entries to view conditions)",
            ["setup.world_section_title"] = "Configure world difficulty, map size, rival gods, and procedural seed",
            ["setup.difficulty_label"] = "1. Difficulty",
            ["setup.world_size_label"] = "2. World Map Size",
            ["setup.size_small"] = "Small (100 × 100)",
            ["setup.size_standard"] = "Standard (200 × 200)",
            ["setup.size_large"] = "Large (300 × 300)",
            ["setup.rival_count_label"] = "3. Rival NPC Gods",
            ["setup.seed_label"] = "4. World Map Seed",
            ["setup.btn_random_seed"] = "Randomize Seed",
            ["setup.world_preview_header"] = "WORLD BRIEFING",
            ["setup.btn_all_random"] = "ALL RANDOM",
            ["setup.btn_start_game"] = "START CREATION"
        };

        const string jsonPath = "res://Assets/Localization/main_menu_i18n.json";
        if (!FileAccess.FileExists(jsonPath))
        {
            return;
        }

        try
        {
            using var file = FileAccess.Open(jsonPath, FileAccess.ModeFlags.Read);
            if (file == null)
            {
                return;
            }

            var parsed = JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, string>>>(file.GetAsText());
            if (parsed == null)
            {
                return;
            }

            foreach (var (lang, entries) in parsed)
            {
                if (!_i18nTable.TryGetValue(lang, out var bucket))
                {
                    bucket = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    _i18nTable[lang] = bucket;
                }

                foreach (var (key, val) in entries)
                {
                    bucket[key] = val;
                }
            }
        }
        catch (Exception ex)
        {
            GD.PushWarning($"[NewGameSetup] 다국어 JSON 로드 중 경미한 예외 발생(기본값 사용): {ex.Message}");
        }
    }

    private string GetLocalizedString(string key)
    {
        string lang = string.Equals(_currentLanguage, "en", StringComparison.OrdinalIgnoreCase) ? "en" : "ko";
        if (_i18nTable.TryGetValue(lang, out var dict) && dict.TryGetValue(key, out string? value))
        {
            return value;
        }

        return key;
    }

    private void SetupAudioPlayers()
    {
        ClickSound ??= GD.Load<AudioStream>("res://Assets/Audio/main_menu_click.wav");
        HoverSound ??= GD.Load<AudioStream>("res://Assets/Audio/main_menu_hover.wav");
        BackgroundMusic ??= GD.Load<AudioStream>("res://Assets/Audio/main_menu_bgm.mp3");

        _clickAudioPlayer = new AudioStreamPlayer
        {
            Name = "ClickAudioPlayer",
            Stream = ClickSound,
            Bus = AudioSettingsManager.SfxBusName,
            MaxPolyphony = 8
        };
        AddChild(_clickAudioPlayer);

        _hoverAudioPlayer = new AudioStreamPlayer
        {
            Name = "HoverAudioPlayer",
            Stream = HoverSound,
            Bus = AudioSettingsManager.SfxBusName,
            MaxPolyphony = 8
        };
        AddChild(_hoverAudioPlayer);

        if (BackgroundMusic != null)
        {
            if (BackgroundMusic is AudioStreamMP3 mp3Stream)
            {
                mp3Stream.Loop = true;
            }
            else if (BackgroundMusic is AudioStreamOggVorbis oggStream)
            {
                oggStream.Loop = true;
            }

            _bgmAudioPlayer = new AudioStreamPlayer
            {
                Name = "BgmAudioPlayer",
                Stream = BackgroundMusic,
                VolumeDb = BackgroundMusicVolumeDb,
                Bus = AudioSettingsManager.BgmBusName
            };
            _bgmAudioPlayer.Finished += () => _bgmAudioPlayer?.Play(0.0f);
            AddChild(_bgmAudioPlayer);
            _bgmAudioPlayer.Play();
        }
    }

    private void PlayClickSound()
    {
        if (_clickAudioPlayer is { Stream: not null })
        {
            _clickAudioPlayer.Play(0.0f);
        }
    }

    private void PlayHoverSound()
    {
        if (_hoverAudioPlayer is { Stream: not null })
        {
            _hoverAudioPlayer.Play(0.0f);
        }
    }

    public override void _Input(InputEvent @event)
    {
        if (@event is InputEventMouseButton mouseBtn &&
            mouseBtn.Pressed &&
            mouseBtn.ButtonIndex == MouseButton.Left)
        {
            PlayClickSound();
        }
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is InputEventKey keyEvent && keyEvent.Pressed && keyEvent.Keycode == Key.Escape)
        {
            GetViewport().SetInputAsHandled();
            ReturnToMainMenu();
        }
    }

    private Font? BuildKoreanCapableInputFont()
    {
        Font? primary = KoreanFont ?? GD.Load<Font>("res://Assets/Fonts/ChosunMyeongjo.ttf");
        Font? noto = GD.Load<Font>("res://Assets/Fonts/NotoSerifKR-Bold.ttf");
        Font? pretendard = GD.Load<Font>("res://Assets/Fonts/Pretendard-Medium.otf");

        if (primary == null)
        {
            return noto ?? pretendard;
        }

        var variation = new FontVariation { BaseFont = primary };
        if (noto != null && !ReferenceEquals(primary, noto))
        {
            variation.Fallbacks.Add(noto);
        }
        if (pretendard != null && !ReferenceEquals(primary, pretendard))
        {
            variation.Fallbacks.Add(pretendard);
        }
        return variation;
    }

    /// <summary>
    /// 컬러 만화풍 OS 이모지(<c>Segoe UI Emoji</c>) 대신 단색 고전 심볼 서체(<c>Segoe UI Symbol</c>)만 폴백으로 사용하여
    /// 유화 배경 위에서 강조 색상(<c>accentColor</c>)으로 각인된 단색 금빛 문장처럼 보이도록 강제합니다.
    /// </summary>
    private Font BuildSetupIconFont()
    {
        var iconFont = new SystemFont
        {
            FontNames = ["Segoe UI Symbol", "Cambria Math", "Arial Unicode MS"],
            AllowSystemFallback = false
        };
        var fallbacks = new Godot.Collections.Array<Font>();
        if (EnglishDisplayFont != null)
        {
            fallbacks.Add(EnglishDisplayFont);
        }
        if (KoreanFont != null)
        {
            fallbacks.Add(KoreanFont);
        }
        if (KoreanBodyFont != null)
        {
            fallbacks.Add(KoreanBodyFont);
        }
        iconFont.Fallbacks = fallbacks;
        return iconFont;
    }

    private static string GetCardIconSymbol(string iconSymbol, bool isUnlocked, UnlockVisibility visibility) =>
        !isUnlocked && visibility == UnlockVisibility.HiddenMystery ? "?" : iconSymbol;

    private Color GetGodAccentColor(GodCatalogEntry god)
    {
        int category = god.DefaultOrder switch
        {
            <= 11 => 0,
            <= 17 => 1,
            <= 23 => 2,
            _ => 3
        };
        return PickAccent(GodCategoryAccentColors, category);
    }

    private Color GetSpeciesAccentColor(SpeciesCatalogEntry species)
    {
        int category = species.DefaultOrder switch
        {
            <= 5 => 0,
            <= 11 => 1,
            <= 17 => 2,
            _ => 3
        };
        return PickAccent(SpeciesCategoryAccentColors, category);
    }

    private static Color PickAccent(Color[]? palette, int index) =>
        palette != null && index >= 0 && index < palette.Length
            ? palette[index]
            : new Color(0.82f, 0.70f, 0.38f);

    private Texture2D? LoadCachedTexture(string resPath)
    {
        if (_setupTextureCache.TryGetValue(resPath, out Texture2D? cached))
        {
            return cached;
        }

        Texture2D? loaded = ResourceLoader.Exists(resPath) ? GD.Load<Texture2D>(resPath) : null;
        _setupTextureCache[resPath] = loaded;
        return loaded;
    }

    private static void ApplyButtonTextAndFont(Button? button, string text, Font? font)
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
    }

    private static void ApplyLabelTextAndFont(Label? label, string text, Font? font)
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
    }
}
