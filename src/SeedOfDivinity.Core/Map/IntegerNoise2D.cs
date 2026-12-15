using System;

namespace SeedOfDivinity.Core.Map;

/// <summary>
/// 부동소수점(float/double) 연산을 전혀 사용하지 않고 64비트 정수 해시와 천분율(0 ~ 1000) 고정소수점 보간만으로
/// 모든 플랫폼에서 100% 동일한 지형 필드를 생성하는 결정론적 2D 다중 옥타브 Value Noise 유틸리티입니다.
/// </summary>
public static class IntegerNoise2D
{
    /// <summary>노이즈 출력의 최대 천분율 상수 (1000 = 100.0%)</summary>
    public const int MaxPermille = 1000;

    /// <summary>
    /// 시드와 정수 격자 좌표(x, y)로부터 [0, 1000] 범위의 결정론적 해시 값을 계산합니다.
    /// </summary>
    public static int HashPermille(ulong seed, int x, int y)
    {
        ulong h = seed;
        h ^= (ulong)(uint)x * 0x9E3779B97F4A7C15UL;
        h = RotateLeft(h, 27) * 0x94D049BB133111EBUL;
        h ^= (ulong)(uint)y * 0xBF58476D1CE4E5B9UL;

        // SplitMix64 최종 아발란치 믹싱
        h ^= h >> 30;
        h *= 0xBF58476D1CE4E5B9UL;
        h ^= h >> 27;
        h *= 0x94D049BB133111EBUL;
        h ^= h >> 31;

        return (int)(h % 1001UL);
    }

    /// <summary>
    /// 단일 옥타브 2D 정수 Value Noise 값을 [0, 1000] 천분율 범위로 샘플링합니다.
    /// </summary>
    /// <param name="seed">노이즈 채널 시드</param>
    /// <param name="x">타일 X 좌표</param>
    /// <param name="y">타일 Y 좌표</param>
    /// <param name="cellSize">격자 간격 (1 이상)</param>
    public static int SampleSinglePermille(ulong seed, int x, int y, int cellSize)
    {
        if (cellSize <= 1)
        {
            return HashPermille(seed, x, y);
        }

        int gx = FloorDiv(x, cellSize);
        int gy = FloorDiv(y, cellSize);

        int rx = ((x - (gx * cellSize)) * MaxPermille) / cellSize;
        int ry = ((y - (gy * cellSize)) * MaxPermille) / cellSize;

        int u = SmoothStepPermille(rx);
        int v = SmoothStepPermille(ry);

        int v00 = HashPermille(seed, gx, gy);
        int v10 = HashPermille(seed, gx + 1, gy);
        int v01 = HashPermille(seed, gx, gy + 1);
        int v11 = HashPermille(seed, gx + 1, gy + 1);

        int top = v00 + (((v10 - v00) * u) / MaxPermille);
        int bottom = v01 + (((v11 - v01) * u) / MaxPermille);
        int interpolated = top + (((bottom - top) * v) / MaxPermille);

        return Math.Clamp(interpolated, 0, MaxPermille);
    }

    /// <summary>
    /// 다중 옥타브(fBm) 정수 Value Noise 값을 [0, 1000] 천분율 범위로 합성합니다.
    /// </summary>
    /// <param name="seed">기준 시드</param>
    /// <param name="x">타일 X 좌표</param>
    /// <param name="y">타일 Y 좌표</param>
    /// <param name="baseCellSize">1옥타브 기준 격자 크기 (예: 32)</param>
    /// <param name="octaves">합성할 옥타브 수 (1 ~ 6)</param>
    public static int SampleOctavesPermille(ulong seed, int x, int y, int baseCellSize, int octaves)
    {
        int clampedOctaves = Math.Clamp(octaves, 1, 6);
        int currentCellSize = Math.Max(1, baseCellSize);
        long amplitude = MaxPermille;
        long weightedSum = 0;
        long amplitudeTotal = 0;

        for (int octave = 0; octave < clampedOctaves; octave++)
        {
            ulong octaveSeed = seed ^ ((ulong)(octave + 1) * 0x517CC1B727220A95UL);
            int sample = SampleSinglePermille(octaveSeed, x, y, currentCellSize);

            weightedSum += sample * amplitude;
            amplitudeTotal += amplitude;

            currentCellSize = Math.Max(1, currentCellSize / 2);
            amplitude = Math.Max(1, amplitude / 2);
        }

        int result = (int)(weightedSum / amplitudeTotal);
        return Math.Clamp(result, 0, MaxPermille);
    }

    /// <summary>
    /// 음수 좌표에서도 격자 경계가 어긋나지 않는 정수 내림 나눗셈(Floor Division)을 수행합니다.
    /// </summary>
    private static int FloorDiv(int a, int b)
    {
        int q = a / b;
        int r = a % b;
        if (r != 0 && ((r < 0) ^ (b < 0)))
        {
            q--;
        }

        return q;
    }

    /// <summary>
    /// [0, 1000] 입력 t에 대해 3t^2 - 2t^3 정수 스무스스텝 곡선을 계산합니다.
    /// </summary>
    private static int SmoothStepPermille(int tPermille)
    {
        long t = Math.Clamp(tPermille, 0, MaxPermille);
        long squared = t * t;
        long factor = (3L * MaxPermille) - (2L * t);
        return (int)((squared * factor) / 1_000_000L);
    }

    private static ulong RotateLeft(ulong value, int bits) =>
        (value << bits) | (value >> (64 - bits));
}
