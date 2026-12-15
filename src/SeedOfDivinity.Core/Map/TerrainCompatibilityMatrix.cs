using System;
using System.Collections.Generic;

namespace SeedOfDivinity.Core.Map;

/// <summary>
/// 절차적 월드 생성 시 개연성에 어긋나는 기형적 타일(예: 바다의 벌목림, 사막의 해안 염전, 심해의 동굴 출입구 등)을
/// 원천 차단하기 위한 기본 지형 · 매장 자원 · 특수 지형 화이트리스트 검증 매트릭스입니다.
/// </summary>
public static class TerrainCompatibilityMatrix
{
    private static readonly Dictionary<BaseTerrainType, ResourceDepositType[]> AllowedDepositsByTerrain = CreateDepositTable();

    /// <summary>
    /// 지정된 공간 층 유형에 해당 기본 지형이 존재할 수 있는지 확인합니다.
    /// 지상층에는 지상 15종만, 동굴·지하층에는 동굴 바닥 및 통로 2종만 허용됩니다.
    /// </summary>
    public static bool IsBaseTerrainAllowedOnLayer(MapLayerType layerType, BaseTerrainType baseTerrain)
    {
        bool isSubterraneanTerrain = baseTerrain is BaseTerrainType.CavernFloor or BaseTerrainType.SubterraneanPassage;
        return layerType == MapLayerType.Surface ? !isSubterraneanTerrain : isSubterraneanTerrain;
    }

    /// <summary>
    /// 지정된 기본 지형(및 결합된 특수 지형) 위에 해당 매장 자원 산출지를 배치할 수 있는지 검증합니다.
    /// </summary>
    public static bool IsDepositAllowed(
        BaseTerrainType baseTerrain,
        ResourceDepositType deposit,
        SpecialFeatureType currentFeature = SpecialFeatureType.None)
    {
        if (deposit == ResourceDepositType.None)
        {
            return true;
        }

        // 층간 출입구 및 심연 균열 타일에는 일반 자원 산출지를 중복 배치하지 않음
        if (currentFeature is SpecialFeatureType.CaveEntranceEvent
            or SpecialFeatureType.CaveEntranceHabitat
            or SpecialFeatureType.UndergroundEntrance
            or SpecialFeatureType.AbyssalChasm)
        {
            return false;
        }

        // 암반벽 위에는 철·구리 광맥만 허용
        if (currentFeature == SpecialFeatureType.SolidBedrock)
        {
            return deposit == ResourceDepositType.IronAndCopperVein;
        }

        // 지하 동굴 바닥에서 약초·독초 군락은 '거대 발광 버섯림' 생태 특성과 결합될 때만 허용
        if (deposit == ResourceDepositType.MedicinalAndVenomFlora &&
            baseTerrain == BaseTerrainType.CavernFloor)
        {
            return currentFeature == SpecialFeatureType.BioluminescentMushroomGrove;
        }

        if (!AllowedDepositsByTerrain.TryGetValue(baseTerrain, out ResourceDepositType[]? allowedList))
        {
            return false;
        }

        for (int i = 0; i < allowedList.Length; i++)
        {
            if (allowedList[i] == deposit)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// 지정된 기본 지형에서 허용되는 매장 자원 후보 목록을 결정론적 순서로 반환합니다.
    /// </summary>
    public static IReadOnlyList<ResourceDepositType> GetAllowedDeposits(
        BaseTerrainType baseTerrain,
        SpecialFeatureType currentFeature = SpecialFeatureType.None)
    {
        if (!AllowedDepositsByTerrain.TryGetValue(baseTerrain, out ResourceDepositType[]? candidates) ||
            candidates.Length == 0)
        {
            return Array.Empty<ResourceDepositType>();
        }

        var filtered = new List<ResourceDepositType>(candidates.Length);
        for (int i = 0; i < candidates.Length; i++)
        {
            if (IsDepositAllowed(baseTerrain, candidates[i], currentFeature))
            {
                filtered.Add(candidates[i]);
            }
        }

        return filtered;
    }

    /// <summary>
    /// 지정된 공간 층과 기본 지형 위에 특정 특수 지형·특성·출입구를 배치할 수 있는지 검증합니다.
    /// </summary>
    public static bool IsFeatureAllowed(
        MapLayerType layerType,
        BaseTerrainType baseTerrain,
        SpecialFeatureType feature)
    {
        if (feature == SpecialFeatureType.None)
        {
            return true;
        }

        if (!IsBaseTerrainAllowedOnLayer(layerType, baseTerrain))
        {
            return false;
        }

        bool isSurface = layerType == MapLayerType.Surface;

        return feature switch
        {
            // 1. 거점 점유형 판타지 특수 지형 (8종)
            SpecialFeatureType.SacredGround =>
                (isSurface && baseTerrain is BaseTerrainType.Grassland or BaseTerrainType.Hills or BaseTerrainType.Forest or BaseTerrainType.Mountain) ||
                (!isSurface && baseTerrain == BaseTerrainType.CavernFloor),

            SpecialFeatureType.ManaLeyline =>
                baseTerrain is not (BaseTerrainType.River or BaseTerrainType.Lake or BaseTerrainType.Coast or BaseTerrainType.DeepOcean),

            SpecialFeatureType.WorldTreeGrove =>
                isSurface && baseTerrain is BaseTerrainType.Forest or BaseTerrainType.Jungle,

            SpecialFeatureType.FloatingMonolith =>
                isSurface && baseTerrain is BaseTerrainType.Mountain or BaseTerrainType.CliffsAndCanyon,

            SpecialFeatureType.FieldOfFallenGods =>
                isSurface && baseTerrain is BaseTerrainType.Badlands or BaseTerrainType.Desert or BaseTerrainType.Grassland,

            SpecialFeatureType.EternalGlacierCitadel =>
                isSurface && baseTerrain is BaseTerrainType.Snowfield or BaseTerrainType.Mountain,

            SpecialFeatureType.MirageOasisPalace =>
                isSurface && baseTerrain == BaseTerrainType.Desert,

            SpecialFeatureType.AbyssalTrenchShrine =>
                isSurface && baseTerrain == BaseTerrainType.DeepOcean,

            // 2. 발굴 · 클리어형 특수 지형 (5종)
            SpecialFeatureType.AncientTempleRuins =>
                isSurface && baseTerrain is BaseTerrainType.Forest or BaseTerrainType.Jungle or BaseTerrainType.Mountain or BaseTerrainType.Desert or BaseTerrainType.Grassland,

            SpecialFeatureType.SealedRegaliaAltar =>
                (isSurface && baseTerrain is BaseTerrainType.Volcano or BaseTerrainType.Mountain or BaseTerrainType.CliffsAndCanyon) ||
                (!isSurface && baseTerrain == BaseTerrainType.CavernFloor),

            SpecialFeatureType.RoyalNecropolis =>
                isSurface && baseTerrain is BaseTerrainType.Desert or BaseTerrainType.Badlands or BaseTerrainType.Hills,

            SpecialFeatureType.FallenStarCrater =>
                isSurface && baseTerrain is BaseTerrainType.Grassland or BaseTerrainType.Desert or BaseTerrainType.Snowfield or BaseTerrainType.Badlands,

            SpecialFeatureType.ElderDragonsLair =>
                (isSurface && baseTerrain is BaseTerrainType.Volcano or BaseTerrainType.Mountain or BaseTerrainType.CliffsAndCanyon) ||
                (layerType == MapLayerType.EventCave && baseTerrain == BaseTerrainType.CavernFloor),

            // 3. 동굴 · 지하 전용 지리 및 판타지 특성 (10종)
            SpecialFeatureType.SolidBedrock =>
                !isSurface && baseTerrain is BaseTerrainType.CavernFloor or BaseTerrainType.SubterraneanPassage,

            SpecialFeatureType.BioluminescentMushroomGrove =>
                !isSurface && baseTerrain == BaseTerrainType.CavernFloor,

            SpecialFeatureType.SubterraneanRiver =>
                !isSurface && baseTerrain == BaseTerrainType.CavernFloor,

            SpecialFeatureType.StalactiteLabyrinth =>
                !isSurface && baseTerrain is BaseTerrainType.CavernFloor or BaseTerrainType.SubterraneanPassage,

            SpecialFeatureType.AbyssalChasm =>
                !isSurface && baseTerrain is BaseTerrainType.CavernFloor or BaseTerrainType.SubterraneanPassage,

            SpecialFeatureType.MagmaVein =>
                !isSurface && baseTerrain == BaseTerrainType.CavernFloor,

            SpecialFeatureType.ResonantCrystalCavern =>
                !isSurface && baseTerrain == BaseTerrainType.CavernFloor,

            SpecialFeatureType.AncientWebWarren =>
                !isSurface && baseTerrain is BaseTerrainType.CavernFloor or BaseTerrainType.SubterraneanPassage,

            SpecialFeatureType.SunkenSubterraneanRuin =>
                !isSurface && baseTerrain == BaseTerrainType.CavernFloor,

            SpecialFeatureType.HeartOfTheEarth =>
                layerType == MapLayerType.Underground && baseTerrain == BaseTerrainType.CavernFloor,

            // 4. 층간 출입구 특수 지형 (3종 — 지상 호스트 지형 및 반대편 동굴/지하 도착 지형 양측 허용)
            SpecialFeatureType.CaveEntranceEvent =>
                (isSurface && baseTerrain is BaseTerrainType.Mountain or BaseTerrainType.Hills or BaseTerrainType.CliffsAndCanyon or BaseTerrainType.Forest or BaseTerrainType.Jungle) ||
                (layerType == MapLayerType.EventCave && baseTerrain is BaseTerrainType.CavernFloor or BaseTerrainType.SubterraneanPassage),

            SpecialFeatureType.CaveEntranceHabitat =>
                (isSurface && baseTerrain is BaseTerrainType.Mountain or BaseTerrainType.Hills or BaseTerrainType.CliffsAndCanyon or BaseTerrainType.Badlands or BaseTerrainType.Swamp) ||
                (layerType == MapLayerType.HabitatCave && baseTerrain is BaseTerrainType.CavernFloor or BaseTerrainType.SubterraneanPassage),

            SpecialFeatureType.UndergroundEntrance =>
                (isSurface && baseTerrain is BaseTerrainType.Mountain or BaseTerrainType.Hills or BaseTerrainType.CliffsAndCanyon or BaseTerrainType.Volcano or BaseTerrainType.Badlands) ||
                (layerType == MapLayerType.Underground && baseTerrain is BaseTerrainType.CavernFloor or BaseTerrainType.SubterraneanPassage),

            _ => false
        };
    }

    /// <summary>
    /// 개별 타일 셀 전체가 층 제약, 특수 지형 제약, 매장 자원 화이트리스트를 모두 만족하는지 통합 검증합니다.
    /// </summary>
    public static bool IsCellValid(MapLayerType layerType, TileCell cell)
    {
        if (!IsBaseTerrainAllowedOnLayer(layerType, cell.BaseTerrain))
        {
            return false;
        }

        if (!IsFeatureAllowed(layerType, cell.BaseTerrain, cell.Feature))
        {
            return false;
        }

        if (!IsDepositAllowed(cell.BaseTerrain, cell.Deposit, cell.Feature))
        {
            return false;
        }

        bool isPortalFeature = cell.Feature is SpecialFeatureType.CaveEntranceEvent
            or SpecialFeatureType.CaveEntranceHabitat
            or SpecialFeatureType.UndergroundEntrance;

        if (isPortalFeature != (cell.PortalId != TileCell.NoPortalId))
        {
            return false;
        }

        return true;
    }

    private static Dictionary<BaseTerrainType, ResourceDepositType[]> CreateDepositTable() => new()
    {
        [BaseTerrainType.Grassland] =
        [
            ResourceDepositType.FertileFarmland,
            ResourceDepositType.RichHuntingGrounds
        ],
        [BaseTerrainType.Hills] =
        [
            ResourceDepositType.RichHuntingGrounds,
            ResourceDepositType.IronAndCopperVein,
            ResourceDepositType.GoldAndGemDeposit
        ],
        [BaseTerrainType.Mountain] =
        [
            ResourceDepositType.IronAndCopperVein,
            ResourceDepositType.GoldAndGemDeposit,
            ResourceDepositType.MithrilAndStarSilverVein
        ],
        [BaseTerrainType.CliffsAndCanyon] =
        [
            ResourceDepositType.IronAndCopperVein
        ],
        [BaseTerrainType.Forest] =
        [
            ResourceDepositType.RichHuntingGrounds,
            ResourceDepositType.PrimevalTimberland,
            ResourceDepositType.MedicinalAndVenomFlora
        ],
        [BaseTerrainType.Jungle] =
        [
            ResourceDepositType.PrimevalTimberland,
            ResourceDepositType.MedicinalAndVenomFlora
        ],
        [BaseTerrainType.Swamp] =
        [
            ResourceDepositType.MedicinalAndVenomFlora
        ],
        [BaseTerrainType.River] =
        [
            ResourceDepositType.FertileFarmland,
            ResourceDepositType.AbundantFishery
        ],
        [BaseTerrainType.Lake] =
        [
            ResourceDepositType.AbundantFishery
        ],
        [BaseTerrainType.Coast] =
        [
            ResourceDepositType.SaltPanAndPearlReef,
            ResourceDepositType.AbundantFishery
        ],
        [BaseTerrainType.DeepOcean] =
        [
            ResourceDepositType.AbundantFishery
        ],
        [BaseTerrainType.Desert] =
        [
            ResourceDepositType.Oasis,
            ResourceDepositType.GoldAndGemDeposit
        ],
        [BaseTerrainType.Badlands] =
        [
            ResourceDepositType.IronAndCopperVein,
            ResourceDepositType.GoldAndGemDeposit
        ],
        [BaseTerrainType.Snowfield] =
        [
            ResourceDepositType.RichHuntingGrounds
        ],
        [BaseTerrainType.Volcano] =
        [
            ResourceDepositType.GoldAndGemDeposit,
            ResourceDepositType.MithrilAndStarSilverVein
        ],
        [BaseTerrainType.CavernFloor] =
        [
            ResourceDepositType.MedicinalAndVenomFlora,
            ResourceDepositType.IronAndCopperVein,
            ResourceDepositType.GoldAndGemDeposit,
            ResourceDepositType.MithrilAndStarSilverVein
        ],
        [BaseTerrainType.SubterraneanPassage] = []
    };
}
