/// <summary>预制体按钮名与 Addressables 标签相同。解锁跟随角色配置中的关系阈值。</summary>
internal static class OutfitRules
{
    internal const string Default = "Outfit08_LabCoat";

    internal static AffectionLevel? Required(string outfit) => outfit switch
    {
        Default or "Outfit01_BlueRibbon" or "Outfit03_Sailor" => AffectionLevel.Stranger,
        "Outfit04_Bomber" => AffectionLevel.Acquaintance,
        "Outfit05_Shirt" => AffectionLevel.Friend,
        "Outfit07_Aqua" => AffectionLevel.Trusted,
        "Outfit02_MidnightLace" or "Outfit06_Bunny" => AffectionLevel.Intimate,
        "Outfit09_RoseQipao" => AffectionLevel.Bond,
        _ => null
    };

    internal static bool CanWear(string outfit, AffectionService affection) =>
        Required(outfit) is AffectionLevel level &&
        level <= (affection?.UnlockedLevel ?? AffectionLevel.Stranger);
}
