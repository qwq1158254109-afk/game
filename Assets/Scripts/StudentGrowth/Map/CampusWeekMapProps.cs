using UnityEngine;
using UnityEngine.UI;

namespace StudentGrowth
{
    /// <summary>Small, replaceable 32-PPU overlays on real furniture. No new scene,
    /// collider, input, save flags or per-frame polling. Rebuild from the same state as the HUD.</summary>
    [DisallowMultipleComponent]
    public sealed class CampusWeekMapProps : MonoBehaviour
    {
        public const string Art = "StudentGrowth/Art/CampusWeekProps/";
        const string Paper = "StudentGrowth/Art/foldout_street_leaflet";
        MapInteractionTarget shelfTarget, seatTarget, boardTarget;
        string boardPrompt;
        GameObject seat;
        CampusWeekWindowDesk windowDesk;
        CampusExerciseDelivery delivery;
        Marker spines, sketch, ribbon, exam, shelfPaper, deskPaper, shelfInk, deskInk;

        static bool Visible(GameSessionState s) => CampusWeekV2.IsActive(s) && s.HasStoryFlag(CampusWeekV2.Prologue);
        public static string Sleeve(GameSessionState s)
        {
            if (!Visible(s)) return null;
            // The historical one-book receipt showed a sleeve and its spine. A player
            // who actually filed both volumes should see two aligned, distinct labels.
            if (CampusWeekMethods.KnowsCompare(s)) return Art + "shelf_matched";
            if (s.HasStoryFlag(CampusWeekBookShelf.Paired)) return Art + "shelf_paired";
            if (s.HasStoryFlag(CampusWeekBookShelf.Explained)) return Art + "shelf_note";
            // If the player walked away, the books were taken back on Wednesday. No credit or reward.
            return CampusWeekV2.Day(s) <= 2 ? Art + "shelf_mismatch" : null;
        }

        public static string Notebook(GameSessionState s) => !Visible(s) || CampusWeekV2.IsComplete(s) ? null
            : CampusWeekSocial.DueNow(s) || CampusWeekSocial.CanInviteAtDesk(s) || CampusWeekSocial.CanGreet(s)
                ? Art + "desk_open" : Art + "desk_closed";

        public static string FoldoutInk(GameSessionState s)
        {
            if (!Visible(s)) return null;
            if (s.HasStoryFlag(CampusWeekLibraryFoldout.Measured)) return Art + "route_arrow";
            if (s.HasStoryFlag(CampusWeekLibraryFoldout.Sketched)) return Art + "route_wave";
            return null;
        }

        public static bool ShowSlip(GameSessionState s) => Visible(s) && CampusWeekV2.Day(s) == 5
            && CampusWeekV2.IsFreeBlock(s) && CampusWeekV2.Moment(s) == TimePeriod.Afternoon
            && s.HasStoryFlag(CampusWeekV2.QuizSettled) && !s.HasStoryFlag(CampusWeekDeck.AftermathDone);

        // The same positional vocabulary as the desk and the action confirmation.
        public static string AppointmentNotice(GameSessionState s) => CampusWeekSocial.DueNow(s)
            ? "这会用掉" + CampusWeekV2.Weekday(s) + "放学。阿禾在左前排等你。" : "";

        static CampusWeekMapProps Ensure(GameObject map) =>
            map.GetComponent<CampusWeekMapProps>() ?? map.AddComponent<CampusWeekMapProps>();

        GameObject FindInRoom(string objectName)
        {
            var prop = GameObject.Find(objectName);
            return prop != null && prop.scene == gameObject.scene ? prop : null;
        }

        internal static void InstallSchool(GameObject map, GameSessionState s)
        {
            var view = Ensure(map);
            if (s.HasStoryFlag(CampusWeekIdentity.SchoolStart) && map.TryGetComponent(out FullscreenMapSceneController room))
                CampusWindowWipe.Install(room, view.FindInRoom("SchoolShell"));
            if (view.spines == null)
            {
                var shelf = view.FindInRoom("OpenShelf");
                view.shelfTarget = shelf?.GetComponent<MapInteractionTarget>();
                view.spines = Marker.Attach(shelf, "书脊签", 22, 57);
            }
            if (view.sketch == null)
            {
                view.seat = view.FindInRoom("StudentDesk_R01_C01");
                view.sketch = Marker.Attach(view.seat, "阿禾画本", 2, 48);
                view.ribbon = Marker.Attach(view.seat, "阿禾的书签", 7, 40, 3);
                if (view.sketch != null && map.TryGetComponent(out FullscreenMapSceneController host))
                {
                    view.windowDesk = view.sketch.Owner.AddComponent<CampusWeekWindowDesk>();
                    view.windowDesk.Bind(host);
                }
            }
            if (view.exam == null)
            {
                var board = view.FindInRoom("Blackboard");
                view.exam = Marker.Attach(board, "考后卷角", -56, -24);
                view.boardTarget = view.FindInRoom("BlackboardInteraction")?.GetComponent<MapInteractionTarget>();
                if (view.boardTarget != null) view.boardPrompt = view.boardTarget.promptText;
            }
            view.Refresh(s);
        }

        internal static void InstallLibrary(GameObject map, GameSessionState s)
        {
            var view = Ensure(map);
            // Keep the original paper on BOTH real props, with the same ink overlay.
            if (view.shelfPaper == null)
            {
                var shelf = view.FindInRoom("MobileBookshelf");
                view.shelfPaper = Marker.Attach(shelf, "小街折页", -10, 6);
                view.shelfInk = Marker.Attach(shelf, "折页笔迹", -10, 6, 3);
            }
            if (view.deskPaper == null)
            {
                var table = view.FindInRoom("ReadingTable_BottomLeft");
                view.deskPaper = Marker.Attach(table, "小街折页", 24, 8);
                view.deskInk = Marker.Attach(table, "折页笔迹", 24, 8, 3);
            }
            view.Refresh(s);
        }

        internal void Refresh(GameSessionState s)
        {
            if (shelfPaper != null || deskPaper != null)
            {
                string paper = Visible(s) ? Paper : null;
                string ink = FoldoutInk(s);
                shelfPaper?.Show(paper);
                deskPaper?.Show(paper);
                shelfInk?.Show(ink);
                deskInk?.Show(ink);
                return;
            }
            if (seat != null) CampusEncounterDesk.Refresh(gameObject, s);
            string notebook = Notebook(s);
            spines?.Show(Sleeve(s));
            sketch?.Show(CampusWeekSocial.CanHelpAtDesk(s) ? null : notebook);
            ribbon?.Show(notebook != null && s.HasStoryFlag(CampusWeekEconomy.GiftAccepted) ? Art + "desk_bookmark" : null);
            bool review = ShowSlip(s);
            exam?.Show(review ? Art + "board_slip" : null);
            if (boardTarget != null) boardTarget.promptText = review ? (CampusEncounterRoute.Showcased(s)?"按 E：看看同学留的便签":"按 E：看看刚才那道题") : boardPrompt;
            // The raised seat target is installed just after the shelf during map setup.
            if (seatTarget == null && seat != null)
            {
                seatTarget = seat.GetComponentInChildren<MapInteractionTarget>();
                if (seatTarget) delivery = seatTarget.GetComponent<CampusExerciseDelivery>();
            }
            if (windowDesk) windowDesk.Refresh(seatTarget);
            if (!Visible(s)) { if (delivery) delivery.Refresh(s); return; }
            if (seatTarget != null && seatTarget.interactionId == CampusWeekSocial.SeatId)
            {
                var blank = CampusWeekSketch.Result(s);
                seatTarget.promptText = CampusWeekSocial.CanGreet(s) ? "按 E：和窗边的同桌打个招呼"
                    : s.HasStoryFlag(CampusWeekIdentity.SchoolStart) && CampusWeekSocial.CanInviteAtDesk(s) ? "按 E：看看阿禾画了什么"
                    : s.HasStoryFlag(CampusWeekIdentity.SchoolStart) && CampusEncounterRoute.PeerDue(s) ? "按 E：阿禾攥着一张还书条"
                    : CampusWeekSocial.DueNow(s) ? "按 E：阿禾摊开画本，留了一支铅笔给你"
                    : CampusWeekV2.Day(s)==4 && (CampusWeekV2.Moment(s)==TimePeriod.Morning || CampusWeekV2.Moment(s)==TimePeriod.Afternoon)
                        && !s.HasStoryFlag(CampusWeekSocial.ThursdaySeen) && CampusEncounterRoute.HasAheFollowup(s)
                        ? "按 E：阿禾想和你说说昨天"
                    : blank != CampusWeekSketch.Part.None ? "按 E：翻看和阿禾的画 · " + CampusWeekSketch.Label(blank) + "留白"
                    : s.HasStoryFlag(CampusWeekSocial.Kept) ? "按 E：翻看和阿禾的半张画"
                    : s.HasStoryFlag(CampusWeekSocial.Met) ? "按 E：看看阿禾的课桌" : "按 E：看看桌边的画本";
                if (delivery) delivery.Refresh(s);
            }
            if (shelfTarget != null && shelfTarget.interactionId == CampusWeekBookShelf.PointId)
            {
                bool finished = CampusWeekBookShelf.Finished(s);
                bool past = !finished && CampusWeekV2.Day(s) > 2;
                shelfTarget.displayName = s.HasStoryFlag(CampusWeekBookShelf.Paired) ? "书架 · 归位的两册"
                    : finished ? "书架 · 分册说明" : past ? "教室书架" : "书架 · 露出的书脊";
                shelfTarget.promptText = finished ? "按 E：看看上次整理的书" : past ? "按 E：看看借阅单"
                    : "按 E：封套写着「上」，露出的书脊却是「下」";
                if (shelfTarget.interactionPoint != null)
                    shelfTarget.interactionPoint.description = shelfTarget.promptText;
            }
        }

        // Shared 96 × 56 event header. Map and close-up never load separate variants.
        internal static void Illustrate(MapEventChoiceView panel, GameSessionState s, bool foldout)
        {
            var source = foldout ? Paper : Sleeve(s);
            if (source == null) return;
            var art = Resources.Load<Sprite>(source);
            if (art == null) return;
            var inkKey = foldout ? FoldoutInk(s) : null;
            var ink = inkKey == null ? null : Resources.Load<Sprite>(inkKey);
            panel.SetHeaderIllustration(rect =>
            {
                void Layer(Sprite graphic)
                {
                    if (graphic == null) return;
                    var layer = new GameObject(graphic.name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                    layer.rectTransform.SetParent(rect, false);
                    layer.rectTransform.sizeDelta = graphic.rect.size * (foldout ? 3f : 2f);
                    layer.rectTransform.anchoredPosition = Vector2.zero;
                    layer.sprite = graphic;
                    layer.raycastTarget = false;
                }
                Layer(art);
                Layer(ink);
            });
        }

        sealed class Marker
        {
            readonly SpriteRenderer sprite;
            string key;

            public GameObject Owner => sprite.gameObject;
            Marker(SpriteRenderer view) { sprite = view; }
            public void Show(string resource)
            {
                if (sprite == null || key == resource) return;
                key = resource;
                sprite.sprite = key == null ? null : Resources.Load<Sprite>(key);
                sprite.enabled = sprite.sprite != null;
            }

            public static Marker Attach(GameObject prop, string name, int x, int y, int order = 2)
            {
                if (prop == null) return null;
                var baseSprite = prop.GetComponentInChildren<SpriteRenderer>();
                if (baseSprite == null) return null;
                var root = prop.transform;
                var layer = new GameObject(name, typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
                layer.enabled = false;
                layer.transform.SetParent(root, false);
                // Offsets are measured in map pixels, not source PNG pixels (64 PPU, board at 0.535).
                var scale = root.lossyScale;
                layer.transform.localScale = new Vector3(1f / scale.x, 1f / scale.y, 1f);
                layer.transform.localPosition = new Vector3(x / (32f * scale.x), y / (32f * scale.y), -0.01f);
                layer.sortingLayerID = baseSprite.sortingLayerID;
                var sorter = prop.GetComponent<MapObjectYSorter>();
                layer.sortingOrder = order + (sorter == null ? baseSprite.sortingOrder :
                    MapObjectYSorter.CalculateSortingOrder((sorter.useRendererCenterAsSortY ?
                    baseSprite.bounds.center.y : root.position.y) + sorter.sortYOffset, sorter.baseOrder, sorter.orderScale));
                return new Marker(layer);
            }
        }
    }
}
