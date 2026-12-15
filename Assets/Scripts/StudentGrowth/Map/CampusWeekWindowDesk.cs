using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using Part = StudentGrowth.CampusWeekSketch.Part;

namespace StudentGrowth
{
    /// <summary>The normal school map owns this view. Only a real, unambiguous submitted
    /// sketch becomes a picture. Rebuild it from the save; never persist a local draft.</summary>
    [DisallowMultipleComponent]
    public sealed class CampusWeekWindowDesk : MonoBehaviour
    {
        FullscreenMapSceneController map;
        MapInteractionTarget seat;
        SpriteRenderer marker;
        RectTransform page;
        CampusWeekSketchArt art;
        CampusWindowCue cue;
        bool wasDue, showing, settled, stack, nearby;

        internal void Bind(FullscreenMapSceneController host)
        {
            map = host;
            marker = GetComponent<SpriteRenderer>();
            cue = gameObject.AddComponent<CampusWindowCue>();
#if UNITY_EDITOR
            gameObject.AddComponent<CampusWeekWindowDeskPreview>();
#endif
        }

        public Part Marks => Visible ? art.Marks : Part.None;
        public bool Visible => page && page.gameObject.activeSelf;

        public static Part SubmittedMarks(GameSessionState state)
        {
            if (CampusWeekMapProps.Notebook(state) == null) return Part.None;
            var blank = CampusWeekSketch.Result(state);
            return blank == Part.None ? Part.None : CampusWeekSketch.All ^ blank;
        }

        internal void Refresh(MapInteractionTarget target)
        {
            seat = target;
            Render();
        }

        internal void Render(bool force = false)
        {
            var s = map ? map.sessionState : null;
            bool due = CampusWeekSocial.DueNow(s);
            bool waiting = due || CampusWeekSocial.CanInviteAtDesk(s);
            bool books = CampusWeekSocial.CanHelpAtDesk(s);
            bool enableCue = true, animate = true;
            Part marks = SubmittedMarks(s);
#if UNITY_EDITOR
            // The comparison menu is opt-in only. Neither a Dev session marker nor an
            // editor callback is required to create or refresh the running game.
            var mode = CampusWeekWindowDeskPreview.Selection;
            enableCue = mode == CampusWeekWindowDeskPreview.Variant.Live;
            if (!enableCue) books = false;
            if (mode == CampusWeekWindowDeskPreview.Variant.Original) waiting = false;
            if (mode == CampusWeekWindowDeskPreview.Variant.Paper ||
                mode == CampusWeekWindowDeskPreview.Variant.Original) marks = Part.None;
            animate = mode != CampusWeekWindowDeskPreview.Variant.StillResult;
#endif
            bool finished = marks != Part.None;
            bool show = marker && marker.sprite && (waiting || finished);
            bool slide = !force && wasDue && finished && animate;
            wasDue = due;
            stack = books;
            settled = finished;
            showing = enableCue && (show || stack);
            nearby = IsNear();
            cue.Show(showing, nearby, finished, books);
            enabled = showing && !finished;
            if (!force && show == Visible && (!show || art.Marks == marks)) return;
            StopAllCoroutines();
            if (!show)
            {
                if (page) page.gameObject.SetActive(false);
                return;
            }
            if (!page) MakePage();
            page.gameObject.SetActive(true);
            art.Show(marks);
            page.localPosition = finished && !slide ? Rest : Ready;
            if (slide) StartCoroutine(Settle());
        }

        bool IsNear() => seat && map && map.facingInteractor && map.facingInteractor.currentTarget == seat;

        void LateUpdate()
        {
            bool now = IsNear();
            if (nearby == now) return;
            nearby = now;
            cue.Show(showing, nearby, settled, stack);
        }

        void MakePage()
        {
            page = new GameObject("窗边有人 · 纸面", typeof(RectTransform), typeof(Canvas)).GetComponent<RectTransform>();
            page.SetParent(transform, false);
            var canvas = page.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingLayerID = marker.sortingLayerID;
            // Match the notebook, slightly nearer the camera. Its independent bookmark
            // already owns the next sorting order and must remain in front of the paper.
            canvas.sortingOrder = marker.sortingOrder;
            page.sizeDelta = new Vector2(96, 56);
            // Notebook anchor already compensates the desk's import scale. Foreshorten the page
            // into the actual desk top, not the front of the chair. No raycaster or collider.
            page.localScale = new Vector3(34f / (32 * 96), 16f / (32 * 56), 1f);
            var shadow = Layer("纸边投影", 100, 61, 1, -2).gameObject.AddComponent<Image>();
            shadow.color = new Color32(70, 44, 32, 178);
            shadow.raycastTarget = false;
            var edge = Layer("纸边", 99, 59, 0, 0).gameObject.AddComponent<Image>();
            edge.color = new Color32(126, 81, 53, 255);
            edge.raycastTarget = false;
            var rect = Layer("窗景", 96, 56, 0, 0);
            // A presentation copy is not the interactive sheet queried by the journal.
            rect.gameObject.hideFlags = HideFlags.DontSave;
            art = CampusWeekSketchArt.Draw(rect, Part.None);
            art.hideFlags = HideFlags.DontSave;
        }

        RectTransform Layer(string label, int w, int h, int x, int y)
        {
            var layer = new GameObject(label, typeof(RectTransform)).GetComponent<RectTransform>();
            layer.SetParent(page, false);
            layer.sizeDelta = new Vector2(w, h);
            layer.anchoredPosition = new Vector2(x, y);
            return layer;
        }

        IEnumerator Settle()
        {
            // The receipt still owns input when the cover sprite changes. Wait until it closes,
            // then slide exactly between two known safe poses. No overshoot, including frame 0.
            yield return null;
            while (GameplayInputGate.IsBlocked) yield return null;
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / .24f)
            {
                float eased = 1 - (1 - t) * (1 - t);
                page.localPosition = Ready + Vector3.left * (Mathf.Round(Slide * eased) / 32f);
                yield return null;
            }
            page.localPosition = Rest;
        }

        const int Slide = 11;
        static readonly Vector3 Ready = new Vector3(0f, 1f / 32f, -.03f);
        static readonly Vector3 Rest = Ready + Vector3.left * (Slide / 32f);

    }
}
