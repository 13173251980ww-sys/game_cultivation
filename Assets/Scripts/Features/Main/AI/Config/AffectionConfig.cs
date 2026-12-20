using UnityEngine;

/// <summary>
/// 好感度的初始值、变化限制和关系等级阈值。
/// </summary>
[CreateAssetMenu(
    fileName = "AffectionConfig",
    menuName = "AI/Affection Config")]
public class AffectionConfig : ScriptableObject
{
    [Header("基础配置")]
    [Min(0)] public int initialValue = 10;
    [Min(5)] public int maxValue = 100;

    [Header("好感度限制")]
    [Min(0)] public int dailyGainLimit = 5;
    [Min(1)] public int maxGainPerTurn = 3;
    [Min(1)] public int maxLossPerTurn = 3;
    [Tooltip("除深入交流外，同类正向互动两次加分的最短间隔。设为 0 可关闭冷却。")]
    [Min(0)] public int positiveCooldownMinutes = 10;

    [Header("关系等级阈值")]
    [Min(1)] public int acquaintanceValue = 20;
    [Min(2)] public int friendValue = 40;
    [Min(3)] public int trustedValue = 60;
    [Min(4)] public int intimateValue = 80;
    [Min(5)] public int bondValue = 100;

    private void OnValidate()
    {
        // 让六个阶段始终各有至少一个可用分值。
        maxValue = Mathf.Max(5, maxValue);
        initialValue = Mathf.Clamp(initialValue, 0, maxValue);
        dailyGainLimit = Mathf.Max(0, dailyGainLimit);
        maxGainPerTurn = Mathf.Max(1, maxGainPerTurn);
        maxLossPerTurn = Mathf.Max(1, maxLossPerTurn);
        positiveCooldownMinutes = Mathf.Max(0, positiveCooldownMinutes);
        acquaintanceValue = Mathf.Clamp(acquaintanceValue, 1, maxValue - 4);
        friendValue = Mathf.Clamp(friendValue, acquaintanceValue + 1, maxValue - 3);
        trustedValue = Mathf.Clamp(trustedValue, friendValue + 1, maxValue - 2);
        intimateValue = Mathf.Clamp(intimateValue, trustedValue + 1, maxValue - 1);
        bondValue = Mathf.Clamp(bondValue, intimateValue + 1, maxValue);
    }
}
