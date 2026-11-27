namespace SeedOfDivinity.Core.Platform;

/// <summary>
/// Steam 클라이언트가 실행 중이지 않거나 로컬 에디터/단위 테스트 환경에서 동작할 때 사용되는
/// 기본 오프라인 플랫폼 서비스(Null Object 패턴) 구현체입니다.
/// </summary>
public sealed class NullPlatformService : IPlatformService
{
    private readonly HashSet<string> _unlockedAchievements = new(StringComparer.Ordinal);

    /// <inheritdoc />
    public string PlatformName => "Offline (Local)";

    /// <inheritdoc />
    public bool IsInitialized { get; private set; }

    /// <inheritdoc />
    public bool IsOnline => false;

    /// <inheritdoc />
    public string PlayerDisplayName { get; }

    /// <inheritdoc />
    public IReadOnlyCollection<string> UnlockedAchievements => _unlockedAchievements;

    /// <summary>
    /// 오프라인 기본 플랫폼 서비스를 생성합니다.
    /// </summary>
    /// <param name="defaultPlayerName">오프라인 모드에서 표시할 기본 플레이어 이름</param>
    public NullPlatformService(string defaultPlayerName = "LocalDeity")
    {
        PlayerDisplayName = string.IsNullOrWhiteSpace(defaultPlayerName)
            ? "LocalDeity"
            : defaultPlayerName.Trim();
    }

    /// <inheritdoc />
    public bool Initialize()
    {
        IsInitialized = true;
        return true;
    }

    /// <inheritdoc />
    public void RunCallbacks()
    {
        // 오프라인 모드에서는 별도의 네이티브 콜백 루프가 필요하지 않습니다.
    }

    /// <inheritdoc />
    public bool UnlockAchievement(string achievementId)
    {
        if (!IsInitialized || string.IsNullOrWhiteSpace(achievementId))
        {
            return false;
        }

        _unlockedAchievements.Add(achievementId.Trim());
        return true;
    }

    /// <inheritdoc />
    public bool IsAchievementUnlocked(string achievementId)
    {
        if (string.IsNullOrWhiteSpace(achievementId))
        {
            return false;
        }

        return _unlockedAchievements.Contains(achievementId.Trim());
    }

    /// <inheritdoc />
    public void Shutdown()
    {
        IsInitialized = false;
    }
}
