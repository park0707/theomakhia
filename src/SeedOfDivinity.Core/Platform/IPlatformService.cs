namespace SeedOfDivinity.Core.Platform;

/// <summary>
/// Steam 등 외부 출시 플랫폼 연동(초기화, 유저 프로필, 도전과제 해금, 콜백 루프)을 추상화하는 순수 C# 인터페이스입니다.
/// <c>SeedOfDivinity.Core</c> 계층은 특정 엔진이나 플랫폼 DLL에 의존하지 않고 본 인터페이스만 참조합니다.
/// </summary>
public interface IPlatformService
{
    /// <summary>
    /// 현재 활성화된 플랫폼 서비스의 표시 이름입니다. (예: "Steam", "Offline (Local)")
    /// </summary>
    string PlatformName { get; }

    /// <summary>
    /// 플랫폼 서비스의 초기화(<see cref="Initialize"/>)가 완료되어 사용 가능한 상태인지 여부입니다.
    /// </summary>
    bool IsInitialized { get; }

    /// <summary>
    /// 실제 외부 온라인 플랫폼(Steam 클라이언트 등)에 정상 연결되었는지 여부입니다.
    /// 로컬 에디터나 오프라인 폴백 모드에서는 <c>false</c>를 반환합니다.
    /// </summary>
    bool IsOnline { get; }

    /// <summary>
    /// 현재 플레이어의 플랫폼 표시 이름(닉네임)입니다.
    /// </summary>
    string PlayerDisplayName { get; }

    /// <summary>
    /// 현재 세션에서 해금된 도전과제(Achievement) ID 목록입니다.
    /// </summary>
    IReadOnlyCollection<string> UnlockedAchievements { get; }

    /// <summary>
    /// 플랫폼 API를 초기화합니다. 외부 플랫폼 연결에 실패하더라도 예외를 던지지 않고 안전하게 폴백해야 합니다.
    /// </summary>
    /// <returns>초기화(또는 오프라인 폴백 준비) 성공 여부</returns>
    bool Initialize();

    /// <summary>
    /// 매 프레임 또는 턴마다 플랫폼 이벤트 콜백을 처리합니다.
    /// </summary>
    void RunCallbacks();

    /// <summary>
    /// 지정한 ID의 도전과제(Achievement)를 해금합니다.
    /// </summary>
    /// <param name="achievementId">플랫폼 도전과제 고유 식별자</param>
    /// <returns>도전과제 해금 처리 성공 여부</returns>
    bool UnlockAchievement(string achievementId);

    /// <summary>
    /// 지정한 ID의 도전과제가 이미 해금되었는지 확인합니다.
    /// </summary>
    /// <param name="achievementId">플랫폼 도전과제 고유 식별자</param>
    /// <returns>해금 여부</returns>
    bool IsAchievementUnlocked(string achievementId);

    /// <summary>
    /// 플랫폼 연결을 종료하고 관련 리소스를 정리합니다.
    /// </summary>
    void Shutdown();
}
