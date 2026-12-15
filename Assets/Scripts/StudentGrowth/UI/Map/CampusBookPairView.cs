using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static StudentGrowth.PrototypeUiKit;
using Draft = StudentGrowth.CampusWeekBookShelf.Pairing;

namespace StudentGrowth
{
    // Only the two movable books live in this view. The draft and live scene own
    // validation and the eventual time/appointment/method transaction respectively.
    internal sealed class CampusBookPairView
    {
        readonly Draft draft;
        readonly CampusJournalModal modal;
        readonly Button[] books = new Button[2];
        readonly Button[] sleeves = new Button[2];
        readonly Text[] slots = new Text[2];
        readonly RectTransform[] spines = new RectTransform[2];
        readonly int opened = Time.frameCount;
        readonly Button close, file;
        readonly Text hint;
        readonly Action onFiled;
        int held;
        bool handedOver;

        public static void Open(Draft draft, string cost, Action file)
        {
            var view = new CampusBookPairView(draft, cost, file);
            if (!GameplayInputGate.IsHeldByOthers(view.modal) &&
                view.modal.TryOpen(view.books[0], null, true)) return;
            draft.Cancel();
            UnityEngine.Object.Destroy(view.modal.gameObject);
        }

        CampusBookPairView(Draft draft, string cost, Action fileBooks)
        {
            this.draft = draft;
            onFiled = fileBooks;
            var root = NewRect((RectTransform)MapEventChoiceView.Ensure().transform, "BookTable");
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = root.offsetMax = Vector2.zero;
            modal = CampusJournalModal.Build(root, "ShelfTable", new Vector2(774, 468));
            modal.Closed += () =>
            {
                if (!handedOver) draft.Cancel();
                UnityEngine.Object.Destroy(root.gameObject);
            };
            var sheet = modal.Sheet;
            var prop = Resources.Load<Sprite>(CampusWeekMapProps.Art + "shelf_mismatch");
            if (prop)
            {
                var icon = Fill(Place(sheet, "FromShelf", 22, 8, 48, 56), Color.white, false);
                icon.sprite = prop;
                icon.preserveAspect = true;
            }
            InkLabel(sheet, "Title", 82, 13, 274, 40, "装错的封套", 26, Ink);
            InkLabel(sheet, "Cost", 344, 13, 406, 40, cost, 19, Deep, TextAnchor.MiddleRight);
            Solid(sheet, "Rule", 24, 68, 726, 2, Gold);
            InkLabel(sheet, "Loose", 24, 78, 334, 30, "抽出来的两本练习册", 20, WoodDark);
            InkLabel(sheet, "Records", 408, 78, 340, 30, "封套里的借阅记录", 20, WoodDark);
            for (int i = 0; i < 2; ++i)
            {
                int row = i;
                int id = i == 0 ? Draft.Lower : Draft.Upper;
                int record = i == 0 ? Draft.Upper : Draft.Lower;
                int y = 114 + i * 111;
                var from = Place(sheet, "ShelfPick" + id, 24, y, 342, 100);
                books[i] = CampusJournalUi.Button(from);
                books[i].onClick.AddListener(() => { if (Active()) Pick(id); });
                slots[i] = InkLabel(from, "Location", 10, 18, 322, 64, "", 19, Deep, TextAnchor.MiddleCenter);
                var to = Place(sheet, row == 0 ? "ShelfUpper" : "ShelfLower", 408, y, 342, 100);
                sleeves[i] = CampusJournalUi.Button(to, true);
                sleeves[i].onClick.AddListener(() => { if (Active()) Put(row); });
                Solid(to, "Inside", 12, 37, 318, 52, WoodDark);
                Solid(to, "Lining", 16, 41, 310, 44, Tan);
                InkLabel(to, "Record", 17, 2, 310, 34, (i == 0 ? "上册" : "下册") + "   ·   登记 " + record + " 号", 21, Ink);
                InkLabel(to, "Empty", 18, 42, 306, 42, "空套", 18, PaperHi, TextAnchor.MiddleCenter);
                spines[i] = MakeBook(from, id);
            }
            Solid(sheet, "Rail", 24, 335, 726, 2, Gold);
            hint = InkLabel(sheet, "BooksHint", 24, 344, 726, 40, "", 21, Deep, TextAnchor.MiddleCenter);
            close = CampusJournalUi.Button(sheet, "ShelfBack", 24, 399, 148, 46, "放回原样",
                () => { if (Active()) modal.Close(); });
            InkLabel(sheet, "Operation", 184, 399, 392, 46, "方向键选物件 · 回车拿放 · Esc 离开", 17, WoodDark, TextAnchor.MiddleCenter);
            file = CampusJournalUi.Button(sheet, "ShelfBind", 588, 399, 162, 46, "合套归架", File, true);
            Paint();
        }

        static Text InkLabel(RectTransform p, string name, int x, int y, int w, int h, string words, int size,
            Color ink, TextAnchor alignment = TextAnchor.MiddleLeft)
        {
            var label = CampusJournalUi.Label(p, name, x, y, w, h, words, size, ink, alignment);
            label.fontStyle = FontStyle.Normal;
            label.raycastTarget = false;
            return label;
        }

        // The same spine actually moves from the tabletop into a slot; its stamped number
        // never changes with the cover. Neither matching nor error feedback relies on colour.
        static RectTransform MakeBook(RectTransform parent, int id)
        {
            var book = Place(parent, "Spine" + id, 24, 23, 294, 54);
            Solid(book, "Shadow", 3, 3, 294, 54, Deep);
            Solid(book, "Cover", 0, 0, 294, 54, Hex("#8A382C"));
            Solid(book, "Seam", 2, 2, 290, 3, Hex("#D37448"));
            Solid(book, "Spine", 0, 49, 292, 4, Hex("#632C29"));
            Solid(book, "Thread", 12, 5, 3, 44, Gold);
            Solid(book, "Ticket", 194, 8, 92, 37, PaperHi);
            InkLabel(book, "Volume", 28, 3, 156, 45, "练习册 · " + (id == Draft.Lower ? "下" : "上"), 21, PaperHi);
            InkLabel(book, "BookId", 194, 7, 92, 37, id + " 号", 22, Ink, TextAnchor.MiddleCenter);
            return book;
        }

        bool Active() => modal && modal.IsOpen && !handedOver && Time.frameCount != opened &&
            !GameplayInputGate.IsHeldByOthers(modal);

        void Pick(int book)
        {
            held = held == book ? 0 : book;
            Paint();
            if (held != 0) sleeves[draft.Top == 0 || draft.Full ? 0 : 1].Select();
        }

        void Put(int row)
        {
            if (held == 0)
            {
                int id = draft.At(row == 0);
                if (id == 0) { hint.text = "套子是空的，先选一本练习册。"; return; }
                Pick(id);
                return;
            }
            if (!draft.Place(held, row == 0)) return;
            held = 0;
            Paint();
            if (draft.Full) file.Select();
            else books[draft.Top == Draft.Lower || draft.Bottom == Draft.Lower ? 1 : 0].Select();
        }

        void File()
        {
            if (!Active() || held != 0) return;
            if (!draft.Seal(out var feedback))
            {
                hint.text = feedback;
                sleeves[0].Select();
                return;
            }
            handedOver = true;
            modal.Close();
            onFiled();
        }

        static void Link(Button b, Button up, Button down, Button across)
        {
            b.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = up,
                selectOnDown = down, selectOnLeft = across, selectOnRight = across };
        }

        void Paint()
        {
            for (int i = 0; i < 2; ++i)
            {
                int id = i == 0 ? Draft.Lower : Draft.Upper;
                int target = draft.Top == id ? 0 : draft.Bottom == id ? 1 : -1;
                bool inserted = target >= 0 && held != id;
                slots[i].text = inserted ? id + " 号在" + (target == 0 ? "上册" : "下册") + "套里 · 取回" : "";
                var book = spines[i];
                book.SetParent(inserted ? sleeves[target].transform : books[i].transform, false);
                book.anchoredPosition = new Vector2(24, (inserted ? -36 : -23) + (held == id ? 8 : 0));
                CampusJournalUi.SetButtonState(books[i], held == id);
            }
            file.interactable = draft.Full && held == 0;
            Button end = file.interactable ? file : close;
            Link(books[0], close, books[1], sleeves[0]);
            Link(books[1], books[0], close, sleeves[1]);
            Link(sleeves[0], end, sleeves[1], books[0]);
            Link(sleeves[1], sleeves[0], end, books[1]);
            Link(close, books[1], books[0], end);
            Link(file, sleeves[1], sleeves[0], close);
            hint.text = held != 0 ? "拿着 " + held + " 号。对照借阅记录，把书放进封套。"
                : draft.Full ? "两本都装好了。对不上可以取回，合套归架才算完成。"
                : "先选一本书，再把它放进编号对应的封套。";
        }
    }
}
