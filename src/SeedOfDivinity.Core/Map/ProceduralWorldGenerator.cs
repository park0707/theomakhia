using System;
using System.Collections.Generic;
using System.Linq;
using SeedOfDivinity.Core.Civilization;
using SeedOfDivinity.Core.Deterministic;
using SeedOfDivinity.Core.Setup;

namespace SeedOfDivinity.Core.Map;

/// <summary>
/// 절차적 월드 생성기에 전달할 개별 세력(플레이어 또는 경쟁 NPC 신)의 초기 시드 명세입니다.
/// </summary>
/// <param name="GodId">세력 고유 신 ID (0 = 플레이어, 1..N = 경쟁 NPC 신)</param>
/// <param name="Species">선택된 수호 종족</param>
public readonly record struct FactionSeedSpec(int GodId, SpeciesType Species);

/// <summary>
/// 멀티 레이어 절차적 월드맵 생성기의 실행 옵션입니다.
/// </summary>
public sealed class WorldGenerationOptions
{
    /// <summary>월드 생성 결정론 시드 (0일 경우 기본 시드로 보정)</summary>
    public ulong MapSeed { get; init; } = 20261129UL;

    /// <summary>지상층 및 지하층 가로 타일 수 (표준: 100 / 200 / 300, 최소 20)</summary>
    public int Width { get; init; } = (int)WorldSizePreset.Standard;

    /// <summary>지상층 및 지하층 세로 타일 수 (표준: 100 / 200 / 300, 최소 20)</summary>
    public int Height { get; init; } = (int)WorldSizePreset.Standard;

    /// <summary>월드에 배치할 세력(플레이어 + 경쟁 NPC 신) 목록</summary>
    public IReadOnlyList<FactionSeedSpec> Factions { get; init; } =
    [
        new FactionSeedSpec(0, SpeciesType.Human)
    ];

    /// <summary>
    /// 새 게임 설정(<see cref="NewGameConfig"/>)으로부터 플레이어 및 경쟁 NPC 신 종족을 결정론적으로 구성한 옵션을 생성합니다.
    /// </summary>
    public static WorldGenerationOptions FromNewGameConfig(NewGameConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);

        ulong effectiveSeed = config.MapSeed == 0 ? 20261129UL : config.MapSeed;
        var rivalRng = new DeterministicRng(effectiveSeed ^ 0xA5A5F0F013572468UL);

        // 플레이어블 22종족 풀 (보조 레거시 Celestial 제외)
        SpeciesType[] playablePool = Enum.GetValues<SpeciesType>()
            .Where(s => s != SpeciesType.Celestial)
            .OrderBy(s => (int)s)
            .ToArray();

        int rivalCount = Math.Clamp(config.RivalGodCount, 1, 5);
        var factions = new List<FactionSeedSpec>(rivalCount + 1)
        {
            new(0, config.SelectedSpecies)
        };

        var usedSpecies = new HashSet<SpeciesType> { config.SelectedSpecies };
        for (int godId = 1; godId <= rivalCount; godId++)
        {
            SpeciesType chosen = playablePool[rivalRng.NextInt(0, playablePool.Length)];
            for (int attempt = 0; attempt < playablePool.Length && usedSpecies.Contains(chosen); attempt++)
            {
                chosen = playablePool[(Array.IndexOf(playablePool, chosen) + 1) % playablePool.Length];
            }

            usedSpecies.Add(chosen);
            factions.Add(new FactionSeedSpec(godId, chosen));
        }

        int dimension = (int)config.WorldSize;
        return new WorldGenerationOptions
        {
            MapSeed = effectiveSeed,
            Width = dimension,
            Height = dimension,
            Factions = factions
        };
    }
}

/// <summary>
/// 순수 정수 연산과 <see cref="DeterministicRng"/>만을 사용하여 지상층 · 동굴층(거주지형/이벤트형) · 지하층을
/// 6단계 파이프라인으로 구축하고 자체 무결성을 검증하는 멀티 레이어 절차적 월드 생성기입니다.
/// </summary>
public static class ProceduralWorldGenerator
{
    private const int StartBoxRadius = 4; // 중심 기준 [-4..+4] = 9×9 (81칸)

    // 직교 4방향 오프셋 (상, 우, 하, 좌 고정 순서로 결정론 보장)
    private static readonly (int Dx, int Dy)[] OrthogonalDirs =
    [
        (0, -1),
        (1, 0),
        (0, 1),
        (-1, 0)
    ];

    private static readonly (string Ko, string En)[] SurfacePrefixes =
    [
        ("황혼안개", "Duskveil"),
        ("태양모래", "Sunsand"),
        ("별빛서리", "Starfrost"),
        ("청동바람", "Bronzewind"),
        ("창백한달", "Palemoon"),
        ("붉은벼락", "Redthunder"),
        ("고대맹약", "Oldoath"),
        ("황금물결", "Goldentide"),
        ("잿빛왕관", "Ashcrown"),
        ("비취이슬", "Jadedew"),
        ("폭풍마루", "Stormridge"),
        ("신성여명", "Dawnhallow")
    ];

    private static readonly (string Ko, string En)[] SubterraneanPrefixes =
    [
        ("공명하는", "Resonant"),
        ("침묵하는", "Silent"),
        ("심연그림자", "Abyssal"),
        ("발광포자", "Glowspore"),
        ("흑요석", "Obsidian"),
        ("메아리치는", "Echoing"),
        ("잊혀진", "Forgotten"),
        ("지맥심장", "Earthpulse")
    ];

    /// <summary>
    /// 지정된 옵션으로 6단계 멀티 레이어 월드맵을 절차적으로 생성하고 무결성 검증을 통과한 <see cref="WorldMapState"/>를 반환합니다.
    /// </summary>
    public static WorldMapState Generate(WorldGenerationOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (options.Width < 20 || options.Height < 20)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                "시작 9×9 영역과 출입구 배치를 위해 월드 가로·세로 크기는 최소 20 이상이어야 합니다.");
        }

        if (options.Factions is null || options.Factions.Count == 0)
        {
            throw new ArgumentException("최소 1개 이상의 시작 세력(Factions)이 필요합니다.", nameof(options));
        }

        ulong effectiveSeed = options.MapSeed == 0 ? 20261129UL : options.MapSeed;
        var rng = new DeterministicRng(effectiveSeed);

        // 결정론 보장을 위해 세력 목록을 GodId 오름차순으로 정렬
        FactionSeedSpec[] orderedFactions = options.Factions
            .OrderBy(f => f.GodId)
            .ToArray();

        // -----------------------------------------------------------------
        // 1단계: 층별 기본 지형 합성 (지상층 · 지하층 · 거주지형 동굴 · 이벤트형 동굴)
        // -----------------------------------------------------------------
        var layers = new List<MapLayerGrid>();

        MapLayerGrid surface = BuildSurfaceLayer(effectiveSeed, options.Width, options.Height, rng);
        layers.Add(surface);

        MapLayerGrid underground = BuildSubterraneanCavernLayer(
            MapLayerId.Underground,
            effectiveSeed ^ 0x1111222233334444UL,
            options.Width,
            options.Height,
            rng);
        layers.Add(underground);

        (int habitatCount, int habitatSize) = DetermineHabitatCaveSpec(options.Width, options.Height);
        var habitatCaves = new List<MapLayerGrid>(habitatCount);
        for (int i = 0; i < habitatCount; i++)
        {
            MapLayerId layerId = MapLayerId.CreateHabitatCave(i);
            ulong caveSeed = effectiveSeed ^ ((ulong)(i + 1) * 0x2468ACE13579BDF0UL);
            MapLayerGrid habitatGrid = BuildSubterraneanCavernLayer(layerId, caveSeed, habitatSize, habitatSize, rng);
            habitatCaves.Add(habitatGrid);
            layers.Add(habitatGrid);
        }

        int eventCaveCount = DetermineEventCaveCount(options.Width, options.Height);
        var eventCaves = new List<MapLayerGrid>(eventCaveCount);
        for (int i = 0; i < eventCaveCount; i++)
        {
            MapLayerId layerId = MapLayerId.CreateEventCave(i);
            int pocketSize = 7 + (rng.NextInt(0, 3) * 2); // 7, 9, 11 중 홀수 규격
            MapLayerGrid pocketGrid = BuildEventPocketCaveLayer(layerId, pocketSize, rng);
            eventCaves.Add(pocketGrid);
            layers.Add(pocketGrid);
        }

        // -----------------------------------------------------------------
        // 2단계: 세력 시작점 배치 및 시작 9×9 우호 지형 50% 이상 보정
        // -----------------------------------------------------------------
        var protectedStartBoxes = new HashSet<(MapLayerId LayerId, TileCoord Coord)>();
        List<FactionStartPlacement> preliminaryPlacements = PlaceFactionsAndEnforceFriendlyStarts(
            orderedFactions,
            surface,
            underground,
            protectedStartBoxes,
            rng);

        // -----------------------------------------------------------------
        // 3단계: 출입구 배치 및 층간 1:1 양방향 PortalLink 바인딩
        // -----------------------------------------------------------------
        List<PortalLink> portalLinks = PlaceAllPortals(
            preliminaryPlacements,
            surface,
            underground,
            habitatCaves,
            eventCaves,
            protectedStartBoxes,
            rng);

        // -----------------------------------------------------------------
        // 4단계: 화이트리스트 기반 매장 자원(10종) · 특수 지형(23종) 배치
        // -----------------------------------------------------------------
        PopulateFeaturesAndDeposits(
            surface,
            underground,
            habitatCaves,
            eventCaves,
            protectedStartBoxes,
            rng);

        // 포털 및 주변 보정 이후에도 전 세력 시작 9×9 우호 타일 수를 최종 재집계·보장
        List<FactionStartPlacement> finalPlacements = RecountAndGuaranteeStartFriendlyRatio(
            preliminaryPlacements,
            surface,
            underground);

        // -----------------------------------------------------------------
        // 5단계: 직교 BFS 지형 클러스터링 및 한·영 다국어 지역명(RegionInfo) 생성
        // -----------------------------------------------------------------
        List<RegionInfo> allRegions = BuildAllLayerRegions(layers, effectiveSeed);

        var worldState = new WorldMapState(
            effectiveSeed,
            options.Width,
            options.Height,
            layers,
            allRegions,
            portalLinks,
            finalPlacements);

        // -----------------------------------------------------------------
        // 6단계: 생성 무결성 자동 검증
        // -----------------------------------------------------------------
        VerifyWorldIntegrity(worldState);

        return worldState;
    }

    /// <summary>
    /// 완성된 <see cref="WorldMapState"/>가 화이트리스트, 시작 9×9 우호 지형 비율(50%+), 지하 세력 출입구 보장,
    /// 양방향 포털 연결 및 도착 3×3 통행성, 지역명 할당 규칙을 100% 충족하는지 검증합니다.
    /// 위반 항목 발견 시 상세 진단 메시지와 함께 <see cref="InvalidOperationException"/>을 발생시킵니다.
    /// </summary>
    public static void VerifyWorldIntegrity(WorldMapState state)
    {
        ArgumentNullException.ThrowIfNull(state);

        int worldTreeCount = 0;

        // 1. 전 레이어 전 타일 화이트리스트 및 RegionId 할당 검증
        foreach (MapLayerId layerId in state.OrderedLayerIds)
        {
            MapLayerGrid grid = state.GetLayer(layerId);
            ReadOnlySpan<TileCell> cells = grid.AsReadOnlySpan();

            for (int idx = 0; idx < cells.Length; idx++)
            {
                TileCell cell = cells[idx];
                if (!TerrainCompatibilityMatrix.IsCellValid(layerId.Type, cell))
                {
                    TileCoord coord = grid.FromIndex(idx);
                    throw new InvalidOperationException(
                        $"화이트리스트 위반 타일 감지 — Layer={layerId}, Coord=({coord.X},{coord.Y}), " +
                        $"Terrain={cell.BaseTerrain}, Deposit={cell.Deposit}, Feature={cell.Feature}, PortalId={cell.PortalId}");
                }

                if (cell.RegionId == 0 || !state.TryGetRegion(layerId, cell.RegionId, out _))
                {
                    TileCoord coord = grid.FromIndex(idx);
                    throw new InvalidOperationException(
                        $"유효한 RegionId가 할당되지 않은 타일 감지 — Layer={layerId}, Coord=({coord.X},{coord.Y}), RegionId={cell.RegionId}");
                }

                if (cell.Feature == SpecialFeatureType.WorldTreeGrove)
                {
                    worldTreeCount++;
                }
            }
        }

        if (worldTreeCount > 1)
        {
            throw new InvalidOperationException($"세계수 숲(WorldTreeGrove)은 월드당 최대 1개만 허용되나 {worldTreeCount}개가 생성되었습니다.");
        }

        // 2. 전 세력 시작 9×9 우호 지형 비율(50% 이상) 및 지하 시작 세력 지상 진출 출입구 보장 검증
        foreach (FactionStartPlacement start in state.StartPlacements)
        {
            MapLayerType expectedStartType = SpeciesTerrainAffinityCatalog.StartsUnderground(start.Species)
                ? MapLayerType.Underground
                : MapLayerType.Surface;

            if (start.StartLayer.Type != expectedStartType)
            {
                throw new InvalidOperationException(
                    $"종족 {start.Species}(GodId={start.GodId})의 시작 층({start.StartLayer})이 기획({expectedStartType})과 일치하지 않습니다.");
            }

            MapLayerGrid startGrid = state.GetLayer(start.StartLayer);
            (int totalCount, int friendlyCount) = CountStartBoxFriendly(startGrid, start.CenterCoord, start.Species);
            int requiredFriendly = (totalCount / 2) + 1;

            if (friendlyCount < requiredFriendly)
            {
                throw new InvalidOperationException(
                    $"종족 {start.Species}(GodId={start.GodId})의 시작 9×9 우호 지형 부족: {friendlyCount}/{totalCount} (최소 {requiredFriendly} 필요)");
            }

            if (expectedStartType == MapLayerType.Underground)
            {
                bool hasNearbyExit = HasUndergroundEntranceNearStartBox(startGrid, start.CenterCoord);
                if (!hasNearbyExit)
                {
                    throw new InvalidOperationException(
                        $"지하 시작 종족 {start.Species}(GodId={start.GodId})의 시작 9×9 내부 또는 인접권에 지하 출입구가 존재하지 않습니다.");
                }
            }
        }

        // 3. 모든 PortalLink 양방향 좌표 유효성 및 도착 3×3 통행성 검증
        foreach (PortalLink link in state.PortalLinks)
        {
            ValidatePortalEndpoint(state, link.PortalId, link.EntranceType, link.SourceLayer, link.SourceCoord);
            ValidatePortalEndpoint(state, link.PortalId, link.EntranceType, link.TargetLayer, link.TargetCoord);
        }
    }

    #region Stage 1: Layer Base Terrain Synthesis

    private static MapLayerGrid BuildSurfaceLayer(ulong seed, int width, int height, DeterministicRng rng)
    {
        var grid = new MapLayerGrid(MapLayerId.Surface, width, height, BaseTerrainType.Grassland);
        int baseScale = Math.Clamp(Math.Min(width, height) / 5, 8, 48);

        ulong elevSeed = seed ^ 0x1A2B3C4D5E6F7788UL;
        ulong tempSeed = seed ^ 0x8877665544332211UL;
        ulong moistSeed = seed ^ 0xF0E1D2C3B4A59687UL;

        var elevationField = new int[width * height];

        for (int y = 0; y < height; y++)
        {
            // 북쪽/남쪽 극지방 한대 기후 + 적도 열대 기후 그라데이션 (천분율 정수)
            int distFromEquatorPermille = Math.Abs((y * 2000 / Math.Max(1, height - 1)) - 1000);
            int latitudeBaseTemp = 920 - ((distFromEquatorPermille * 760) / 1000);

            for (int x = 0; x < width; x++)
            {
                int elevNoise = IntegerNoise2D.SampleOctavesPermille(elevSeed, x, y, baseScale, 4);
                int edgeDrop = ComputeContinentEdgeDropPermille(x, y, width, height);
                int elev = Math.Clamp(elevNoise + 80 - edgeDrop, 0, 1000);
                elevationField[(y * width) + x] = elev;

                int tempNoise = IntegerNoise2D.SampleOctavesPermille(tempSeed, x, y, baseScale, 3);
                int temp = Math.Clamp(((latitudeBaseTemp * 650) + (tempNoise * 350)) / 1000, 0, 1000);

                int moist = IntegerNoise2D.SampleOctavesPermille(moistSeed, x, y, Math.Max(6, baseScale * 3 / 4), 3);

                BaseTerrainType terrain = ClassifySurfaceTerrain(elev, temp, moist);
                grid.GetCellRef(x, y).BaseTerrain = terrain;
            }
        }

        CarveSurfaceRivers(grid, elevationField, rng);
        return grid;
    }

    private static int ComputeContinentEdgeDropPermille(int x, int y, int width, int height)
    {
        int marginX = Math.Max(3, width / 10);
        int marginY = Math.Max(3, height / 10);

        int distLeft = x;
        int distRight = (width - 1) - x;
        int distTop = y;
        int distBottom = (height - 1) - y;

        int dropX = 0;
        int minX = Math.Min(distLeft, distRight);
        if (minX < marginX)
        {
            dropX = ((marginX - minX) * 280) / marginX;
        }

        int dropY = 0;
        int minY = Math.Min(distTop, distBottom);
        if (minY < marginY)
        {
            dropY = ((marginY - minY) * 280) / marginY;
        }

        return Math.Min(420, dropX + dropY);
    }

    private static BaseTerrainType ClassifySurfaceTerrain(int elev, int temp, int moist)
    {
        if (elev < 210)
        {
            return BaseTerrainType.DeepOcean;
        }

        if (elev < 285)
        {
            return BaseTerrainType.Coast;
        }

        if (elev >= 855)
        {
            if (temp >= 670)
            {
                return BaseTerrainType.Volcano;
            }

            return temp <= 240 ? BaseTerrainType.Snowfield : BaseTerrainType.Mountain;
        }

        if (elev >= 745)
        {
            return moist < 390 ? BaseTerrainType.CliffsAndCanyon : BaseTerrainType.Mountain;
        }

        if (elev >= 635)
        {
            if (temp <= 230)
            {
                return BaseTerrainType.Snowfield;
            }

            return moist < 310 ? BaseTerrainType.Badlands : BaseTerrainType.Hills;
        }

        // 내륙 저지대 담수호
        if (elev <= 350 && moist >= 730)
        {
            return BaseTerrainType.Lake;
        }

        if (temp <= 225)
        {
            return BaseTerrainType.Snowfield;
        }

        if (temp >= 660 && moist < 295)
        {
            return BaseTerrainType.Desert;
        }

        if (temp >= 600 && moist >= 665)
        {
            return BaseTerrainType.Jungle;
        }

        if (moist >= 735 && elev < 450)
        {
            return BaseTerrainType.Swamp;
        }

        if (moist < 290)
        {
            return BaseTerrainType.Badlands;
        }

        if (moist >= 505)
        {
            return BaseTerrainType.Forest;
        }

        return BaseTerrainType.Grassland;
    }

    private static void CarveSurfaceRivers(MapLayerGrid surface, int[] elevationField, DeterministicRng rng)
    {
        int width = surface.Width;
        int height = surface.Height;
        int targetRivers = Math.Clamp((width + height) / 24, 3, 28);

        var candidateSprings = new List<TileCoord>();
        int step = Math.Max(3, Math.Min(width, height) / 16);
        for (int y = 3; y < height - 3; y += step)
        {
            for (int x = 3; x < width - 3; x += step)
            {
                int elev = elevationField[(y * width) + x];
                BaseTerrainType t = surface.GetCell(x, y).BaseTerrain;
                if (elev >= 640 && t is BaseTerrainType.Mountain or BaseTerrainType.Hills)
                {
                    candidateSprings.Add(new TileCoord(x, y));
                }
            }
        }

        if (candidateSprings.Count == 0)
        {
            return;
        }

        int carved = 0;
        int maxSteps = width + height;
        var visited = new HashSet<TileCoord>();

        for (int attempt = 0; attempt < candidateSprings.Count && carved < targetRivers; attempt++)
        {
            int pickIdx = rng.NextInt(0, candidateSprings.Count);
            TileCoord current = candidateSprings[pickIdx];
            candidateSprings.RemoveAt(pickIdx);

            visited.Clear();
            visited.Add(current);

            for (int stepIdx = 0; stepIdx < maxSteps; stepIdx++)
            {
                TileCoord bestNext = current;
                int bestElev = elevationField[(current.Y * width) + current.X];
                bool foundLower = false;

                for (int d = 0; d < OrthogonalDirs.Length; d++)
                {
                    int nx = current.X + OrthogonalDirs[d].Dx;
                    int ny = current.Y + OrthogonalDirs[d].Dy;
                    if (!surface.IsInBounds(nx, ny))
                    {
                        continue;
                    }

                    var nextCoord = new TileCoord(nx, ny);
                    if (visited.Contains(nextCoord))
                    {
                        continue;
                    }

                    int neighborElev = elevationField[(ny * width) + nx];
                    if (!foundLower || neighborElev < bestElev)
                    {
                        bestElev = neighborElev;
                        bestNext = nextCoord;
                        foundLower = true;
                    }
                }

                if (!foundLower)
                {
                    break;
                }

                current = bestNext;
                visited.Add(current);

                ref TileCell cell = ref surface.GetCellRef(current);
                if (cell.BaseTerrain is BaseTerrainType.Coast or BaseTerrainType.DeepOcean or BaseTerrainType.Lake or BaseTerrainType.River)
                {
                    carved++;
                    break;
                }

                if (cell.BaseTerrain is not (BaseTerrainType.Mountain or BaseTerrainType.Volcano))
                {
                    cell.BaseTerrain = BaseTerrainType.River;
                }
            }
        }
    }

    private static MapLayerGrid BuildSubterraneanCavernLayer(
        MapLayerId layerId,
        ulong seed,
        int width,
        int height,
        DeterministicRng rng)
    {
        var grid = new MapLayerGrid(layerId, width, height, BaseTerrainType.CavernFloor);
        var isWall = new bool[width * height];
        var nextWall = new bool[width * height];

        int noiseScale = Math.Clamp(Math.Min(width, height) / 7, 4, 24);
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                bool border = x == 0 || y == 0 || x == width - 1 || y == height - 1;
                if (border)
                {
                    isWall[(y * width) + x] = true;
                    continue;
                }

                int cavernNoise = IntegerNoise2D.SampleOctavesPermille(seed, x, y, noiseScale, 2);
                int jitter = rng.NextInt(-70, 71);
                isWall[(y * width) + x] = (cavernNoise + jitter) < 420;
            }
        }

        // 2회 셀룰러 오토마타 스무딩으로 자연스러운 공동(Cavern) 군락 형성
        for (int pass = 0; pass < 2; pass++)
        {
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    if (x == 0 || y == 0 || x == width - 1 || y == height - 1)
                    {
                        nextWall[(y * width) + x] = true;
                        continue;
                    }

                    int wallNeighbors = CountWallNeighbors8(isWall, width, height, x, y);
                    nextWall[(y * width) + x] = wallNeighbors >= 5;
                }
            }

            (isWall, nextWall) = (nextWall, isWall);
        }

        // 거점 허브들을 잇는 직교 통로(SubterraneanPassage) 네트워크 굴착으로 층 전체 연결성 확보
        int hubSpacing = Math.Clamp(Math.Min(width, height) / 4, 6, 36);
        var hubs = new List<TileCoord>();
        for (int hy = hubSpacing / 2; hy < height - 2; hy += hubSpacing)
        {
            for (int hx = hubSpacing / 2; hx < width - 2; hx += hubSpacing)
            {
                int cx = Math.Clamp(hx + rng.NextInt(-2, 3), 2, width - 3);
                int cy = Math.Clamp(hy + rng.NextInt(-2, 3), 2, height - 3);
                var hub = new TileCoord(cx, cy);
                hubs.Add(hub);

                // 각 허브 중심 3×3 공동 개방
                for (int dy = -1; dy <= 1; dy++)
                {
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        isWall[((cy + dy) * width) + (cx + dx)] = false;
                    }
                }
            }
        }

        var carvedCorridorMask = new bool[width * height];
        for (int i = 1; i < hubs.Count; i++)
        {
            CarveLShapedTunnel(isWall, carvedCorridorMask, width, hubs[i - 1], hubs[i]);
        }

        // 셀 배열에 동굴 바닥 / 통로 / 견고한 암반벽 기록
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int idx = (y * width) + x;
                ref TileCell cell = ref grid.GetCellRef(x, y);

                if (isWall[idx])
                {
                    cell.BaseTerrain = BaseTerrainType.CavernFloor;
                    cell.Feature = SpecialFeatureType.SolidBedrock;
                }
                else
                {
                    int openOrthogonal = CountOpenOrthogonalNeighbors(isWall, width, height, x, y);
                    bool isNarrow = carvedCorridorMask[idx] || openOrthogonal <= 2;
                    cell.BaseTerrain = isNarrow
                        ? BaseTerrainType.SubterraneanPassage
                        : BaseTerrainType.CavernFloor;
                    cell.Feature = SpecialFeatureType.None;
                }
            }
        }

        return grid;
    }

    private static MapLayerGrid BuildEventPocketCaveLayer(MapLayerId layerId, int size, DeterministicRng rng)
    {
        var grid = new MapLayerGrid(layerId, size, size, BaseTerrainType.CavernFloor);
        int center = size / 2;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                ref TileCell cell = ref grid.GetCellRef(x, y);
                bool isOuterWall = x == 0 || y == 0 || x == size - 1 || y == size - 1;
                int distFromCenter = Math.Abs(x - center) + Math.Abs(y - center);

                if (isOuterWall || (distFromCenter > size - 2 && rng.NextInt(0, 100) < 65))
                {
                    cell.BaseTerrain = BaseTerrainType.CavernFloor;
                    cell.Feature = SpecialFeatureType.SolidBedrock;
                }
                else if (Math.Abs(x - center) <= 1 && Math.Abs(y - center) <= 1)
                {
                    cell.BaseTerrain = BaseTerrainType.CavernFloor;
                    cell.Feature = SpecialFeatureType.None;
                }
                else
                {
                    cell.BaseTerrain = rng.NextInt(0, 100) < 28
                        ? BaseTerrainType.SubterraneanPassage
                        : BaseTerrainType.CavernFloor;
                    cell.Feature = SpecialFeatureType.None;
                }
            }
        }

        return grid;
    }

    private static (int Count, int Size) DetermineHabitatCaveSpec(int surfaceWidth, int surfaceHeight)
    {
        int minDim = Math.Min(surfaceWidth, surfaceHeight);
        if (minDim >= 260)
        {
            return (3, 76);
        }

        if (minDim >= 160)
        {
            return (2, 60);
        }

        if (minDim >= 90)
        {
            return (1, 44);
        }

        return (1, Math.Max(15, minDim / 2));
    }

    private static int DetermineEventCaveCount(int surfaceWidth, int surfaceHeight)
    {
        int minDim = Math.Min(surfaceWidth, surfaceHeight);
        if (minDim >= 260)
        {
            return 18;
        }

        if (minDim >= 160)
        {
            return 12;
        }

        if (minDim >= 90)
        {
            return 6;
        }

        return 2;
    }

    private static int CountWallNeighbors8(bool[] isWall, int width, int height, int cx, int cy)
    {
        int count = 0;
        for (int dy = -1; dy <= 1; dy++)
        {
            for (int dx = -1; dx <= 1; dx++)
            {
                if (dx == 0 && dy == 0)
                {
                    continue;
                }

                int nx = cx + dx;
                int ny = cy + dy;
                if (nx < 0 || ny < 0 || nx >= width || ny >= height || isWall[(ny * width) + nx])
                {
                    count++;
                }
            }
        }

        return count;
    }

    private static int CountOpenOrthogonalNeighbors(bool[] isWall, int width, int height, int cx, int cy)
    {
        int open = 0;
        for (int d = 0; d < OrthogonalDirs.Length; d++)
        {
            int nx = cx + OrthogonalDirs[d].Dx;
            int ny = cy + OrthogonalDirs[d].Dy;
            if (nx >= 0 && ny >= 0 && nx < width && ny < height && !isWall[(ny * width) + nx])
            {
                open++;
            }
        }

        return open;
    }

    private static void CarveLShapedTunnel(bool[] isWall, bool[] corridorMask, int width, TileCoord from, TileCoord to)
    {
        int x = from.X;
        int y = from.Y;
        int stepX = to.X >= x ? 1 : -1;
        while (x != to.X)
        {
            int idx = (y * width) + x;
            if (isWall[idx])
            {
                isWall[idx] = false;
                corridorMask[idx] = true;
            }

            x += stepX;
        }

        int stepY = to.Y >= y ? 1 : -1;
        while (y != to.Y)
        {
            int idx = (y * width) + x;
            if (isWall[idx])
            {
                isWall[idx] = false;
                corridorMask[idx] = true;
            }

            y += stepY;
        }

        isWall[(to.Y * width) + to.X] = false;
    }

    #endregion

    #region Stage 2: Faction Start Placement & 9x9 >= 50% Friendly Guarantee

    private static List<FactionStartPlacement> PlaceFactionsAndEnforceFriendlyStarts(
        FactionSeedSpec[] orderedFactions,
        MapLayerGrid surface,
        MapLayerGrid underground,
        HashSet<(MapLayerId LayerId, TileCoord Coord)> protectedStartBoxes,
        DeterministicRng rng)
    {
        var placements = new List<FactionStartPlacement>(orderedFactions.Length);
        var placedCenters = new List<(MapLayerId LayerId, TileCoord Center)>(orderedFactions.Length);

        int margin = Math.Min(6, Math.Min(surface.Width, surface.Height) / 4);
        int baseMinDistance = Math.Max(14, (surface.Width + surface.Height) / (orderedFactions.Length + 2));

        foreach (FactionSeedSpec faction in orderedFactions)
        {
            SpeciesTerrainProfile profile = SpeciesTerrainAffinityCatalog.GetProfile(faction.Species);
            MapLayerGrid targetGrid = profile.StartLayerType == MapLayerType.Underground ? underground : surface;

            TileCoord chosenCenter = SelectBestStartCenter(
                targetGrid,
                profile,
                placedCenters,
                margin,
                baseMinDistance,
                rng);

            placedCenters.Add((targetGrid.LayerId, chosenCenter));

            for (int dy = -StartBoxRadius; dy <= StartBoxRadius; dy++)
            {
                for (int dx = -StartBoxRadius; dx <= StartBoxRadius; dx++)
                {
                    var boxCoord = new TileCoord(chosenCenter.X + dx, chosenCenter.Y + dy);
                    if (targetGrid.IsInBounds(boxCoord))
                    {
                        protectedStartBoxes.Add((targetGrid.LayerId, boxCoord));
                    }
                }
            }

            EnforceStartBoxFriendlyAndCapital(targetGrid, chosenCenter, faction.GodId, profile, rng);
            (int totalTiles, int friendlyTiles) = CountStartBoxFriendly(targetGrid, chosenCenter, faction.Species);

            placements.Add(new FactionStartPlacement
            {
                GodId = faction.GodId,
                Species = faction.Species,
                StartLayer = targetGrid.LayerId,
                CenterCoord = chosenCenter,
                TotalTilesInStartBox = totalTiles,
                FriendlyTileCountInStartBox = friendlyTiles
            });
        }

        return placements;
    }

    private static TileCoord SelectBestStartCenter(
        MapLayerGrid grid,
        SpeciesTerrainProfile profile,
        List<(MapLayerId LayerId, TileCoord Center)> placedCenters,
        int margin,
        int desiredMinDist,
        DeterministicRng rng)
    {
        int minX = Math.Max(StartBoxRadius + 1, margin);
        int maxX = Math.Max(minX + 1, grid.Width - StartBoxRadius - 1);
        int minY = Math.Max(StartBoxRadius + 1, margin);
        int maxY = Math.Max(minY + 1, grid.Height - StartBoxRadius - 1);

        TileCoord bestCoord = new((minX + maxX) / 2, (minY + maxY) / 2);
        int bestScore = int.MinValue;

        for (int minDist = desiredMinDist; minDist >= 10; minDist -= 6)
        {
            for (int sample = 0; sample < 64; sample++)
            {
                int cx = rng.NextInt(minX, maxX);
                int cy = rng.NextInt(minY, maxY);
                var candidate = new TileCoord(cx, cy);

                if (!SatisfiesStartSeparation(grid.LayerId, candidate, placedCenters, minDist))
                {
                    continue;
                }

                int score = EvaluateStartCandidateScore(grid, candidate, profile);
                if (score > bestScore)
                {
                    bestScore = score;
                    bestCoord = candidate;
                }
            }

            if (bestScore > int.MinValue)
            {
                return bestCoord;
            }
        }

        // 폴백: 스캔라인 결정론적 탐색으로 기존 거점과 겹치지 않는 첫 좌표 선택
        for (int y = minY; y < maxY; y++)
        {
            for (int x = minX; x < maxX; x++)
            {
                var candidate = new TileCoord(x, y);
                if (SatisfiesStartSeparation(grid.LayerId, candidate, placedCenters, 9))
                {
                    return candidate;
                }
            }
        }

        return bestCoord;
    }

    private static bool SatisfiesStartSeparation(
        MapLayerId layerId,
        TileCoord candidate,
        List<(MapLayerId LayerId, TileCoord Center)> placedCenters,
        int minManhattanDist)
    {
        for (int i = 0; i < placedCenters.Count; i++)
        {
            // 지상과 지하는 같은 좌표계를 공유하므로 다른 층 세력과도 최소 10칸 이상 이격해 출입구 충돌 방지
            int required = placedCenters[i].LayerId == layerId ? minManhattanDist : 10;
            if (placedCenters[i].Center.ManhattanDistanceTo(candidate) < required)
            {
                return false;
            }
        }

        return true;
    }

    private static int EvaluateStartCandidateScore(MapLayerGrid grid, TileCoord center, SpeciesTerrainProfile profile)
    {
        TileCell centerCell = grid.GetCell(center);
        if (!profile.RequiresCoastalOceanStart &&
            grid.LayerId.Type == MapLayerType.Surface &&
            centerCell.BaseTerrain is BaseTerrainType.DeepOcean or BaseTerrainType.Lake)
        {
            return -500;
        }

        int friendlyCount = 0;
        int landCount = 0;
        int waterCount = 0;

        for (int dy = -StartBoxRadius; dy <= StartBoxRadius; dy++)
        {
            for (int dx = -StartBoxRadius; dx <= StartBoxRadius; dx++)
            {
                var c = new TileCoord(center.X + dx, center.Y + dy);
                if (!grid.IsInBounds(c))
                {
                    continue;
                }

                TileCell cell = grid.GetCell(c);
                if (SpeciesTerrainAffinityCatalog.EvaluateAffinity(profile.Species, cell) == TerrainAffinityType.Friendly)
                {
                    friendlyCount++;
                }

                if (cell.BaseTerrain is BaseTerrainType.Coast or BaseTerrainType.DeepOcean)
                {
                    waterCount++;
                }
                else
                {
                    landCount++;
                }
            }
        }

        if (profile.RequiresCoastalOceanStart)
        {
            // 트리톤: 해안/심해와 연안 육지가 공존하는 해안선을 최우선 선호
            bool hasInterface = waterCount >= 12 && landCount >= 8;
            return (friendlyCount * 10) + (hasInterface ? 400 : 0);
        }

        return (friendlyCount * 10) + (landCount * 2);
    }

    private static void EnforceStartBoxFriendlyAndCapital(
        MapLayerGrid grid,
        TileCoord center,
        int godId,
        SpeciesTerrainProfile profile,
        DeterministicRng rng)
    {
        // 중심 거점 및 직교 십자(+) 5칸은 암반벽 없이 즉시 이동 가능한 우호 지형으로 초기화
        BaseTerrainType primaryTerrain = profile.StartFriendlyBaseTerrains[0];
        for (int dy = -1; dy <= 1; dy++)
        {
            for (int dx = -1; dx <= 1; dx++)
            {
                var c = new TileCoord(center.X + dx, center.Y + dy);
                if (!grid.IsInBounds(c))
                {
                    continue;
                }

                ref TileCell nearCell = ref grid.GetCellRef(c);
                if (nearCell.IsBlockedBySolidBedrock)
                {
                    nearCell.Feature = SpecialFeatureType.None;
                }

                if (dx == 0 && dy == 0)
                {
                    nearCell.BaseTerrain = primaryTerrain;
                    nearCell.Feature = SpecialFeatureType.None;
                    nearCell.Deposit = ResourceDepositType.None;
                    nearCell.OwnerGodId = (short)godId;
                }
            }
        }

        // 균인족 시작 구역에는 우호 생태 특성인 거대 발광 버섯림도 자연스럽게 일부 배치
        if (profile.Species == SpeciesType.Myconid)
        {
            for (int dy = -2; dy <= 2; dy++)
            {
                for (int dx = -2; dx <= 2; dx++)
                {
                    if ((dx == 0 && dy == 0) || rng.NextInt(0, 100) >= 45)
                    {
                        continue;
                    }

                    var c = new TileCoord(center.X + dx, center.Y + dy);
                    if (grid.IsInBounds(c))
                    {
                        ref TileCell cell = ref grid.GetCellRef(c);
                        cell.BaseTerrain = BaseTerrainType.CavernFloor;
                        cell.Feature = SpecialFeatureType.BioluminescentMushroomGrove;
                    }
                }
            }
        }

        GuaranteeMinimumFriendlyTilesInBox(grid, center, profile);
    }

    private static void GuaranteeMinimumFriendlyTilesInBox(
        MapLayerGrid grid,
        TileCoord center,
        SpeciesTerrainProfile profile)
    {
        var nonFriendlyCoords = new List<TileCoord>(81);
        int totalTiles = 0;
        int friendlyTiles = 0;

        for (int dy = -StartBoxRadius; dy <= StartBoxRadius; dy++)
        {
            for (int dx = -StartBoxRadius; dx <= StartBoxRadius; dx++)
            {
                var coord = new TileCoord(center.X + dx, center.Y + dy);
                if (!grid.IsInBounds(coord))
                {
                    continue;
                }

                totalTiles++;
                TileCell cell = grid.GetCell(coord);
                if (SpeciesTerrainAffinityCatalog.EvaluateAffinity(profile.Species, cell) == TerrainAffinityType.Friendly)
                {
                    friendlyTiles++;
                }
                else if (!cell.HasPortal)
                {
                    nonFriendlyCoords.Add(coord);
                }
            }
        }

        // 50% 이상(81칸 기준 최소 41칸, 여유분 포함 45칸 목표) 보장
        int targetFriendly = Math.Min(totalTiles, Math.Max((totalTiles / 2) + 1, (totalTiles * 56) / 100));
        if (friendlyTiles >= targetFriendly)
        {
            return;
        }

        nonFriendlyCoords.Sort((a, b) =>
        {
            int distCmp = a.ManhattanDistanceTo(center).CompareTo(b.ManhattanDistanceTo(center));
            if (distCmp != 0)
            {
                return distCmp;
            }

            int yCmp = a.Y.CompareTo(b.Y);
            return yCmp != 0 ? yCmp : a.X.CompareTo(b.X);
        });

        IReadOnlyList<BaseTerrainType> palette = profile.StartFriendlyBaseTerrains;
        int convertIndex = 0;
        while (friendlyTiles < targetFriendly && convertIndex < nonFriendlyCoords.Count)
        {
            TileCoord target = nonFriendlyCoords[convertIndex];
            ref TileCell cell = ref grid.GetCellRef(target);

            cell.BaseTerrain = palette[convertIndex % palette.Count];
            cell.Feature = SpecialFeatureType.None;
            cell.Deposit = ResourceDepositType.None;

            friendlyTiles++;
            convertIndex++;
        }
    }

    private static List<FactionStartPlacement> RecountAndGuaranteeStartFriendlyRatio(
        List<FactionStartPlacement> placements,
        MapLayerGrid surface,
        MapLayerGrid underground)
    {
        var updated = new List<FactionStartPlacement>(placements.Count);
        foreach (FactionStartPlacement p in placements)
        {
            MapLayerGrid grid = p.StartLayer.Type == MapLayerType.Underground ? underground : surface;
            SpeciesTerrainProfile profile = SpeciesTerrainAffinityCatalog.GetProfile(p.Species);

            GuaranteeMinimumFriendlyTilesInBox(grid, p.CenterCoord, profile);
            (int total, int friendly) = CountStartBoxFriendly(grid, p.CenterCoord, p.Species);

            updated.Add(new FactionStartPlacement
            {
                GodId = p.GodId,
                Species = p.Species,
                StartLayer = p.StartLayer,
                CenterCoord = p.CenterCoord,
                TotalTilesInStartBox = total,
                FriendlyTileCountInStartBox = friendly
            });
        }

        return updated;
    }

    private static (int TotalCount, int FriendlyCount) CountStartBoxFriendly(
        MapLayerGrid grid,
        TileCoord center,
        SpeciesType species)
    {
        int total = 0;
        int friendly = 0;

        for (int dy = -StartBoxRadius; dy <= StartBoxRadius; dy++)
        {
            for (int dx = -StartBoxRadius; dx <= StartBoxRadius; dx++)
            {
                var coord = new TileCoord(center.X + dx, center.Y + dy);
                if (!grid.IsInBounds(coord))
                {
                    continue;
                }

                total++;
                if (SpeciesTerrainAffinityCatalog.EvaluateAffinity(species, grid.GetCell(coord)) == TerrainAffinityType.Friendly)
                {
                    friendly++;
                }
            }
        }

        return (total, friendly);
    }

    #endregion

    #region Stage 3: Portal Placement & 1:1 Bidirectional Binding

    private static List<PortalLink> PlaceAllPortals(
        List<FactionStartPlacement> startPlacements,
        MapLayerGrid surface,
        MapLayerGrid underground,
        List<MapLayerGrid> habitatCaves,
        List<MapLayerGrid> eventCaves,
        HashSet<(MapLayerId LayerId, TileCoord Coord)> protectedStartBoxes,
        DeterministicRng rng)
    {
        var portalLinks = new List<PortalLink>();
        short nextPortalId = 0;

        // 3A. 지하 시작 종족의 시작 9×9 내부(외곽)에 지상으로 통하는 지하 출입구 최소 1개 확정 배치
        foreach (FactionStartPlacement start in startPlacements)
        {
            if (start.StartLayer.Type != MapLayerType.Underground)
            {
                continue;
            }

            TileCoord underCoord = PickUndergroundStartExitCoord(underground, start.CenterCoord);
            TileCoord surfCoord = FindOrPrepareSurfaceHostForPortal(
                surface,
                start.CenterCoord,
                SpecialFeatureType.UndergroundEntrance,
                protectedStartBoxes,
                maxSearchRadius: Math.Max(surface.Width, surface.Height));

            PortalLink exitLink = BindPortalPair(
                nextPortalId++,
                SpecialFeatureType.UndergroundEntrance,
                surface,
                surfCoord,
                underground,
                underCoord,
                isImmediateEventCave: false);
            portalLinks.Add(exitLink);
        }

        // 3B. 월드 전역 추가 지하 출입구 균등 분산 배치
        int targetUndergroundPortals = Math.Clamp((surface.Width + surface.Height) / 45, 3, 14);
        for (int i = 0; i < targetUndergroundPortals; i++)
        {
            if (!TryPickRandomSurfaceHostCoord(surface, SpecialFeatureType.UndergroundEntrance, protectedStartBoxes, rng, out TileCoord surfCoord))
            {
                continue;
            }

            TileCoord underCoord = FindNearestAvailableSubterraneanLanding(underground, surfCoord, protectedStartBoxes);
            PortalLink link = BindPortalPair(
                nextPortalId++,
                SpecialFeatureType.UndergroundEntrance,
                surface,
                surfCoord,
                underground,
                underCoord,
                isImmediateEventCave: false);
            portalLinks.Add(link);
        }

        // 3C. 거주지형 동굴(HabitatCave): 각 거대 동굴마다 복수(3~4개)의 지상 출입구를 서로 다른 구역에 1:1 연결
        foreach (MapLayerGrid habitatCave in habitatCaves)
        {
            (int qx, int qy)[] anchorRatios =
            [
                (1, 1),
                (3, 1),
                (1, 3),
                (3, 3)
            ];

            for (int q = 0; q < anchorRatios.Length; q++)
            {
                if (!TryPickRandomSurfaceHostCoord(surface, SpecialFeatureType.CaveEntranceHabitat, protectedStartBoxes, rng, out TileCoord surfCoord))
                {
                    continue;
                }

                var desiredCaveTarget = new TileCoord(
                    Math.Clamp((habitatCave.Width * anchorRatios[q].qx) / 4, 2, habitatCave.Width - 3),
                    Math.Clamp((habitatCave.Height * anchorRatios[q].qy) / 4, 2, habitatCave.Height - 3));

                TileCoord caveCoord = FindNearestAvailableSubterraneanLanding(habitatCave, desiredCaveTarget, protectedStartBoxes);
                PortalLink link = BindPortalPair(
                    nextPortalId++,
                    SpecialFeatureType.CaveEntranceHabitat,
                    surface,
                    surfCoord,
                    habitatCave,
                    caveCoord,
                    isImmediateEventCave: false);
                portalLinks.Add(link);
            }
        }

        // 3D. 이벤트형 동굴(EventCave): 각 포켓 동굴마다 지상 출입구 정확히 1개만 1:1 연결
        foreach (MapLayerGrid eventCave in eventCaves)
        {
            TileCoord surfCoord;
            if (!TryPickRandomSurfaceHostCoord(surface, SpecialFeatureType.CaveEntranceEvent, protectedStartBoxes, rng, out surfCoord))
            {
                var fallbackAnchor = new TileCoord(
                    rng.NextInt(2, surface.Width - 2),
                    rng.NextInt(2, surface.Height - 2));
                surfCoord = FindOrPrepareSurfaceHostForPortal(
                    surface,
                    fallbackAnchor,
                    SpecialFeatureType.CaveEntranceEvent,
                    protectedStartBoxes,
                    maxSearchRadius: Math.Max(surface.Width, surface.Height));
            }

            var pocketEntry = new TileCoord(eventCave.Width / 2, eventCave.Height - 2);
            PortalLink link = BindPortalPair(
                nextPortalId++,
                SpecialFeatureType.CaveEntranceEvent,
                surface,
                surfCoord,
                eventCave,
                pocketEntry,
                isImmediateEventCave: true);
            portalLinks.Add(link);
        }

        return portalLinks;
    }

    private static TileCoord PickUndergroundStartExitCoord(MapLayerGrid underground, TileCoord startCenter)
    {
        // 시작 중심(수도)과 겹치지 않으면서 시작 9×9 내부(거리 2~3)에 출입구를 배치
        (int Dx, int Dy)[] offsets =
        [
            (2, 0), (-2, 0), (0, 2), (0, -2),
            (3, 0), (-3, 0), (0, 3), (0, -3),
            (2, 2), (-2, 2), (2, -2), (-2, -2)
        ];

        for (int i = 0; i < offsets.Length; i++)
        {
            var candidate = new TileCoord(startCenter.X + offsets[i].Dx, startCenter.Y + offsets[i].Dy);
            if (underground.IsInBounds(candidate) && !underground.GetCell(candidate).HasPortal)
            {
                return candidate;
            }
        }

        return new TileCoord(startCenter.X + 1, startCenter.Y);
    }

    private static TileCoord FindOrPrepareSurfaceHostForPortal(
        MapLayerGrid surface,
        TileCoord preferredCoord,
        SpecialFeatureType portalFeature,
        HashSet<(MapLayerId LayerId, TileCoord Coord)> protectedStartBoxes,
        int maxSearchRadius)
    {
        TileCoord? landFallback = null;

        for (int radius = 0; radius <= maxSearchRadius; radius++)
        {
            for (int dy = -radius; dy <= radius; dy++)
            {
                for (int dx = -radius; dx <= radius; dx++)
                {
                    if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != radius)
                    {
                        continue;
                    }

                    var c = new TileCoord(preferredCoord.X + dx, preferredCoord.Y + dy);
                    if (!IsInteriorSafeCoord(surface, c) ||
                        protectedStartBoxes.Contains((surface.LayerId, c)))
                    {
                        continue;
                    }

                    TileCell cell = surface.GetCell(c);
                    if (cell.HasPortal || cell.OwnerGodId != TileCell.UnownedGodId)
                    {
                        continue;
                    }

                    if (TerrainCompatibilityMatrix.IsFeatureAllowed(MapLayerType.Surface, cell.BaseTerrain, portalFeature))
                    {
                        return c;
                    }

                    if (landFallback is null && cell.BaseTerrain != BaseTerrainType.DeepOcean)
                    {
                        landFallback = c;
                    }
                }
            }
        }

        // 반경 내 자연 산/언덕이 전혀 없는 극단적 해양 시드일 경우 후보 타일 1칸을 구릉(Hills)으로 융기시켜 화이트리스트 준수
        TileCoord target = landFallback ?? FindFirstUnprotectedInteriorCoord(surface, protectedStartBoxes);
        ref TileCell targetCell = ref surface.GetCellRef(target);
        targetCell.BaseTerrain = BaseTerrainType.Hills;
        targetCell.Deposit = ResourceDepositType.None;
        targetCell.Feature = SpecialFeatureType.None;
        return target;
    }

    private static bool TryPickRandomSurfaceHostCoord(
        MapLayerGrid surface,
        SpecialFeatureType portalFeature,
        HashSet<(MapLayerId LayerId, TileCoord Coord)> protectedStartBoxes,
        DeterministicRng rng,
        out TileCoord chosen)
    {
        for (int attempt = 0; attempt < 96; attempt++)
        {
            int x = rng.NextInt(2, surface.Width - 2);
            int y = rng.NextInt(2, surface.Height - 2);
            var candidate = new TileCoord(x, y);

            if (protectedStartBoxes.Contains((surface.LayerId, candidate)))
            {
                continue;
            }

            TileCell cell = surface.GetCell(candidate);
            if (!cell.HasPortal &&
                cell.Feature == SpecialFeatureType.None &&
                TerrainCompatibilityMatrix.IsFeatureAllowed(MapLayerType.Surface, cell.BaseTerrain, portalFeature))
            {
                chosen = candidate;
                return true;
            }
        }

        chosen = default;
        return false;
    }

    private static TileCoord FindNearestAvailableSubterraneanLanding(
        MapLayerGrid subGrid,
        TileCoord preferred,
        HashSet<(MapLayerId LayerId, TileCoord Coord)> protectedStartBoxes)
    {
        int clampedX = Math.Clamp(preferred.X, 2, subGrid.Width - 3);
        int clampedY = Math.Clamp(preferred.Y, 2, subGrid.Height - 3);
        var origin = new TileCoord(clampedX, clampedY);

        int maxRadius = Math.Max(subGrid.Width, subGrid.Height);
        for (int radius = 0; radius <= maxRadius; radius++)
        {
            for (int dy = -radius; dy <= radius; dy++)
            {
                for (int dx = -radius; dx <= radius; dx++)
                {
                    if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != radius)
                    {
                        continue;
                    }

                    var c = new TileCoord(origin.X + dx, origin.Y + dy);
                    if (!IsInteriorSafeCoord(subGrid, c) ||
                        protectedStartBoxes.Contains((subGrid.LayerId, c)))
                    {
                        continue;
                    }

                    TileCell cell = subGrid.GetCell(c);
                    if (!cell.HasPortal && cell.OwnerGodId == TileCell.UnownedGodId)
                    {
                        return c;
                    }
                }
            }
        }

        return origin;
    }

    private static PortalLink BindPortalPair(
        short portalId,
        SpecialFeatureType entranceType,
        MapLayerGrid sourceGrid,
        TileCoord sourceCoord,
        MapLayerGrid targetGrid,
        TileCoord targetCoord,
        bool isImmediateEventCave)
    {
        EnsureLandingPadPassable(sourceGrid, sourceCoord);
        EnsureLandingPadPassable(targetGrid, targetCoord);

        ref TileCell srcCell = ref sourceGrid.GetCellRef(sourceCoord);
        srcCell.Feature = entranceType;
        srcCell.Deposit = ResourceDepositType.None;
        srcCell.PortalId = portalId;

        ref TileCell dstCell = ref targetGrid.GetCellRef(targetCoord);
        if (targetGrid.LayerId.IsSubterranean)
        {
            dstCell.BaseTerrain = BaseTerrainType.CavernFloor;
        }

        dstCell.Feature = entranceType;
        dstCell.Deposit = ResourceDepositType.None;
        dstCell.PortalId = portalId;

        return new PortalLink
        {
            PortalId = portalId,
            EntranceType = entranceType,
            SourceLayer = sourceGrid.LayerId,
            SourceCoord = sourceCoord,
            TargetLayer = targetGrid.LayerId,
            TargetCoord = targetCoord,
            IsImmediateEventCave = isImmediateEventCave,
            FirstVisitedGodBitmask = 0UL
        };
    }

    private static void EnsureLandingPadPassable(MapLayerGrid grid, TileCoord portalCoord)
    {
        if (grid.LayerId.IsSubterranean)
        {
            // 도착점 및 직교 인접 타일의 암반벽을 제거하여 최초 진입 3×3 개방 시 고립을 원천 방지
            for (int dy = -1; dy <= 1; dy++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    var c = new TileCoord(portalCoord.X + dx, portalCoord.Y + dy);
                    if (!grid.IsInBounds(c))
                    {
                        continue;
                    }

                    // 외곽 테두리(0, Width-1)는 포켓 동굴 폐쇄성을 위해 건드리지 않고 직교 십자 내부만 개방
                    bool isBorder = c.X == 0 || c.Y == 0 || c.X == grid.Width - 1 || c.Y == grid.Height - 1;
                    if (isBorder && c != portalCoord)
                    {
                        continue;
                    }

                    ref TileCell cell = ref grid.GetCellRef(c);
                    if (cell.Feature == SpecialFeatureType.SolidBedrock ||
                        cell.Feature == SpecialFeatureType.AbyssalChasm)
                    {
                        cell.Feature = SpecialFeatureType.None;
                    }
                }
            }
        }
    }

    private static bool IsInteriorSafeCoord(MapLayerGrid grid, TileCoord coord) =>
        coord.X >= 1 && coord.X < grid.Width - 1 &&
        coord.Y >= 1 && coord.Y < grid.Height - 1;

    private static TileCoord FindFirstUnprotectedInteriorCoord(
        MapLayerGrid grid,
        HashSet<(MapLayerId LayerId, TileCoord Coord)> protectedStartBoxes)
    {
        for (int y = 2; y < grid.Height - 2; y++)
        {
            for (int x = 2; x < grid.Width - 2; x++)
            {
                var c = new TileCoord(x, y);
                if (!protectedStartBoxes.Contains((grid.LayerId, c)) && !grid.GetCell(c).HasPortal)
                {
                    return c;
                }
            }
        }

        return new TileCoord(1, 1);
    }

    #endregion

    #region Stage 4: Whitelist Resource Deposits & Special Features

    private static void PopulateFeaturesAndDeposits(
        MapLayerGrid surface,
        MapLayerGrid underground,
        List<MapLayerGrid> habitatCaves,
        List<MapLayerGrid> eventCaves,
        HashSet<(MapLayerId LayerId, TileCoord Coord)> protectedStartBoxes,
        DeterministicRng rng)
    {
        PopulateSurfaceFeaturesAndDeposits(surface, protectedStartBoxes, rng);
        PopulateSubterraneanFeaturesAndDeposits(underground, protectedStartBoxes, rng, allowHeartOfEarth: true);

        foreach (MapLayerGrid habitatCave in habitatCaves)
        {
            PopulateSubterraneanFeaturesAndDeposits(habitatCave, protectedStartBoxes, rng, allowHeartOfEarth: false);
        }

        foreach (MapLayerGrid eventCave in eventCaves)
        {
            PopulateEventCaveRewards(eventCave, rng);
        }
    }

    private static void PopulateSurfaceFeaturesAndDeposits(
        MapLayerGrid surface,
        HashSet<(MapLayerId LayerId, TileCoord Coord)> protectedStartBoxes,
        DeterministicRng rng)
    {
        SpecialFeatureType[] surfaceSpecialCandidates =
        [
            SpecialFeatureType.SacredGround,
            SpecialFeatureType.ManaLeyline,
            SpecialFeatureType.FloatingMonolith,
            SpecialFeatureType.FieldOfFallenGods,
            SpecialFeatureType.EternalGlacierCitadel,
            SpecialFeatureType.MirageOasisPalace,
            SpecialFeatureType.AbyssalTrenchShrine,
            SpecialFeatureType.AncientTempleRuins,
            SpecialFeatureType.SealedRegaliaAltar,
            SpecialFeatureType.RoyalNecropolis,
            SpecialFeatureType.FallenStarCrater,
            SpecialFeatureType.ElderDragonsLair
        ];

        bool worldTreePlaced = false;
        var matchingFeatures = new List<SpecialFeatureType>(surfaceSpecialCandidates.Length);

        for (int y = 0; y < surface.Height; y++)
        {
            for (int x = 0; x < surface.Width; x++)
            {
                var coord = new TileCoord(x, y);
                ref TileCell cell = ref surface.GetCellRef(coord);
                if (cell.Feature != SpecialFeatureType.None || cell.HasPortal)
                {
                    continue;
                }

                bool inStartBox = protectedStartBoxes.Contains((surface.LayerId, coord));

                // 시작 9×9 외부 탐험 구역에만 판타지 특수 지형 배치
                if (!inStartBox)
                {
                    if (!worldTreePlaced &&
                        TerrainCompatibilityMatrix.IsFeatureAllowed(MapLayerType.Surface, cell.BaseTerrain, SpecialFeatureType.WorldTreeGrove) &&
                        rng.NextInt(0, 1000) < 3)
                    {
                        cell.Feature = SpecialFeatureType.WorldTreeGrove;
                        worldTreePlaced = true;
                        continue;
                    }

                    if (rng.NextInt(0, 1000) < 22)
                    {
                        matchingFeatures.Clear();
                        for (int i = 0; i < surfaceSpecialCandidates.Length; i++)
                        {
                            if (TerrainCompatibilityMatrix.IsFeatureAllowed(MapLayerType.Surface, cell.BaseTerrain, surfaceSpecialCandidates[i]))
                            {
                                matchingFeatures.Add(surfaceSpecialCandidates[i]);
                            }
                        }

                        if (matchingFeatures.Count > 0)
                        {
                            cell.Feature = matchingFeatures[rng.NextInt(0, matchingFeatures.Count)];
                        }
                    }
                }

                // 화이트리스트 매장 자원 배치 (수도 정중앙 타일은 제외)
                if (cell.OwnerGodId == TileCell.UnownedGodId && rng.NextInt(0, 1000) < 135)
                {
                    IReadOnlyList<ResourceDepositType> allowedDeposits =
                        TerrainCompatibilityMatrix.GetAllowedDeposits(cell.BaseTerrain, cell.Feature);
                    if (allowedDeposits.Count > 0)
                    {
                        cell.Deposit = allowedDeposits[rng.NextInt(0, allowedDeposits.Count)];
                    }
                }
            }
        }
    }

    private static void PopulateSubterraneanFeaturesAndDeposits(
        MapLayerGrid subGrid,
        HashSet<(MapLayerId LayerId, TileCoord Coord)> protectedStartBoxes,
        DeterministicRng rng,
        bool allowHeartOfEarth)
    {
        SpecialFeatureType[] subCandidates =
        [
            SpecialFeatureType.BioluminescentMushroomGrove,
            SpecialFeatureType.SubterraneanRiver,
            SpecialFeatureType.StalactiteLabyrinth,
            SpecialFeatureType.AbyssalChasm,
            SpecialFeatureType.MagmaVein,
            SpecialFeatureType.ResonantCrystalCavern,
            SpecialFeatureType.AncientWebWarren,
            SpecialFeatureType.SunkenSubterraneanRuin,
            SpecialFeatureType.SacredGround,
            SpecialFeatureType.ManaLeyline,
            SpecialFeatureType.SealedRegaliaAltar
        ];

        int heartOfEarthPlaced = 0;
        var matchingFeatures = new List<SpecialFeatureType>(subCandidates.Length);

        for (int y = 0; y < subGrid.Height; y++)
        {
            for (int x = 0; x < subGrid.Width; x++)
            {
                var coord = new TileCoord(x, y);
                ref TileCell cell = ref subGrid.GetCellRef(coord);
                if (cell.HasPortal)
                {
                    continue;
                }

                // 암반벽 일부에는 철·구리 광맥 매장
                if (cell.Feature == SpecialFeatureType.SolidBedrock)
                {
                    if (rng.NextInt(0, 1000) < 110 &&
                        TerrainCompatibilityMatrix.IsDepositAllowed(cell.BaseTerrain, ResourceDepositType.IronAndCopperVein, cell.Feature))
                    {
                        cell.Deposit = ResourceDepositType.IronAndCopperVein;
                    }

                    continue;
                }

                if (cell.Feature != SpecialFeatureType.None)
                {
                    continue;
                }

                bool inStartBox = protectedStartBoxes.Contains((subGrid.LayerId, coord));
                if (!inStartBox)
                {
                    if (allowHeartOfEarth &&
                        heartOfEarthPlaced < 2 &&
                        TerrainCompatibilityMatrix.IsFeatureAllowed(subGrid.LayerId.Type, cell.BaseTerrain, SpecialFeatureType.HeartOfTheEarth) &&
                        rng.NextInt(0, 1000) < 2)
                    {
                        cell.Feature = SpecialFeatureType.HeartOfTheEarth;
                        heartOfEarthPlaced++;
                    }
                    else if (rng.NextInt(0, 1000) < 65)
                    {
                        // 출입구 주변 3×3은 심연 균열로 막히지 않도록 보호
                        matchingFeatures.Clear();
                        for (int i = 0; i < subCandidates.Length; i++)
                        {
                            SpecialFeatureType cand = subCandidates[i];
                            if (cand == SpecialFeatureType.AbyssalChasm && IsNearAnyPortal(subGrid, coord, 2))
                            {
                                continue;
                            }

                            if (TerrainCompatibilityMatrix.IsFeatureAllowed(subGrid.LayerId.Type, cell.BaseTerrain, cand))
                            {
                                matchingFeatures.Add(cand);
                            }
                        }

                        if (matchingFeatures.Count > 0)
                        {
                            cell.Feature = matchingFeatures[rng.NextInt(0, matchingFeatures.Count)];
                        }
                    }
                }

                if (cell.OwnerGodId == TileCell.UnownedGodId && rng.NextInt(0, 1000) < 125)
                {
                    IReadOnlyList<ResourceDepositType> allowedDeposits =
                        TerrainCompatibilityMatrix.GetAllowedDeposits(cell.BaseTerrain, cell.Feature);
                    if (allowedDeposits.Count > 0)
                    {
                        cell.Deposit = allowedDeposits[rng.NextInt(0, allowedDeposits.Count)];
                    }
                }
            }
        }
    }

    private static void PopulateEventCaveRewards(MapLayerGrid eventCave, DeterministicRng rng)
    {
        var center = new TileCoord(eventCave.Width / 2, eventCave.Height / 2);
        ref TileCell bossCell = ref eventCave.GetCellRef(center);

        if (!bossCell.HasPortal)
        {
            bossCell.BaseTerrain = BaseTerrainType.CavernFloor;
            SpecialFeatureType[] bossRewards =
            [
                SpecialFeatureType.SunkenSubterraneanRuin,
                SpecialFeatureType.ElderDragonsLair,
                SpecialFeatureType.ResonantCrystalCavern,
                SpecialFeatureType.SealedRegaliaAltar
            ];

            SpecialFeatureType reward = bossRewards[rng.NextInt(0, bossRewards.Length)];
            if (TerrainCompatibilityMatrix.IsFeatureAllowed(MapLayerType.EventCave, bossCell.BaseTerrain, reward))
            {
                bossCell.Feature = reward;
            }
        }

        for (int y = 1; y < eventCave.Height - 1; y++)
        {
            for (int x = 1; x < eventCave.Width - 1; x++)
            {
                var c = new TileCoord(x, y);
                ref TileCell cell = ref eventCave.GetCellRef(c);
                if (cell.HasPortal || cell.Feature == SpecialFeatureType.SolidBedrock || c == center)
                {
                    continue;
                }

                if (rng.NextInt(0, 100) < 30)
                {
                    IReadOnlyList<ResourceDepositType> deposits =
                        TerrainCompatibilityMatrix.GetAllowedDeposits(cell.BaseTerrain, cell.Feature);
                    if (deposits.Count > 0)
                    {
                        cell.Deposit = deposits[rng.NextInt(0, deposits.Count)];
                    }
                }
            }
        }
    }

    private static bool IsNearAnyPortal(MapLayerGrid grid, TileCoord coord, int radius)
    {
        for (int dy = -radius; dy <= radius; dy++)
        {
            for (int dx = -radius; dx <= radius; dx++)
            {
                var c = new TileCoord(coord.X + dx, coord.Y + dy);
                if (grid.IsInBounds(c) && grid.GetCell(c).HasPortal)
                {
                    return true;
                }
            }
        }

        return false;
    }

    #endregion

    #region Stage 5: BFS Terrain Clustering & Bilingual Region Naming

    private static List<RegionInfo> BuildAllLayerRegions(List<MapLayerGrid> layers, ulong seed)
    {
        var allRegions = new List<RegionInfo>();

        foreach (MapLayerGrid grid in layers.OrderBy(l => l.LayerId))
        {
            int total = grid.TotalCellCount;
            var queue = new int[total];
            ushort nextRegionId = 1;
            var fallbackRegionByTerrain = new Dictionary<BaseTerrainType, ushort>();

            for (int y = 0; y < grid.Height; y++)
            {
                for (int x = 0; x < grid.Width; x++)
                {
                    ref TileCell startCell = ref grid.GetCellRef(x, y);
                    if (startCell.RegionId != 0)
                    {
                        continue;
                    }

                    BaseTerrainType targetTerrain = startCell.BaseTerrain;
                    ushort assignedId;
                    bool createRegionEntry;

                    if (nextRegionId < ushort.MaxValue)
                    {
                        assignedId = nextRegionId++;
                        createRegionEntry = true;
                        fallbackRegionByTerrain.TryAdd(targetTerrain, assignedId);
                    }
                    else
                    {
                        assignedId = fallbackRegionByTerrain.TryGetValue(targetTerrain, out ushort existing)
                            ? existing
                            : (ushort)1;
                        createRegionEntry = false;
                    }

                    int head = 0;
                    int tail = 0;
                    startCell.RegionId = assignedId;
                    queue[tail++] = (y * grid.Width) + x;

                    while (head < tail)
                    {
                        int currIdx = queue[head++];
                        int cx = currIdx % grid.Width;
                        int cy = currIdx / grid.Width;

                        for (int d = 0; d < OrthogonalDirs.Length; d++)
                        {
                            int nx = cx + OrthogonalDirs[d].Dx;
                            int ny = cy + OrthogonalDirs[d].Dy;
                            if (!grid.IsInBounds(nx, ny))
                            {
                                continue;
                            }

                            ref TileCell neighbor = ref grid.GetCellRef(nx, ny);
                            if (neighbor.RegionId == 0 && neighbor.BaseTerrain == targetTerrain)
                            {
                                neighbor.RegionId = assignedId;
                                queue[tail++] = (ny * grid.Width) + nx;
                            }
                        }
                    }

                    if (createRegionEntry)
                    {
                        (string nameKo, string nameEn) = GenerateBilingualRegionName(
                            seed,
                            grid.LayerId,
                            assignedId,
                            targetTerrain);

                        allRegions.Add(new RegionInfo
                        {
                            RegionId = assignedId,
                            LayerId = grid.LayerId,
                            DominantTerrain = targetTerrain,
                            NameKo = nameKo,
                            NameEn = nameEn,
                            TileCount = tail
                        });
                    }
                }
            }
        }

        return allRegions;
    }

    private static (string NameKo, string NameEn) GenerateBilingualRegionName(
        ulong seed,
        MapLayerId layerId,
        ushort regionId,
        BaseTerrainType terrain)
    {
        int hash = IntegerNoise2D.HashPermille(
            seed ^ ((ulong)layerId.Type << 16) ^ (ulong)(uint)layerId.InstanceIndex,
            regionId,
            (int)terrain);

        (string prefixKo, string prefixEn) = layerId.IsSubterranean
            ? SubterraneanPrefixes[hash % SubterraneanPrefixes.Length]
            : SurfacePrefixes[hash % SurfacePrefixes.Length];

        (string nounKo, string nounEn) = GetTerrainNoun(terrain);
        return ($"{prefixKo} {nounKo}", $"{prefixEn} {nounEn}");
    }

    private static (string Ko, string En) GetTerrainNoun(BaseTerrainType terrain) => terrain switch
    {
        BaseTerrainType.Grassland => ("초원", "Plains"),
        BaseTerrainType.Hills => ("구릉지", "Highlands"),
        BaseTerrainType.Mountain => ("산맥", "Peaks"),
        BaseTerrainType.CliffsAndCanyon => ("대협곡", "Canyon"),
        BaseTerrainType.Forest => ("수림", "Woods"),
        BaseTerrainType.Jungle => ("밀림", "Jungle"),
        BaseTerrainType.Swamp => ("늪지", "Marsh"),
        BaseTerrainType.River => ("강유역", "Riverlands"),
        BaseTerrainType.Lake => ("호수", "Lake"),
        BaseTerrainType.Coast => ("연안", "Coast"),
        BaseTerrainType.DeepOcean => ("심해", "Deep"),
        BaseTerrainType.Desert => ("사막", "Desert"),
        BaseTerrainType.Badlands => ("황무지", "Badlands"),
        BaseTerrainType.Snowfield => ("설원", "Tundra"),
        BaseTerrainType.Volcano => ("화산대", "Caldera"),
        BaseTerrainType.CavernFloor => ("대공동", "Cavern"),
        BaseTerrainType.SubterraneanPassage => ("지하회랑", "Corridor"),
        _ => ("대지", "Reach")
    };

    #endregion

    #region Stage 6: Integrity Verification Helpers

    private static bool HasUndergroundEntranceNearStartBox(MapLayerGrid underground, TileCoord center)
    {
        // 시작 9×9 내부(|dx|<=4, |dy|<=4) 또는 직교 인접권(거리 5) 내 지하 출입구 존재 여부 검사
        const int searchRadius = StartBoxRadius + 1;
        for (int dy = -searchRadius; dy <= searchRadius; dy++)
        {
            for (int dx = -searchRadius; dx <= searchRadius; dx++)
            {
                var c = new TileCoord(center.X + dx, center.Y + dy);
                if (!underground.IsInBounds(c))
                {
                    continue;
                }

                TileCell cell = underground.GetCell(c);
                if (cell.HasPortal && cell.Feature == SpecialFeatureType.UndergroundEntrance)
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static void ValidatePortalEndpoint(
        WorldMapState state,
        short expectedPortalId,
        SpecialFeatureType expectedFeature,
        MapLayerId layerId,
        TileCoord coord)
    {
        MapLayerGrid grid = state.GetLayer(layerId);
        if (!grid.IsInBounds(coord))
        {
            throw new InvalidOperationException($"출입구 {expectedPortalId}의 좌표 ({coord.X},{coord.Y})가 레이어 {layerId} 범위를 벗어났습니다.");
        }

        TileCell portalCell = grid.GetCell(coord);
        if (portalCell.PortalId != expectedPortalId || portalCell.Feature != expectedFeature)
        {
            throw new InvalidOperationException(
                $"출입구 {expectedPortalId} 바인딩 불일치 — Layer={layerId}, Coord=({coord.X},{coord.Y}), " +
                $"ActualPortalId={portalCell.PortalId}, ActualFeature={portalCell.Feature}");
        }

        // 도착 3×3 영역 내 최소 1개 이상의 직교 인접 타일이 암반벽 없이 열려 있는지 확인
        int openNeighbors = 0;
        for (int d = 0; d < OrthogonalDirs.Length; d++)
        {
            var neighborCoord = new TileCoord(coord.X + OrthogonalDirs[d].Dx, coord.Y + OrthogonalDirs[d].Dy);
            if (!grid.IsInBounds(neighborCoord))
            {
                continue;
            }

            TileCell neighbor = grid.GetCell(neighborCoord);
            if (!neighbor.IsBlockedBySolidBedrock && neighbor.Feature != SpecialFeatureType.AbyssalChasm)
            {
                openNeighbors++;
            }
        }

        if (openNeighbors == 0)
        {
            throw new InvalidOperationException(
                $"출입구 {expectedPortalId}({layerId} {coord.X},{coord.Y})의 직교 4방향이 모두 장애물로 막혀 있습니다.");
        }
    }

    #endregion
}
