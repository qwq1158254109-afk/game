using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace StudentGrowth
{
    // B01 trial balance: one live exchange, 2 AP, 3 cards. This is not the old
    // classroom deck, an exam, or the source workbook's unverified B02 data.
    internal static class GrowthRelayBattle
    {
        internal const string Id="growth_b01_relay", Start="growthRelayFormalStart", Deck="growthRelayFormalDeck",
            Equip="growthRelayFormalEquipFeature", Remove="growthRelayFormalRemoveFeature";
        internal const string Cadence="relay_cadence", Signal="relay_signal", Landmark="relay_C07_feature",
            Step="relay_step", Listen="relay_listen", Breathe="relay_breathe", Lane="relay_lane";
        internal const string Tactic="RelayTactic", Prepared="relay_prepared", Unprepared="relay_unprepared";
        internal const string Safe="received", Dropped="substituted", Withdrew="withdrew";
        internal const int Goal=9, Duration=5, UnreadySignal=2, ReadySignal=9, RecoverAmount=Goal-UnreadySignal;
        static readonly string[] Defaults={Cadence,Signal,Step,Listen,Breathe,Lane};
        static readonly Dictionary<string,CardData> Cards=new Dictionary<string,CardData>(StringComparer.Ordinal);
        static readonly Dictionary<int,ChallengeData> Challenges=new Dictionary<int,ChallengeData>();

        internal static bool Match(ChallengeData c)=>c!=null&&!c.isBoss&&c.challengeId==Id;
        internal static bool OwnsLandmark(GameSessionState s)=>GrowthFirstExperience.HasC07(s?.summerChallenge);
        internal static bool CanAttempt(GameSessionState s)
        {
            if(!GrowthMeetWeek.LiveRace(s))return false;
            var p=GrowthMeetWeek.Data(s);var d=s.summerChallenge;
            return p.weekRegistration==GrowthRelay.Runner && d.relayRole==GrowthRelay.Runner &&
                !p.sawRace && !d.relayReceived && string.IsNullOrEmpty(p.relayBattleOutcome) &&
                p.minute+Duration+8<GrowthMeetWeek.RaceEnds && s.locationState?.currentLocationId=="location_school";
        }

        internal static string[] Slots(GameSessionState s)
        {
            var ids=(string[])Defaults.Clone();
            if(OwnsLandmark(s) && GrowthMeetWeek.Data(s)?.relayUsesFeature==true) ids[2]=Landmark;
            return ids;
        }

        internal static string Name(string id)=>id==Cadence?"先对步点":id==Signal?"喊「接」":
            id==Landmark?"抓住特征":id==Step?"小步跟跑":id==Listen?"听脚步":id==Breathe?"稳住呼吸":"留出接棒位";

        // Reused detached, read-only definitions. The engine compiles a new frozen
        // deck from them for every battle; no CardData is inserted into save/masterDeck.
        internal static ChallengeData Create(GameSessionState s)
        {
            if(!CanAttempt(s))return null;
            var p=GrowthMeetWeek.Data(s);
            bool equipped=Slots(s)[2]==Landmark;
            int key=(p.trained?1:0)|(equipped?2:0);
            if(Challenges.TryGetValue(key,out var c)&&c)return c;
            c=ScriptableObject.CreateInstance<ChallengeData>();c.hideFlags=HideFlags.HideAndDontSave;
            c.battleRulesVersion=BattleRulesVersion.Unified;c.requireSupportedBattleContent=true;
            c.challengeId=Id;c.displayName="运动会 · 最后一棒";c.description="试配 · 看队友的节奏，亲手接住最后一棒。";
            c.startingHandSize=c.unifiedHandLimit=3;c.startingEnergy=2;c.maxTurns=1;c.targetProgress=Goal;
            c.fallbackIntent=new ChallengeIntentData{intentId=p.trained?Prepared:Unprepared,displayName="队友靠近交棒线"};
            c.loanDeck=Slots(s).Select(Card).ToList();Challenges[key]=c;return c;
        }

        static CardData Card(string id)
        {
            if(Cards.TryGetValue(id,out var c)&&c)return c;
            c=ScriptableObject.CreateInstance<CardData>();c.hideFlags=HideFlags.HideAndDontSave;
            c.cardId=id;c.displayName=Name(id);c.effectSchemaVersion=CardEffectSchemaVersion.Unified;c.cost=1;
            c.targetType=CardTargetType.None;c.requireSupportedBattleContent=true;
            int progress=id==Signal?UnreadySignal:id==Landmark?1:id==Step?5:id==Listen?4:id==Breathe?3:id==Lane?2:0;
            if(progress>0)c.effects.Add(new CardEffectData{effectType=CardEffectType.AddChallengeProgress,value=progress});
            Cards[id]=c;return c;
        }

        internal static bool MakesReady(string id)=>id==Cadence||id==Landmark;
        internal static bool HasPrepared(BattleDefinition d,IEnumerable<BattleEvent> events)=>
            d.Fallback?.Id==Prepared||events.Any(e=>e.Kind==Tactic && e.Field=="ready");
        internal static string Cue(BattleSnapshot b)=>HasPrepared(b.Definition,b.Events)
            ? "队友已跟上你的步点。\n现在喊「接」，把掌心留在红线这边。"
            : "队友步点还没对上。\n先对步点，再喊「接」；现在抢喊，队友够不到手。";
        internal static bool Rushed(IEnumerable<BattleEvent> events)=>events.Any(e=>e.Kind==Tactic&&e.Field=="signal"&&e.After==UnreadySignal);
        internal static bool PriorityDraw(string id)=>id==Cadence||id==Signal||id==Landmark;
        internal static string CardText(BattleCardPreview b)=>b.Card.DefinitionId==Cadence?"队友对准步点":
            b.Card.DefinitionId==Landmark?(Rushed(b.State.Events)?"看清标记，补接一棒":"认准标记，对好节奏")+" · 推进 "+b.ProgressChange:
            b.Card.DefinitionId==Signal?(HasPrepared(b.State.Definition,b.State.Events)?"时机正好":"口令过早")+" · 推进 "+b.ProgressChange:
            "移动站位 · 推进 "+b.ProgressChange;

        internal static bool TryOpen(FullscreenMapSceneController map,GameSessionState s,out string error)
        {
            error="交棒窗口已关，或还没站进交棒区。";
            if(!map||!map.player||!ReferenceEquals(s,map.sessionState)||map.gameObject.scene!=SceneManager.GetActiveScene()||
                map.gameObject.scene.name!=CampusSchoolWalk.Field||SceneTransitionManager.HasActiveTransition||PauseMenuRuntime.BlocksGameplayNavigation||GameplayInputGate.IsHeldByOthers(null)||!CanAttempt(s))
                return false;
            var marker=map.transform.Find(GrowthRelay.Zone)?.GetComponent<MapInteractionTarget>();
            if(!marker||!marker.isActiveAndEnabled||!marker.TrySelectionDistance(map.player.position,Vector2.zero,out _))return false;
            var c=Create(s);
            return s.BattleFlow.Start(Guid.NewGuid().ToString("N"),c,null,map.stageController,null,map.challengeController,
                BattleReturnContext.Capture(),(uint)UnityEngine.Random.Range(1,int.MaxValue),out error);
        }

        internal static bool TrySettle(GameSessionState s,EngineBattleResult r,out string receipt)
        {
            receipt="本场交棒已经处理，没再记一次。";
            if(!CanAttempt(s)||r==null||r.Final.Definition.Id!=Id||r.Outcome==BattleOutcome.Faulted)return false;
            var p=GrowthMeetWeek.Data(s);
            bool received=r.Outcome==BattleOutcome.Victory && r.Final.Events.Any(e=>e.Kind==Tactic&&(e.Field=="recover"||e.Field=="signal"&&e.After==ReadySignal));
            // The receipt and the existing map's right to complete the last leg are committed together.
            bool called=r.Final.Events.Any(e=>e.Kind==Tactic && e.Field=="signal");
            p.relayBattleOutcome=received?Safe:called?Dropped:Withdrew;
            p.minute+=Duration;GrowthSchoolAfternoon.Touch(p);
            if(p.minute>=GrowthMeetWeek.RaceEnds)GrowthMeetWeek.Conclude(p);
            s.summerChallenge.relayReceived=received;
            receipt=received?"队友把接力棒交到了你手里。回操场，亲自跑到终点线；接棒不等于跑完。":
                called?"这次没接稳，替补接手了最后一棒。回操场，比赛继续；不记完赛或观赛。":
                "你把这棒让给了替补。回操场，比赛继续；不记成接棒失手、完赛或观赛。";
            return true;
        }
    }

    public static partial class SummerStory
    {
        static bool TryFormalRelay(GameSessionState s,string id,string action,out SummerStoryBeat beat)
        {
            beat=null;
            if(id!=GrowthRelay.Zone||!GrowthMeetWeek.Active(s))return false;
            var p=GrowthMeetWeek.Data(s);
            if(p.relayBattleOutcome==GrowthRelayBattle.Dropped||p.relayBattleOutcome==GrowthRelayBattle.Withdrew)
            {
                beat=action=="later"?new SummerStoryBeat{closeDialogue=true}:
                    Say("交棒区",p.relayBattleOutcome==GrowthRelayBattle.Dropped?
                        "刚才没交稳，替补已经接手。手记只记这次尝试，不补一次接棒。":
                        "我刚才把这一棒让给了替补。手记不会写成接过棒。",("later","回操场"));
                return true;
            }
            if(!GrowthRelayBattle.CanAttempt(s))
            {
                if(p.weekRegistration!=GrowthRelay.Runner||s.summerChallenge.relayReceived)return false;
                beat=action=="later"?new SummerStoryBeat{closeDialogue=true}:
                    Say("交棒区","正式交棒窗口已过，替补接手。",("later","回操场"));
                return true;
            }
            if(action==GrowthRelayBattle.Start){beat=new SummerStoryBeat{openRelayBattle=true};return true;}
            if(action==GrowthRelayBattle.Deck||action==GrowthRelayBattle.Equip||action==GrowthRelayBattle.Remove)
            {
                if(action==GrowthRelayBattle.Remove&&p.relayUsesFeature){p.relayUsesFeature=false;GrowthSchoolAfternoon.Touch(p);}
                if(action==GrowthRelayBattle.Equip&&GrowthRelayBattle.OwnsLandmark(s)&&!p.relayUsesFeature)
                {p.relayUsesFeature=true;GrowthSchoolAfternoon.Touch(p);}
                string list=string.Join("、",GrowthRelayBattle.Slots(s).Select(GrowthRelayBattle.Name));
                bool own=GrowthRelayBattle.OwnsLandmark(s);
                beat=Say("接力卡组","六张随身牌："+list+"。\n前两张必在起手；若带了亲手学过的《抓住特征》，也拿在手里。"+
                    (own?"":"\n没亲自认过路，不能装《抓住特征》；基础牌也能接好。"),
                    (own?(p.relayUsesFeature?(GrowthRelayBattle.Remove,"换回《小步跟跑》"):(GrowthRelayBattle.Equip,"换入已学《抓住特征》")):default),
                    (GrowthRelayBattle.Start,"开始正式交棒"),("later","先合上"));
                return true;
            }
            if(action=="")
            {
                beat=Say("交棒区","对方已经跑进白线。先看他的步点，再决定口令。挑牌不走钟；本场结算时计 5 分钟。"+
                    (p.trained?"\n上次我亲自练过：等同伴的手伸过白线再喊「接」。他跟上了我的步点。":"")+
                    "\n这场只有一次机会；没接稳由替补接手。",
                    (GrowthRelayBattle.Start,"开始正式交棒"),(GrowthRelayBattle.Deck,"检查接力卡组"),("later","稍等，先不上场"));
                return true;
            }
            return false;
        }
    }
}
