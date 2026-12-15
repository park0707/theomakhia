using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using SeedOfDivinity.Core.Civilization;
using SeedOfDivinity.Core.Deterministic;
using SeedOfDivinity.Core.Setup;
using Xunit;

namespace SeedOfDivinity.Tests;

/// <summary>
/// '세계 창조(New Game Setup)' 카탈로그(33종 단일 신격 · 22종 수호 종족)의 해금/미해금 필터링, 가나다(A-Z) 정렬,
/// 희귀 미해금('???') 가시성, 해금 전용 랜덤 추첨, 난이도별 초기 자원 산출 및
/// 한글 연속 입력 IME 음절 확정 보정기(KoreanImeHelper)를 검증하는 단위 테스트입니다.
/// </summary>
public class NewGameSetupTests
{
    [Fact]
    public void KoreanImeHelper_ContinuousTyping_CommitsEverySyllableWithoutSpace()
    {
        // 1. "가나다라마바사" 스페이스 없이 연속 타이핑 시뮬레이션:
        // "" -> "ㄱ" -> "가" -> "간" -> "나"(확정:"가") -> "낟" -> "다"(확정:"나") -> "달" -> "라"(확정:"다")
        // -> "람" -> "마"(확정:"라") -> "맙" -> "바"(확정:"마") -> "밧" -> "사"(확정:"바") -> ""(확정:"사")
        string[] ganadaSequence =
        [
            "ㄱ", "가", "간",
            "나", "낟",
            "다", "달",
            "라", "람",
            "마", "맙",
            "바", "밧",
            "사", ""
        ];
        Assert.Equal("가나다라마바사", SimulateImeSequence(ganadaSequence));

        // 2. "신들의전쟁" (자음 경계 확정 + 연음 분할 혼합) 연속 타이핑 시뮬레이션:
        // "ㅅ" -> "시" -> "신" -> "ㄷ"(확정:"신") -> "드" -> "들" -> "ㅇ"(확정:"들") -> "으" -> "의" -> "읮"
        // -> "저"(확정:"의") -> "전" -> "젅" -> "재"(확정:"전") -> "쟁" -> ""(확정:"쟁")
        string[] theomakhiaKoSequence =
        [
            "ㅅ", "시", "신",
            "ㄷ", "드", "들",
            "ㅇ", "으", "의", "읮",
            "저", "전", "젅",
            "재", "쟁", ""
        ];
        Assert.Equal("신들의전쟁", SimulateImeSequence(theomakhiaKoSequence));

        // 3. 겹받침 연음 분할 검증 ("닭고기", "값어치"):
        // "ㄷ" -> "다" -> "달" -> "닭" -> "고"(확정:"달") -> "곡" -> "기"(확정:"고") -> ""(확정:"기") => "달고기" (연음 입력 시)
        // "ㄷ" -> "다" -> "달" -> "닭" -> "ㄱ"(확정:"닭") -> "고" -> "곡" -> "기"(확정:"고") -> ""(확정:"기") => "닭고기"
        string[] dalkgogiSequence = ["ㄷ", "다", "달", "닭", "ㄱ", "고", "곡", "기", ""];
        Assert.Equal("닭고기", SimulateImeSequence(dalkgogiSequence));

        // "ㄱ" -> "가" -> "갑" -> "값" -> "ㅇ"(확정:"값") -> "어" -> "엋" -> "치"(확정:"어") -> ""(확정:"치") => "값어치"
        string[] gapseochiSequence = ["ㄱ", "가", "갑", "값", "ㅇ", "어", "엋", "치", ""];
        Assert.Equal("값어치", SimulateImeSequence(gapseochiSequence));

        // 겹받침에서 바로 모음을 쳐서 뒷받침이 연음 분리되는 경우 ("닭" -> "아" => "달" 확정, "값" -> "어" => "갑" 확정)
        Assert.Equal("달", KoreanImeHelper.DetectCommittedSyllable("닭", "가", isBackspace: false));
        Assert.Equal("갑", KoreanImeHelper.DetectCommittedSyllable("값", "서", isBackspace: false));

        // 4. Backspace 역방향 분해("닭" -> "달" -> "다" -> "ㄷ" -> "") 시 오작동(오커밋)이 전혀 발생하지 않는지 검증
        Assert.Null(KoreanImeHelper.DetectCommittedSyllable("닭", "달", isBackspace: false));
        Assert.Null(KoreanImeHelper.DetectCommittedSyllable("달", "다", isBackspace: false));
        Assert.Null(KoreanImeHelper.DetectCommittedSyllable("다", "ㄷ", isBackspace: false));
        Assert.Null(KoreanImeHelper.DetectCommittedSyllable("ㄷ", "", isBackspace: false));
        Assert.Null(KoreanImeHelper.DetectCommittedSyllable("각", "가", isBackspace: true));

        // 5. 최대 8글자 클램핑 검증
        Assert.Equal("가나다라마바사아", KoreanImeHelper.ClampTrueName("가나다라마바사", "아자차", NewGameConfig.MaxTrueNameLength));
    }

    [Fact]
    public void Catalog_Contains33SingleConceptGods_And22PlayableSpecies()
    {
        var gods = NewGameSetupCatalog.CreateDefaultGodCatalog();
        var species = NewGameSetupCatalog.CreateDefaultSpeciesCatalog();

        // 1. 카탈로그 총 개수 검증 (단일 목적어 신격 33종, 플레이어블 수호 종족 22종)
        Assert.Equal(33, gods.Count);
        Assert.Equal(22, species.Count);

        // 모든 신격이 복합 수식어("과/와", "&") 없는 단일 목적어 개념인지 검증
        Assert.All(gods, g =>
        {
            Assert.DoesNotContain("&", g.NameEn);
            Assert.DoesNotContain("과 ", g.NameKo);
            Assert.DoesNotContain("와 ", g.NameKo);
        });

        // 2. 해금 필터 검증 (신격: 해금 13종 + 미해금 20종 = 33종 / 종족: 해금 9종 + 미해금 13종 = 22종)
        var unlockedGods = NewGameSetupCatalog.FilterAndSortGods(gods, UnlockFilterMode.UnlockedOnly, CatalogSortMode.DefaultOrder, "ko");
        var lockedGods = NewGameSetupCatalog.FilterAndSortGods(gods, UnlockFilterMode.LockedOnly, CatalogSortMode.DefaultOrder, "ko");
        Assert.Equal(13, unlockedGods.Count);
        Assert.All(unlockedGods, g => Assert.True(g.IsUnlocked));
        Assert.Equal(20, lockedGods.Count);
        Assert.All(lockedGods, g => Assert.False(g.IsUnlocked));

        var unlockedSpecies = NewGameSetupCatalog.FilterAndSortSpecies(species, UnlockFilterMode.UnlockedOnly, CatalogSortMode.DefaultOrder, "ko");
        var lockedSpecies = NewGameSetupCatalog.FilterAndSortSpecies(species, UnlockFilterMode.LockedOnly, CatalogSortMode.DefaultOrder, "ko");
        Assert.Equal(9, unlockedSpecies.Count);
        Assert.All(unlockedSpecies, s => Assert.True(s.IsUnlocked));
        Assert.Equal(13, lockedSpecies.Count);
        Assert.All(lockedSpecies, s => Assert.False(s.IsUnlocked));

        // 3. 한국어 가나다순 및 영어 A-Z순 정렬 검증
        var unlockedSpeciesKo = NewGameSetupCatalog.FilterAndSortSpecies(species, UnlockFilterMode.UnlockedOnly, CatalogSortMode.Alphabetical, "ko");
        Assert.Equal(SpeciesType.Goblin, unlockedSpeciesKo.First().Species); // "고블린"
        Assert.Equal(SpeciesType.Harpy, unlockedSpeciesKo.Last().Species);   // "하피"

        var unlockedSpeciesEn = NewGameSetupCatalog.FilterAndSortSpecies(species, UnlockFilterMode.UnlockedOnly, CatalogSortMode.Alphabetical, "en");
        Assert.Equal(SpeciesType.Centaur, unlockedSpeciesEn.First().Species); // "Centaurs"
        Assert.Equal(SpeciesType.Orc, unlockedSpeciesEn.Last().Species);      // "Orcs"

        // 4. 전체 가나다순 정렬 시 희귀 미해금('???') 항목들은 항상 맨 뒤에 배치되는지 검증
        var allGodsAlpha = NewGameSetupCatalog.FilterAndSortGods(gods, UnlockFilterMode.All, CatalogSortMode.Alphabetical, "ko");
        var tailHiddenGods = allGodsAlpha.TakeLast(5).ToList();
        Assert.All(tailHiddenGods, g =>
        {
            Assert.Equal(UnlockVisibility.HiddenMystery, g.Visibility);
            Assert.Equal("???", g.GetDisplayName("ko"));
        });
    }

    [Fact]
    public void LockedEntries_DistinguishConditionVisibleFromHiddenRareMystery()
    {
        var gods = NewGameSetupCatalog.CreateDefaultGodCatalog();
        var species = NewGameSetupCatalog.CreateDefaultSpeciesCatalog();

        var lawGod = gods.First(g => g.Id == "god_law");
        var timeGod = gods.First(g => g.Id == "god_time");
        var golemSpecies = species.First(s => s.Species == SpeciesType.Golem);
        var nephilimSpecies = species.First(s => s.Species == SpeciesType.Nephilim);

        // 일반 미해금: 이름과 구체적 해금 조건이 노출됨
        Assert.Equal("법의 신", lawGod.GetDisplayName("ko"));
        Assert.Contains("신성 레벨 3", lawGod.GetUnlockConditionText("ko"));
        Assert.Equal("골렘", golemSpecies.GetDisplayName("ko"));
        Assert.Contains("신성 레벨 4", golemSpecies.GetUnlockConditionText("ko"));

        // 희귀 미해금: 이름이 '???'로 가려지고 해금 조건이 비공개 처리됨
        Assert.Equal("???", timeGod.GetDisplayName("ko"));
        Assert.Equal("???", timeGod.GetDisplayName("en"));
        Assert.Contains("???", timeGod.GetUnlockConditionText("ko"));
        Assert.Equal("???", nephilimSpecies.GetDisplayName("ko"));
        Assert.Equal("???", nephilimSpecies.GetDisplayName("en"));
    }

    [Fact]
    public void RandomRolls_AlwaysSelectOnlyUnlockedGodsAndSpecies()
    {
        var gods = NewGameSetupCatalog.CreateDefaultGodCatalog();
        var species = NewGameSetupCatalog.CreateDefaultSpeciesCatalog();
        var rng = new DeterministicRng(20261129UL);
        var config = new NewGameConfig();

        for (int i = 0; i < 100; i++)
        {
            NewGameSetupCatalog.RollAllRandom(config, gods, species, "ko", rng);

            var chosenGod = gods.First(g => g.Id == config.SelectedGodId);
            var chosenSpecies = species.First(s => s.Species == config.SelectedSpecies);

            Assert.True(chosenGod.IsUnlocked);
            Assert.True(chosenSpecies.IsUnlocked);
            Assert.False(string.IsNullOrWhiteSpace(config.GodTrueName));
            Assert.InRange(config.RivalGodCount, 1, 5);
        }
    }

    [Fact]
    public void ToInitialSaveData_AppliesDifficultyResourcesAndWorldSize()
    {
        var config = new NewGameConfig
        {
            GodTrueName = "크로노스",
            SelectedGodId = "god_thunder",
            SelectedSpecies = SpeciesType.Dwarf,
            Difficulty = DifficultyLevel.Theomakhia, // 어려움: 초기 신성력 850/1000, 신도 500, 경쟁 신 자원 125%
            WorldSize = WorldSizePreset.Large,       // 대형: 300x300
            RivalGodCount = 4,
            MapSeed = 77777777UL
        };

        var save = config.ToInitialSaveData();

        Assert.True(save.IsValid());
        Assert.Equal("크로노스", save.GodTrueName);
        Assert.Equal("god_thunder", save.SelectedGodId);
        Assert.Equal((int)SpeciesType.Dwarf, save.SelectedSpecies);
        Assert.Equal(300, save.MapWidth);
        Assert.Equal(300, save.MapHeight);
        Assert.Equal(850, save.CurrentDivinity);
        Assert.Equal(1000, save.MaxDivinity);
        Assert.Equal(500, save.FollowerCount);
        Assert.Equal(4, save.RivalGodCount);
        Assert.Equal(1250, save.RivalResourceMultiplierPermille);

        // 진명 최대 8글자 제한 검증
        config.GodTrueName = "아주긴열글자이상진명테스트";
        var clampedSave = config.ToInitialSaveData();
        Assert.Equal(NewGameConfig.MaxTrueNameLength, clampedSave.GodTrueName.Length);
        Assert.Equal("아주긴열글자이상", clampedSave.GodTrueName);
    }

    [Fact]
    public void NewGameSetupSceneAndLocalization_EnforceDedicatedScene_NoDivider_AndLanguageExclusiveStartButton()
    {
        string repoRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".."));
        string gameDir = Path.Combine(repoRoot, "src", "SeedOfDivinity.Game");

        // 1. divine_divider.png 에셋 영구 제거 검증
        string bannedDividerPath = Path.Combine(gameDir, "Assets", "Images", "Ui", "divine_divider.png");
        Assert.False(File.Exists(bannedDividerPath));

        // 2. 독립 씬(NewGameSetup.tscn, CatalogCard.tscn) 및 3개 탭 서브 씬 분리·조립 검증
        string setupScenePath = Path.Combine(gameDir, "NewGameSetup.tscn");
        string cardScenePath = Path.Combine(gameDir, "CatalogCard.tscn");
        string tabDivinityPath = Path.Combine(gameDir, "SetupTabDivinity.tscn");
        string tabSpeciesPath = Path.Combine(gameDir, "SetupTabSpecies.tscn");
        string tabWorldPath = Path.Combine(gameDir, "SetupTabWorldRules.tscn");

        Assert.True(File.Exists(setupScenePath));
        Assert.True(File.Exists(cardScenePath));
        Assert.True(File.Exists(tabDivinityPath));
        Assert.True(File.Exists(tabSpeciesPath));
        Assert.True(File.Exists(tabWorldPath));

        string setupSceneText = File.ReadAllText(setupScenePath);
        Assert.DoesNotContain("divine_divider.png", setupSceneText);
        Assert.Contains("[node name=\"MainFrame\" type=\"PanelContainer\" parent=\".\"", setupSceneText);
        Assert.Contains("SetupTabDivinity.tscn", setupSceneText);
        Assert.Contains("SetupTabSpecies.tscn", setupSceneText);
        Assert.Contains("SetupTabWorldRules.tscn", setupSceneText);

        // 3. '창세 시작' 버튼 한국어일 땐 한글만, 영어일 땐 영어만 표기 검증
        string i18nPath = Path.Combine(gameDir, "Assets", "Localization", "main_menu_i18n.json");
        var i18n = JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, string>>>(File.ReadAllText(i18nPath));
        Assert.NotNull(i18n);

        string koStart = i18n!["ko"]["setup.btn_start_game"];
        string enStart = i18n["en"]["setup.btn_start_game"];

        Assert.Contains("창세 시작", koStart);
        Assert.DoesNotContain("START", koStart, StringComparison.OrdinalIgnoreCase);

        Assert.Contains("START", enStart, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("창세", enStart);
    }

    private static string SimulateImeSequence(IEnumerable<string> imeStates)
    {
        var committed = new StringBuilder();
        string prev = string.Empty;

        foreach (string current in imeStates)
        {
            string? detected = KoreanImeHelper.DetectCommittedSyllable(prev, current, isBackspace: false);
            if (!string.IsNullOrEmpty(detected))
            {
                committed.Append(detected);
            }

            prev = current;
        }

        return committed.ToString();
    }
}
