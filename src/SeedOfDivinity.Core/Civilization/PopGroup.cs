namespace SeedOfDivinity.Core.Civilization;

/// <summary>
/// 게임에 등장하는 다종족 유형을 정의합니다. 각 종족은 고유한 기술·문화 발전 트리를 가집니다.
/// </summary>
public enum SpeciesType
{
    /// <summary>인간 (표준 문명, 인본주의/르네상스)</summary>
    Human = 0,
    /// <summary>엘프 (자연공학, 생태 마법)</summary>
    Elf = 1,
    /// <summary>드워프 (기계공학, 증기기관/자동화)</summary>
    Dwarf = 2,
    /// <summary>고블린 (연금술, 군집 확장)</summary>
    Goblin = 3,
    /// <summary>천공족 (성지 수호, 고신앙심 신성력 수급)</summary>
    Celestial = 4,
    /// <summary>네필림 (고대 반신 거인족, 압도적 단일 전투 및 공성)</summary>
    Nephilim = 5
}

/// <summary>
/// 정복(타 신 살해) 또는 복속(항복 수락)한 이종족 문명에 대한 통치 정책입니다.
/// </summary>
public enum GovernancePolicy
{
    /// <summary>주류 종족 (기본 통치 대상)</summary>
    Primary = 0,
    /// <summary>유화(포용) 정책: 피정복 종족 역량 100% 활용, 단 기존 주류 국민의 불만 및 내정 혼란 증가</summary>
    Conciliation = 1,
    /// <summary>차별(억압) 정책: 기존 국민 불만 억제, 단 피정복 종족 전투력 감소 및 반란·하위 신 배신 확률 증가</summary>
    Discrimination = 2
}

/// <summary>
/// 도시 내부의 종족별 인구 집단(PopGroup)을 나타냅니다.
/// 다종족 정복/복속 및 유화/차별 정책에 따른 반란·원한·신앙심을 계산하는 기본 단위입니다.
/// </summary>
public sealed class PopGroup
{
    /// <summary>인구 집단의 종족</summary>
    public SpeciesType Species { get; }

    /// <summary>원래 섬기던 출신 신의 ID</summary>
    public int OriginalGodId { get; }

    /// <summary>신도(인구) 수</summary>
    public int Population { get; set; }

    /// <summary>현재 적용 중인 통치 정책</summary>
    public GovernancePolicy Policy { get; set; }

    /// <summary>신앙심 수준 (0 ~ 1000, 천분율 정수)</summary>
    public int FaithLevel { get; set; } = 500;

    /// <summary>불만 및 종교적 원한 수치 (0 ~ 1000, 정복 살해 또는 차별 정책 시 상승)</summary>
    public int UnrestScore { get; set; }

    /// <summary>인구 집단을 생성합니다.</summary>
    public PopGroup(SpeciesType species, int originalGodId, int population, GovernancePolicy policy = GovernancePolicy.Primary)
    {
        Species = species;
        OriginalGodId = originalGodId;
        Population = Math.Max(0, population);
        Policy = policy;
    }
}
