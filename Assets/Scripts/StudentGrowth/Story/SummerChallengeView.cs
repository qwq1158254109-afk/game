using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using D = StudentGrowth.DeskCollectionUi;
using R = StudentGrowth.SummerChallengeRules;
using P = StudentGrowth.PrototypeUiKit;
using Motif = StudentGrowth.CampusEncounterArt.Motif;

namespace StudentGrowth
{
    /// <summary>The current map remains behind one journal modal. No separate battle scene.</summary>
    [DisallowMultipleComponent]
    public sealed class SummerChallengeView : MonoBehaviour
    {
        private const int Width = 1160, Height = 648;
        private static readonly Color Blue = new Color32(63, 97, 133, 255);
        private SummerChallengeState data;
        private SummerChallengeTable board;
        private string scenario, replacement, testApproach;
        private int slot, generation;
        private bool packing, pickUp, experienceOpen;
        private int experienceIndex;
        private Action<string> callback;
        private RectTransform page;
        private CampusJournalModal modal;
        private Button preferred;

        internal static bool TryShow(SummerChallengeState data, string scenario, Button opener, Action<string> callback)
        {
            if (GameplayInputGate.IsHeldByOthers(null) || SceneTransitionManager.HasActiveTransition ||
                AudioSettingsController.DisplayTransitionBlocked) return false;
            var host = new GameObject("SummerChallenge", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = host.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 215;
            var scale = host.GetComponent<CanvasScaler>();
            scale.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scale.referenceResolution = new Vector2(1280, 720);
            scale.matchWidthOrHeight = .5f;
            var root = P.NewRect((RectTransform)host.transform, "SummerJournal");
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = root.offsetMax = Vector2.zero;
            var view = host.AddComponent<SummerChallengeView>();
            view.data = data;
            view.scenario = scenario;
            view.board = R.Table(data, scenario);
            view.packing = scenario == null;
            view.callback = callback;
            view.modal = CampusJournalModal.Build(root, "SummerSheet", new Vector2(Width, Height));
            view.modal.Sheet.GetComponent<Image>().color = D.Paper;
            view.modal.OnBackRequested = view.Back;
            // A previous story choice can have consumed this frame. The held-owner check
            // above still prevents taking input away from any other live interface.
            if (!view.modal.TryOpen(null, opener, true))
            {
                host.SetActive(false);
                Destroy(host);
                return false;
            }
            view.Render();
            Sfx.World.PageFlip();
            return true;
        }

        private void Finish(string result)
        {
            if (modal == null || !modal.IsOpen) return;
            var next = callback;
            callback = null;
            modal.OnBackRequested = null;
            modal.Close();
            Destroy(gameObject);
            next?.Invoke(result);
        }

        private void Stow()
        {
            Finish(board != null && board.round > 0 && !R.IsRain(scenario) ? "draft" : "cancel");
        }

        private void Back()
        {
            if (experienceOpen) experienceOpen = false;
            else if (pickUp) pickUp = false;
            else if (packing && replacement != null) replacement = null;
            else if (packing && scenario != null) packing = false;
            else if (!string.IsNullOrEmpty(board?.pending)) board.pending = "";
            else { Stow(); return; }
            Render();
        }

        private Button Key(RectTransform parent, string name, float x, float y, float w, float h, string label,
            Action action, bool amber = false, bool enabledNow = true, int size = 19)
        {
            int token = generation;
            Button button = CampusJournalUi.Button(parent, "Summer" + name, x, y, w, h, label, () =>
            {
                if (token != generation || !modal.IsOpen || !isActiveAndEnabled ||
                    GameplayInputGate.IsHeldByOthers(modal) || SceneTransitionManager.HasActiveTransition) return;
                action();
            });
            D.Tone(button, amber);
            var text = button.GetComponentInChildren<Text>();
            CampusJournalUi.ApplyLabel(text, size, D.Ink);
            text.fontStyle = FontStyle.Normal;
            button.interactable = enabledNow;
            if (preferred == null && enabledNow) preferred = button;
            return button;
        }

        private void Render()
        {
            generation++;
            preferred = null;
            if (page != null)
            {
                page.gameObject.SetActive(false);
                Destroy(page.gameObject);
            }
            page = P.Place(modal.Sheet, "Page", 0, 0, Width, Height);
            if(packing)
            {
                if (experienceOpen) DrawExperience(); else DrawDeck();
                if (preferred!=null && EventSystem.current!=null && !EventSystem.current.alreadySelecting)
                    EventSystem.current.SetSelectedGameObject(preferred.gameObject);
                return;
            }
            var top = D.Header(page, "Binding", Width);
            string heading = packing ? "背包  /  随身的六个办法" :
                scenario == "strips" ? "纸跑道  /  从哪儿接？" :
                R.IsRain(scenario) ? "长凳两头  /  雨来了" : "一张小地图  /  让我自己找一次";
            D.Label(top, "Title", 34, 7, 490, 56, heading, 25, D.Ivory);
            if (!packing && board.round > 0)
            {
                D.Label(top, "Round", 550, 7, 315, 56, board.resolved ? "已经收笔" :
                    "第 " + board.round + " / " + (R.IsRain(scenario) ? "1" : "2") + " 轮       笔点  " + board.focus + " / 3", 20, D.Honey);
                for (int i = 0; i < R.FocusPerRound; i++)
                    P.Solid(top, "Lead", 814 + 19 * i, 26, 12, 19, i < board.focus ? D.Honey : D.Muted);
            }
            DrawTable();
            Key(top, "Leave", 936, 12, 188, 46, packing && scenario != null ? "回到纸边" :
                packing ? "收好背包" : board.round == 0 || R.IsRain(scenario) ? "先放下" : "收起 · 留下进度",
                () => { if (packing && scenario != null) { packing = false; replacement = null; Render(); } else Stow(); });
            if (preferred != null && EventSystem.current != null && !EventSystem.current.alreadySelecting)
                EventSystem.current.SetSelectedGameObject(preferred.gameObject);
        }

        private static Motif Icon(string id)
        {
            switch (id)
            {
                case "feature": return Motif.Glass;
                case "order": return Motif.Note;
                case "blue": return Motif.Clock;
                case "clap": return Motif.Echo;
                case "reverse": return Motif.Compare;
                case "recheck": return Motif.Check;
                case "trial": return Motif.Painting;
                case "split": return Motif.NameTags;
                default: return Motif.Hold;
            }
        }

        private void Hand(List<string> cards, int y)
        {
            for (int i = 0; i < R.HandSize; i++)
            {
                int index = i;
                string id = cards != null && i < cards.Count ? cards[i] : "";
                var method = R.Find(id);
                bool chosen = packing ? slot == i : !string.IsNullOrEmpty(id) && id == board.pending;
                bool live = !packing && R.Drawing(board) && !R.NeedsGuide(board) && !pickUp;
                string why = "";
                if (live) R.Moves(board, id, out why);
                bool usable = packing || live && why == "";
                var button = Key(page, "Card_" + i, 26 + i * 186, y, 176, 138, "", () =>
                {
                    if (packing) { slot = index; replacement = null; }
                    else if (board.pending == id) board.pending = "";
                    else if (!R.Preview(board, id)) return;
                    Sfx.Ui.Click();
                    Render();
                }, chosen, usable);
                if (chosen && packing) preferred = button;
                var r = (RectTransform)button.transform;
                P.Solid(r, "Edge", 4, 4, 168, 4, chosen ? D.Rust : D.Rule);
                P.Solid(r, "Cost", 9, 12, 31, 31, D.Leather);
                D.Label(r, "CostValue", 9, 12, 31, 31, method == null ? "?" : method.Cost.ToString(), 20, D.Ivory, TextAnchor.MiddleCenter);
                CampusEncounterArt.Place(r, "Method", 61, 10, 54).Show(Icon(id), false, !packing && board.used.Contains(id));
                D.Label(r, "Name", 3, 64, 170, 34, method?.Name ?? "空位", 22, D.Ink, TextAnchor.MiddleCenter);
                string footer = packing ? "第 " + (index + 1) + " 格" : board.used.Contains(id) ? "本次用过" :
                    why != "" ? why : live ? chosen ? "已选 · 待确认" : "点开预览" : "随身携带";
                D.Label(r, "State", 3, 98, 170, 32, footer, 16, chosen ? D.Rust : D.Muted, TextAnchor.MiddleCenter);
            }
        }

        private const int AlbumPageSize = 6;
        private int albumPage;
        private int albumPageTurn;
        private string albumFeedback;

        private static Texture2D reversePortraitArt, featurePortraitArt;

        private static bool HasPortraitArt(string id) => id == "reverse" || id == "feature";

        private static Texture2D PortraitArt(string id)
        {
            // Only these two pilot cards have reframed paintings. Other atlas entries remain unchanged.
            if (id == "reverse")
            {
                if (!reversePortraitArt) reversePortraitArt = Resources.Load<Texture2D>("StudentGrowth/Art/Cards/summer_method_reverse");
                return reversePortraitArt;
            }
            if (id == "feature")
            {
                if (!featurePortraitArt) featurePortraitArt = Resources.Load<Texture2D>("StudentGrowth/Art/Cards/summer_method_feature");
                return featurePortraitArt;
            }
            return null;
        }

        private static void AlbumArtwork(RectTransform host, float x, float y, float width, float height, string key)
        {
            var painting = PortraitArt(key);
            if (painting)
            {
                // Contain, never cover. Trim the mount to the available frame, not the people or the lens.
                float scale = Mathf.Min(width / painting.width, height / painting.height);
                float w = painting.width * scale, h = painting.height * scale;
                P.Solid(host, "IllustrationMount", x, y, width, height, new Color32(142, 105, 75, 255)).raycastTarget = false;
                var full = P.Place(host, "Illustration", x + (width - w) * .5f, y + (height - h) * .5f, w, h)
                    .gameObject.AddComponent<RawImage>();
                full.texture = painting;
                full.uvRect = new Rect(0, 0, 1, 1);
                full.raycastTarget = false;
                return;
            }
            var sprite = CollectionSkin.SpriteOf(key);
            if (sprite == null) return;
            var source = sprite.rect;
            var texture = sprite.texture;
            float aspect = width / height;
            float cropWidth = Mathf.Min(source.width, source.height * aspect);
            float cropHeight = Mathf.Min(source.height, source.width / aspect);
            var art = P.Place(host, "Illustration", x, y, width, height).gameObject.AddComponent<RawImage>();
            art.texture = texture;
            art.raycastTarget = false;
            // Fill the pocket with the original proportions (the round clock must stay round).
            art.uvRect = new Rect((source.center.x - cropWidth / 2) / texture.width,
                (source.center.y - cropHeight / 2) / texture.height, cropWidth / texture.width, cropHeight / texture.height);
        }

        private static void AlbumFace(RectTransform host, float w, float h, SummerMethod method, bool drawFrame)
        {
            if (drawFrame) CollectionSkin.Art(host, "Frame", 0, 0, w, h, "cardFrame", 12);
            if (method == null)
            {
                D.Label(host, "Empty", 8, 5, w - 16, h - 10, "空位", 16, D.Ivory, TextAnchor.MiddleCenter);
                return;
            }
            float captionY = h - 37;
            AlbumArtwork(host, 7, 8, w - 14, captionY - 8, method.Id);
            P.Solid(host, "CostTag", 7, 8, 26, 28, D.Rust);
            D.Label(host, "CostValue", 7, 8, 26, 28, method.Cost.ToString(), 18, D.Ivory, TextAnchor.MiddleCenter);
            // The sliced button had only a few pixels of clean paper at 960×540.
            // Use one flat caption with a hard rule in the slot, sleeve and inspection card.
            P.Solid(host, "CaptionStrip", 7, captionY, w - 14, 31, D.Ivory).raycastTarget = false;
            P.Solid(host, "CaptionRule", 7, captionY, w - 14, 2, CollectionSkin.Navy).raycastTarget = false;
            D.Label(host, "Name", 8, captionY + 2, w - 16, 29, method.Name, 21,
                CollectionSkin.Ink, TextAnchor.MiddleCenter);
        }

        private void DrawExperience()
        {
            CollectionSkin.Art(page, "DeskGrain", 0, 0, Width, Height, "wood", 0, true);
            var bar = CollectionSkin.Art(page, "AlbumHeader", 0, 0, Width, 51, "denim", 0, true).rectTransform;
            D.Label(bar, "Title", 40, 0, 565, 49, "集卡册  /  我的经历", 27, D.Ivory);
            var back = Key(bar, "BackFromExperience", Width - 185, 5, 164, 39, "返回生活方法", () => { experienceOpen = false; Render(); });
            CollectionSkin.Key(back);
            var paper = D.Slip(page, "ExperienceSlip", 178, 108, 804, 412);
            bool route = GrowthFirstExperience.HasC07(data), split=GrowthOrdinary.HasC08(data);
            int count=(route?1:0)+(split?1:0);
            if(count<2) experienceIndex=0;
            D.Label(paper, "ExperienceCount", 40, 28, 700, 42, "我记下的经历  ·  "+count, 25, CollectionSkin.Navy);
            if (count==0)
            {
                D.Label(paper, "Empty", 40, 125, 715, 120, "这一页还是空的。逛过一个地方，不代表已经学会了什么。", 23, D.Muted);
                return;
            }
            bool showRoute=route && experienceIndex==0;
            AlbumArtwork(paper, 41, 97, 182, 235, showRoute ? GrowthFirstExperience.MethodId : "split");
            D.Label(paper, "CardName", 258, 105, 500, 56, showRoute ? "抓住特征" : "拆解问题", 30, CollectionSkin.Navy);
            D.Label(paper, "Source", 258, 177, 484, 148,
                showRoute ? GrowthFirstExperience.SourceText(data) : GrowthOrdinary.C08Source(data), 22, D.Ink);
            if (count==2) CollectionSkin.Key(Key(paper,"ExperienceOther",540,345,208,45,
                showRoute ? "下一页 · 拆解问题" : "上一页 · 抓住特征",()=>{ experienceIndex=1-experienceIndex;Render(); }));
        }

        private void DrawDeck()
        {
            string current = data.equipped != null && slot < data.equipped.Count ? data.equipped[slot] : null;
            string inspect = replacement ?? current;
            var selected = R.Knows(data, inspect) ? R.Find(inspect) : null;
            var catalog = new List<SummerMethod>(R.Methods.Count);
            int hidden = 0;
            foreach (var method in R.Methods)
            {
                if (!R.Knows(data, method.Id)) hidden++;
                else if (!method.Basic) catalog.Add(method);
            }

            // Learned keepsakes first, anonymous placeholders next, then the basic methods.
            // Neither a replacement nor a blank slot changes the position of a learned card.
            for (int i = 0; i < hidden; i++) catalog.Add(null);
            foreach (var method in R.Methods)
                if (method.Basic) catalog.Add(method);
            int pages = Mathf.Max(1, (catalog.Count + AlbumPageSize - 1) / AlbumPageSize);
            albumPage = Mathf.Clamp(albumPage, 0, pages - 1);

            CollectionSkin.Art(page, "DeskGrain", 0, 0, Width, Height, "wood", 0, true);
            var bar = CollectionSkin.Art(page, "AlbumHeader", 0, 0, Width, 51, "denim", 0, true).rectTransform;
            P.Solid(bar, "BrassRule", 0, 49, Width, 2, D.Honey);
            CollectionSkin.Art(bar, "JournalBadge", 13, 4, 47, 42, "badge");
            D.Label(bar, "Title", 72, 0, 350, 49, data.growthExperienceVersion == 1 ? "│ 集卡册 · 生活方法" : "│ 集卡册", 27, D.Ivory);
            D.Label(bar, "CollectionCount", Width - 358, 0, 208, 49,
                (data.growthExperienceVersion == 1 ? "可用方法 " : "收集 ") + (R.Methods.Count - hidden) + " / " + R.Methods.Count, 22, D.Ivory, TextAnchor.MiddleRight);
            if (scenario == null && data.growthExperienceVersion == 1)
            {
                var experience = Key(bar, "Experience", 310, 5, 170, 39, "我的经历", () => { experienceIndex=0; experienceOpen = true; Render(); });
                CollectionSkin.Key(experience);
            }
            var leave = Key(bar, "Leave", Width - 124, 5, 110, 39, scenario == null ? "返回" : "回到纸边", () =>
            {
                if (scenario == null) { Stow(); return; }
                packing = false;
                replacement = null;
                Render();
            });
            CollectionSkin.Key(leave);

            var rack = CollectionSkin.Art(page, "CarriedSix", 125, 66, 908, 231, "cloth", 9, true).rectTransform;
            CollectionSkin.Art(rack, "BrassTag", 40, -10, 179, 36, "hotkey", 9);
            D.Label(rack, "Label", 41, -10, 177, 36, "随身六张", 21, CollectionSkin.Navy, TextAnchor.MiddleCenter);
            for (int i = 0; i < R.HandSize; i++)
            {
                int target = i;
                string id = data.equipped != null && i < data.equipped.Count ? data.equipped[i] : null;
                var method = R.Knows(data, id) ? R.Find(id) : null;
                var button = Key(rack, "Card_" + i, 36 + i * 140, 44, 133, 171, "", () =>
                {
                    slot = target;
                    albumFeedback = null;
                    Sfx.Ui.Click();
                    Render();
                });
                bool active = slot == i;
                CollectionSkin.Key(button, active, active ? "cardHot" : "cardFrame");
                AlbumFace((RectTransform)button.transform, 133, 171, method, false);
                if (active) preferred = button;
            }

            var binder = CollectionSkin.Art(page, "Folio", 44, 311, 845, 327, "folio", 8, true).rectTransform;
            CollectionSkin.Art(binder, "LeftLeaf", 14, 13, 407, 298, "paperFrame", 8);
            CollectionSkin.Art(binder, "RightLeaf", 425, 13, 407, 298, "paperFrame", 8);
            P.Solid(binder, "HingeShade", 419, 23, 8, 239, D.Rule);
            P.Solid(binder, "HingeGlint", 421, 23, 3, 239, D.Toast);
            for (int i = 0; i < 3; i++) CollectionSkin.Art(binder, "Ring" + i, 399, 45 + i * 76, 48, 23, "ring");
            for (int i = 0; i < AlbumPageSize; i++)
            {
                int index = albumPage * AlbumPageSize + i;
                int x = 32 + i * 122 + (i >= 3 ? 45 : 0);
                var sleeve = CollectionSkin.Art(binder, "Sleeve" + i, x, 38, 115, 196, "sleeve", 6).rectTransform;
                if (index < catalog.Count)
                {
                    var method = catalog[index];
                    if (method == null)
                    {
                        var locked = Key(sleeve, "Unknown_" + i, 5, 5, 105, 184, "", () => { }, false, false);
                        var cover = (RectTransform)locked.transform;
                        CollectionSkin.Art(cover, "Covered", 0, 0, 105, 184, "unknown");
                        P.Solid(cover, "HiddenLabelBase", 7, 153, 91, 26, D.Paper);
                        D.Label(cover, "HiddenLabel", 7, 153, 91, 26, "未学会", 15, D.Ink, TextAnchor.MiddleCenter);
                    }
                    else
                    {
                        bool equipped = data.equipped?.Contains(method.Id) == true;
                        bool active = method.Id == inspect;
                        var button = Key(sleeve, (equipped ? "AlbumKnown_" : "Spare_") + method.Id, 5, 5, 105, 184, "", () =>
                        {
                            if (!R.Knows(data, method.Id)) return;
                            if (data.equipped?.Contains(method.Id) == true)
                            {
                                slot = data.equipped.IndexOf(method.Id);
                                replacement = null;
                            }
                            else replacement = method.Id;
                            albumFeedback = null;
                            Sfx.Ui.Click();
                            Render();
                        });
                        CollectionSkin.Key(button, active, active ? "cardHot" : "cardFrame");
                        AlbumFace((RectTransform)button.transform, 105, 184, method, false);
                        if (replacement == method.Id) preferred = button;
                    }
                }
                CollectionSkin.Art(sleeve, "Light", 2, 3, 22, 17, "sleeveGlint");
            }
            var prev = Key(binder, "AlbumPrev", 286, 263, 60, 38, "◀", () =>
            {
                albumPage--;
                albumPageTurn = -1;
                Sfx.World.PageFlip();
                Render();
            }, false, albumPage > 0);
            var next = Key(binder, "AlbumNext", 500, 263, 60, 38, "▶", () =>
            {
                albumPage++;
                albumPageTurn = 1;
                Sfx.World.PageFlip();
                Render();
            }, false, albumPage + 1 < pages);
            CollectionSkin.Key(prev);
            CollectionSkin.Key(next);
            if (albumPageTurn != 0)
            {
                Button pageFocus = albumPageTurn < 0 ? prev : next;
                Button fallbackFocus = albumPageTurn < 0 ? next : prev;
                if (pageFocus.interactable) preferred = pageFocus;
                else if (fallbackFocus.interactable) preferred = fallbackFocus;
                albumPageTurn = 0;
            }
            D.Label(binder, "PageCount", 349, 259, 148, 48, (albumPage + 1) + " / " + pages, 22, D.Ink, TextAnchor.MiddleCenter);

            var details = CollectionSkin.Art(page, "CardBack", 905, 311, 239, 327, "paperFrame", 8).rectTransform;
            bool canEquip = replacement != null && selected != null && data.equipped?.Contains(replacement) != true;
            if (canEquip)
            {
                string oldName = R.Knows(data, current) ? R.Find(current).Name : "空位";
                P.Solid(details, "ReplacementBand", 13, 4, 213, 30, D.Toast).raycastTarget = false;
                P.Solid(details, "ReplacementRule", 13, 4, 2, 30, D.Rust).raycastTarget = false;
                var comparison = D.Label(details, "ReplacementPreview", 16, 5, 207, 29, oldName + " → " + selected.Name,
                    21, CollectionSkin.Navy, TextAnchor.MiddleCenter);
                comparison.horizontalOverflow = HorizontalWrapMode.Overflow;
                comparison.verticalOverflow = VerticalWrapMode.Overflow;
            }

            bool largePainting = selected != null && HasPortraitArt(selected.Id);
            float inspectW = largePainting ? 173 : 119;
            float inspectH = largePainting ? (canEquip ? 183 : 207) : (canEquip ? 133 : 143);
            float inspectY = canEquip ? (largePainting ? 34 : 37) : (largePainting ? 2 : 13);
            var face = P.Place(details, "InspectCard", (239 - inspectW) * .5f, inspectY, inspectW, inspectH);
            AlbumFace(face, inspectW, inspectH, selected, true);
            float dividerY = inspectY + inspectH + (largePainting ? 1 : 6);
            P.Solid(details, "CardDivider", 16, dividerY, 207, 1, D.Toast);
            D.Label(details, "Title", 15, dividerY + (largePainting ? 1 : 5), 209, largePainting ? 24 : 33,
                selected?.Hint ?? "从册页挑一张已学会的卡。", largePainting ? 16 : 17, D.Ink);
            var memory = selected == null ? null : data.learned?.Find(m => m?.id == inspect);
            string source = selected == null ? "" : selected.Basic ? (data.growthExperienceVersion == 1 ? "生活挑战的基础方法，不代表已获得经历卡" : "已掌握的基本方法") :
                string.IsNullOrWhiteSpace(memory?.source) ? "来自一次亲身经历" : memory.source;
            string where = memory == null ? "" : (memory.usedOnMap ? " 小地图" : "") + (memory.usedOnStrips ? " 纸跑道" : "") +
                (memory.usedInRain ? " 雨棚" : "") + (memory.usedOnPhoto ? " 旧照片" : "");
            string history = memory != null && memory.Proficiency > 0 ? "\n熟练 " + memory.Proficiency + where : "";
            float sourceY = canEquip ? (largePainting ? 242 : 216) : (largePainting ? 234 : 203);
            float sourceHeight = canEquip ? 270 - sourceY : (largePainting ? 36 : 62);
            var sourceText = D.Label(details, "Source", 15, sourceY, 209, sourceHeight, source + history, 13, D.Muted);
            if (largePainting || canEquip)
            {
                sourceText.resizeTextForBestFit = true;
                sourceText.resizeTextMinSize = 12;
                sourceText.resizeTextMaxSize = 13;
            }
            bool hasSpare = catalog.Exists(m => m != null && data.equipped?.Contains(m.Id) != true);
            var apply = Key(details, "Equip", 19, 272, 201, 43,
                canEquip ? "替换第 " + (slot + 1) + " 格" : albumFeedback ?? (hasSpare ? "选择一张替换卡" : "还没有备用卡"), () =>
                {
                    if (replacement != null && R.Equip(data, slot, replacement))
                    {
                        replacement = null;
                        albumFeedback = "已换入第 " + (slot + 1) + " 格";
                        Sfx.World.PageFlip();
                    }
                    Render();
                }, true, canEquip);
            CollectionSkin.Key(apply, canEquip || albumFeedback != null);
        }

        private string Conditions()
        {
            if (scenario == "strips") return "两截纸在中间搭着。只挪纸和描线，不用报数字。";
            if (scenario == "rain_team") return "伸手够到一头。一起装过袋的伙伴在旁边，她愿意帮忙。";
            if (scenario == "rain") return "伸手够到一头。这一回，旁边没人能来接手。";
            return (scenario == "map_shop" ? "他从小卖部来，跟我同向，能看见塔和店招。" :
                scenario == "map_gallery" ? "他从长廊来，跟我反向，廊顶挡塔，墙挡店招。" :
                "他从露天小路来，跟我反向，能看见水塔，看不见店招。") +
                (R.SharedBrick(scenario) ? "都认得蓝砖。" : "他不认识蓝砖。") +
                (R.Audible(scenario) ? "墙边够静，愿意拍手。" : "正在卸货，听不见拍手。");
        }

        private void DrawTable()
        {
            bool fresh = board.round == 0;
            var paper = D.Slip(page, "Drawing", 26, 92, 627, 243);
            if (R.IsMap(scenario)) DrawMap(paper);
            else if (scenario == "strips") DrawStrips(paper);
            else DrawRain(paper);
            var report = D.Slip(page, "Conditions", 671, 92, 456, 243);
            D.Label(report, "Here", 20, 14, 416, 91, Conditions(), 18, D.Muted);
            P.Solid(report, "Rule", 20, 111, 416, 2, D.Rule);
            string warning = R.Preparation(data, scenario);
            string feedback = warning != "" ? warning :
                fresh ? R.IsMap(scenario) ? "「我想拿着图，自己找一次。」\n先试试看，也可以约在店门口碰头。" :
                scenario == "strips" ? "「手指从头走到尾，搭起来那一截，怎么只走一回？」" :
                "漫画和纸包都要淋湿了。不出牌也能先护住一样。" : board.feedback;
            if (testApproach != null)
            {
                bool covered = testApproach == "map_gallery";
                feedback = (covered ? "手掌挡住塔尖，像进了长廊。" : "换到小卖部那一头，反过来走。") +
                    (R.CanRead(board, testApproach) ? "照着这一笔，还是能拐对。" : "指尖停住了。这一笔只管另一条路。");
            }
            if (pickUp) feedback = "「那不照图走了，改在小卖部等你来接我？」要两个人都答应，才换掉上一个约定。";
            D.Label(report, "Feedback", 20, 121, 416, 106, feedback, 20, D.Ink);
            Hand(fresh ? data.equipped : board.hand, 409);
            if (pickUp)
            {
                preferred = Key(page, "ConfirmPickup", 763, 568, 365, 55, "说好了，去店门口接他", () =>
                {
                    if (R.Pickup(board, scenario)) Finish("pickup");
                }, true);
                Key(page, "Cancel", 564, 568, 180, 55, "还按原来", Back);
                return;
            }
            if (fresh || warning != "")
            {
                D.Label(page, "Prepare", 30, 345, 1094, 55, R.IsRain(scenario) ?
                    "只来得及动手一次。可以直接护一样，不用凑牌。" : "每轮 3 个笔点，最多两轮。每张牌只能用一次。预览不花点，余点不带到下一轮。", 19, D.Ink);
                if (fresh && !R.IsRain(scenario)) Key(page, "Pack", 588, 568, 201, 55, "整理六格", () => { packing = true; Render(); });
                if (warning == "")
                    preferred = Key(page, "Begin", 807, 568, 320, 55, R.IsRain(scenario) ? "伸手帮忙" : "把纸摊开", () =>
                    {
                        if (R.Begin(data, scenario)) { Sfx.World.PageFlip(); Render(); }
                    }, true);
                if (R.IsMap(scenario)) PickupButton();
                if (R.IsRain(scenario) && warning != "") RainButtons();
                return;
            }
            if (board.resolved)
            {
                if (R.IsMap(scenario))
                {
                    D.Label(page, "Ink", 26, 344, 1084, 54, "岔口只留这一笔。换一头读读看？这不会改变你们说好的路线。", 20, D.Ink);
                    Key(page, "CoverTower", 26, 568, 220, 55, "手掌挡住塔尖", () => TestRead("map_gallery"));
                    Key(page, "ReadFromShop", 262, 568, 246, 55, "从店门那头走", () => TestRead("map_shop"));
                    preferred = Key(page, "HandOver", 798, 568, 328, 55, "把图亲手递给他", () =>
                    {
                        if (R.HandOver(board)) { Sfx.World.PageFlip(); Finish("map_" + board.meeting); }
                    }, true);
                }
                else
                    preferred = Key(page, "Keep", 798, 568, 328, 55, "收好纸跑道", () =>
                    {
                        board.closed = true; Finish("strips_done");
                    }, true);
                return;
            }
            if (R.NeedsGuide(board))
            {
                preferred = Key(page, "InkArrow", 625, 568, 243, 55, "描上箭头", () => { R.Seal(board, "arrow"); Render(); });
                Key(page, "InkMark", 885, 568, 243, 55, board.landmark == "tower" ? "描上水塔" : "描上店招",
                    () => { R.Seal(board, board.landmark); Render(); });
                return;
            }
            if (!string.IsNullOrEmpty(board.pending)) { DrawPreview(); return; }
            if (R.IsRain(scenario)) { RainButtons(); return; }
            if (R.CanCross(board))
            {
                D.Label(page, "Strike", 26, 344, 463, 53, "错的笔迹，可以免费划掉其中一处。", 20, D.Rust);
                if (board.wrongArrow) Key(page, "CrossArrow", 508, 347, 225, 46, "划掉反箭头", () => { R.Cross(board, "arrow"); Render(); });
                if (board.wrongLandmark) Key(page, "CrossMark", 755, 347, 229, 46, "划掉地标", () => { R.Cross(board, "landmark"); Render(); });
            }
            else D.Label(page, "Tip", 26, 344, 1090, 52, board.exhausted ? "先把这一段收好。留一张草稿，不当成已经讲清。" :
                "先选一张看动作，确认后才落笔。也可以把纸推过去，让手指试走一遍。", 19, D.Muted);
            if (R.IsMap(scenario)) PickupButton();
            if (!board.exhausted && board.focus < R.FocusPerRound)
                Key(page, "Next", 797, 568, 330, 55, board.round == 1 ? "试走，开始下一轮" : "最后试走，留作草稿", () =>
                {
                    if (R.Next(board)) { Sfx.Ui.Click(); Render(); }
                }, true);
        }

        private void TestRead(string from)
        {
            testApproach = testApproach == from ? null : from;
            Sfx.Ui.Click();
            Render();
        }

        private void PickupButton()
        {
            Key(page, "Pickup", 26, 568, 236, 55, "不出牌，去接他", () => { pickUp = true; Render(); });
        }

        private void RainButtons()
        {
            Key(page, "SaveComic", 26, 568, 230, 55, "先挪漫画", () => SaveOne("comic"));
            Key(page, "SavePackage", 274, 568, 230, 55, "先护纸包", () => SaveOne("package"));
        }

        private void SaveOne(string what)
        {
            if (R.SaveByHand(board, what, scenario)) { board.closed = true; Finish("rain_" + what); }
        }

        private void DrawPreview()
        {
            var options = R.Moves(board, board.pending, out string why);
            var card = R.Find(board.pending);
            string text = card?.Hint ?? why;
            if (board.pending == "clap" && board.meeting == "blue") text = "「那我就不在砖那儿等了？」点头才划去旧圈。";
            if (board.pending == "blue" && board.meeting == "clap") text = "「那就不拍手了？」点头才撤下暗号。";
            if (board.pending == "reverse") text = "转向另一头，紧接「理清顺序」。两张一起用。";
            if (board.pending == "team") text = "她已经点头了。雨还没淋透，正好一人一头。";
            if (options.Count == 0) text = why;
            D.Label(page, "Preview", 26, 345, 1100, 52, text + "     /     只看不扣点", 20, D.Rust);
            bool revise = (board.pending == "clap" && board.meeting == "blue") ||
                (board.pending == "blue" && board.meeting == "clap");
            Key(page, "Cancel", 26, 568, 202, 55, "放下这张牌", Back);
            if (revise)
                Key(page, "Decline", 247, 568, 327, 55, "他摇头，还是照旧", () =>
                {
                    R.Decline(board);
                    Sfx.Ui.Click();
                    Render();
                });
            for (int i = 0; i < options.Count; i++)
            {
                var move = options[i];
                var key = Key(page, "Apply_" + move.Target, 1128 - 264 * (options.Count - i), 568, 249, 55,
                    move.Caption + "  ·  " + move.Cost + "点", () =>
                    {
                        if (!R.Apply(data, board, move.Target)) return;
                        Sfx.Play("Campus/paper_1", .72f, 1.24f);
                        if (R.IsRain(scenario)) { board.closed = true; Finish("rain_both"); }
                        else Render();
                    }, true, true, 18);
                if (i == 0) preferred = key;
            }
        }

        // The atlas contains only cropped, native-size landmark sketches. UV units are
        // pixels from its top left. All ink, the fingertip and the pact rim are live UI.
        private static void Stamp(RectTransform p, Texture2D atlas, string id, int x, int y,
            int u, int v, int width, int height)
        {
            var rect = P.Place(p, id, x, y, width, height);
            var image = rect.gameObject.AddComponent<RawImage>();
            image.raycastTarget = false;
            image.texture = atlas;
            image.uvRect = new Rect((float)u / atlas.width, 1f - (float)(v + height) / atlas.height,
                (float)width / atlas.width, (float)height / atlas.height);
        }

        private static void DrawFork(RectTransform p, Texture2D atlas)
        {
            Color road = new Color32(255, 228, 183, 255);
            Color pencil = new Color32(183, 117, 77, 255);
            P.Solid(p, "Street", 38, 112, 232, 18, road);
            P.Solid(p, "Alley", 143, 59, 20, 55, road);
            P.Solid(p, "Kerb", 38, 111, 106, 2, pencil);
            P.Solid(p, "Kerb", 163, 111, 107, 2, pencil);
            P.Solid(p, "Kerb", 38, 129, 106, 2, pencil);
            P.Solid(p, "Kerb", 163, 129, 107, 2, pencil);
            P.Solid(p, "Kerb", 143, 59, 2, 53, pencil);
            P.Solid(p, "Kerb", 162, 59, 2, 53, pencil);
            P.Solid(p, "Kerb", 144, 58, 18, 2, D.Rule);
            if (atlas != null)
            {
                // Keep the tree rooted even while the tower is being drawn beside it.
                Stamp(p, atlas, "Shop", 38, 52, 0, 0, 92, 59);
                Stamp(p, atlas, "Tree", 165, 50, 96, 0, 102, 61);
            }
            else
            {
                P.Solid(p, "Shop", 56, 73, 53, 37, D.Rule);
                for (int i = 0; i < 6; i++) P.Solid(p, "Sign", 52 + 10 * i, 69, 10, 13, i % 2 == 0 ? D.Rust : D.Honey);
                P.Solid(p, "Door", 66, 87, 14, 23, D.Leather);
            }
        }

        private static void DrawMark(RectTransform p, string mark, bool covered)
        {
            if (mark == "tower" && covered)
            {
                P.Solid(p, "Canopy", 241, 62, 55, 47, D.Muted);
                P.Solid(p, "Eaves", 238, 58, 61, 6, D.Leather);
                D.Label(p, "Shade", 241, 65, 55, 39, "廊顶", 17, D.Ivory, TextAnchor.MiddleCenter);
            }
            else if (mark == "tower")
            {
                P.Solid(p, "TankShade", 251, 64, 34, 25, D.Muted);
                P.Solid(p, "Tank", 248, 65, 40, 21, Blue);
                P.Solid(p, "Water", 250, 66, 29, 18, new Color32(90, 137, 163, 255));
                P.Solid(p, "EndCap", 248, 62, 40, 3, D.Muted);
                P.Solid(p, "Rim", 246, 63, 44, 4, D.Leather);
                P.Solid(p, "Crown", 251, 60, 34, 3, D.Rule);
                P.Solid(p, "Crown", 257, 58, 22, 2, D.Toast);
                P.Solid(p, "Glint", 253, 69, 4, 12, D.Ivory);
                P.Solid(p, "Band", 247, 85, 42, 4, D.Leather);
                for (int i = 0; i < 2; i++) P.Solid(p, "Leg", 252 + i * 28, 89, 4, 22, D.Muted);
                for (int i = 0; i < 7; ++i)
                {
                    P.Solid(p, "Brace", 256 + i * 3, 89 + i * 2, 5, 3, D.Rule);
                    P.Solid(p, "Brace", 256 + i * 3, 102 - i * 2, 5, 3, D.Rule);
                }
                P.Solid(p, "Rail", 254, 98, 27, 2, D.Muted);
            }
            else if (mark == "shop")
            {
                P.Solid(p, "ShopSign", 63, 54, 41, 13, covered ? D.Muted : Blue);
                if (covered) return;
                P.Solid(p, "Letter", 68, 59, 13, 3, D.Ivory);
                P.Solid(p, "Letter", 85, 59, 13, 3, D.Ivory);
            }
        }

        private static void DrawArrow(RectTransform p, bool left, bool preview)
        {
            int x = left ? 47 : 153;
            if (preview)
            {
                for (int i = 0; i < 6; ++i) P.Solid(p, "PreviewArrow", x + 18 * i, 122, 13, 3, D.Rust);
                for (int i = 0; i < 3; ++i) P.Solid(p, "PreviewArrow", 155, 76 + 17 * i, 3, 11, D.Rust);
                for (int i = 0; i < 4; i++) P.Solid(p, "PreviewTip", 155 - 2 * i, 63 + 2 * i, 3 + 4 * i, 2, D.Rust);
                return;
            }
            P.Solid(p, "Origin", left ? 43 : 255, 117, 7, 7, Blue);
            P.Solid(p, "ArrowTail", x, 119, 108, 4, Blue);
            P.Solid(p, "Arrow", 151, 68, 4, 54, Blue);
            for (int i = 0; i < 5; i++) P.Solid(p, "ArrowHead", 151 - 2 * i, 61 + 2 * i, 4 + 4 * i, 2, Blue);
        }

        private static void DrawMeeting(RectTransform p, Texture2D atlas, SummerChallengeTable b)
        {
            // This gap is the entrance, not a missing brick. The opening in the left wall
            // is a separate socket for the blue tile so it never carries a baked-in ring.
            if (atlas != null) Stamp(p, atlas, "Wall", 324, 80, 0, 64, 282, 57);
            else
            {
                P.Solid(p, "Wall", 337, 92, 152, 36, D.Rule);
                P.Solid(p, "Wall", 538, 92, 54, 36, D.Rule);
            }
            P.Solid(p, "Socket", 389, 96, 44, 26, new Color32(181, 114, 65, 255));
            P.Solid(p, "BlueBrick", 391, 100, 40, 18, D.Leather);
            if (atlas != null) Stamp(p, atlas, "Glaze", 392, 101, 208, 0, 38, 16);
            else P.Solid(p, "Glaze", 392, 101, 38, 16, Blue);
            if (b.meeting == "blue" || b.pending == "blue" || b.crossedBlue)
            {
                bool preview = b.pending == "blue";
                var ring = P.Place(p, "Circle", 389, 96, 44, 26);
                P.AddOutline(ring, preview ? D.Honey : D.Rust, 3);
                if (b.crossedBlue) P.Solid(p, "StrikeThrough", 381, 107, 61, 4, D.Ink);
                else if (!preview)
                {
                    // Off the mottled masonry: the check remains legible without relying on hue.
                    P.Solid(p, "Check", 400, 72, 6, 5, Blue);
                    P.Solid(p, "Check", 404, 76, 6, 5, Blue);
                    for (int i = 0; i < 4; ++i) P.Solid(p, "Check", 408 + i * 3, 73 - i * 3, 5, 5, Blue);
                }
            }
            if (b.meeting == "clap" || b.pending == "clap")
            {
                CampusEncounterArt.Place(p, "Echo", 491, 49, 40).Show(Motif.Echo, false, b.pending == "clap");
                D.Label(p, "EchoNote", 535, 132, 76, 27, b.pending == "clap" ? "试着拍手" : "约好回应", 16, Blue, TextAnchor.MiddleCenter);
            }
        }

        private void DrawMap(RectTransform p)
        {
            D.Label(p, "Question1", 18, 13, 275, 34, "01    在哪儿拐？", 20, D.Ink);
            D.Label(p, "Question2", 342, 13, 260, 34, "02    在哪儿见？", 20, D.Ink);
            P.Solid(p, "Split", 307, 14, 2, 210, D.Toast);
            bool shop = R.ShopVisible(testApproach ?? scenario);
            string guide = board.guide;
            bool inked = !string.IsNullOrEmpty(guide);
            string mark = inked ? guide : board.landmark;
            bool arrow = inked ? guide == "arrow" : !string.IsNullOrEmpty(board.arrow);
            bool fromShop = board.arrow == "self" || R.ShopVisible(scenario);
            var atlas = Resources.Load<Texture2D>("StudentGrowth/Art/summer_fork_stamps");
            bool choosingMark = board.pending == "feature" || board.pending == "recheck" || board.pending == "trial";
            var options = choosingMark ? R.Moves(board, board.pending, out _) : null;
            bool previewTower = options != null && options.Exists(move => move.Target == "tower");
            DrawFork(p, atlas);
            DrawMark(p, mark, testApproach == "map_gallery");
            // A dotted approach is a cue only, never an applied card. Once a line
            // is struck leave a short cancelled pencilling by its original end.
            if ((!arrow || shop != fromShop) && board.pending != "order" && board.pending != "reverse")
                for (int i = 0; i < 4; i++) P.Solid(p, "Chalk", shop ? 45 + 24 * i : 178 + 22 * i, 117, 11, 2, D.Muted);
            if (board.crossedArrow && !inked)
            {
                P.Solid(p, "FormerTail", 48, 120, 69, 2, D.Rule);
                P.Solid(p, "CrossedTail", 76, 116, 4, 10, D.Rust);
                P.Solid(p, "CrossedTail", 82, 116, 4, 10, D.Rust);
            }
            if (arrow) DrawArrow(p, fromShop, false);
            if (board.pending == "order" || board.pending == "reverse")
                DrawArrow(p, board.pending == "order" || shop, true);
            if (options != null)
            {
                if (options.Exists(move => move.Target == "arrow")) DrawArrow(p, shop, true);
                if (options.Exists(move => move.Target == "shop"))
                    P.AddOutline(P.Place(p, "PreviewMark", 48, 53, 74, 57), D.Honey, 3);
                if (previewTower)
                {
                    if (mark != "tower") DrawMark(p, "tower", false);
                    P.AddOutline(P.Place(p, "PreviewMark", 240, 53, 56, 57), D.Honey, 3);
                }
            }
            D.Label(p, "Near", 26, 132, 120, 27, shop ? "他的来路" : "我从这边来", 15, D.Muted);
            D.Label(p, "Far", 167, 132, 119, 27, shop ? "另一头" : "他的来路", 15, Blue, TextAnchor.MiddleRight);
            string label = mark == "tower" ? "水塔" : mark == "shop" ? "店招" : "";
            if (arrow) label += (label != "" ? "  /  " : "") + (board.arrow == "self" ? "我的箭头" : "他的箭头");
            D.Label(p, "Ink", 20, 164, 275, 35, (inked ? "定稿  " : "草稿  ") + (label == "" ? "空着" : label), 19, D.Ink);
            D.Label(p, "Struck", 20, 199, 275, 32, board.crossedArrow ? "已划去：反箭头" :
                board.crossedLandmark ? "已划去：地标" : "", 16, D.Rust);
            DrawMeeting(p, atlas, board);
            bool reached = testApproach != null ? R.CanRead(board, testApproach) : inked ||
                !board.wrongArrow && !board.wrongLandmark && board.round == 2 &&
                (arrow && (board.arrow == "other" || shop) || mark == "tower" && R.TowerVisible(scenario) || mark == "shop" && shop);
            int handX = reached ? board.meeting == "blue" ? 411 : 510 : 152;
            int handY = reached ? 124 : 128;
            P.Solid(p, "Finger", handX - 4, handY, 8, 19, D.Rust);
            P.Solid(p, "Nail", handX - 2, handY + 2, 4, 4, D.Toast);
            P.Solid(p, "Hand", handX - 4, handY + 11, 20, 13, D.Rust);
            P.Solid(p, "Thumb", handX - 9, handY + 13, 6, 7, D.Rust);
            P.Solid(p, "Thumb", handX - 7, handY + 18, 6, 4, D.Rust);
            for (int i = 0; i < 2; ++i)
                P.Solid(p, "Knuckles", handX + 4 + i * 6, handY + 11, 2, 6, D.Rule);
            P.Solid(p, "Cuff", handX - 3, handY + 24, 17, 4, D.Leather);
            string spot = board.meeting == "blue" ? "在蓝砖等" : board.meeting == "clap" ? "墙边拍两下" : "还没说定";
            D.Label(p, "Spot", 341, 164, 262, 35, "碰头  " + spot, 19, D.Ink);
            D.Label(p, "OldCircle", 341, 199, 262, 32, board.crossedBlue ? "原来的圈已划掉" :
                board.meeting == "blue" && board.used.Contains("clap") ? "拍手的约法已撤下" : "", 16, D.Rust);
        }

        private void DrawStrips(RectTransform p)
        {
            D.Label(p, "Question", 20, 15, 552, 37, "沿着两段纸，轻轻走一遍", 21, D.Ink);
            bool apart = board.separated && !board.matched && !board.resolved;
            int y = apart ? 142 : 110;
            P.Solid(p, "PaperA", 50, 71, 298, 39, D.Toast);
            P.Solid(p, "PaperB", 260, y, 315, 39, D.Honey);
            if (board.separated)
            {
                P.Solid(p, "Notch1", 343, 70, 5, 41, D.Rust);
                P.Solid(p, "Notch2", 343, y, 5, 40, D.Rust);
            }
            if (board.redrawn || board.resolved)
            {
                int origin = board.resolved ? 348 : board.trace == "gap" ? 385 : 260;
                P.Solid(p, "StrokeA", 50, 89, 298, 5, Blue);
                P.Solid(p, "StrokeB", origin, y + 16, 575 - origin, 5, Blue);
                if (board.resolved) P.Solid(p, "Join", 343, 89, 5, y + 21 - 89, Blue);
                else P.AddOutline(P.Place(p, "Mark", Math.Min(348, origin), 65, Math.Abs(348 - origin), y - 19), D.Rust, 3);
            }
            D.Label(p, "Note", 40, 185, 560, 42, board.resolved ? "沿着蓝线，中间只走一次。" :
                board.trace == "gap" ? "起笔往前挪多了，中间空了一段。" : "浅色那一截，和下面这条搭在一起。", 18, D.Muted);
        }

        private void DrawRain(RectTransform p)
        {
            D.Label(p, "Question", 20, 15, 552, 37, "雨水顺着长凳，往两头淌", 21, D.Ink);
            P.Solid(p, "Bench", 43, 132, 535, 24, D.Rule);
            P.Solid(p, "Water", 197, 126, 224, 8, Blue);
            CampusEncounterArt.Place(p, "Comic", 89, 58, 76).Show(Motif.Note);
            CampusEncounterArt.Place(p, "Parcel", 460, 58, 76).Show(Motif.Bag);
            D.Label(p, "ComicName", 89, 164, 160, 34, "漫画", 20, D.Ink);
            D.Label(p, "ParcelName", 458, 164, 140, 34, "纸包", 20, D.Ink);
            if (board.pending == "team")
                D.Label(p, "Help", 203, 75, 228, 35, "她接住另一头", 20, Blue, TextAnchor.MiddleCenter);
        }
    }
}
