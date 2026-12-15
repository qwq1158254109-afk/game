using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace StudentGrowth
{
    // Keep the original save key so existing opt-in runs remain playable without migrating older runs.
    public static class CampusEncounterRoute
    {
        public const string Version = CampusWeekMethods.PilotFact;
        public const string Peer = Version+"_peer_";
        public const string Quiz = Version+"_quiz_";
        public const string PeerLabel = "借书单上的误会";
        public const string ShowcaseLabel = "小组展示";
        public const string AheHelp = Quiz+"ahe_sorted_tags";

        // Spring stories only: a stranger's route and old quiz runs never inherit this help.
        internal static bool AheCanHelp(GameSessionState s) => Pilot(s) &&
            s.HasStoryFlag(CampusWeekIdentity.SchoolStart) && s.HasStoryFlag(CampusWeekSocial.Met) &&
            !CampusWeekSocial.Unrepaired(s) &&
            (s.HasStoryFlag(CampusWeekSocial.Kept) ||
             (s.HasStoryFlag(Peer+"settled") && s.HasStoryFlag(Peer+"first") && s.HasStoryFlag(Peer+"second")));

        internal static bool HasAheFollowup(GameSessionState s) => Pilot(s) &&
            s.HasStoryFlag(CampusWeekIdentity.SchoolStart) && s.HasStoryFlag(CampusWeekSocial.Met) &&
            s.HasStoryFlag(Peer+"settled");

        internal static string AheFollowup(GameSessionState s)
        {
            if(!HasAheFollowup(s))return "";
            bool stopped=s.HasStoryFlag(Peer+"first"),heard=s.HasStoryFlag(Peer+"second");
            string line=stopped && heard ? "「昨天谢谢你。你让他们停下来，还听我把话说完了。」"
                : stopped ? "「昨天那句话没再传了。你走得急，我后来把还书条夹进了本子。」"
                : heard ? "「还有人问我还没还书。昨天你听我把话说完，我就敢把纸条给他们看了。」"
                : "「昨天铃响得太快。借书单我先夹着，等有空再去问清楚。」";
            // Don't promise Friday's help before a rescheduled Thursday meeting is settled.
            if(CampusWeekSocial.Unrepaired(s))
                line+="\n"+CampusWeekSocial.ReadScene("thu_repair").body;
            else if(s.HasStoryFlag(CampusWeekSocial.Thursday) && !s.HasStoryFlag(CampusWeekSocial.Kept))
                line+="\n"+CampusWeekSocial.ReadScene("thu_wait").body;
            else if(AheCanHelp(s))line+="\n她把两张小画翻到背面：「明早我先把名字抄好，你来贴。」";
            return line;
        }
        // Preserve already-settled quiz memories; never rewrite their historical outcomes.
        public static bool Showcased(GameSessionState s) => Pilot(s) && s.HasStoryFlag(Quiz+"spring_exhibit");
        // Called only after successful initialization of a newly named campus run.
        // Continue and load use the version recorded in the save, never the menu state.
        internal static void AfterNewName(GameSessionState s)
        {
            var name=OpeningCutsceneState.CampusName;
            if(GameBootstrapper.RestoringSession!=null || !OpeningCutsceneState.Pending ||
               string.IsNullOrEmpty(name) || GameApplicationRuntime.Instance?.UsesCampusSlots!=true ||
               !CampusWeekV2.IsActive(s) || CampusWeekIdentity.SavedName(s.storyFlags)!=name)return;
            s.SetStoryFlag(Version);
        }

        // The same run and encounter retain their card order across withdraw and reload.
        static uint DrawSeed(string runId,CampusEncounterKind kind)
        {
            unchecked
            {
                uint hash=2166136261u;
                foreach(char c in runId)hash=(hash^c)*16777619u;
                return (hash^(uint)kind)*16777619u;
            }
        }

        public static bool Pilot(GameSessionState s) =>
            CampusWeekV2.IsActive(s) && s.HasStoryFlag(Version);

        internal static bool PeerDue(GameSessionState s) => Pilot(s) &&
            CampusWeekV2.IsFreeBlock(s) && CampusWeekV2.Day(s)==3 &&
            CampusWeekV2.Moment(s)==TimePeriod.Afternoon && s.timeActionState.currentActionPoints>0 &&
            !s.HasStoryFlag(Peer+"settled") && !s.HasStoryFlag(CampusWeekPractice.Done) &&
            (!s.HasStoryFlag(CampusWeekIdentity.SchoolStart) || s.HasStoryFlag(CampusWeekSocial.Met));

        static bool Current(FullscreenMapSceneController map,GameSessionState s,string token,CampusEncounterKind kind)
        {
            if(!Pilot(s) || map==null || map.sessionState!=s || map.gameObject.scene!=SceneManager.GetActiveScene() ||
               map.gameObject.scene.path!=CampusYardLink.School || map.mapId!="location_school" ||
               s.locationState?.currentLocationId!="location_school" || !ReferenceEquals(s,GameBootstrapper.SharedSession) ||
               s.BattleFlow.BlocksSave ||
               GameplayInputGate.IsHeldByOthers(null) || AudioSettingsController.DisplayTransitionBlocked ||
               SceneTransitionManager.HasActiveTransition || StageReportQueue.HasPending)return false;
            var app=GameApplicationRuntime.Instance;
            if(app==null || !app.UsesCampusSlots || !app.Lifetime.Matches(token) || app.Lifetime.Leaving ||
               string.IsNullOrEmpty(s.runId) || app.Lifetime.RunId!=s.runId ||
               app.Backend.IsBusy || app.SaveService.IsBusy || app.SaveService.CommitUncertain ||
               app.Coordinator.State!=PauseMenuState.Gameplay)return false;
            return kind==CampusEncounterKind.Peer ? PeerDue(s)
                : CampusWeekV2.IsExamDue(s) && !s.HasStoryFlag(Quiz+"settled") &&
                  StageProgression.GetChallengeStatus(s)==StageChallengeStatus.Ready &&
                  s.stageState?.currentStage?.bossChallenge?.challengeId=="boss_p1_class_quiz";
        }

        internal static void OpenPeer(GameSessionState s,MapInteractionTarget target)
        {
            if(target==null || target.interactionId!=CampusWeekSocial.SeatId)return;
            var map=UnityEngine.Object.FindAnyObjectByType<FullscreenMapSceneController>();
            if(map==null || map.gameObject.scene!=target.gameObject.scene || map.playerController==null ||
               !target.CanSelect(map.playerController.transform.position,map.playerController.FacingDirection))return;
            Open(map,s,CampusEncounterKind.Peer);
        }

        internal static void OpenQuiz(FullscreenMapSceneController map,ChallengeData challenge)
        {
            if(map==null)return;
            if(challenge==null || !challenge.isBoss || challenge!=map.sessionState?.stageState?.currentStage?.bossChallenge)
            {
                map.promptView?.ShowMessage("现在还不能参加小组展示。");
                return;
            }
            Open(map,map.sessionState,CampusEncounterKind.Quiz);
        }

        static void Open(FullscreenMapSceneController map,GameSessionState s,CampusEncounterKind kind)
        {
            string token=GameApplicationRuntime.CurrentRuntimeSessionId;
            void Retry(){if(map!=null)map.promptView?.ShowMessage("现在不能开始，请回到教室后重试。");}
            if(!Current(map,s,token,kind)){ Retry();return; }
            string id=Guid.NewGuid().ToString("N");
            int day=CampusWeekV2.Day(s); var moment=CampusWeekV2.Moment(s);
            bool learned=CampusWeekMethods.KnowsCompare(s);
            bool prepared=kind==CampusEncounterKind.Quiz && AheCanHelp(s);
            bool consumed=false;
            try
            {
                var encounter=CampusEncounter.Create(kind,learned,s.playerState,token,id,DrawSeed(s.runId,kind),prepared);
                void Closed(CampusEncounterState result)
                {
                    if(consumed)return;
                    consumed=true;
                    if(result==null || !result.Finished || result.Kind!=kind || result.SessionId!=token ||
                       id!=result.BattleId || !ReferenceEquals(encounter.Snapshot(),result) ||
                       !Current(map,s,token,kind) || CampusWeekMethods.KnowsCompare(s)!=learned)return;
                    if(!result.CanSettle)return;
                    if(kind==CampusEncounterKind.Peer)
                    {
                        if(!CampusWeekV2.TryUseBlock(s,day,moment,t=>Record(t,Peer,result),out string reason))
                        {map.promptView?.ShowMessage(reason);return;}
                    }
                    else
                    {
                        var backup=new BattleCheckpoint(s);
                        try
                        {
                            if(!CampusWeekV2.SettleUngradedQuiz(s,result)){Retry();return;}
                            Record(s,Quiz,result);
                            s.SetStoryFlag(Quiz+"spring_exhibit");
                            if(prepared)s.SetStoryFlag(AheHelp);
                            s.ClampAll();
                        }
                        catch(Exception e)
                        {
                            backup.Restore(s);Debug.LogWarning(e.Message);Retry();return;
                        }
                    }
                    map.timeActionController?.NotifyCampusChange(day,moment);
                    map.RefreshHud();
                    GameApplicationRuntime.Instance?.RequestCampusCheckpoint(s);
                    map.promptView?.ShowMessage(result.FirstGoal+" · "+result.SecondGoal);
                }
                if(!CampusEncounterView.TryOpen(encounter,Closed))Retry();
            }
            catch(Exception e) when (e is ArgumentException || e is InvalidOperationException)
            {Debug.LogWarning(e.Message);Retry();}
        }

        internal static string Memory(GameSessionState s,string key)
        {
            if(!Pilot(s) || !s.HasStoryFlag(key+"settled"))return "";
            bool first=s.HasStoryFlag(key+"first"),second=s.HasStoryFlag(key+"second");
            if(key==Peer)return "周三，"+(first
                ? second?"我纠正了传话，也听阿禾把话说完了。":"传话停了，没来得及听阿禾说完。"
                : second?"我听完了阿禾的话，没能拦住传话。":"传话传开了，阿禾也去集合了。");
            if(key!=Quiz || !s.HasStoryFlag(CampusWeekV2.UngradedQuiz))return "";
            if(Showcased(s))return "周五小组展示："+(first
                ? second?"主画挂上了，两张小画也找到了各自的名字。":"挂好了主画，两张小画的名签没赶上。"
                : second?"给小画配好了名签，主画还卷在桌上。":"主画没挂上，名签也留在了桌上。");
            return "随堂小测 · 不记分："+(first
                ? second?"会的题写完了，也留下了另一题的思路。":"会的题写完了，另一题的思路没留下。"
                : second?"会的题没写完，另一题的思路还在。":"还没写完，草稿也没留住。");
        }

        internal static string BoardNote(GameSessionState s)
        {
            if(!Showcased(s))return Memory(s,Quiz);
            bool first=s.HasStoryFlag(Quiz+"first"),second=s.HasStoryFlag(Quiz+"second");
            string note=first
                ? second?"便签上写着：「我看见自己的名字了！那棵开花的树是我画的。」":"便签上写着：「画好大！旁边那两张小画是谁画的呀？」"
                : second?"便签上写着：「谢谢你把名签贴对了。下次一起把大画挂起来吧！」":"便签上写着：「画卷收在讲台边啦，下次我来扶另一头。」";
            return s.HasStoryFlag(AheHelp) ? "便签下夹着阿禾抄好的两张名签。\n"+note : note;
        }

        static void Record(GameSessionState s,string key,CampusEncounterState r)
        {
            if(s.HasStoryFlag(key+"settled"))throw new InvalidOperationException("本场已结束。");
            s.SetStoryFlag(key+"settled");
            if(r.FirstHeld)s.SetStoryFlag(key+"first");
            if(r.SecondHeld)s.SetStoryFlag(key+"second");
            if(r.FirstLost)s.SetStoryFlag(key+"lost_first");
            if(r.SecondLost)s.SetStoryFlag(key+"lost_second");
            if(r.FirstWasEarlier)s.SetStoryFlag(key+"first_earlier");
            if(r.UsedCompare)s.SetStoryFlag(key+"used_compare");
        }
    }
}
