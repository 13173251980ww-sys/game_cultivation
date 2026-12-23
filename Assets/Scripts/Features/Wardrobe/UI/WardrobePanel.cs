using DG.Tweening;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public sealed class WardrobePanel : TweenPanel
{
    private MainPanel main;
    private RectTransform outfits;
    private WardrobeGlow glow;
    private AIMgr manager;
    private UINotice hint;
    private Sequence reject;
    private Tween selection;
    private bool changing;

    public override void ShowMe()
    {
        base.ShowMe();
        ClockworkBackdrop.Install(Layout.Find("Background"), ClockworkBackdrop.Surface.Page);
        main = UIMgr.Instance.GetPanel<MainPanel>();
        outfits = (RectTransform)Layout.Find("Outfits");
        if (glow == null) glow = WardrobeGlow.Install(outfits);
        manager = AIMgr.Instance;
        manager.CharacterUpdated -= Refresh;
        manager.CharacterUpdated += Refresh;
        hint ??= main?.CreateNotice(Layout, new Vector2(.5f, .5f), new Vector2(0, -410));
        Refresh();
        var seq = EnterPage("WardrobeTitle");
        foreach (RectTransform card in outfits)
        {
            // 位置由 GridLayoutGroup 驱动，错开透明度和缩放，保持最后一行的居中位置。
            int i = card.GetSiblingIndex();
            float at = .018f + .041f * (i / 2) + .014f * (i % 2);
            seq.Insert(at, DOTweenMgr.Group(card).DOFade(1, .155f).From(0));
            seq.Insert(at, card.DOScale(1, .23f).From(.89f).SetEase(Ease.OutCubic));
        }
    }

    private void Refresh()
    {
        var affection = manager.Character?.Affection;
        foreach (RectTransform card in outfits)
        {
            bool locked = !OutfitRules.CanWear(card.name, affection);
            bool selected = !locked && card.name == main?.CurrentOutfit;
            if (selected) glow.Mark(card, false);
            card.Find("LockedBadge").gameObject.SetActive(locked);
            card.Find("EquippedBadge").gameObject.SetActive(selected);
            card.Find("Label").GetComponent<Text>().color = selected ? UIAccent.Gold : UIAccent.Cream;
            card.Find("Preview").GetComponent<Image>().color = locked ? new Color(.63f, .61f, .58f) : Color.white;
            card.Find("Paper").GetComponent<Image>().color = locked ? new Color(.76f, .74f, .7f) : Color.white;
        }
    }

    protected override void ClickButton(string controlName)
    {
        if (!PanelGroup.interactable || changing) return;
        if (controlName == "ExitButton")
        {
            Audio.PlaySound("ButtonBack", .9f);
            UIMgr.Instance.Navigate<WardrobePanel, MainPanel>(this, E_UILayer.Bottom);
            return;
        }
        if (main == null || !(OutfitRules.Required(controlName) is AffectionLevel required)) return;
        var card = GetControl<Button>(controlName).transform;
        if (!OutfitRules.CanWear(controlName, manager.Character?.Affection))
        {
            var badge = card.Find("LockedBadge");
            reject?.Complete();
            reject = Motion.Timeline(this);
            reject.Append(badge.DOPunchRotation(Vector3.forward * 14, .32f, 5))
                .Join(card.Find("Preview").DOPunchPosition(Vector3.right * 13, .28f, 6))
                .OnKill(() =>
                {
                    reject = null;
                    if (badge != null) badge.localRotation = Quaternion.identity;
                });
            Audio.PlaySound("ButtonDenied", .94f);
            hint.Show("达到「" + AffectionService.NameOf(required) + "」后解锁", badge.Find("LockIcon").GetComponent<Image>().sprite);
            return;
        }

        hint.Hide();
        if (controlName == main.CurrentOutfit)
        {
            Audio.PlaySound("ButtonConfirm", .5f);
            Emphasize(card);
            return;
        }
        changing = true;
        main.ChangeOutfit(controlName, changed =>
        {
            if (this == null) return;
            changing = false;
            if (!changed)
            {
                UIError.OutfitLoadFailed.Show();
                return;
            }
            main.OutfitSelected(card.Find("Label").GetComponent<Text>().text);
            Refresh();
            Emphasize(card);
            Audio.PlaySound("WardrobeChange", 1.15f);
        });
    }

    private void Emphasize(Transform card)
    {
        glow.Mark((RectTransform)card, true);
        selection?.Complete();
        var mark = card.Find("EquippedBadge");
        selection = mark.DOScale(1, .26f).From(.88f).SetEase(Ease.OutBack)
            .SetUpdate(true).SetLink(gameObject).OnKill(() => selection = null);
    }

    public override void HideMe(UnityAction callback = null)
    {
        if (manager != null) manager.CharacterUpdated -= Refresh;
        hint?.Hide();
        LeavePage(outfits, callback);
    }

    protected override void OnDestroy()
    {
        if (manager != null) manager.CharacterUpdated -= Refresh;
        base.OnDestroy();
    }
}
