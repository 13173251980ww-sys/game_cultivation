using UnityEngine;
using UnityEngine.UI;

/// <summary>主界面好感度。切回主界面时重新同步最新的角色状态。</summary>
public sealed class AffinityMeter : MonoBehaviour
{
    [SerializeField] private Slider bar;
    [SerializeField] private Text valueText;
    private AIMgr manager;

    private void OnEnable()
    {
        manager = AIMgr.Instance;
        manager.CharacterUpdated += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        if (manager != null) manager.CharacterUpdated -= Refresh;
    }

    private void Refresh()
    {
        var affection = manager.Character?.Affection;
        valueText.text = affection?.Value.ToString() ?? "--";
        bar.maxValue = affection?.MaxValue ?? 100;
        bar.SetValueWithoutNotify(affection?.Value ?? 0);
    }
}
