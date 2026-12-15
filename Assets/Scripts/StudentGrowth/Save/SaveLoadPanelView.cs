using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace StudentGrowth
{
    public sealed class SaveLoadPanelView : MonoBehaviour
    {
        public event Action<SaveSlotId> SlotSelected;
        public event Action BackRequested, PanelClosed;
        private readonly RawImage[] images = new RawImage[10];
        private readonly Text[] labels = new Text[10];
        private readonly Text[] slotStatuses = new Text[10];
        private readonly Button[] buttons = new Button[10];
        private Text title, status;
        private Button back;
        private MenuTextService text;
        private IReadOnlyList<IReadOnlySaveSlotSummary> slots;
        private bool saving;
        private string campusRunId;
        private string notice;
        public void Bind(MenuTextService service) { text = service; text.Changed += RefreshText; }
        public void Show(IReadOnlyList<IReadOnlySaveSlotSummary> summaries,bool save,string message,string currentCampusRunId = null)
        { slots = summaries; saving = save; notice = message; campusRunId=currentCampusRunId; gameObject.SetActive(true); RefreshText(); }
        public void SetThumbnail(SaveSlotId slot,Texture2D texture)
        {
            // 防御：非工厂路径创建的实例 images[] 可能为空槽位——退出播放时
            // GameApplicationRuntime.OnDestroy → ClearThumbnails 曾在此 NRE（2026-10-14）。
            RawImage image = images[slot.Value];
            if (image == null) return;
            image.texture = texture;
            // 空槽位按原型的 tan 底，不再用冷色块。
            image.color = texture == null ? PrototypeUiKit.Tan : Color.white;
        }
        public void ClearThumbnails() { for(int i=0;i<10;i++) SetThumbnail(new SaveSlotId(i),null); }
        private void RefreshText()
        {
            if (text == null || slots == null) return;
            title.text = saving ? text.Pick("保存游戏","Save game") : text.Pick("读取游戏","Load game");
            back.GetComponentInChildren<Text>().text = text.Pick("返回","Back"); status.text = text.Notice(notice);
            for(int i=0;i<10;i++)
            {
                bool otherCharacter=saving && campusRunId!=null && !slots[i].IsEmpty
                    && slots[i] is SaveSlotSummary detail && detail.RunId!=campusRunId;
                labels[i].text = text.Slot(slots[i]) + (saving && i==0 && campusRunId==null ? "\n替换自动档并启用" : "");
                labels[i].color = slots[i].IsValid ? PrototypeUiKit.Deep : PrototypeUiKit.WoodDark;
                slotStatuses[i].text = !slots[i].IsValid ? "损坏" : otherCharacter ? "已保护" : slots[i].IsEmpty ? "空" : slots[i].SlotId.IsAutomatic ? "自动" : "存档";
                slotStatuses[i].color = !slots[i].IsValid ? PrototypeUiKit.Red : slots[i].IsEmpty ? PrototypeUiKit.Tan : PrototypeUiKit.WoodDark;
                buttons[i].interactable = slots[i].IsValid && !otherCharacter && (saving || !slots[i].IsEmpty);
            }
        }
        private void OnDisable() { PanelClosed?.Invoke(); }
        private void OnDestroy() { if (text != null) text.Changed -= RefreshText; PanelClosed?.Invoke(); }
        public static SaveLoadPanelView Create(RectTransform parent,Font font)
        {
            var panel = MenuUi.Panel("SaveLoadPanel",parent,new Color(PrototypeUiKit.Ink.r,PrototypeUiKit.Ink.g,PrototypeUiKit.Ink.b,.88f)); var view = panel.gameObject.AddComponent<SaveLoadPanelView>();
            // 原型存档面板：纸卡 + 双列槽位（350×56 → 552×120），槽位纸底木边、缩略图 48×32 → 140×90。
            var card = MenuUi.Card(panel,"SaveCard",360,110,1200,860);
            PrototypeUiKit.ApplyPaper(card.GetComponent<Image>());

            view.title = MenuUi.Label(card,font,40,22,620,64,36);
            view.title.color = PrototypeUiKit.Ink;
            var kicker = MenuUi.Label(card,font,660,40,490,32,18);
            kicker.text = "覆盖已占用槽位需确认";
            kicker.color = PrototypeUiKit.WoodDark;
            kicker.alignment = TextAnchor.MiddleRight;

            for(int i=0;i<10;i++)
            {
                int index = i; float x = 36 + (i % 2) * 576; float y = 104 + (i / 2) * 136;
                RectTransform slot = MenuUi.Card(card,"Slot" + i,x,y,552,120);
                Image slotBackground = slot.GetComponent<Image>();
                slotBackground.color = PrototypeUiKit.PaperHi;
                PrototypeUiKit.AddOutline(slot, PrototypeUiKit.Wood, 1f);

                Button button = slot.gameObject.AddComponent<Button>();
                button.targetGraphic = slotBackground;
                button.transition = Selectable.Transition.None;
                view.buttons[i] = button;

                PixelButton pixel = slot.gameObject.AddComponent<PixelButton>();
                pixel.applyOnAwake = false;
                pixel.solidBackground = true;
                pixel.solidNormal = PrototypeUiKit.PaperHi;
                pixel.solidHover = PrototypeUiKit.Paper;
                pixel.solidDisabled = PrototypeUiKit.Tan;
                pixel.background = slotBackground;
                pixel.labelText = null;
                pixel.animateScale = false;
                pixel.hoverOnlyVisual = true;
                pixel.ApplyStyle();

                var image = new GameObject("Thumbnail",typeof(RectTransform),typeof(RawImage)); image.transform.SetParent(slot,false);
                MenuUi.Place((RectTransform)image.transform,16,15,140,90);
                view.images[i] = image.GetComponent<RawImage>(); view.images[i].raycastTarget = false;
                PrototypeUiKit.AddOutline((RectTransform)image.transform, PrototypeUiKit.Ink, 1f);
                view.SetThumbnail(new SaveSlotId(i),null);

                view.labels[i] = MenuUi.Label(slot,font,172,12,292,88,20);
                view.labels[i].alignment = TextAnchor.UpperLeft;
                view.labels[i].color = PrototypeUiKit.Deep;
                view.slotStatuses[i] = MenuUi.Label(slot,font,472,12,64,26,16);
                view.slotStatuses[i].alignment = TextAnchor.MiddleRight;
                view.slotStatuses[i].color = PrototypeUiKit.WoodDark;

                button.onClick.AddListener(() => view.SlotSelected?.Invoke(new SaveSlotId(index)));
            }

            view.status = MenuUi.Label(card,font,40,780,820,50,18);
            view.status.color = PrototypeUiKit.WoodDark;
            view.status.alignment = TextAnchor.UpperLeft;
            view.back = MenuUi.Button(card,font,900,774,240,64,() => view.BackRequested?.Invoke());
            panel.gameObject.SetActive(false); return view;
        }
    }
}
