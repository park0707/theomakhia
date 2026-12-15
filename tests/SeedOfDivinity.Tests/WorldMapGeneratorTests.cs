using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.CompilerServices;
using SeedOfDivinity.Core.Civilization;
using SeedOfDivinity.Core.Map;
using SeedOfDivinity.Core.Setup;
using Xunit;
using Xunit.Abstractions;

namespace SeedOfDivinity.Tests;

/// <summary>
/// Milestone 1 멀티 레이어 월드맵 데이터 모델, 화이트리스트, 23종족 상성 및 6단계 절차적 월드 생성기를 검증하는 단위 테스트입니다.
/// </summary>
public class WorldMapGeneratorTests
{
    private readonly ITestOutputHelper _output;

    public WorldMapGeneratorTests(ITestOutputHelper output)
    {
        _output = output;
    }

    [Fact]
    public void Architecture_CoreAssemblyHasNoGodotDependency_AndTileCellIsCompactValueType()
    {
        var coreAssembly = typeof(ProceduralWorldGenerator).Assembly;
        var referencedNames = coreAssembly.GetReferencedAssemblies()
            .Select(a => a.Name ?? string.Empty)
            .ToArray();

        Assert.DoesNotContain(referencedNames, name => name.Contains("Godot", StringComparison.OrdinalIgnoreCase));
        Assert.True(typeof(TileCell).IsValueType);

        int tileCellSize = Unsafe.SizeOf<TileCell>();
        _output.WriteLine($"Unsafe.SizeOf<TileCell>() = {tileCellSize} bytes");
        Assert.InRange(tileCellSize, 8, 12);
    }

    [Fact]
    public void TerrainCompatibilityMatrix_BlocksIllogicalCombinations_AndAllowsCanonicalOnes()
    {
        // 절대 금지 조합 검증 (지형 속성 기획 3.2절)
        Assert.False(TerrainCompatibilityMatrix.IsDepositAllowed(BaseTerrainType.DeepOcean, ResourceDepositType.PrimevalTimberland));
        Assert.False(TerrainCompatibilityMatrix.IsDepositAllowed(BaseTerrainType.Coast, ResourceDepositType.IronAndCopperVein));
        Assert.False(TerrainCompatibilityMatrix.IsDepositAllowed(BaseTerrainType.Lake, ResourceDepositType.IronAndCopperVein));
        Assert.False(TerrainCompatibilityMatrix.IsDepositAllowed(BaseTerrainType.Desert, ResourceDepositType.SaltPanAndPearlReef));
        Assert.False(TerrainCompatibilityMatrix.IsDepositAllowed(BaseTerrainType.Desert, ResourceDepositType.AbundantFishery));
        Assert.False(TerrainCompatibilityMatrix.IsDepositAllowed(BaseTerrainType.Volcano, ResourceDepositType.FertileFarmland));
        Assert.False(TerrainCompatibilityMatrix.IsDepositAllowed(BaseTerrainType.Volcano, ResourceDepositType.PrimevalTimberland));
        Assert.False(TerrainCompatibilityMatrix.IsFeatureAllowed(MapLayerType.Surface, BaseTerrainType.DeepOcean, SpecialFeatureType.CaveEntranceEvent));
        Assert.False(TerrainCompatibilityMatrix.IsFeatureAllowed(MapLayerType.Surface, BaseTerrainType.DeepOcean, SpecialFeatureType.UndergroundEntrance));
        Assert.False(TerrainCompatibilityMatrix.IsFeatureAllowed(MapLayerType.Surface, BaseTerrainType.Grassland, SpecialFeatureType.HeartOfTheEarth));

        // 정합 허용 조합 검증
        Assert.True(TerrainCompatibilityMatrix.IsDepositAllowed(BaseTerrainType.Desert, ResourceDepositType.Oasis));
        Assert.True(TerrainCompatibilityMatrix.IsDepositAllowed(BaseTerrainType.Coast, ResourceDepositType.SaltPanAndPearlReef));
        Assert.True(TerrainCompatibilityMatrix.IsDepositAllowed(BaseTerrainType.DeepOcean, ResourceDepositType.AbundantFishery));
        Assert.True(TerrainCompatibilityMatrix.IsFeatureAllowed(MapLayerType.Surface, BaseTerrainType.DeepOcean, SpecialFeatureType.AbyssalTrenchShrine));
        Assert.True(TerrainCompatibilityMatrix.IsFeatureAllowed(MapLayerType.Underground, BaseTerrainType.CavernFloor, SpecialFeatureType.HeartOfTheEarth));
    }

    [Fact]
    public void SpeciesTerrainAffinityCatalog_CoversAll23Species_AndAppliesHazardImmunityRules()
    {
        foreach (SpeciesType species in Enum.GetValues<SpeciesType>())
        {
            SpeciesTerrainProfile profile = SpeciesTerrainAffinityCatalog.GetProfile(species);
            Assert.Equal(species, profile.Species);
            Assert.NotEmpty(profile.StartFriendlyBaseTerrains);

            bool expectedUnderground = species is SpeciesType.DuskElf or SpeciesType.Kobold or SpeciesType.Myconid;
            Assert.Equal(expectedUnderground, SpeciesTerrainAffinityCatalog.StartsUnderground(species));
        }

        // 환경 적대 지형이라도 우호 종족에게는 100% 면역 및 Friendly로 전환되는지 검증
        Assert.Equal(TerrainAffinityType.Hostile, SpeciesTerrainAffinityCatalog.EvaluateAffinity(SpeciesType.Human, BaseTerrainType.Desert));
        Assert.Equal(TerrainAffinityType.Friendly, SpeciesTerrainAffinityCatalog.EvaluateAffinity(SpeciesType.Djinn, BaseTerrainType.Desert));
        Assert.Equal(TerrainAffinityType.Friendly, SpeciesTerrainAffinityCatalog.EvaluateAffinity(SpeciesType.Revenant, BaseTerrainType.Desert));
        Assert.Equal(TerrainAffinityType.Friendly, SpeciesTerrainAffinityCatalog.EvaluateAffinity(SpeciesType.Jotnar, BaseTerrainType.Snowfield));
        Assert.Equal(TerrainAffinityType.Friendly, SpeciesTerrainAffinityCatalog.EvaluateAffinity(SpeciesType.Triton, BaseTerrainType.DeepOcean));
        Assert.Equal(TerrainAffinityType.Friendly, SpeciesTerrainAffinityCatalog.EvaluateAffinity(SpeciesType.Lizardfolk, BaseTerrainType.Swamp));

        // 골렘: 화산은 우호, 사막·설원은 환경 피해 완전 면역(Neutral)
        Assert.Equal(TerrainAffinityType.Friendly, SpeciesTerrainAffinityCatalog.EvaluateAffinity(SpeciesType.Golem, BaseTerrainType.Volcano));
        Assert.Equal(TerrainAffinityType.Neutral, SpeciesTerrainAffinityCatalog.EvaluateAffinity(SpeciesType.Golem, BaseTerrainType.Desert));
        Assert.Equal(TerrainAffinityType.Neutral, SpeciesTerrainAffinityCatalog.EvaluateAffinity(SpeciesType.Golem, BaseTerrainType.Snowfield));

        // 망자족: 타 신의 성지는 적대 판정
        Assert.Equal(
            TerrainAffinityType.Hostile,
            SpeciesTerrainAffinityCatalog.EvaluateAffinity(SpeciesType.Revenant, BaseTerrainType.Grassland, SpecialFeatureType.SacredGround));
    }

    [Fact]
    public void ProceduralWorldGenerator_Is100PercentDeterministic_EvenWhenInputFactionOrderDiffers()
    {
        var factionsOrdered = new[]
        {
            new FactionSeedSpec(0, SpeciesType.Human),
            new FactionSeedSpec(1, SpeciesType.DuskElf),
            new FactionSeedSpec(2, SpeciesType.Triton),
            new FactionSeedSpec(3, SpeciesType.Myconid)
        };

        var factionsShuffled = new[]
        {
            new FactionSeedSpec(3, SpeciesType.Myconid),
            new FactionSeedSpec(1, SpeciesType.DuskElf),
            new FactionSeedSpec(0, SpeciesType.Human),
            new FactionSeedSpec(2, SpeciesType.Triton)
        };

        WorldMapState worldA = ProceduralWorldGenerator.Generate(new WorldGenerationOptions
        {
            MapSeed = 20261213UL,
            Width = (int)WorldSizePreset.Small,
            Height = (int)WorldSizePreset.Small,
            Factions = factionsOrdered
        });

        WorldMapState worldB = ProceduralWorldGenerator.Generate(new WorldGenerationOptions
        {
            MapSeed = 20261213UL,
            Width = (int)WorldSizePreset.Small,
            Height = (int)WorldSizePreset.Small,
            Factions = factionsShuffled
        });

        Assert.Equal(worldA.OrderedLayerIds, worldB.OrderedLayerIds);
        Assert.Equal(worldA.PortalLinks.Count, worldB.PortalLinks.Count);
        Assert.Equal(worldA.Regions.Count, worldB.Regions.Count);

        foreach (MapLayerId layerId in worldA.OrderedLayerIds)
        {
            ReadOnlySpan<TileCell> spanA = worldA.GetLayer(layerId).AsReadOnlySpan();
            ReadOnlySpan<TileCell> spanB = worldB.GetLayer(layerId).AsReadOnlySpan();
            Assert.Equal(spanA.Length, spanB.Length);

            for (int i = 0; i < spanA.Length; i++)
            {
                Assert.Equal(spanA[i], spanB[i]);
            }
        }
    }

    [Fact]
    public void ProceduralWorldGenerator_All23Species_GuaranteeStartLayer_Friendly50PercentPlus_AndUndergroundExit()
    {
        SpeciesType[] allSpecies = Enum.GetValues<SpeciesType>();

        // 23종족 전체를 4~5개 세력 그룹으로 나누어 모두 실제 월드에 배치·검증
        int batchIndex = 0;
        for (int offset = 0; offset < allSpecies.Length; offset += 5)
        {
            var batchFactions = new List<FactionSeedSpec>();
            for (int i = 0; i < 5 && (offset + i) < allSpecies.Length; i++)
            {
                batchFactions.Add(new FactionSeedSpec(i, allSpecies[offset + i]));
            }

            WorldMapState state = ProceduralWorldGenerator.Generate(new WorldGenerationOptions
            {
                MapSeed = 50000UL + (ulong)(batchIndex * 997),
                Width = (int)WorldSizePreset.Small,
                Height = (int)WorldSizePreset.Small,
                Factions = batchFactions
            });

            Assert.Equal(batchFactions.Count, state.StartPlacements.Count);

            foreach (FactionStartPlacement placement in state.StartPlacements)
            {
                Assert.Equal(81, placement.TotalTilesInStartBox);
                Assert.True(
                    placement.FriendlyTileCountInStartBox >= 41,
                    $"종족 {placement.Species}의 시작 9×9 우호 타일이 41칸 미만입니다: {placement.FriendlyTileCountInStartBox}/81");

                bool shouldBeUnderground = SpeciesTerrainAffinityCatalog.StartsUnderground(placement.Species);
                Assert.Equal(
                    shouldBeUnderground ? MapLayerId.Underground : MapLayerId.Surface,
                    placement.StartLayer);
            }

            batchIndex++;
        }
    }

    [Fact]
    public void ProceduralWorldGenerator_PortalAndLayerStructure_SatisfiesEventCave1To1_HabitatMulti_AndBilingualRegions()
    {
        var config = new NewGameConfig
        {
            SelectedSpecies = SpeciesType.Kobold,
            WorldSize = WorldSizePreset.Standard, // 200x200
            RivalGodCount = 4,
            MapSeed = 88881234UL
        };

        WorldMapState state = ProceduralWorldGenerator.Generate(WorldGenerationOptions.FromNewGameConfig(config));

        // 이벤트형 동굴은 각각 정확히 1개의 출입구만 보유해야 함
        var eventCaveLayers = state.OrderedLayerIds.Where(id => id.Type == MapLayerType.EventCave).ToList();
        Assert.NotEmpty(eventCaveLayers);

        foreach (MapLayerId eventCaveId in eventCaveLayers)
        {
            var linksToThisEventCave = state.PortalLinks
                .Where(p => p.TargetLayer == eventCaveId || p.SourceLayer == eventCaveId)
                .ToList();

            Assert.Single(linksToThisEventCave);
            PortalLink link = linksToThisEventCave[0];
            Assert.True(link.IsImmediateEventCave);
            Assert.Equal(SpecialFeatureType.CaveEntranceEvent, link.EntranceType);

            Assert.True(link.TryGetDestination(link.SourceLayer, link.SourceCoord, out MapLayerId dstLayer, out TileCoord dstCoord));
            Assert.Equal(link.TargetLayer, dstLayer);
            Assert.Equal(link.TargetCoord, dstCoord);

            Assert.True(link.TryGetDestination(link.TargetLayer, link.TargetCoord, out MapLayerId backLayer, out TileCoord backCoord));
            Assert.Equal(link.SourceLayer, backLayer);
            Assert.Equal(link.SourceCoord, backCoord);
        }

        // 거주지형 동굴은 복수의 출입구가 연결되어야 함
        var habitatLayers = state.OrderedLayerIds.Where(id => id.Type == MapLayerType.HabitatCave).ToList();
        Assert.NotEmpty(habitatLayers);
        foreach (MapLayerId habitatId in habitatLayers)
        {
            int portalCount = state.PortalLinks.Count(p => p.TargetLayer == habitatId);
            Assert.True(portalCount >= 2, $"거주지형 동굴 {habitatId}에 연결된 출입구가 {portalCount}개뿐입니다.");
        }

        // 모든 RegionInfo가 한·영 지역명을 모두 보유해야 함
        Assert.NotEmpty(state.Regions);
        Assert.All(state.Regions, region =>
        {
            Assert.False(string.IsNullOrWhiteSpace(region.NameKo));
            Assert.False(string.IsNullOrWhiteSpace(region.NameEn));
            Assert.NotEqual(region.NameKo, region.NameEn);
            Assert.Equal(region.NameKo, region.GetDisplayName("ko"));
            Assert.Equal(region.NameEn, region.GetDisplayName("en"));
        });
    }

    [Fact]
    public void ProceduralWorldGenerator_Large300x300MultiLayer_ZeroWhitelistViolations_AndFastExecution()
    {
        var options = new WorldGenerationOptions
        {
            MapSeed = 20261204UL,
            Width = (int)WorldSizePreset.Large,  // 300
            Height = (int)WorldSizePreset.Large, // 300
            Factions =
            [
                new FactionSeedSpec(0, SpeciesType.Human),
                new FactionSeedSpec(1, SpeciesType.DuskElf),
                new FactionSeedSpec(2, SpeciesType.Triton),
                new FactionSeedSpec(3, SpeciesType.Djinn),
                new FactionSeedSpec(4, SpeciesType.Jotnar),
                new FactionSeedSpec(5, SpeciesType.Myconid)
            ]
        };

        var sw = Stopwatch.StartNew();
        WorldMapState largeWorld = ProceduralWorldGenerator.Generate(options);
        sw.Stop();

        _output.WriteLine(
            $"300x300 멀티 레이어 생성 완료: {sw.ElapsedMilliseconds} ms, " +
            $"레이어 수={largeWorld.OrderedLayerIds.Count}, 총 타일 수={largeWorld.TotalWorldCellCount:N0}, " +
            $"지역 군락 수={largeWorld.Regions.Count:N0}, 출입구 쌍={largeWorld.PortalLinks.Count}");

        Assert.Equal(300, largeWorld.SurfaceWidth);
        Assert.Equal(300, largeWorld.SurfaceHeight);
        Assert.True(largeWorld.TotalWorldCellCount >= 180_000);

        // 전 레이어 전수 화이트리스트 재확인 (0건 보장)
        int checkedCells = 0;
        foreach (MapLayerId layerId in largeWorld.OrderedLayerIds)
        {
            MapLayerGrid grid = largeWorld.GetLayer(layerId);
            ReadOnlySpan<TileCell> span = grid.AsReadOnlySpan();
            for (int i = 0; i < span.Length; i++)
            {
                Assert.True(TerrainCompatibilityMatrix.IsCellValid(layerId.Type, span[i]));
                checkedCells++;
            }
        }

        Assert.Equal(largeWorld.TotalWorldCellCount, checkedCells);
        Assert.True(sw.ElapsedMilliseconds < 3000, $"300x300 월드 생성 시간이 기준치(3000ms)를 초과했습니다: {sw.ElapsedMilliseconds} ms");
    }
}
