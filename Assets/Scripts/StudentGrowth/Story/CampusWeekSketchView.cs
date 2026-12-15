using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Part = StudentGrowth.CampusWeekSketch.Part;

namespace StudentGrowth
{
    // Reuse the active classroom choice canvas, its input module and the journal's modal gate.
    // No global draft, player polling or scene object survives closing the sketchbook.
    internal sealed class CampusWeekSketchView
    {
        readonly CampusWeekSketch draft;
        readonly CampusJournalModal modal;
        readonly RectTransform sheet;
        readonly int openedFrame;
        readonly Button[] regions = new Button[3];
        readonly Text[] labels = new Text[3];
        readonly CampusWeekSketchArt art;
        Button hand, skip, close;
        Text count, instruction;

        CampusWeekSketchView(string title, string voice, CampusWeekSketch draft, Part marks)
        {
            this.draft = draft;
            openedFrame = Time.frameCount;
            var host = MapEventChoiceView.Ensure();
            RectTransform root = PrototypeUiKit.NewRect((RectTransform)host.transform, "WeekSketch");
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = root.offsetMax = Vector2.zero;
            modal = CampusJournalModal.Build(root, "Sketchbook", new Vector2(872, 546));
            modal.Closed += () => { draft?.Cancel(); UnityEngine.Object.Destroy(root.gameObject); };
            sheet = modal.Sheet;
            CampusJournalUi.Surface(sheet, "Header", 3,3,866,52, CampusJournalUi.Wood);
            Label("Title", 24,8,232,40, title, 24).fontStyle = FontStyle.Bold;
            Label("Voice", 258,8,590,40, voice, 18);
            CampusJournalUi.Surface(sheet, "Mount", 22,72,584,344, CampusJournalUi.Frame);
            var paper = PrototypeUiKit.Place(sheet, "WindowSketch", 26,76,576,336);
            art = CampusWeekSketchArt.Draw(paper, marks);
            PrototypeUiKit.Solid(sheet, "Rule", 24,470,824,1, CampusJournalUi.Divider);
        }

        Text Label(string name, int x, int y, int width, int height, string text, int size)
        {
            Text label = CampusJournalUi.Label(sheet, name, x,y,width,height, text,size,
                CampusJournalUi.Ink, TextAnchor.MiddleLeft);
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.raycastTarget = false;
            return label;
        }

        bool Start(Button focus)
        {
            // The parent event just consumed this frame. Do not bypass any *other* modal.
            if (!GameplayInputGate.IsHeldByOthers(modal) && modal.TryOpen(focus, null, true)) return true;
            draft?.Cancel();
            UnityEngine.Object.Destroy(modal.gameObject);
            return false;
        }

        bool CanAct() => modal != null && modal.IsOpen && Time.frameCount != openedFrame
            && !GameplayInputGate.IsHeldByOthers(modal);

        public static bool Open(CampusWeekSketch draft, string cost, Action<bool, Action> finish)
        {
            var view = new CampusWeekSketchView("阿禾的半张窗景",
                "阿禾：「快看，树影又挪了一点。你想先记住哪儿？」", draft, Part.None);
            view.Edit(cost, finish);
            return view.Start(view.regions[0]);
        }

        public static void Revisit(GameSessionState s, bool present)
        {
            var blank = CampusWeekSketch.Result(s);
            bool old = blank == Part.None;
            string title = old ? "留给你的半张画" : "我和阿禾的窗景";
            string voice = old ? "画纸上有一道浅浅的折痕。"
                : present ? CampusWeekSketch.Reply(blank) : "翻到那一页，想起当时两个人挨着坐的样子。";
            var view = new CampusWeekSketchView(title, voice, null, old ? Part.None : CampusWeekSketch.All ^ blank);
            view.Label("Caption", 626,82,222,44, old ? "共同留白" : CampusWeekSketch.Label(blank)+"留白", 23)
                .fontStyle = FontStyle.Bold;
            view.Label("Memory", 626,130,222,180, CampusWeekSketch.Memory(blank),19)
                .alignment = TextAnchor.UpperLeft;
            view.Label("Note", 26,420,810,42, "重看不花时间，也不会再领一张牌。", 16);
            Button button = CampusJournalUi.Button(view.sheet, "WeekSketch_Close", 624,486,224,42,
                "合上画本", () => { if (view.CanAct()) view.modal.Close(); }, true);
            view.Start(button);
        }

        void Edit(string cost, Action<bool, Action> finish)
        {
            count = Label("Count", 626,74,222,40,"",22);
            count.fontStyle = FontStyle.Bold;
            Label("Hint", 626,115,220,52, "只来得及补两笔。\n再选同一处，就能擦掉。", 17);
            AddRegion(0, Part.Tree, 26,76,288,252);
            AddRegion(1, Part.Frame, 314,76,288,180);
            AddRegion(2, Part.Chair, 314,256,288,156);
            instruction = Label("Preview", 626,348,222,68,"",17);
            Label("Controls", 26,421,578,41, "点画面或用方向键选区、回车落笔。合上画本不扣时间。", 16);
            Label("Cost", 616,421,235,41, cost, 16).alignment = TextAnchor.MiddleRight;
            close = CampusJournalUi.Button(sheet, "WeekSketch_Cancel", 24,486,170,42, "合上画本",
                () => { if (CanAct()) modal.Close(); });
            skip = CampusJournalUi.Button(sheet, "WeekSketch_Skip", 418,486,190,42, "让阿禾收尾",
                () => { if (CanAct()) finish(true, modal.Close); });
            hand = CampusJournalUi.Button(sheet, "WeekSketch_Hand", 624,486,224,42, "把画递给阿禾",
                () => { if (CanAct() && draft.Blank != Part.None) finish(false, modal.Close); }, true);
            Label("Time", 210,483,200,48, "交画或收尾\n都用一次放学", 16);
            Refresh();
        }

        void AddRegion(int index, Part part, int x, int y, int width, int height)
        {
            void Mark()
            {
                if (!CanAct()) return;
                if (!draft.Toggle(part))
                {
                    instruction.text = "已经两笔了。先擦去一笔，再换个位置。";
                    return;
                }
                Refresh();
            }

            var button = CampusJournalUi.Button(sheet, "WeekSketch_"+part, 624,177+index*57,224,45,"", Mark);
            regions[index] = button;
            labels[index] = button.GetComponentInChildren<Text>();
            // The illustration itself is clickable as well as the corresponding text label.
            var hit = PrototypeUiKit.Place(sheet, "Pencil_"+part, x,y,width,height);
            var wash = PrototypeUiKit.Fill(hit, Color.white, true);
            var touch = hit.gameObject.AddComponent<Button>();
            touch.navigation = new Navigation { mode = Navigation.Mode.None };
            touch.targetGraphic = wash;
            var colors = touch.colors;
            colors.normalColor = colors.selectedColor = Color.clear;
            colors.highlightedColor = new Color(1f,0.8f,0.28f,0.15f);
            colors.pressedColor = new Color(0.5f,0.35f,0.17f,0.18f);
            colors.fadeDuration = 0f;
            touch.colors = colors;
            touch.onClick.AddListener(() => {
                if (!CanAct()) return;
                EventSystem.current?.SetSelectedGameObject(button.gameObject);
                Mark();
            });
        }

        static void Link(Button button, Button up, Button down, Button left, Button right)
        {
            button.navigation = new Navigation { mode = Navigation.Mode.Explicit,
                selectOnUp = up, selectOnDown = down, selectOnLeft = left, selectOnRight = right };
        }

        void Refresh()
        {
            art.Show(draft.Marks);
            bool ready = draft.Blank != Part.None;
            int strokes = ready ? 2 : draft.Marks == Part.None ? 0 : 1;
            count.text = "落笔  " + strokes + " / 2";
            instruction.text = ready ? "留白：" + CampusWeekSketch.Label(draft.Blank) + "。\n这张画可以递给阿禾了。"
                : strokes == 0 ? "树影已经画了一半。" : "再挑一处，另一处就留给这张纸。";
            hand.interactable = ready;
            Button next = ready ? hand : skip;
            for (int i = 0; i < 3; i++)
            {
                Part part = (Part)(1 << i);
                bool marked = (part & draft.Marks) != 0;
                CampusJournalUi.SetButtonState(regions[i], marked);
                labels[i].text = CampusWeekSketch.Label(part) + (marked ? "  ·  擦去" : ready ? "  ·  留白" : "  ·  落笔");
                Button up = i == 0 ? close : regions[i-1];
                Button down = i == 2 ? next : regions[i+1];
                Link(regions[i], up, down, up, down);
            }
            Link(close, regions[2], regions[0], next, skip);
            Link(skip, regions[2], regions[0], close, ready ? hand : close);
            Link(hand, regions[2], regions[0], skip, close);
        }
    }
}
