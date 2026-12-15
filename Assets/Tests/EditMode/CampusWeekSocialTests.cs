using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace StudentGrowth.Tests
{
    public class CampusWeekSocialTests
    {
        static GameSessionState Start()
        {
            var s=new GameSessionState{runId="peer-test"};
            s.SetStoryFlag("campus_week_v2");
            s.SetStoryFlag("campus_week_v2_prologue_complete");
            Set(s,1,TimePeriod.Morning);
            return s;
        }
        static void Set(GameSessionState s,int d,TimePeriod t)
        {
            s.timeActionState.currentDay=d; s.timeActionState.currentPeriod=t;
            s.timeActionState.currentActionPoints=1;
        }
        static GameSessionState Invited(CampusWeekSocial.InviteChoice choice)
        {
            var s=Start(); Assert.That(CampusWeekSocial.Meet(s,true),Is.True);
            Set(s,2,TimePeriod.Morning); Assert.That(CampusWeekSocial.AnswerInvite(s,choice),Is.True);
            Set(s,2,TimePeriod.Afternoon); return s;
        }
        [Test] public void PoliteNoIsNotAMissOnEitherDeadline()
        {
            var s=Invited(CampusWeekSocial.InviteChoice.Decline);
            foreach(int d in new[]{2,4})
            {
                CampusWeekSocial.OnLeavingBlock(s,d,TimePeriod.Afternoon);
                Assert.That(s.HasStoryFlag(CampusWeekSocial.Missed),Is.False);
            }
            Assert.That(CampusWeekSocial.Relationship(s),Is.EqualTo(1));
        }
        [TestCase(false)][TestCase(true)] public void KeepingOriginalOrRescheduledPromiseOnlyUsesOneBlock(bool postpone)
        {
            var s=Invited(postpone?CampusWeekSocial.InviteChoice.ThursdayInstead:CampusWeekSocial.InviteChoice.Today);
            if(postpone)
            {
                Assert.That(CampusWeekSocial.ConflictWarning(s),Is.Empty);
                CampusWeekSocial.OnLeavingBlock(s,2,TimePeriod.Afternoon);
                Set(s,4,TimePeriod.Afternoon);
            }
            Assert.That(CampusWeekSocial.ConflictWarning(s),Is.Not.Empty);
            Assert.That(CampusWeekSocial.TryKeep(s,out var msg),Is.True,msg);
            Assert.That(s.HasStoryFlag(CampusWeekSocial.Kept));
            Assert.That(s.HasStoryFlag(CampusWeekSocial.Missed),Is.False);
            Assert.That(CampusWeekV2.Moment(s),Is.EqualTo(TimePeriod.Evening));
            Assert.That(CampusWeekSocial.Relationship(s),Is.EqualTo(3));
            Assert.That(CampusWeekSocial.DrawingProgress(s),Is.EqualTo(2));
            Assert.That(CampusWeekSocial.TryKeep(s,out _),Is.False);
            StringAssert.Contains("半张画",CampusWeekSocial.JournalLine(s));
        }
        [Test] public void MissingOnceAndRepairingOnceKeepsBothMemories()
        {
            var s=Invited(CampusWeekSocial.InviteChoice.Today);
            CampusWeekSocial.OnLeavingBlock(s,2,TimePeriod.Afternoon);
            CampusWeekSocial.OnLeavingBlock(s,2,TimePeriod.Afternoon);
            Assert.That(CampusWeekSocial.Unrepaired(s));
            Assert.That(CampusWeekSocial.Relationship(s),Is.Zero);
            Set(s,4,TimePeriod.Afternoon);
            Assert.That(CampusWeekSocial.TryKeep(s,out _),Is.False);
            Assert.That(CampusWeekSocial.TryRepair(s,out var msg),Is.True,msg);
            Assert.That(s.HasStoryFlag(CampusWeekSocial.Missed));
            Assert.That(s.HasStoryFlag(CampusWeekSocial.Repaired));
            Assert.That(CampusWeekSocial.Unrepaired(s),Is.False);
            Assert.That(CampusWeekSocial.TryRepair(s,out _),Is.False);
            Assert.That(CampusWeekSocial.Relationship(s),Is.EqualTo(1));
            StringAssert.Contains("周四说清了",CampusWeekSocial.JournalLine(s));
            var loaded=new GameSessionState {storyFlags=s.storyFlags.ToList()};
            Assert.That(CampusWeekSocial.Relationship(loaded),Is.EqualTo(1));
            Assert.That(loaded.npcRelationships.entries,Is.Empty);
        }
        [TestCase(true)][TestCase(false)] public void WednesdayHitOrMissSurvivesSnapshotAndDoesNotReroll(bool wantHit)
        {
            var s=Start(); CampusWeekSocial.Meet(s,true);
            Set(s,3,TimePeriod.Morning);
            s.runId=Enumerable.Range(0,1000).Select(i=>"paper-"+i).First(id=>(CampusWeekSocial.PaperRoll(id)<30)==wantHit);
            Assert.That(CampusWeekSocial.WednesdayPaper(s),Is.EqualTo(wantHit));
            var loaded=new GameSessionState{runId="different-seed", storyFlags=s.storyFlags.ToList()};
            Set(loaded,3,TimePeriod.Morning);
            Assert.That(CampusWeekSocial.WednesdayPaper(loaded),Is.EqualTo(wantHit));
        }
        [Test] public void RealInMemorySavePreservesTheMissRepairAndRelationshipWithoutUnknownNpcIds()
        {
            var s=Invited(CampusWeekSocial.InviteChoice.Today);
            s.runId=System.Guid.NewGuid().ToString("N");
            CampusWeekDeck.EnterSchool(s);
            CampusWeekSocial.OnLeavingBlock(s,2,TimePeriod.Afternoon);
            Set(s,4,TimePeriod.Afternoon);
            Assert.That(CampusWeekSocial.TryRepair(s,out var receipt),Is.True,receipt);
            var codec=new SaveGameCodec(SaveContentResolver.CreateRuntime());
            string json=codec.Encode(codec.Capture(s,"Assets/Scenes/StudentGrowth/MainMenuScene.unity",0,null,Vector2.down));
            var restored=codec.Decode(json).Session;
            Assert.That(restored.HasStoryFlag(CampusWeekSocial.Missed));
            Assert.That(restored.HasStoryFlag(CampusWeekSocial.Repaired));
            Assert.That(CampusWeekSocial.Relationship(restored),Is.EqualTo(1));
            Assert.That(restored.npcRelationships.entries,Is.Empty);
        }
        [Test] public void CannotGetPaperWithUnrepairedPromiseOrByNotKnowingThePeer()
        {
            var s=Invited(CampusWeekSocial.InviteChoice.Today);
            CampusWeekSocial.OnLeavingBlock(s,2,TimePeriod.Afternoon);
            Set(s,3,TimePeriod.Morning); Assert.That(CampusWeekSocial.WednesdayPaper(s),Is.False);
            s=Start(); Set(s,3,TimePeriod.Morning);
            s.SetStoryFlag(CampusWeekIdentity.AskedMother);
            Assert.That(CampusWeekSocial.WednesdayPaper(s),Is.False);
        }
        [Test] public void DrawingsShareFatigueAndDiminishingReturns()
        {
            var s=Start(); Set(s,2,TimePeriod.Afternoon);s.playerState.energy=60;
            CampusWeekSocial.ApplyDrawing(s); CampusWeekSocial.ApplyDrawing(s); CampusWeekSocial.ApplyDrawing(s);
            Assert.That(CampusWeekSocial.DrawingProgress(s),Is.EqualTo(5));
            var tired=Start(); Set(tired,2,TimePeriod.Afternoon);tired.playerState.energy=10;
            int pressure=tired.playerState.pressure; CampusWeekSocial.ApplyDrawing(tired);
            Assert.That(CampusWeekSocial.DrawingProgress(tired),Is.EqualTo(1));
            Assert.That(tired.playerState.energy,Is.EqualTo(2));
            Assert.That(tired.playerState.pressure,Is.EqualTo(pressure));
        }
        [Test] public void OriginalSavesDoNotAcquirePeerFlags()
        {
            var s=new GameSessionState(); Assert.That(CampusWeekSocial.Meet(s,true),Is.False);
            CampusWeekSocial.OnLeavingBlock(s,2,TimePeriod.Afternoon);
            Assert.That(s.storyFlags,Is.Empty);
        }
        [Test] public void EveryPeerConversationHasAuthoredText()
        {
            foreach(var id in new[]{"mon","tue","wed_paper","wed_miss","wed_quiet","thu_kept","thu_wait","thu_repair","thu_normal","keep","repair","draw"})
                Assert.That(CampusWeekSocial.ReadScene(id).body,Is.Not.Empty,id);
        }
    }
}
