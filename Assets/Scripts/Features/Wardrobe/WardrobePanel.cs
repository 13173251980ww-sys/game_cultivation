public sealed class WardrobePanel : BasePanel
{
    protected override void ClickButton(string controlName)
    {
        if (controlName == "ExitButton")
            UIMgr.Instance.Navigate<WardrobePanel, MainPanel>(this, E_UILayer.Bottom);
    }
}
