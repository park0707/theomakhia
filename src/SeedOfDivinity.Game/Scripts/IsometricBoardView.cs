using System.Linq;
using System.Text;
using Godot;
using SeedOfDivinity.Core.Civilization;
using SeedOfDivinity.Core.Deterministic;
using SeedOfDivinity.Core.Divinity;
using SeedOfDivinity.Core.Map;
using SeedOfDivinity.Core.Platform;
using SeedOfDivinity.Core.Save;
using SeedOfDivinity.Core.Setup;

namespace SeedOfDivinity.Game.Scripts;

/// <summary>
/// 2.5D 아이소메트릭 사각형 타일 그리드 보드판을 화면에 그리고,
/// 마우스 클릭 및 상단 전략 UI를 통해 신성력·턴 진행을 테스트할 수 있는 메인 뷰 스크립트입니다.
/// Godot 에디터 우측 '인스펙터(Inspector)' 창에서 아래 [Export] 속성들을 마우스로 직접 조절해 보세요!
/// </summary>
public partial class IsometricBoardView : Node2D
{
    [ExportGroup("1. 아이소메트릭 사각형 타일맵 설정")]
    /// <summary>랜덤 생성할 월드맵의 가로 타일 칸수입니다.</summary>
    [Export(PropertyHint.Range, "6,64,1")]
    public int MapWidth { get; set; } = 14;

    /// <summary>랜덤 생성할 월드맵의 세로 타일 칸수입니다.</summary>
    [Export(PropertyHint.Range, "6,64,1")]
    public int MapHeight { get; set; } = 14;

    /// <summary>2.5D 아이소메트릭 마름모 타일 1칸의 가로 폭(픽셀)입니다.</summary>
    [Export(PropertyHint.Range, "32,192,4")]
    public float IsoTileWidth { get; set; } = 88.0f;

    /// <summary>2.5D 아이소메트릭 마름모 타일 1칸의 세로 높이(픽셀, 보통 가로 폭의 절반)입니다.</summary>
    [Export(PropertyHint.Range, "16,128,4")]
    public float IsoTileHeight { get; set; } = 44.0f;

    /// <summary>절차적 랜덤 월드맵 생성 시드 번호입니다. 숫자를 바꾸면 지형 배치가 바뀝니다.</summary>
    [Export]
    public ulong MapSeed { get; set; } = 20261125UL;

    [ExportGroup("2. 신성력 및 문명 초기값 설정")]
    /// <summary>게임 시작 시 1레벨 최대 보유 신성력입니다.</summary>
    [Export]
    public int InitialMaxDivinity { get; set; } = 1000;

    /// <summary>위기(항복/최후 저항) 이벤트가 발생하는 최대 신성력 대비 비율(%)입니다.</summary>
    [Export(PropertyHint.Range, "5,50,1")]
    public int CrisisThresholdPercent { get; set; } = 20;

    /// <summary>초기 신도(인구) 수입니다.</summary>
    [Export]
    public int FollowerCount { get; set; } = 600;

    private int _initialFollowerCount = 600;
    private string _godTrueName = "아레스";
    private string _selectedGodId = "god_war";
    private SpeciesType _selectedSpecies = SpeciesType.Human;
    private DifficultyLevel _difficulty = DifficultyLevel.Demigod;
    private int _rivalGodCount = 3;
    private int _rivalResourceMultiplierPermille = 1000;
    private TileGrid _grid = null!;
    private DivinityPool _divinity = null!;
    private IPlatformService _platformService = null!;
    private int _currentTurn = 1;
    private TileCoord _selectedTile = new(0, 0);
    private Vector2 _boardOrigin = new(800, 170);

    private Label _statusLabel = null!;
    private Label _logLabel = null!;
    private ColorRect _licenseModalBackdrop = null!;

    /// <summary>
    /// 노드가 씬 트리에 진입할 때 플랫폼 어댑터, 순수 C# 시뮬레이션 코어, 전략 UI를 초기화합니다.
    /// 이어하기를 통한 진입일 경우 기존 세이브 스냅샷을 복원하며, 새 게임일 경우 초기 저장 파일을 생성합니다.
    /// </summary>
    public override void _Ready()
    {
        _initialFollowerCount = FollowerCount > 0 ? FollowerCount : 600;
        _platformService = new SteamPlatformService();
        _platformService.Initialize();

        if (SaveGameManager.PendingLoadData != null)
        {
            RestoreFromSaveData(SaveGameManager.PendingLoadData);
            SaveGameManager.PendingLoadData = null;
        }
        else
        {
            InitializeSimulation();
            SaveCurrentSession();
        }

        BuildStrategyUi();
    }

    /// <summary>
    /// 저장된 세이브 스냅샷으로부터 월드맵 시드, 신성력 풀, 턴 상태를 복원합니다.
    /// </summary>
    private void RestoreFromSaveData(GameSaveData data)
    {
        MapSeed = data.MapSeed;
        MapWidth = data.MapWidth;
        MapHeight = data.MapHeight;
        FollowerCount = data.FollowerCount;
        _currentTurn = data.CurrentTurn;
        _godTrueName = string.IsNullOrWhiteSpace(data.GodTrueName) ? "아레스" : data.GodTrueName;
        _selectedGodId = string.IsNullOrWhiteSpace(data.SelectedGodId) ? "god_war" : data.SelectedGodId;
        _selectedSpecies = (SpeciesType)data.SelectedSpecies;
        _difficulty = (DifficultyLevel)data.Difficulty;
        _rivalGodCount = data.RivalGodCount > 0 ? data.RivalGodCount : 3;
        _rivalResourceMultiplierPermille = data.RivalResourceMultiplierPermille > 0 ? data.RivalResourceMultiplierPermille : 1000;

        var rng = new DeterministicRng(MapSeed);
        _grid = new TileGrid(MapWidth, MapHeight);
        _grid.GenerateProceduralTerrain(rng);

        _divinity = DivinityPool.Restore(
            data.DivinityLevel,
            data.MaxDivinity,
            data.CurrentDivinity,
            data.CrisisThresholdPercent,
            data.CumulativeSacrificeSaves,
            data.CumulativeDoubtScore);

        _selectedTile = new TileCoord(MapWidth / 2, MapHeight / 2);
        QueueRedraw();
    }

    /// <summary>
    /// 현재 보드판 및 시뮬레이션 상태를 SaveGameManager를 통해 user://savegame.json에 영구 저장합니다.
    /// </summary>
    public void SaveCurrentSession()
    {
        if (_divinity == null)
        {
            return;
        }

        var snapshot = new GameSaveData
        {
            MapSeed = MapSeed,
            MapWidth = MapWidth,
            MapHeight = MapHeight,
            CurrentTurn = _currentTurn,
            DivinityLevel = _divinity.DivinityLevel,
            CurrentDivinity = _divinity.CurrentDivinity,
            MaxDivinity = _divinity.MaxDivinity,
            CrisisThresholdPercent = _divinity.CrisisThresholdPercent,
            CumulativeSacrificeSaves = _divinity.CumulativeSacrificeSaves,
            CumulativeDoubtScore = _divinity.CumulativeDoubtScore,
            FollowerCount = FollowerCount,
            GodTrueName = _godTrueName,
            SelectedGodId = _selectedGodId,
            SelectedSpecies = (int)_selectedSpecies,
            Difficulty = (int)_difficulty,
            RivalGodCount = _rivalGodCount,
            RivalResourceMultiplierPermille = _rivalResourceMultiplierPermille
        };
        SaveGameManager.SaveGame(snapshot);
    }

    /// <summary>
    /// 씬 트리에서 노드가 제거될 때 플랫폼 서비스 리소스를 안전하게 정리합니다.
    /// </summary>
    public override void _ExitTree()
    {
        _platformService?.Shutdown();
    }

    /// <summary>
    /// 순수 C# 시뮬레이션 코어(SeedOfDivinity.Core)를 초기화하고 랜덤 월드맵을 생성합니다.
    /// 새 월드맵 생성 시 신도 수(<see cref="FollowerCount"/>)와 턴 상태도 초기값으로 리셋합니다.
    /// </summary>
    private void InitializeSimulation()
    {
        var rng = new DeterministicRng(MapSeed);
        _grid = new TileGrid(MapWidth, MapHeight);
        _grid.GenerateProceduralTerrain(rng);
        _divinity = new DivinityPool(InitialMaxDivinity, CrisisThresholdPercent);
        FollowerCount = _initialFollowerCount;
        _currentTurn = 1;
        _selectedTile = new TileCoord(MapWidth / 2, MapHeight / 2);
        QueueRedraw();
    }

    /// <summary>
    /// UI 컨트롤에서 소비되지 않은 마우스 클릭 입력을 받아 2.5D 아이소메트릭 타일 선택을 처리합니다.
    /// </summary>
    /// <param name="event">Godot 입력 이벤트</param>
    public override void _UnhandledInput(InputEvent @event)
    {
        if (_licenseModalBackdrop != null && _licenseModalBackdrop.Visible)
        {
            if (@event is InputEventKey keyEvent && keyEvent.Pressed && keyEvent.Keycode == Key.Escape)
            {
                _licenseModalBackdrop.Visible = false;
                UpdateUi("라이선스 / 크레딧 모달 창을 닫았습니다.");
                GetViewport().SetInputAsHandled();
            }
            return;
        }

        if (@event is InputEventKey escapeEvent && escapeEvent.Pressed && escapeEvent.Keycode == Key.Escape)
        {
            SaveCurrentSession();
            GetTree().ChangeSceneToFile("res://MainMenu.tscn");
            GetViewport().SetInputAsHandled();
            return;
        }

        if (@event is InputEventMouseButton mouseBtn && mouseBtn.Pressed && mouseBtn.ButtonIndex == MouseButton.Left)
        {
            TileCoord clicked = ScreenToIsoTile(mouseBtn.Position);
            if (_grid.IsInBounds(clicked))
            {
                _selectedTile = clicked;
                var tile = _grid.GetTile(clicked);
                UpdateUi($"타일 선택: ({clicked.X}, {clicked.Y}) - 지형: {GetKoreanTerrainName(tile.Terrain)}");
                QueueRedraw();
            }
        }
    }

    /// <summary>
    /// 2.5D 아이소메트릭 깊이 순서(뒤에서 앞으로: X + Y 오름차순)대로 사각형 타일 그리드를 화면에 렌더링합니다.
    /// </summary>
    public override void _Draw()
    {
        if (_grid == null)
        {
            return;
        }

        for (int y = 0; y < _grid.Height; y++)
        {
            for (int x = 0; x < _grid.Width; x++)
            {
                var coord = new TileCoord(x, y);
                var tile = _grid.GetTile(coord);
                DrawIsoTile(coord, tile.Terrain, coord == _selectedTile);
            }
        }
    }

    /// <summary>
    /// 격자 좌표(X, Y)를 2.5D 아이소메트릭 마름모 폴리곤으로 변환하여 화면에 렌더링합니다.
    /// </summary>
    private void DrawIsoTile(TileCoord coord, TerrainType terrain, bool isSelected)
    {
        Vector2 center = IsoTileToScreen(coord);
        float halfW = IsoTileWidth * 0.5f;
        float halfH = IsoTileHeight * 0.5f;

        Vector2 top = center + new Vector2(0, -halfH);
        Vector2 right = center + new Vector2(halfW, 0);
        Vector2 bottom = center + new Vector2(0, halfH);
        Vector2 left = center + new Vector2(-halfW, 0);

        Vector2[] diamond = [top, right, bottom, left];
        Color fillColor = GetTerrainColor(terrain);
        if (isSelected)
        {
            fillColor = fillColor.Lightened(0.28f);
        }

        DrawColoredPolygon(diamond, fillColor);

        // 2.5D 보드판 입체 두께(측면 블록) 표현
        float thickness = 8.0f;
        Vector2 bLeft = left + new Vector2(0, thickness);
        Vector2 bBottom = bottom + new Vector2(0, thickness);
        Vector2 bRight = right + new Vector2(0, thickness);
        DrawColoredPolygon([left, bottom, bBottom, bLeft], fillColor.Darkened(0.32f));
        DrawColoredPolygon([bottom, right, bRight, bBottom], fillColor.Darkened(0.45f));

        // 사각형 타일 격자 테두리
        Color borderColor = isSelected ? new Color(1.0f, 0.92f, 0.35f) : new Color(0.12f, 0.15f, 0.22f, 0.85f);
        float borderWidth = isSelected ? 2.8f : 1.2f;
        DrawPolyline([top, right, bottom, left, top], borderColor, borderWidth);
    }

    /// <summary>
    /// 타일 그리드 좌표(X, Y)를 화면 픽셀 좌표로 변환합니다.
    /// </summary>
    private Vector2 IsoTileToScreen(TileCoord coord)
    {
        float screenX = (coord.X - coord.Y) * (IsoTileWidth * 0.5f);
        float screenY = (coord.X + coord.Y) * (IsoTileHeight * 0.5f);
        return _boardOrigin + new Vector2(screenX, screenY);
    }

    /// <summary>
    /// 화면 마우스 픽셀 좌표를 2.5D 아이소메트릭 사각형 타일 격자 좌표(X, Y)로 역변환합니다.
    /// </summary>
    private TileCoord ScreenToIsoTile(Vector2 screenPos)
    {
        Vector2 local = screenPos - _boardOrigin;
        float halfW = IsoTileWidth * 0.5f;
        float halfH = IsoTileHeight * 0.5f;

        int gridX = Mathf.RoundToInt((local.X / halfW + local.Y / halfH) * 0.5f);
        int gridY = Mathf.RoundToInt((local.Y / halfH - local.X / halfW) * 0.5f);
        return new TileCoord(gridX, gridY);
    }

    /// <summary>
    /// 지형 종류에 대응하는 대표 색상을 반환합니다.
    /// </summary>
    private static Color GetTerrainColor(TerrainType terrain) => terrain switch
    {
        TerrainType.DeepWater => new Color(0.16f, 0.36f, 0.64f),
        TerrainType.Plains => new Color(0.44f, 0.68f, 0.34f),
        TerrainType.Forest => new Color(0.22f, 0.48f, 0.26f),
        TerrainType.Hills => new Color(0.56f, 0.49f, 0.40f),
        TerrainType.SacredGround => new Color(0.78f, 0.66f, 0.28f),
        _ => Colors.Gray
    };

    /// <summary>
    /// 지형 종류의 한국어 표시 이름을 반환합니다.
    /// </summary>
    private static string GetKoreanTerrainName(TerrainType terrain) => terrain switch
    {
        TerrainType.DeepWater => "깊은 바다",
        TerrainType.Plains => "평원",
        TerrainType.Forest => "고대 숲",
        TerrainType.Hills => "언덕/광산",
        TerrainType.SacredGround => "성지(신앙 보너스)",
        _ => "알 수 없음"
    };

    /// <summary>
    /// 상단 신성력 상태바, 하단 권능/턴 진행 액션 바, 그리고 오픈소스 라이선스/크레딧 모달 팝업 창을 구성합니다.
    /// </summary>
    private void BuildStrategyUi()
    {
        var canvas = new CanvasLayer();
        AddChild(canvas);

        var topPanel = new PanelContainer
        {
            Position = new Vector2(20, 16),
            CustomMinimumSize = new Vector2(1560, 96)
        };
        canvas.AddChild(topPanel);

        var vbox = new VBoxContainer();
        topPanel.AddChild(vbox);

        _statusLabel = new Label
        {
            Text = "",
            HorizontalAlignment = HorizontalAlignment.Left
        };
        _statusLabel.AddThemeFontSizeOverride("font_size", 19);
        vbox.AddChild(_statusLabel);

        _logLabel = new Label
        {
            Text = "마우스로 2.5D 사각형 타일을 클릭하거나, 아래 버튼으로 권능(자기희생 구원)과 턴 진행을 테스트해 보세요.",
            Modulate = new Color(0.85f, 0.92f, 1.0f)
        };
        _logLabel.AddThemeFontSizeOverride("font_size", 16);
        vbox.AddChild(_logLabel);

        var btnBar = new HBoxContainer
        {
            Position = new Vector2(20, 825)
        };
        btnBar.AddThemeConstantOverride("separation", 10);
        canvas.AddChild(btnBar);

        AddActionButton(btnBar, "✨ 기적 행사: 역병 치유 (-250)", () =>
        {
            if (_divinity.TrySpendForMiracle(250, isSavingFollowers: true))
            {
                FollowerCount += 80;
                _platformService.UnlockAchievement("ACH_FIRST_MIRACLE");
                SaveCurrentSession();
                UpdateUi("신성력을 250 깎아 변방 도시의 역병을 치유했습니다! (백엔드 헌신 누적 +1, 신도 +80)");
            }
            else
            {
                UpdateUi("신성력이 부족하여 기적을 행사할 수 없습니다!");
            }
        });

        AddActionButton(btnBar, "👁️ 위기 소극적 방관 (의심 +1)", () =>
        {
            _divinity.RecordPassiveAvoidance(1);
            FollowerCount = Mathf.Max(0, FollowerCount - 60);
            SaveCurrentSession();
            UpdateUi("위기를 방관하여 본체 신성력을 아꼈으나, 신도 60명을 잃고 신에 대한 의심이 증가했습니다.");
        });

        AddActionButton(btnBar, "⬆️ 신성 레벨업 (+500)", () =>
        {
            _divinity.LevelUp(500);
            SaveCurrentSession();
            UpdateUi($"신성 레벨이 {_divinity.DivinityLevel}(으)로 상승하여 최대 신성력이 {_divinity.MaxDivinity}이 되었습니다!");
        });

        AddActionButton(btnBar, "🎲 새 랜덤 월드맵 생성", () =>
        {
            MapSeed += 7;
            InitializeSimulation();
            SaveCurrentSession();
            UpdateUi($"새로운 시드({MapSeed})로 월드맵을 재생성하고 신도 수({FollowerCount}명)를 초기값으로 리셋했습니다.");
        });

        AddActionButton(btnBar, "⏭️ [턴 진행 (다음 턴)]", () =>
        {
            _currentTurn++;
            _platformService.RunCallbacks();
            int delta = _divinity.ProcessTurnGeneration(FollowerCount, baseFaithRatePer100: 15);
            SaveCurrentSession();
            string deltaText = delta >= 0 ? $"+{delta} 회복" : $"{delta} 자연 감소(의심 패널티!)";
            UpdateUi($"{_currentTurn}턴 시작: 신성력 {deltaText}");
        });

        AddActionButton(btnBar, "💾 저장 후 메인 메뉴로", () =>
        {
            SaveCurrentSession();
            GetTree().ChangeSceneToFile("res://MainMenu.tscn");
        });

        AddActionButton(btnBar, "📜 라이선스 / 크레딧", () =>
        {
            _licenseModalBackdrop.Visible = true;
            UpdateUi("오픈소스 라이선스 및 크레딧 고지 모달 창을 열었습니다.");
        });

        BuildLicenseModal(canvas);
        UpdateUi($"Theomakhía (테오마키아) 2.5D 프로토타입 준비 완료 (플랫폼: {_platformService.PlatformName}).");
    }

    /// <summary>
    /// <c>res://THIRD_PARTY_NOTICES.txt</c> 전문과 <see cref="Engine.GetLicenseText"/>를 스크롤하여 열람할 수 있는
    /// 인게임 모달 팝업 창을 생성합니다.
    /// </summary>
    private void BuildLicenseModal(CanvasLayer canvas)
    {
        _licenseModalBackdrop = new ColorRect
        {
            Color = new Color(0.0f, 0.0f, 0.0f, 0.72f),
            Visible = false,
            MouseFilter = Control.MouseFilterEnum.Stop
        };
        _licenseModalBackdrop.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        canvas.AddChild(_licenseModalBackdrop);

        var modalPanel = new PanelContainer
        {
            Position = new Vector2(160, 80),
            Size = new Vector2(1280, 740),
            CustomMinimumSize = new Vector2(1280, 740)
        };
        _licenseModalBackdrop.AddChild(modalPanel);

        var modalVBox = new VBoxContainer
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill
        };
        modalVBox.AddThemeConstantOverride("separation", 10);
        modalPanel.AddChild(modalVBox);

        var headerBar = new HBoxContainer();
        modalVBox.AddChild(headerBar);

        var titleLabel = new Label
        {
            Text = "📜 Seed of Divinity - 오픈소스 라이선스 및 서드파티 저작권 고지 (Third-Party Notices)",
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill
        };
        titleLabel.AddThemeFontSizeOverride("font_size", 20);
        headerBar.AddChild(titleLabel);

        var closeBtn = new Button
        {
            Text = "✖ 닫기 (Close)",
            CustomMinimumSize = new Vector2(150, 40)
        };
        closeBtn.Pressed += () =>
        {
            _licenseModalBackdrop.Visible = false;
            UpdateUi("라이선스 / 크레딧 모달 창을 닫았습니다.");
        };
        headerBar.AddChild(closeBtn);

        var licenseTextEdit = new TextEdit
        {
            Editable = false,
            Text = LoadFullLicenseText(),
            WrapMode = TextEdit.LineWrappingMode.Boundary,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            CustomMinimumSize = new Vector2(1240, 660)
        };
        licenseTextEdit.AddThemeFontSizeOverride("font_size", 15);
        modalVBox.AddChild(licenseTextEdit);
    }

    /// <summary>
    /// 패키징된 <c>res://THIRD_PARTY_NOTICES.txt</c> 전문과 Godot 엔진 내장 라이선스(<see cref="Engine.GetLicenseText"/>)를 결합하여 반환합니다.
    /// </summary>
    private static string LoadFullLicenseText()
    {
        var sb = new StringBuilder();

        if (FileAccess.FileExists("res://THIRD_PARTY_NOTICES.txt"))
        {
            using var file = FileAccess.Open("res://THIRD_PARTY_NOTICES.txt", FileAccess.ModeFlags.Read);
            if (file != null)
            {
                sb.AppendLine(file.GetAsText());
            }
        }
        else
        {
            string exeDirNotice = OS.GetExecutablePath().GetBaseDir().PathJoin("THIRD_PARTY_NOTICES.txt");
            if (FileAccess.FileExists(exeDirNotice))
            {
                using var file = FileAccess.Open(exeDirNotice, FileAccess.ModeFlags.Read);
                if (file != null)
                {
                    sb.AppendLine(file.GetAsText());
                }
            }
        }

        sb.AppendLine();
        sb.AppendLine("================================================================================");
        sb.AppendLine("GODOT ENGINE BUILT-IN LICENSE TEXT (Engine.GetLicenseText())");
        sb.AppendLine("================================================================================");
        sb.AppendLine(Engine.GetLicenseText());

        return sb.ToString();
    }

    /// <summary>
    /// 하단 전략 액션 바에 클릭 가능한 명령 버튼을 추가합니다.
    /// </summary>
    private static void AddActionButton(Container parent, string text, System.Action onClick)
    {
        var btn = new Button
        {
            Text = text,
            CustomMinimumSize = new Vector2(245, 48)
        };
        btn.Pressed += onClick;
        parent.AddChild(btn);
    }

    /// <summary>
    /// 상단 상태 표시줄과 하단 로그 메시지를 최신 시뮬레이션 상태로 갱신합니다.
    /// </summary>
    private void UpdateUi(string message)
    {
        if (_statusLabel == null)
        {
            return;
        }

        string crisisTag = _divinity.IsInCrisis
            ? $" ⚠️ [위기! {_divinity.CrisisThresholdPercent}% 이하]"
            : " [안정]";

        var godEntry = NewGameSetupCatalog.CreateDefaultGodCatalog()
            .FirstOrDefault(g => string.Equals(g.Id, _selectedGodId, System.StringComparison.OrdinalIgnoreCase));
        var speciesEntry = NewGameSetupCatalog.CreateDefaultSpeciesCatalog()
            .FirstOrDefault(s => s.Species == _selectedSpecies);
        var diffPreset = NewGameSetupCatalog.GetDifficultyPreset(_difficulty);

        string godName = godEntry?.NameKo ?? _selectedGodId;
        string speciesName = speciesEntry?.NameKo ?? _selectedSpecies.ToString();

        _statusLabel.Text =
            $"진명: {_godTrueName} ({godName} / {speciesName}) | 턴: {_currentTurn} | 신성 Lv.{_divinity.DivinityLevel} | 신성력: {_divinity.CurrentDivinity}/{_divinity.MaxDivinity}{crisisTag} | 신도: {FollowerCount}명 | 난이도: {diffPreset.NameKo} (경쟁 신 {_rivalGodCount}명, 자원 {_rivalResourceMultiplierPermille / 10}%)";
        _logLabel.Text = $"▶ {message}";
    }
}
