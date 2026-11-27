using SeedOfDivinity.Core.Combat;
using SeedOfDivinity.Core.Deterministic;
using SeedOfDivinity.Core.Divinity;
using SeedOfDivinity.Core.Map;
using Xunit;

namespace SeedOfDivinity.Tests;

/// <summary>
/// 기획서 핵심 시스템(신성력 마나/체력 일체형, 비율 위기 판정, 백엔드 누적 희생/방관, 동일 타일 화신체 교전, 절차적 사각형 타일맵)의
/// 무결성을 검증하는 단위 테스트입니다.
/// </summary>
public sealed class CoreSimulationTests
{
    [Fact]
    public void DivinityPool_SelfSacrificeAndCrisisThreshold_WorksByPercentage()
    {
        // 1레벨 최대 신성력 1000, 위기 임계치 20% (200 이하일 때 위기 이벤트 발동)
        var pool = new DivinityPool(initialMaxDivinity: 1000, crisisThresholdPercent: 20);
        Assert.False(pool.IsInCrisis);

        // 신도를 구원하기 위해 850의 신성력을 소모하는 의도된 자해(자기희생) 선택
        bool spent = pool.TrySpendForMiracle(cost: 850, isSavingFollowers: true);
        Assert.True(spent);
        Assert.Equal(150, pool.CurrentDivinity);
        Assert.True(pool.IsInCrisis); // 150 <= 200 (20%)이므로 위기 상태 진입
        Assert.Equal(1, pool.CumulativeSacrificeSaves);

        // 신성 레벨업으로 최대 신성력이 2000으로 증가할 경우 (20% = 400)
        pool.LevelUp(additionalMaxDivinity: 1000);
        Assert.Equal(2, pool.DivinityLevel);
        Assert.Equal(2000, pool.MaxDivinity);
    }

    [Fact]
    public void DivinityPool_PassiveAvoidance_CausesDoubtAndDrainsDivinity()
    {
        var pool = new DivinityPool(initialMaxDivinity: 1000, crisisThresholdPercent: 20);
        pool.ApplyDirectDamage(300); // 현재 700

        // 수세에서 3번 연속 소극적으로 회피/방관 -> 의심 수치 3 누적
        pool.RecordPassiveAvoidance();
        pool.RecordPassiveAvoidance();
        pool.RecordPassiveAvoidance();

        // 신도가 1000명 있어도 의심 패널티로 인해 신성력이 차오르지 않고 오히려 감소해야 함
        int delta = pool.ProcessTurnGeneration(followerCount: 1000, baseFaithRatePer100: 10);
        Assert.True(delta < 0);
        Assert.True(pool.CurrentDivinity < 700);
    }

    [Fact]
    public void CombatResolver_SameTileRules_DistinguishesDualAvatarVsSingleAvatar()
    {
        var playerGod = new DivinityPool(1000);
        var enemyGod = new DivinityPool(1000);

        // 1) 한쪽만 화신체가 있을 때: 신 본체 피해 없이 아군 일반 전투력만 50% 증강
        var singleAvatarResult = CombatResolver.ResolveSameTileCombat(
            attackerBasePower: 100,
            attackerHasDivineAvatar: true,
            attackerGodPool: playerGod,
            defenderBasePower: 100,
            defenderHasDivineAvatar: false,
            defenderGodPool: enemyGod);

        Assert.False(singleAvatarResult.DirectDivineClashOccurred);
        Assert.Equal(150, singleAvatarResult.AttackerArmyDamageDealt);
        Assert.Equal(1000, playerGod.CurrentDivinity);
        Assert.Equal(1000, enemyGod.CurrentDivinity);

        // 2) 양측 모두 화신체가 같은 타일에서 교전할 때: 서로의 신 본체(신성력)에 직접 피해 발생
        var clashResult = CombatResolver.ResolveSameTileCombat(
            attackerBasePower: 100,
            attackerHasDivineAvatar: true,
            attackerGodPool: playerGod,
            defenderBasePower: 100,
            defenderHasDivineAvatar: true,
            defenderGodPool: enemyGod,
            divineClashPower: 180);

        Assert.True(clashResult.DirectDivineClashOccurred);
        Assert.Equal(820, playerGod.CurrentDivinity);
        Assert.Equal(820, enemyGod.CurrentDivinity);
    }

    [Fact]
    public void TileGrid_ProceduralGeneration_IsDeterministicWithSameSeed()
    {
        var gridA = new TileGrid(16, 16);
        var gridB = new TileGrid(16, 16);

        gridA.GenerateProceduralTerrain(new DeterministicRng(12345UL));
        gridB.GenerateProceduralTerrain(new DeterministicRng(12345UL));

        for (int x = 0; x < 16; x++)
        {
            for (int y = 0; y < 16; y++)
            {
                var coord = new TileCoord(x, y);
                Assert.Equal(gridA.GetTile(coord).Terrain, gridB.GetTile(coord).Terrain);
            }
        }
    }
}
