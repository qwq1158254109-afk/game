using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace StudentGrowth
{
    /// <summary>One shot on the existing classroom map. No story, rewards or clock changes here.</summary>
    [DefaultExecutionOrder(10000)]
    [DisallowMultipleComponent]
    public sealed class CampusSchoolArrival : MonoBehaviour
    {
        const float Duration = 10.5f;
        const string Art = "StudentGrowth/Opening/ClassroomDoor";
        static CampusSchoolArrival active;
        readonly List<Canvas> hidden = new List<Canvas>();
        FullscreenMapSceneController map;
        RpgPlayerController pupil;
        MapCameraController rig;
        Camera lens;
        CanvasGroup plate;
        RectTransform paper, leaf;
        Vector2 landing;
        Vector3 home;
        float wide, elapsed, bindWait;
        bool follow, held, skip;
        int nextCue;

        internal static bool TryBegin(FullscreenMapSceneController room)
        {
            if (!OpeningCutsceneState.Pending || OpeningCutsceneState.CampusName == null ||
                room.gameObject.scene.path != CampusYardLink.School ||
                GameBootstrapper.RestoringSession != null ||
                room.sessionState?.HasStoryFlag(CampusWeekIdentity.SchoolStart) != true) return false;
            OpeningCutsceneState.Clear();
            if (room.playerController == null || room.cameraController == null ||
                room.cameraController.targetCamera == null) return false;

            var shot = room.gameObject.AddComponent<CampusSchoolArrival>();
            shot.map = room;
            shot.pupil = room.playerController;
            shot.rig = room.cameraController;
            shot.lens = shot.rig.targetCamera;
            shot.wide = shot.lens.orthographicSize;
            shot.home = shot.lens.transform.position;
            shot.follow = shot.rig.followEnabled;
            shot.landing = shot.pupil.transform.position;
            shot.held = true;
            active = shot;
            GameplayInputGate.Acquire(shot);
            try
            {
                shot.rig.followEnabled = false;
                foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsInactive.Exclude))
                {
                    if (canvas.gameObject.scene != room.gameObject.scene || !canvas.enabled || !canvas.isRootCanvas) continue;
                    shot.hidden.Add(canvas);
                    canvas.enabled = false;
                }
                shot.MakeDoor();
                shot.FrameRoom();
                return true;
            }
            catch (Exception error)
            {
                Debug.LogWarning("跳过教室入场镜头：" + error.Message);
                shot.End(false);
                return false;
            }
        }

        // Escape goes through the existing pause dispatcher. Never open Pause on the skip press.
        internal static bool TrySkip()
        {
            if (active == null || !active.held) return false;
            active.skip = true;
            return true;
        }

        static readonly Type Keyboard = Type.GetType("UnityEngine.InputSystem.Keyboard, Unity.InputSystem");
        static readonly Type Mouse = Type.GetType("UnityEngine.InputSystem.Mouse, Unity.InputSystem");
        static bool Pressed(Type device, string control)
        {
            const System.Reflection.BindingFlags ownStatic = System.Reflection.BindingFlags.Public |
                System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.DeclaredOnly;
            var current = device?.GetProperty("current", ownStatic)?.GetValue(null);
            if (current == null) return false;
            var button = device.GetProperty(control)?.GetValue(current);
            return button?.GetType().GetProperty("wasPressedThisFrame")?.GetValue(button) is bool down && down;
        }

        // Input is gated during the shot. Run after the real player controller but before Animator
        // sampling so that we use its existing walk frames without changing a controller or sprite.
        void Update()
        {
            if (!held) return;
            if (pupil == null || lens == null || rig == null || map == null) { End(false); return; }
            var app = GameApplicationRuntime.Instance;
            // Never hold input over a failed load or the recovery screen.
            if (app.Backend.IsBusy || app.Coordinator.State != PauseMenuState.Gameplay)
            {
                bindWait += Time.unscaledDeltaTime;
                if (bindWait > 12f || (!app.Backend.IsBusy && app.Coordinator.State == PauseMenuState.Title))
                    End(false);
                return;
            }
            if (map.playerController != pupil || !app.Lifetime.IsActive || app.Lifetime.Leaving)
            { End(false); return; }
            // Ignore the name-field submit frame, not an explicit Escape from TogglePause.
            if (skip || (elapsed > 0f && (Pressed(Keyboard, "anyKey") || Pressed(Mouse, "leftButton"))))
            { End(true); return; }
            elapsed += Mathf.Min(Time.unscaledDeltaTime, .1f);
            if (elapsed >= Duration) { End(true); return; }

            // Down the free aisle between the left and middle desks, then look at the window
            // and turn towards the board. The last footfall is precisely school_entry.
            float step = Mathf.Clamp01((elapsed - 4.15f) / 2f);
            Vector2 look = elapsed >= 7.45f ? Vector2.up : elapsed >= 6.5f ? Vector2.left : Vector2.down;
            Pose(landing + Vector2.up * (5.25f * (1f - step)), look, step > 0f && step < 1f);
            PlayCues();
        }

        void Pose(Vector2 position, Vector2 look, bool walking)
        {
            pupil.TeleportTo(position);
            pupil.SetFacingDirection(look);
            var animator = pupil.animator;
            if (animator == null || !animator.isActiveAndEnabled || animator.runtimeAnimatorController == null) return;
            animator.SetFloat("MoveX", look.x);
            animator.SetFloat("MoveY", look.y);
            animator.SetFloat("Speed", walking ? 1f : 0f);
            animator.SetBool("Moving", walking);
            animator.SetBool("IsMoving", walking);
        }

        static readonly float[] Cues = { .12f, .58f, 1.08f, 1.47f, 4.27f, 4.67f, 5.07f, 5.47f, 5.87f, 7.05f };
        void PlayCues()
        {
            if (nextCue >= Cues.Length || elapsed < Cues[nextCue]) return;
            int beat = nextCue++;
            if (beat == 2) Sfx.Play("World/metalLatch", .20f);
            else if (beat == 3) Sfx.Play("World/doorOpen_1", .42f);
            else if (beat == 9) Sfx.Play("World/schoolArrivalChime", .52f);
            else Sfx.Play(beat % 2 == 0 ? "World/footstep03" : "World/footstep01", beat < 2 ? .15f : .24f);
        }

        void LateUpdate()
        {
            if (held && rig != null && lens != null) FrameRoom();
        }

        float Ease(float from, float to) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, elapsed));

        void FrameRoom()
        {
            // Frame the window first; a single pan picks up the pupil and widens to the live map.
            float pan = Ease(3.05f, 5.45f);
            float back = Ease(5.15f, 10.35f);
            Vector3 window = new Vector3(-7.86f, 1.33f, home.z);
            Vector3 aisle = new Vector3(landing.x, landing.y + 2.55f, home.z);
            var target = Vector3.Lerp(Vector3.Lerp(window, aisle, pan), home, back);
            lens.orthographicSize = Mathf.Lerp(Mathf.Lerp(2.34f, 4.45f, pan), wide, back);
            lens.transform.position = rig.ClampToBounds(target);

            if (plate == null || !plate.gameObject.activeSelf) return;
            if (elapsed > 2.55f) { plate.gameObject.SetActive(false); return; }
            // EnvelopeParent reacts even if the output surface changes after LateUpdate.
            // The hinge is right of centre, so a centred push-in must retain at least
            // 0.5 / (1 - pivot.x) = 1.85x at full reach. Keep the outer edge off screen.
            float reach = Ease(.05f, 2.5f);
            var offset = (Vector2.one * .5f - paper.pivot) * reach;
            paper.anchorMin = offset;
            paper.anchorMax = Vector2.one + offset;
            paper.localScale = Vector3.one * (1.004f + .94f * reach);
            leaf.localScale = new Vector3(1f - .98f * Ease(1.34f, 2.35f), 1f, 1f);
            plate.alpha = 1f - Ease(1.80f, 2.54f);
        }

        // Only the door leaf turns. Its four surrounds share the same texel boundaries.
        // The gap reveals the actual classroom; there is no second classroom or loading card.
        void MakeDoor()
        {
            var art = Resources.Load<Texture2D>(Art);
            if (art == null || art.width != 1672 || art.height != 941) return;
            var canvas = new GameObject("Classroom threshold", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
            canvas.transform.SetParent(transform, false);
            plate = canvas.GetComponent<CanvasGroup>();
            var view = canvas.GetComponent<Canvas>();
            view.renderMode = RenderMode.ScreenSpaceOverlay;
            view.sortingOrder = 500;
            var frame = new GameObject("Door aperture", typeof(RectTransform));
            frame.transform.SetParent(canvas.transform, false);
            var fit = frame.AddComponent<AspectRatioFitter>();
            fit.aspectRatio = art.width / (float)art.height;
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            paper = new GameObject("Hall", typeof(RectTransform)).GetComponent<RectTransform>();
            paper.SetParent(frame.transform, false);
            paper.pivot = new Vector2(1220f / 1672f, .53f);
            paper.sizeDelta = paper.anchoredPosition = Vector2.zero;
            RectTransform Strip(string label, int left, int top, int right, int bottom)
            {
                var image = new GameObject(label, typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
                image.raycastTarget = false;
                image.texture = art;
                var r = image.rectTransform;
                r.SetParent(paper, false);
                var rect = Rect.MinMaxRect(left / 1672f, 1f - bottom / 941f, right / 1672f, 1f - top / 941f);
                image.uvRect = rect;
                r.anchorMin = rect.min;
                r.anchorMax = rect.max;
                r.pivot = new Vector2(1f, .5f);
                r.offsetMin = r.offsetMax = Vector2.zero;
                return r;
            }
            Strip("Window light", 0, 0, 1069, 941);
            Strip("Jamb", 1372, 0, 1672, 941);
            Strip("Lintel", 1069, 0, 1372, 169);
            Strip("Sill", 1069, 712, 1372, 941);
            leaf = Strip("Door", 1069, 169, 1372, 712);
        }

        void OnDisable() => End(false);

        void End(bool entered)
        {
            if (!held) return;
            held = false;
            if (active == this) active = null;
            try
            {
                if (plate != null) { plate.gameObject.SetActive(false); Destroy(plate.gameObject); }
                foreach (var canvas in hidden) if (canvas != null) canvas.enabled = true;
                if (rig != null) rig.followEnabled = follow;
                if (lens != null) { lens.orthographicSize = wide; lens.transform.position = home; }
                // Never teleport a persistent player that has already left this map.
                if (map != null && map.gameObject.activeInHierarchy &&
                    map.gameObject.scene == UnityEngine.SceneManagement.SceneManager.GetActiveScene()
                    && pupil != null && map.playerController == pupil)
                {
                    Pose(landing, Vector2.up, false);
                    if (!entered) return;
                    map.RefreshHud();
                    map.promptView?.ShowDefault();
                    if (!GameApplicationRuntime.Instance.CampusAutoUnavailable)
                        GameApplicationRuntime.Instance.RequestCampusCheckpoint(map.sessionState);
                }
            }
            finally
            {
                GameplayInputGate.Release(this, true);
                if (isActiveAndEnabled) Destroy(this);
            }
        }
    }
}
