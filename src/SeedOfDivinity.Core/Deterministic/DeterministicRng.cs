namespace SeedOfDivinity.Core.Deterministic;

/// <summary>
/// 세이브/로드 및 턴 리플레이 시 동일한 시드(Seed)와 상태에서 항상 100% 동일한 난수를 보장하는
/// 결정론적 난수 생성기(XorShift64* 기반)입니다.
/// </summary>
public sealed class DeterministicRng
{
    /// <summary>
    /// 현재 난수기의 내부 상태값입니다. 세이브 파일에 이 값을 함께 저장하여 완벽한 재현성을 보장합니다.
    /// </summary>
    public ulong State { get; private set; }

    /// <summary>
    /// 지정된 시드 값으로 결정론적 난수 생성기를 초기화합니다.
    /// </summary>
    /// <param name="seed">초기 시드 (0일 경우 기본 시드로 보정됩니다)</param>
    public DeterministicRng(ulong seed)
    {
        State = seed == 0 ? 0x9E3779B97F4A7C15UL : seed;
    }

    /// <summary>
    /// 다음 64비트 부호 없는 정수 난수를 반환하고 내부 상태를 갱신합니다.
    /// </summary>
    public ulong NextUInt64()
    {
        ulong x = State;
        x ^= x >> 12;
        x ^= x << 25;
        x ^= x >> 27;
        State = x;
        return x * 0x2545F4914F6CDD1DUL;
    }

    /// <summary>
    /// [minInclusive, maxExclusive) 범위 내의 결정론적 정수 난수를 반환합니다.
    /// </summary>
    public int NextInt(int minInclusive, int maxExclusive)
    {
        if (maxExclusive <= minInclusive)
        {
            throw new ArgumentOutOfRangeException(nameof(maxExclusive), "maxExclusive는 minInclusive보다 커야 합니다.");
        }

        ulong range = (ulong)(maxExclusive - minInclusive);
        return minInclusive + (int)(NextUInt64() % range);
    }
}
