using System;

namespace SeedOfDivinity.Core.Map;

/// <summary>
/// 멀티 레이어 월드의 공간 층 유형을 정의합니다.
/// </summary>
public enum MapLayerType : byte
{
    /// <summary>대륙·해양·산맥·기후대가 펼쳐지는 기본 지상층</summary>
    Surface = 0,

    /// <summary>출입구 1개로 진입하는 독립 소규모 포켓 던전형 동굴층</summary>
    EventCave = 1,

    /// <summary>복수의 출입구가 각 구역과 연결되는 중·대규모 생태 거주지형 동굴층</summary>
    HabitatCave = 2,

    /// <summary>지상층과 동일한 규모로 펼쳐지는 심층 지하세계 층</summary>
    Underground = 3
}

/// <summary>
/// 단일 층(지상:0, 지하:0) 및 복수의 동굴 인스턴스를 고유하게 식별하는 값 타입 키입니다.
/// 결정론적 순회를 위해 층 유형과 인스턴스 번호 오름차순 비교를 지원합니다.
/// </summary>
/// <param name="Type">공간 층 유형</param>
/// <param name="InstanceIndex">동일 층 유형 내 인스턴스 번호 (0부터 시작)</param>
public readonly record struct MapLayerId(MapLayerType Type, int InstanceIndex) : IComparable<MapLayerId>
{
    /// <summary>기본 지상층 식별자 (Surface:0)</summary>
    public static MapLayerId Surface => new(MapLayerType.Surface, 0);

    /// <summary>기본 지하층 식별자 (Underground:0)</summary>
    public static MapLayerId Underground => new(MapLayerType.Underground, 0);

    /// <summary>지정된 인덱스의 이벤트형 동굴 식별자를 생성합니다.</summary>
    public static MapLayerId CreateEventCave(int instanceIndex) => new(MapLayerType.EventCave, instanceIndex);

    /// <summary>지정된 인덱스의 거주지형 동굴 식별자를 생성합니다.</summary>
    public static MapLayerId CreateHabitatCave(int instanceIndex) => new(MapLayerType.HabitatCave, instanceIndex);

    /// <summary>동굴 또는 지하 계열 층인지 여부를 반환합니다.</summary>
    public bool IsSubterranean => Type != MapLayerType.Surface;

    /// <summary>결정론적 정렬을 위한 층 식별자 비교를 수행합니다.</summary>
    public int CompareTo(MapLayerId other)
    {
        int typeComparison = ((byte)Type).CompareTo((byte)other.Type);
        return typeComparison != 0 ? typeComparison : InstanceIndex.CompareTo(other.InstanceIndex);
    }

    /// <summary>디버깅 및 로그용 문자열 표현을 반환합니다.</summary>
    public override string ToString() => $"{Type}:{InstanceIndex}";
}

/// <summary>
/// 타일 바닥을 구성하는 필수 기본 지형 17종(지상 15종 + 동굴·지하 2종)을 정의합니다.
/// </summary>
public enum BaseTerrainType : byte
{
    /// <summary>초원 (평지, 식량 및 기마 기동 표준 지형)</summary>
    Grassland = 0,

    /// <summary>언덕 (구릉, 광물 및 방어 보정)</summary>
    Hills = 1,

    /// <summary>산 (고산, 풍부한 광물 및 천연 방벽)</summary>
    Mountain = 2,

    /// <summary>절벽/협곡 (험지, 협소 길목 방어 및 비행 거점)</summary>
    CliffsAndCanyon = 3,

    /// <summary>숲 (수림, 목재·식량 및 은폐 방어)</summary>
    Forest = 4,

    /// <summary>밀림/정글 (열대림, 경미한 환경 적대 및 약초·목재 산출)</summary>
    Jungle = 5,

    /// <summary>습지/늪 (저습지, 환경 적대 및 약초·포자 산출)</summary>
    Swamp = 6,

    /// <summary>강 (내륙 하천, 비옥한 유역 식량 및 수운 교역 금화)</summary>
    River = 7,

    /// <summary>호수 (내륙 담수호, 담수어 식량 및 정화수 신앙)</summary>
    Lake = 8,

    /// <summary>해안 - 얕은 바다 (연안 어장 및 해상 교역 항구 입지)</summary>
    Coast = 9,

    /// <summary>바다 - 깊은 바다 (심해, 육상 병력 환경 적대 및 트리톤 해저 영토)</summary>
    DeepOcean = 10,

    /// <summary>사막 (건조대, 환경 적대 및 대상로 금화·열기 마나)</summary>
    Desert = 11,

    /// <summary>황무지/바위산 (건조 암석지, 노천 광물 및 야전 전장)</summary>
    Badlands = 12,

    /// <summary>설원/툰드라 (한대, 혹한 환경 적대 및 빙결 광물·수렵)</summary>
    Snowfield = 13,

    /// <summary>화산 (극한 화염 지대, 최고급 광물 및 화염 마나 정수)</summary>
    Volcano = 14,

    /// <summary>동굴 바닥 (지하 광장, 지하 도시 및 거점 건설 가능 공동)</summary>
    CavernFloor = 15,

    /// <summary>통로 (지하 회랑, 공동을 잇는 협소 터널 및 함정·매복 거점)</summary>
    SubterraneanPassage = 16
}

/// <summary>
/// 기본 지형 화이트리스트를 통과해 배치되는 논리적 매장 자원 산출지 10종을 정의합니다.
/// </summary>
public enum ResourceDepositType : byte
{
    /// <summary>추가 매장 자원 없음</summary>
    None = 0,

    /// <summary>비옥한 곡창지 (초원·강 유역 전용, 식량 대량)</summary>
    FertileFarmland = 1,

    /// <summary>야생 목초지 / 사냥터 (초원·숲·언덕·설원, 식량 및 모피 금화)</summary>
    RichHuntingGrounds = 2,

    /// <summary>오아시스 (사막 전용, 식량·대상로 금화·마나)</summary>
    Oasis = 3,

    /// <summary>고목 삼림지 (숲·밀림 전용, 목재 대량)</summary>
    PrimevalTimberland = 4,

    /// <summary>약초 · 독초 군락 (밀림·습지·숲·발광 버섯림, 의약 식량·마나)</summary>
    MedicinalAndVenomFlora = 5,

    /// <summary>철 · 구리 광맥 (언덕·산·황무지·절벽·동굴 바닥, 광물 대량)</summary>
    IronAndCopperVein = 6,

    /// <summary>금광 · 보석 광상 (산·언덕·사막·황무지·동굴 바닥·화산, 금화 대량)</summary>
    GoldAndGemDeposit = 7,

    /// <summary>해안 염전 / 산호 진주층 (해안 전용, 금화 및 식량 보존)</summary>
    SaltPanAndPearlReef = 8,

    /// <summary>풍어장 / 거대 어군 (해안·심해·호수·강 전용, 식량 대량)</summary>
    AbundantFishery = 9,

    /// <summary>미스릴 · 성은 광맥 (고산·화산·지하 동굴 바닥, 최고급 광물·신앙·마나)</summary>
    MithrilAndStarSilverVein = 10
}

/// <summary>
/// 거점 점유형 판타지 지형(8종), 유물 발굴형(5종), 동굴·지하 전용 특성(10종), 층간 출입구(3종)를 통합 정의합니다.
/// </summary>
public enum SpecialFeatureType : byte
{
    /// <summary>특수 지형 없음</summary>
    None = 0,

    // --- 1. 거점 점유형 판타지 특수 지형 (8종) ---

    /// <summary>성지 (성소 건설 시 신앙심 대폭 증가 및 신성력 회복 가속)</summary>
    SacredGround = 1,

    /// <summary>마나 광맥 / 용맥 (마나 대량 산출 및 권능 비용 경감)</summary>
    ManaLeyline = 2,

    /// <summary>세계수 숲 (월드당 0~1개 극희귀, 식량·목재·신앙심 복합 대량 산출)</summary>
    WorldTreeGrove = 3,

    /// <summary>부유석 고원 / 천공 제단 (시야 확대, 비행 생산 및 최대 신성력 보너스)</summary>
    FloatingMonolith = 4,

    /// <summary>신들의 고대 전장 (병력 경험치 증가 및 잔류 신성력 흡수)</summary>
    FieldOfFallenGods = 5,

    /// <summary>영원빙하 성채터 (설원·산 전용, 공성 방어 극대화 및 빙결 마나)</summary>
    EternalGlacierCitadel = 6,

    /// <summary>신기루 궁전터 (사막 전용, 교역 금화 급증 및 환영·첩보 보너스)</summary>
    MirageOasisPalace = 7,

    /// <summary>심해 해구 신전 (깊은 바다 전용, 해상 권능 및 신앙·마나 산출)</summary>
    AbyssalTrenchShrine = 8,

    // --- 2. 발굴 · 클리어형 특수 지형 (5종) ---

    /// <summary>고대 신전 폐허 (클리어 시 성물 1회 확정 획득)</summary>
    AncientTempleRuins = 9,

    /// <summary>봉인된 신물 제단 (클리어 시 상대 신 원거리 타격용 신물 확정 획득)</summary>
    SealedRegaliaAltar = 10,

    /// <summary>고대 왕가의 피라미드 / 능묘 (클리어 시 통치·군단 유물 확정 획득)</summary>
    RoyalNecropolis = 11,

    /// <summary>추락한 별의 분화구 (클리어 시 전설 유물·신물 재료 및 운철 광맥)</summary>
    FallenStarCrater = 12,

    /// <summary>고룡의 둥지 (고룡 토벌 시 최상급 유물 및 대량 금화 획득)</summary>
    ElderDragonsLair = 13,

    // --- 3. 동굴 · 지하 전용 지리 및 판타지 특성 (10종) ---

    /// <summary>견고한 암반벽 (기본 통과 불가 장애물, 굴착 시 통로 전환 및 광물 획득)</summary>
    SolidBedrock = 14,

    /// <summary>거대 발광 버섯림 (지하 식량 및 경화 균목 목재 대체 공급)</summary>
    BioluminescentMushroomGrove = 15,

    /// <summary>지하 수맥 / 암흑호 (지하 담수 식량·정화수·사금 공급)</summary>
    SubterraneanRiver = 16,

    /// <summary>종유석 미궁 (기병·비행 제한 및 매복·방어 극대화 천연 요새)</summary>
    StalactiteLabyrinth = 17,

    /// <summary>심연 균열 (지하 절벽, 비행 또는 다리 가설 전 지상 통과 불가 및 심연 마나)</summary>
    AbyssalChasm = 18,

    /// <summary>지하 용암류 / 마그마 핵 (화상 환경 적대 및 희귀 금속·마나 제련 입지)</summary>
    MagmaVein = 19,

    /// <summary>공명 수정 동굴 (보석 금화 및 마나 대량 산출)</summary>
    ResonantCrystalCavern = 20,

    /// <summary>거미줄 군락지 (비친화 종족 이동 속박 및 비단 교역 금화·맹독)</summary>
    AncientWebWarren = 21,

    /// <summary>고대 지저 유적 (동굴 바닥 발굴형 특수 지형, 유물·성물 1회 확정 획득)</summary>
    SunkenSubterraneanRuin = 22,

    /// <summary>대지의 심장 - 지맥 결절점 (지하 극희귀 거점, 광물·마나·최대 신성력 보너스)</summary>
    HeartOfTheEarth = 23,

    // --- 4. 층간 이동 출입구 특수 지형 (3종) ---

    /// <summary>동굴 출입구 - 이벤트형 (독립 소규모 이벤트 동굴과 1:1 연결)</summary>
    CaveEntranceEvent = 24,

    /// <summary>동굴 출입구 - 거주지형 (대규모 거주지형 동굴의 지정 구역과 연결)</summary>
    CaveEntranceHabitat = 25,

    /// <summary>지하 출입구 (지상층과 지하층의 대응 좌표를 양방향 연결)</summary>
    UndergroundEntrance = 26
}

/// <summary>
/// 타일의 런타임 변이 상태(유적 발굴 완료, 암반 굴착 완료, 균사체 감염 등)를 비트 플래그로 기록합니다.
/// </summary>
[Flags]
public enum TileCellFlags : byte
{
    /// <summary>특수 상태 플래그 없음</summary>
    None = 0,

    /// <summary>발굴·클리어형 특수 지형의 1회 보상이 이미 회수된 상태</summary>
    FeatureCleared = 1 << 0,

    /// <summary>견고한 암반벽이 굴착되어 통행 가능해진 상태</summary>
    BedrockExcavated = 1 << 1,

    /// <summary>균인족 포자 네트워크에 의해 균사체 지형으로 테라포밍된 상태</summary>
    MyceliumInfected = 1 << 2
}

/// <summary>
/// 특정 수호 종족 관점에서의 타일 지형 상성 분류입니다.
/// </summary>
public enum TerrainAffinityType : byte
{
    /// <summary>중립 지형 (보너스 및 상성 패널티 없음)</summary>
    Neutral = 0,

    /// <summary>우호 지형 (시작 9×9 내 50% 이상 보장, 산출·전투 보너스 및 환경 적대 100% 면역)</summary>
    Friendly = 1,

    /// <summary>적대 지형 (환경 자체 극한 패널티 또는 종족 개별 생태 상극 패널티)</summary>
    Hostile = 2
}
