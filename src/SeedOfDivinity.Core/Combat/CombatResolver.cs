using SeedOfDivinity.Core.Divinity;

namespace SeedOfDivinity.Core.Combat;

/// <summary>
/// 동일 사각형 타일 내에서 벌어지는 지상 병력 및 신성 유닛(신 본체 강림, 화신체, 성자, 용사) 간의
/// 전투 결과입니다.
/// </summary>
/// <param name="AttackerArmyDamageDealt">공격측 군대가 수비측 군대에 입힌 일반 병력 피해</param>
/// <param name="DefenderArmyDamageDealt">수비측 군대가 공격측 군대에 입힌 일반 병력 피해</param>
/// <param name="AttackerGodDivinityLost">공격측 신 본체(신성력)가 입은 직접 피해</param>
/// <param name="DefenderGodDivinityLost">수비측 신 본체(신성력)가 입은 직접 피해</param>
/// <param name="DirectDivineClashOccurred">양측 모두 신/화신체가 타일에 존재하여 신격 직접 타격전이 발생했는지 여부</param>
public readonly record struct TileCombatResult(
    int AttackerArmyDamageDealt,
    int DefenderArmyDamageDealt,
    int AttackerGodDivinityLost,
    int DefenderGodDivinityLost,
    bool DirectDivineClashOccurred);

/// <summary>
/// 기획서 5장(지상 타일전과 신격 전쟁)의 동일 타일 내 교전 규칙을 처리하는 판정기입니다.
/// - 양측 신(또는 화신체·성자 등 신성 병력)이 같은 타일에서 교전 시: 서로의 신 본체(신성력)에 직접 피해 발생
/// - 한쪽만 신/화신체가 타일에 존재 시: 신 본체 타격 대신 아군 전투력 증강 및 상대 일반군 피해 증가로 작용
/// </summary>
public static class CombatResolver
{
    /// <summary>
    /// 한 타일 내에서의 교전을 계산하고 필요한 경우 양측 신의 신성력 풀에 직접 피해를 반영합니다.
    /// </summary>
    public static TileCombatResult ResolveSameTileCombat(
        int attackerBasePower,
        bool attackerHasDivineAvatar,
        DivinityPool attackerGodPool,
        int defenderBasePower,
        bool defenderHasDivineAvatar,
        DivinityPool defenderGodPool,
        int divineClashPower = 120)
    {
        int attackerFinalPower = attackerBasePower;
        int defenderFinalPower = defenderBasePower;
        int attackerDivinityLost = 0;
        int defenderDivinityLost = 0;
        bool directClash = false;

        if (attackerHasDivineAvatar && defenderHasDivineAvatar)
        {
            // 양측 모두 신 또는 화신체/성자가 동일 타일에서 맞붙음 -> 서로의 신 본체(신성력)에 직접 피해!
            directClash = true;
            attackerDivinityLost = divineClashPower;
            defenderDivinityLost = divineClashPower;

            attackerGodPool.ApplyDirectDamage(attackerDivinityLost);
            defenderGodPool.ApplyDirectDamage(defenderDivinityLost);
        }
        else if (attackerHasDivineAvatar && !defenderHasDivineAvatar)
        {
            // 공격측만 신/화신체 보유 -> 아군 전투력 +50% 증강 (상대 피해 증가)
            attackerFinalPower = (attackerBasePower * 150) / 100;
        }
        else if (!attackerHasDivineAvatar && defenderHasDivineAvatar)
        {
            // 수비측만 신/화신체 보유 -> 수비측 전투력 +50% 증강
            defenderFinalPower = (defenderBasePower * 150) / 100;
        }

        return new TileCombatResult(
            AttackerArmyDamageDealt: attackerFinalPower,
            DefenderArmyDamageDealt: defenderFinalPower,
            AttackerGodDivinityLost: attackerDivinityLost,
            DefenderGodDivinityLost: defenderDivinityLost,
            DirectDivineClashOccurred: directClash);
    }
}
