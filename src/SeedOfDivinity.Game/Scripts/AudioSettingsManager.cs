using System;
using System.Text.Json;
using Godot;
using SeedOfDivinity.Core.Audio;

namespace SeedOfDivinity.Game.Scripts;

/// <summary>
/// Godot의 AudioServer 버스(Master, BGM, SFX) 초기화·볼륨 반영 및
/// user://audio_settings.json 영구 저장/복원을 담당하는 오디오 설정 서비스입니다.
/// </summary>
public static class AudioSettingsManager
{
    /// <summary>오디오 환경설정이 영구 저장되는 Godot 유저 경로입니다.</summary>
    public const string SettingsFilePath = "user://audio_settings.json";

    /// <summary>전체 볼륨 버스 이름입니다.</summary>
    public const string MasterBusName = "Master";

    /// <summary>배경음악 전용 버스 이름입니다.</summary>
    public const string BgmBusName = "BGM";

    /// <summary>효과음(클릭·호버 등) 전용 버스 이름입니다.</summary>
    public const string SfxBusName = "SFX";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    /// <summary>
    /// AudioServer에 BGM 및 SFX 버스가 존재하지 않으면 생성하고 Master 버스로 라우팅합니다.
    /// </summary>
    public static void EnsureAudioBuses()
    {
        EnsureSingleSubBus(BgmBusName);
        EnsureSingleSubBus(SfxBusName);
    }

    private static void EnsureSingleSubBus(string busName)
    {
        int busIdx = AudioServer.GetBusIndex(busName);
        if (busIdx >= 0)
        {
            return;
        }

        int newIndex = AudioServer.BusCount;
        AudioServer.AddBus(newIndex);
        AudioServer.SetBusName(newIndex, busName);
        AudioServer.SetBusSend(newIndex, MasterBusName);
    }

    /// <summary>
    /// 저장된 오디오 설정을 user:// 경로에서 로드하거나, 파일이 없으면 기본 볼륨(70)으로 생성 후 저장합니다.
    /// </summary>
    public static AudioSettingsData LoadOrCreate(int defaultVolumePercent = AudioSettingsData.DefaultVolume)
    {
        if (FileAccess.FileExists(SettingsFilePath))
        {
            try
            {
                using var file = FileAccess.Open(SettingsFilePath, FileAccess.ModeFlags.Read);
                if (file != null && file.GetLength() > 0)
                {
                    var loaded = JsonSerializer.Deserialize<AudioSettingsData>(file.GetAsText());
                    if (loaded != null)
                    {
                        loaded.Normalize(defaultVolumePercent);
                        return loaded;
                    }
                }
            }
            catch (Exception ex)
            {
                GD.PushWarning($"[AudioSettingsManager] 오디오 설정 로드 중 예외 발생(기본값 사용): {ex.Message}");
            }
        }

        var created = AudioSettingsData.CreateDefault(defaultVolumePercent);
        Save(created);
        return created;
    }

    /// <summary>
    /// 오디오 설정을 user://audio_settings.json에 영구 저장합니다.
    /// </summary>
    public static bool Save(AudioSettingsData settings)
    {
        if (settings == null)
        {
            return false;
        }

        try
        {
            using var file = FileAccess.Open(SettingsFilePath, FileAccess.ModeFlags.Write);
            if (file == null)
            {
                GD.PushWarning($"[AudioSettingsManager] 설정 파일을 열 수 없습니다: {FileAccess.GetOpenError()}");
                return false;
            }

            string json = JsonSerializer.Serialize(settings, JsonOptions);
            file.StoreString(json);
            return true;
        }
        catch (Exception ex)
        {
            GD.PushWarning($"[AudioSettingsManager] 설정 저장 실패: {ex.Message}");
            return false;
        }
    }

    /// <summary>
    /// 3채널(Master, BGM, SFX)의 볼륨(0~100 정수)과 음소거 상태를 AudioServer 버스에 즉시 반영합니다.
    /// </summary>
    public static void ApplyToAudioServer(AudioSettingsData settings)
    {
        if (settings == null)
        {
            return;
        }

        EnsureAudioBuses();
        ApplyBusState(MasterBusName, settings.GetVolume(AudioChannel.Master), settings.IsMuted(AudioChannel.Master));
        ApplyBusState(BgmBusName, settings.GetVolume(AudioChannel.Bgm), settings.IsMuted(AudioChannel.Bgm));
        ApplyBusState(SfxBusName, settings.GetVolume(AudioChannel.Sfx), settings.IsMuted(AudioChannel.Sfx));
    }

    private static void ApplyBusState(string busName, int volumePercent, bool isMuted)
    {
        int busIdx = AudioServer.GetBusIndex(busName);
        if (busIdx < 0)
        {
            return;
        }

        int clamped = Math.Clamp(volumePercent, 0, 100);
        bool effectiveMute = isMuted || clamped <= 0;

        AudioServer.SetBusMute(busIdx, effectiveMute);
        float db = effectiveMute ? -80.0f : Mathf.LinearToDb(clamped / 100.0f);
        AudioServer.SetBusVolumeDb(busIdx, db);
    }
}
