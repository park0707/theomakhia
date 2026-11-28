using System;
using System.Text.Json;
using Godot;
using SeedOfDivinity.Core.Save;

namespace SeedOfDivinity.Game.Scripts;

/// <summary>
/// 게임 진행 상태를 Godot의 영구 저장소(user://)에 직렬화/역직렬화하여 관리하는 서비스입니다.
/// 게임을 종료하거나 PC를 재부팅해도 진행 중인 게임 세션이 존재하는지 기억하고 안전하게 복원합니다.
/// </summary>
public static class SaveGameManager
{
    /// <summary>
    /// 세이브 파일이 저장되는 Godot 영구 유저 데이터 경로입니다.
    /// 윈도우 환경: %APPDATA%\Godot\app_userdata\Seed of Divinity\savegame.json
    /// </summary>
    public const string SaveFilePath = "user://savegame.json";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    /// <summary>
    /// 이어하기를 통해 씬이 전환될 때 메인 뷰(IsometricBoardView)로 전달할 대기 세이브 데이터입니다.
    /// </summary>
    public static GameSaveData? PendingLoadData { get; set; }

    /// <summary>
    /// 게임을 껐다 켜도 진행 중인 세이브 파일이 실제로 존재하는지 확인합니다.
    /// 파일이 존재하더라도 손상되었거나 비어있으면 false를 반환합니다.
    /// </summary>
    public static bool HasActiveGame()
    {
        if (!FileAccess.FileExists(SaveFilePath))
        {
            return false;
        }

        try
        {
            using var file = FileAccess.Open(SaveFilePath, FileAccess.ModeFlags.Read);
            if (file == null || file.GetLength() == 0)
            {
                return false;
            }

            string json = file.GetAsText();
            var data = JsonSerializer.Deserialize<GameSaveData>(json);
            return data != null && data.IsValid();
        }
        catch (Exception ex)
        {
            GD.PushWarning($"[SaveGameManager] 세이브 유효성 검사 중 경미한 예외 발생: {ex.Message}");
            return false;
        }
    }

    /// <summary>
    /// 현재 게임 세션 상태를 user:// 경로에 영구 저장합니다.
    /// </summary>
    public static bool SaveGame(GameSaveData data)
    {
        if (data == null || !data.IsValid())
        {
            GD.PushWarning("[SaveGameManager] 저장할 데이터가 올바르지 않습니다.");
            return false;
        }

        data.SavedAtUtc = DateTime.UtcNow;

        try
        {
            using var file = FileAccess.Open(SaveFilePath, FileAccess.ModeFlags.Write);
            if (file == null)
            {
                GD.PushError($"[SaveGameManager] 세이브 파일을 열 수 없습니다: {FileAccess.GetOpenError()}");
                return false;
            }

            string json = JsonSerializer.Serialize(data, JsonOptions);
            file.StoreString(json);
            GD.Print($"[SaveGameManager] 진행 중인 게임이 성공적으로 저장되었습니다. (턴: {data.CurrentTurn}, 신성력: {data.CurrentDivinity})");
            return true;
        }
        catch (Exception ex)
        {
            GD.PushError($"[SaveGameManager] 세이브 저장 실패: {ex.Message}");
            return false;
        }
    }

    /// <summary>
    /// 디스크(user://)에 저장된 게임 세션을 로드합니다.
    /// </summary>
    public static GameSaveData? LoadGame()
    {
        if (!FileAccess.FileExists(SaveFilePath))
        {
            return null;
        }

        try
        {
            using var file = FileAccess.Open(SaveFilePath, FileAccess.ModeFlags.Read);
            if (file == null)
            {
                return null;
            }

            string json = file.GetAsText();
            var data = JsonSerializer.Deserialize<GameSaveData>(json);
            return data != null && data.IsValid() ? data : null;
        }
        catch (Exception ex)
        {
            GD.PushError($"[SaveGameManager] 세이브 로드 실패: {ex.Message}");
            return null;
        }
    }

    /// <summary>
    /// 게임 오버, 승리, 또는 새 게임 시작 시 기존 세이브 파일을 안전하게 제거합니다.
    /// </summary>
    public static void DeleteSave()
    {
        try
        {
            if (FileAccess.FileExists(SaveFilePath))
            {
                using var dir = DirAccess.Open("user://");
                if (dir != null)
                {
                    dir.Remove("savegame.json");
                    GD.Print("[SaveGameManager] 기존 세이브 파일(user://savegame.json)이 정상적으로 삭제되었습니다.");
                }
            }
        }
        catch (Exception ex)
        {
            GD.PushWarning($"[SaveGameManager] 세이브 삭제 중 예외: {ex.Message}");
        }
    }
}
