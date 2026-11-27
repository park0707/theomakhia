using SeedOfDivinity.Core.Platform;
using Xunit;

namespace SeedOfDivinity.Tests;

/// <summary>
/// 플랫폼 추상화 인터페이스(<see cref="IPlatformService"/>) 및 오프라인 기본 구현체(<see cref="NullPlatformService"/>)의
/// 초기화, 도전과제 해금, 예외 방어 및 종료 동작을 검증하는 단위 테스트입니다.
/// </summary>
public sealed class PlatformServiceTests
{
    [Fact]
    public void NullPlatformService_Lifecycle_InitializesAndShutsDownCleanly()
    {
        IPlatformService service = new NullPlatformService("TestPlayer");

        Assert.False(service.IsInitialized);
        Assert.False(service.IsOnline);
        Assert.Equal("Offline (Local)", service.PlatformName);
        Assert.Equal("TestPlayer", service.PlayerDisplayName);

        bool initialized = service.Initialize();
        Assert.True(initialized);
        Assert.True(service.IsInitialized);
        Assert.False(service.IsOnline);

        // 콜백 호출이 예외 없이 안전하게 수행되어야 함
        service.RunCallbacks();

        service.Shutdown();
        Assert.False(service.IsInitialized);
    }

    [Fact]
    public void NullPlatformService_UnlockAchievement_TracksValidIdsAndRejectsInvalidInput()
    {
        IPlatformService service = new NullPlatformService("   ");
        Assert.Equal("LocalDeity", service.PlayerDisplayName);

        // 초기화 전에는 도전과제 해금이 거부되어야 함
        Assert.False(service.UnlockAchievement("ACH_FIRST_MIRACLE"));
        Assert.False(service.IsAchievementUnlocked("ACH_FIRST_MIRACLE"));

        service.Initialize();

        // 빈 문자열 또는 공백 ID 방어 검증
        Assert.False(service.UnlockAchievement(""));
        Assert.False(service.UnlockAchievement("   "));
        Assert.False(service.IsAchievementUnlocked(""));

        // 정상 해금 및 중복 해금 멱등성 검증
        Assert.True(service.UnlockAchievement("ACH_FIRST_MIRACLE"));
        Assert.True(service.UnlockAchievement("  ACH_FIRST_MIRACLE  "));
        Assert.True(service.IsAchievementUnlocked("ACH_FIRST_MIRACLE"));
        Assert.True(service.IsAchievementUnlocked("  ACH_FIRST_MIRACLE  "));
        Assert.Single(service.UnlockedAchievements);

        // 종료(Shutdown) 이후에는 신규 도전과제 해금이 거부되어야 함
        service.Shutdown();
        Assert.False(service.UnlockAchievement("ACH_SECOND_MIRACLE"));
        Assert.False(service.IsAchievementUnlocked("ACH_SECOND_MIRACLE"));
    }
}
