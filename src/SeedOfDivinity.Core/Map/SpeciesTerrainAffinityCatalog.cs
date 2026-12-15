using System;
using System.Collections.Generic;
using SeedOfDivinity.Core.Civilization;

namespace SeedOfDivinity.Core.Map;

/// <summary>
/// 개별 수호 종족의 시작 층, 시작 9×9 보정용 선호 기본 지형, 우호/적대 지형 및 환경 패널티 면역 정보를 담는 불변 프로필입니다.
/// </summary>
public sealed class SpeciesTerrainProfile
{
    /// <summary>대상 종족</summary>
    public required SpeciesType Species { get; init; }

    /// <summary>새 게임 시작 시 기본 배치되는 층 유형 (지상 또는 지하)</summary>
    public required MapLayerType StartLayerType { get; init; }

    /// <summary>해안·심해 경계에 시작 거점을 잡는 해양 특화 종족(트리톤) 여부</summary>
    public bool RequiresCoastalOceanStart { get; init; }

    /// <summary>시작 9×9 영역에서 50% 이상 우호 비율을 보정할 때 우선 사용하는 해당 층 기본 지형 목록</summary>
    public required IReadOnlyList<BaseTerrainType> StartFriendlyBaseTerrains { get; init; }

    /// <summary>우호(선호) 판정을 받는 기본 지형 집합</summary>
    public required HashSet<BaseTerrainType> FriendlyTerrains { get; init; }

    /// <summary>우호(선호) 판정을 받는 특수 지형·특성 집합</summary>
    public HashSet<SpecialFeatureType> FriendlyFeatures { get; init; } = [];

    /// <summary>종족 개별 생태 상극으로 인해 적대 판정을 받는 기본 지형 집합</summary>
    public HashSet<BaseTerrainType> HostileTerrains { get; init; } = [];

    /// <summary>종족 개별 생태 상극으로 인해 적대 판정을 받는 특수 지형 집합</summary>
    public HashSet<SpecialFeatureType> HostileFeatures { get; init; } = [];

    /// <summary>우호 보너스까지는 아니더라도 공통 극한 환경 적대 패널티를 면역받는 기본 지형 집합 (예: 골렘의 사막·설원 면역)</summary>
    public HashSet<BaseTerrainType> EnvironmentHazardImmunities { get; init; } = [];
}

/// <summary>
/// 플레이어블 22종족(+천공족) 전체의 시작 층, 우호·중립·적대 지형 상성 및 환경 적대 면역 전환 규칙을 관리하는 카탈로그입니다.
/// </summary>
public static class SpeciesTerrainAffinityCatalog
{
    private static readonly HashSet<BaseTerrainType> IntrinsicHostileTerrains =
    [
        BaseTerrainType.Jungle,
        BaseTerrainType.Swamp,
        BaseTerrainType.DeepOcean,
        BaseTerrainType.Desert,
        BaseTerrainType.Snowfield,
        BaseTerrainType.Volcano
    ];

    private static readonly Dictionary<SpeciesType, SpeciesTerrainProfile> Profiles = CreateProfiles();

    /// <summary>지정된 종족의 지형 상성 프로필을 반환합니다.</summary>
    public static SpeciesTerrainProfile GetProfile(SpeciesType species)
    {
        if (!Profiles.TryGetValue(species, out SpeciesTerrainProfile? profile))
        {
            throw new ArgumentOutOfRangeException(nameof(species), $"지형 상성 프로필이 정의되지 않은 종족입니다: {species}");
        }

        return profile;
    }

    /// <summary>해당 종족이 지하층(Underground:0)에서 게임을 시작하는 지하 거주 종족인지 여부를 반환합니다.</summary>
    public static bool StartsUnderground(SpeciesType species) =>
        GetProfile(species).StartLayerType == MapLayerType.Underground;

    /// <summary>
    /// 특정 종족 관점에서 대상 타일이 우호(Friendly), 중립(Neutral), 적대(Hostile) 중 어디에 해당하는지 판정합니다.
    /// 원래 환경 적대 지형이더라도 해당 종족의 우호 목록에 포함되면 환경 패널티를 100% 면역받고 Friendly로 전환됩니다.
    /// </summary>
    public static TerrainAffinityType EvaluateAffinity(SpeciesType species, TileCell cell) =>
        EvaluateAffinity(species, cell.BaseTerrain, cell.Feature);

    /// <summary>
    /// 기본 지형과 특수 지형 조합에 대한 종족별 지형 상성을 판정합니다.
    /// </summary>
    public static TerrainAffinityType EvaluateAffinity(
        SpeciesType species,
        BaseTerrainType baseTerrain,
        SpecialFeatureType feature = SpecialFeatureType.None)
    {
        SpeciesTerrainProfile profile = GetProfile(species);

        // 1. 개별 적대 특수 지형(예: 망자족에게 타 신의 성지, 네필림에게 거미줄 군락)이 결합된 경우 최우선 적대 판정
        if (feature != SpecialFeatureType.None && profile.HostileFeatures.Contains(feature))
        {
            return TerrainAffinityType.Hostile;
        }

        // 2. 우호 특수 지형 또는 우호 기본 지형일 경우 환경 적대 여부를 덮어쓰고 우호(Friendly) 판정
        if ((feature != SpecialFeatureType.None && profile.FriendlyFeatures.Contains(feature)) ||
            profile.FriendlyTerrains.Contains(baseTerrain))
        {
            return TerrainAffinityType.Friendly;
        }

        // 3. 종족 개별 상극 기본 지형 판정
        if (profile.HostileTerrains.Contains(baseTerrain))
        {
            return TerrainAffinityType.Hostile;
        }

        // 4. 공통 극한 환경 적대 지형 판정 (면역 특성 보유 시 중립 유지)
        if (feature == SpecialFeatureType.MagmaVein)
        {
            return TerrainAffinityType.Hostile;
        }

        if (IntrinsicHostileTerrains.Contains(baseTerrain) &&
            !profile.EnvironmentHazardImmunities.Contains(baseTerrain))
        {
            return TerrainAffinityType.Hostile;
        }

        return TerrainAffinityType.Neutral;
    }

    private static Dictionary<SpeciesType, SpeciesTerrainProfile> CreateProfiles() => new()
    {
        // 1. 인간 (Human) — 지상: 초원, 강, 해안
        [SpeciesType.Human] = new SpeciesTerrainProfile
        {
            Species = SpeciesType.Human,
            StartLayerType = MapLayerType.Surface,
            StartFriendlyBaseTerrains = [BaseTerrainType.Grassland, BaseTerrainType.River, BaseTerrainType.Coast],
            FriendlyTerrains = [BaseTerrainType.Grassland, BaseTerrainType.River, BaseTerrainType.Coast],
            HostileTerrains = [BaseTerrainType.CavernFloor, BaseTerrainType.SubterraneanPassage]
        },

        // 2. 엘프 (Elf) — 지상: 숲, 세계수 숲, 성지
        [SpeciesType.Elf] = new SpeciesTerrainProfile
        {
            Species = SpeciesType.Elf,
            StartLayerType = MapLayerType.Surface,
            StartFriendlyBaseTerrains = [BaseTerrainType.Forest],
            FriendlyTerrains = [BaseTerrainType.Forest],
            FriendlyFeatures = [SpecialFeatureType.WorldTreeGrove, SpecialFeatureType.SacredGround],
            HostileTerrains = [BaseTerrainType.Badlands, BaseTerrainType.Volcano],
            HostileFeatures = [SpecialFeatureType.MagmaVein]
        },

        // 3. 드워프 (Dwarf) — 지상: 언덕, 산, 동굴 바닥
        [SpeciesType.Dwarf] = new SpeciesTerrainProfile
        {
            Species = SpeciesType.Dwarf,
            StartLayerType = MapLayerType.Surface,
            StartFriendlyBaseTerrains = [BaseTerrainType.Hills, BaseTerrainType.Mountain],
            FriendlyTerrains = [BaseTerrainType.Hills, BaseTerrainType.Mountain, BaseTerrainType.CavernFloor],
            HostileTerrains = [BaseTerrainType.Swamp, BaseTerrainType.DeepOcean, BaseTerrainType.Coast]
        },

        // 4. 고블린 (Goblin) — 지상: 초원, 언덕, 황무지, 동굴 바닥
        [SpeciesType.Goblin] = new SpeciesTerrainProfile
        {
            Species = SpeciesType.Goblin,
            StartLayerType = MapLayerType.Surface,
            StartFriendlyBaseTerrains = [BaseTerrainType.Grassland, BaseTerrainType.Hills, BaseTerrainType.Badlands],
            FriendlyTerrains = [BaseTerrainType.Grassland, BaseTerrainType.Hills, BaseTerrainType.Badlands, BaseTerrainType.CavernFloor]
        },

        // 5. 천공족 (Celestial, 보조/레거시) — 지상: 산, 성지, 부유석 고원
        [SpeciesType.Celestial] = new SpeciesTerrainProfile
        {
            Species = SpeciesType.Celestial,
            StartLayerType = MapLayerType.Surface,
            StartFriendlyBaseTerrains = [BaseTerrainType.Mountain],
            FriendlyTerrains = [BaseTerrainType.Mountain],
            FriendlyFeatures = [SpecialFeatureType.SacredGround, SpecialFeatureType.FloatingMonolith],
            HostileTerrains = [BaseTerrainType.Swamp],
            HostileFeatures = [SpecialFeatureType.AbyssalChasm]
        },

        // 6. 네필림 (Nephilim) — 지상: 언덕, 산, 성지
        [SpeciesType.Nephilim] = new SpeciesTerrainProfile
        {
            Species = SpeciesType.Nephilim,
            StartLayerType = MapLayerType.Surface,
            StartFriendlyBaseTerrains = [BaseTerrainType.Hills, BaseTerrainType.Mountain],
            FriendlyTerrains = [BaseTerrainType.Hills, BaseTerrainType.Mountain],
            FriendlyFeatures = [SpecialFeatureType.SacredGround],
            HostileTerrains = [BaseTerrainType.Swamp],
            HostileFeatures = [SpecialFeatureType.AncientWebWarren]
        },

        // 7. 다크엘프 (DuskElf) — 지하: 동굴 바닥, 통로, 거대 버섯림, 숲
        [SpeciesType.DuskElf] = new SpeciesTerrainProfile
        {
            Species = SpeciesType.DuskElf,
            StartLayerType = MapLayerType.Underground,
            StartFriendlyBaseTerrains = [BaseTerrainType.CavernFloor, BaseTerrainType.SubterraneanPassage],
            FriendlyTerrains = [BaseTerrainType.CavernFloor, BaseTerrainType.SubterraneanPassage, BaseTerrainType.Forest],
            FriendlyFeatures = [SpecialFeatureType.BioluminescentMushroomGrove],
            HostileTerrains = [BaseTerrainType.Desert, BaseTerrainType.Snowfield]
        },

        // 8. 하피 (Harpy) — 지상: 절벽/협곡, 산, 언덕 (지하·동굴 전반 적대)
        [SpeciesType.Harpy] = new SpeciesTerrainProfile
        {
            Species = SpeciesType.Harpy,
            StartLayerType = MapLayerType.Surface,
            StartFriendlyBaseTerrains = [BaseTerrainType.CliffsAndCanyon, BaseTerrainType.Mountain, BaseTerrainType.Hills],
            FriendlyTerrains = [BaseTerrainType.CliffsAndCanyon, BaseTerrainType.Mountain, BaseTerrainType.Hills],
            HostileTerrains = [BaseTerrainType.CavernFloor, BaseTerrainType.SubterraneanPassage]
        },

        // 9. 켄타우로스 (Centaur) — 지상: 초원
        [SpeciesType.Centaur] = new SpeciesTerrainProfile
        {
            Species = SpeciesType.Centaur,
            StartLayerType = MapLayerType.Surface,
            StartFriendlyBaseTerrains = [BaseTerrainType.Grassland],
            FriendlyTerrains = [BaseTerrainType.Grassland],
            HostileTerrains =
            [
                BaseTerrainType.Mountain,
                BaseTerrainType.CliffsAndCanyon,
                BaseTerrainType.Swamp,
                BaseTerrainType.Jungle,
                BaseTerrainType.SubterraneanPassage
            ]
        },

        // 10. 미노타우로스 (Minotaur) — 지상: 절벽/협곡, 황무지, 통로, 종유석 미궁
        [SpeciesType.Minotaur] = new SpeciesTerrainProfile
        {
            Species = SpeciesType.Minotaur,
            StartLayerType = MapLayerType.Surface,
            StartFriendlyBaseTerrains = [BaseTerrainType.CliffsAndCanyon, BaseTerrainType.Badlands],
            FriendlyTerrains = [BaseTerrainType.CliffsAndCanyon, BaseTerrainType.Badlands, BaseTerrainType.SubterraneanPassage],
            FriendlyFeatures = [SpecialFeatureType.StalactiteLabyrinth],
            HostileTerrains = [BaseTerrainType.DeepOcean, BaseTerrainType.Coast, BaseTerrainType.Swamp]
        },

        // 11. 리자드맨 (Lizardfolk) — 지상: 밀림, 습지, 강 (환경 적대 면역 전환)
        [SpeciesType.Lizardfolk] = new SpeciesTerrainProfile
        {
            Species = SpeciesType.Lizardfolk,
            StartLayerType = MapLayerType.Surface,
            StartFriendlyBaseTerrains = [BaseTerrainType.Jungle, BaseTerrainType.Swamp, BaseTerrainType.River],
            FriendlyTerrains = [BaseTerrainType.Jungle, BaseTerrainType.Swamp, BaseTerrainType.River],
            HostileTerrains = [BaseTerrainType.Snowfield, BaseTerrainType.Desert]
        },

        // 12. 나가 (Naga) — 지상: 강, 해안, 호수, 습지, 지하 수맥
        [SpeciesType.Naga] = new SpeciesTerrainProfile
        {
            Species = SpeciesType.Naga,
            StartLayerType = MapLayerType.Surface,
            StartFriendlyBaseTerrains = [BaseTerrainType.River, BaseTerrainType.Coast, BaseTerrainType.Lake, BaseTerrainType.Swamp],
            FriendlyTerrains = [BaseTerrainType.River, BaseTerrainType.Coast, BaseTerrainType.Lake, BaseTerrainType.Swamp],
            FriendlyFeatures = [SpecialFeatureType.SubterraneanRiver],
            HostileTerrains = [BaseTerrainType.Desert, BaseTerrainType.Badlands, BaseTerrainType.Volcano]
        },

        // 13. 호인 (Foxfolk) — 지상: 숲, 언덕
        [SpeciesType.Foxfolk] = new SpeciesTerrainProfile
        {
            Species = SpeciesType.Foxfolk,
            StartLayerType = MapLayerType.Surface,
            StartFriendlyBaseTerrains = [BaseTerrainType.Forest, BaseTerrainType.Hills],
            FriendlyTerrains = [BaseTerrainType.Forest, BaseTerrainType.Hills],
            HostileTerrains = [BaseTerrainType.Volcano, BaseTerrainType.Badlands]
        },

        // 14. 코볼트 (Kobold) — 지하: 동굴 바닥, 통로, 암반벽, 언덕
        [SpeciesType.Kobold] = new SpeciesTerrainProfile
        {
            Species = SpeciesType.Kobold,
            StartLayerType = MapLayerType.Underground,
            StartFriendlyBaseTerrains = [BaseTerrainType.CavernFloor, BaseTerrainType.SubterraneanPassage],
            FriendlyTerrains = [BaseTerrainType.CavernFloor, BaseTerrainType.SubterraneanPassage, BaseTerrainType.Hills],
            FriendlyFeatures = [SpecialFeatureType.SolidBedrock],
            HostileTerrains = [BaseTerrainType.DeepOcean, BaseTerrainType.Coast, BaseTerrainType.Grassland]
        },

        // 15. 오크 (Orc) — 지상: 황무지, 초원
        [SpeciesType.Orc] = new SpeciesTerrainProfile
        {
            Species = SpeciesType.Orc,
            StartLayerType = MapLayerType.Surface,
            StartFriendlyBaseTerrains = [BaseTerrainType.Badlands, BaseTerrainType.Grassland],
            FriendlyTerrains = [BaseTerrainType.Badlands, BaseTerrainType.Grassland],
            HostileTerrains = [BaseTerrainType.DeepOcean, BaseTerrainType.Coast, BaseTerrainType.Forest]
        },

        // 16. 아라크네 (Arachne) — 지상: 숲, 밀림, 절벽/협곡, 동굴 바닥·통로, 거미줄 군락
        [SpeciesType.Arachne] = new SpeciesTerrainProfile
        {
            Species = SpeciesType.Arachne,
            StartLayerType = MapLayerType.Surface,
            StartFriendlyBaseTerrains = [BaseTerrainType.Forest, BaseTerrainType.Jungle, BaseTerrainType.CliffsAndCanyon],
            FriendlyTerrains =
            [
                BaseTerrainType.Forest,
                BaseTerrainType.Jungle,
                BaseTerrainType.CliffsAndCanyon,
                BaseTerrainType.CavernFloor,
                BaseTerrainType.SubterraneanPassage
            ],
            FriendlyFeatures = [SpecialFeatureType.AncientWebWarren],
            HostileTerrains = [BaseTerrainType.Volcano, BaseTerrainType.Snowfield, BaseTerrainType.Desert]
        },

        // 17. 트리톤 (Triton) — 지상(연안/해양): 바다(심해), 해안, 호수
        [SpeciesType.Triton] = new SpeciesTerrainProfile
        {
            Species = SpeciesType.Triton,
            StartLayerType = MapLayerType.Surface,
            RequiresCoastalOceanStart = true,
            StartFriendlyBaseTerrains = [BaseTerrainType.Coast, BaseTerrainType.DeepOcean],
            FriendlyTerrains = [BaseTerrainType.DeepOcean, BaseTerrainType.Coast, BaseTerrainType.Lake],
            HostileTerrains = [BaseTerrainType.Desert, BaseTerrainType.Volcano, BaseTerrainType.Badlands]
        },

        // 18. 페이 (Fae) — 지상: 숲, 성지, 세계수 숲
        [SpeciesType.Fae] = new SpeciesTerrainProfile
        {
            Species = SpeciesType.Fae,
            StartLayerType = MapLayerType.Surface,
            StartFriendlyBaseTerrains = [BaseTerrainType.Forest],
            FriendlyTerrains = [BaseTerrainType.Forest],
            FriendlyFeatures = [SpecialFeatureType.SacredGround, SpecialFeatureType.WorldTreeGrove],
            HostileTerrains = [BaseTerrainType.Badlands, BaseTerrainType.Volcano]
        },

        // 19. 골렘 (Golem) — 지상: 산, 언덕, 황무지, 화산, 동굴 바닥 (사막·설원 환경 피해 완전 면역)
        [SpeciesType.Golem] = new SpeciesTerrainProfile
        {
            Species = SpeciesType.Golem,
            StartLayerType = MapLayerType.Surface,
            StartFriendlyBaseTerrains = [BaseTerrainType.Mountain, BaseTerrainType.Hills, BaseTerrainType.Badlands],
            FriendlyTerrains =
            [
                BaseTerrainType.Mountain,
                BaseTerrainType.Hills,
                BaseTerrainType.Badlands,
                BaseTerrainType.Volcano,
                BaseTerrainType.CavernFloor
            ],
            EnvironmentHazardImmunities = [BaseTerrainType.Desert, BaseTerrainType.Snowfield],
            HostileTerrains = [BaseTerrainType.Swamp, BaseTerrainType.DeepOcean]
        },

        // 20. 망자족 (Revenant) — 지상: 사막, 황무지, 동굴 바닥 (성지 적대)
        [SpeciesType.Revenant] = new SpeciesTerrainProfile
        {
            Species = SpeciesType.Revenant,
            StartLayerType = MapLayerType.Surface,
            StartFriendlyBaseTerrains = [BaseTerrainType.Desert, BaseTerrainType.Badlands],
            FriendlyTerrains = [BaseTerrainType.Desert, BaseTerrainType.Badlands, BaseTerrainType.CavernFloor],
            HostileFeatures = [SpecialFeatureType.SacredGround]
        },

        // 21. 진 (Djinn) — 지상: 사막, 화산, 지하 용암류
        [SpeciesType.Djinn] = new SpeciesTerrainProfile
        {
            Species = SpeciesType.Djinn,
            StartLayerType = MapLayerType.Surface,
            StartFriendlyBaseTerrains = [BaseTerrainType.Desert, BaseTerrainType.Volcano],
            FriendlyTerrains = [BaseTerrainType.Desert, BaseTerrainType.Volcano],
            FriendlyFeatures = [SpecialFeatureType.MagmaVein],
            HostileTerrains =
            [
                BaseTerrainType.Snowfield,
                BaseTerrainType.DeepOcean,
                BaseTerrainType.Coast,
                BaseTerrainType.Lake,
                BaseTerrainType.Swamp
            ]
        },

        // 22. 거인족 (Jotnar) — 지상: 설원/툰드라, 산, 언덕
        [SpeciesType.Jotnar] = new SpeciesTerrainProfile
        {
            Species = SpeciesType.Jotnar,
            StartLayerType = MapLayerType.Surface,
            StartFriendlyBaseTerrains = [BaseTerrainType.Snowfield, BaseTerrainType.Mountain, BaseTerrainType.Hills],
            FriendlyTerrains = [BaseTerrainType.Snowfield, BaseTerrainType.Mountain, BaseTerrainType.Hills],
            HostileTerrains = [BaseTerrainType.Jungle, BaseTerrainType.SubterraneanPassage]
        },

        // 23. 균인족 (Myconid) — 지하: 동굴 바닥, 거대 발광 버섯림, 습지, 밀림
        [SpeciesType.Myconid] = new SpeciesTerrainProfile
        {
            Species = SpeciesType.Myconid,
            StartLayerType = MapLayerType.Underground,
            StartFriendlyBaseTerrains = [BaseTerrainType.CavernFloor],
            FriendlyTerrains = [BaseTerrainType.CavernFloor, BaseTerrainType.Swamp, BaseTerrainType.Jungle],
            FriendlyFeatures = [SpecialFeatureType.BioluminescentMushroomGrove],
            HostileTerrains = [BaseTerrainType.Desert, BaseTerrainType.Volcano, BaseTerrainType.Snowfield]
        }
    };
}
