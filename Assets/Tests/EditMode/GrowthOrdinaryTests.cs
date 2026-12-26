using NUnit.Framework;
using UnityEngine;

namespace StudentGrowth.Tests
{
    public sealed class GrowthOrdinaryTests
    {
        const string Rest="rest";
        static GameSessionState Home()
        {
            var s=new GameSessionState{runId="growth-ordinary"};
            Assert.True(SummerHomeOpening.TryBegin(s,"阿满"));
            s.locationState.currentLocationId="location_home";
            Take(s,Rest,"calendar");Take(s,Rest,GrowthRelay.Preview,false);Take(s,Rest,GrowthRelay.Advance,false);
            return s;
        }
        static void Take(GameSessionState s,string where,string what,bool open=true) {
            if(open) SummerStory.Interact(s,where);
            Assert.That(s.summerStory.available,Does.Contain(what));SummerStory.Interact(s,where,what);
        }
        static void Winter(GameSessionState s){Take(s,Rest,GrowthOrdinary.WinterPreview);Take(s,Rest,GrowthOrdinary.WinterConfirm,false);}
        static void Spring(GameSessionState s){Take(s,Rest,GrowthOrdinary.SpringPreview);Take(s,Rest,GrowthOrdinary.SpringConfirm,false);}
        static GameSessionState Reload(GameSessionState s) {
            var codec=new SaveGameCodec(new SaveContentResolver());
            var map=s.locationState.currentLocationId=="location_school"?"LibraryMapScene":"HomeBedroomScene";
            return codec.Decode(codec.Encode(codec.Capture(s,"Assets/Scenes/StudentGrowth/Maps/"+map+".unity",0,null,Vector2.down))).Session;
        }
        [Test] public void LeavingAnUnplayedRelayAndFastForwardingKeepsBothPagesBlank()
        {
            var s=Home();Take(s,Rest,GrowthOrdinary.WinterPreview);Take(s,Rest,"later",false);
            Assert.True(GrowthRelay.InAutumn(s));Assert.That(GrowthRelay.KnownFacts(s.summerChallenge),Is.Empty);
            Winter(s);Assert.True(GrowthOrdinary.InWinter(s));
            Assert.That(SummerStory.Interact(s,"desk").choices,Does.Not.Contain(GrowthOrdinary.Compare));
            Take(s,Rest,GrowthOrdinary.SpringPreview);Take(s,Rest,"later",false);
            Assert.True(GrowthOrdinary.InWinter(s));Spring(s);s=Reload(s);
            Assert.True(GrowthOrdinary.InSpring(s));Assert.AreEqual(1,s.summerStory.day);
            Assert.That(GrowthOrdinary.KnownWinter(s.summerChallenge),Is.Empty);
            Assert.That(GrowthOrdinary.KnownSpring(s.summerChallenge),Is.Empty);
            Assert.False(GrowthOrdinary.HasC08(s.summerChallenge));
        }
        [Test] public void RecordingIsPrerequisiteForWinterCheckAndCallingIsNotAgreeing()
        {
            var s=Home();
            s.locationState.currentLocationId="location_school";
            Take(s,GrowthRelay.Table,GrowthRelay.Recorder);Take(s,GrowthRelay.Line,GrowthRelay.Observe);
            Take(s,GrowthRelay.Table,GrowthRelay.Write);s.locationState.currentLocationId="location_home";Winter(s);
            Take(s,"desk",GrowthOrdinary.Compare);Take(s,GrowthOrdinary.Phone,GrowthOrdinary.Answer);
            Take(s,GrowthOrdinary.Phone,"later",false);
            Assert.That(SummerStory.Interact(s,"family").choices,Does.Not.Contain(GrowthOrdinary.StockUp));
            Spring(s);s=Reload(s);Assert.True(s.summerChallenge.winterScoreChecked&&s.summerChallenge.winterCalled);
            Assert.False(s.summerChallenge.winterPact);
            s.locationState.currentLocationId="location_school";Take(s,GrowthOrdinary.Classmate,GrowthOrdinary.Greet);
            Assert.That(GrowthOrdinary.KnownSpring(s.summerChallenge)[0],Does.Not.Contain("约定"));
        }
        [Test] public void AgreementAndWritingAreExplicitAndDoNotLearnSplit()
        {
            var s=Home();Winter(s);Take(s,GrowthOrdinary.Phone,GrowthOrdinary.Answer);Take(s,GrowthOrdinary.Phone,GrowthOrdinary.Agree,false);
            Spring(s);s.locationState.currentLocationId="location_school";Take(s,GrowthOrdinary.Classmate,GrowthOrdinary.Letter);
            s=Reload(s);Assert.True(s.summerChallenge.winterPact);Assert.That(s.summerChallenge.springNote,Is.Not.Empty);
            Assert.False(GrowthOrdinary.HasC08(s.summerChallenge));Assert.That(SummerStory.Interact(s,GrowthOrdinary.Practice).choices,Does.Not.Contain(GrowthOrdinary.Given));
        }
        [Test] public void OneUnderlineIsNotLearningAndC08ExperienceSurvivesSaveWithoutAFreeFormalCard()
        {
            var s=Home();Winter(s);Take(s,"family",GrowthOrdinary.StockUp);Spring(s);
            s.locationState.currentLocationId="location_school";Take(s,GrowthOrdinary.Practice,GrowthOrdinary.Given);Take(s,GrowthOrdinary.Practice,"later",false);
            Assert.False(GrowthOrdinary.HasC08(s.summerChallenge));Take(s,GrowthOrdinary.Practice,GrowthOrdinary.Given);
            Take(s,GrowthOrdinary.Practice,GrowthOrdinary.Goal,false);s=Reload(s);
            Assert.True(GrowthOrdinary.HasC08(s.summerChallenge));Assert.That(GrowthOrdinary.C08Source(s.summerChallenge),Does.Contain("图书馆"));
            Assert.That(s.deckState.masterDeck,Is.Empty);
            Assert.That(s.summerChallenge.springNote,Is.Null.Or.Empty);
            Assert.That(GrowthOrdinary.KnownWinter(s.summerChallenge)[0],Does.Contain("年货"));
        }
    }
}
