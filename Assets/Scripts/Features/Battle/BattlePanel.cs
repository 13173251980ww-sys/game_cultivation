public sealed class BattlePanel : BasePanel
{
    protected override void ClickButton(string controlName)
    {
        if (controlName == "ExitButton")
            UIMgr.Instance.Navigate<BattlePanel, MainPanel>(this, E_UILayer.Bottom);
    }
}
