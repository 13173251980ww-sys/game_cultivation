using UnityEngine.UI;

/// <summary>主菜单的设置弹窗。输入值随弹窗销毁，不写入角色资源。</summary>
public sealed class SettingsPanel : BasePanel
{
    protected override void ClickButton(string controlName)
    {
        switch (controlName)
        {
            case "ExitButton":
            case "CancelButton":
                UIMgr.Instance.HidePanel<SettingsPanel>();
                break;

            case "DeepSeekKeyVisibilityButton":
                ToggleKeyVisibility("DeepSeekKeyInput", controlName);
                break;

            case "MemNetKeyVisibilityButton":
                ToggleKeyVisibility("MemNetKeyInput", controlName);
                break;

            case "DashScopeKeyVisibilityButton":
                ToggleKeyVisibility("DashScopeKeyInput", controlName);
                break;
        }
    }

    private void ToggleKeyVisibility(string inputName, string buttonName)
    {
        var input = GetControl<InputField>(inputName);
        bool reveal = input.contentType == InputField.ContentType.Password;
        input.contentType = reveal ? InputField.ContentType.Standard : InputField.ContentType.Password;
        input.ForceLabelUpdate();
        GetControl<Button>(buttonName).GetComponentInChildren<Text>().text = reveal ? "隐藏" : "显示";
    }
}
