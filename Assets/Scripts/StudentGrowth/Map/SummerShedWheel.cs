using System;
using UnityEngine;
using UnityEngine.UI;
using D = StudentGrowth.DeskCollectionUi;
using P = StudentGrowth.PrototypeUiKit;

namespace StudentGrowth
{
    // This is the very same wheel as the one on the repair stand. Finishing a
    // turn or putting it down never grants a card, advances a day or repeats rain.
    [DisallowMultipleComponent]
    public sealed class SummerShedWheel : MonoBehaviour
    {
        private CampusJournalModal modal;
        private SpriteRenderer spokes;
        private RectTransform turn;
        private Action<string> onStop;
        private float angle;
        private int firstFrame;

        internal static bool TryShow(SpriteRenderer wheel, Action<string> callback)
        {
            if (!wheel || !wheel.enabled || !wheel.sprite || GameplayInputGate.IsHeldByOthers(null) ||
                SceneTransitionManager.HasActiveTransition || AudioSettingsController.DisplayTransitionBlocked)
                return false;
            var host = new GameObject("SummerWheel", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = host.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 215;
            var scaler = host.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = .5f;
            var view = host.AddComponent<SummerShedWheel>();
            view.spokes = wheel;
            view.onStop = callback;
            view.firstFrame = Time.frameCount;
            var root = P.NewRect((RectTransform)host.transform, "ShedCloseUp");
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = root.offsetMax = Vector2.zero;
            view.modal = CampusJournalModal.Build(root, "Workstand", new Vector2(660, 358));
            view.modal.OnBackRequested = view.Leave;
            var stop = view.Assemble();
            if (!view.modal.TryOpen(stop, null, true))
            {
                host.SetActive(false);
                Destroy(host);
                return false;
            }
            view.Rotate(135f);
            Sfx.Ui.Click();
            return true;
        }

        private Button Assemble()
        {
            var sheet = modal.Sheet;
            sheet.GetComponent<Image>().color = D.Paper;
            var inset = D.Slip(sheet, "Wheel recess", 18, 16, 298, 322);
            var rim = P.Place(inset, "Fixed tyre", 149, 171, 244, 244);
            rim.pivot = new Vector2(.5f,.5f);
            for (int n = 0; n < 72; n++)
            {
                var tick = P.Place(rim, "Rim", 122, 122, 244, 244);
                tick.pivot = new Vector2(.5f,.5f);
                tick.localEulerAngles = new Vector3(0,0,n*5f);
                P.Solid(tick, "Rubber", 116, 0, 12, 12, D.Ink);
                if (n % 6 == 0) P.Solid(tick, "Mark", 120, 10, 4, 8, D.Rule);
            }
            turn = P.Place(rim, "Valve angle", 122, 122, 226, 226);
            turn.pivot = new Vector2(.5f, .5f);
            P.Fill(turn, Color.white, false).sprite = spokes.sprite;
            P.Solid(turn, "Tape border", 105, 3, 16, 28, D.Rust);
            P.Solid(turn, "Tape", 109, 6, 8, 21, D.Honey);
            P.Solid(turn, "Hub", 105, 105, 16, 16, D.Ink);
            P.Solid(turn, "Pin", 109, 109, 8, 8, D.Honey);
            D.Label(inset, "Twelve", 123, 8, 52, 28, "12", 20, D.Rust, TextAnchor.MiddleCenter);
            for(int i=0;i<4;i++) P.Solid(inset,"Notch",141+2*i,35+3*i,16-4*i,3,D.Rust);
            D.Label(sheet, "Place", 347, 32, 288, 38, "铁皮车棚  /  旧车轮", 18, D.Muted);
            D.Label(sheet, "Title", 347, 70, 290, 46, "轮到我了", 29, D.Ink);
            D.Label(sheet, "Prompt", 347, 119, 296, 72, "等金色的气门嘴转到正上方，\n用手把轮子按住。", 19, D.Muted);
            var stop = CampusJournalUi.Button(sheet, "SummerWheelStop", 347, 205, 278, 55, "按住车轮", Stop);
            D.Tone(stop, true);
            D.Tone(CampusJournalUi.Button(sheet, "SummerWheelLeave", 347, 271, 278, 49, "等会儿再试", Leave));
            return stop;
        }

        private void Update()
        {
            if (!modal || !modal.IsOpen || GameplayInputGate.IsHeldByOthers(modal)) return;
            if (!spokes) { Leave(); return; }
            Rotate(Mathf.Repeat(angle + Mathf.Min(Time.unscaledDeltaTime, .1f)*135f, 360f));
        }

        private void Rotate(float value)
        {
            angle = value;
            var rotation = Quaternion.Euler(0,0,-value);
            turn.localRotation = rotation;
            if (spokes) spokes.transform.localRotation = rotation;
        }

        private void Stop()
        {
            if (!modal.IsOpen || Time.frameCount == firstFrame || GameplayInputGate.IsHeldByOthers(modal)) return;
            bool top = Mathf.Abs(Mathf.DeltaAngle(angle, 0f)) <= 23f;
            if (top) Rotate(0f);
            Sfx.Play("Campus/latch", .65f, top ? 1.18f : .9f);
            var callback = onStop;
            Leave();
            callback?.Invoke(top ? "wheelTop" : "wheelMiss");
        }

        private void Leave()
        {
            if (!modal || !modal.IsOpen) return;
            onStop = null;
            modal.OnBackRequested = null;
            modal.Close();
            Destroy(gameObject);
        }
    }
}
