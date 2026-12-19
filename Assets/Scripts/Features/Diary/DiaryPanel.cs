public sealed class DiaryPanel : BasePanel
{
    protected override void ClickButton(string controlName)
    {
        if (controlName == "ExitButton")
            UIMgr.Instance.Navigate<DiaryPanel, MainPanel>(this, E_UILayer.Bottom);
    }
}
