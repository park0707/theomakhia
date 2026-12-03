using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;
using Godot;
using SeedOfDivinity.Core.Audio;

namespace SeedOfDivinity.Game.Scripts;

/// <summary>
/// 게임의 타이틀 및 메인 메뉴 화면을 담당하는 컨트롤러 스크립트입니다.
/// 좌측 황금비 비대칭 레이아웃, 신화풍 장식 버튼(우측 슬라이드 + 황금 발광 호버 배너),
/// 배경 미세 호흡 연출, 그리고 옵션 창 내 한국어/영어 실시간 언어 전환을 제어합니다.
/// </summary>
public partial class MainMenu : Control
{
    [ExportGroup("1. 메뉴 타이포그래피 및 색상 설정")]
    /// <summary>메뉴 버튼 한글 기본 글자 크기(px)입니다.</summary>
    [Export(PropertyHint.Range, "20,64,2")]
    public int FontSize { get; set; } = 32;

    /// <summary>영문(Cinzel) 모드일 때 글자 크기(px)입니다.</summary>
    [Export(PropertyHint.Range, "18,56,2")]
    public int EnglishFontSize { get; set; } = 28;

    /// <summary>메뉴 버튼 평상시 글자 색상입니다. (정제된 대리석 아이보리 화이트)</summary>
    [Export]
    public Color NormalFontColor { get; set; } = new Color(0.93f, 0.94f, 0.97f, 1.0f);

    /// <summary>마우스를 올렸을 때 발광하는 글자 색상입니다. (신화적 앰버 골드)</summary>
    [Export]
    public Color HoverFontColor { get; set; } = new Color(1.0f, 0.87f, 0.45f, 1.0f);

    /// <summary>좌측 고대 그리스 장식 문양('✦')의 평상시 청동빛 색상입니다.</summary>
    [Export]
    public Color NormalOrnamentColor { get; set; } = new Color(0.78f, 0.64f, 0.36f, 0.76f);

    /// <summary>비활성화된 메뉴 버튼 글자 색상입니다. (어두운 고대 석판 회색)</summary>
    [Export]
    public Color DisabledFontColor { get; set; } = new Color(0.44f, 0.46f, 0.50f, 0.70f);

    /// <summary>비활성화된 메뉴 버튼의 좌측 문양('✦') 색상입니다. (빛바랜 어두운 청동)</summary>
    [Export]
    public Color DisabledOrnamentColor { get; set; } = new Color(0.35f, 0.35f, 0.38f, 0.45f);

    [ExportGroup("2. 마우스 호버 슬라이드 & 글로우 연출")]
    /// <summary>마우스 호버 시 메뉴 항목이 우측으로 미끄러지듯 이동하는 거리(px)입니다.</summary>
    [Export(PropertyHint.Range, "0.0,32.0,1.0")]
    public float HoverSlideOffsetX { get; set; } = 12.0f;

    /// <summary>호버 전환 트윈에 걸리는 시간(초)입니다.</summary>
    [Export(PropertyHint.Range, "0.05,0.5,0.01")]
    public float AnimationDuration { get; set; } = 0.18f;

    [ExportGroup("3. 배경 분위기 및 서체 설정")]
    /// <summary>배경 일러스트에 은은한 시네마틱 호흡(미세 줌인/줌아웃) 효과를 줄지 여부입니다.</summary>
    [Export]
    public bool EnableBackgroundBreathing { get; set; } = true;

    /// <summary>배경 미세 호흡 최대 확대 배율입니다. (1.035 = 3.5% 미세 줌)</summary>
    [Export(PropertyHint.Range, "1.0,1.10,0.005")]
    public float BackgroundBreathScale { get; set; } = 1.035f;

    /// <summary>한국어 메인 서체입니다. (기본값: 조선일보명조, 인스펙터에서 본명조 등으로 교체 가능)</summary>
    [Export]
    public Font? MenuFont { get; set; }

    /// <summary>영문 비문 서체입니다. (기본값: Cinzel Bold)</summary>
    [Export]
    public Font? EnglishDisplayFont { get; set; }

    /// <summary>초기 표시 언어 코드입니다. ("ko" 또는 "en")</summary>
    [Export(PropertyHint.Enum, "ko,en")]
    public string CurrentLanguage { get; set; } = "ko";

    /// <summary>씬 전환(메인 메뉴 ↔ 세계 창조) 시 현재 선택된 언어 코드를 유지합니다.</summary>
    public static string? ActiveLanguage { get; set; }

    [ExportGroup("4. 사운드 효과 설정")]
    /// <summary>메인 화면에서 마우스를 클릭할 때마다 재생되는 효과음입니다.</summary>
    [Export]
    public AudioStream? ClickSound { get; set; }

    /// <summary>클릭 효과음의 볼륨(dB)입니다. (0 dB가 기본 음량)</summary>
    [Export(PropertyHint.Range, "-40.0,6.0,0.5")]
    public float ClickSoundVolumeDb { get; set; } = 0.0f;

    /// <summary>초단음 클릭 효과음이 오디오 장치 절전 복귀로 씹히지 않도록 무음 스트림으로 오디오 장치를 깨워둡니다.</summary>
    [Export]
    public bool KeepAudioDeviceAwake { get; set; } = true;

    /// <summary>메뉴 버튼에 마우스를 올릴(Hover) 때 재생되는 효과음입니다.</summary>
    [Export]
    public AudioStream? HoverSound { get; set; }

    /// <summary>호버 효과음의 볼륨(dB)입니다. (0 dB가 기본 음량)</summary>
    [Export(PropertyHint.Range, "-40.0,6.0,0.5")]
    public float HoverSoundVolumeDb { get; set; } = 0.0f;

    /// <summary>메인 화면에서 루프 재생되는 배경 음악(BGM)입니다. (기본값: Scott Buckley - Titan)</summary>
    [Export]
    public AudioStream? BackgroundMusic { get; set; }

    /// <summary>배경 음악(BGM)의 목표 볼륨(dB)입니다. (클릭/호버음보다 살짝 낮게 설정 권장)</summary>
    [Export(PropertyHint.Range, "-40.0,6.0,0.5")]
    public float BackgroundMusicVolumeDb { get; set; } = -8.0f;

    /// <summary>메인 화면 진입 시 배경 음악이 부드럽게 페이드인되는 시간(초)입니다.</summary>
    [Export(PropertyHint.Range, "0.0,5.0,0.1")]
    public float BgmFadeInDuration { get; set; } = 1.8f;

    /// <summary>최초 실행 시 전체·배경음악·효과음 3채널의 초기 기본 볼륨(0~100 정수)입니다.</summary>
    [Export(PropertyHint.Range, "0,100,1")]
    public int DefaultVolumePercent { get; set; } = AudioSettingsData.DefaultVolume;

    private sealed class MenuButtonVisual
    {
        public required Button Button { get; init; }
        public required string LocalizationKey { get; init; }
        public required ColorRect HoverBanner { get; init; }
        public required ColorRect LeftGoldBar { get; init; }
        public required ColorRect BottomGoldLine { get; init; }
        public required Control SlideContainer { get; init; }
        public required Label OrnamentLabel { get; init; }
        public required Label TitleLabel { get; init; }
        public Tween? ActiveTween { get; set; }
        public bool IsDisabled { get; set; }
    }

    private sealed class VolumeRowVisual
    {
        public required AudioChannel Channel { get; init; }
        public required string LocalizationKey { get; init; }
        public required Label TitleLabel { get; init; }
        public required Button MuteButton { get; init; }
        public required Control SpeakerIconCanvas { get; init; }
        public required HSlider Slider { get; init; }
        public required LineEdit ValueInput { get; init; }
        public int PreDragVolume { get; set; } = AudioSettingsData.DefaultVolume;
    }

    private const float BaseContentOffsetX = 14.0f;
    private const float FullLineTargetWidth = 330.0f;

    private readonly List<MenuButtonVisual> _menuButtons = new();
    private readonly List<VolumeRowVisual> _volumeRows = new();
    private readonly Dictionary<string, Dictionary<string, string>> _i18nTable = new(StringComparer.OrdinalIgnoreCase);

    private AudioSettingsData _audioSettings = AudioSettingsData.CreateDefault();
    private bool _isSyncingVolumeUi;
    private Texture2D? _sliderGrabberTexture;
    private Texture2D? _sliderGrabberHighlightTexture;
    private MenuButtonVisual? _continueVisual;
    private TextureRect? _background;
    private ColorRect? _optionsModalBackdrop;
    private Label? _optionsTitleLabel;
    private Label? _languageSettingLabel;
    private Button? _btnLangKo;
    private Button? _btnLangEn;
    private Button? _btnCloseOptions;
    private ColorRect? _newGameConfirmBackdrop;
    private Label? _newGameConfirmTitleLabel;
    private Label? _newGameConfirmMessageLabel;
    private Button? _btnConfirmNewGame;
    private Button? _btnCloseNewGameConfirm;
    private ShaderMaterial? _sharedHoverBannerMaterial;
    private Font? _englishWithKoreanFallback;
    private AudioStreamPlayer? _clickAudioPlayer;
    private AudioStreamPlayer? _hoverAudioPlayer;
    private AudioStreamPlayer? _bgmAudioPlayer;
    private AudioStreamPlayer? _audioKeepAlivePlayer;

    public override void _Ready()
    {
        LoadLocalizationTable();

        MenuFont ??= GD.Load<Font>("res://Assets/Fonts/ChosunMyeongjo.ttf");
        EnglishDisplayFont ??= GD.Load<Font>("res://Assets/Fonts/Cinzel-Bold.ttf");

        if (EnglishDisplayFont != null && MenuFont != null)
        {
            var variation = new FontVariation { BaseFont = EnglishDisplayFont };
            variation.Fallbacks.Add(MenuFont);
            _englishWithKoreanFallback = variation;
        }
        else
        {
            _englishWithKoreanFallback = EnglishDisplayFont ?? MenuFont;
        }

        _sharedHoverBannerMaterial = CreateHoverBannerShaderMaterial();

        _background = GetNodeOrNull<TextureRect>("%Background");
        var btnNewGame = GetNodeOrNull<Button>("%BtnNewGame") ?? GetNodeOrNull<Button>("LeftSafeMargin/BrandAndMenuColumn/MenuBox/BtnNewGame");
        var btnContinue = GetNodeOrNull<Button>("%BtnContinue") ?? GetNodeOrNull<Button>("LeftSafeMargin/BrandAndMenuColumn/MenuBox/BtnContinue");
        var btnOptions = GetNodeOrNull<Button>("%BtnOptions") ?? GetNodeOrNull<Button>("LeftSafeMargin/BrandAndMenuColumn/MenuBox/BtnOptions");
        var btnQuit = GetNodeOrNull<Button>("%BtnQuit") ?? GetNodeOrNull<Button>("LeftSafeMargin/BrandAndMenuColumn/MenuBox/BtnQuit");

        SetupMythicMenuButton(btnNewGame, "menu.new_game", OnNewGamePressed);
        _continueVisual = SetupMythicMenuButton(btnContinue, "menu.continue", OnContinuePressed);
        SetupMythicMenuButton(btnOptions, "menu.options", OnOptionsPressed);
        SetupMythicMenuButton(btnQuit, "menu.quit", OnQuitPressed);

        _audioSettings = AudioSettingsManager.LoadOrCreate(DefaultVolumePercent);
        AudioSettingsManager.ApplyToAudioServer(_audioSettings);

        SetupOptionsModal();
        SetupNewGameConfirmModal();
        SetupClickAudio();
        if (!string.IsNullOrWhiteSpace(ActiveLanguage))
        {
            CurrentLanguage = ActiveLanguage;
        }
        ApplyLanguage(CurrentLanguage);
        RefreshContinueButtonState();
        StartEntryFadeAndBreathing();
    }

    /// <summary>
    /// 좌측에서 우측으로 부드럽게 페이드아웃되는 다크 골드 호버 배너용 셰이더 머티리얼을 생성합니다.
    /// </summary>
    private static ShaderMaterial CreateHoverBannerShaderMaterial()
    {
        var shader = new Shader
        {
            Code = """
                shader_type canvas_item;
                void fragment() {
                    float horiz_fade = pow(1.0 - clamp(UV.x, 0.0, 1.0), 1.65);
                    vec3 dark_gold_tint = mix(vec3(0.24, 0.18, 0.07), vec3(0.06, 0.07, 0.11), UV.x);
                    COLOR = vec4(dark_gold_tint, horiz_fade * COLOR.a);
                }
                """
        };
        return new ShaderMaterial { Shader = shader };
    }

    /// <summary>
    /// 기본 버튼을 감싸는 고대 그리스 장식 마커('✦'), 좌측 골드 액센트 바, 하단 골드 라인 및 슬라이드 레이어를 구성합니다.
    /// 버튼 자체의 클릭 영역은 고정하여 마우스 경계 떨림(Jitter)을 원천 방지합니다.
    /// </summary>
    private MenuButtonVisual? SetupMythicMenuButton(Button? button, string localizationKey, Action onClick)
    {
        if (button == null)
        {
            return null;
        }

        button.Text = string.Empty;
        button.Flat = true;
        button.FocusMode = FocusModeEnum.None;
        button.MouseDefaultCursorShape = CursorShape.PointingHand;

        // 1. 좌->우 그라디언트 호버 배너 배경
        var hoverBanner = new ColorRect
        {
            Material = _sharedHoverBannerMaterial,
            Color = new Color(1.0f, 1.0f, 1.0f, 0.0f),
            MouseFilter = MouseFilterEnum.Ignore
        };
        hoverBanner.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        button.AddChild(hoverBanner);

        // 2. 좌측 3px 황금 수직 인디케이터 바
        var leftGoldBar = new ColorRect
        {
            Color = new Color(1.0f, 0.84f, 0.38f, 0.0f),
            Position = new Vector2(0, 8),
            Size = new Vector2(3, 40),
            MouseFilter = MouseFilterEnum.Ignore
        };
        button.AddChild(leftGoldBar);

        // 3. 하단 미세 골드 확장 언더라인
        var bottomGoldLine = new ColorRect
        {
            Color = new Color(0.92f, 0.76f, 0.36f, 0.0f),
            Position = new Vector2(BaseContentOffsetX, 53),
            Size = new Vector2(0, 1),
            MouseFilter = MouseFilterEnum.Ignore
        };
        button.AddChild(bottomGoldLine);

        // 4. 우측 슬라이드('X +12px')되는 내부 텍스트 & 장식 컨테이너
        var slideContainer = new HBoxContainer
        {
            Position = new Vector2(BaseContentOffsetX, 0),
            Size = new Vector2(360, 56),
            MouseFilter = MouseFilterEnum.Ignore
        };
        slideContainer.AddThemeConstantOverride("separation", 14);
        button.AddChild(slideContainer);

        var ornamentLabel = new Label
        {
            Text = "✦",
            VerticalAlignment = VerticalAlignment.Center,
            SizeFlagsVertical = SizeFlags.ShrinkCenter,
            MouseFilter = MouseFilterEnum.Ignore
        };
        if (EnglishDisplayFont != null)
        {
            ornamentLabel.AddThemeFontOverride("font", EnglishDisplayFont);
        }
        ornamentLabel.AddThemeFontSizeOverride("font_size", 18);
        ornamentLabel.AddThemeColorOverride("font_color", NormalOrnamentColor);
        ornamentLabel.AddThemeColorOverride("font_shadow_color", new Color(0, 0, 0, 0.9f));
        ornamentLabel.AddThemeConstantOverride("shadow_offset_x", 1);
        ornamentLabel.AddThemeConstantOverride("shadow_offset_y", 2);
        slideContainer.AddChild(ornamentLabel);

        var titleLabel = new Label
        {
            Text = GetLocalizedString(localizationKey),
            VerticalAlignment = VerticalAlignment.Center,
            SizeFlagsVertical = SizeFlags.ShrinkCenter,
            MouseFilter = MouseFilterEnum.Ignore
        };
        titleLabel.AddThemeColorOverride("font_color", NormalFontColor);
        titleLabel.AddThemeColorOverride("font_shadow_color", new Color(0, 0, 0, 0.92f));
        titleLabel.AddThemeConstantOverride("shadow_offset_x", 2);
        titleLabel.AddThemeConstantOverride("shadow_offset_y", 3);
        titleLabel.AddThemeConstantOverride("shadow_outline_size", 4);
        titleLabel.AddThemeColorOverride("font_outline_color", new Color(0.04f, 0.05f, 0.09f, 0.65f));
        slideContainer.AddChild(titleLabel);

        var visual = new MenuButtonVisual
        {
            Button = button,
            LocalizationKey = localizationKey,
            HoverBanner = hoverBanner,
            LeftGoldBar = leftGoldBar,
            BottomGoldLine = bottomGoldLine,
            SlideContainer = slideContainer,
            OrnamentLabel = ornamentLabel,
            TitleLabel = titleLabel
        };
        _menuButtons.Add(visual);

        button.MouseEntered += () => AnimateMenuHover(visual, isHovered: true);
        button.MouseExited += () => AnimateMenuHover(visual, isHovered: false);
        button.Pressed += onClick;

        return visual;
    }

    /// <summary>
    /// 게임을 껐다 켜도 저장된 진행 데이터(user://savegame.json)가 존재하는지 검사하여
    /// 이어하기 버튼의 활성화/비활성화(회색 처리 및 마우스 호버 무반응)를 갱신합니다.
    /// </summary>
    public void RefreshContinueButtonState()
    {
        if (_continueVisual == null)
        {
            return;
        }

        bool hasActiveGame = SaveGameManager.HasActiveGame();
        SetButtonEnabled(_continueVisual, hasActiveGame);
    }

    /// <summary>
    /// 메뉴 버튼의 활성화/비활성화 상태를 전환합니다.
    /// 비활성화 시 글자 및 장식 문양을 석판 회색으로 변경하고 마우스 커서와 호버 반응을 완전히 차단합니다.
    /// </summary>
    private void SetButtonEnabled(MenuButtonVisual visual, bool isEnabled)
    {
        visual.IsDisabled = !isEnabled;
        visual.Button.Disabled = !isEnabled;
        visual.Button.MouseDefaultCursorShape = isEnabled ? CursorShape.PointingHand : CursorShape.Arrow;

        visual.ActiveTween?.Kill();

        if (!isEnabled)
        {
            visual.SlideContainer.Position = new Vector2(BaseContentOffsetX, 0);
            visual.HoverBanner.Color = new Color(1, 1, 1, 0);
            visual.LeftGoldBar.Color = new Color(1, 1, 1, 0);
            visual.BottomGoldLine.Color = new Color(1, 1, 1, 0);
            visual.BottomGoldLine.Size = new Vector2(0, 1);

            visual.TitleLabel.AddThemeColorOverride("font_color", DisabledFontColor);
            visual.OrnamentLabel.AddThemeColorOverride("font_color", DisabledOrnamentColor);
        }
        else
        {
            visual.TitleLabel.AddThemeColorOverride("font_color", NormalFontColor);
            visual.OrnamentLabel.AddThemeColorOverride("font_color", NormalOrnamentColor);
        }
    }

    /// <summary>
    /// 마우스 호버 시 우측 슬라이드(+12px), 황금 글로우 발광, 배너 페이드인 및 하단 라인 확장을 수행합니다.
    /// 비활성화(Disabled) 상태일 경우 마우스 반응을 일절 실행하지 않습니다.
    /// </summary>
    private void AnimateMenuHover(MenuButtonVisual visual, bool isHovered)
    {
        if (visual.IsDisabled || visual.Button.Disabled)
        {
            return;
        }

        if (isHovered)
        {
            PlayHoverSound();
        }

        visual.ActiveTween?.Kill();

        float targetX = isHovered ? BaseContentOffsetX + HoverSlideOffsetX : BaseContentOffsetX;
        Color targetTextColor = isHovered ? HoverFontColor : NormalFontColor;
        Color targetOrnamentColor = isHovered ? HoverFontColor.Lightened(0.15f) : NormalOrnamentColor;
        Color targetBannerColor = new Color(1.0f, 1.0f, 1.0f, isHovered ? 0.78f : 0.0f);
        Color targetBarColor = new Color(1.0f, 0.85f, 0.40f, isHovered ? 0.95f : 0.0f);
        Color targetLineColor = new Color(0.95f, 0.78f, 0.36f, isHovered ? 0.55f : 0.0f);
        float targetLineWidth = isHovered ? FullLineTargetWidth : 0.0f;

        var tween = CreateTween();
        tween.SetParallel(true);
        tween.SetTrans(Tween.TransitionType.Cubic);
        tween.SetEase(Tween.EaseType.Out);

        tween.TweenProperty(visual.SlideContainer, "position:x", targetX, AnimationDuration);
        tween.TweenProperty(visual.TitleLabel, "theme_override_colors/font_color", targetTextColor, AnimationDuration);
        tween.TweenProperty(visual.OrnamentLabel, "theme_override_colors/font_color", targetOrnamentColor, AnimationDuration);
        tween.TweenProperty(visual.HoverBanner, "color", targetBannerColor, AnimationDuration);
        tween.TweenProperty(visual.LeftGoldBar, "color", targetBarColor, AnimationDuration);
        tween.TweenProperty(visual.BottomGoldLine, "color", targetLineColor, AnimationDuration);
        tween.TweenProperty(visual.BottomGoldLine, "size:x", targetLineWidth, AnimationDuration);

        visual.ActiveTween = tween;
    }

    /// <summary>
    /// 옵션 모달 팝업과 내부의 한국어/영어 언어 전환 버튼을 초기화합니다.
    /// </summary>
    private void SetupOptionsModal()
    {
        _optionsModalBackdrop = GetNodeOrNull<ColorRect>("%OptionsModalBackdrop");
        _optionsTitleLabel = GetNodeOrNull<Label>("%OptionsTitleLabel");
        _languageSettingLabel = GetNodeOrNull<Label>("%LanguageSettingLabel");
        _btnLangKo = GetNodeOrNull<Button>("%BtnLangKo");
        _btnLangEn = GetNodeOrNull<Button>("%BtnLangEn");
        _btnCloseOptions = GetNodeOrNull<Button>("%BtnCloseOptions");

        StyleModalButton(_btnLangKo, isSelected: false);
        StyleModalButton(_btnLangEn, isSelected: false);
        StyleModalButton(_btnCloseOptions, isSelected: true);

        if (_btnLangKo != null)
        {
            _btnLangKo.Pressed += () => ApplyLanguage("ko");
        }

        if (_btnLangEn != null)
        {
            _btnLangEn.Pressed += () => ApplyLanguage("en");
        }

        if (_btnCloseOptions != null)
        {
            _btnCloseOptions.Pressed += CloseOptionsModal;
        }

        BuildAudioSettingsRows();
    }

    /// <summary>
    /// 옵션 모달 내부(언어 설정 행 상단)에 전체·배경음악·효과음 3채널 볼륨 조절 행을 생성합니다.
    /// </summary>
    private void BuildAudioSettingsRows()
    {
        if (_languageSettingLabel?.GetParent() is not Control languageRow ||
            languageRow.GetParent() is not VBoxContainer modalVBox)
        {
            return;
        }

        _volumeRows.Clear();
        _sliderGrabberTexture = CreateGoldKnobTexture(bright: false);
        _sliderGrabberHighlightTexture = CreateGoldKnobTexture(bright: true);

        int insertIndex = languageRow.GetIndex();

        var audioSection = new VBoxContainer
        {
            Name = "AudioSettingsSection"
        };
        audioSection.AddThemeConstantOverride("separation", 14);
        modalVBox.AddChild(audioSection);
        modalVBox.MoveChild(audioSection, insertIndex);

        var sectionDivider = new ColorRect
        {
            Name = "AudioSectionDivider",
            CustomMinimumSize = new Vector2(0, 1),
            Color = new Color(0.78f, 0.64f, 0.32f, 0.30f)
        };
        modalVBox.AddChild(sectionDivider);
        modalVBox.MoveChild(sectionDivider, insertIndex + 1);

        CreateVolumeRow(audioSection, AudioChannel.Master, "options.master_volume");
        CreateVolumeRow(audioSection, AudioChannel.Bgm, "options.bgm_volume");
        CreateVolumeRow(audioSection, AudioChannel.Sfx, "options.sfx_volume");

        RefreshAllVolumeRowsUi();
    }

    private void CreateVolumeRow(VBoxContainer parent, AudioChannel channel, string localizationKey)
    {
        var rowBox = new HBoxContainer
        {
            Alignment = BoxContainer.AlignmentMode.Center
        };
        rowBox.AddThemeConstantOverride("separation", 12);
        parent.AddChild(rowBox);

        var titleLabel = new Label
        {
            Text = GetLocalizedString(localizationKey),
            CustomMinimumSize = new Vector2(168, 0),
            VerticalAlignment = VerticalAlignment.Center
        };
        titleLabel.AddThemeColorOverride("font_color", new Color(0.90f, 0.92f, 0.96f, 1.0f));
        titleLabel.AddThemeFontSizeOverride("font_size", 19);
        if (MenuFont != null)
        {
            titleLabel.AddThemeFontOverride("font", MenuFont);
        }
        rowBox.AddChild(titleLabel);

        var muteBtn = new Button
        {
            CustomMinimumSize = new Vector2(40, 36),
            FocusMode = FocusModeEnum.None,
            MouseDefaultCursorShape = CursorShape.PointingHand
        };
        StyleModalButton(muteBtn, isSelected: false);
        rowBox.AddChild(muteBtn);

        var speakerCanvas = new Control
        {
            MouseFilter = MouseFilterEnum.Ignore
        };
        speakerCanvas.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        muteBtn.AddChild(speakerCanvas);

        var slider = new HSlider
        {
            MinValue = 0,
            MaxValue = 100,
            Step = 1,
            Rounded = true,
            Scrollable = false,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ShrinkCenter,
            CustomMinimumSize = new Vector2(230, 32),
            FocusMode = FocusModeEnum.None,
            MouseDefaultCursorShape = CursorShape.PointingHand
        };
        StyleVolumeSlider(slider);
        rowBox.AddChild(slider);

        var valueInput = new LineEdit
        {
            CustomMinimumSize = new Vector2(64, 36),
            MaxLength = 3,
            Alignment = HorizontalAlignment.Center,
            SelectAllOnFocus = true,
            ContextMenuEnabled = false
        };
        StyleVolumeLineEdit(valueInput);
        rowBox.AddChild(valueInput);

        var row = new VolumeRowVisual
        {
            Channel = channel,
            LocalizationKey = localizationKey,
            TitleLabel = titleLabel,
            MuteButton = muteBtn,
            SpeakerIconCanvas = speakerCanvas,
            Slider = slider,
            ValueInput = valueInput,
            PreDragVolume = _audioSettings.GetSavedVolume(channel)
        };
        _volumeRows.Add(row);

        speakerCanvas.Draw += () => DrawSpeakerIcon(
            speakerCanvas,
            _audioSettings.IsMuted(row.Channel),
            _audioSettings.GetVolume(row.Channel));

        muteBtn.Pressed += () => OnVolumeMuteToggled(row);

        slider.DragStarted += () =>
        {
            int current = _audioSettings.GetVolume(row.Channel);
            if (current > 0)
            {
                row.PreDragVolume = current;
            }
        };
        slider.ValueChanged += val => OnVolumeSliderChanged(row, val);
        slider.DragEnded += _ => OnVolumeSliderDragEnded(row);

        valueInput.TextChanged += newText => OnVolumeInputChanged(row, newText);
        valueInput.TextSubmitted += submitted => OnVolumeInputCommitted(row, submitted, releaseFocus: true);
        valueInput.FocusExited += () => OnVolumeInputCommitted(row, valueInput.Text, releaseFocus: false);
    }

    private void OnVolumeMuteToggled(VolumeRowVisual row)
    {
        if (_isSyncingVolumeUi)
        {
            return;
        }

        _audioSettings.ToggleMute(row.Channel);
        AudioSettingsManager.ApplyToAudioServer(_audioSettings);
        AudioSettingsManager.Save(_audioSettings);
        SyncSingleVolumeRowUi(row, updateLineEditText: true);
    }

    private void OnVolumeSliderChanged(VolumeRowVisual row, double rawValue)
    {
        if (_isSyncingVolumeUi)
        {
            return;
        }

        int intVal = Mathf.Clamp(Mathf.RoundToInt((float)rawValue), 0, 100);
        _audioSettings.SetVolume(row.Channel, intVal, rememberPositiveVolume: false);
        AudioSettingsManager.ApplyToAudioServer(_audioSettings);
        SyncSingleVolumeRowUi(row, updateLineEditText: true);
    }

    private void OnVolumeSliderDragEnded(VolumeRowVisual row)
    {
        int finalVal = Mathf.Clamp(Mathf.RoundToInt((float)row.Slider.Value), 0, 100);
        if (finalVal > 0)
        {
            _audioSettings.SetVolume(row.Channel, finalVal, rememberPositiveVolume: true);
        }
        else
        {
            _audioSettings.SetVolume(row.Channel, 0, rememberPositiveVolume: false);
            if (row.PreDragVolume > 0)
            {
                _audioSettings.SetSavedVolume(row.Channel, row.PreDragVolume);
            }
        }

        AudioSettingsManager.ApplyToAudioServer(_audioSettings);
        AudioSettingsManager.Save(_audioSettings);
        SyncSingleVolumeRowUi(row, updateLineEditText: true);
    }

    private void OnVolumeInputChanged(VolumeRowVisual row, string rawText)
    {
        if (_isSyncingVolumeUi)
        {
            return;
        }

        var digitsBuilder = new StringBuilder(rawText.Length);
        foreach (char ch in rawText)
        {
            if (ch >= '0' && ch <= '9')
            {
                digitsBuilder.Append(ch);
            }
        }

        string sanitized = digitsBuilder.ToString();
        if (sanitized != rawText)
        {
            _isSyncingVolumeUi = true;
            row.ValueInput.Text = sanitized;
            row.ValueInput.CaretColumn = sanitized.Length;
            _isSyncingVolumeUi = false;
        }

        if (string.IsNullOrEmpty(sanitized))
        {
            return;
        }

        if (!int.TryParse(sanitized, out int parsed))
        {
            return;
        }

        int clamped = Math.Clamp(parsed, 0, 100);
        if (parsed != clamped)
        {
            string clampedText = clamped.ToString();
            _isSyncingVolumeUi = true;
            row.ValueInput.Text = clampedText;
            row.ValueInput.CaretColumn = clampedText.Length;
            _isSyncingVolumeUi = false;
        }

        _audioSettings.SetVolume(row.Channel, clamped, rememberPositiveVolume: true);
        AudioSettingsManager.ApplyToAudioServer(_audioSettings);
        SyncSingleVolumeRowUi(row, updateLineEditText: false);
    }

    private void OnVolumeInputCommitted(VolumeRowVisual row, string committedText, bool releaseFocus)
    {
        if (_isSyncingVolumeUi)
        {
            return;
        }

        if (int.TryParse(committedText.Trim(), out int parsed))
        {
            int clamped = Math.Clamp(parsed, 0, 100);
            _audioSettings.SetVolume(row.Channel, clamped, rememberPositiveVolume: true);
            AudioSettingsManager.ApplyToAudioServer(_audioSettings);
        }

        AudioSettingsManager.Save(_audioSettings);
        SyncSingleVolumeRowUi(row, updateLineEditText: true);

        if (releaseFocus)
        {
            row.ValueInput.ReleaseFocus();
        }
    }

    private void RefreshAllVolumeRowsUi()
    {
        foreach (var row in _volumeRows)
        {
            SyncSingleVolumeRowUi(row, updateLineEditText: true);
        }
    }

    private void SyncSingleVolumeRowUi(VolumeRowVisual row, bool updateLineEditText)
    {
        _isSyncingVolumeUi = true;
        try
        {
            int displayVol = _audioSettings.GetVolume(row.Channel);
            bool isMuted = _audioSettings.IsMuted(row.Channel);

            if (Mathf.RoundToInt((float)row.Slider.Value) != displayVol)
            {
                row.Slider.Value = displayVol;
            }

            if (updateLineEditText)
            {
                string volText = displayVol.ToString();
                if (row.ValueInput.Text != volText)
                {
                    row.ValueInput.Text = volText;
                }
            }

            StyleModalButton(row.MuteButton, isSelected: !isMuted && displayVol > 0);
            row.SpeakerIconCanvas.QueueRedraw();
        }
        finally
        {
            _isSyncingVolumeUi = false;
        }
    }

    /// <summary>
    /// 스피커 아이콘 버튼 내부에 해상도 열화 없는 신화풍 벡터 스피커 및 음파/음소거(✕) 심볼을 직접 렌더링합니다.
    /// </summary>
    private static void DrawSpeakerIcon(Control canvas, bool isMuted, int volume)
    {
        Vector2 center = canvas.Size * 0.5f;
        bool mutedState = isMuted || volume <= 0;

        Color iconColor = mutedState
            ? new Color(0.55f, 0.56f, 0.62f, 0.85f)
            : new Color(0.98f, 0.86f, 0.46f, 1.0f);

        // 스피커 몸체 + 나팔 콘 다각형
        float ox = center.X - 3.0f;
        float oy = center.Y;
        Vector2[] speakerCone =
        [
            new Vector2(ox - 7.0f, oy - 3.5f),
            new Vector2(ox - 3.0f, oy - 3.5f),
            new Vector2(ox + 3.0f, oy - 8.0f),
            new Vector2(ox + 3.0f, oy + 8.0f),
            new Vector2(ox - 3.0f, oy + 3.5f),
            new Vector2(ox - 7.0f, oy + 3.5f)
        ];
        canvas.DrawColoredPolygon(speakerCone, iconColor);

        if (mutedState)
        {
            Color muteCrossColor = new Color(0.92f, 0.42f, 0.38f, 0.95f);
            Vector2 c1 = new(ox + 6.5f, oy - 4.0f);
            Vector2 c2 = new(ox + 13.5f, oy + 4.0f);
            Vector2 c3 = new(ox + 13.5f, oy - 4.0f);
            Vector2 c4 = new(ox + 6.5f, oy + 4.0f);
            canvas.DrawLine(c1, c2, muteCrossColor, 2.0f, antialiased: true);
            canvas.DrawLine(c3, c4, muteCrossColor, 2.0f, antialiased: true);
        }
        else
        {
            Vector2 waveOrigin = new(ox + 3.5f, oy);
            canvas.DrawArc(waveOrigin, 5.2f, -0.68f, 0.68f, 12, iconColor, 1.8f, antialiased: true);
            if (volume >= 50)
            {
                canvas.DrawArc(waveOrigin, 9.2f, -0.75f, 0.75f, 14, iconColor, 1.8f, antialiased: true);
            }
        }
    }

    private void StyleVolumeSlider(HSlider slider)
    {
        var trackBox = new StyleBoxFlat
        {
            BgColor = new Color(0.08f, 0.10f, 0.16f, 0.95f),
            BorderColor = new Color(0.45f, 0.40f, 0.30f, 0.55f),
            BorderWidthLeft = 1,
            BorderWidthTop = 1,
            BorderWidthRight = 1,
            BorderWidthBottom = 1,
            CornerRadiusTopLeft = 4,
            CornerRadiusTopRight = 4,
            CornerRadiusBottomLeft = 4,
            CornerRadiusBottomRight = 4,
            ContentMarginTop = 5,
            ContentMarginBottom = 5
        };

        var fillBox = new StyleBoxFlat
        {
            BgColor = new Color(0.80f, 0.64f, 0.26f, 0.92f),
            CornerRadiusTopLeft = 4,
            CornerRadiusTopRight = 4,
            CornerRadiusBottomLeft = 4,
            CornerRadiusBottomRight = 4,
            ContentMarginTop = 5,
            ContentMarginBottom = 5
        };

        var fillHighlightBox = (StyleBoxFlat)fillBox.Duplicate();
        fillHighlightBox.BgColor = new Color(0.96f, 0.80f, 0.36f, 1.0f);

        slider.AddThemeStyleboxOverride("slider", trackBox);
        slider.AddThemeStyleboxOverride("grabber_area", fillBox);
        slider.AddThemeStyleboxOverride("grabber_area_highlight", fillHighlightBox);

        if (_sliderGrabberTexture != null)
        {
            slider.AddThemeIconOverride("grabber", _sliderGrabberTexture);
        }

        if (_sliderGrabberHighlightTexture != null)
        {
            slider.AddThemeIconOverride("grabber_highlight", _sliderGrabberHighlightTexture);
        }
    }

    private void StyleVolumeLineEdit(LineEdit input)
    {
        var normalBox = new StyleBoxFlat
        {
            BgColor = new Color(0.08f, 0.10f, 0.16f, 0.94f),
            BorderColor = new Color(0.50f, 0.44f, 0.34f, 0.65f),
            BorderWidthLeft = 1,
            BorderWidthTop = 1,
            BorderWidthRight = 1,
            BorderWidthBottom = 1,
            CornerRadiusTopLeft = 3,
            CornerRadiusTopRight = 3,
            CornerRadiusBottomLeft = 3,
            CornerRadiusBottomRight = 3
        };

        var focusBox = (StyleBoxFlat)normalBox.Duplicate();
        focusBox.BgColor = new Color(0.14f, 0.13f, 0.09f, 0.98f);
        focusBox.BorderColor = new Color(1.0f, 0.86f, 0.44f, 1.0f);

        input.AddThemeStyleboxOverride("normal", normalBox);
        input.AddThemeStyleboxOverride("focus", focusBox);
        input.AddThemeColorOverride("font_color", new Color(0.96f, 0.92f, 0.80f, 1.0f));
        input.AddThemeColorOverride("caret_color", new Color(1.0f, 0.88f, 0.48f, 1.0f));
        input.AddThemeColorOverride("selection_color", new Color(0.78f, 0.62f, 0.24f, 0.45f));
        input.AddThemeFontSizeOverride("font_size", 17);
        if (EnglishDisplayFont != null)
        {
            input.AddThemeFontOverride("font", EnglishDisplayFont);
        }
    }

    private static Texture2D CreateGoldKnobTexture(bool bright)
    {
        var gradient = new Gradient
        {
            Offsets = [0.0f, 0.62f, 0.82f, 1.0f],
            Colors =
            [
                bright ? new Color(1.0f, 0.97f, 0.82f, 1.0f) : new Color(0.98f, 0.88f, 0.56f, 1.0f),
                bright ? new Color(0.98f, 0.82f, 0.36f, 1.0f) : new Color(0.84f, 0.66f, 0.26f, 1.0f),
                new Color(0.28f, 0.20f, 0.08f, 0.95f),
                new Color(0.0f, 0.0f, 0.0f, 0.0f)
            ]
        };

        return new GradientTexture2D
        {
            Gradient = gradient,
            Width = 20,
            Height = 20,
            Fill = GradientTexture2D.FillEnum.Radial,
            FillFrom = new Vector2(0.5f, 0.5f),
            FillTo = new Vector2(0.5f, 0.0f)
        };
    }

    /// <summary>
    /// 석판/황금 테두리 톤에 맞춘 옵션 창 내부 버튼 스타일을 지정합니다.
    /// </summary>
    private static void StyleModalButton(Button? button, bool isSelected)
    {
        if (button == null)
        {
            return;
        }

        var normalBox = new StyleBoxFlat
        {
            BgColor = isSelected ? new Color(0.20f, 0.16f, 0.08f, 0.92f) : new Color(0.09f, 0.11f, 0.17f, 0.90f),
            BorderColor = isSelected ? new Color(0.95f, 0.78f, 0.36f, 0.95f) : new Color(0.45f, 0.42f, 0.36f, 0.55f),
            BorderWidthLeft = 1,
            BorderWidthTop = 1,
            BorderWidthRight = 1,
            BorderWidthBottom = 1,
            CornerRadiusTopLeft = 3,
            CornerRadiusTopRight = 3,
            CornerRadiusBottomLeft = 3,
            CornerRadiusBottomRight = 3
        };

        var hoverBox = (StyleBoxFlat)normalBox.Duplicate();
        hoverBox.BgColor = new Color(0.26f, 0.20f, 0.09f, 0.96f);
        hoverBox.BorderColor = new Color(1.0f, 0.86f, 0.44f, 1.0f);

        button.AddThemeStyleboxOverride("normal", normalBox);
        button.AddThemeStyleboxOverride("hover", hoverBox);
        button.AddThemeStyleboxOverride("pressed", hoverBox);
        button.AddThemeColorOverride("font_color", isSelected ? new Color(1.0f, 0.88f, 0.48f) : new Color(0.88f, 0.90f, 0.95f));
        button.AddThemeColorOverride("font_hover_color", new Color(1.0f, 0.90f, 0.52f));
    }

    /// <summary>
    /// 다국어 JSON 테이블(<c>res://Assets/Localization/main_menu_i18n.json</c>)을 로드합니다.
    /// 파일이 없거나 손상된 경우에도 내장 폴백 테이블로 안전하게 동작합니다.
    /// </summary>
    private void LoadLocalizationTable()
    {
        _i18nTable["ko"] = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["menu.new_game"] = "새로하기",
            ["menu.continue"] = "이어하기",
            ["menu.options"] = "옵션",
            ["menu.quit"] = "게임종료",
            ["options.title"] = "환경 설정",
            ["options.master_volume"] = "전체 볼륨",
            ["options.bgm_volume"] = "배경음악",
            ["options.sfx_volume"] = "효과음",
            ["options.language_label"] = "표시 언어 (Language)",
            ["options.close"] = "확인 및 닫기",
            ["new_game_confirm.title"] = "새로하기 확인",
            ["new_game_confirm.message"] = "이미 진행 중인 게임이 있습니다.\n그래도 새로하시겠습니까?",
            ["new_game_confirm.confirm"] = "확인",
            ["new_game_confirm.close"] = "닫기",
            ["setup.back_to_menu"] = "◀ 메인 메뉴로",
            ["setup.title"] = "세계 창조 (NEW GAME)",
            ["setup.tab_divinity"] = "1. 신격 및 진명",
            ["setup.tab_species"] = "2. 수호 종족",
            ["setup.tab_world"] = "3. 세계 규칙",
            ["setup.true_name_label"] = "신으로서의 진명:",
            ["setup.btn_random_name"] = "진명 랜덤",
            ["setup.btn_random_divinity_tab"] = "신격·진명 랜덤",
            ["setup.btn_random_species_tab"] = "수호 종족 랜덤",
            ["setup.btn_random_world_tab"] = "세계 규칙 랜덤",
            ["setup.filter_label"] = "해금 필터:",
            ["setup.filter_all"] = "전체 보기",
            ["setup.filter_unlocked"] = "해금된 것만",
            ["setup.filter_locked"] = "해금되지 않은 것만",
            ["setup.sort_label"] = "정렬:",
            ["setup.sort_default"] = "기본순",
            ["setup.sort_alpha"] = "가나다순",
            ["setup.preview_divinity_header"] = "✦ 선택된 신격 프리뷰",
            ["setup.preview_species_header"] = "✦ 선택된 수호 종족 프리뷰",
            ["setup.preview_trait_title"] = "[특성 요약]",
            ["setup.preview_starting_power"] = "시작 권능",
            ["setup.species_section_title"] = "수호할 필멸자 종족을 선택하세요 (미해금 클릭 시 해금 조건 확인)",
            ["setup.world_section_title"] = "세계의 난이도, 규모, 경쟁 신의 수 및 시드를 설정하세요",
            ["setup.difficulty_label"] = "1. 난이도 선택 (초기 자원 및 경쟁 세력 자원 차등)",
            ["setup.world_size_label"] = "2. 월드 크기 (Map Size)",
            ["setup.size_small"] = "소형 (12 × 12)",
            ["setup.size_standard"] = "표준 (16 × 16)",
            ["setup.size_large"] = "대형 (24 × 24)",
            ["setup.rival_count_label"] = "3. 경쟁 NPC 신의 수 (Rival Gods)",
            ["setup.seed_label"] = "4. 세계의 씨앗 (World Seed)",
            ["setup.btn_random_seed"] = "시드 무작위 생성",
            ["setup.world_preview_header"] = "✦ 세계 창조 종합 브리핑",
            ["setup.btn_all_random"] = "전부 랜덤",
            ["setup.btn_start_game"] = "✦ 창세 시작 ✦"
        };

        _i18nTable["en"] = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["menu.new_game"] = "NEW GAME",
            ["menu.continue"] = "CONTINUE",
            ["menu.options"] = "OPTIONS",
            ["menu.quit"] = "EXIT GAME",
            ["options.title"] = "OPTIONS",
            ["options.master_volume"] = "Master Volume",
            ["options.bgm_volume"] = "Music (BGM)",
            ["options.sfx_volume"] = "Sound Effects (SFX)",
            ["options.language_label"] = "Display Language (표시 언어)",
            ["options.close"] = "CONFIRM & CLOSE",
            ["new_game_confirm.title"] = "NEW GAME",
            ["new_game_confirm.message"] = "A game is already in progress.\nDo you still want to start a new game?",
            ["new_game_confirm.confirm"] = "CONFIRM",
            ["new_game_confirm.close"] = "CLOSE",
            ["setup.back_to_menu"] = "◀ BACK TO MENU",
            ["setup.title"] = "WORLD CREATION (NEW GAME)",
            ["setup.tab_divinity"] = "1. DIVINITY & TRUE NAME",
            ["setup.tab_species"] = "2. GUARDIAN SPECIES",
            ["setup.tab_world"] = "3. WORLD RULES",
            ["setup.true_name_label"] = "True Name of Divinity:",
            ["setup.btn_random_name"] = "Random Name",
            ["setup.btn_random_divinity_tab"] = "Random God & Name",
            ["setup.btn_random_species_tab"] = "Random Species",
            ["setup.btn_random_world_tab"] = "Random World Rules",
            ["setup.filter_label"] = "Filter:",
            ["setup.filter_all"] = "All",
            ["setup.filter_unlocked"] = "Unlocked Only",
            ["setup.filter_locked"] = "Locked Only",
            ["setup.sort_label"] = "Sort:",
            ["setup.sort_default"] = "Default",
            ["setup.sort_alpha"] = "A - Z",
            ["setup.preview_divinity_header"] = "✦ DIVINITY PREVIEW",
            ["setup.preview_species_header"] = "✦ GUARDIAN SPECIES PREVIEW",
            ["setup.preview_trait_title"] = "[Trait Summary]",
            ["setup.preview_starting_power"] = "Starting Power",
            ["setup.species_section_title"] = "Choose a mortal species to guide (Click locked entries to view conditions)",
            ["setup.world_section_title"] = "Configure world difficulty, map size, rival gods, and procedural seed",
            ["setup.difficulty_label"] = "1. Difficulty (Adjusts Starting & Rival Resources)",
            ["setup.world_size_label"] = "2. World Map Size",
            ["setup.size_small"] = "Small (12 × 12)",
            ["setup.size_standard"] = "Standard (16 × 16)",
            ["setup.size_large"] = "Large (24 × 24)",
            ["setup.rival_count_label"] = "3. Number of Rival NPC Gods",
            ["setup.seed_label"] = "4. World Map Seed",
            ["setup.btn_random_seed"] = "Randomize Seed",
            ["setup.world_preview_header"] = "✦ WORLD CREATION BRIEFING",
            ["setup.btn_all_random"] = "ALL RANDOM",
            ["setup.btn_start_game"] = "✦ START CREATION ✦"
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
            GD.PushWarning($"[MainMenu] 다국어 JSON 로드 중 경미한 예외 발생(기본값 사용): {ex.Message}");
        }
    }

    private string GetLocalizedString(string key)
    {
        string lang = string.Equals(CurrentLanguage, "en", StringComparison.OrdinalIgnoreCase) ? "en" : "ko";
        if (_i18nTable.TryGetValue(lang, out var dict) && dict.TryGetValue(key, out string? value))
        {
            return value;
        }

        return key;
    }

    /// <summary>
    /// 선택된 언어("ko" 또는 "en")에 맞춰 모든 메뉴 버튼 텍스트, 옵션 창 문구, 서체를 즉시 갱신합니다.
    /// </summary>
    public void ApplyLanguage(string languageCode)
    {
        bool isEnglish = string.Equals(languageCode, "en", StringComparison.OrdinalIgnoreCase);
        CurrentLanguage = isEnglish ? "en" : "ko";
        ActiveLanguage = CurrentLanguage;
        TranslationServer.SetLocale(CurrentLanguage);

        Font? activeMenuFont = isEnglish ? _englishWithKoreanFallback : MenuFont;
        int activeSize = isEnglish ? EnglishFontSize : FontSize;

        foreach (var visual in _menuButtons)
        {
            visual.TitleLabel.Text = GetLocalizedString(visual.LocalizationKey);
            if (activeMenuFont != null)
            {
                visual.TitleLabel.AddThemeFontOverride("font", activeMenuFont);
            }
            visual.TitleLabel.AddThemeFontSizeOverride("font_size", activeSize);

            // 비활성화된 항목은 회색 스타일을 계속 유지
            if (visual.IsDisabled || visual.Button.Disabled)
            {
                visual.TitleLabel.AddThemeColorOverride("font_color", DisabledFontColor);
                visual.OrnamentLabel.AddThemeColorOverride("font_color", DisabledOrnamentColor);
            }
        }

        if (_optionsTitleLabel != null)
        {
            _optionsTitleLabel.Text = $"✦   {GetLocalizedString("options.title")}   ✦";
            if (activeMenuFont != null)
            {
                _optionsTitleLabel.AddThemeFontOverride("font", activeMenuFont);
            }
        }

        if (_languageSettingLabel != null)
        {
            _languageSettingLabel.Text = GetLocalizedString("options.language_label");
        }

        foreach (var row in _volumeRows)
        {
            row.TitleLabel.Text = GetLocalizedString(row.LocalizationKey);
            if (activeMenuFont != null)
            {
                row.TitleLabel.AddThemeFontOverride("font", activeMenuFont);
            }
            row.TitleLabel.AddThemeFontSizeOverride("font_size", isEnglish ? 17 : 19);
        }

        if (_btnCloseOptions != null)
        {
            _btnCloseOptions.Text = GetLocalizedString("options.close");
            if (activeMenuFont != null)
            {
                _btnCloseOptions.AddThemeFontOverride("font", activeMenuFont);
            }
        }

        StyleModalButton(_btnLangKo, isSelected: !isEnglish);
        StyleModalButton(_btnLangEn, isSelected: isEnglish);

        if (_newGameConfirmTitleLabel != null)
        {
            _newGameConfirmTitleLabel.Text = $"✦   {GetLocalizedString("new_game_confirm.title")}   ✦";
            if (activeMenuFont != null)
            {
                _newGameConfirmTitleLabel.AddThemeFontOverride("font", activeMenuFont);
            }
        }

        if (_newGameConfirmMessageLabel != null)
        {
            _newGameConfirmMessageLabel.Text = GetLocalizedString("new_game_confirm.message");
            if (activeMenuFont != null)
            {
                _newGameConfirmMessageLabel.AddThemeFontOverride("font", activeMenuFont);
            }
        }

        if (_btnConfirmNewGame != null)
        {
            _btnConfirmNewGame.Text = GetLocalizedString("new_game_confirm.confirm");
            if (activeMenuFont != null)
            {
                _btnConfirmNewGame.AddThemeFontOverride("font", activeMenuFont);
            }
        }

        if (_btnCloseNewGameConfirm != null)
        {
            _btnCloseNewGameConfirm.Text = GetLocalizedString("new_game_confirm.close");
            if (activeMenuFont != null)
            {
                _btnCloseNewGameConfirm.AddThemeFontOverride("font", activeMenuFont);
            }
        }
    }

    /// <summary>
    /// 화면 진입 시 부드러운 페이드인과 배경의 미세 시네마틱 호흡(Ken Burns) 애니메이션을 시작합니다.
    /// </summary>
    private void StartEntryFadeAndBreathing()
    {
        Modulate = new Color(1, 1, 1, 0);
        var fadeTween = CreateTween();
        fadeTween.SetTrans(Tween.TransitionType.Sine);
        fadeTween.SetEase(Tween.EaseType.Out);
        fadeTween.TweenProperty(this, "modulate:a", 1.0f, 0.55f);

        if (!EnableBackgroundBreathing || _background == null)
        {
            return;
        }

        Callable.From(BeginBackgroundLoop).CallDeferred();
    }

    private void BeginBackgroundLoop()
    {
        if (_background == null || !IsInsideTree())
        {
            return;
        }

        _background.PivotOffset = _background.Size * 0.5f;
        _background.Resized += () =>
        {
            if (_background != null)
            {
                _background.PivotOffset = _background.Size * 0.5f;
            }
        };

        var targetScale = new Vector2(BackgroundBreathScale, BackgroundBreathScale);
        var breathTween = CreateTween();
        breathTween.SetLoops();
        breathTween.SetTrans(Tween.TransitionType.Sine);
        breathTween.SetEase(Tween.EaseType.InOut);
        breathTween.TweenProperty(_background, "scale", targetScale, 14.0f);
        breathTween.TweenProperty(_background, "scale", Vector2.One, 14.0f);
    }

    /// <summary>
    /// 메인 화면 전역 마우스 클릭 및 버튼 호버 효과음을 재생하는 AudioStreamPlayer들을 초기화합니다.
    /// 다중 동시 재생(MaxPolyphony=8)과 무음 킵얼라이브 스트림으로 텀을 두고 조작해도 지연 없이 즉시 재생되도록 최적화합니다.
    /// </summary>
    private void SetupClickAudio()
    {
        ClickSound ??= GD.Load<AudioStream>("res://Assets/Audio/main_menu_click.wav");
        HoverSound ??= GD.Load<AudioStream>("res://Assets/Audio/main_menu_hover.wav");
        BackgroundMusic ??= GD.Load<AudioStream>("res://Assets/Audio/main_menu_bgm.mp3");

        _clickAudioPlayer = new AudioStreamPlayer
        {
            Name = "ClickAudioPlayer",
            Stream = ClickSound,
            VolumeDb = ClickSoundVolumeDb,
            Bus = AudioSettingsManager.SfxBusName,
            MaxPolyphony = 8
        };
        AddChild(_clickAudioPlayer);

        _hoverAudioPlayer = new AudioStreamPlayer
        {
            Name = "HoverAudioPlayer",
            Stream = HoverSound,
            VolumeDb = HoverSoundVolumeDb,
            Bus = AudioSettingsManager.SfxBusName,
            MaxPolyphony = 8
        };
        AddChild(_hoverAudioPlayer);

        SetupBackgroundMusicPlayer();

        if (KeepAudioDeviceAwake)
        {
            // 18ms 초단음 클릭이 OS 오디오 절전 해제 지연(20~50ms)에 묻히지 않도록 무음 PCM 루프로 오디오 장치를 활성 유지
            var silentStream = new AudioStreamWav
            {
                Format = AudioStreamWav.FormatEnum.Format16Bits,
                MixRate = 44100,
                Stereo = false,
                LoopMode = AudioStreamWav.LoopModeEnum.Forward,
                LoopBegin = 0,
                LoopEnd = 4410,
                Data = new byte[4410 * 2]
            };

            _audioKeepAlivePlayer = new AudioStreamPlayer
            {
                Name = "AudioKeepAlivePlayer",
                Stream = silentStream,
                VolumeDb = -80.0f,
                Bus = AudioSettingsManager.MasterBusName,
                Autoplay = true
            };
            AddChild(_audioKeepAlivePlayer);
            _audioKeepAlivePlayer.Play();
        }
    }

    /// <summary>
    /// 메인 화면 배경 음악(BGM)을 무한 루프로 설정하고, 진입 시 부드럽게 페이드인 재생합니다.
    /// </summary>
    private void SetupBackgroundMusicPlayer()
    {
        if (BackgroundMusic == null)
        {
            return;
        }

        if (BackgroundMusic is AudioStreamMP3 mp3Stream)
        {
            mp3Stream.Loop = true;
        }
        else if (BackgroundMusic is AudioStreamOggVorbis oggStream)
        {
            oggStream.Loop = true;
        }

        float startVolumeDb = BgmFadeInDuration > 0.0f ? -45.0f : BackgroundMusicVolumeDb;
        _bgmAudioPlayer = new AudioStreamPlayer
        {
            Name = "BgmAudioPlayer",
            Stream = BackgroundMusic,
            VolumeDb = startVolumeDb,
            Bus = AudioSettingsManager.BgmBusName
        };
        _bgmAudioPlayer.Finished += () => _bgmAudioPlayer?.Play(0.0f);
        AddChild(_bgmAudioPlayer);
        _bgmAudioPlayer.Play();

        if (BgmFadeInDuration > 0.0f)
        {
            var bgmTween = CreateTween();
            bgmTween.SetTrans(Tween.TransitionType.Sine);
            bgmTween.SetEase(Tween.EaseType.Out);
            bgmTween.TweenProperty(_bgmAudioPlayer, "volume_db", BackgroundMusicVolumeDb, BgmFadeInDuration);
        }
    }

    /// <summary>
    /// 클릭 효과음을 재생합니다.
    /// </summary>
    private void PlayClickSound() => PlayAudioStream(_clickAudioPlayer, ClickSound, ClickSoundVolumeDb);

    /// <summary>
    /// 버튼 호버 효과음을 재생합니다.
    /// </summary>
    private void PlayHoverSound() => PlayAudioStream(_hoverAudioPlayer, HoverSound, HoverSoundVolumeDb);

    /// <summary>
    /// 지정된 AudioStreamPlayer에 최신 스트림과 볼륨을 반영하고 처음(0.0s)부터 즉시 재생합니다.
    /// </summary>
    private static void PlayAudioStream(AudioStreamPlayer? player, AudioStream? stream, float volumeDb)
    {
        if (player == null)
        {
            return;
        }

        if (stream != null && player.Stream != stream)
        {
            player.Stream = stream;
        }

        player.VolumeDb = volumeDb;
        if (player.Stream != null)
        {
            player.Play(0.0f);
        }
    }

    /// <summary>
    /// 메인 화면(배경 및 모든 UI 포함)에서 마우스 왼쪽 버튼을 클릭할 때마다 클릭 효과음을 재생합니다.
    /// </summary>
    public override void _Input(InputEvent @event)
    {
        if (@event is InputEventMouseButton mouseBtn &&
            mouseBtn.Pressed &&
            mouseBtn.ButtonIndex == MouseButton.Left)
        {
            PlayClickSound();
        }
    }

    /// <summary>
    /// 키보드 ESC 입력 시 옵션 창이 열려 있으면 옵션 창을 닫고, 평상시에는 게임을 종료합니다.
    /// </summary>
    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is InputEventKey keyEvent && keyEvent.Pressed && keyEvent.Keycode == Key.Escape)
        {
            if (_newGameConfirmBackdrop != null && _newGameConfirmBackdrop.Visible)
            {
                CloseNewGameConfirmModal();
                GetViewport().SetInputAsHandled();
                return;
            }

            if (_optionsModalBackdrop != null && _optionsModalBackdrop.Visible)
            {
                CloseOptionsModal();
                GetViewport().SetInputAsHandled();
                return;
            }

            GetTree().Quit();
        }
    }

    private void OnNewGamePressed()
    {
        if (SaveGameManager.HasActiveGame())
        {
            if (_newGameConfirmBackdrop != null)
            {
                _newGameConfirmBackdrop.Visible = true;
            }
            return;
        }

        StartNewGameConfirmed();
    }

    private void StartNewGameConfirmed()
    {
        GD.Print("[MainMenu] 새로하기 설정('세계 창조') 씬으로 전환합니다.");
        ActiveLanguage = CurrentLanguage;
        GetTree().ChangeSceneToFile("res://NewGameSetup.tscn");
    }

    private void CloseNewGameConfirmModal()
    {
        if (_newGameConfirmBackdrop != null)
        {
            _newGameConfirmBackdrop.Visible = false;
        }
    }

    /// <summary>
    /// 진행 중인 게임이 있을 때 [새로하기] 클릭 시 덮어쓰기 여부를 묻는 신화풍 확인 모달 팝업을 구성합니다.
    /// </summary>
    private void SetupNewGameConfirmModal()
    {
        _newGameConfirmBackdrop = new ColorRect
        {
            Name = "NewGameConfirmBackdrop",
            Visible = false,
            Color = new Color(0.02f, 0.03f, 0.06f, 0.76f),
            MouseFilter = MouseFilterEnum.Stop
        };
        _newGameConfirmBackdrop.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(_newGameConfirmBackdrop);

        var center = new CenterContainer();
        center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _newGameConfirmBackdrop.AddChild(center);

        var panelBox = new StyleBoxFlat
        {
            ContentMarginLeft = 36.0f,
            ContentMarginTop = 28.0f,
            ContentMarginRight = 36.0f,
            ContentMarginBottom = 28.0f,
            BgColor = new Color(0.055f, 0.072f, 0.115f, 0.96f),
            BorderWidthLeft = 1,
            BorderWidthTop = 1,
            BorderWidthRight = 1,
            BorderWidthBottom = 1,
            BorderColor = new Color(0.78f, 0.64f, 0.32f, 0.72f),
            CornerRadiusTopLeft = 4,
            CornerRadiusTopRight = 4,
            CornerRadiusBottomRight = 4,
            CornerRadiusBottomLeft = 4,
            ShadowColor = new Color(0, 0, 0, 0.75f),
            ShadowSize = 24
        };

        var panel = new PanelContainer
        {
            CustomMinimumSize = new Vector2(480, 230)
        };
        panel.AddThemeStyleboxOverride("panel", panelBox);
        center.AddChild(panel);

        var vbox = new VBoxContainer();
        vbox.AddThemeConstantOverride("separation", 18);
        panel.AddChild(vbox);

        _newGameConfirmTitleLabel = new Label
        {
            HorizontalAlignment = HorizontalAlignment.Center
        };
        _newGameConfirmTitleLabel.AddThemeColorOverride("font_color", new Color(0.96f, 0.84f, 0.48f, 1.0f));
        _newGameConfirmTitleLabel.AddThemeColorOverride("font_shadow_color", new Color(0, 0, 0, 0.9f));
        _newGameConfirmTitleLabel.AddThemeConstantOverride("shadow_offset_x", 1);
        _newGameConfirmTitleLabel.AddThemeConstantOverride("shadow_offset_y", 2);
        _newGameConfirmTitleLabel.AddThemeFontSizeOverride("font_size", 24);
        vbox.AddChild(_newGameConfirmTitleLabel);

        var divider = new ColorRect
        {
            CustomMinimumSize = new Vector2(0, 1),
            Color = new Color(0.78f, 0.64f, 0.32f, 0.42f)
        };
        vbox.AddChild(divider);

        _newGameConfirmMessageLabel = new Label
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            SizeFlagsVertical = SizeFlags.ExpandFill,
            AutowrapMode = TextServer.AutowrapMode.WordSmart
        };
        _newGameConfirmMessageLabel.AddThemeColorOverride("font_color", new Color(0.90f, 0.92f, 0.96f, 1.0f));
        _newGameConfirmMessageLabel.AddThemeFontSizeOverride("font_size", 19);
        vbox.AddChild(_newGameConfirmMessageLabel);

        var btnRow = new HBoxContainer
        {
            Alignment = BoxContainer.AlignmentMode.Center
        };
        btnRow.AddThemeConstantOverride("separation", 20);
        vbox.AddChild(btnRow);

        _btnCloseNewGameConfirm = new Button
        {
            CustomMinimumSize = new Vector2(140, 42),
            FocusMode = FocusModeEnum.None,
            MouseDefaultCursorShape = CursorShape.PointingHand
        };
        _btnCloseNewGameConfirm.AddThemeFontSizeOverride("font_size", 18);
        StyleModalButton(_btnCloseNewGameConfirm, isSelected: false);
        _btnCloseNewGameConfirm.Pressed += CloseNewGameConfirmModal;
        btnRow.AddChild(_btnCloseNewGameConfirm);

        _btnConfirmNewGame = new Button
        {
            CustomMinimumSize = new Vector2(140, 42),
            FocusMode = FocusModeEnum.None,
            MouseDefaultCursorShape = CursorShape.PointingHand
        };
        _btnConfirmNewGame.AddThemeFontSizeOverride("font_size", 18);
        StyleModalButton(_btnConfirmNewGame, isSelected: true);
        _btnConfirmNewGame.Pressed += StartNewGameConfirmed;
        btnRow.AddChild(_btnConfirmNewGame);
    }

    private void OnContinuePressed()
    {
        if (!SaveGameManager.HasActiveGame())
        {
            GD.PushWarning("[MainMenu] 진행 중인 세이브가 없어 이어하기를 시작할 수 없습니다.");
            return;
        }

        var save = SaveGameManager.LoadGame();
        if (save != null)
        {
            SaveGameManager.PendingLoadData = save;
            GD.Print($"[MainMenu] 이어하기 선택: 턴 {save.CurrentTurn} (신성력 {save.CurrentDivinity}) 세이브 데이터를 복원합니다.");
            GetTree().ChangeSceneToFile("res://Main.tscn");
        }
    }

    private void OnOptionsPressed()
    {
        if (_optionsModalBackdrop != null)
        {
            RefreshAllVolumeRowsUi();
            _optionsModalBackdrop.Visible = true;
        }
    }

    private void CloseOptionsModal()
    {
        AudioSettingsManager.Save(_audioSettings);
        if (_optionsModalBackdrop != null)
        {
            _optionsModalBackdrop.Visible = false;
        }
    }

    private void OnQuitPressed()
    {
        GD.Print("[MainMenu] 게임종료 선택: 애플리케이션을 종료합니다.");
        GetTree().Quit();
    }
}
