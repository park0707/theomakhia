using System;
using System.Collections.Generic;
using System.Linq;
using SeedOfDivinity.Core.Civilization;

namespace SeedOfDivinity.Core.Map;

/// <summary>
/// 대규모 월드(최대 300×300 멀티 레이어, 20만 칸 이상)의 힙 할당과 GC 병목을 방지하기 위한
/// 경량 값 타입(약 10 바이트) 개별 타일 상태 구조체입니다.
/// </summary>
public struct TileCell : IEquatable<TileCell>
{
    /// <summary>소유 문명이 없는 무주지 타일의 기본 신 ID 상수</summary>
    public const short UnownedGodId = -1;

    /// <summary>층간 이동 출입구가 없는 타일의 기본 포털 ID 상수</summary>
    public const short NoPortalId = -1;

    /// <summary>타일 바닥의 필수 기본 지형</summary>
    public BaseTerrainType BaseTerrain;

    /// <summary>화이트리스트를 통과한 매장 자원 산출지 (없으면 None)</summary>
    public ResourceDepositType Deposit;

    /// <summary>판타지 특수 지형·지하 지리 특성·출입구 (없으면 None)</summary>
    public SpecialFeatureType Feature;

    /// <summary>발굴 완료·암반 굴착·균사체 변이 등 동적 상태 플래그</summary>
    public TileCellFlags Flags;

    /// <summary>소속된 연속 지형 군락의 지역 식별자 (1부터 시작, 0은 미할당)</summary>
    public ushort RegionId;

    /// <summary>영토를 점유한 신(문명) ID (-1이면 무주지)</summary>
    public short OwnerGodId;

    /// <summary>연결된 출입구 링크 ID (-1이면 출입구 아님)</summary>
    public short PortalId;

    /// <summary>
    /// 지정된 기본 지형으로 초기화된 무주지 기본 타일 셀을 생성합니다.
    /// </summary>
    public static TileCell CreateDefault(BaseTerrainType baseTerrain) => new()
    {
        BaseTerrain = baseTerrain,
        Deposit = ResourceDepositType.None,
        Feature = SpecialFeatureType.None,
        Flags = TileCellFlags.None,
        RegionId = 0,
        OwnerGodId = UnownedGodId,
        PortalId = NoPortalId
    };

    /// <summary>이 타일이 층간 이동 출입구를 보유하고 있는지 여부입니다.</summary>
    public readonly bool HasPortal =>
        PortalId != NoPortalId &&
        Feature is SpecialFeatureType.CaveEntranceEvent
            or SpecialFeatureType.CaveEntranceHabitat
            or SpecialFeatureType.UndergroundEntrance;

    /// <summary>굴착되지 않은 견고한 암반벽으로 막혀 있는지 여부입니다.</summary>
    public readonly bool IsBlockedBySolidBedrock =>
        Feature == SpecialFeatureType.SolidBedrock &&
        (Flags & TileCellFlags.BedrockExcavated) == 0;

    /// <summary>두 타일 셀의 모든 필드가 동일한지 비교합니다.</summary>
    public readonly bool Equals(TileCell other) =>
        BaseTerrain == other.BaseTerrain &&
        Deposit == other.Deposit &&
        Feature == other.Feature &&
        Flags == other.Flags &&
        RegionId == other.RegionId &&
        OwnerGodId == other.OwnerGodId &&
        PortalId == other.PortalId;

    /// <inheritdoc />
    public readonly override bool Equals(object? obj) => obj is TileCell other && Equals(other);

    /// <inheritdoc />
    public readonly override int GetHashCode() =>
        HashCode.Combine(BaseTerrain, Deposit, Feature, Flags, RegionId, OwnerGodId, PortalId);

    /// <summary>값 동등성 연산자입니다.</summary>
    public static bool operator ==(TileCell left, TileCell right) => left.Equals(right);

    /// <summary>값 비동등성 연산자입니다.</summary>
    public static bool operator !=(TileCell left, TileCell right) => !left.Equals(right);
}

/// <summary>
/// 단일 공간 층(지상, 지하, 개별 동굴)의 격자 타일들을 1차원 평탄 값 타입 배열(<see cref="TileCell"/>[])로 관리합니다.
/// </summary>
public sealed class MapLayerGrid
{
    private readonly TileCell[] _cells;

    /// <summary>이 격자가 나타내는 공간 층 식별자</summary>
    public MapLayerId LayerId { get; }

    /// <summary>격자 가로 칸 수</summary>
    public int Width { get; }

    /// <summary>격자 세로 칸 수</summary>
    public int Height { get; }

    /// <summary>격자 내 전체 타일 개수 (Width * Height)</summary>
    public int TotalCellCount => _cells.Length;

    /// <summary>
    /// 지정된 층 식별자와 크기로 1차원 평탄 타일 격자를 초기화합니다.
    /// </summary>
    public MapLayerGrid(MapLayerId layerId, int width, int height, BaseTerrainType initialTerrain)
    {
        if (width <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(width), "레이어 가로 크기는 1 이상이어야 합니다.");
        }

        if (height <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(height), "레이어 세로 크기는 1 이상이어야 합니다.");
        }

        LayerId = layerId;
        Width = width;
        Height = height;
        _cells = new TileCell[width * height];

        TileCell defaultCell = TileCell.CreateDefault(initialTerrain);
        Array.Fill(_cells, defaultCell);
    }

    /// <summary>좌표가 현재 층 격자 범위 내에 있는지 확인합니다.</summary>
    public bool IsInBounds(TileCoord coord) =>
        coord.X >= 0 && coord.X < Width && coord.Y >= 0 && coord.Y < Height;

    /// <summary>정수 (x, y) 좌표가 현재 층 격자 범위 내에 있는지 확인합니다.</summary>
    public bool IsInBounds(int x, int y) =>
        x >= 0 && x < Width && y >= 0 && y < Height;

    /// <summary>2차원 좌표를 1차원 행 우선(Row-major: y * Width + x) 인덱스로 변환합니다.</summary>
    public int ToIndex(TileCoord coord)
    {
        if (!IsInBounds(coord))
        {
            throw new ArgumentOutOfRangeException(nameof(coord), $"레이어 {LayerId} 범위를 벗어난 좌표입니다: ({coord.X}, {coord.Y})");
        }

        return (coord.Y * Width) + coord.X;
    }

    /// <summary>1차원 배열 인덱스를 2차원 타일 좌표로 역변환합니다.</summary>
    public TileCoord FromIndex(int index)
    {
        if (index < 0 || index >= _cells.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(index), $"유효하지 않은 셀 인덱스입니다: {index}");
        }

        return new TileCoord(index % Width, index / Width);
    }

    /// <summary>지정된 좌표의 타일 셀 값 복사본을 반환합니다.</summary>
    public TileCell GetCell(TileCoord coord) => _cells[ToIndex(coord)];

    /// <summary>지정된 정수 좌표의 타일 셀 값 복사본을 반환합니다.</summary>
    public TileCell GetCell(int x, int y) => GetCell(new TileCoord(x, y));

    /// <summary>힙 복사 없이 타일 셀을 직접 읽거나 수정할 수 있는 참조(ref)를 반환합니다.</summary>
    public ref TileCell GetCellRef(TileCoord coord) => ref _cells[ToIndex(coord)];

    /// <summary>힙 복사 없이 정수 좌표의 타일 셀 참조(ref)를 반환합니다.</summary>
    public ref TileCell GetCellRef(int x, int y) => ref GetCellRef(new TileCoord(x, y));

    /// <summary>전체 셀 배열에 대한 읽기 전용 메모리 뷰를 반환합니다.</summary>
    public ReadOnlySpan<TileCell> AsReadOnlySpan() => _cells;
}

/// <summary>
/// 직교로 연결된 동일 지형 군락 단위로 부여되는 한·영 다국어 지역명 메타데이터입니다.
/// 셀마다 문자열을 중복 할당하지 않고 <see cref="TileCell.RegionId"/>로 참조합니다.
/// </summary>
public sealed class RegionInfo
{
    /// <summary>해당 레이어 내 지역 고유 번호 (1 이상)</summary>
    public required ushort RegionId { get; init; }

    /// <summary>지역이 위치한 공간 층 식별자</summary>
    public required MapLayerId LayerId { get; init; }

    /// <summary>군락을 대표하는 기본 지형</summary>
    public required BaseTerrainType DominantTerrain { get; init; }

    /// <summary>한국어 지역명 (예: "태양모래 사막")</summary>
    public required string NameKo { get; init; }

    /// <summary>영어 지역명 (예: "Sunsand Desert")</summary>
    public required string NameEn { get; init; }

    /// <summary>이 지역 군락에 속한 타일 총 개수</summary>
    public required int TileCount { get; init; }

    /// <summary>표시 언어 코드("ko" 또는 "en")에 맞는 지역명을 반환합니다.</summary>
    public string GetDisplayName(string languageCode) =>
        !string.IsNullOrWhiteSpace(languageCode) &&
        languageCode.StartsWith("en", StringComparison.OrdinalIgnoreCase)
            ? NameEn
            : NameKo;
}

/// <summary>
/// 두 공간 층(지상↔이벤트 동굴, 지상↔거주지 동굴, 지상↔지하) 사이의 출입구 1:1 양방향 좌표 연결 정보입니다.
/// </summary>
public sealed class PortalLink
{
    /// <summary>월드 내 고유 출입구 링크 ID (0 이상)</summary>
    public required short PortalId { get; init; }

    /// <summary>출입구 유형 (이벤트형 동굴 / 거주지형 동굴 / 지하 출입구)</summary>
    public required SpecialFeatureType EntranceType { get; init; }

    /// <summary>출발 측(주로 지상층) 레이어 식별자</summary>
    public required MapLayerId SourceLayer { get; init; }

    /// <summary>출발 측 출입구 타일 좌표</summary>
    public required TileCoord SourceCoord { get; init; }

    /// <summary>도착 측(동굴 또는 지하층) 레이어 식별자</summary>
    public required MapLayerId TargetLayer { get; init; }

    /// <summary>도착 측 출입구 타일 좌표</summary>
    public required TileCoord TargetCoord { get; init; }

    /// <summary>출입구 타일 해금 즉시 입장 가능한 소규모 이벤트형 동굴 여부</summary>
    public required bool IsImmediateEventCave { get; init; }

    /// <summary>세력(GodId 비트 인덱스)별 반대편 층 최초 진입(3×3 무료 개방) 완료 비트마스크</summary>
    public ulong FirstVisitedGodBitmask { get; set; }

    /// <summary>
    /// 현재 위치한 층과 출입구 좌표를 기준으로 반대편 목적지 층과 좌표를 조회합니다.
    /// </summary>
    public bool TryGetDestination(
        MapLayerId currentLayer,
        TileCoord currentCoord,
        out MapLayerId destinationLayer,
        out TileCoord destinationCoord)
    {
        if (currentLayer == SourceLayer && currentCoord == SourceCoord)
        {
            destinationLayer = TargetLayer;
            destinationCoord = TargetCoord;
            return true;
        }

        if (currentLayer == TargetLayer && currentCoord == TargetCoord)
        {
            destinationLayer = SourceLayer;
            destinationCoord = SourceCoord;
            return true;
        }

        destinationLayer = default;
        destinationCoord = default;
        return false;
    }
}

/// <summary>
/// 각 신(플레이어 및 경쟁 NPC 세력)에게 배정된 시작 층, 중심 거점 좌표 및 초기 9×9 우호 지형 통계입니다.
/// </summary>
public sealed class FactionStartPlacement
{
    /// <summary>세력 고유 신 ID (0 = 플레이어, 1..N = 경쟁 NPC 신)</summary>
    public required int GodId { get; init; }

    /// <summary>수호 종족 유형</summary>
    public required SpeciesType Species { get; init; }

    /// <summary>시작 거점이 배치된 층 (지상 또는 지하)</summary>
    public required MapLayerId StartLayer { get; init; }

    /// <summary>시작 9×9 개방 영역의 중심 좌표</summary>
    public required TileCoord CenterCoord { get; init; }

    /// <summary>시작 9×9 영역의 전체 타일 수 (기본 81칸)</summary>
    public required int TotalTilesInStartBox { get; init; }

    /// <summary>시작 9×9 영역 내 해당 종족 우호(Friendly) 판정 타일 수 (최소 50% 이상 보장)</summary>
    public required int FriendlyTileCountInStartBox { get; init; }
}

/// <summary>
/// 시드 기반으로 생성된 지상층 · 복수의 동굴층 · 지하층 전체 격자, 지역명 카탈로그, 출입구 연결망,
/// 세력별 시작 위치 정보를 통합 보유하는 멀티 레이어 월드맵 루트 상태 클래스입니다.
/// </summary>
public sealed class WorldMapState
{
    private readonly Dictionary<MapLayerId, MapLayerGrid> _layers;
    private readonly List<MapLayerId> _orderedLayerIds;
    private readonly Dictionary<(MapLayerId LayerId, ushort RegionId), RegionInfo> _regionLookup;
    private readonly Dictionary<short, PortalLink> _portalLookup;

    /// <summary>월드 생성에 사용된 결정론적 시드</summary>
    public ulong MapSeed { get; }

    /// <summary>지상층 및 지하층의 가로 격자 크기</summary>
    public int SurfaceWidth { get; }

    /// <summary>지상층 및 지하층의 세로 격자 크기</summary>
    public int SurfaceHeight { get; }

    /// <summary>결정론적 오름차순으로 정렬된 전체 레이어 식별자 목록</summary>
    public IReadOnlyList<MapLayerId> OrderedLayerIds => _orderedLayerIds;

    /// <summary>월드 전체의 지역명 메타데이터 목록</summary>
    public IReadOnlyList<RegionInfo> Regions { get; }

    /// <summary>월드 전체의 양방향 출입구 연결 목록</summary>
    public IReadOnlyList<PortalLink> PortalLinks { get; }

    /// <summary>GodId 오름차순으로 정렬된 세력별 시작 배치 목록</summary>
    public IReadOnlyList<FactionStartPlacement> StartPlacements { get; }

    /// <summary>
    /// 생성기가 구축한 모든 레이어 격자와 메타데이터를 받아 통합 월드맵 상태를 초기화합니다.
    /// </summary>
    public WorldMapState(
        ulong mapSeed,
        int surfaceWidth,
        int surfaceHeight,
        IEnumerable<MapLayerGrid> layers,
        IEnumerable<RegionInfo> regions,
        IEnumerable<PortalLink> portalLinks,
        IEnumerable<FactionStartPlacement> startPlacements)
    {
        ArgumentNullException.ThrowIfNull(layers);
        ArgumentNullException.ThrowIfNull(regions);
        ArgumentNullException.ThrowIfNull(portalLinks);
        ArgumentNullException.ThrowIfNull(startPlacements);

        MapSeed = mapSeed;
        SurfaceWidth = surfaceWidth;
        SurfaceHeight = surfaceHeight;

        _layers = new Dictionary<MapLayerId, MapLayerGrid>();
        foreach (MapLayerGrid grid in layers)
        {
            _layers[grid.LayerId] = grid;
        }

        _orderedLayerIds = _layers.Keys.OrderBy(id => id).ToList();

        List<RegionInfo> orderedRegions = regions
            .OrderBy(r => r.LayerId)
            .ThenBy(r => r.RegionId)
            .ToList();
        Regions = orderedRegions;
        _regionLookup = new Dictionary<(MapLayerId, ushort), RegionInfo>(orderedRegions.Count);
        foreach (RegionInfo region in orderedRegions)
        {
            _regionLookup[(region.LayerId, region.RegionId)] = region;
        }

        List<PortalLink> orderedPortals = portalLinks
            .OrderBy(p => p.PortalId)
            .ToList();
        PortalLinks = orderedPortals;
        _portalLookup = new Dictionary<short, PortalLink>(orderedPortals.Count);
        foreach (PortalLink portal in orderedPortals)
        {
            _portalLookup[portal.PortalId] = portal;
        }

        StartPlacements = startPlacements
            .OrderBy(s => s.GodId)
            .ToList();
    }

    /// <summary>전체 레이어에 존재하는 모든 타일 셀의 총합을 반환합니다.</summary>
    public int TotalWorldCellCount => _orderedLayerIds.Sum(id => _layers[id].TotalCellCount);

    /// <summary>지정된 식별자의 레이어 격자를 반환합니다.</summary>
    public MapLayerGrid GetLayer(MapLayerId layerId)
    {
        if (!_layers.TryGetValue(layerId, out MapLayerGrid? grid))
        {
            throw new KeyNotFoundException($"존재하지 않는 맵 레이어입니다: {layerId}");
        }

        return grid;
    }

    /// <summary>지정된 식별자의 레이어 격자가 존재하면 조회합니다.</summary>
    public bool TryGetLayer(MapLayerId layerId, out MapLayerGrid? grid) =>
        _layers.TryGetValue(layerId, out grid);

    /// <summary>지정된 레이어와 지역 ID에 해당하는 지역명 정보를 조회합니다.</summary>
    public bool TryGetRegion(MapLayerId layerId, ushort regionId, out RegionInfo? region) =>
        _regionLookup.TryGetValue((layerId, regionId), out region);

    /// <summary>출입구 ID로 양방향 연결 정보를 조회합니다.</summary>
    public PortalLink GetPortal(short portalId)
    {
        if (!_portalLookup.TryGetValue(portalId, out PortalLink? link))
        {
            throw new KeyNotFoundException($"존재하지 않는 출입구 ID입니다: {portalId}");
        }

        return link;
    }

    /// <summary>출입구 ID가 유효하면 연결 정보를 반환합니다.</summary>
    public bool TryGetPortal(short portalId, out PortalLink? link) =>
        _portalLookup.TryGetValue(portalId, out link);
}
