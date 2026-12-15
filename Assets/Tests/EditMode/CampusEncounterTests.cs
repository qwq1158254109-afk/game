using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;

namespace StudentGrowth.Tests
{
    public sealed class CampusEncounterTests
    {
        private static CampusEncounter Start(CampusEncounterKind kind, bool learned=false, uint seed=291)
            => CampusEncounter.Create(kind, learned, new PlayerState(), "session", "event", seed);

        private static BattleRequest Request(CampusEncounterState s, string instance=null)
            => new BattleRequest(s.SessionId,s.BattleId,s.Revision,"cmd:"+s.Revision,instance);

        private static CampusEncounterCard Card(CampusEncounterState s,string id)
            => s.Hand.Single(c=>c.Id=="campus_"+id);

        private static CampusEncounterState Play(CampusEncounter engine, params string[] orders)
        {
            foreach(var order in orders)
            {
                var s=engine.Snapshot();
                var card=order=="/"?null:Card(s,order);
                if(card!=null) Assert.IsTrue(card.Playable,card.Name+"："+card.Hint);
                var req=Request(s,card?.InstanceId);
                var r=card==null?engine.TryEndTurn(req):engine.TryPlayCard(req);
                Assert.IsTrue(r.Accepted,r.Failure.ToString());
                Assert.AreEqual(BattleFailure.None,r.Failure);
                Assert.AreEqual(s.Revision+1,r.State.Revision);
                Assert.AreSame(r.State,engine.Snapshot());
                Assert.AreEqual(r.State.Finished,r.State.CanSettle);
                if(card!=null) Assert.AreEqual(s.Energy-card.Cost,r.State.Energy);
                else if(!r.State.Finished) Assert.AreEqual(3,r.State.Energy);
            }
            return engine.Snapshot();
        }

        [Test] public void Peer_SameHand_PrioritizingTheMessageOrTheChildChangesTheOrder()
        {
            var speak=Start(CampusEncounterKind.Peer,true);
            var listen=Start(CampusEncounterKind.Peer,true);
            CollectionAssert.AreEqual(speak.Snapshot().Hand.Select(c=>c.Id),listen.Snapshot().Hand.Select(c=>c.Id));
            var s=Play(speak,"compare","first","/");
            Assert.IsTrue(s.FirstHeld);
            Assert.IsFalse(Card(s,"second").Playable);
            Assert.IsFalse(s.Hand.Any(c=>c.Id=="campus_compare"));
            s=Play(speak,"hold","second");
            Assert.AreEqual(CampusEncounterOutcome.Resolved,s.Outcome);
            Assert.IsTrue(s.FirstWasEarlier);
            var t=Play(listen,"second","hold","/");
            Assert.IsTrue(t.SecondHeld);
            Assert.IsFalse(t.FirstLost);
            t=Play(listen,"compare","first");
            Assert.AreEqual(CampusEncounterOutcome.Resolved,t.Outcome);
            Assert.IsFalse(t.FirstWasEarlier);
        }

        [Test] public void Peer_NoExperience_CanKeepEitherGoalOrMissBoth()
        {
            var a=Play(Start(CampusEncounterKind.Peer),"hold","look","/","check","first","/");
            Assert.IsTrue(a.FirstHeld&&a.SecondLost);
            Assert.AreEqual(CampusEncounterOutcome.Partial,a.Outcome);
            var b=Play(Start(CampusEncounterKind.Peer),"second","/");
            Assert.IsTrue(b.SecondHeld&&b.FirstLost&&b.Finished);
            var c=Play(Start(CampusEncounterKind.Peer),"/","/");
            Assert.AreEqual(CampusEncounterOutcome.Missed,c.Outcome);
            Assert.IsTrue(c.FirstLost&&c.SecondLost);
        }

        [Test] public void Showcase_AhePreparationSavesALookButDoesNotSettleAnyGoal()
        {
            var prepared=CampusEncounter.Create(CampusEncounterKind.Quiz,false,new PlayerState(),"session","event",291,true);
            var regular=Start(CampusEncounterKind.Quiz);
            Assert.IsTrue(Card(prepared.Snapshot(),"check").Playable);
            Assert.IsFalse(Card(prepared.Snapshot(),"look").Playable);
            Assert.IsFalse(Card(regular.Snapshot(),"check").Playable);
            Assert.AreEqual(regular.Snapshot().Energy,prepared.Snapshot().Energy);
            Assert.IsFalse(prepared.Snapshot().FirstHeld || prepared.Snapshot().SecondHeld);
            Assert.IsFalse(prepared.Snapshot().Hand.Any(c=>c.Id=="campus_compare"));
            Assert.IsTrue(Play(prepared,"check","first","/","second").CanSettle);
        }

        [Test] public void Quiz_ProtectedDraftCanBeVerifiedButTheUnmarkedOneDisappears()
        {
            var q=Start(CampusEncounterKind.Quiz,true);
            var s=Play(q,"second");
            Assert.IsTrue(s.HasDraft&&!s.SecondHeld);
            s=Play(q,"hold","/");
            Assert.IsTrue(s.HasDraft);
            s=Play(q,"compare");
            Assert.IsTrue(!s.HasDraft&&s.SecondHeld&&s.HasEvidence);
            s=Play(q,"first");
            Assert.AreEqual(CampusEncounterOutcome.Resolved,s.Outcome);
            Assert.IsFalse(s.FirstWasEarlier);
            var missed=Play(Start(CampusEncounterKind.Quiz,true),"second","/");
            Assert.IsTrue(!missed.HasDraft&&missed.SecondLost&&!missed.SecondHeld);
            Assert.IsFalse(Card(missed,"compare").Playable);
        }

        [Test] public void Quiz_CanRecoverWithoutTheMemoryIfYouReadAhead()
        {
            var m=Start(CampusEncounterKind.Quiz);
            var s=Play(m,"first","look","/","check","second");
            Assert.IsTrue(s.FirstWasEarlier);
            Assert.AreEqual(CampusEncounterOutcome.Resolved,s.Outcome);
            var b=Play(Start(CampusEncounterKind.Quiz),"second","hold","/","look","check","/");
            Assert.AreEqual(CampusEncounterOutcome.Partial,b.Outcome);
            Assert.IsTrue(b.SecondHeld&&b.FirstLost);
            var c=Play(Start(CampusEncounterKind.Quiz),"/","/");
            Assert.AreEqual(CampusEncounterOutcome.Missed,c.Outcome);
        }

        [Test] public void Compare_SameSeed_ChangesTheLiveActionNotJustTheCollection()
        {
            for(uint seed=1;seed<=32;++seed)
            {
                foreach(var kind in new[]{CampusEncounterKind.Peer,CampusEncounterKind.Quiz})
                {
                    var basic=Start(kind,false,seed);
                    var extra=Start(kind,true,seed);
                    var seq=new[]{"second","hold","/"};
                    var b=Play(basic,seq); var a=Play(extra,seq);
                    Assert.AreEqual(5,b.Hand.Count);
                    Assert.AreEqual(6,a.Hand.Count);
                    Assert.IsFalse(b.Hand.Any(c=>c.Id=="campus_compare"));
                    b=Play(basic,"look","check");
                    a=Play(extra,"compare");
                    Assert.IsTrue(a.HasEvidence&&b.HasEvidence);
                    Assert.IsFalse(Card(b,"first").Playable);
                    Assert.IsTrue(Card(a,"first").Playable);
                    Assert.AreEqual(CampusEncounterOutcome.Partial,Play(basic,"/").Outcome);
                    Assert.AreEqual(CampusEncounterOutcome.Resolved,Play(extra,"first").Outcome);
                }
            }
        }

        [Test] public void RejectedAndDuplicateRequestsNeverSpendPointsOrChangeAnyFact()
        {
            var e=Start(CampusEncounterKind.Peer,true);
            var s=e.Snapshot();
            var req=Request(s,Card(s,"compare").InstanceId);
            Assert.AreEqual(BattleFailure.WrongSession,e.TryPlayCard(new BattleRequest("old","event",0,"old",req.InstanceId)).Failure);
            Assert.AreEqual(BattleFailure.WrongBattle,e.TryEndTurn(new BattleRequest("session","old",0,"old")).Failure);
            Assert.AreEqual(BattleFailure.CardNotInHand,e.TryPlayCard(Request(s,"ghost")).Failure);
            Assert.IsFalse(e.TryPlayCard(Request(s,Card(s,"first").InstanceId)).Accepted);
            Assert.IsFalse(e.TryEndTurn(req).Accepted);
            Assert.AreSame(s,e.Snapshot());
            Assert.IsTrue(e.TryPlayCard(req).Accepted);
            var after=e.Snapshot();
            Assert.AreEqual(BattleFailure.AlreadyHandled,e.TryPlayCard(req).Failure);
            Assert.AreEqual(BattleFailure.StaleInput,e.TryWithdraw(new BattleRequest("session","event",0,"stale")).Failure);
            Assert.AreSame(after,e.Snapshot());
            var closed=e.TryWithdraw(Request(after)).State;
            Assert.AreEqual(CampusEncounterOutcome.Withdrew,closed.Outcome);
            Assert.IsFalse(closed.FirstHeld||closed.SecondHeld);
            Assert.AreEqual(BattleFailure.WrongPhase,e.TryEndTurn(Request(closed)).Failure);
            Assert.AreSame(closed,e.Snapshot());
        }

        [Test] public void WithdrawKeepsFactsButDoesNotInventAnEndOfRoundOrModifyThePlayer()
        {
            var player=new PlayerState{energy=27,pressure=36};
            var e=CampusEncounter.Create(CampusEncounterKind.Peer,true,player,"session","event",11);
            var s=Play(e,"second");
            var quit=Request(s);
            var result=e.TryWithdraw(quit);
            Assert.IsTrue(result.Accepted);
            Assert.AreEqual(CampusEncounterOutcome.Withdrew,result.State.Outcome);
            Assert.IsFalse(result.State.CanSettle);
            Assert.IsTrue(result.State.SecondHeld&&!result.State.FirstHeld&&!result.State.FirstLost);
            Assert.AreEqual(BattleFailure.AlreadyHandled,e.TryWithdraw(quit).Failure);
            Assert.AreSame(result.State,e.Snapshot());
            Assert.AreEqual(27,player.energy);
            Assert.AreEqual(36,player.pressure);
        }

        [Test] public void NoOffTurnTargetsOrRepeatedInstancesAndTheViewIsStable()
        {
            var e=Start(CampusEncounterKind.Quiz,true);
            var s=e.Snapshot();
            var second=Card(s,"second");
            var targeted=new BattleRequest(s.SessionId,s.BattleId,0,"foreign",second.InstanceId,"actor");
            Assert.AreEqual(BattleFailure.InvalidTarget,e.TryPlayCard(targeted).Failure);
            Assert.AreSame(s,e.Snapshot());
            s=Play(e,"second");
            Assert.AreEqual(BattleFailure.CardNotInHand,e.TryPlayCard(Request(s,second.InstanceId)).Failure);
            Assert.AreEqual(BattleFailure.InsufficientEnergy,e.TryPlayCard(Request(s,Card(s,"first").InstanceId)).Failure);
            Assert.AreSame(s,e.Snapshot());
            Assert.IsTrue(s.HasDraft&&!s.SecondHeld&&!s.UsedCompare);
            var after=Play(e,"compare");
            Assert.IsTrue(after.UsedCompare&&after.SecondHeld);
            Assert.IsTrue(s.HasDraft&&!s.UsedCompare);
        }

        static GameSessionState Friday(bool pilot=true)
        {
            var s=new GameSessionState();
            s.SetStoryFlag(CampusWeekV2.Version);
            s.SetStoryFlag(CampusWeekV2.Prologue);
            if(pilot) s.SetStoryFlag(CampusWeekMethods.PilotFact);
            s.timeActionState.currentDay=5;
            s.timeActionState.currentPeriod=TimePeriod.Morning;
            s.timeActionState.currentActionPoints=1;
            s.stageState.bossUnlocked=true;
            return s;
        }

        static T Route<T>(string member,GameSessionState s)
        {
            var rule=typeof(CampusEncounterRoute).GetMethod(member,BindingFlags.NonPublic|BindingFlags.Static);
            Assert.IsNotNull(rule,member);
            return (T)rule.Invoke(null,new object[]{s});
        }

        [Test] public void Wednesday_SpringEncounterRequiresAnIntroductionButOlderPilotRunsStillWork()
        {
            var s=Friday();
            s.timeActionState.currentDay=3;
            s.timeActionState.currentPeriod=TimePeriod.Afternoon;
            Assert.True(Route<bool>("PeerDue",s),"earlier pilot");
            s.SetStoryFlag(CampusWeekIdentity.SchoolStart);
            Assert.False(Route<bool>("PeerDue",s),"no greeting");
            s.SetStoryFlag(CampusWeekSocial.Met);
            Assert.True(Route<bool>("PeerDue",s));
            s.SetStoryFlag(CampusEncounterRoute.Peer+"settled");
            Assert.False(Route<bool>("PeerDue",s),"no second encounter");
        }

        [TestCase(CampusWeekSocial.Thursday,"thu_wait")]
        [TestCase(CampusWeekSocial.Missed,"thu_repair")]
        public void Thursday_BorrowingFollowupKeepsTheOriginalAppointmentReminder(string flag,string scene)
        {
            var s=Friday();
            s.timeActionState.currentDay=4;
            s.SetStoryFlag(CampusWeekIdentity.SchoolStart);
            s.SetStoryFlag(CampusWeekSocial.Met);
            s.SetStoryFlag(flag);
            foreach(var suffix in new[]{"settled","first","second"})s.SetStoryFlag(CampusEncounterRoute.Peer+suffix);
            var flags=s.storyFlags.ToArray();
            var echo=Route<string>("AheFollowup",s);
            StringAssert.Contains("你让他们停下来",echo);
            StringAssert.Contains(CampusWeekSocial.ReadScene(scene).body,echo);
            StringAssert.DoesNotContain("明早我先把名字抄好",echo);
            CollectionAssert.AreEqual(flags,s.storyFlags);
        }

        [Test] public void Friday_HelpCanComeFromKeepingAPromiseWithoutLearningCompare()
        {
            var s=Friday();
            s.SetStoryFlag(CampusWeekSocial.Kept);
            s.SetStoryFlag(CampusWeekSocial.Met);
            Assert.False(Route<bool>("AheCanHelp",s),"old save");
            s.SetStoryFlag(CampusWeekIdentity.SchoolStart);
            Assert.True(Route<bool>("AheCanHelp",s),"kept the appointment");
            s.ClearStoryFlag(CampusWeekSocial.Kept);
            s.SetStoryFlag(CampusEncounterRoute.Peer+"settled");
            s.SetStoryFlag(CampusEncounterRoute.Peer+"second");
            Assert.False(Route<bool>("AheCanHelp",s),"heard but did not stop the rumour");
            s.SetStoryFlag(CampusEncounterRoute.Peer+"first");
            Assert.True(Route<bool>("AheCanHelp",s),"resolved both");
            s.SetStoryFlag(CampusWeekSocial.Missed);
            Assert.False(Route<bool>("AheCanHelp",s),"unresolved missed appointment");
            s.SetStoryFlag(CampusWeekSocial.Repaired);
            Assert.True(Route<bool>("AheCanHelp",s),"talked it through");
            Assert.False(CampusWeekMethods.KnowsCompare(s));
            Assert.False(s.HasStoryFlag(CampusEncounterRoute.AheHelp),"checking availability must not commit a result");
        }

        static bool Settle(GameSessionState s,CampusEncounterState r)
        {
            var m=typeof(CampusWeekV2).GetMethod("SettleUngradedQuiz",BindingFlags.NonPublic|BindingFlags.Static);
            Assert.IsNotNull(m);
            return (bool)m.Invoke(null,new object[]{s,r});
        }

        [Test] public void UnmarkedQuizOnlyConsumesTheClassOnceAndNeverAwardsLegacyCards()
        {
            var finished=Play(Start(CampusEncounterKind.Quiz),"first","look","/","check","second");
            var retained=Play(Start(CampusEncounterKind.Quiz),"second","hold","/","look","check","/");
            var missed=Play(Start(CampusEncounterKind.Quiz),"/","/");
            Assert.IsTrue(finished.FirstHeld&&finished.SecondHeld);
            Assert.IsTrue(!retained.FirstHeld&&retained.SecondHeld);
            Assert.IsTrue(!missed.FirstHeld&&!missed.SecondHeld);
            foreach(var result in new[]{finished,retained,missed})
            {
                var s=Friday();
                int energy=s.playerState.energy,pressure=s.playerState.pressure,confidence=s.playerState.confidence;
                Assert.IsTrue(Settle(s,result));
                Assert.IsFalse(Settle(s,result));
                Assert.AreEqual(energy-8,s.playerState.energy);
                Assert.AreEqual(pressure,s.playerState.pressure);
                Assert.AreEqual(confidence,s.playerState.confidence);
                Assert.AreEqual(TimePeriod.Afternoon,CampusWeekV2.Moment(s));
                Assert.IsTrue(s.HasStoryFlag(CampusWeekV2.UngradedQuiz)&&s.HasStoryFlag(CampusWeekV2.QuizSettled));
                Assert.IsFalse(s.storyFlags.Any(f=>f.StartsWith("campus_week_v2_score_")||f.StartsWith("primary_two_numbers_quiz_")));
                Assert.AreEqual(-1,CampusWeekV2.QuizScore(s));
                Assert.AreEqual(1,s.timeActionState.currentActionPoints);
                Assert.IsFalse(s.stageState.bossUnlocked);
                foreach(var choice in new[]{"teach","correct","notes","skip"})
                    Assert.IsFalse(CampusWeekDeck.ClaimAftermath(s,choice=="teach",choice));
                Assert.IsFalse(s.HasStoryFlag(CampusWeekDeck.AftermathDone));
                Assert.IsTrue(CampusWeekV2.TryAdvanceBlock(s,out _));
                Assert.IsTrue(CampusWeekV2.IsRecapDue(s));
            }
        }

        [Test] public void WithdrawInvalidOrOldRunCannotReceiveNewQuizOrSyntheticScore()
        {
            var s=Friday();
            var q=Start(CampusEncounterKind.Quiz);
            var original=s.storyFlags.ToArray(); int energy=s.playerState.energy;
            Assert.IsFalse(Settle(s,null));
            Assert.IsFalse(Settle(s,q.Snapshot()));
            Assert.IsFalse(Settle(s,q.TryWithdraw(Request(q.Snapshot())).State));
            Assert.IsFalse(Settle(s,Play(Start(CampusEncounterKind.Peer),"/","/")));
            var done=Play(Start(CampusEncounterKind.Quiz),"/","/");
            var backup=s.stageState; s.stageState=null;
            Assert.IsFalse(Settle(s,done));
            s.stageState=backup;
            var legacy=typeof(CampusWeekV2).GetMethod("SettleQuiz",BindingFlags.NonPublic|BindingFlags.Static);
            Assert.IsFalse((bool)legacy.Invoke(null,new object[]{s,61}));
            CollectionAssert.AreEqual(original,s.storyFlags);
            Assert.AreEqual(TimePeriod.Morning,CampusWeekV2.Moment(s));
            Assert.AreEqual(energy,s.playerState.energy);
            var old=Friday(false);
            Assert.IsFalse(Settle(old,done));
            Assert.IsTrue((bool)legacy.Invoke(null,new object[]{old,61}));
            Assert.AreEqual(61,CampusWeekV2.QuizScore(old));
            Assert.IsFalse(old.HasStoryFlag(CampusWeekV2.UngradedQuiz));
        }

        [Test] public void ExecutionFault_EvenAnAcceptedEngineFaultRollsBackAndAllowsAnotherMove()
        {
            // Construct a malformed card definition in the test only. A real engine consumes its AP before faulting.
            var bad=new BattleCardDefinition("campus_look","重看",1,CardTargetType.None,
                new[]{new BattleEffect(BattleEffectKind.LegacyStat,1,(PlayerStatKey)9999)},retain:true);
            var good=new BattleCardDefinition("campus_second","听她说完",2,CardTargetType.None,Array.Empty<BattleEffect>(),retain:true);
            var intent=new BattleIntentDefinition("i","传话",1,Array.Empty<BattleEffect>());
            var def=new BattleDefinition("test","test",false,BattleRulesVersion.Unified,2,1,2,3,2,
                BattleIntentMode.ByTurn,new[]{bad,good},new[]{intent},intent,Array.Empty<BattleEffect>());
            var raw=new BattleEngine(def,new PlayerState(),"session","event",new BattleRandom(3));
            var rawFault=raw.TryPlayCard(new BattleRequest("session","event",0,"x","card:0"));
            Assert.IsTrue(rawFault.Accepted);
            Assert.AreEqual(BattleFailure.ExecutionFault,rawFault.Failure);
            Assert.AreEqual(2,rawFault.State.Energy);
            raw.Dispose();

            var e=(CampusEncounter)Activator.CreateInstance(typeof(CampusEncounter),BindingFlags.Instance|BindingFlags.NonPublic,
                null,new object[]{CampusEncounterKind.Peer,def,new PlayerState(),"session","event",3u},null);
            var s=e.Snapshot();
            var result=e.TryPlayCard(Request(s,Card(s,"look").InstanceId));
            Assert.IsFalse(result.Accepted);
            Assert.AreEqual(BattleFailure.ExecutionFault,result.Failure);
            Assert.AreSame(s,e.Snapshot());
            Assert.AreEqual(3,s.Energy);
            Assert.IsTrue(Play(e,"second").SecondHeld);
        }
    }
}
