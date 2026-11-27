using Godot;

namespace SeedOfDivinity.Game.Scripts;

/// <summary>
/// 게임의 타이틀 및 메인 메뉴 화면을 담당하는 컨트롤러 스크립트입니다.
/// 화면 중앙의 메뉴 버튼(새로하기, 이어하기, 옵션)과 마우스 호버 확대 애니메이션을 처리합니다.
/// </summary>
public partial class MainMenu : Control
{
    [ExportGroup("1. 배경 및 텍스트 기본 설정")]
    /// <summary>화면 전체를 채울 배경 색상입니다. (기본값: 검은색)</summary>
    [Export]
    public Color BackgroundColor { get; set; } = Colors.Black;

    /// <summary>메뉴 버튼 기본 글자 크기(px)입니다.</summary>
    [Export(PropertyHint.Range, "20,96,2")]
    public int FontSize { get; set; } = 44;

    /// <summary>메뉴 버튼 기본 글자 색상입니다.</summary>
    [Export]
    public Color NormalFontColor { get; set; } = new Color(0.82f, 0.85f, 0.90f);

    /// <summary>마우스를 올렸을 때 강조할 글자 색상입니다.</summary>
    [Export]
    public Color HoverFontColor { get; set; } = new Color(1.0f, 0.92f, 0.45f);

    [ExportGroup("2. 마우스 호버 애니메이션")]
    /// <summary>마우스를 올렸을 때 글자가 커지는 확대 배율입니다. (1.15 = 15% 확대)</summary>
    [Export(PropertyHint.Range, "1.0,1.5,0.02")]
    public float HoverScale { get; set; } = 1.15f;

    /// <summary>확대/축소 전환에 걸리는 시간(초)입니다.</summary>
    [Export(PropertyHint.Range, "0.05,0.5,0.01")]
    public float AnimationDuration { get; set; } = 0.14f;

    private ColorRect? _backgroundRect;
    private Button? _btnNewGame;
    private Button? _btnContinue;
    private Button? _btnOptions;

    public override void _Ready()
    {
        _backgroundRect = GetNodeOrNull<ColorRect>("Background");
        _btnNewGame = GetNodeOrNull<Button>("CenterContainer/MenuBox/BtnNewGame");
        _btnContinue = GetNodeOrNull<Button>("CenterContainer/MenuBox/BtnContinue");
        _btnOptions = GetNodeOrNull<Button>("CenterContainer/MenuBox/BtnOptions");

        if (_backgroundRect != null)
        {
            _backgroundRect.Color = BackgroundColor;
        }

        SetupMenuButton(_btnNewGame, OnNewGamePressed);
        SetupMenuButton(_btnContinue, OnContinuePressed);
        SetupMenuButton(_btnOptions, OnOptionsPressed);
    }

    /// <summary>
    /// 메뉴 버튼의 폰트, 플랫 스타일, 마우스 호버 확대 애니메이션 및 클릭 이벤트를 연결합니다.
    /// </summary>
    private void SetupMenuButton(Button? button, System.Action onClick)
    {
        if (button == null) return;

        button.Flat = true;
        button.FocusMode = FocusModeEnum.None;
        button.MouseDefaultCursorShape = CursorShape.PointingHand;
        button.AddThemeFontSizeOverride("font_size", FontSize);
        button.AddThemeColorOverride("font_color", NormalFontColor);
        button.AddThemeColorOverride("font_hover_color", HoverFontColor);
        button.AddThemeColorOverride("font_focus_color", HoverFontColor);
        button.AddThemeColorOverride("font_pressed_color", HoverFontColor.Darkened(0.2f));

        // 마우스 호버 시 자연스럽게 중심축을 기준으로 커지도록 설정
        button.MouseEntered += () => AnimateHover(button, isHovered: true);
        button.MouseExited += () => AnimateHover(button, isHovered: false);
        button.Pressed += onClick;
    }

    /// <summary>
    /// 마우스가 올라가거나 벗어날 때 부드럽게 크기가 변하는 Tween 애니메이션을 실행합니다.
    /// </summary>
    private void AnimateHover(Button button, bool isHovered)
    {
        // 버튼 중심을 기준으로 확대되도록 피벗 오프셋 설정
        button.PivotOffset = button.Size * 0.5f;

        Vector2 targetScale = isHovered ? new Vector2(HoverScale, HoverScale) : Vector2.One;

        var tween = CreateTween();
        tween.SetTrans(Tween.TransitionType.Quad);
        tween.SetEase(Tween.EaseType.Out);
        tween.TweenProperty(button, "scale", targetScale, AnimationDuration);
    }

    /// <summary>
    /// 키보드 ESC 입력 시 게임을 바로 종료할 수 있도록 편의를 제공합니다.
    /// </summary>
    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is InputEventKey keyEvent && keyEvent.Pressed && keyEvent.Keycode == Key.Escape)
        {
            GetTree().Quit();
        }
    }

    private void OnNewGamePressed()
    {
        GD.Print("[MainMenu] 새로하기 선택: 2.5D 게임 월드로 진입합니다.");
        GetTree().ChangeSceneToFile("res://Main.tscn");
    }

    private void OnContinuePressed()
    {
        GD.Print("[MainMenu] 이어하기 선택 (세이브 시스템 준비 중)");
    }

    private void OnOptionsPressed()
    {
        GD.Print("[MainMenu] 옵션 선택 (설정창 준비 중)");
    }
}
