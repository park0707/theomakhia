using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using SeedOfDivinity.Core.Civilization;
using SeedOfDivinity.Core.Deterministic;
using SeedOfDivinity.Core.Save;

namespace SeedOfDivinity.Core.Setup;

/// <summary>
/// 해금되지 않은 신격·종족의 해금 조건 노출 방식입니다.
/// </summary>
public enum UnlockVisibility
{
    /// <summary>대부분의 미해금 항목: 구체적인 해금 조건을 명확히 표시합니다.</summary>
    ConditionVisible = 0,

    /// <summary>희귀(히든) 미해금 항목: 이름을 '???'로 표시하고 해금 조건을 비공개로 숨깁니다.</summary>
    HiddenMystery = 1
}

/// <summary>
/// 신격 및 종족 목록의 상단 해금 여부 필터 모드입니다.
/// </summary>
public enum UnlockFilterMode
{
    /// <summary>전체 보기 (해금 + 미해금)</summary>
    All = 0,

    /// <summary>해금된 것만 보기</summary>
    UnlockedOnly = 1,

    /// <summary>해금되지 않은 것만 보기</summary>
    LockedOnly = 2
}

/// <summary>
/// 신격 및 종족 목록의 상단 정렬 모드입니다.
/// </summary>
public enum CatalogSortMode
{
    /// <summary>카탈로그 고유 기본 순서</summary>
    DefaultOrder = 0,

    /// <summary>현재 표시 언어 기준 가나다순(한국어) 또는 A-Z순(영어)</summary>
    Alphabetical = 1
}

/// <summary>
/// 게임 난이도 단계입니다. 난이도에 따라 초기 자원 및 경쟁 세력의 자원 배율이 달라집니다.
/// </summary>
public enum DifficultyLevel
{
    /// <summary>필멸자의 시대 (쉬움)</summary>
    Mortal = 0,

    /// <summary>반신의 시련 (보통 - 기본)</summary>
    Demigod = 1,

    /// <summary>신들의 전쟁 (어려움)</summary>
    Theomakhia = 2,

    /// <summary>황혼의 심연 (극악)</summary>
    Twilight = 3
}

/// <summary>
/// 월드맵 크기 프리셋입니다.
/// </summary>
public enum WorldSizePreset
{
    /// <summary>소형 (12x12)</summary>
    Small = 12,

    /// <summary>표준 (16x16 - 기본)</summary>
    Standard = 16,

    /// <summary>대형 (24x24)</summary>
    Large = 24
}

/// <summary>
/// 신격(God) 카탈로그 개별 항목의 다국어 명칭, 특성 프리뷰, 해금 상태 및 조건을 담는 불변 모델입니다.
/// </summary>
public sealed class GodCatalogEntry
{
    /// <summary>신격 고유 식별자</summary>
    public required string Id { get; init; }

    /// <summary>기본 정렬 순서</summary>
    public required int DefaultOrder { get; init; }

    /// <summary>신격을 상징하는 아이콘 심볼</summary>
    public required string IconSymbol { get; init; }

    /// <summary>한국어 신격 명칭</summary>
    public required string NameKo { get; init; }

    /// <summary>영어 신격 명칭</summary>
    public required string NameEn { get; init; }

    /// <summary>한국어 신격 특성 프리뷰 설명</summary>
    public required string TraitPreviewKo { get; init; }

    /// <summary>영어 신격 특성 프리뷰 설명</summary>
    public required string TraitPreviewEn { get; init; }

    /// <summary>한국어 시작 고유 권능 요약</summary>
    public required string StartingPowerKo { get; init; }

    /// <summary>영어 시작 고유 권능 요약</summary>
    public required string StartingPowerEn { get; init; }

    /// <summary>현재 해금되어 선택 가능한지 여부</summary>
    public bool IsUnlocked { get; set; }

    /// <summary>미해금 시 해금 조건 노출 방식(일반 공개 vs 희귀 비공개)</summary>
    public UnlockVisibility Visibility { get; init; } = UnlockVisibility.ConditionVisible;

    /// <summary>한국어 해금 조건 안내 문구</summary>
    public string UnlockConditionKo { get; init; } = string.Empty;

    /// <summary>영어 해금 조건 안내 문구</summary>
    public string UnlockConditionEn { get; init; } = string.Empty;

    /// <summary>
    /// 현재 해금 및 가시성 상태에 따른 카드 표시 이름을 반환합니다.
    /// 희귀 미해금(HiddenMystery)인 경우 '???'를 반환합니다.
    /// </summary>
    public string GetDisplayName(string languageCode)
    {
        if (!IsUnlocked && Visibility == UnlockVisibility.HiddenMystery)
        {
            return "???";
        }

        return IsEnglish(languageCode) ? NameEn : NameKo;
    }

    /// <summary>현재 언어 및 해금 가시성에 맞는 신격 특성 프리뷰 설명을 반환합니다.</summary>
    public string GetTraitPreview(string languageCode)
    {
        if (!IsUnlocked && Visibility == UnlockVisibility.HiddenMystery)
        {
            return IsEnglish(languageCode)
                ? "An ancient divinity sealed beyond mortal memory. Its true powers remain veiled until awakened."
                : "필멸자의 기억 너머에 봉인된 고대 신격입니다. 진정한 권능과 특성은 봉인이 해제될 때 드러납니다.";
        }

        return IsEnglish(languageCode) ? TraitPreviewEn : TraitPreviewKo;
    }

    /// <summary>현재 언어 및 해금 가시성에 맞는 시작 고유 권능 설명을 반환합니다.</summary>
    public string GetStartingPower(string languageCode)
    {
        if (!IsUnlocked && Visibility == UnlockVisibility.HiddenMystery)
        {
            return "???";
        }

        return IsEnglish(languageCode) ? StartingPowerEn : StartingPowerKo;
    }

    /// <summary>현재 언어 및 해금 가시성에 맞는 해금 상태/조건 문구를 반환합니다.</summary>
    public string GetUnlockConditionText(string languageCode)
    {
        if (IsUnlocked)
        {
            return IsEnglish(languageCode) ? "Unlocked (Available)" : "해금됨 (선택 가능)";
        }

        if (Visibility == UnlockVisibility.HiddenMystery)
        {
            return IsEnglish(languageCode)
                ? "Unlock Condition: ??? (Hidden Rare Divinity)"
                : "해금 조건: ??? (해금 조건 비공개 — 희귀 신격)";
        }

        return IsEnglish(languageCode) ? UnlockConditionEn : UnlockConditionKo;
    }

    private static bool IsEnglish(string lang) =>
        string.Equals(lang, "en", StringComparison.OrdinalIgnoreCase);
}

/// <summary>
/// 수호 종족(Species) 카탈로그 개별 항목의 다국어 명칭, 특성 프리뷰, 해금 상태 및 조건을 담는 모델입니다.
/// </summary>
public sealed class SpeciesCatalogEntry
{
    /// <summary>종족 열거형 값</summary>
    public required SpeciesType Species { get; init; }

    /// <summary>기본 정렬 순서</summary>
    public required int DefaultOrder { get; init; }

    /// <summary>종족 아이콘 심볼</summary>
    public required string IconSymbol { get; init; }

    /// <summary>한국어 종족 명칭</summary>
    public required string NameKo { get; init; }

    /// <summary>영어 종족 명칭</summary>
    public required string NameEn { get; init; }

    /// <summary>한국어 종족 특성 프리뷰 설명</summary>
    public required string TraitPreviewKo { get; init; }

    /// <summary>영어 종족 특성 프리뷰 설명</summary>
    public required string TraitPreviewEn { get; init; }

    /// <summary>한국어 선호 지형 및 특화 요약</summary>
    public required string SpecialtySummaryKo { get; init; }

    /// <summary>영어 선호 지형 및 특화 요약</summary>
    public required string SpecialtySummaryEn { get; init; }

    /// <summary>현재 해금되어 선택 가능한지 여부</summary>
    public bool IsUnlocked { get; set; }

    /// <summary>미해금 시 해금 조건 노출 방식(일반 공개 vs 희귀 비공개)</summary>
    public UnlockVisibility Visibility { get; init; } = UnlockVisibility.ConditionVisible;

    /// <summary>한국어 해금 조건 안내 문구</summary>
    public string UnlockConditionKo { get; init; } = string.Empty;

    /// <summary>영어 해금 조건 안내 문구</summary>
    public string UnlockConditionEn { get; init; } = string.Empty;

    /// <summary>현재 해금 및 가시성 상태에 따른 종족 표시 이름을 반환합니다.</summary>
    public string GetDisplayName(string languageCode)
    {
        if (!IsUnlocked && Visibility == UnlockVisibility.HiddenMystery)
        {
            return "???";
        }

        return IsEnglish(languageCode) ? NameEn : NameKo;
    }

    /// <summary>현재 언어 및 해금 가시성에 맞는 종족 특성 프리뷰 설명을 반환합니다.</summary>
    public string GetTraitPreview(string languageCode)
    {
        if (!IsUnlocked && Visibility == UnlockVisibility.HiddenMystery)
        {
            return IsEnglish(languageCode)
                ? "A mythical bloodline slumbering beneath the world. Their traits remain unknown until discovered."
                : "세계의 심연에 잠든 신화적 혈통입니다. 종족의 구체적인 특성은 해금 후 공개됩니다.";
        }

        return IsEnglish(languageCode) ? TraitPreviewEn : TraitPreviewKo;
    }

    /// <summary>현재 언어 및 해금 가시성에 맞는 선호 지형/특화 설명을 반환합니다.</summary>
    public string GetSpecialtySummary(string languageCode)
    {
        if (!IsUnlocked && Visibility == UnlockVisibility.HiddenMystery)
        {
            return "???";
        }

        return IsEnglish(languageCode) ? SpecialtySummaryEn : SpecialtySummaryKo;
    }

    /// <summary>현재 언어 및 해금 가시성에 맞는 해금 상태/조건 문구를 반환합니다.</summary>
    public string GetUnlockConditionText(string languageCode)
    {
        if (IsUnlocked)
        {
            return IsEnglish(languageCode) ? "Unlocked (Available)" : "해금됨 (선택 가능)";
        }

        if (Visibility == UnlockVisibility.HiddenMystery)
        {
            return IsEnglish(languageCode)
                ? "Unlock Condition: ??? (Hidden Rare Species)"
                : "해금 조건: ??? (해금 조건 비공개 — 희귀 종족)";
        }

        return IsEnglish(languageCode) ? UnlockConditionEn : UnlockConditionKo;
    }

    private static bool IsEnglish(string lang) =>
        string.Equals(lang, "en", StringComparison.OrdinalIgnoreCase);
}

/// <summary>
/// 난이도별 초기 플레이어 자원 및 경쟁 세력 자원 배율 프리셋입니다.
/// </summary>
public sealed class DifficultyPreset
{
    /// <summary>난이도 단계</summary>
    public required DifficultyLevel Level { get; init; }

    /// <summary>한국어 난이도 명칭</summary>
    public required string NameKo { get; init; }

    /// <summary>영어 난이도 명칭</summary>
    public required string NameEn { get; init; }

    /// <summary>한국어 난이도 설명</summary>
    public required string DescriptionKo { get; init; }

    /// <summary>영어 난이도 설명</summary>
    public required string DescriptionEn { get; init; }

    /// <summary>플레이어 초기 최대 신성력</summary>
    public required int PlayerInitialMaxDivinity { get; init; }

    /// <summary>플레이어 초기 보유 신성력</summary>
    public required int PlayerInitialCurrentDivinity { get; init; }

    /// <summary>플레이어 초기 신도 수</summary>
    public required int PlayerInitialFollowers { get; init; }

    /// <summary>경쟁 NPC 세력의 초기 자원 배율(천분율, 1000 = 100%)</summary>
    public required int RivalResourceMultiplierPermille { get; init; }

    /// <summary>현재 언어에 맞는 난이도 명칭을 반환합니다.</summary>
    public string GetName(string languageCode) =>
        string.Equals(languageCode, "en", StringComparison.OrdinalIgnoreCase) ? NameEn : NameKo;

    /// <summary>현재 언어에 맞는 난이도 설명을 반환합니다.</summary>
    public string GetDescription(string languageCode) =>
        string.Equals(languageCode, "en", StringComparison.OrdinalIgnoreCase) ? DescriptionEn : DescriptionKo;
}

/// <summary>
/// '세계 창조(New Game Setup)' 화면에서 플레이어가 설정한 새 게임 시작 구성 데이터입니다.
/// </summary>
public sealed class NewGameConfig
{
    /// <summary>신으로서의 진명</summary>
    public string GodTrueName { get; set; } = "아레스";

    /// <summary>선택된 신격 카탈로그 ID</summary>
    public string SelectedGodId { get; set; } = "god_war";

    /// <summary>선택된 수호 종족</summary>
    public SpeciesType SelectedSpecies { get; set; } = SpeciesType.Human;

    /// <summary>선택된 난이도</summary>
    public DifficultyLevel Difficulty { get; set; } = DifficultyLevel.Demigod;

    /// <summary>선택된 월드 크기 프리셋</summary>
    public WorldSizePreset WorldSize { get; set; } = WorldSizePreset.Standard;

    /// <summary>경쟁 NPC 신의 수 (1~5명)</summary>
    public int RivalGodCount { get; set; } = 3;

    /// <summary>절차적 월드맵 시드 번호</summary>
    public ulong MapSeed { get; set; } = 20261129UL;

    /// <summary>
    /// 현재 설정된 값들을 바탕으로 인게임 진입용 초기 세이브 스냅샷(GameSaveData)을 생성합니다.
    /// </summary>
    public GameSaveData ToInitialSaveData(string fallbackTrueName = "아레스")
    {
        var diffPreset = NewGameSetupCatalog.GetDifficultyPreset(Difficulty);
        int mapLength = (int)WorldSize;
        string cleanName = string.IsNullOrWhiteSpace(GodTrueName) ? fallbackTrueName : GodTrueName.Trim();

        return new GameSaveData
        {
            SaveVersion = 1,
            GodTrueName = cleanName,
            SelectedGodId = SelectedGodId,
            SelectedSpecies = (int)SelectedSpecies,
            Difficulty = (int)Difficulty,
            MapSeed = MapSeed > 0 ? MapSeed : 20261129UL,
            MapWidth = mapLength,
            MapHeight = mapLength,
            CurrentTurn = 1,
            DivinityLevel = 1,
            MaxDivinity = diffPreset.PlayerInitialMaxDivinity,
            CurrentDivinity = diffPreset.PlayerInitialCurrentDivinity,
            CrisisThresholdPercent = 20,
            CumulativeSacrificeSaves = 0,
            CumulativeDoubtScore = 0,
            FollowerCount = diffPreset.PlayerInitialFollowers,
            RivalGodCount = Math.Clamp(RivalGodCount, 1, 5),
            RivalResourceMultiplierPermille = diffPreset.RivalResourceMultiplierPermille,
            SavedAtUtc = DateTime.UtcNow
        };
    }
}

/// <summary>
/// '세계 창조' 화면의 신격·종족 카탈로그 생성, 해금/미해금 필터링, 가나다(A-Z) 정렬,
/// 그리고 해금된 항목만 안전하게 추첨하는 랜덤 생성기를 제공하는 정적 서비스입니다.
/// </summary>
public static class NewGameSetupCatalog
{
    private static readonly string[] TrueNamesKo =
    [
        "아레스", "아폴론", "아테나", "아페이론", "크로노스",
        "헬리오스", "네메시스", "히페리온", "오리온", "닉스"
    ];

    private static readonly string[] TrueNamesEn =
    [
        "Ares", "Apollo", "Athena", "Apeiron", "Kronos",
        "Helios", "Nemesis", "Hyperion", "Orion", "Nyx"
    ];

    private static readonly IReadOnlyList<DifficultyPreset> DifficultyPresets =
    [
        new DifficultyPreset
        {
            Level = DifficultyLevel.Mortal,
            NameKo = "필멸자의 시대 (쉬움)",
            NameEn = "Age of Mortals (Easy)",
            DescriptionKo = "풍부한 초기 신성력과 신도를 보유하며, 경쟁 신들의 초기 세력이 약화됩니다.",
            DescriptionEn = "Abundant starting Divinity and followers, while rival gods start with reduced resources.",
            PlayerInitialMaxDivinity = 1200,
            PlayerInitialCurrentDivinity = 1200,
            PlayerInitialFollowers = 750,
            RivalResourceMultiplierPermille = 800
        },
        new DifficultyPreset
        {
            Level = DifficultyLevel.Demigod,
            NameKo = "반신의 시련 (보통)",
            NameEn = "Trial of Demigods (Normal)",
            DescriptionKo = "표준적인 초기 자원으로 시작하며, 경쟁 신들과 동등한 조건에서 격돌합니다.",
            DescriptionEn = "Balanced starting resources where you clash with rival gods on equal footing.",
            PlayerInitialMaxDivinity = 1000,
            PlayerInitialCurrentDivinity = 1000,
            PlayerInitialFollowers = 600,
            RivalResourceMultiplierPermille = 1000
        },
        new DifficultyPreset
        {
            Level = DifficultyLevel.Theomakhia,
            NameKo = "신들의 전쟁 (어려움)",
            NameEn = "Theomakhía (Hard)",
            DescriptionKo = "초기 신성력과 신도가 제한되며, 경쟁 신들이 125%의 강력한 자원으로 압박해 옵니다.",
            DescriptionEn = "Reduced initial Divinity and followers while rival gods command 125% starting resources.",
            PlayerInitialMaxDivinity = 1000,
            PlayerInitialCurrentDivinity = 850,
            PlayerInitialFollowers = 500,
            RivalResourceMultiplierPermille = 1250
        },
        new DifficultyPreset
        {
            Level = DifficultyLevel.Twilight,
            NameKo = "황혼의 심연 (극악)",
            NameEn = "Abyss of Twilight (Extreme)",
            DescriptionKo = "벼랑 끝의 신성력으로 시작하며, 150% 자원을 지닌 적대적 판테온 속에서 생존해야 합니다.",
            DescriptionEn = "Begin with scarce Divinity against a hostile pantheon wielding 150% resources.",
            PlayerInitialMaxDivinity = 1000,
            PlayerInitialCurrentDivinity = 700,
            PlayerInitialFollowers = 420,
            RivalResourceMultiplierPermille = 1500
        }
    ];

    /// <summary>전체 난이도 프리셋 목록을 반환합니다.</summary>
    public static IReadOnlyList<DifficultyPreset> GetDifficultyPresets() => DifficultyPresets;

    /// <summary>지정된 난이도 단계에 해당하는 프리셋을 반환합니다.</summary>
    public static DifficultyPreset GetDifficultyPreset(DifficultyLevel level) =>
        DifficultyPresets.FirstOrDefault(p => p.Level == level) ?? DifficultyPresets[1];

    /// <summary>
    /// 초기 신격 카탈로그(해금 3종, 일반 미해금 2종, 희귀 비공개 1종)를 생성합니다.
    /// </summary>
    public static List<GodCatalogEntry> CreateDefaultGodCatalog() =>
    [
        new GodCatalogEntry
        {
            Id = "god_war",
            DefaultOrder = 1,
            IconSymbol = "⚔",
            NameKo = "전쟁의 신",
            NameEn = "God of War",
            TraitPreviewKo = "전쟁을 수행할 때 신성력 수급량이 크게 증가하며, 전투 승리 시 추가 신성력을 획득합니다.",
            TraitPreviewEn = "Gains increased Divinity during wars and earns bonus Divinity upon victorious battles.",
            StartingPowerKo = "전쟁의 함성 (아군 전투력 증폭 및 적 사기 저하)",
            StartingPowerEn = "War Cry (Boosts allied combat power and lowers enemy morale)",
            IsUnlocked = true,
            Visibility = UnlockVisibility.ConditionVisible
        },
        new GodCatalogEntry
        {
            Id = "god_sun",
            DefaultOrder = 2,
            IconSymbol = "☀",
            NameKo = "태양과 구원의 신",
            NameEn = "God of Sun & Salvation",
            TraitPreviewKo = "백성을 구원하는 기적의 신성력 소모가 감소하고, 자기희생 시 신앙심 폭발 보너스가 강화됩니다.",
            TraitPreviewEn = "Reduces Divinity cost for saving followers and amplifies Faith surges from self-sacrifice.",
            StartingPowerKo = "성스러운 정화 (역병 즉시 치유 및 신도 충성도 상승)",
            StartingPowerEn = "Sacred Purification (Cures plagues and raises follower devotion)",
            IsUnlocked = true,
            Visibility = UnlockVisibility.ConditionVisible
        },
        new GodCatalogEntry
        {
            Id = "god_storm",
            DefaultOrder = 3,
            IconSymbol = "⚡",
            NameKo = "폭풍과 바다의 신",
            NameEn = "God of Storm & Sea",
            TraitPreviewKo = "기상 재앙 권능의 위력이 상승하며, 해안 및 평원 지형에서 아군 병력의 기동력이 빨라집니다.",
            TraitPreviewEn = "Enhances weather calamity powers and increases unit mobility across coastal and plains tiles.",
            StartingPowerKo = "뇌전의 심판 (적 거점 타일 번개 타격)",
            StartingPowerEn = "Judgment of Thunder (Strikes enemy tiles with lightning)",
            IsUnlocked = true,
            Visibility = UnlockVisibility.ConditionVisible
        },
        new GodCatalogEntry
        {
            Id = "god_forge",
            DefaultOrder = 4,
            IconSymbol = "🔨",
            NameKo = "대장간과 공학의 신",
            NameEn = "God of Forge & Craft",
            TraitPreviewKo = "도시 건설과 광물 자원 생산 효율이 상승하며, 신물(유물) 및 공성 병기 제작 속도가 빨라집니다.",
            TraitPreviewEn = "Boosts city construction and mineral output while accelerating relic and siege crafting.",
            StartingPowerKo = "신성한 모루 (도시 생산력 및 방어벽 즉시 강화)",
            StartingPowerEn = "Divine Anvil (Instantly fortifies city production and defenses)",
            IsUnlocked = false,
            Visibility = UnlockVisibility.ConditionVisible,
            UnlockConditionKo = "해금 조건: 한 판에서 신성 레벨 3 이상 달성",
            UnlockConditionEn = "Unlock Condition: Reach Divinity Level 3 in a single game"
        },
        new GodCatalogEntry
        {
            Id = "god_nature",
            DefaultOrder = 5,
            IconSymbol = "🌿",
            NameKo = "풍요와 자연의 신",
            NameEn = "God of Nature & Plenty",
            TraitPreviewKo = "숲과 성지 타일에서 신도 인구 성장 속도와 매 턴 자연 신성력 회복량이 크게 증가합니다.",
            TraitPreviewEn = "Greatly increases follower growth and natural Divinity recovery on Forest and Sacred tiles.",
            StartingPowerKo = "대지의 축복 (주변 타일을 비옥한 숲/성지로 전환)",
            StartingPowerEn = "Blessing of Earth (Transforms nearby tiles into fertile forests)",
            IsUnlocked = false,
            Visibility = UnlockVisibility.ConditionVisible,
            UnlockConditionKo = "해금 조건: 한 판에서 총 신도 수 1,000명 이상 달성",
            UnlockConditionEn = "Unlock Condition: Reach 1,000 or more followers in a single game"
        },
        new GodCatalogEntry
        {
            Id = "god_abyss",
            DefaultOrder = 6,
            IconSymbol = "👁",
            NameKo = "심연과 공포의 고대신",
            NameEn = "Ancient God of the Abyss",
            TraitPreviewKo = "공포와 제물을 통해 막대한 신성력을 수급하며, 교전 시 적 신의 본체 신성력을 직접 침식합니다.",
            TraitPreviewEn = "Harvests massive Divinity through fear and tribute while directly eroding rival gods' Divinity.",
            StartingPowerKo = "심연의 일식 (적 문명 전체 신앙심 마비)",
            StartingPowerEn = "Abyssal Eclipse (Paralyzes Faith across rival civilizations)",
            IsUnlocked = false,
            Visibility = UnlockVisibility.HiddenMystery,
            UnlockConditionKo = "해금 조건: ??? (해금 조건 비공개 — 희귀 신격)",
            UnlockConditionEn = "Unlock Condition: ??? (Hidden Rare Divinity)"
        }
    ];

    /// <summary>
    /// 초기 수호 종족 카탈로그(해금 3종, 일반 미해금 2종, 희귀 비공개 1종)를 생성합니다.
    /// </summary>
    public static List<SpeciesCatalogEntry> CreateDefaultSpeciesCatalog() =>
    [
        new SpeciesCatalogEntry
        {
            Species = SpeciesType.Human,
            DefaultOrder = 1,
            IconSymbol = "🏛",
            NameKo = "인간",
            NameEn = "Human",
            TraitPreviewKo = "모든 능력치가 균형 잡혀 있으며, 빠른 도시 확장과 외교·문화 발전에 능합니다.",
            TraitPreviewEn = "Well-balanced attributes with strong city expansion, diplomacy, and cultural growth.",
            SpecialtySummaryKo = "선호 지형: 평원 / 특화: 인문·외교·균형 성장",
            SpecialtySummaryEn = "Preferred: Plains / Specialty: Diplomacy & Balanced Growth",
            IsUnlocked = true,
            Visibility = UnlockVisibility.ConditionVisible
        },
        new SpeciesCatalogEntry
        {
            Species = SpeciesType.Elf,
            DefaultOrder = 2,
            IconSymbol = "🏹",
            NameKo = "엘프",
            NameEn = "Elf",
            TraitPreviewKo = "이동 속도와 원거리 전투력이 뛰어나며, 숲 지형에서 추가 신앙심과 자원을 얻습니다.",
            TraitPreviewEn = "Excels in movement speed and ranged combat, gaining bonus Faith and resources in Forests.",
            SpecialtySummaryKo = "선호 지형: 고대 숲 / 특화: 기동성·원거리·생태 마법",
            SpecialtySummaryEn = "Preferred: Forest / Specialty: Mobility, Ranged & Nature Magic",
            IsUnlocked = true,
            Visibility = UnlockVisibility.ConditionVisible
        },
        new SpeciesCatalogEntry
        {
            Species = SpeciesType.Dwarf,
            DefaultOrder = 3,
            IconSymbol = "⚒",
            NameKo = "드워프",
            NameEn = "Dwarf",
            TraitPreviewKo = "이동 속도가 느린 대신 체력과 방어력이 높으며, 언덕·광산 자원 생산력이 뛰어납니다.",
            TraitPreviewEn = "Slower movement speed, but boasts high health, defense, and superior hill/mine production.",
            SpecialtySummaryKo = "선호 지형: 언덕·광산 / 특화: 중장갑 방어·기계공학·고생산력",
            SpecialtySummaryEn = "Preferred: Hills & Mines / Specialty: High Defense & Engineering",
            IsUnlocked = true,
            Visibility = UnlockVisibility.ConditionVisible
        },
        new SpeciesCatalogEntry
        {
            Species = SpeciesType.Goblin,
            DefaultOrder = 4,
            IconSymbol = "🗡",
            NameKo = "고블린",
            NameEn = "Goblin",
            TraitPreviewKo = "개별 전투력은 낮지만 인구 번식과 병력 생산 속도가 매우 빨라 인해전술에 특화되어 있습니다.",
            TraitPreviewEn = "Lower individual strength, but rapid population growth and unit recruitment enable swarm tactics.",
            SpecialtySummaryKo = "선호 지형: 전 지형 적응 / 특화: 폭발적 인구 증식·연금술",
            SpecialtySummaryEn = "Preferred: Adaptive / Specialty: Rapid Swarm & Alchemy",
            IsUnlocked = false,
            Visibility = UnlockVisibility.ConditionVisible,
            UnlockConditionKo = "해금 조건: 한 판에서 10턴 이상 진행 및 기적 3회 이상 행사",
            UnlockConditionEn = "Unlock Condition: Advance 10+ turns and perform 3+ miracles"
        },
        new SpeciesCatalogEntry
        {
            Species = SpeciesType.Celestial,
            DefaultOrder = 5,
            IconSymbol = "🪽",
            NameKo = "천공족",
            NameEn = "Celestial",
            TraitPreviewKo = "인구 증가 속도는 느리지만 신앙심이 깊어 신성력 수급량이 매우 높고 성지 방어에 강합니다.",
            TraitPreviewEn = "Slower population growth, but deep devotion yields high Divinity generation and sacred defense.",
            SpecialtySummaryKo = "선호 지형: 성지 / 특화: 고신앙심·신성력 고속 충전",
            SpecialtySummaryEn = "Preferred: Sacred Ground / Specialty: High Faith & Divinity Surge",
            IsUnlocked = false,
            Visibility = UnlockVisibility.ConditionVisible,
            UnlockConditionKo = "해금 조건: '신들의 전쟁(어려움)' 이상 난이도에서 승리",
            UnlockConditionEn = "Unlock Condition: Win on 'Theomakhía (Hard)' difficulty or higher"
        },
        new SpeciesCatalogEntry
        {
            Species = SpeciesType.Nephilim,
            DefaultOrder = 6,
            IconSymbol = "👑",
            NameKo = "네필림",
            NameEn = "Nephilim",
            TraitPreviewKo = "압도적인 단일 전투력과 공성 능력을 지닌 고대 반신 거인 종족입니다.",
            TraitPreviewEn = "An ancient demigod giant race possessing overwhelming combat might and siege capability.",
            SpecialtySummaryKo = "선호 지형: 성지·산악 / 특화: 거인 단일 결전 병기",
            SpecialtySummaryEn = "Preferred: Sacred & Hills / Specialty: Titan Siege Warfare",
            IsUnlocked = false,
            Visibility = UnlockVisibility.HiddenMystery,
            UnlockConditionKo = "해금 조건: ??? (해금 조건 비공개 — 희귀 종족)",
            UnlockConditionEn = "Unlock Condition: ??? (Hidden Rare Species)"
        }
    ];

    /// <summary>
    /// 신격 카탈로그에 해금 여부 필터(전체/해금됨/미해금)와 정렬(기본순/가나다·A-Z순)을 적용합니다.
    /// </summary>
    public static List<GodCatalogEntry> FilterAndSortGods(
        IEnumerable<GodCatalogEntry> entries,
        UnlockFilterMode filterMode,
        CatalogSortMode sortMode,
        string languageCode)
    {
        IEnumerable<GodCatalogEntry> filtered = filterMode switch
        {
            UnlockFilterMode.UnlockedOnly => entries.Where(e => e.IsUnlocked),
            UnlockFilterMode.LockedOnly => entries.Where(e => !e.IsUnlocked),
            _ => entries
        };

        if (sortMode == CatalogSortMode.Alphabetical)
        {
            var comparer = GetCultureComparer(languageCode);
            return filtered
                .OrderBy(e => !e.IsUnlocked && e.Visibility == UnlockVisibility.HiddenMystery ? 1 : 0)
                .ThenBy(e => e.GetDisplayName(languageCode), comparer)
                .ThenBy(e => e.DefaultOrder)
                .ToList();
        }

        return filtered.OrderBy(e => e.DefaultOrder).ToList();
    }

    /// <summary>
    /// 종족 카탈로그에 해금 여부 필터(전체/해금됨/미해금)와 정렬(기본순/가나다·A-Z순)을 적용합니다.
    /// </summary>
    public static List<SpeciesCatalogEntry> FilterAndSortSpecies(
        IEnumerable<SpeciesCatalogEntry> entries,
        UnlockFilterMode filterMode,
        CatalogSortMode sortMode,
        string languageCode)
    {
        IEnumerable<SpeciesCatalogEntry> filtered = filterMode switch
        {
            UnlockFilterMode.UnlockedOnly => entries.Where(e => e.IsUnlocked),
            UnlockFilterMode.LockedOnly => entries.Where(e => !e.IsUnlocked),
            _ => entries
        };

        if (sortMode == CatalogSortMode.Alphabetical)
        {
            var comparer = GetCultureComparer(languageCode);
            return filtered
                .OrderBy(e => !e.IsUnlocked && e.Visibility == UnlockVisibility.HiddenMystery ? 1 : 0)
                .ThenBy(e => e.GetDisplayName(languageCode), comparer)
                .ThenBy(e => e.DefaultOrder)
                .ToList();
        }

        return filtered.OrderBy(e => e.DefaultOrder).ToList();
    }

    /// <summary>
    /// 해금된 신격 목록 중에서만 안전하게 무작위 신격 1개를 추첨합니다.
    /// </summary>
    public static GodCatalogEntry RollRandomUnlockedGod(
        IReadOnlyList<GodCatalogEntry> catalog,
        DeterministicRng rng,
        string? currentGodId = null)
    {
        var unlocked = catalog.Where(g => g.IsUnlocked).ToList();
        if (unlocked.Count == 0)
        {
            return catalog[0];
        }

        if (unlocked.Count > 1 && !string.IsNullOrEmpty(currentGodId))
        {
            var candidates = unlocked.Where(g => !string.Equals(g.Id, currentGodId, StringComparison.OrdinalIgnoreCase)).ToList();
            if (candidates.Count > 0)
            {
                unlocked = candidates;
            }
        }

        int idx = rng.NextInt(0, unlocked.Count);
        return unlocked[idx];
    }

    /// <summary>
    /// 해금된 수호 종족 목록 중에서만 안전하게 무작위 종족 1개를 추첨합니다.
    /// </summary>
    public static SpeciesCatalogEntry RollRandomUnlockedSpecies(
        IReadOnlyList<SpeciesCatalogEntry> catalog,
        DeterministicRng rng,
        SpeciesType? currentSpecies = null)
    {
        var unlocked = catalog.Where(s => s.IsUnlocked).ToList();
        if (unlocked.Count == 0)
        {
            return catalog[0];
        }

        if (unlocked.Count > 1 && currentSpecies.HasValue)
        {
            var candidates = unlocked.Where(s => s.Species != currentSpecies.Value).ToList();
            if (candidates.Count > 0)
            {
                unlocked = candidates;
            }
        }

        int idx = rng.NextInt(0, unlocked.Count);
        return unlocked[idx];
    }

    /// <summary>
    /// 현재 언어에 어울리는 신화풍 진명(True Name)을 무작위로 선택합니다.
    /// </summary>
    public static string RollRandomTrueName(
        string languageCode,
        DeterministicRng rng,
        string? currentName = null)
    {
        bool isEn = string.Equals(languageCode, "en", StringComparison.OrdinalIgnoreCase);
        string[] pool = isEn ? TrueNamesEn : TrueNamesKo;

        var candidates = pool.Where(n => !string.Equals(n, currentName, StringComparison.OrdinalIgnoreCase)).ToList();
        if (candidates.Count == 0)
        {
            candidates = pool.ToList();
        }

        return candidates[rng.NextInt(0, candidates.Count)];
    }

    /// <summary>
    /// 세계 규칙(난이도, 맵 크기, 경쟁 신 수, 월드 시드)을 무작위로 설정합니다.
    /// </summary>
    public static void RollRandomWorldRules(NewGameConfig config, DeterministicRng rng)
    {
        DifficultyLevel[] difficulties = [DifficultyLevel.Mortal, DifficultyLevel.Demigod, DifficultyLevel.Theomakhia, DifficultyLevel.Twilight];
        WorldSizePreset[] sizes = [WorldSizePreset.Small, WorldSizePreset.Standard, WorldSizePreset.Large];

        config.Difficulty = difficulties[rng.NextInt(0, difficulties.Length)];
        config.WorldSize = sizes[rng.NextInt(0, sizes.Length)];
        config.RivalGodCount = rng.NextInt(1, 6); // 1 ~ 5명
        config.MapSeed = (ulong)rng.NextInt(10000000, 99999999);
    }

    /// <summary>
    /// 하단 [전부 랜덤] 클릭 시 진명, 해금된 신격, 해금된 종족, 세계 규칙을 한 번에 무작위로 설정합니다.
    /// </summary>
    public static void RollAllRandom(
        NewGameConfig config,
        IReadOnlyList<GodCatalogEntry> gods,
        IReadOnlyList<SpeciesCatalogEntry> species,
        string languageCode,
        DeterministicRng rng)
    {
        config.GodTrueName = RollRandomTrueName(languageCode, rng, config.GodTrueName);
        config.SelectedGodId = RollRandomUnlockedGod(gods, rng, config.SelectedGodId).Id;
        config.SelectedSpecies = RollRandomUnlockedSpecies(species, rng, config.SelectedSpecies).Species;
        RollRandomWorldRules(config, rng);
    }

    private static StringComparer GetCultureComparer(string languageCode)
    {
        string cultureName = string.Equals(languageCode, "en", StringComparison.OrdinalIgnoreCase) ? "en-US" : "ko-KR";
        return StringComparer.Create(new CultureInfo(cultureName), ignoreCase: true);
    }
}
