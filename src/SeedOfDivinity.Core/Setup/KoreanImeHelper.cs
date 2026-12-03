using System;

namespace SeedOfDivinity.Core.Setup;

/// <summary>
/// Godot 4.7.2 Windows 한글 IME(Microsoft 입력기)에서 스페이스바 없이 연속 타이핑할 때
/// 확정 음절 이벤트가 누락되어 앞 글자가 덮어써지는 엔진 회귀 버그(Godot Issue #123269)를 보정하기 위한
/// 순수 C# 한글 유니코드 음절 전이·분해·결합 헬퍼입니다.
/// </summary>
public static class KoreanImeHelper
{
    private const char HangulSyllableBase = '\uAC00';
    private const char HangulSyllableLast = '\uD7A3';
    private const int JungseongCount = 21;
    private const int JongseongCount = 28;
    private const int SyllablePerChoseong = JungseongCount * JongseongCount; // 588

    // 초성 인덱스(0..18)에 대응하는 호환 자모('ㄱ'..'ㅎ')
    private static readonly char[] ChoseongJamoTable =
    [
        'ㄱ', 'ㄲ', 'ㄴ', 'ㄷ', 'ㄸ', 'ㄹ', 'ㅁ', 'ㅂ', 'ㅃ',
        'ㅅ', 'ㅆ', 'ㅇ', 'ㅈ', 'ㅉ', 'ㅊ', 'ㅋ', 'ㅌ', 'ㅍ', 'ㅎ'
    ];

    /// <summary>
    /// 주어진 문자가 한글 완성형 음절('가'~'힣', U+AC00~U+D7A3)인지 판별합니다.
    /// </summary>
    public static bool IsComposedHangulSyllable(char ch) =>
        ch >= HangulSyllableBase && ch <= HangulSyllableLast;

    /// <summary>
    /// 주어진 문자가 한글 호환 자모('ㄱ'~'ㅣ', U+3131~U+3163)인지 판별합니다.
    /// </summary>
    public static bool IsCompatibilityJamo(char ch) =>
        ch >= '\u3131' && ch <= '\u3163';

    /// <summary>
    /// 이전 IME 조합 문자열(<paramref name="previousIme"/>)과 현재 IME 조합 문자열(<paramref name="currentIme"/>)의
    /// 음절 경계 전이를 비교하여, 방금 확정(Commit)되었어야 할 완성 음절을 검출합니다.
    /// 동일 음절 내부에서 조합이 진행 중이거나 Backspace 역방향 분해인 경우 <c>null</c>을 반환합니다.
    /// </summary>
    /// <param name="previousIme">직전 <c>NotificationOsImeUpdate</c> 시점의 조합 문자열</param>
    /// <param name="currentIme">현재 <c>NotificationOsImeUpdate</c> 시점의 조합 문자열</param>
    /// <param name="isBackspace">현재 Backspace 키가 눌린 상태인지 여부</param>
    /// <returns>확정된 음절 문자열(예: <c>"가"</c>, <c>"신"</c>, <c>"달"</c>) 또는 확정 음절이 없으면 <c>null</c></returns>
    public static string? DetectCommittedSyllable(string? previousIme, string? currentIme, bool isBackspace = false)
    {
        if (isBackspace ||
            string.IsNullOrEmpty(previousIme) ||
            string.Equals(previousIme, currentIme, StringComparison.Ordinal))
        {
            return null;
        }

        char prev = previousIme[0];

        // 직전 상태가 완성형 음절이 아닌 단독 자모(예: 'ㄱ' -> '가', 또는 Backspace로 'ㄱ' -> "")이면 확정 음절 없음
        if (!IsComposedHangulSyllable(prev))
        {
            return null;
        }

        // 완성형 음절('가'~'힣') 조합 상태에서 IME 조합 문자열이 비워진("") 경우:
        // 한글 2벌식에서 완성형 음절에 Backspace를 누르면 반드시 자모('가' -> 'ㄱ')를 먼저 거치므로,
        // 완성형 음절이 곧바로 ""가 된 것은 조합 완료(포커스 이동/버튼 클릭/엔터 등)로 인한 음절 확정임
        if (string.IsNullOrEmpty(currentIme))
        {
            return prev.ToString();
        }

        char curr = currentIme[0];

        DecomposeSyllable(prev, out int prevCho, out int prevJung, out int prevJong);

        // 1. 완성형 음절에서 단독 호환 자모('ㄱ'~'ㅣ')로 전환된 경우 (예: "신" -> "ㄷ", "가" -> "ㅃ")
        if (IsCompatibilityJamo(curr))
        {
            // 받침 없는 완성형 음절(예: "가")에서 받침으로 들어갈 수 있는 동일 초성 자모("ㄱ")로 변한 경우는
            // 정방향 타이핑에서는 항상 받침("각")이 되므로 수학적으로 Backspace 중성 삭제임
            if (prevJong == 0 &&
                curr == ChoseongJamoTable[prevCho] &&
                CanConsonantAttachAsJongseong(curr))
            {
                return null;
            }

            return prev.ToString();
        }

        // 2. 완성형 음절에서 다른 완성형 음절로 전환된 경우
        if (IsComposedHangulSyllable(curr))
        {
            DecomposeSyllable(curr, out int currCho, out int currJung, out int currJong);

            // (A) 동일 음절 내 정방향 확장인지 검사 (복합 모음 결합, 단받침 추가, 겹받침 확장)
            if (prevCho == currCho)
            {
                if (prevJong == 0 && currJong == 0 && IsCompoundVowelExtension(prevJung, currJung))
                {
                    return null;
                }

                if (prevJung == currJung && prevJong == 0 && currJong > 0)
                {
                    return null;
                }

                if (prevJung == currJung && prevJong > 0 && currJong > 0 && IsCompoundJongseongExtension(prevJong, currJong))
                {
                    return null;
                }
            }

            // (B) 연음 분할(Liaison Split) 검사:
            // 이전 음절의 받침(단받침 또는 겹받침의 뒷자음)이 다음 모음과 결합해 새 음절의 초성으로 이동한 경우
            // 예: "간" + 'ㅏ' -> "나" (확정: "가"), "닭" + 'ㅏ' -> "가" (확정: "달")
            if (prevJong > 0 &&
                currJong == 0 &&
                TrySplitJongseongForLiaison(prevJong, currCho, out int remainingJong))
            {
                return ComposeSyllable(prevCho, prevJung, remainingJong).ToString();
            }

            // (C) 동일 음절 내 역방향 분해(Backspace 플래그 누락 방어):
            // 예: "닭" -> "달", "간" -> "가", "과" -> "고"
            if (prevCho == currCho)
            {
                if (prevJung == currJung && prevJong > 0 && currJong > 0 && IsCompoundJongseongExtension(currJong, prevJong))
                {
                    return null;
                }

                if (prevJung == currJung && prevJong > 0 && currJong == 0)
                {
                    return null;
                }

                if (prevJong == 0 && currJong == 0 && IsCompoundVowelExtension(currJung, prevJung))
                {
                    return null;
                }
            }

            // (D) 초고속 입력으로 자음+모음이 한 프레임에 묶여 새 음절로 바로 전이된 경우 (예: "신" -> "드")
            return prev.ToString();
        }

        return null;
    }

    /// <summary>
    /// 확정된 텍스트(<paramref name="committedText"/>)와 현재 조합 중인 IME 텍스트(<paramref name="activeImeText"/>)를
    /// 합산한 뒤 최대 글자 수(<paramref name="maxLength"/>, 기본 8자)로 안전하게 자릅니다.
    /// </summary>
    public static string ClampTrueName(string? committedText, string? activeImeText, int maxLength = NewGameConfig.MaxTrueNameLength)
    {
        string baseText = committedText ?? string.Empty;
        string imeText = activeImeText ?? string.Empty;

        if (maxLength <= 0)
        {
            return string.Empty;
        }

        if (baseText.Length >= maxLength)
        {
            return baseText[..maxLength];
        }

        if (string.IsNullOrEmpty(imeText))
        {
            return baseText;
        }

        int remaining = maxLength - baseText.Length;
        string clampedIme = imeText.Length <= remaining ? imeText : imeText[..remaining];
        return baseText + clampedIme;
    }

    /// <summary>
    /// 완성형 한글 음절을 초성(0..18), 중성(0..20), 종성(0..27) 인덱스로 분해합니다.
    /// </summary>
    public static void DecomposeSyllable(char syllable, out int choseong, out int jungseong, out int jongseong)
    {
        int code = syllable - HangulSyllableBase;
        choseong = code / SyllablePerChoseong;
        jungseong = (code / JongseongCount) % JungseongCount;
        jongseong = code % JongseongCount;
    }

    /// <summary>
    /// 초성(0..18), 중성(0..20), 종성(0..27) 인덱스를 완성형 한글 음절 문자로 결합합니다.
    /// </summary>
    public static char ComposeSyllable(int choseong, int jungseong, int jongseong) =>
        (char)(HangulSyllableBase + (choseong * SyllablePerChoseong) + (jungseong * JongseongCount) + jongseong);

    private static bool CanConsonantAttachAsJongseong(char jamo) =>
        jamo is not ('ㄸ' or 'ㅃ' or 'ㅉ');

    /// <summary>
    /// 기본 중성 모음에서 복합 모음으로 확장되는지 검사합니다.
    /// 중성 인덱스: ㅏ(0) ㅐ(1) ㅑ(2) ㅒ(3) ㅓ(4) ㅔ(5) ㅕ(6) ㅖ(7) ㅗ(8) ㅘ(9) ㅙ(10) ㅚ(11) ㅛ(12) ㅜ(13) ㅝ(14) ㅞ(15) ㅟ(16) ㅠ(17) ㅡ(18) ㅢ(19) ㅣ(20)
    /// </summary>
    private static bool IsCompoundVowelExtension(int baseJung, int targetJung) =>
        (baseJung, targetJung) switch
        {
            (8, 9 or 10 or 11) => true,   // ㅗ -> ㅘ, ㅙ, ㅚ
            (9, 10) => true,              // ㅘ -> ㅙ
            (13, 14 or 15 or 16) => true, // ㅜ -> ㅝ, ㅞ, ㅟ
            (14, 15) => true,             // ㅝ -> ㅞ
            (18, 19) => true,             // ㅡ -> ㅢ
            _ => false
        };

    /// <summary>
    /// 단받침에서 겹받침으로 확장되는지 검사합니다.
    /// 종성 인덱스: 없음(0) ㄱ(1) ㄲ(2) ㄳ(3) ㄴ(4) ㄵ(5) ㄶ(6) ㄷ(7) ㄹ(8) ㄺ(9) ㄻ(10) ㄼ(11) ㄽ(12) ㄾ(13) ㄿ(14) ㅀ(15) ㅁ(16) ㅂ(17) ㅄ(18) ㅅ(19) ㅆ(20) ㅇ(21) ㅈ(22) ㅊ(23) ㅋ(24) ㅌ(25) ㅍ(26) ㅎ(27)
    /// </summary>
    private static bool IsCompoundJongseongExtension(int baseJong, int targetJong) =>
        (baseJong, targetJong) switch
        {
            (1, 2 or 3) => true,                               // ㄱ -> ㄲ, ㄳ
            (4, 5 or 6) => true,                               // ㄴ -> ㄵ, ㄶ
            (8, 9 or 10 or 11 or 12 or 13 or 14 or 15) => true, // ㄹ -> ㄺ, ㄻ, ㄼ, ㄽ, ㄾ, ㄿ, ㅀ
            (17, 18) => true,                                  // ㅂ -> ㅄ
            (19, 20) => true,                                  // ㅅ -> ㅆ
            _ => false
        };

    /// <summary>
    /// 이전 음절의 종성(<paramref name="prevJong"/>)에서 자음이 분리되어 다음 음절의 초성(<paramref name="nextCho"/>)이 되었는지 판별하고,
    /// 분리 후 이전 음절에 남게 되는 종성 인덱스(<paramref name="remainingJong"/>)를 반환합니다.
    /// </summary>
    private static bool TrySplitJongseongForLiaison(int prevJong, int nextCho, out int remainingJong)
    {
        char nextChoJamo = ChoseongJamoTable[nextCho];

        switch (prevJong)
        {
            case 1 when nextChoJamo == 'ㄱ': remainingJong = 0; return true; // ㄱ -> 없음 + ㄱ
            case 2 when nextChoJamo == 'ㄲ': remainingJong = 0; return true; // ㄲ -> 없음 + ㄲ
            case 2 when nextChoJamo == 'ㄱ': remainingJong = 1; return true; // ㄲ -> ㄱ + ㄱ
            case 3 when nextChoJamo == 'ㅅ': remainingJong = 1; return true; // ㄳ -> ㄱ + ㅅ
            case 4 when nextChoJamo == 'ㄴ': remainingJong = 0; return true; // ㄴ -> 없음 + ㄴ
            case 5 when nextChoJamo == 'ㅈ': remainingJong = 4; return true; // ㄵ -> ㄴ + ㅈ
            case 6 when nextChoJamo == 'ㅎ': remainingJong = 4; return true; // ㄶ -> ㄴ + ㅎ
            case 7 when nextChoJamo == 'ㄷ': remainingJong = 0; return true; // ㄷ -> 없음 + ㄷ
            case 8 when nextChoJamo == 'ㄹ': remainingJong = 0; return true; // ㄹ -> 없음 + ㄹ
            case 9 when nextChoJamo == 'ㄱ': remainingJong = 8; return true; // ㄺ -> ㄹ + ㄱ
            case 10 when nextChoJamo == 'ㅁ': remainingJong = 8; return true; // ㄻ -> ㄹ + ㅁ
            case 11 when nextChoJamo == 'ㅂ': remainingJong = 8; return true; // ㄼ -> ㄹ + ㅂ
            case 12 when nextChoJamo == 'ㅅ': remainingJong = 8; return true; // ㄽ -> ㄹ + ㅅ
            case 13 when nextChoJamo == 'ㅌ': remainingJong = 8; return true; // ㄾ -> ㄹ + ㅌ
            case 14 when nextChoJamo == 'ㅍ': remainingJong = 8; return true; // ㄿ -> ㄹ + ㅍ
            case 15 when nextChoJamo == 'ㅎ': remainingJong = 8; return true; // ㅀ -> ㄹ + ㅎ
            case 16 when nextChoJamo == 'ㅁ': remainingJong = 0; return true; // ㅁ -> 없음 + ㅁ
            case 17 when nextChoJamo == 'ㅂ': remainingJong = 0; return true; // ㅂ -> 없음 + ㅂ
            case 18 when nextChoJamo == 'ㅅ': remainingJong = 17; return true; // ㅄ -> ㅂ + ㅅ
            case 19 when nextChoJamo == 'ㅅ': remainingJong = 0; return true; // ㅅ -> 없음 + ㅅ
            case 20 when nextChoJamo == 'ㅆ': remainingJong = 0; return true; // ㅆ -> 없음 + ㅆ
            case 20 when nextChoJamo == 'ㅅ': remainingJong = 19; return true; // ㅆ -> ㅅ + ㅅ
            case 21 when nextChoJamo == 'ㅇ': remainingJong = 0; return true; // ㅇ -> 없음 + ㅇ
            case 22 when nextChoJamo == 'ㅈ': remainingJong = 0; return true; // ㅈ -> 없음 + ㅈ
            case 23 when nextChoJamo == 'ㅊ': remainingJong = 0; return true; // ㅊ -> 없음 + ㅊ
            case 24 when nextChoJamo == 'ㅋ': remainingJong = 0; return true; // ㅋ -> 없음 + ㅋ
            case 25 when nextChoJamo == 'ㅌ': remainingJong = 0; return true; // ㅌ -> 없음 + ㅌ
            case 26 when nextChoJamo == 'ㅍ': remainingJong = 0; return true; // ㅍ -> 없음 + ㅍ
            case 27 when nextChoJamo == 'ㅎ': remainingJong = 0; return true; // ㅎ -> 없음 + ㅎ
            default:
                remainingJong = 0;
                return false;
        }
    }
}
