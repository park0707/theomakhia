namespace SeedOfDivinity.Core.Divinity;

/// <summary>
/// 신의 권능 사용 자원(마나)이자 곧 신의 생명력(HP)인 '신성력'과 '신성 레벨',
/// 그리고 백엔드 누적 성향(희생 구원 vs 소극적 방관/의심)을 정수 기반으로 관리하는 핵심 클래스입니다.
/// </summary>
public sealed class DivinityPool
{
    /// <summary>현재 신성 레벨 (레벨업 시 최대 보유 신성력 증가)</summary>
    public int DivinityLevel { get; private set; } = 1;

    /// <summary>현재 신성 레벨 기준 최대 보유 신성력</summary>
    public int MaxDivinity { get; private set; }

    /// <summary>현재 보유 신성력 (권능 코스트 겸 현재 생명력, 0이 되면 신 소멸)</summary>
    public int CurrentDivinity { get; private set; }

    /// <summary>
    /// 빈사/항복/저항 위기 이벤트가 발동하는 최대 신성력 대비 비율(% 단위, 예: 20 = 20% 이하)
    /// </summary>
    public int CrisisThresholdPercent { get; }

    /// <summary>
    /// 백엔드 누적 카운터: 자신의 신성력을 깎아 위기에 처한 신도를 구원한 누적 횟수 (경외심/신앙심 폭발 보정)
    /// </summary>
    public int CumulativeSacrificeSaves { get; private set; }

    /// <summary>
    /// 백엔드 누적 카운터: 수세나 위기에서 본체를 피하거나 방관한 누적 수치 (의심 증가 및 신성력 자연 감소 패널티)
    /// </summary>
    public int CumulativeDoubtScore { get; private set; }

    /// <summary>
    /// 현재 신성력이 최대 신성력의 위기 임계 비율(n%) 이하로 떨어졌는지 여부입니다.
    /// </summary>
    public bool IsInCrisis => CurrentDivinity * 100 <= MaxDivinity * CrisisThresholdPercent;

    /// <summary>
    /// 신성력이 0이 되어 신이 소멸(사망)했는지 여부입니다.
    /// </summary>
    public bool IsEliminated => CurrentDivinity <= 0;

    /// <summary>
    /// 신성력 풀을 초기화합니다.
    /// </summary>
    /// <param name="initialMaxDivinity">1레벨 기준 초기 최대 신성력</param>
    /// <param name="crisisThresholdPercent">위기 이벤트 발동 비율 (기본 20%)</param>
    public DivinityPool(int initialMaxDivinity = 1000, int crisisThresholdPercent = 20)
    {
        if (initialMaxDivinity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(initialMaxDivinity));
        }

        MaxDivinity = initialMaxDivinity;
        CurrentDivinity = initialMaxDivinity;
        CrisisThresholdPercent = Math.Clamp(crisisThresholdPercent, 1, 99);
    }

    /// <summary>
    /// 저장된 세이브 스냅샷으로부터 신성력 및 백엔드 누적 성향 상태를 온전히 복원합니다.
    /// </summary>
    public static DivinityPool Restore(
        int divinityLevel,
        int maxDivinity,
        int currentDivinity,
        int crisisThresholdPercent,
        int cumulativeSacrificeSaves,
        int cumulativeDoubtScore)
    {
        var pool = new DivinityPool(maxDivinity, crisisThresholdPercent)
        {
            DivinityLevel = Math.Max(1, divinityLevel),
            CurrentDivinity = Math.Clamp(currentDivinity, 0, maxDivinity),
            CumulativeSacrificeSaves = Math.Max(0, cumulativeSacrificeSaves),
            CumulativeDoubtScore = Math.Max(0, cumulativeDoubtScore)
        };
        return pool;
    }

    /// <summary>
    /// 신성 레벨을 상승시키고 최대 보유 신성력을 확장합니다.
    /// </summary>
    /// <param name="additionalMaxDivinity">레벨업으로 추가되는 최대 신성력</param>
    public void LevelUp(int additionalMaxDivinity)
    {
        if (additionalMaxDivinity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(additionalMaxDivinity));
        }

        DivinityLevel++;
        MaxDivinity += additionalMaxDivinity;
    }

    /// <summary>
    /// 권능(기적, 성자 하사, 화신체 생성 등)을 사용하여 신성력을 소모합니다.
    /// 의도된 자해(자기희생) 설계에 따라 위기 임계치 이하로 깎이는 것도 허용됩니다.
    /// </summary>
    /// <param name="cost">소모할 신성력</param>
    /// <param name="isSavingFollowers">신도를 구원하기 위한 희생적 개입인지 여부</param>
    public bool TrySpendForMiracle(int cost, bool isSavingFollowers)
    {
        if (cost <= 0 || CurrentDivinity < cost)
        {
            return false;
        }

        CurrentDivinity -= cost;

        if (isSavingFollowers)
        {
            CumulativeSacrificeSaves++;
            // 헌신적인 구원 개입 시 신에 대한 의심이 완화됨
            CumulativeDoubtScore = Math.Max(0, CumulativeDoubtScore - 1);
        }

        return true;
    }

    /// <summary>
    /// 적 신의 직접 타격(화신체 교전 등)이나 신도 급감으로 인해 신성력(체력) 피해를 입습니다.
    /// </summary>
    public void ApplyDirectDamage(int damage)
    {
        if (damage <= 0)
        {
            return;
        }

        CurrentDivinity = Math.Max(0, CurrentDivinity - damage);
    }

    /// <summary>
    /// 위기 상황에서 소극적으로 방관하거나 강림 교전을 회피했을 때 의심 수치를 누적합니다.
    /// </summary>
    public void RecordPassiveAvoidance(int doubtIncrease = 1)
    {
        if (doubtIncrease > 0)
        {
            CumulativeDoubtScore += doubtIncrease;
        }
    }

    /// <summary>
    /// 턴 종료 시 (신도 수 + 신앙심 + 백엔드 누적 희생/의심 상태)를 반영하여 신성력 수급 또는 자연 감소를 적용합니다.
    /// </summary>
    /// <param name="followerCount">현재 총 신도 수</param>
    /// <param name="baseFaithRatePer100">신도 100명당 기본 신성력 회복량</param>
    /// <returns>이번 턴에 변동된 신성력 수치 (양수면 회복, 음수면 의심 패널티로 인한 감소)</returns>
    public int ProcessTurnGeneration(int followerCount, int baseFaithRatePer100)
    {
        // 문명이 멸망하여 신도가 0명이 되면 신은 신앙을 받지 못해 즉시 소멸
        if (followerCount <= 0)
        {
            int lost = CurrentDivinity;
            CurrentDivinity = 0;
            return -lost;
        }

        // 소극적 방관이 누적되어 의심 점수가 임계치(예: 3 이상)에 달하면 신성력이 추가되지 않고 오히려 감소
        if (CumulativeDoubtScore >= 3)
        {
            int drain = CumulativeDoubtScore * 15;
            CurrentDivinity = Math.Max(0, CurrentDivinity - drain);
            return -drain;
        }

        int baseGain = (followerCount * baseFaithRatePer100) / 100;
        // 신성력을 깎아 신도를 구원한 누적 횟수에 따른 경외심 보너스 (+20% per save, 최대 +100%)
        int sacrificeBonusPercent = Math.Min(100, CumulativeSacrificeSaves * 20);
        int totalGain = baseGain + (baseGain * sacrificeBonusPercent) / 100;

        int before = CurrentDivinity;
        CurrentDivinity = Math.Min(MaxDivinity, CurrentDivinity + totalGain);
        return CurrentDivinity - before;
    }
}
