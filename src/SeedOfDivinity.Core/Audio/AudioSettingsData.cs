using System;

namespace SeedOfDivinity.Core.Audio;

/// <summary>
/// 게임 내에서 개별 제어 가능한 3가지 오디오 볼륨 채널입니다.
/// </summary>
public enum AudioChannel
{
    /// <summary>전체 볼륨 (Master 버스)</summary>
    Master = 0,

    /// <summary>배경음악 볼륨 (BGM 버스)</summary>
    Bgm = 1,

    /// <summary>효과음 볼륨 (SFX 버스: 클릭음, 호버음 등)</summary>
    Sfx = 2
}

/// <summary>
/// 전체·배경음악·효과음 3채널의 볼륨(0~100 정수), 음소거 상태, 음소거 해제 시 복원할 이전 볼륨을 관리하는
/// 순수 C# 데이터 모델입니다. Godot 엔진 참조 없이 직렬화 및 단위 테스트가 가능합니다.
/// </summary>
public sealed class AudioSettingsData
{
    /// <summary>초기 기본 볼륨 수치 (0~100 기준 70)</summary>
    public const int DefaultVolume = 70;

    /// <summary>설정 포맷 버전입니다.</summary>
    public int SettingsVersion { get; set; } = 1;

    /// <summary>현재 전체 볼륨 표시값 (0~100 정수)</summary>
    public int MasterVolume { get; set; } = DefaultVolume;

    /// <summary>현재 배경음악 볼륨 표시값 (0~100 정수)</summary>
    public int BgmVolume { get; set; } = DefaultVolume;

    /// <summary>현재 효과음 볼륨 표시값 (0~100 정수)</summary>
    public int SfxVolume { get; set; } = DefaultVolume;

    /// <summary>전체 볼륨 음소거 여부</summary>
    public bool IsMasterMuted { get; set; }

    /// <summary>배경음악 음소거 여부</summary>
    public bool IsBgmMuted { get; set; }

    /// <summary>효과음 음소거 여부</summary>
    public bool IsSfxMuted { get; set; }

    /// <summary>전체 볼륨 음소거 해제 시 복원할 직전 양수 볼륨 (1~100)</summary>
    public int SavedMasterVolume { get; set; } = DefaultVolume;

    /// <summary>배경음악 음소거 해제 시 복원할 직전 양수 볼륨 (1~100)</summary>
    public int SavedBgmVolume { get; set; } = DefaultVolume;

    /// <summary>효과음 음소거 해제 시 복원할 직전 양수 볼륨 (1~100)</summary>
    public int SavedSfxVolume { get; set; } = DefaultVolume;

    /// <summary>
    /// 지정한 초기 볼륨(기본 70)으로 초기화된 새 오디오 설정 인스턴스를 생성합니다.
    /// </summary>
    public static AudioSettingsData CreateDefault(int defaultVolume = DefaultVolume)
    {
        int clamped = Math.Clamp(defaultVolume, 0, 100);
        int saved = clamped > 0 ? clamped : DefaultVolume;
        bool muted = clamped == 0;

        return new AudioSettingsData
        {
            MasterVolume = clamped,
            BgmVolume = clamped,
            SfxVolume = clamped,
            IsMasterMuted = muted,
            IsBgmMuted = muted,
            IsSfxMuted = muted,
            SavedMasterVolume = saved,
            SavedBgmVolume = saved,
            SavedSfxVolume = saved
        };
    }

    /// <summary>
    /// 채널의 현재 볼륨(0~100 정수)을 반환합니다. 음소거 상태이면 0을 반환합니다.
    /// </summary>
    public int GetVolume(AudioChannel channel) => channel switch
    {
        AudioChannel.Master => IsMasterMuted ? 0 : MasterVolume,
        AudioChannel.Bgm => IsBgmMuted ? 0 : BgmVolume,
        AudioChannel.Sfx => IsSfxMuted ? 0 : SfxVolume,
        _ => DefaultVolume
    };

    /// <summary>
    /// 채널의 현재 음소거 여부를 반환합니다.
    /// </summary>
    public bool IsMuted(AudioChannel channel) => channel switch
    {
        AudioChannel.Master => IsMasterMuted || MasterVolume <= 0,
        AudioChannel.Bgm => IsBgmMuted || BgmVolume <= 0,
        AudioChannel.Sfx => IsSfxMuted || SfxVolume <= 0,
        _ => false
    };

    /// <summary>
    /// 채널의 음소거 해제용 복원 볼륨(1~100)을 반환합니다.
    /// </summary>
    public int GetSavedVolume(AudioChannel channel) => channel switch
    {
        AudioChannel.Master => SavedMasterVolume,
        AudioChannel.Bgm => SavedBgmVolume,
        AudioChannel.Sfx => SavedSfxVolume,
        _ => DefaultVolume
    };

    /// <summary>
    /// 슬라이더나 숫자 입력으로 채널 볼륨을 0~100 정수 범위로 설정합니다.
    /// 0보다 큰 값으로 조절하면 음소거가 자동 해제되며, 0으로 조절하면 직전 볼륨을 보존한 채 음소거됩니다.
    /// </summary>
    /// <param name="channel">대상 오디오 채널</param>
    /// <param name="volume">설정할 볼륨 (자동으로 0~100 클램핑)</param>
    /// <param name="rememberPositiveVolume">양수 볼륨일 때 복원용 이전 볼륨도 함께 갱신할지 여부</param>
    /// <returns>클램핑되어 최종 반영된 볼륨 수치 (0~100)</returns>
    public int SetVolume(AudioChannel channel, int volume, bool rememberPositiveVolume = true)
    {
        int clamped = Math.Clamp(volume, 0, 100);
        int current = GetVolume(channel);

        if (clamped > 0)
        {
            SetChannelRawState(channel, clamped, isMuted: false);
            if (rememberPositiveVolume)
            {
                SetSavedVolume(channel, clamped);
            }
        }
        else
        {
            if (current > 0 && rememberPositiveVolume)
            {
                SetSavedVolume(channel, current);
            }

            SetChannelRawState(channel, 0, isMuted: true);
        }

        return clamped;
    }

    /// <summary>
    /// 스피커 아이콘 클릭 시 채널의 음소거 상태를 토글합니다.
    /// 음소거 시 직전 볼륨을 기억하고 0으로 전환하며, 해제 시 기억해 둔 이전 볼륨으로 복원합니다.
    /// </summary>
    /// <param name="channel">대상 오디오 채널</param>
    /// <returns>토글 직후 채널의 표시 볼륨 (음소거 시 0, 해제 시 복원된 1~100 볼륨)</returns>
    public int ToggleMute(AudioChannel channel)
    {
        if (!IsMuted(channel) && GetVolume(channel) > 0)
        {
            SetSavedVolume(channel, GetVolume(channel));
            SetChannelRawState(channel, 0, isMuted: true);
            return 0;
        }

        int saved = GetSavedVolume(channel);
        int restored = saved > 0 ? Math.Clamp(saved, 1, 100) : DefaultVolume;
        SetSavedVolume(channel, restored);
        SetChannelRawState(channel, restored, isMuted: false);
        return restored;
    }

    /// <summary>
    /// 슬라이더 드래그로 0까지 내렸을 때 드래그 시작 시점의 볼륨을 복원용 볼륨으로 보존합니다.
    /// </summary>
    public void SetSavedVolume(AudioChannel channel, int savedVolume)
    {
        int validSaved = Math.Clamp(savedVolume, 1, 100);
        switch (channel)
        {
            case AudioChannel.Master:
                SavedMasterVolume = validSaved;
                break;
            case AudioChannel.Bgm:
                SavedBgmVolume = validSaved;
                break;
            case AudioChannel.Sfx:
                SavedSfxVolume = validSaved;
                break;
        }
    }

    /// <summary>
    /// 외부 JSON 파일 로드 후 범위 초과나 불일치 상태를 안전하게 정규화합니다.
    /// </summary>
    public void Normalize(int fallbackVolume = DefaultVolume)
    {
        int safeFallback = Math.Clamp(fallbackVolume, 1, 100);

        MasterVolume = Math.Clamp(MasterVolume, 0, 100);
        BgmVolume = Math.Clamp(BgmVolume, 0, 100);
        SfxVolume = Math.Clamp(SfxVolume, 0, 100);

        SavedMasterVolume = SavedMasterVolume > 0 ? Math.Clamp(SavedMasterVolume, 1, 100) : (MasterVolume > 0 ? MasterVolume : safeFallback);
        SavedBgmVolume = SavedBgmVolume > 0 ? Math.Clamp(SavedBgmVolume, 1, 100) : (BgmVolume > 0 ? BgmVolume : safeFallback);
        SavedSfxVolume = SavedSfxVolume > 0 ? Math.Clamp(SavedSfxVolume, 1, 100) : (SfxVolume > 0 ? SfxVolume : safeFallback);

        if (IsMasterMuted || MasterVolume == 0)
        {
            MasterVolume = 0;
            IsMasterMuted = true;
        }

        if (IsBgmMuted || BgmVolume == 0)
        {
            BgmVolume = 0;
            IsBgmMuted = true;
        }

        if (IsSfxMuted || SfxVolume == 0)
        {
            SfxVolume = 0;
            IsSfxMuted = true;
        }
    }

    private void SetChannelRawState(AudioChannel channel, int volume, bool isMuted)
    {
        switch (channel)
        {
            case AudioChannel.Master:
                MasterVolume = volume;
                IsMasterMuted = isMuted;
                break;
            case AudioChannel.Bgm:
                BgmVolume = volume;
                IsBgmMuted = isMuted;
                break;
            case AudioChannel.Sfx:
                SfxVolume = volume;
                IsSfxMuted = isMuted;
                break;
        }
    }
}
