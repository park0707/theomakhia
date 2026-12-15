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
    /// <summary>소형 (100x100)</summary>
    Small = 100,

    /// <summary>표준/중형 (200x200 - 기본)</summary>
    Standard = 200,

    /// <summary>대형 (300x300)</summary>
    Large = 300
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
    /// <summary>신의 진명 최대 허용 글자 수(8글자)</summary>
    public const int MaxTrueNameLength = 8;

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
        if (cleanName.Length > MaxTrueNameLength)
        {
            cleanName = cleanName[..MaxTrueNameLength];
        }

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
    /// '1신격 = 1개념(단일 목적어)' 원칙에 따라 구성된 전체 신격 카탈로그(총 33종: 자연·천체 11, 물질·기술 6, 생명·죽음 6, 정신·사회·추상 10)를 생성합니다.
    /// </summary>
    public static List<GodCatalogEntry> CreateDefaultGodCatalog() =>
    [
        // ============================================================
        // A. 자연·천체 (Nature & Celestial Objects) — 11종
        // ============================================================
        new GodCatalogEntry
        {
            Id = "god_sun",
            DefaultOrder = 1,
            IconSymbol = "☀",
            NameKo = "태양의 신",
            NameEn = "God of the Sun",
            TraitPreviewKo = "시야를 넓히고 적의 은신을 해제하며, 낮 전투력과 농경 식량 생산량에 강력한 보너스를 얻습니다.",
            TraitPreviewEn = "Expands vision and reveals stealthed enemies while boosting daytime combat and agricultural food output.",
            StartingPowerKo = "정오의 응시 (대상 권역의 안개·은신 즉시 해제 및 태양열 화상 부여)",
            StartingPowerEn = "Midday Gaze (Dispels fog and stealth across a region while inflicting solar burn)",
            IsUnlocked = true,
            Visibility = UnlockVisibility.ConditionVisible
        },
        new GodCatalogEntry
        {
            Id = "god_moon",
            DefaultOrder = 2,
            IconSymbol = "🌙",
            NameKo = "달의 신",
            NameEn = "God of the Moon",
            TraitPreviewKo = "밤과 조수를 지배하여 아군 병력의 야간 은신 기동력과 해상 이동 효율을 크게 높입니다.",
            TraitPreviewEn = "Commands night and tides to grant superior nocturnal stealth mobility and naval movement.",
            StartingPowerKo = "월식 (전역 시야 축소 및 아군 전 병력 은신·기습 판정 부여)",
            StartingPowerEn = "Lunar Eclipse (Shrouds global vision and grants stealth ambush status to allied forces)",
            IsUnlocked = true,
            Visibility = UnlockVisibility.ConditionVisible
        },
        new GodCatalogEntry
        {
            Id = "god_stars",
            DefaultOrder = 3,
            IconSymbol = "✦",
            NameKo = "별의 신",
            NameEn = "God of the Stars",
            TraitPreviewKo = "밤하늘의 성좌를 읽어 다가올 시대 이벤트와 재앙을 미리 예지하고 문명의 연구 속도를 앞당깁니다.",
            TraitPreviewEn = "Reads celestial constellations to foresee upcoming era events and accelerate civilization research.",
            StartingPowerKo = "성좌 예언 (다음 시대 이벤트 사전 열람 및 기술 연구 가속)",
            StartingPowerEn = "Constellation Prophecy (Previews the next era event and accelerates technology research)",
            IsUnlocked = false,
            Visibility = UnlockVisibility.ConditionVisible,
            UnlockConditionKo = "해금 조건: 한 판에서 천문·학문 계열 기술 5종 이상 연구 완료",
            UnlockConditionEn = "Unlock Condition: Complete 5 or more astronomy and scholarship technologies in a single game"
        },
        new GodCatalogEntry
        {
            Id = "god_sky",
            DefaultOrder = 4,
            IconSymbol = "☁",
            NameKo = "하늘의 신",
            NameEn = "God of the Sky",
            TraitPreviewKo = "대기와 바람의 흐름을 제어하여 비행 유닛과 원거리 투사체 병력의 사거리·기동력을 강화합니다.",
            TraitPreviewEn = "Masters atmospheric winds to enhance the range and mobility of flying and ranged projectile units.",
            StartingPowerKo = "창공의 장막 (적 원거리 공격 무효화 및 아군 비행·기동력 증폭)",
            StartingPowerEn = "Canopy of the Firmament (Nullifies enemy ranged fire and boosts allied flight mobility)",
            IsUnlocked = true,
            Visibility = UnlockVisibility.ConditionVisible
        },
        new GodCatalogEntry
        {
            Id = "god_thunder",
            DefaultOrder = 5,
            IconSymbol = "⚡",
            NameKo = "천둥의 신",
            NameEn = "God of Thunder",
            TraitPreviewKo = "압도적인 뇌전 타격으로 적 거점과 중장갑 병력을 분쇄하며, 천벌의 경외심을 통해 신성력을 수급합니다.",
            TraitPreviewEn = "Shatters enemy strongholds and heavy armor with lightning strikes, harvesting Divinity through awe.",
            StartingPowerKo = "심판의 낙뢰 (단일 타일에 강력한 번개 직격 피해 및 마비 부여)",
            StartingPowerEn = "Bolt of Judgment (Strikes a target tile with devastating lightning damage and paralysis)",
            IsUnlocked = true,
            Visibility = UnlockVisibility.ConditionVisible
        },
        new GodCatalogEntry
        {
            Id = "god_sea",
            DefaultOrder = 6,
            IconSymbol = "🌊",
            NameKo = "바다의 신",
            NameEn = "God of the Sea",
            TraitPreviewKo = "해안 및 해양 타일에서 막대한 식량·교역 보너스를 얻으며, 거대한 해일로 적 연안 도시를 초토화합니다.",
            TraitPreviewEn = "Gains massive food and trade bonuses on coastal tiles and devastates enemy ports with tidal waves.",
            StartingPowerKo = "해일 (해안 타일 침수 피해 및 적 함대·항구 시설 마비)",
            StartingPowerEn = "Tidal Surge (Floods coastal tiles and disables enemy fleets and harbor structures)",
            IsUnlocked = true,
            Visibility = UnlockVisibility.ConditionVisible
        },
        new GodCatalogEntry
        {
            Id = "god_river",
            DefaultOrder = 7,
            IconSymbol = "💧",
            NameKo = "강의 신",
            NameEn = "God of the River",
            TraitPreviewKo = "강줄기와 삼각주 유역의 비옥도를 폭발적으로 높여 문명 초기 인구 성장과 내륙 수운을 주도합니다.",
            TraitPreviewEn = "Dramatically enriches river basins and deltas, driving rapid early population growth and river transport.",
            StartingPowerKo = "범람 (강 인접 타일 비옥도 영구 상승 및 도하 중인 적군 수몰)",
            StartingPowerEn = "Great Inundation (Permanently enriches river tiles and sweeps away crossing enemies)",
            IsUnlocked = false,
            Visibility = UnlockVisibility.ConditionVisible,
            UnlockConditionKo = "해금 조건: 강 유역에 건설한 도시 3곳의 인구를 최대 단계까지 성장",
            UnlockConditionEn = "Unlock Condition: Grow 3 river-basin cities to maximum population tier"
        },
        new GodCatalogEntry
        {
            Id = "god_earth",
            DefaultOrder = 8,
            IconSymbol = "⛰",
            NameKo = "대지의 신",
            NameEn = "God of the Earth",
            TraitPreviewKo = "지각과 암반을 다스려 산맥이나 협곡을 융기시키고, 모든 도시 성벽의 내구도와 광물 생산력을 높입니다.",
            TraitPreviewEn = "Shapes crust and bedrock to raise mountain barriers while fortifying city walls and mineral output.",
            StartingPowerKo = "지각 융기 (지정 타일을 언덕·산맥으로 융기시켜 진군 차단)",
            StartingPowerEn = "Tectonic Uplift (Raises target tiles into hills or mountains to block enemy advances)",
            IsUnlocked = true,
            Visibility = UnlockVisibility.ConditionVisible
        },
        new GodCatalogEntry
        {
            Id = "god_volcano",
            DefaultOrder = 9,
            IconSymbol = "🌋",
            NameKo = "화산의 신",
            NameEn = "God of the Volcano",
            TraitPreviewKo = "파괴적인 마그마 분화로 적 군단을 소멸시키고, 식은 용암 지대를 비옥한 화산재 광맥으로 전환합니다.",
            TraitPreviewEn = "Annihilates enemy legions with magma eruptions and turns cooled lava into mineral-rich volcanic ash.",
            StartingPowerKo = "분화 (산악 타일을 활화산으로 폭발시켜 광역 화염 피해 부여)",
            StartingPowerEn = "Volcanic Eruption (Erupts a mountain tile into blazing magma, dealing area fire damage)",
            IsUnlocked = false,
            Visibility = UnlockVisibility.ConditionVisible,
            UnlockConditionKo = "해금 조건: 지형 변형 계열 기적을 한 판에서 5회 이상 행사",
            UnlockConditionEn = "Unlock Condition: Cast 5 or more terrain-altering miracles in a single game"
        },
        new GodCatalogEntry
        {
            Id = "god_forest",
            DefaultOrder = 10,
            IconSymbol = "🌲",
            NameKo = "숲의 신",
            NameEn = "God of the Forest",
            TraitPreviewKo = "거대한 원시림을 확산시켜 적의 시야와 이동을 가로막고, 숲 내부에서 아군의 매복 전투력과 신성력 회복을 높입니다.",
            TraitPreviewEn = "Spreads primeval forests that obstruct invaders while boosting allied ambush power and Divinity recovery.",
            StartingPowerKo = "원시림 침식 (주변 타일을 울창한 고대 숲으로 즉시 전환)",
            StartingPowerEn = "Primeval Overgrowth (Instantly transforms surrounding tiles into dense ancient forests)",
            IsUnlocked = true,
            Visibility = UnlockVisibility.ConditionVisible
        },
        new GodCatalogEntry
        {
            Id = "god_frost",
            DefaultOrder = 11,
            IconSymbol = "❄",
            NameKo = "서리의 신",
            NameEn = "God of the Frost",
            TraitPreviewKo = "혹한의 겨울을 불러 강과 바다를 얼음 평원으로 얼려 새로운 기습 진군로를 열고 적의 보급을 동결시킵니다.",
            TraitPreviewEn = "Summons bitter winter to freeze rivers and seas into ice bridges while freezing enemy supply lines.",
            StartingPowerKo = "혹한 (수면 타일 결빙 도하로 생성 및 적군 이동·보급 마비)",
            StartingPowerEn = "Deep Freeze (Freezes water tiles into walkable ice and cripples enemy movement and supply)",
            IsUnlocked = false,
            Visibility = UnlockVisibility.ConditionVisible,
            UnlockConditionKo = "해금 조건: 30턴 이상 장기전에서 단 한 번도 수도를 함락당하지 않고 승리",
            UnlockConditionEn = "Unlock Condition: Win a game lasting 30+ turns without ever losing your capital"
        },

        // ============================================================
        // B. 물질·기술 (Matter & Craft Objects) — 6종
        // ============================================================
        new GodCatalogEntry
        {
            Id = "god_forge",
            DefaultOrder = 12,
            IconSymbol = "🔨",
            NameKo = "대장간의 신",
            NameEn = "God of the Forge",
            TraitPreviewKo = "금속 제련과 공성 공학 효율이 크게 상승하며, 필멸자 군단에 신물(유물) 등급의 무구와 갑주를 하사합니다.",
            TraitPreviewEn = "Greatly boosts metallurgy and siege engineering, bestowing relic-grade weapons and armor upon mortal armies.",
            StartingPowerKo = "신조 병기 (아군 부대에 신성 무구 부여 및 도시 공방 생산력 증폭)",
            StartingPowerEn = "Divine Armament (Equips allied troops with sacred arms and surges workshop output)",
            IsUnlocked = true,
            Visibility = UnlockVisibility.ConditionVisible
        },
        new GodCatalogEntry
        {
            Id = "god_harvest",
            DefaultOrder = 13,
            IconSymbol = "🌾",
            NameKo = "수확의 신",
            NameEn = "God of the Harvest",
            TraitPreviewKo = "대지의 곡식 결실을 주관하여 전 도시의 식량 생산량과 신도 인구 증가 속도를 압도적으로 높입니다.",
            TraitPreviewEn = "Presides over bountiful crops, dramatically increasing food production and follower population growth.",
            StartingPowerKo = "풍년 (전 도시 식량 비축량 즉시 충만 및 기근·가뭄 완전 해제)",
            StartingPowerEn = "Bountiful Year (Fills food reserves across all cities and dispels famine and drought)",
            IsUnlocked = true,
            Visibility = UnlockVisibility.ConditionVisible
        },
        new GodCatalogEntry
        {
            Id = "god_wine",
            DefaultOrder = 14,
            IconSymbol = "🍷",
            NameKo = "포도주의 신",
            NameEn = "God of the Wine",
            TraitPreviewKo = "황홀경과 축제를 통해 아군 제국의 불만을 단숨에 잠재우고, 적 도시에는 광란의 폭동과 태업을 일으킵니다.",
            TraitPreviewEn = "Quells domestic unrest through ecstatic festivals while inciting frenzied riots inside rival cities.",
            StartingPowerKo = "광연 (아군 도시 행복도 폭발 및 적 거점 수비대 혼란·이탈)",
            StartingPowerEn = "Dionysian Revelry (Surges allied city happiness while throwing enemy garrisons into disarray)",
            IsUnlocked = false,
            Visibility = UnlockVisibility.ConditionVisible,
            UnlockConditionKo = "해금 조건: 다종족 유화 정책으로 3개 이상의 이종족을 반란 없이 통합",
            UnlockConditionEn = "Unlock Condition: Integrate 3 or more species under Conciliation policy without rebellion"
        },
        new GodCatalogEntry
        {
            Id = "god_gold",
            DefaultOrder = 15,
            IconSymbol = "🪙",
            NameKo = "황금의 신",
            NameEn = "God of the Gold",
            TraitPreviewKo = "신성력과 세속의 황금 재화를 상호 전환할 수 있으며, 막대한 부로 용병을 고용하거나 적의 성문을 매수합니다.",
            TraitPreviewEn = "Freely converts between Divinity and mortal gold, hiring mercenaries and bribing enemy gates open.",
            StartingPowerKo = "황금의 손길 (타일 자원 매장량 증폭 및 적 부대 매수 회유)",
            StartingPowerEn = "Golden Touch (Enriches tile resource deposits and bribes enemy troops to defect)",
            IsUnlocked = false,
            Visibility = UnlockVisibility.ConditionVisible,
            UnlockConditionKo = "해금 조건: 한 판에서 교역 및 광산으로 누적 황금 10,000 이상 획득",
            UnlockConditionEn = "Unlock Condition: Accumulate 10,000 or more Gold through trade and mining in a single game"
        },
        new GodCatalogEntry
        {
            Id = "god_road",
            DefaultOrder = 16,
            IconSymbol = "🛤",
            NameKo = "길의 신",
            NameEn = "God of the Road",
            TraitPreviewKo = "도시와 전선을 잇는 신성 가도를 즉시 개척하여 아군 군단의 장거리 기동력과 교역로 물류 수익을 극대화합니다.",
            TraitPreviewEn = "Blazes sacred highways between cities and fronts, maximizing army march speed and trade route revenue.",
            StartingPowerKo = "천리 회랑 (두 거점 사이를 잇는 고속 신성 가도 즉시 개통)",
            StartingPowerEn = "Thousand-League Corridor (Instantly links two strongholds with a high-speed sacred road)",
            IsUnlocked = false,
            Visibility = UnlockVisibility.ConditionVisible,
            UnlockConditionKo = "해금 조건: 한 판에서 5개 이상의 도시를 도로망으로 완전 연결",
            UnlockConditionEn = "Unlock Condition: Connect 5 or more cities into a single road network"
        },
        new GodCatalogEntry
        {
            Id = "god_loom",
            DefaultOrder = 17,
            IconSymbol = "🧵",
            NameKo = "베틀의 신",
            NameEn = "God of the Loom",
            TraitPreviewKo = "보이지 않는 직조의 실로 제국의 사회 결속력을 묶어 반란을 억제하고, 전장에서는 적의 진형을 그물처럼 속박합니다.",
            TraitPreviewEn = "Weaves threads of social cohesion to suppress unrest while entangling enemy formations on the battlefield.",
            StartingPowerKo = "실의 결속 (다종족 도시 불만도 즉시 0으로 안정화 및 적 부대 이동 속박)",
            StartingPowerEn = "Thread of Binding (Stabilizes multi-species city unrest and snares enemy forces)",
            IsUnlocked = false,
            Visibility = UnlockVisibility.ConditionVisible,
            UnlockConditionKo = "해금 조건: 도시 불만도(Unrest)를 한 판 내내 위기 수위 미만으로 유지하고 승리",
            UnlockConditionEn = "Unlock Condition: Win a game while keeping city unrest below crisis thresholds throughout"
        },

        // ============================================================
        // C. 생명·죽음 (Life & Death Objects) — 6종
        // ============================================================
        new GodCatalogEntry
        {
            Id = "god_birth",
            DefaultOrder = 18,
            IconSymbol = "🌱",
            NameKo = "탄생의 신",
            NameEn = "God of the Birth",
            TraitPreviewKo = "생명의 잉태와 번영을 축복하여 신도 인구가 폭발적으로 증가하며, 새로운 세대에서 비범한 영웅이 자주 출현합니다.",
            TraitPreviewEn = "Blesses new life so follower populations flourish rapidly and heroic champions emerge more frequently.",
            StartingPowerKo = "축복받은 출산 (도시 인구 즉시 증가 및 영웅 탄생 확률 대폭 상승)",
            StartingPowerEn = "Blessed Nativity (Instantly boosts city population and greatly raises hero birth chance)",
            IsUnlocked = false,
            Visibility = UnlockVisibility.ConditionVisible,
            UnlockConditionKo = "해금 조건: 한 판에서 총 신도 수 2,000명 이상 달성",
            UnlockConditionEn = "Unlock Condition: Reach 2,000 or more total followers in a single game"
        },
        new GodCatalogEntry
        {
            Id = "god_healing",
            DefaultOrder = 19,
            IconSymbol = "✚",
            NameKo = "치유의 신",
            NameEn = "God of the Healing",
            TraitPreviewKo = "역병과 전장의 부상을 적은 신성력으로 정화하며, 백성을 구원하는 자기희생 시 신앙심 폭발 보너스가 극대화됩니다.",
            TraitPreviewEn = "Cures plagues and battle wounds at reduced Divinity cost while maximizing Faith surges from self-sacrifice.",
            StartingPowerKo = "정화 (권역 내 역병·상태이상 즉시 치료 및 부상 병력 체력 회복)",
            StartingPowerEn = "Sacred Purification (Cures regional plagues and restores health to wounded troops)",
            IsUnlocked = true,
            Visibility = UnlockVisibility.ConditionVisible
        },
        new GodCatalogEntry
        {
            Id = "god_plague",
            DefaultOrder = 20,
            IconSymbol = "☣",
            NameKo = "역병의 신",
            NameEn = "God of the Plague",
            TraitPreviewKo = "적의 대도시와 군단에 치명적인 전염병을 퍼뜨려 내부에서부터 붕괴시키며, 아군 문명에는 완벽한 질병 면역을 부여합니다.",
            TraitPreviewEn = "Spreads lethal epidemics through enemy cities and armies while granting your own followers immunity to disease.",
            StartingPowerKo = "전염 (적 거점에 교역로를 타고 번지는 역병 창궐 유발)",
            StartingPowerEn = "Contagion (Unleashes a virulent plague that spreads across enemy cities and trade routes)",
            IsUnlocked = false,
            Visibility = UnlockVisibility.ConditionVisible,
            UnlockConditionKo = "해금 조건: 역병 시대 이벤트 발생 시 신도를 잃지 않고 위기 극복",
            UnlockConditionEn = "Unlock Condition: Survive a Plague Era event without losing a city"
        },
        new GodCatalogEntry
        {
            Id = "god_death",
            DefaultOrder = 21,
            IconSymbol = "💀",
            NameKo = "죽음의 신",
            NameEn = "God of the Death",
            TraitPreviewKo = "전장에서 쓰러진 아군과 적의 주검을 거두어 신성력으로 환원하거나, 불사의 망자 군단으로 다시 일으켜 세웁니다.",
            TraitPreviewEn = "Harvests fallen souls on the battlefield into Divinity or raises them as undying spectral legions.",
            StartingPowerKo = "망자의 징집 (전사자가 발생한 타일에서 언데드 보병 부대 즉시 소환)",
            StartingPowerEn = "Levy of the Dead (Raises fallen casualties on a battle tile as undead infantry)",
            IsUnlocked = false,
            Visibility = UnlockVisibility.ConditionVisible,
            UnlockConditionKo = "해금 조건: 경쟁 신 1명 이상을 직접 신격 살해(정복)로 소멸",
            UnlockConditionEn = "Unlock Condition: Slay and conquer at least 1 rival god in a single game"
        },
        new GodCatalogEntry
        {
            Id = "god_hunt",
            DefaultOrder = 22,
            IconSymbol = "🏹",
            NameKo = "사냥의 신",
            NameEn = "God of the Hunt",
            TraitPreviewKo = "숲과 야생 지형에서 아군 추격대의 이동력과 치명타율이 크게 상승하며, 표식으로 지정한 적 지휘관을 집요하게 사냥합니다.",
            TraitPreviewEn = "Grants superior pursuit speed and critical strikes in wild terrain, relentlessly hunting marked enemy leaders.",
            StartingPowerKo = "사냥감 표식 (적 핵심 유닛 시야 공유 및 아군 공격 시 확정 치명타)",
            StartingPowerEn = "Hunter's Mark (Reveals an enemy target and guarantees critical damage from allied attacks)",
            IsUnlocked = true,
            Visibility = UnlockVisibility.ConditionVisible
        },
        new GodCatalogEntry
        {
            Id = "god_blood",
            DefaultOrder = 23,
            IconSymbol = "🩸",
            NameKo = "피의 신",
            NameEn = "God of the Blood",
            TraitPreviewKo = "전장의 유혈과 산 제물 공양을 통해 신성력을 폭발적으로 갈취하는 금기의 고위험·고보상 신격입니다.",
            TraitPreviewEn = "A forbidden high-risk divinity that drains explosive Divinity from battlefield bloodshed and living sacrifices.",
            StartingPowerKo = "혈제 (신도 일부를 제물로 바쳐 신성력 즉시 대량 회복 및 광전사 버프)",
            StartingPowerEn = "Blood Rite (Sacrifices followers to instantly restore massive Divinity and ignite berserk fury)",
            IsUnlocked = false,
            Visibility = UnlockVisibility.HiddenMystery,
            UnlockConditionKo = "해금 조건: ??? (해금 조건 비공개 — 희귀 신격)",
            UnlockConditionEn = "Unlock Condition: ??? (Hidden Rare Divinity)"
        },

        // ============================================================
        // D. 정신·사회·추상 (Mind, Society & Abstract Objects) — 10종
        // ============================================================
        new GodCatalogEntry
        {
            Id = "god_war",
            DefaultOrder = 24,
            IconSymbol = "⚔",
            NameKo = "전쟁의 신",
            NameEn = "God of the War",
            TraitPreviewKo = "전쟁을 수행할 때 신성력 수급량이 크게 증가하며, 전투 승리 시 추가 신성력과 정복 보너스를 획득합니다.",
            TraitPreviewEn = "Gains increased Divinity during wars and earns bonus Divinity and conquest rewards upon victorious battles.",
            StartingPowerKo = "전쟁 광풍 (아군 전 병력 공격력·돌격력 증폭 및 적군 사기 저하)",
            StartingPowerEn = "Tempest of War (Surges allied attack power and shatters enemy morale)",
            IsUnlocked = true,
            Visibility = UnlockVisibility.ConditionVisible
        },
        new GodCatalogEntry
        {
            Id = "god_wisdom",
            DefaultOrder = 25,
            IconSymbol = "🦉",
            NameKo = "지혜의 신",
            NameEn = "God of the Wisdom",
            TraitPreviewKo = "필멸자들에게 학문과 전략적 통찰을 깨우쳐 문명의 기술 연구 속도와 전술 방어 효율을 크게 앞당깁니다.",
            TraitPreviewEn = "Enlightens mortals with scholarship and strategic insight, accelerating research and tactical defense.",
            StartingPowerKo = "계시 (진행 중인 기술 연구 1종 즉시 완료 및 학자 신앙심 상승)",
            StartingPowerEn = "Divine Revelation (Instantly completes a current technology research and inspires scholars)",
            IsUnlocked = true,
            Visibility = UnlockVisibility.ConditionVisible
        },
        new GodCatalogEntry
        {
            Id = "god_law",
            DefaultOrder = 26,
            IconSymbol = "⚖",
            NameKo = "법의 신",
            NameEn = "God of the Law",
            TraitPreviewKo = "절대적인 신성 율법으로 제국의 질서를 세워 정복지의 반란, 부패, 이단 확산을 원천 차단합니다.",
            TraitPreviewEn = "Establishes absolute sacred law to eliminate rebellion, corruption, and heresy across conquered lands.",
            StartingPowerKo = "신성 율법 (영토 내 반란·이단 전파 면역 및 세금·생산 효율 고정)",
            StartingPowerEn = "Sacred Edict (Grants immunity to rebellion and heresy while stabilizing realm productivity)",
            IsUnlocked = false,
            Visibility = UnlockVisibility.ConditionVisible,
            UnlockConditionKo = "해금 조건: 한 판에서 신성 레벨 3 이상 달성",
            UnlockConditionEn = "Unlock Condition: Reach Divinity Level 3 in a single game"
        },
        new GodCatalogEntry
        {
            Id = "god_love",
            DefaultOrder = 27,
            IconSymbol = "♥",
            NameKo = "사랑의 신",
            NameEn = "God of the Love",
            TraitPreviewKo = "거부할 수 없는 매혹과 자비로 적대 세력의 신도와 경쟁 하위 신을 피 한 방울 흘리지 않고 전향·복속시킵니다.",
            TraitPreviewEn = "Turns rival followers and subordinate gods to your side without bloodshed through irresistible devotion.",
            StartingPowerKo = "매혹 (적 부대 또는 국경 도시의 신앙심을 매혹하여 아군으로 전향)",
            StartingPowerEn = "Divine Enchantment (Charms enemy troops or border cities into defecting to your faith)",
            IsUnlocked = false,
            Visibility = UnlockVisibility.ConditionVisible,
            UnlockConditionKo = "해금 조건: 경쟁 신의 항복을 받아 최고신(판테온 수장) 루트로 승리",
            UnlockConditionEn = "Unlock Condition: Accept a rival god's surrender and win via the Supreme God pantheon route"
        },
        new GodCatalogEntry
        {
            Id = "god_dream",
            DefaultOrder = 28,
            IconSymbol = "💤",
            NameKo = "꿈의 신",
            NameEn = "God of the Dream",
            TraitPreviewKo = "잠든 필멸자들의 무의식에 계시를 내려 국경 너머의 타종교 도시를 조용히 개종시키고 적군을 악몽에 빠뜨립니다.",
            TraitPreviewEn = "Whispers revelations into mortal dreams to quietly convert foreign cities and torment foes with nightmares.",
            StartingPowerKo = "꿈의 계시 (원거리 적 도시에 신앙 침투 및 수비 병력 수면·사기 저하)",
            StartingPowerEn = "Dream Revelation (Infiltrates foreign city faith through dreams and lulls defenders into slumber)",
            IsUnlocked = false,
            Visibility = UnlockVisibility.ConditionVisible,
            UnlockConditionKo = "해금 조건: 군사 교전 없이 순수 신앙 전파로 타 세력 도시 2곳 이상 개종",
            UnlockConditionEn = "Unlock Condition: Convert 2 or more foreign cities purely through faith influence without combat"
        },
        new GodCatalogEntry
        {
            Id = "god_fate",
            DefaultOrder = 29,
            IconSymbol = "☸",
            NameKo = "운명의 신",
            NameEn = "God of the Fate",
            TraitPreviewKo = "필멸자와 신들의 인과율을 직조하여 결정적인 전투나 시대 이벤트의 확률 판정을 반드시 유리한 결과로 고정합니다.",
            TraitPreviewEn = "Weaves the threads of causality to lock decisive combat and era event rolls into guaranteed triumph.",
            StartingPowerKo = "운명 직조 (지정 부대 또는 도시의 다음 전투·이벤트 판정을 확정 대성공으로 고정)",
            StartingPowerEn = "Weave of Destiny (Locks the next battle or event check of a target into a guaranteed critical success)",
            IsUnlocked = false,
            Visibility = UnlockVisibility.HiddenMystery,
            UnlockConditionKo = "해금 조건: ??? (해금 조건 비공개 — 희귀 신격)",
            UnlockConditionEn = "Unlock Condition: ??? (Hidden Rare Divinity)"
        },
        new GodCatalogEntry
        {
            Id = "god_time",
            DefaultOrder = 30,
            IconSymbol = "⏳",
            NameKo = "시간의 신",
            NameEn = "God of the Time",
            TraitPreviewKo = "시간의 흐름을 왜곡하여 아군에게 추가 행동 턴을 부여하거나, 피해 입은 아군 군단을 직전 턴 상태로 되돌립니다.",
            TraitPreviewEn = "Bends the flow of time to grant extra action turns or rewind battered allied legions to their prior state.",
            StartingPowerKo = "역행 (대상 아군 부대의 체력·위치를 1턴 전으로 복원하거나 재행동 부여)",
            StartingPowerEn = "Temporal Rewind (Restores an allied unit to its previous-turn state or grants an immediate extra action)",
            IsUnlocked = false,
            Visibility = UnlockVisibility.HiddenMystery,
            UnlockConditionKo = "해금 조건: ??? (해금 조건 비공개 — 희귀 신격)",
            UnlockConditionEn = "Unlock Condition: ??? (Hidden Rare Divinity)"
        },
        new GodCatalogEntry
        {
            Id = "god_chaos",
            DefaultOrder = 31,
            IconSymbol = "🌀",
            NameKo = "혼돈의 신",
            NameEn = "God of the Chaos",
            TraitPreviewKo = "질서와 법칙을 뒤흔들어 지형, 자원, 기적을 예측 불허의 형태로 변이시키고 혼란 속에서 폭발적인 권능을 발휘합니다.",
            TraitPreviewEn = "Shatters natural order to mutate terrain, resources, and miracles into unpredictable forms of raw power.",
            StartingPowerKo = "무작위 변이 (대상 권역의 지형·자원과 적 부대 상태를 무작위로 뒤섞음)",
            StartingPowerEn = "Chaotic Mutation (Randomly scrambles terrain, resources, and enemy unit states across a region)",
            IsUnlocked = false,
            Visibility = UnlockVisibility.HiddenMystery,
            UnlockConditionKo = "해금 조건: ??? (해금 조건 비공개 — 희귀 신격)",
            UnlockConditionEn = "Unlock Condition: ??? (Hidden Rare Divinity)"
        },
        new GodCatalogEntry
        {
            Id = "god_trickery",
            DefaultOrder = 32,
            IconSymbol = "🎭",
            NameKo = "속임수의 신",
            NameEn = "God of the Trickery",
            TraitPreviewKo = "거짓 기적과 환영으로 경쟁 신을 사칭해 적의 신앙심을 가로채고, 적대 동맹 사이에 불신과 내분을 조장합니다.",
            TraitPreviewEn = "Impersonates rival gods with false miracles to siphon their Faith and sow betrayal among enemy alliances.",
            StartingPowerKo = "가면 (경쟁 신의 성지에서 신성력을 훔치고 타 세력 간 외교 관계 이간질)",
            StartingPowerEn = "Mask of Deceit (Siphons Divinity from rival shrines and provokes conflict between enemy factions)",
            IsUnlocked = false,
            Visibility = UnlockVisibility.ConditionVisible,
            UnlockConditionKo = "해금 조건: 복속된 하위 신의 배신 반란을 진압하거나 역이용하여 승리",
            UnlockConditionEn = "Unlock Condition: Crush or exploit a subordinate god's betrayal and win the game"
        },
        new GodCatalogEntry
        {
            Id = "god_madness",
            DefaultOrder = 33,
            IconSymbol = "👁",
            NameKo = "광기의 신",
            NameEn = "God of the Madness",
            TraitPreviewKo = "필멸자의 이성을 붕괴시키는 심연의 속삭임으로 적 지휘관을 자멸하게 만들고, 아군을 고통을 모르는 광신도로 각성시킵니다.",
            TraitPreviewEn = "Shatters mortal sanity with abyssal whispers, driving enemy commanders to ruin while awakening fearless zealots.",
            StartingPowerKo = "광기의 속삭임 (적 부대끼리 자중지란 교전 유발 및 아군 광신 폭주)",
            StartingPowerEn = "Whisper of Madness (Forces enemy units to attack each other while driving allies into zealous frenzy)",
            IsUnlocked = false,
            Visibility = UnlockVisibility.HiddenMystery,
            UnlockConditionKo = "해금 조건: ??? (해금 조건 비공개 — 희귀 신격)",
            UnlockConditionEn = "Unlock Condition: ??? (Hidden Rare Divinity)"
        }
    ];

    /// <summary>
    /// 인간형·수인/조인/파충류·요정/지하/아인종·몬스터/인공체를 아우르는 전체 플레이어블 수호 종족 카탈로그(총 22종)를 생성합니다.
    /// </summary>
    public static List<SpeciesCatalogEntry> CreateDefaultSpeciesCatalog() =>
    [
        // ============================================================
        // A. 고전 & 신화 인간형 (Classic & Mythic Humanoids) — 5종
        // ============================================================
        new SpeciesCatalogEntry
        {
            Species = SpeciesType.Human,
            DefaultOrder = 1,
            IconSymbol = "🏛",
            NameKo = "인간",
            NameEn = "Humans",
            TraitPreviewKo = "모든 능력치가 균형 잡혀 있으며, 빠른 도시 확장과 외교·문화 발전에 능합니다.",
            TraitPreviewEn = "Well-balanced attributes with strong city expansion, diplomacy, and cultural growth.",
            SpecialtySummaryKo = "선호 지형: 평원·강 유역 / 특화: 인문·외교·균형 성장",
            SpecialtySummaryEn = "Preferred: Plains & Rivers / Specialty: Diplomacy & Balanced Growth",
            IsUnlocked = true,
            Visibility = UnlockVisibility.ConditionVisible
        },
        new SpeciesCatalogEntry
        {
            Species = SpeciesType.Elf,
            DefaultOrder = 2,
            IconSymbol = "🏹",
            NameKo = "엘프",
            NameEn = "Elves",
            TraitPreviewKo = "이동 속도와 원거리 전투력이 뛰어나며, 숲 지형에서 추가 신앙심과 자원을 얻습니다.",
            TraitPreviewEn = "Excels in movement speed and ranged combat, gaining bonus Faith and resources in Forests.",
            SpecialtySummaryKo = "선호 지형: 고대 숲 / 특화: 기동성·원거리·생태 마법",
            SpecialtySummaryEn = "Preferred: Ancient Forest / Specialty: Mobility, Ranged & Nature Magic",
            IsUnlocked = true,
            Visibility = UnlockVisibility.ConditionVisible
        },
        new SpeciesCatalogEntry
        {
            Species = SpeciesType.Dwarf,
            DefaultOrder = 3,
            IconSymbol = "⚒",
            NameKo = "드워프",
            NameEn = "Dwarves",
            TraitPreviewKo = "이동 속도가 느린 대신 체력과 방어력이 높으며, 언덕·광산 자원 생산력이 뛰어납니다.",
            TraitPreviewEn = "Slower movement speed, but boasts high health, defense, and superior hill/mine production.",
            SpecialtySummaryKo = "선호 지형: 언덕·산악 광산 / 특화: 중장갑 방어·기계공학·고생산력",
            SpecialtySummaryEn = "Preferred: Hills & Mines / Specialty: Heavy Defense & Engineering",
            IsUnlocked = true,
            Visibility = UnlockVisibility.ConditionVisible
        },
        new SpeciesCatalogEntry
        {
            Species = SpeciesType.DuskElf,
            DefaultOrder = 4,
            IconSymbol = "🗡",
            NameKo = "다크엘프",
            NameEn = "Dusk Elves",
            TraitPreviewKo = "은신과 암살, 독술에 특화되어 있으며 야간 및 지하·그늘 지형에서 치명적인 기습 공격력을 발휘합니다.",
            TraitPreviewEn = "Specialized in stealth, assassination, and poison craft, dealing lethal ambush damage at night and underground.",
            SpecialtySummaryKo = "선호 지형: 황혼 숲·지하 / 특화: 은신 기습·독술·암살",
            SpecialtySummaryEn = "Preferred: Dusk Forest & Underground / Specialty: Stealth Ambush & Poison",
            IsUnlocked = true,
            Visibility = UnlockVisibility.ConditionVisible
        },
        new SpeciesCatalogEntry
        {
            Species = SpeciesType.Nephilim,
            DefaultOrder = 5,
            IconSymbol = "👑",
            NameKo = "네필림",
            NameEn = "Nephilim",
            TraitPreviewKo = "신의 혈통을 이어받은 반신 귀족 종족으로, 인구수는 적지만 개개인이 영웅급 정예 전투력과 높은 신앙심을 발휘합니다.",
            TraitPreviewEn = "Demigod nobles carrying divine blood; few in number, yet each warrior wields hero-tier might and devotion.",
            SpecialtySummaryKo = "선호 지형: 성지·고원 / 특화: 소수 정예 반신 결전 병력",
            SpecialtySummaryEn = "Preferred: Sacred Ground & Highlands / Specialty: Elite Demigod Champions",
            IsUnlocked = false,
            Visibility = UnlockVisibility.HiddenMystery,
            UnlockConditionKo = "해금 조건: ??? (해금 조건 비공개 — 희귀 종족)",
            UnlockConditionEn = "Unlock Condition: ??? (Hidden Rare Species)"
        },

        // ============================================================
        // B. 수인 · 조인 · 파충류 (Beastfolk, Avian & Reptilian) — 6종
        // ============================================================
        new SpeciesCatalogEntry
        {
            Species = SpeciesType.Harpy,
            DefaultOrder = 6,
            IconSymbol = "🦅",
            NameKo = "하피",
            NameEn = "Harpies",
            TraitPreviewKo = "절벽과 고산 둥지 도시를 거점으로 삼으며, 지상 지형 제약을 무시하는 비행 기습과 빠른 약탈에 특화되어 있습니다.",
            TraitPreviewEn = "Nests atop cliffs and peaks, excelling at terrain-ignoring aerial raids and swift hit-and-run plundering.",
            SpecialtySummaryKo = "선호 지형: 절벽·산악 / 특화: 비행 기동·고지대 방어·약탈",
            SpecialtySummaryEn = "Preferred: Cliffs & Peaks / Specialty: Aerial Mobility & Raiding",
            IsUnlocked = true,
            Visibility = UnlockVisibility.ConditionVisible
        },
        new SpeciesCatalogEntry
        {
            Species = SpeciesType.Centaur,
            DefaultOrder = 7,
            IconSymbol = "🐎",
            NameKo = "켄타우로스",
            NameEn = "Centaurs",
            TraitPreviewKo = "드넓은 초원을 누비는 반인반마 기마 유목 문명으로, 평원 기동력과 원거리 기마 궁술이 전종족 중 가장 뛰어납니다.",
            TraitPreviewEn = "Nomadic horse-archers dominating open steppes with unmatched plains mobility and mobile ranged warfare.",
            SpecialtySummaryKo = "선호 지형: 대초원·평원 / 특화: 초고속 기마 궁병·유목 확장",
            SpecialtySummaryEn = "Preferred: Steppes & Plains / Specialty: Mounted Archery & Nomadic Speed",
            IsUnlocked = true,
            Visibility = UnlockVisibility.ConditionVisible
        },
        new SpeciesCatalogEntry
        {
            Species = SpeciesType.Minotaur,
            DefaultOrder = 8,
            IconSymbol = "🐂",
            NameKo = "미노타우로스",
            NameEn = "Minotaurs",
            TraitPreviewKo = "난공불락의 미궁 요새를 구축하며, 한번 가속이 붙으면 적의 방어 진형을 단숨에 분쇄하는 돌격 중보병을 운용합니다.",
            TraitPreviewEn = "Constructs impregnable labyrinth fortresses and fields heavy shock infantry that shatter enemy lines on charge.",
            SpecialtySummaryKo = "선호 지형: 협곡·미궁 요새 / 특화: 충격 돌격전·요새 방어",
            SpecialtySummaryEn = "Preferred: Canyons & Labyrinths / Specialty: Shock Charge & Fortress Defense",
            IsUnlocked = false,
            Visibility = UnlockVisibility.ConditionVisible,
            UnlockConditionKo = "해금 조건: 한 판에서 적의 공성 공격을 5회 이상 방어 성공",
            UnlockConditionEn = "Unlock Condition: Successfully defend against 5 or more enemy sieges in a single game"
        },
        new SpeciesCatalogEntry
        {
            Species = SpeciesType.Lizardfolk,
            DefaultOrder = 9,
            IconSymbol = "🦎",
            NameKo = "리자드맨",
            NameEn = "Lizardfolk",
            TraitPreviewKo = "밀림과 습지의 고대 피라미드 신정 국가로, 재생력이 뛰어나며 독창병과 거대 파충류 기수를 앞세운 지구전에 강합니다.",
            TraitPreviewEn = "Jungle pyramid theocracy with natural regeneration, fielding poison-spear warriors and giant reptile riders.",
            SpecialtySummaryKo = "선호 지형: 습지·밀림 / 특화: 체력 재생·수륙 거점 방어·공룡 기수",
            SpecialtySummaryEn = "Preferred: Marsh & Jungle / Specialty: Regeneration & Reptile Riders",
            IsUnlocked = true,
            Visibility = UnlockVisibility.ConditionVisible
        },
        new SpeciesCatalogEntry
        {
            Species = SpeciesType.Naga,
            DefaultOrder = 10,
            IconSymbol = "🐍",
            NameKo = "나가",
            NameEn = "Nagas",
            TraitPreviewKo = "강과 해안을 동시에 영토로 삼는 수륙양용 뱀 인간 왕국으로, 수로 마법과 보석 세공·비술 연구에 능합니다.",
            TraitPreviewEn = "Amphibious serpent-folk ruling rivers and coasts alike, adept in hydro-sorcery and arcane gemcraft.",
            SpecialtySummaryKo = "선호 지형: 강 삼각주·해안 / 특화: 수륙양용 기동·비술 마법",
            SpecialtySummaryEn = "Preferred: River Deltas & Coasts / Specialty: Amphibious Warfare & Sorcery",
            IsUnlocked = false,
            Visibility = UnlockVisibility.ConditionVisible,
            UnlockConditionKo = "해금 조건: 바다의 신 또는 강의 신으로 한 판 승리",
            UnlockConditionEn = "Unlock Condition: Win a game as the God of the Sea or God of the River"
        },
        new SpeciesCatalogEntry
        {
            Species = SpeciesType.Foxfolk,
            DefaultOrder = 11,
            IconSymbol = "🦊",
            NameKo = "호인",
            NameEn = "Foxfolk",
            TraitPreviewKo = "둔갑술과 환영 마법에 능한 신비로운 여우 수인 문명으로, 첩보전·외교 교란과 높은 신앙 수련 효율을 자랑합니다.",
            TraitPreviewEn = "Mystical fox-folk masters of illusion and shapeshifting, excelling in espionage and spiritual cultivation.",
            SpecialtySummaryKo = "선호 지형: 안개 숲·구릉 / 특화: 환영 첩보전·고효율 신성력 수련",
            SpecialtySummaryEn = "Preferred: Mist Forests & Hills / Specialty: Illusion Espionage & Faith Mastery",
            IsUnlocked = false,
            Visibility = UnlockVisibility.ConditionVisible,
            UnlockConditionKo = "해금 조건: 속임수의 신 또는 꿈의 신 해금 후 1회 이상 플레이",
            UnlockConditionEn = "Unlock Condition: Unlock and play as the God of Trickery or God of Dream"
        },

        // ============================================================
        // C. 요정 · 지하 · 아인종 (Fae, Subterranean & Demi-human) — 6종
        // ============================================================
        new SpeciesCatalogEntry
        {
            Species = SpeciesType.Goblin,
            DefaultOrder = 12,
            IconSymbol = "💣",
            NameKo = "고블린",
            NameEn = "Goblins",
            TraitPreviewKo = "개별 전투력은 낮지만 초고속 인구 번식과 화약·고철 자폭 공병을 앞세운 인해전술 물량전에 특화되어 있습니다.",
            TraitPreviewEn = "Low individual strength, but explosive population growth and scrap-powder sappers enable relentless swarm tactics.",
            SpecialtySummaryKo = "선호 지형: 전 지형 적응 / 특화: 폭발적 인해전술·화약 연금술",
            SpecialtySummaryEn = "Preferred: All Terrains / Specialty: Rapid Swarm & Explosive Alchemy",
            IsUnlocked = true,
            Visibility = UnlockVisibility.ConditionVisible
        },
        new SpeciesCatalogEntry
        {
            Species = SpeciesType.Kobold,
            DefaultOrder = 13,
            IconSymbol = "⛏",
            NameKo = "코볼트",
            NameEn = "Kobolds",
            TraitPreviewKo = "지하 광맥 굴착과 금화 채굴 속도가 매우 빠르며, 영토 곳곳에 정교한 함정 방어망을 설치해 침입자를 격퇴합니다.",
            TraitPreviewEn = "Digs underground veins at breakneck speed and fortifies territory with intricate networks of lethal traps.",
            SpecialtySummaryKo = "선호 지형: 지하 동굴·광산 / 특화: 고속 광물 채굴·함정 방어 공학",
            SpecialtySummaryEn = "Preferred: Caverns & Mines / Specialty: Rapid Mining & Trap Engineering",
            IsUnlocked = false,
            Visibility = UnlockVisibility.ConditionVisible,
            UnlockConditionKo = "해금 조건: 한 판에서 광산 시설 6개 이상 건설",
            UnlockConditionEn = "Unlock Condition: Construct 6 or more mine facilities in a single game"
        },
        new SpeciesCatalogEntry
        {
            Species = SpeciesType.Orc,
            DefaultOrder = 14,
            IconSymbol = "🪓",
            NameKo = "오크",
            NameEn = "Orcs",
            TraitPreviewKo = "전사의 명예와 정복을 숭상하는 부족 연맹으로, 근접 공격력이 높은 광전사와 늑대 기수가 야전을 압도합니다.",
            TraitPreviewEn = "Warrior clans honoring conquest, dominating open battles with fierce berserkers and dire-wolf riders.",
            SpecialtySummaryKo = "선호 지형: 황무지·초원 / 특화: 근접 백병전·전투 승리 시 사기 폭발",
            SpecialtySummaryEn = "Preferred: Badlands & Steppes / Specialty: Fierce Melee & Battle Momentum",
            IsUnlocked = true,
            Visibility = UnlockVisibility.ConditionVisible
        },
        new SpeciesCatalogEntry
        {
            Species = SpeciesType.Arachne,
            DefaultOrder = 15,
            IconSymbol = "🕷",
            NameKo = "아라크네",
            NameEn = "Arachne",
            TraitPreviewKo = "거미줄 방어망으로 침입자의 기동을 묶어버리며, 치명적인 맹독 연금술과 비단 교역품을 생산하는 반인반거미 종족입니다.",
            TraitPreviewEn = "Half-spider weavers who snare invaders in web fortifications while crafting lethal venoms and prized silk.",
            SpecialtySummaryKo = "선호 지형: 어두운 숲·협곡 / 특화: 거미줄 이동 속박·맹독 연금술",
            SpecialtySummaryEn = "Preferred: Dark Woods & Gorges / Specialty: Web Snaring & Venom Craft",
            IsUnlocked = false,
            Visibility = UnlockVisibility.ConditionVisible,
            UnlockConditionKo = "해금 조건: 베틀의 신 또는 사냥의 신으로 한 판 승리",
            UnlockConditionEn = "Unlock Condition: Win a game as the God of the Loom or God of the Hunt"
        },
        new SpeciesCatalogEntry
        {
            Species = SpeciesType.Triton,
            DefaultOrder = 16,
            IconSymbol = "🔱",
            NameKo = "트리톤",
            NameEn = "Tritons",
            TraitPreviewKo = "심해와 연안 타일을 영토로 삼는 해양 어인 문명으로, 해류 마법과 바다 괴수 길들이기로 해상권을 완벽히 장악합니다.",
            TraitPreviewEn = "Oceanic merfolk building coastal and deep-sea cities, mastering tidal magic and taming sea leviathans.",
            SpecialtySummaryKo = "선호 지형: 바다·연안 / 특화: 해양 도시 건설·해상 절대 패권",
            SpecialtySummaryEn = "Preferred: Ocean & Coasts / Specialty: Aquatic Cities & Naval Supremacy",
            IsUnlocked = false,
            Visibility = UnlockVisibility.ConditionVisible,
            UnlockConditionKo = "해금 조건: 해안 및 해양 타일을 15개 이상 영토로 확보",
            UnlockConditionEn = "Unlock Condition: Claim 15 or more coastal and ocean tiles within your territory"
        },
        new SpeciesCatalogEntry
        {
            Species = SpeciesType.Fae,
            DefaultOrder = 17,
            IconSymbol = "🦋",
            NameKo = "페이",
            NameEn = "The Fae",
            TraitPreviewKo = "인구수는 적지만 자연과 일체화된 고위 환술과 맹약 마법을 다루며, 숲과 성지 타일에서 높은 신성력을 수급합니다.",
            TraitPreviewEn = "Small in population yet attuned to high illusion and pact magic, generating rich Divinity from forests and shrines.",
            SpecialtySummaryKo = "선호 지형: 성지·요정 숲 / 특화: 고신앙심·환술 결계·신성력 고속 충전",
            SpecialtySummaryEn = "Preferred: Sacred Groves / Specialty: High Faith & Illusion Barriers",
            IsUnlocked = false,
            Visibility = UnlockVisibility.ConditionVisible,
            UnlockConditionKo = "해금 조건: 한 판에서 성지 타일 3곳 이상을 정화 및 수호하여 승리",
            UnlockConditionEn = "Unlock Condition: Sanctify and hold 3 or more Sacred tiles to victory"
        },

        // ============================================================
        // D. 몬스터 · 이형 · 인공체 (Monstrous, Elemental & Constructs) — 5종
        // ============================================================
        new SpeciesCatalogEntry
        {
            Species = SpeciesType.Golem,
            DefaultOrder = 18,
            IconSymbol = "🗿",
            NameKo = "골렘",
            NameEn = "Golems",
            TraitPreviewKo = "자연 번식 대신 광석과 신성력으로 병력과 시민을 직접 주조하며, 압도적인 방어력과 역병·공포 완전 면역을 지닙니다.",
            TraitPreviewEn = "Forged from ore and Divinity rather than born, boasting unmatched armor and total immunity to plague and fear.",
            SpecialtySummaryKo = "선호 지형: 광산·암석 지대 / 특화: 광물 주조 인구·상태이상 면역 중장갑",
            SpecialtySummaryEn = "Preferred: Mines & Crags / Specialty: Forged Population & Status Immunity",
            IsUnlocked = false,
            Visibility = UnlockVisibility.ConditionVisible,
            UnlockConditionKo = "해금 조건: 대장간의 신 또는 대지의 신으로 신성 레벨 4 달성",
            UnlockConditionEn = "Unlock Condition: Reach Divinity Level 4 as the God of the Forge or God of the Earth"
        },
        new SpeciesCatalogEntry
        {
            Species = SpeciesType.Revenant,
            DefaultOrder = 19,
            IconSymbol = "⚰",
            NameKo = "망자족",
            NameEn = "The Revenants",
            TraitPreviewKo = "식량을 전혀 소모하지 않는 불사의 해골·미라 문명으로, 사기가 꺾이지 않으며 전사자를 다시 병력으로 충원합니다.",
            TraitPreviewEn = "Undying skeleton and mummy dynasties that consume zero food, never rout, and replenish ranks from the fallen.",
            SpecialtySummaryKo = "선호 지형: 사막·고대 묘지 / 특화: 식량 무소모·사기 불멸·전사자 부활",
            SpecialtySummaryEn = "Preferred: Deserts & Tombs / Specialty: Zero Food Upkeep & Undying Legions",
            IsUnlocked = false,
            Visibility = UnlockVisibility.ConditionVisible,
            UnlockConditionKo = "해금 조건: 죽음의 신으로 한 판 승리",
            UnlockConditionEn = "Unlock Condition: Win a game as the God of the Death"
        },
        new SpeciesCatalogEntry
        {
            Species = SpeciesType.Djinn,
            DefaultOrder = 20,
            IconSymbol = "🔥",
            NameKo = "진",
            NameEn = "The Djinn",
            TraitPreviewKo = "사막과 화산의 마력이 응축된 정령 귀족 문명으로, 병력 수는 극소수이나 강력한 원소 마법과 소원 계약을 행사합니다.",
            TraitPreviewEn = "Elemental nobility born of desert fire and wind; few in number, yet commanding devastating elemental sorcery.",
            SpecialtySummaryKo = "선호 지형: 사막 오아시스·화산 / 특화: 원소 마법 폭격·마나 공명",
            SpecialtySummaryEn = "Preferred: Deserts & Volcanoes / Specialty: Elemental Sorcery & Mana Resonance",
            IsUnlocked = false,
            Visibility = UnlockVisibility.HiddenMystery,
            UnlockConditionKo = "해금 조건: ??? (해금 조건 비공개 — 희귀 종족)",
            UnlockConditionEn = "Unlock Condition: ??? (Hidden Rare Species)"
        },
        new SpeciesCatalogEntry
        {
            Species = SpeciesType.Jotnar,
            DefaultOrder = 21,
            IconSymbol = "🏔",
            NameKo = "거인족",
            NameEn = "Jötnar",
            TraitPreviewKo = "타일을 압도하는 초대형 거인 전사들을 운용하며, 바위를 투척하는 공성전과 산악·설원 지형에서 절대적인 위력을 발휘합니다.",
            TraitPreviewEn = "Commands colossal titan warriors who hurl boulders in sieges and dominate mountain and tundra battlefields.",
            SpecialtySummaryKo = "선호 지형: 만년설 산맥·툰드라 / 특화: 초대형 단일 거인 유닛·바위 투척 공성",
            SpecialtySummaryEn = "Preferred: Frozen Peaks & Tundra / Specialty: Colossal Titan Units & Siege Hurling",
            IsUnlocked = false,
            Visibility = UnlockVisibility.HiddenMystery,
            UnlockConditionKo = "해금 조건: ??? (해금 조건 비공개 — 희귀 종족)",
            UnlockConditionEn = "Unlock Condition: ??? (Hidden Rare Species)"
        },
        new SpeciesCatalogEntry
        {
            Species = SpeciesType.Myconid,
            DefaultOrder = 22,
            IconSymbol = "🍄",
            NameKo = "균인족",
            NameEn = "Myconids",
            TraitPreviewKo = "보이지 않는 포자 네트워크로 주변 타일을 서서히 균사체 영토로 잠식하며, 쓰러진 적을 포자 숙주로 감염시키는 군체 문명입니다.",
            TraitPreviewEn = "A hive-mind civilization that terraforms tiles with mycelium networks and infects fallen foes as spore hosts.",
            SpecialtySummaryKo = "선호 지형: 지하 균사 숲·습지 / 특화: 포자 영토 잠식·군체 의식 공유",
            SpecialtySummaryEn = "Preferred: Mycelium Caverns & Swamps / Specialty: Spore Terraforming & Hive Mind",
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
