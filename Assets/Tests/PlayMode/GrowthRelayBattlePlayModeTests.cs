#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using static StudentGrowth.Tests.CampusWeekV2EndToEndPlayModeTests;

namespace StudentGrowth.Tests
{
    public sealed partial class SummerJourneyPlayModeTests
    {
        static IEnumerator RelayPlay(string id)
        {
            var card=Map().challengeController.SandboxEngine.Snapshot().InPile(BattlePile.Hand).Single(c=>c.DefinitionId==id);
            yield return FourMouse("Card_"+card.InstanceId);
        }

        [UnityTest] public IEnumerator GrowthRelayBattleRetailBoardToCardsAndBack()
        {
            yield return RelayRegisterToField(false);
            Assert.That(ExploreQaChoices(), Does.Contain("growthRelayFormalStart"), "the actual Friday handoff must offer entry to B01");
            var point=Map().playerController.transform.position;
            int minute=GrowthMeetWeek.Data(State).minute,energy=State.playerState.energy;
            yield return NarrativeG7Pick("later");
            Assert.AreEqual(BattleFlowPhase.Idle,State.BattleFlow.Phase);
            Assert.AreEqual(minute,GrowthMeetWeek.Data(State).minute);
            Assert.AreEqual(energy,State.playerState.energy);
            Assert.IsNull(GrowthMeetWeek.Data(State).relayBattleOutcome);
            yield return ExploreQaE(GrowthRelay.Zone);
            yield return NarrativeG7Pick("growthRelayFormalStart");
            yield return Until(()=>State.BattleFlow.Phase==BattleFlowPhase.Active,"real relay battle");
            var engine=Map().challengeController.SandboxEngine;
            string Find(string id)=>engine.Snapshot().InPile(BattlePile.Hand).Single(c=>c.DefinitionId==id).InstanceId;
            Assert.That(engine.Snapshot().Definition.Id,Is.EqualTo("growth_b01_relay"));
            Assert.False(State.summerChallenge.relayReceived);
            Assert.That(engine.GetCardPreview(Find("relay_signal")).ProgressChange, Is.EqualTo(2));
            yield return FourMouse("Card_"+Find("relay_cadence"));
            Assert.That(engine.GetCardPreview(Find("relay_signal")).ProgressChange, Is.EqualTo(9));
            Assert.That(GrowthMeetWeek.Data(State).minute,Is.EqualTo(minute));
            yield return FourMouse("Card_"+Find("relay_signal"));
            yield return Until(()=>State.BattleFlow.Phase==BattleFlowPhase.ResultOpen,"formal relay result");
            Assert.True(State.summerChallenge.relayReceived);
            Assert.False(State.summerChallenge.relayRanFinish);
            Assert.That(State.playerState.energy,Is.EqualTo(energy));
            yield return FourMouse("Return");
            yield return Until(()=>State.BattleFlow.Phase==BattleFlowPhase.Idle && Map().playerController.canMove,"back on same field");
            Assert.That(Vector3.Distance(point,Map().playerController.transform.position), Is.LessThan(.06f));
            yield return ExploreQaE(GrowthRelay.Zone);
            Assert.That(ExploreQaChoices(),Does.Not.Contain("growthRelayFormalStart"));
            yield return NarrativeG7Close();
            yield return ExploreQaE(GrowthRelay.Line);yield return NarrativeG7Pick(GrowthRelay.Finish);yield return NarrativeG7Close();
            Assert.True(State.summerChallenge.relayRanFinish);
        }

        [UnityTest] public IEnumerator GrowthRelayBattleRetailLifeSkillCanRescueEarlyCall()
        {
            yield return RelayRegisterToField(true);
            Assert.AreEqual(GrowthFirstExperience.OldStreet,State.summerChallenge.c07FirstSource);
            yield return NarrativeG7Pick(GrowthRelayBattle.Deck,GrowthRelayBattle.Equip,GrowthRelayBattle.Start);
            yield return Until(()=>State.BattleFlow.Phase==BattleFlowPhase.Active,"new independent deck battle");
            yield return RelayPlay(GrowthRelayBattle.Signal);
            var engine=Map().challengeController.SandboxEngine;
            Assert.AreEqual(2,engine.Snapshot().Progress);
            var card=engine.Snapshot().InPile(BattlePile.Hand).Single(c=>c.DefinitionId==GrowthRelayBattle.Landmark);
            Assert.AreEqual(7,engine.GetCardPreview(card.InstanceId).ProgressChange);
            yield return RelayPlay(GrowthRelayBattle.Landmark);
            yield return Until(()=>State.BattleFlow.Phase==BattleFlowPhase.ResultOpen,"life-skill recovery receipt");
            Assert.True(State.BattleFlow.Result.Success);
            Assert.True(State.summerChallenge.relayReceived);
            Assert.False(State.summerChallenge.relayRanFinish);
            Assert.AreEqual(GrowthFirstExperience.OldStreet,State.summerChallenge.c07FirstSource);
            yield return FourMouse("Return");
            yield return Until(()=>State.BattleFlow.Phase==BattleFlowPhase.Idle && Map().playerController.canMove,"back on field after recovery");
        }

        [UnityTest] public IEnumerator GrowthRelayBattleRetailLeaveGivesNoPersonalFinishOrMistake()
        {
            yield return RelayRegisterToField(false);
            yield return NarrativeG7Pick(GrowthRelayBattle.Start);
            yield return Until(()=>State.BattleFlow.Phase==BattleFlowPhase.Active,"onsite withdrawal offer");
            yield return FourMouse("EndTurn");
            yield return Until(()=>State.BattleFlow.Phase==BattleFlowPhase.ResultOpen,"withdrawal receipt");
            Assert.False(State.BattleFlow.Result.Success);
            Assert.AreEqual(GrowthRelayBattle.Withdrew,GrowthMeetWeek.Data(State).relayBattleOutcome);
            Assert.False(State.summerChallenge.relayReceived||State.summerChallenge.relayRanFinish||GrowthMeetWeek.Data(State).sawRace);
            yield return FourMouse("Return");
            yield return Until(()=>State.BattleFlow.Phase==BattleFlowPhase.Idle && Map().playerController.canMove,"back after withdrawal");
            yield return ExploreQaE(GrowthRelay.Zone);
            Assert.That(ExploreQaChoices(),Does.Not.Contain(GrowthRelayBattle.Start));
            yield return NarrativeG7Close();
        }

        static IEnumerator RelayRegisterToField(bool learnStreet)
        {
            yield return BeginTuesdayAtSchool(learnStreet);
            yield return MeetWeekNext(GrowthMeetWeek.Board);
            yield return ExploreQaE(GrowthSchoolAfternoon.Bell);
            yield return MeetWeekFinishWednesday();
            yield return ExploreQaE(GrowthMeetWeek.Board);
            yield return NarrativeG7Pick(GrowthMeetWeek.Runner,"commit_"+GrowthMeetWeek.Runner);
            yield return NarrativeG7Close();
            yield return MeetWeekNext(GrowthMeetWeek.Board);
            yield return MeetWeekField();yield return ExploreQaE(GrowthRelay.Zone);
        }
    }
}
#endif
