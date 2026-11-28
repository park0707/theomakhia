using System;
using System.Text.Json;
using SeedOfDivinity.Core.Divinity;
using SeedOfDivinity.Core.Save;
using Xunit;

namespace SeedOfDivinity.Tests;

/// <summary>
/// 게임 세이브 데이터 모델의 JSON 직렬화 무결성 및 신성력 풀 복원 로직을 검증하는 단위 테스트입니다.
/// </summary>
public class SaveDataTests
{
    [Fact]
    public void GameSaveData_Serialization_RoundTrip_PreservesAllFields()
    {
        // Given
        var original = new GameSaveData
        {
            SaveVersion = 1,
            MapSeed = 987654321UL,
            MapWidth = 16,
            MapHeight = 16,
            CurrentTurn = 15,
            DivinityLevel = 3,
            CurrentDivinity = 750,
            MaxDivinity = 2000,
            CrisisThresholdPercent = 25,
            CumulativeSacrificeSaves = 4,
            CumulativeDoubtScore = 2,
            FollowerCount = 820,
            SavedAtUtc = DateTime.UtcNow
        };

        // When
        string json = JsonSerializer.Serialize(original);
        var restored = JsonSerializer.Deserialize<GameSaveData>(json);

        // Then
        Assert.NotNull(restored);
        Assert.True(restored.IsValid());
        Assert.Equal(original.SaveVersion, restored.SaveVersion);
        Assert.Equal(original.MapSeed, restored.MapSeed);
        Assert.Equal(original.MapWidth, restored.MapWidth);
        Assert.Equal(original.MapHeight, restored.MapHeight);
        Assert.Equal(original.CurrentTurn, restored.CurrentTurn);
        Assert.Equal(original.DivinityLevel, restored.DivinityLevel);
        Assert.Equal(original.CurrentDivinity, restored.CurrentDivinity);
        Assert.Equal(original.MaxDivinity, restored.MaxDivinity);
        Assert.Equal(original.CrisisThresholdPercent, restored.CrisisThresholdPercent);
        Assert.Equal(original.CumulativeSacrificeSaves, restored.CumulativeSacrificeSaves);
        Assert.Equal(original.CumulativeDoubtScore, restored.CumulativeDoubtScore);
        Assert.Equal(original.FollowerCount, restored.FollowerCount);
    }

    [Fact]
    public void GameSaveData_Validation_DetectsCorruptedValues()
    {
        var invalidTurn = new GameSaveData { CurrentTurn = 0 };
        var invalidDivinity = new GameSaveData { MaxDivinity = 0 };
        var invalidMap = new GameSaveData { MapWidth = -1 };

        Assert.False(invalidTurn.IsValid());
        Assert.False(invalidDivinity.IsValid());
        Assert.False(invalidMap.IsValid());
    }

    [Fact]
    public void DivinityPool_Restore_RecoversExactStateAndCrisisThreshold()
    {
        // When
        var restoredPool = DivinityPool.Restore(
            divinityLevel: 4,
            maxDivinity: 2500,
            currentDivinity: 450,
            crisisThresholdPercent: 20,
            cumulativeSacrificeSaves: 3,
            cumulativeDoubtScore: 1
        );

        // Then
        Assert.Equal(4, restoredPool.DivinityLevel);
        Assert.Equal(2500, restoredPool.MaxDivinity);
        Assert.Equal(450, restoredPool.CurrentDivinity);
        Assert.Equal(20, restoredPool.CrisisThresholdPercent);
        Assert.Equal(3, restoredPool.CumulativeSacrificeSaves);
        Assert.Equal(1, restoredPool.CumulativeDoubtScore);
        Assert.True(restoredPool.IsInCrisis); // 450 <= 2500 * 0.20 (500) -> 위기 상태
        Assert.False(restoredPool.IsEliminated);
    }
}
