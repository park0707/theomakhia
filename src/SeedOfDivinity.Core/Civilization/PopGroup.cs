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
    /// <summary>천공족 (성지 수호, 레거시 호환)</summary>
    Celestial = 4,
    /// <summary>네필림 (신의 혈통을 이은 반신 귀족)</summary>
    Nephilim = 5,
    /// <summary>다크엘프 (황혼·지하의 은신 암살 및 독술 문명)</summary>
    DuskElf = 6,
    /// <summary>하피 (절벽 둥지 기반의 비행 기습·약탈 종족)</summary>
    Harpy = 7,
    /// <summary>켄타우로스 (초원을 누비는 기마 궁수 유목 문명)</summary>
    Centaur = 8,
    /// <summary>미노타우로스 (미궁 요새를 구축하는 중장갑 돌격 전사 종족)</summary>
    Minotaur = 9,
    /// <summary>리자드맨 (밀림·습지의 파충류 신정 국가)</summary>
    Lizardfolk = 10,
    /// <summary>나가 (강과 해안을 지배하는 수륙양용 뱀 인간 왕국)</summary>
    Naga = 11,
    /// <summary>호인 (둔갑술과 환영 마법에 능한 여우 수인 문명)</summary>
    Foxfolk = 12,
    /// <summary>코볼트 (지하 광맥 굴착과 함정 공학에 특화된 소형 파충류)</summary>
    Kobold = 13,
    /// <summary>오크 (전사의 명예와 정복을 숭상하는 부족 연맹)</summary>
    Orc = 14,
    /// <summary>아라크네 (거미줄 성벽과 독 연금술을 다루는 반인반거미 종족)</summary>
    Arachne = 15,
    /// <summary>트리톤 (바다와 해안 타일을 지배하는 해양 어인 종족)</summary>
    Triton = 16,
    /// <summary>페이 (환술과 맹약 마법을 다루는 고대 숲의 요정족)</summary>
    Fae = 17,
    /// <summary>골렘 (광물 자원으로 주조되는 불사신 청동·석조 자동인형)</summary>
    Golem = 18,
    /// <summary>망자족 (식량을 소모하지 않는 불사의 해골·미라 군단)</summary>
    Revenant = 19,
    /// <summary>진 (사막과 화산의 정수가 응축된 원소 정령 귀족)</summary>
    Djinn = 20,
    /// <summary>거인족 (산맥을 깎아 성채를 짓는 태고의 거인 후예)</summary>
    Jotnar = 21,
    /// <summary>균인족 (포자 네트워크로 영토를 잠식하는 버섯 군체 의식 문명)</summary>
    Myconid = 22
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
