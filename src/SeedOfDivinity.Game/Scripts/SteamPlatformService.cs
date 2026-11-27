using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using SeedOfDivinity.Core.Platform;
using Steamworks;

namespace SeedOfDivinity.Game.Scripts;

/// <summary>
/// <c>Steamworks.NET</c>을 통해 Steam 클라이언트와 연동하는 플랫폼 어댑터입니다.
/// 로컬 Godot 에디터 실행, <c>steam_api64.dll</c> 미존재, 또는 Steam 클라이언트 미실행 환경에서는
/// 예외로 크래시되지 않고 <see cref="NullPlatformService"/>(오프라인 모드)로 자동 폴백(Fallback)합니다.
/// </summary>
public sealed class SteamPlatformService : IPlatformService
{
    private readonly NullPlatformService _fallback;
    private string _steamPlayerName = string.Empty;

    /// <inheritdoc />
    public string PlatformName => IsOnline ? "Steam" : _fallback.PlatformName;

    /// <inheritdoc />
    public bool IsInitialized { get; private set; }

    /// <inheritdoc />
    public bool IsOnline { get; private set; }

    /// <inheritdoc />
    public string PlayerDisplayName =>
        IsOnline && !string.IsNullOrWhiteSpace(_steamPlayerName)
            ? _steamPlayerName
            : _fallback.PlayerDisplayName;

    /// <inheritdoc />
    public IReadOnlyCollection<string> UnlockedAchievements => _fallback.UnlockedAchievements;

    /// <summary>
    /// 가장 최근의 초기화 또는 폴백 상태 메시지입니다.
    /// </summary>
    public string StatusMessage { get; private set; } = "초기화 대기 중";

    /// <summary>
    /// Steam 플랫폼 서비스 어댑터를 생성합니다.
    /// </summary>
    /// <param name="fallbackPlayerName">오프라인 폴백 시 사용할 기본 플레이어 이름</param>
    public SteamPlatformService(string fallbackPlayerName = "LocalDeity")
    {
        _fallback = new NullPlatformService(fallbackPlayerName);
    }

    /// <inheritdoc />
    public bool Initialize()
    {
        _fallback.Initialize();

        try
        {
            if (TryInitializeSteamNative(out string personaName, out string reason))
            {
                IsOnline = true;
                IsInitialized = true;
                _steamPlayerName = personaName;
                StatusMessage = $"Steam 연동 활성화 완료 (플레이어: {PlayerDisplayName})";
                return true;
            }

            IsOnline = false;
            IsInitialized = true;
            StatusMessage = $"오프라인 모드로 폴백됨 ({reason})";
            return true;
        }
        catch (Exception ex)
        {
            // DllNotFoundException, EntryPointNotFoundException, BadImageFormatException,
            // TypeInitializationException 등 네이티브 DLL 부재/로드 실패 시 오프라인 모드로 폴백
            IsOnline = false;
            IsInitialized = true;
            StatusMessage = $"오프라인 모드로 안전 폴백됨 ({ex.GetType().Name})";
            return true;
        }
    }

    /// <inheritdoc />
    public void RunCallbacks()
    {
        if (!IsInitialized)
        {
            return;
        }

        if (!IsOnline)
        {
            _fallback.RunCallbacks();
            return;
        }

        try
        {
            RunSteamCallbacksNative();
        }
        catch (Exception)
        {
            // 런타임 중 Steam 연결이 끊기더라도 게임 루프가 중단되지 않도록 방어합니다.
            IsOnline = false;
        }
    }

    /// <inheritdoc />
    public bool UnlockAchievement(string achievementId)
    {
        if (!IsInitialized || string.IsNullOrWhiteSpace(achievementId))
        {
            return false;
        }

        string normalizedId = achievementId.Trim();

        if (!IsOnline)
        {
            return _fallback.UnlockAchievement(normalizedId);
        }

        try
        {
            bool unlocked = UnlockSteamAchievementNative(normalizedId);
            if (unlocked)
            {
                _fallback.UnlockAchievement(normalizedId);
            }
            return unlocked;
        }
        catch (Exception)
        {
            // 런타임 중 Steam 네이티브 호출 실패 시 오프라인 폴백으로 전환하여 기록을 보존합니다.
            IsOnline = false;
            return _fallback.UnlockAchievement(normalizedId);
        }
    }

    /// <inheritdoc />
    public bool IsAchievementUnlocked(string achievementId)
    {
        if (string.IsNullOrWhiteSpace(achievementId))
        {
            return false;
        }

        string normalizedId = achievementId.Trim();
        if (_fallback.IsAchievementUnlocked(normalizedId))
        {
            return true;
        }

        if (!IsInitialized || !IsOnline)
        {
            return false;
        }

        try
        {
            if (TryGetSteamAchievementNative(normalizedId, out bool achieved) && achieved)
            {
                _fallback.UnlockAchievement(normalizedId);
                return true;
            }
            return false;
        }
        catch (Exception)
        {
            IsOnline = false;
            return false;
        }
    }

    /// <inheritdoc />
    public void Shutdown()
    {
        if (IsOnline)
        {
            try
            {
                ShutdownSteamNative();
            }
            catch (Exception)
            {
                // 종료 중 네이티브 예외 무시
            }
        }

        IsOnline = false;
        IsInitialized = false;
        _fallback.Shutdown();
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool TryInitializeSteamNative(out string personaName, out string reason)
    {
        personaName = string.Empty;

        if (!Packsize.Test())
        {
            reason = "Steamworks.NET Packsize 불일치";
            return false;
        }

        if (!DllCheck.Test())
        {
            reason = "Steamworks.NET DllCheck 불일치";
            return false;
        }

        if (!SteamAPI.Init())
        {
            reason = "Steam 클라이언트 미실행 또는 로컬 에디터 환경";
            return false;
        }

        personaName = SteamFriends.GetPersonaName() ?? string.Empty;
        reason = "정상 연결";
        return true;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void RunSteamCallbacksNative()
    {
        SteamAPI.RunCallbacks();
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool UnlockSteamAchievementNative(string achievementId)
    {
        bool set = SteamUserStats.SetAchievement(achievementId);
        bool stored = SteamUserStats.StoreStats();
        return set && stored;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool TryGetSteamAchievementNative(string achievementId, out bool achieved)
    {
        return SteamUserStats.GetAchievement(achievementId, out achieved);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ShutdownSteamNative()
    {
        SteamAPI.Shutdown();
    }
}
