using NUnit.Framework;
using System.IO;

namespace StudentGrowth.Tests
{
    public sealed class CampusWeekIdentityTests
    {
        [TestCase("")]
        [TestCase("  ")]
        [TestCase("星\n雨")]
        [TestCase("\n星雨")]
        [TestCase("星\u0001雨")]
        [TestCase("\u200b")]
        [TestCase("\u0301")]
        [TestCase("<b>星雨</b>")]
        [TestCase("一二三四五六七八九十一二三")]
        public void InvalidNamesFailWithoutMutatingSession(string name)
        {
            var state=new GameSessionState();
            Assert.False(CampusWeekIdentity.Initialize(state,name));
            Assert.False(state.HasStoryFlag(CampusWeekIdentity.ActiveFlag));
        }
        [TestCase("  星雨  ","星雨")]
        [TestCase("Lu\u0301","Lú")]
        [TestCase("一二三四五六七八九十一二","一二三四五六七八九十一二")]
        [TestCase("\U0001F984星","\U0001F984星")]
        public void VisibleNamesAreNormalizedAndTrimmed(string text,string expected)
        {
            Assert.True(CampusWeekIdentity.TryName(text,out var actual));
            Assert.AreEqual(expected,actual);
        }
        [TestCase(true)]
        [TestCase(false)]
        public void ChildhoodHasOnePersistentBranchAndNoTimeCost(bool ask)
        {
            var s=new GameSessionState(); int day=s.timeActionState.currentDay;
            Assert.True(CampusWeekIdentity.Initialize(s,"  阿青  "));
            Assert.AreEqual("阿青",CampusWeekIdentity.NameOf(s));
            Assert.False(CampusWeekIdentity.Initialize(s,"重写"));
            Assert.AreEqual(20,s.playerState.money); Assert.AreEqual(65,s.playerState.energy);
            Assert.AreEqual(20,s.playerState.pressure); Assert.AreEqual(40,s.playerState.confidence);
            Assert.IsTrue(s.HasStoryFlag("primary_story_two_numbers_v1")); Assert.False(s.HasStoryFlag("primary_demo_four_actions_v1"));
            Assert.False(CampusWeekIdentity.PackBag(s));
            Assert.True(CampusWeekIdentity.ChooseBlocks(s,ask)); Assert.False(CampusWeekIdentity.ChooseBlocks(s,!ask));
            Assert.AreEqual(ask,s.HasStoryFlag(CampusWeekIdentity.AskedMother)); Assert.AreEqual(!ask,s.HasStoryFlag(CampusWeekIdentity.TriedAlone));
            Assert.True(CampusWeekIdentity.PackBag(s)); Assert.False(CampusWeekIdentity.PackBag(s));
            Assert.True(s.HasStoryFlag(CampusWeekIdentity.PrologueComplete)); Assert.AreEqual(day,s.timeActionState.currentDay);
            Assert.AreEqual("阿青，我记得。",StoryText.Format("{player_name}，我记得。",s));
            Assert.AreEqual(65,s.playerState.energy);
        }
        [Test] public void NoLegacySlotCanCoincideWithV2Slot()
        {
            var root=Path.Combine(Path.GetTempPath(),"SG-entry-tests");
            string v=CampusWeekIdentity.SaveDirectory(root);
            Assert.AreEqual(Path.Combine(root,"CampusWeekV2"),v);
            for(int i=0;i<SaveSlotId.Count;i++) Assert.AreNotEqual(Path.Combine(root,"Slot"+i.ToString("00")),Path.Combine(v,"Slot"+i.ToString("00")));
            Assert.False(CampusWeekIdentity.PackBag(new GameSessionState()));
        }
    }
}
