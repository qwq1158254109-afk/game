using UnityEngine;

namespace StudentGrowth
{
    [DisallowMultipleComponent]
    internal sealed class SummerExplorationClock : MonoBehaviour
    {
        FullscreenMapSceneController map;
        Vector3 last;
        bool positioned;

        internal static void Bind(FullscreenMapSceneController owner)
        {
            SummerStory.SyncClock(owner.sessionState);
            if (!owner.TryGetComponent<SummerExplorationClock>(out var clock))
                clock = owner.gameObject.AddComponent<SummerExplorationClock>();
            clock.map = owner;
            clock.positioned = false;
        }

        void FixedUpdate()
        {
            if (!map || !map.playerController || !map.player || !map.isActiveAndEnabled) return;
            Vector3 position = map.player.position;
            bool walked = positioned && (position - last).sqrMagnitude > 0.0000001f;
            last = position;
            positioned = true;
            if (!walked || !map.playerController.IsMoving || GameplayInputGate.IsBlocked ||
                SceneTransitionManager.HasActiveTransition || PauseMenuRuntime.BlocksGameplayNavigation) return;
            var s = map.sessionState;
            if (!SummerHomeOpening.IsActive(s) || s.summerStory == null) return;
            if (AutumnDayLife.Active(s)) return; // This sample bills explicitly confirmed routes and activities, not real-time menus.
            if (GrowthSchoolAfternoon.Active(s))
            {
                int previous=GrowthSchoolAfternoon.Data(s).minute;
                if(GrowthSchoolAfternoon.Tick(s,Time.fixedDeltaTime)){
                    int current=GrowthSchoolAfternoon.Data(s).minute;
                    if(previous/10!=current/10 || current==GrowthSchoolAfternoon.TrainingMinute ||
                        previous==GrowthSchoolAfternoon.TrainingMinute) map.RefreshHud();
                    else map.hudView?.Refresh();
                }
                return;
            }
            if (GrowthMeetWeek.Active(s))
            {
                int revision=GrowthSchoolAfternoon.Revision(s);
                if(GrowthMeetWeek.Tick(s,Time.fixedDeltaTime)){
                    if(revision!=GrowthSchoolAfternoon.Revision(s)){map.RefreshHud();SummerRoute.Checkpoint(s);}
                    else map.hudView?.Refresh();
                }
                return;
            }
            if (GrowthOrdinary.Started(s)) return;
            if (map.playerController.IsCycling)
            {
                var story = s.summerStory;
                story.rodeStreet = true;
                if (story.day == 5 && story.bringCloth && !story.delivered) story.cycledWithCloth = true;
            }
            int before = s.summerStory.minuteOfDay;
            bool collected=s.summerStory.streetBallSelfCollected;
            if (!SummerStory.TickRoam(s, Time.fixedDeltaTime)) return;
            int now = s.summerStory.minuteOfDay;
            // Keep world changes live, but never re-layout UI on every physics tick.
            if(collected!=s.summerStory.streetBallSelfCollected)
            {
                map.RefreshHud();SummerRoute.Checkpoint(s);
            }
            else if (before / 30 != now / 30 || before <= 840 && now > 840) map.RefreshHud();
            else map.hudView?.Refresh();
        }
    }
}
