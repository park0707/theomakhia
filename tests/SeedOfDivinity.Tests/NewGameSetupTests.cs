using System.Linq;
using SeedOfDivinity.Core.Civilization;
using SeedOfDivinity.Core.Deterministic;
using SeedOfDivinity.Core.Setup;
using Xunit;

namespace SeedOfDivinity.Tests;

/// <summary>
/// '세계 창조(New Game Setup)' 카탈로그의 해금/미해금 필터링, 가나다(A-Z) 정렬,
/// 희귀 미해금('???') 가시성, 해금 전용 랜덤 추첨 및 난이도별 초기 자원 산출을 검증하는 단위 테스트입니다.
/// </summary>
public class NewGameSetupTests
{
    [Fact]
    public void FilterAndSort_FiltersByUnlockState_AndSortsAlphabeticallyInKoreanAndEnglish()
    {
        var gods = NewGameSetupCatalog.CreateDefaultGodCatalog();
        var species = NewGameSetupCatalog.CreateDefaultSpeciesCatalog();

        // 1. 해금 필터 검증 (초기 6종 중 해금 3종, 미해금 3종)
        var unlockedGods = NewGameSetupCatalog.FilterAndSortGods(gods, UnlockFilterMode.UnlockedOnly, CatalogSortMode.DefaultOrder, "ko");
        var lockedGods = NewGameSetupCatalog.FilterAndSortGods(gods, UnlockFilterMode.LockedOnly, CatalogSortMode.DefaultOrder, "ko");
        Assert.Equal(3, unlockedGods.Count);
        Assert.All(unlockedGods, g => Assert.True(g.IsUnlocked));
        Assert.Equal(3, lockedGods.Count);
        Assert.All(lockedGods, g => Assert.False(g.IsUnlocked));

        // 2. 한국어 가나다순 정렬 검증 (해금된 종족: 드워프 -> 엘프 -> 인간)
        var unlockedSpeciesKo = NewGameSetupCatalog.FilterAndSortSpecies(species, UnlockFilterMode.UnlockedOnly, CatalogSortMode.Alphabetical, "ko");
        Assert.Equal([SpeciesType.Dwarf, SpeciesType.Elf, SpeciesType.Human], unlockedSpeciesKo.Select(s => s.Species).ToArray());

        // 3. 영어 A-Z순 정렬 검증 (해금된 종족: Dwarf -> Elf -> Human)
        var unlockedSpeciesEn = NewGameSetupCatalog.FilterAndSortSpecies(species, UnlockFilterMode.UnlockedOnly, CatalogSortMode.Alphabetical, "en");
        Assert.Equal([SpeciesType.Dwarf, SpeciesType.Elf, SpeciesType.Human], unlockedSpeciesEn.Select(s => s.Species).ToArray());

        // 4. 전체 가나다순 정렬 시 희귀 미해금('???') 항목은 항상 맨 뒤에 배치되는지 검증
        var allGodsAlpha = NewGameSetupCatalog.FilterAndSortGods(gods, UnlockFilterMode.All, CatalogSortMode.Alphabetical, "ko");
        Assert.Equal("god_abyss", allGodsAlpha.Last().Id);
        Assert.Equal("???", allGodsAlpha.Last().GetDisplayName("ko"));
    }

    [Fact]
    public void LockedEntries_DistinguishConditionVisibleFromHiddenRareMystery()
    {
        var gods = NewGameSetupCatalog.CreateDefaultGodCatalog();

        var forgeGod = gods.First(g => g.Id == "god_forge");
        var abyssGod = gods.First(g => g.Id == "god_abyss");

        // 일반 미해금: 이름과 구체적 해금 조건이 노출됨
        Assert.Equal("대장간과 공학의 신", forgeGod.GetDisplayName("ko"));
        Assert.Contains("신성 레벨 3", forgeGod.GetUnlockConditionText("ko"));

        // 희귀 미해금: 이름이 '???'로 가려지고 해금 조건이 비공개 처리됨
        Assert.Equal("???", abyssGod.GetDisplayName("ko"));
        Assert.Equal("???", abyssGod.GetDisplayName("en"));
        Assert.Contains("???", abyssGod.GetUnlockConditionText("ko"));
    }

    [Fact]
    public void RandomRolls_AlwaysSelectOnlyUnlockedGodsAndSpecies()
    {
        var gods = NewGameSetupCatalog.CreateDefaultGodCatalog();
        var species = NewGameSetupCatalog.CreateDefaultSpeciesCatalog();
        var rng = new DeterministicRng(20261129UL);
        var config = new NewGameConfig();

        for (int i = 0; i < 60; i++)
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
            SelectedGodId = "god_storm",
            SelectedSpecies = SpeciesType.Dwarf,
            Difficulty = DifficultyLevel.Theomakhia, // 어려움: 초기 신성력 850/1000, 신도 500, 경쟁 신 자원 125%
            WorldSize = WorldSizePreset.Large,       // 대형: 24x24
            RivalGodCount = 4,
            MapSeed = 77777777UL
        };

        var save = config.ToInitialSaveData();

        Assert.True(save.IsValid());
        Assert.Equal("크로노스", save.GodTrueName);
        Assert.Equal("god_storm", save.SelectedGodId);
        Assert.Equal((int)SpeciesType.Dwarf, save.SelectedSpecies);
        Assert.Equal(24, save.MapWidth);
        Assert.Equal(24, save.MapHeight);
        Assert.Equal(850, save.CurrentDivinity);
        Assert.Equal(1000, save.MaxDivinity);
        Assert.Equal(500, save.FollowerCount);
        Assert.Equal(4, save.RivalGodCount);
        Assert.Equal(1250, save.RivalResourceMultiplierPermille);
    }
}
