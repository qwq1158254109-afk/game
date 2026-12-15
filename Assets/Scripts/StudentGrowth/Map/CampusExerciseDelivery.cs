using UnityEngine;
using UnityEngine.SceneManagement;

namespace StudentGrowth
{
    /// <summary>
    /// The exercise books belong to this physical desk, not to inventory. Lifting the stack
    /// is reversible and makes no save writes. Only telling the way or handing it over calls
    /// the existing Monday transaction. A scene change or reload drops an unfinished intent.
    /// </summary>
    [DefaultExecutionOrder(75)]
    [DisallowMultipleComponent]
    public sealed class CampusExerciseDelivery : MonoBehaviour
    {
        public const string PodiumId = "week_v2_exercise_podium";
        public bool Carrying { get; private set; }
        FullscreenMapSceneController map;
        MapInteractionTarget seat, podium;
        CampusExerciseBooks books;
        GameSessionState owner;
        string run;

        internal static MapInteractionTarget Target(Transform furniture,string label,float y,
            string id,float range,int priority)
        {
            var point = new GameObject(label).AddComponent<MapInteractionTarget>();
            point.transform.SetParent(furniture,false);
            point.transform.position = furniture.position + Vector3.up * y;
            point.interactionId = id;
            point.displayName = label;
            point.interactionRange = range;
            point.unlimitedUses = true;
            point.consumeTimeOnInteraction = false;
            point.requireFacing = false;
            point.priority = priority;
            return point;
        }

        internal void Bind(FullscreenMapSceneController host, MapInteractionTarget desk, Transform stand,
            SpriteRenderer marker)
        {
            map = host;
            seat = desk;
            podium = Target(stand,"讲台 · 放练习本",.35f,PodiumId,-1,35);
            podium.promptText = "按 E：把这一摞放到黑板下的讲台上";
            books = new CampusExerciseBooks(marker,stand);
            Refresh(host.sessionState);
        }

        internal void Refresh(GameSessionState s)
        {
            bool waiting = CampusWeekSocial.CanHelpAtDesk(s);
            if (!waiting || !ReferenceEquals(s,owner) || run != s.runId) Carrying = false;
            owner = s;
            run = s?.runId;
            enabled = waiting;
            // An active target is present during the map's initial collection. A negative
            // range lets the blackboard work normally whenever the hands are empty.
            podium.interactionRange = Carrying ? 1.70f : -1f;
            bool met = CampusWeekV2.IsActive(s) && s.HasStoryFlag(CampusWeekV2.Prologue) &&
                !CampusWeekV2.IsComplete(s) && s.HasStoryFlag(CampusWeekSocial.Met);
            bool offered = CampusWeekSocial.CanInviteAtDesk(s);
            books.Show(waiting,Carrying,met && CampusWeekV2.Day(s) == 1,
                met && s.HasStoryFlag(CampusWeekSocial.Accompanied),offered);
            if (waiting)
                seat.promptText = Carrying ? "按 E：把练习本放回原处" : "按 E：扶一下快滑下来的练习本";
            else if (offered) seat.promptText = "按 E：看看压在画本旁的折角";
            if (map.hudView && map.hudView.prototypeHud)
                map.hudView.prototypeHud.HoldingExerciseBooks = Carrying;
            if (Carrying && map.playerController) books.Follow(map.playerController);
        }

        void LateUpdate()
        {
            if (!map || !map.playerController) return;
            if (Carrying) books.Follow(map.playerController);
            else if (map.facingInteractor) books.Tilt(map.facingInteractor.currentTarget == seat);
        }

        bool Current(GameSessionState s)
        {
            return this && map && s != null && ReferenceEquals(s,owner) && s.runId == run &&
                ReferenceEquals(s,map.sessionState) && ReferenceEquals(s,GameBootstrapper.SharedSession) &&
                gameObject.scene == SceneManager.GetActiveScene() && gameObject.scene.name == "SchoolMapScene" &&
                !SceneTransitionManager.HasActiveTransition && !s.BattleFlow.BlocksSave;
        }

        bool At(MapInteractionTarget target) => target && map.playerController &&
            target.CanSelect(map.playerController.transform.position,map.playerController.FacingDirection);

        void SetCarrying(bool value)
        {
            Carrying = value;
            map.RefreshHud();
            Sfx.Play(value ? "World/bookFlip1" : "World/bookFlip2", .50f);
        }

        void Commit(GameSessionState s)
        {
            Carrying = false;
            map.RefreshHud();
            Sfx.Play("World/bookFlip3", .57f);
            GameApplicationRuntime.Instance?.RequestCampusCheckpoint(s);
        }

        internal bool TryHandle(GameSessionState s, MapInteractionTarget hit)
        {
            if (hit != seat && hit != podium) return false;
            if (!Current(s) || !At(hit)) return true;
            if (hit == podium)
            {
                if (Carrying && CampusWeekSocial.CanHelpAtDesk(s) && CampusWeekSocial.Meet(s,true))
                    Commit(s);
                return true;
            }
            if (Carrying) { SetCarrying(false); return true; }
            if (CampusWeekSocial.CanHelpAtDesk(s))
            {
                bool Here() => Current(s) && !Carrying && At(seat) && CampusWeekSocial.CanHelpAtDesk(s);
                CampusDeskSlip.Open(books.Illustration,"阿禾  /  上课前",
                    "「哎，快掉了！老师说放到讲桌旁……是哪一张呀？」",
                    ("Take","接过本子，一起送",()=> { if (Here()) SetCarrying(true); }),
                    ("Point","指给他看",()=> { if (Here() && CampusWeekSocial.Meet(s,false)) Commit(s); }),
                    ("Leave","先走开",null));
                return true;
            }
            if (!CampusWeekSocial.CanInviteAtDesk(s)) return false;
            void Invite(CampusWeekSocial.InviteChoice choice)
            {
                if (Current(s) && At(seat) && CampusWeekSocial.CanInviteAtDesk(s) &&
                    CampusWeekSocial.AnswerInvite(s,choice)) Commit(s);
            }
            string line = s.HasStoryFlag(CampusWeekSocial.Accompanied)
                ? "「昨天多亏你帮忙。放学咱俩一人画一半，把窗外的树画完吧？」"
                : "「昨天多亏你指了路。放学坐我这儿，一起把树影画完吗？」";
            CampusDeskSlip.Open(books.Illustration,"阿禾  /  窗边的画本",line,
                ("Today","今天放学",()=>Invite(CampusWeekSocial.InviteChoice.Today)),
                ("Thursday","改到周四",()=>Invite(CampusWeekSocial.InviteChoice.ThursdayInstead)),
                ("Decline","这次不了",()=>Invite(CampusWeekSocial.InviteChoice.Decline)),
                ("Later","等会儿答",null));
            return true;
        }

        // An intentional trip to the schedule must not finish a carried stack off-screen.
        internal bool AskBeforeClass(GameSessionState s)
        {
            if (!Carrying || !Current(s)) return false;
            CampusDeskSlip.Open(books.Illustration,"手里的练习本",
                "黑板正下方的小讲台还空着。要先把手里的本子放回去吗？",
                ("Continue","继续拿着",null),
                ("PutBack","放回原桌",()=> { if (Current(s) && Carrying) SetCarrying(false); }));
            return true;
        }

        void OnDestroy() => books?.Release();
    }
}
