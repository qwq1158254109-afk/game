using System.Collections;
using System.Collections.Generic;
#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;
using UnityEngine.UI;

namespace StudentGrowth
{
    /// <summary>Runtime paper clip. Only the comparison controls are editor-only. The card binding, not this graphic, owns the clip.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class CampusWeekClipPreview : MaskableGraphic
    {
        public enum Variant { Original, Paper, Turn, StillTurn }
#if UNITY_EDITOR
        const string Key = "StudentGrowth.PracticeClip.V04";
        const string MenuPath = "Tools/Student Growth/Dev/分题夹牌/";
        const string A = MenuPath + "A · 原版";
        const string B = MenuPath + "B · 纸夹";
        const string C = MenuPath + "C · 夹牌翻页";
        const string Still = MenuPath + "C · 夹牌翻页（无动画）";
        public static Variant Selection => (Variant)SessionState.GetInt(Key, (int)Variant.Turn);

        [MenuItem(A)] static void Original() => Select(Variant.Original);
        [MenuItem(B)] static void Paper() => Select(Variant.Paper);
        [MenuItem(C)] static void Turn() => Select(Variant.Turn);
        [MenuItem(Still)] static void StillTurn() => Select(Variant.StillTurn);

        [MenuItem(A, true), MenuItem(B, true), MenuItem(C, true), MenuItem(Still, true)]
        static bool Validate()
        {
            var current = Selection;
            Menu.SetChecked(A, current == Variant.Original);
            Menu.SetChecked(B, current == Variant.Paper);
            Menu.SetChecked(C, current == Variant.Turn);
            Menu.SetChecked(Still, current == Variant.StillTurn);
            return true;
        }

        public static void Select(Variant mode)
        {
            SessionState.SetInt(Key, (int)mode);
            if (!Application.isPlaying) return;
            // Switching comparison views must not call Refresh, reset focus or replay a turn.
            foreach (var card in FindObjectsByType<BattleCardView>())
                Attach(card.RectTransform, card.InstancePreview);
        }

#else
        public static Variant Selection => Variant.Turn;
#endif
        internal static bool Held(BattleCardPreview binding)
        {
            var s = binding?.State;
            return s != null && s.Definition.Id == CampusWeekPractice.Id && s.Definition.IsSplitPractice
                && s.Phase == BattlePhase.PlayerAction && !s.UsedClip && !string.IsNullOrEmpty(s.ClippedInstanceId)
                && binding.Card?.Pile == BattlePile.Hand && binding.Card.InstanceId == s.ClippedInstanceId
                && (s.CanClip || (s.Turn == 2 && s.FirstProgress >= CampusWeekPractice.FirstGoal));
        }

        RectTransform label;
        Vector2 oldSize, oldPosition;
        readonly List<RectTransform> turns = new List<RectTransform>();
        public bool Moving { get; private set; }
        static readonly Vector2 Rest = new Vector2(148, -60);

        internal static void Attach(RectTransform card, BattleCardPreview binding)
        {
            var state = binding?.State;
            if (state == null || state.Definition.Id != CampusWeekPractice.Id || !state.Definition.IsSplitPractice
                || binding.Card?.Pile != BattlePile.Hand) return;
            var original = Selection == Variant.Original;
            if (!Held(binding)) return;
            var clip = card.GetComponentInChildren<CampusWeekClipPreview>(true);
            if (clip == null)
            {
                if (original || !(card.Find("ClipMark") is RectTransform label)) return;
                // Stay inside the dark band, below the cost / shelf line and above the title.
                var rect = PrototypeUiKit.Place(card, "PracticePaperclip", Rest.x, -Rest.y, 56, 30);
                clip = rect.gameObject.AddComponent<CampusWeekClipPreview>();
                clip.raycastTarget = false;
                clip.label = label;
                clip.oldSize = label.sizeDelta;
                clip.oldPosition = label.anchoredPosition;
            }
            clip.Settle();
            clip.label.sizeDelta = original ? clip.oldSize : new Vector2(112, clip.oldSize.y);
            clip.label.anchoredPosition = original ? clip.oldPosition : new Vector2(-22, clip.oldPosition.y);
            clip.gameObject.SetActive(!original);
        }

        // The lower edge of the existing status card shows the coming hand. On page two
        // this becomes a record of the actual deal, not a prediction or an extra draw.
        internal static void PageRail(RectTransform parent, BattleSnapshot s)
        {
            bool first=s.Turn==1;
            bool kept=!string.IsNullOrEmpty(s.ClippedInstanceId);
            int count=s.Definition.DrawCount-(kept?1:0);
            if (!first)
            {
                bool turned=false;
                count=-1;
                foreach (var item in s.Events)
                {
                    if (item.Kind=="PracticePage") turned=true;
                    if (turned && item.Kind=="Draw" && item.Source=="TurnStart") { count=item.After;break; }
                }
                if (count<0) return;
            }
            var row=PrototypeUiKit.Place(parent,"PracticeDealRail",38,214,534,72);
            void Shape(string name,int x,int y,int w,int h,Color tint)
            {
                var graphic=PrototypeUiKit.Solid(row,name,x,y,w,h,tint);
                graphic.raycastTarget=false;
            }
            Shape("Rule",0,0,534,2,PrototypeUiKit.Gold);
            int total=count+(kept?1:0);
            // Fall back to text only if a future deck doesn't fit the three miniature slots.
            for(int i=0; i<total && total<=3; i++)
            {
                int x=i*38;
                bool pinned=i==0 && kept;
                var edge=pinned?(Color)new Color32(36,84,96,255):PrototypeUiKit.Wood;
                Shape("SlipEdge"+i,x,18,30,42,edge);
                Shape("SlipPaper"+i,x+3,21,24,36,pinned?(Color)new Color32(177,220,221,255):PrototypeUiKit.PaperHi);
                Shape("Ink"+i,x+7,34,16,3,edge);
                Shape("InkShort"+i,x+7,42,10,3,edge);
                if (pinned) Shape("Fold",x+16,13,10,16,edge);
            }
            string usage=kept ? $"留 1 张 · 补 {count} 张" : $"抽 {count} 张新牌";
            string line=first ? $"下页行动 {s.Definition.Energy}  {usage}" : $"本页起手  {usage}";
            var note=PrototypeUiKit.Label(row,"PracticeDealForecast",124,10,410,56,line,26,
                PrototypeUiKit.Ink,TextAnchor.MiddleLeft);
            note.fontStyle=FontStyle.Bold;
            note.raycastTarget=false;
        }

        // Observe only events produced by this accepted command. A refresh and a stale
        // callback cannot replay the edge animation or move a button.
        internal static void Confirm(RectTransform content, BattleSnapshot before, BattleSnapshot state)
        {
            if (Selection!=Variant.Turn || !content || state==null || state.Definition.Id!=CampusWeekPractice.Id ||
                !state.Definition.IsSplitPractice || state.Phase!=BattlePhase.PlayerAction || state.UsedClip ||
                string.IsNullOrEmpty(state.ClippedInstanceId) || state.Revision!=before.Revision+1 ||
                state.RuntimeSessionId!=before.RuntimeSessionId || state.BattleId!=before.BattleId || before.Turn!=1) return;
            var clip=content.GetComponentInChildren<CampusWeekClipPreview>();
            if (!clip || !clip.isActiveAndEnabled) return;
            var binding=clip.GetComponentInParent<BattleCardView>()?.InstancePreview;
            if (!Held(binding) || binding.Card.InstanceId!=state.ClippedInstanceId ||
                binding.State.RuntimeSessionId!=state.RuntimeSessionId || binding.State.BattleId!=state.BattleId ||
                binding.State.Revision!=state.Revision) return;
            int page=-1, deal=-1;
            bool selected=false;
            for(int i=before.Events.Count;i<state.Events.Count;i++)
            {
                var e=state.Events[i];
                if (e.Kind=="PracticeClip" && e.Source==state.ClippedInstanceId && e.After==1) selected=true;
                if (e.Kind=="PracticePage") page=i;
                if (page>=0 && e.Kind=="Draw" && e.Source=="TurnStart") {deal=i;break;}
            }
            if (state.Turn==2)
            {
                if (page<0 || deal<0 || before.ClippedInstanceId!=state.ClippedInstanceId) return;
                var hand=content.Find("BattleHand");
                if (!hand) return;
                for(int i=page+1;i<deal;i++)
                {
                    var e=state.Events[i];
                    if (e.Kind!="Move" || e.Reason!="Draw" || e.After!=(int)BattlePile.Hand ||
                        e.Source==state.ClippedInstanceId || !(hand.Find("Card_"+e.Source) is RectTransform card)) continue;
                    var edge=PrototypeUiKit.Solid(card,"TurnPaperEdge",6,3,196,5,PrototypeUiKit.PaperHi);
                    edge.raycastTarget=false;
                    clip.turns.Add(edge.rectTransform);
                }
            }
            else if (!selected) return;
            clip.StartCoroutine(clip.ClickIntoPlace());
        }

        protected override void OnDisable()
        {
            Settle();
            base.OnDisable();
        }

        IEnumerator ClickIntoPlace()
        {
            Moving = true;
            float start = Time.unscaledTime;
            while (Time.unscaledTime - start < .20f)
            {
                float t = Time.unscaledTime - start;
                var offset = t < .045f ? 4 : t < .105f ? -4 : 0;
                rectTransform.anchoredPosition = Rest + Vector2.right * offset;
                for (var i = 0; i < turns.Count; ++i)
                {
                    float left = Mathf.Clamp01((t - .045f * i) / .14f);
                    float width = Mathf.Round((1 - left) * 196);
                    turns[i].sizeDelta = new Vector2(width, 5);
                    turns[i].anchoredPosition = new Vector2(202 - width, -3);
                }
                yield return null;
            }
            Settle();
        }

        void Settle()
        {
            StopAllCoroutines();
            Moving = false;
            rectTransform.anchoredPosition = Rest;
            foreach (var edge in turns)
                if (edge) { edge.gameObject.SetActive(false); Destroy(edge.gameObject); }
            turns.Clear();
        }

        // Steel wire with a warm glint. One cell equals one output pixel on a 960×540 frame.
        static readonly string[] Wire =
        {
            ".....###################....",
            "...###*****************##...",
            "..##**#################*##..",
            "..#*###...............##*##.",
            "##*##..##############..##+#.",
            "#+#...##++++++++++++#...#+#.",
            "#+#..##+#############..##+#.",
            "#+#..#+##.............##+##.",
            "#+#..##-###############+##..",
            "#+##..##---------------##...",
            "##+##..#################....",
            ".##+###.....................",
            "..##++####################..",
            "...###+++++++++++++++++++#..",
            ".....#####################.."
        };

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var r = rectTransform.rect;
            float unit = r.width / Wire[0].Length;
            for (int y = 0; y < Wire.Length; ++y)
            {
                string line = Wire[y];
                for (int x = 0; x < line.Length;)
                {
                    int begin = x;
                    char mark = line[x++];
                    while (x < line.Length && line[x] == mark) ++x;
                    if (mark == '.') continue;
                    Color32 tint = mark == '*' ? new Color32(255, 247, 214, 255) :
                        mark == '+' ? new Color32(157, 224, 240, 255) :
                        mark == '-' ? new Color32(110, 178, 206, 255) : new Color32(28, 44, 55, 255);
                    int i = mesh.currentVertCount;
                    float l = r.xMin + begin * unit, right = r.xMin + x * unit, top = r.yMax - y * unit;
                    mesh.AddVert(new Vector3(l, top), tint, Vector2.zero);
                    mesh.AddVert(new Vector3(right, top), tint, Vector2.zero);
                    mesh.AddVert(new Vector3(right, top - unit), tint, Vector2.zero);
                    mesh.AddVert(new Vector3(l, top - unit), tint, Vector2.zero);
                    mesh.AddTriangle(i, i + 1, i + 2);
                    mesh.AddTriangle(i, i + 2, i + 3);
                }
            }
        }
    }
}
