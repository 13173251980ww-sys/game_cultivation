using UnityEngine;
using UnityEngine.UI;

public sealed class WardrobePanel : BasePanel
{
    public override void ShowMe()
    {
        base.ShowMe();
        var main = UIMgr.Instance.GetPanel<MainPanel>();
        if (main != null)
            GetControl<Button>(main.CurrentOutfit)?.transform.Find("EquippedBadge")?.gameObject.SetActive(true);
    }

    protected override void ClickButton(string controlName)
    {
        var group = GetComponent<CanvasGroup>();
        if (!group.interactable)
            return;

        var main = UIMgr.Instance.GetPanel<MainPanel>();
        if (controlName == "ExitButton" || controlName == main?.CurrentOutfit)
        {
            ReturnToMain();
            return;
        }

        if (main == null || !controlName.StartsWith("Outfit", System.StringComparison.Ordinal))
            return;

        group.interactable = false;
        main.ChangeOutfit(controlName, changed =>
        {
            if (this == null)
                return;
            group.interactable = true;
            if (changed)
                ReturnToMain();
        });
    }

    private void ReturnToMain()
    {
        UIMgr.Instance.Navigate<WardrobePanel, MainPanel>(this, E_UILayer.Bottom);
    }
}
