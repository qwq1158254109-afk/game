using System;
using UnityEngine;
using UnityEngine.UI;

namespace StudentGrowth
{
    public sealed class PauseMenuView : MonoBehaviour
    {
        public event Action ContinueRequested, SaveRequested, LoadRequested, SettingsRequested, TitleRequested, QuitRequested, ConfirmRequested, CancelRequested;
        public RectTransform Root => (RectTransform)transform;
        private GameObject main, confirmation, busy;
        private Text title, prompt, notice, busyText;
        private Button resume, save, load, settings, toTitle, quit, yes, no, saveFirst;
        private PauseConfirmation previousConfirmation;
        private MenuTextService text;
        private PauseMenuCoordinator model;
        private PauseMenuState lastState;
        private RectTransform card;
        public void Bind(PauseMenuCoordinator model,MenuTextService text)
        { this.model = model; this.text = text; text.Changed += Refresh; Refresh(); }
        private void OnDestroy() { if (text != null) text.Changed -= Refresh; }
        public void Refresh()
        {
            if (model == null) return;
            if (model.State == PauseMenuState.Paused && lastState != PauseMenuState.Paused && card != null)
            {
                PanelIntroEffect.Attach(card.gameObject, 6f);
            }

            lastState = model.State;
            bool rootVisible = model.State != PauseMenuState.Gameplay && model.State != PauseMenuState.Settings;
            main.SetActive(model.State == PauseMenuState.Paused);
            var canvas = GetComponent<Canvas>(); canvas.enabled = rootVisible;
            GetComponent<GraphicRaycaster>().enabled = rootVisible;
            busy.SetActive(model.State == PauseMenuState.Busy);
            busyText.text = text.Pick("正在处理，请稍候…","Please wait…");
            title.text = model.IsTitleContext ? text.Pick("学生成长","Student Growth") : text.Pick("暂停","Paused");
            resume.gameObject.SetActive(!model.IsTitleContext);
            Set(resume,text.Pick("继续游戏","Continue"));
            float offset = model.IsTitleContext ? -94f : 0f;
            MenuUi.Place((RectTransform)save.transform,48,244 + offset,524,76);
            MenuUi.Place((RectTransform)load.transform,48,338 + offset,524,76);
            MenuUi.Place((RectTransform)settings.transform,48,432 + offset,524,76);
            MenuUi.Place((RectTransform)toTitle.transform,48,526 + offset,524,76);
            MenuUi.Place((RectTransform)quit.transform,48,620 + offset,524,76);
            Set(save,text.Pick("保存游戏","Save game")); Set(load,text.Pick("读取游戏","Load game")); Set(settings,text.Pick("设置","Settings"));
            Set(toTitle,text.Pick("返回主菜单","Return to title")); Set(quit,text.Pick("退出游戏","Quit game"));
            save.interactable = !model.IsTitleContext; toTitle.interactable = !model.IsTitleContext;
            Set(yes,text.Pick("确认","Confirm")); Set(no,text.Pick("取消","Cancel"));
            notice.text = text.Notice(model.Notice);
            confirmation.SetActive(model.Confirmation != PauseConfirmation.None);
            saveFirst.gameObject.SetActive(model.HasUnsavedChoice);
            if(model.HasUnsavedChoice) Set(yes,"不保存并继续");
            if(model.Confirmation!=previousConfirmation && model.Confirmation!=PauseConfirmation.None) no.Select();
            previousConfirmation=model.Confirmation;
            confirmation.transform.SetAsLastSibling();
            string action = model.Confirmation == PauseConfirmation.Save ? text.Pick("保存到此槽位？已有存档将被替换。","Save to this slot? Its current save will be replaced.") :
                model.Confirmation == PauseConfirmation.Load ? text.Pick("读取此存档？未保存的进度将丢失。","Load this save? Unsaved progress will be lost.") :
                model.Confirmation == PauseConfirmation.ReturnToTitle ? text.Pick("返回主菜单？请先保存当前进度。","Return to title? Save your progress first.") :
                model.Confirmation == PauseConfirmation.NewGame ? text.Pick("开始新游戏？当前未保存进度将丢失。","Start a new game? Unsaved progress will be lost.") :
                text.Pick("退出游戏？请先保存当前进度。","Quit the game? Save your progress first.");
            if(model.Confirmation==PauseConfirmation.ReplaceAutomatic) action="替换自动档并启用\n确认后立即用当前进度替换自动档，启用本局跨天自动保存。其他手动档不会改变。";
            if(model.HasUnsavedChoice) action="当前进度尚未保存。\n保存后继续、不保存并继续，或取消返回游戏。";
            if((model.Confirmation==PauseConfirmation.Save || model.Confirmation==PauseConfirmation.Load || model.Confirmation==PauseConfirmation.ReplaceAutomatic) && model.Slots!=null)
                action+="\n"+text.Slot(model.Slots[model.SelectedSlot.Value]);
            prompt.text = action;
        }
        private static void Set(Button b,string label) => b.GetComponentInChildren<Text>().text = label;

        /// <summary>
        /// 暂停面板按钮统一只看真实鼠标的悬停：EventSystem 会把点过或自动选中的按钮记住
        /// （确认框还会主动 no.Select()），沿用 selected 高亮时鼠标移到别的按钮会两个一起亮，
        /// 看起来就是「悬停不跟鼠标」。
        /// </summary>
        private static Button PauseButton(RectTransform parent,Font font,float x,float y,float w,float h,Action click)
        {
            Button button = MenuUi.Button(parent,font,x,y,w,h,click);
            PixelButton pixel = button.GetComponent<PixelButton>();
            if (pixel != null)
            {
                pixel.hoverOnlyVisual = true;
                // 2026-11-03：暂停面板的按钮很大，0.08s 的悬停缩放看着跟不上手；
                // 这里只保留木色→暖金的即时变色，不做缩放。
                pixel.animateScale = false;
                pixel.RefreshSelectionVisual();
            }

            return button;
        }
        public static PauseMenuView Create(Transform owner,Font font)
        {
            var root = new GameObject("PauseCanvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster)); root.transform.SetParent(owner,false);
            root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay; root.GetComponent<Canvas>().sortingOrder = 6000;
            var scaler = root.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920,1080);
            root.AddComponent<SettingsCanvasFitView>(); var view = root.AddComponent<PauseMenuView>();
            var main = MenuUi.Panel("PausePanel",view.Root,new Color(PrototypeUiKit.Ink.r,PrototypeUiKit.Ink.g,PrototypeUiKit.Ink.b,.72f)); view.main = main.gameObject;
            // 原型暂停面板：左侧窄纸卡（176×240 → 本项目 1920 宽下按 3×/2.25× 适配成 620×860）。
            var card = MenuUi.Card(main,"PauseCard",120,110,620,860); view.card = card;
            PrototypeUiKit.ApplyPaper(card.GetComponent<Image>());
            view.title = MenuUi.Label(card,font,40,24,540,64,36); view.title.color = PrototypeUiKit.Ink;
            var hint = MenuUi.Label(card,font,0,800,620,32,18);
            hint.text = "Esc 返回游戏";
            hint.color = PrototypeUiKit.WoodDark;
            hint.alignment = TextAnchor.MiddleCenter;
            view.resume = PauseButton(card,font,48,150,524,76,() => view.ContinueRequested?.Invoke());
            view.save = PauseButton(card,font,48,244,524,76,() => view.SaveRequested?.Invoke());
            view.load = PauseButton(card,font,48,338,524,76,() => view.LoadRequested?.Invoke());
            view.settings = PauseButton(card,font,48,432,524,76,() => view.SettingsRequested?.Invoke());
            view.toTitle = PauseButton(card,font,48,526,524,76,() => view.TitleRequested?.Invoke());
            view.quit = PauseButton(card,font,48,620,524,76,() => view.QuitRequested?.Invoke());
            view.notice = MenuUi.Label(card,font,40,730,540,56,18); view.notice.color = PrototypeUiKit.WoodDark;
            view.notice.alignment = TextAnchor.UpperLeft;
            var busyPanel = MenuUi.Panel("BusyPanel",view.Root,new Color(PrototypeUiKit.Ink.r,PrototypeUiKit.Ink.g,PrototypeUiKit.Ink.b,.92f));
            view.busy = busyPanel.gameObject; view.busyText = MenuUi.Label(busyPanel,font,300,430,1320,180,24);
            view.busy.SetActive(false);
            var confirm = MenuUi.Panel("PauseConfirmation",view.Root,new Color(PrototypeUiKit.Ink.r,PrototypeUiKit.Ink.g,PrototypeUiKit.Ink.b,.72f)); view.confirmation = confirm.gameObject;
            var confirmCard = MenuUi.Card(confirm,"ConfirmCard",640,300,640,420);
            PrototypeUiKit.ApplyPaper(confirmCard.GetComponent<Image>());
            // 2026-11-03：提示文字原来 18 号，在 1920 参考画布上缩到屏幕上只剩约 10px，
            // 「返回主菜单？请先保存当前进度。」几乎看不清。提到 26 号并加高文本框。
            view.prompt = MenuUi.Label(confirmCard,font,24,20,592,190,26); view.prompt.color = PrototypeUiKit.Deep;
            view.prompt.alignment = TextAnchor.UpperLeft;
            view.yes = PauseButton(confirmCard,font,24,330,280,64,() => view.ConfirmRequested?.Invoke());
            view.no = PauseButton(confirmCard,font,336,330,280,64,() => view.CancelRequested?.Invoke());
            view.saveFirst=PauseButton(confirmCard,font,120,250,400,60,() => view.model.SaveBeforeLeaving());
            Set(view.saveFirst,"保存后继续"); view.saveFirst.gameObject.SetActive(false);
            confirm.gameObject.SetActive(false); root.GetComponent<Canvas>().enabled = false; return view;
        }
    }
    public static class MenuUi
    {
        public static RectTransform Panel(string name,RectTransform parent,Color color)
        {
            var go = new GameObject(name,typeof(RectTransform),typeof(Image)); go.transform.SetParent(parent,false);
            var r = (RectTransform)go.transform; r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
            go.GetComponent<Image>().color = color; return r;
        }
        public static RectTransform Card(RectTransform parent,string name,float x,float y,float w,float h)
        {
            var go = new GameObject(name,typeof(RectTransform),typeof(Image)); go.transform.SetParent(parent,false);
            var r = (RectTransform)go.transform; Place(r,x,y,w,h);
            go.GetComponent<Image>().raycastTarget = true; return r;
        }
        public static Text Label(RectTransform parent,Font font,float x,float y,float w,float h,int size)
        {
            var go = new GameObject("Text",typeof(RectTransform),typeof(Text)); go.transform.SetParent(parent,false);
            Place((RectTransform)go.transform,x,y,w,h); var label = go.GetComponent<Text>(); label.font = font; label.fontSize = size; label.color = PrototypeUiKit.Paper;
            label.alignment = TextAnchor.MiddleCenter; label.raycastTarget = false; return label;
        }
        public static Button Button(RectTransform parent,Font font,float x,float y,float w,float h,Action click)
        {
            var go = new GameObject("Button",typeof(RectTransform),typeof(Image),typeof(Button)); go.transform.SetParent(parent,false); Place((RectTransform)go.transform,x,y,w,h);
            var image = go.GetComponent<Image>(); image.color = PrototypeUiKit.Wood;
            PrototypeUiKit.AddOutline((RectTransform)go.transform, PrototypeUiKit.Ink, 1f);
            var b = go.GetComponent<Button>(); b.targetGraphic = image; b.transition = Selectable.Transition.None;
            var label = Label((RectTransform)go.transform,font,0,0,w,h,28); label.color = PrototypeUiKit.Paper;
            var pixel = go.AddComponent<PixelButton>(); pixel.applyOnAwake = false; pixel.solidBackground = true;
            pixel.solidNormal = PrototypeUiKit.Wood; pixel.solidHover = PrototypeUiKit.Tan; pixel.solidDisabled = PrototypeUiKit.WoodDark;
            pixel.background = image; pixel.labelText = label; pixel.ApplyStyle(); label.fontSize = 28; label.color = PrototypeUiKit.Paper;
            b.onClick.AddListener(() => click()); return b;
        }
        public static void Place(RectTransform r,float x,float y,float w,float h)
        { r.anchorMin = r.anchorMax = r.pivot = new Vector2(0,1); r.anchoredPosition = new Vector2(x,-y); r.sizeDelta = new Vector2(w,h); }
    }
}
