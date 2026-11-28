using System.Text.Json;
using SeedOfDivinity.Core.Audio;
using Xunit;

namespace SeedOfDivinity.Tests;

/// <summary>
/// 3채널 오디오 볼륨 설정(기본값 70, 음소거 토글 복원, 0~100 클램핑, JSON 영속성)을 검증하는 단위 테스트입니다.
/// </summary>
public class AudioSettingsTests
{
    [Fact]
    public void CreateDefault_InitializesAllThreeChannelsTo70Unmuted()
    {
        var settings = AudioSettingsData.CreateDefault();

        Assert.Equal(70, settings.GetVolume(AudioChannel.Master));
        Assert.Equal(70, settings.GetVolume(AudioChannel.Bgm));
        Assert.Equal(70, settings.GetVolume(AudioChannel.Sfx));

        Assert.False(settings.IsMuted(AudioChannel.Master));
        Assert.False(settings.IsMuted(AudioChannel.Bgm));
        Assert.False(settings.IsMuted(AudioChannel.Sfx));
    }

    [Fact]
    public void ToggleMute_MutesToZeroAndRestoresPreviousVolumeOnUnmute()
    {
        var settings = AudioSettingsData.CreateDefault();
        settings.SetVolume(AudioChannel.Bgm, 85);

        // 1차 클릭: 음소거 (표시 볼륨 0, 직전 볼륨 85 보존)
        int afterMute = settings.ToggleMute(AudioChannel.Bgm);
        Assert.Equal(0, afterMute);
        Assert.Equal(0, settings.GetVolume(AudioChannel.Bgm));
        Assert.True(settings.IsMuted(AudioChannel.Bgm));
        Assert.Equal(85, settings.GetSavedVolume(AudioChannel.Bgm));

        // 다른 채널(Master, SFX)은 영향받지 않음
        Assert.Equal(70, settings.GetVolume(AudioChannel.Master));
        Assert.Equal(70, settings.GetVolume(AudioChannel.Sfx));

        // 2차 클릭: 음소거 해제 및 이전 볼륨(85) 정확히 복원
        int afterUnmute = settings.ToggleMute(AudioChannel.Bgm);
        Assert.Equal(85, afterUnmute);
        Assert.Equal(85, settings.GetVolume(AudioChannel.Bgm));
        Assert.False(settings.IsMuted(AudioChannel.Bgm));
    }

    [Fact]
    public void SetVolume_PositiveValueWhileMuted_AutomaticallyUnmutes()
    {
        var settings = AudioSettingsData.CreateDefault();
        settings.ToggleMute(AudioChannel.Sfx);
        Assert.True(settings.IsMuted(AudioChannel.Sfx));

        int applied = settings.SetVolume(AudioChannel.Sfx, 42);

        Assert.Equal(42, applied);
        Assert.Equal(42, settings.GetVolume(AudioChannel.Sfx));
        Assert.False(settings.IsMuted(AudioChannel.Sfx));
        Assert.Equal(42, settings.GetSavedVolume(AudioChannel.Sfx));
    }

    [Fact]
    public void SetVolume_ZeroPreservesSavedVolumeAndClampsOutOfBoundsValues()
    {
        var settings = AudioSettingsData.CreateDefault();

        // 범위 초과 클램핑 확인
        Assert.Equal(100, settings.SetVolume(AudioChannel.Master, 180));
        Assert.Equal(100, settings.GetVolume(AudioChannel.Master));

        // 0 입력 시 음소거 전환하되 직전 볼륨(100) 기억 확인
        Assert.Equal(0, settings.SetVolume(AudioChannel.Master, -15));
        Assert.True(settings.IsMuted(AudioChannel.Master));
        Assert.Equal(100, settings.GetSavedVolume(AudioChannel.Master));

        // 다시 스피커 버튼 토글 시 100 복원
        Assert.Equal(100, settings.ToggleMute(AudioChannel.Master));
    }

    [Fact]
    public void JsonRoundTrip_AndNormalize_PreservesMutedAndSavedStates()
    {
        var original = AudioSettingsData.CreateDefault();
        original.SetVolume(AudioChannel.Master, 90);
        original.SetVolume(AudioChannel.Bgm, 55);
        original.ToggleMute(AudioChannel.Bgm); // BGM 음소거 (복원값 55 기억)
        original.SetVolume(AudioChannel.Sfx, 35);

        string json = JsonSerializer.Serialize(original);
        var restored = JsonSerializer.Deserialize<AudioSettingsData>(json);

        Assert.NotNull(restored);
        restored.Normalize();

        Assert.Equal(90, restored.GetVolume(AudioChannel.Master));
        Assert.False(restored.IsMuted(AudioChannel.Master));

        Assert.Equal(0, restored.GetVolume(AudioChannel.Bgm));
        Assert.True(restored.IsMuted(AudioChannel.Bgm));
        Assert.Equal(55, restored.GetSavedVolume(AudioChannel.Bgm));
        Assert.Equal(55, restored.ToggleMute(AudioChannel.Bgm));

        Assert.Equal(35, restored.GetVolume(AudioChannel.Sfx));
    }
}
