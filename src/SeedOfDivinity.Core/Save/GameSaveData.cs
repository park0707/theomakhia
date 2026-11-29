using System;

namespace SeedOfDivinity.Core.Save;

/// <summary>
/// 진행 중인 게임 세션의 결정론적 시뮬레이션 상태 스냅샷을 담는 세이브 데이터 모델입니다.
/// Godot 엔진 종속성 없이 순수 C# 계층(SeedOfDivinity.Core)에서 JSON 직렬화/역직렬화가 가능합니다.
/// </summary>
public sealed class GameSaveData
{
    /// <summary>세이브 포맷 버전입니다.</summary>
    public int SaveVersion { get; set; } = 1;

    /// <summary>절차적 맵 생성을 복원할 시드 번호입니다.</summary>
    public ulong MapSeed { get; set; }

    /// <summary>월드맵 가로 칸 수입니다.</summary>
    public int MapWidth { get; set; } = 14;

    /// <summary>월드맵 세로 칸 수입니다.</summary>
    public int MapHeight { get; set; } = 14;

    /// <summary>현재 진행 중인 턴 번호입니다.</summary>
    public int CurrentTurn { get; set; } = 1;

    /// <summary>현재 신성 레벨입니다.</summary>
    public int DivinityLevel { get; set; } = 1;

    /// <summary>현재 보유 신성력입니다.</summary>
    public int CurrentDivinity { get; set; } = 1000;

    /// <summary>현재 최대 신성력입니다.</summary>
    public int MaxDivinity { get; set; } = 1000;

    /// <summary>위기 판정 임계 비율(%)입니다.</summary>
    public int CrisisThresholdPercent { get; set; } = 20;

    /// <summary>백엔드 누적 희생 구원 횟수입니다.</summary>
    public int CumulativeSacrificeSaves { get; set; }

    /// <summary>백엔드 누적 의심 점수입니다.</summary>
    public int CumulativeDoubtScore { get; set; }

    /// <summary>현재 총 신도 수(인구)입니다.</summary>
    public int FollowerCount { get; set; } = 600;

    /// <summary>이번 게임에서 플레이어 신이 사용하는 진명(True Name)입니다.</summary>
    public string GodTrueName { get; set; } = "아페이론";

    /// <summary>선택한 신격 카탈로그 ID입니다.</summary>
    public string SelectedGodId { get; set; } = "god_war";

    /// <summary>선택한 수호 종족 유형(정수값)입니다.</summary>
    public int SelectedSpecies { get; set; }

    /// <summary>선택한 게임 난이도 단계(0: 필멸자 ~ 3: 황혼)입니다.</summary>
    public int Difficulty { get; set; } = 1;

    /// <summary>월드에 등장하는 경쟁 NPC 신의 수입니다.</summary>
    public int RivalGodCount { get; set; } = 3;

    /// <summary>난이도에 따른 경쟁 NPC 세력의 초기 자원 배율(천분율, 1000 = 100%)입니다.</summary>
    public int RivalResourceMultiplierPermille { get; set; } = 1000;

    /// <summary>마지막으로 저장된 UTC 일시입니다.</summary>
    public DateTime SavedAtUtc { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// 세이브 데이터가 유효한지 검증합니다.
    /// </summary>
    public bool IsValid()
    {
        return SaveVersion > 0 &&
               MapWidth > 0 &&
               MapHeight > 0 &&
               CurrentTurn >= 1 &&
               DivinityLevel >= 1 &&
               MaxDivinity > 0 &&
               CurrentDivinity >= 0 &&
               FollowerCount >= 0;
    }
}
