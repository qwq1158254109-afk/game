using System.Linq;
using NUnit.Framework;
namespace StudentGrowth.Tests
{
    public sealed class SummerPossessionsTests
    {
        GameSessionState s;
        [SetUp] public void Begin(){s=new GameSessionState();s.SetStoryFlag("summer_home_opening_v1");}
        string[] Keys()=>SummerPossessions.Held(s).Select(e=>e.Key).ToArray();
        [Test] public void RealPaperPlaneHeldOnlyAfterTakingAndBeforeReturning()
        {
            SummerStory.Interact(s,"desk"); CollectionAssert.IsEmpty(Keys());
            SummerStory.Interact(s,"desk","read"); CollectionAssert.AreEqual(new[]{"summer_plane"},Keys());
            SummerStory.Interact(s,"desk","toss"); CollectionAssert.IsEmpty(Keys());
        }
        [Test] public void SeeingLookingAndEatingAreNotPossessions()
        {
            var t=s.summerStory;
            t.noticedButton=t.gotShot=t.sawPrint=t.sawClassPicture=t.oldPhotoSeen=t.madeBookmark=true;
            t.iceDay=1;
            CollectionAssert.IsEmpty(Keys());
            t.receivedTruckPrint=t.collectedButton=t.photoGiven=true;
            CollectionAssert.AreEquivalent(new[]{"summer_truck_print","summer_brass_snap","summer_group_print"},Keys());
            t.buttonReturned=true; Assert.False(Keys().Contains("summer_brass_snap"));
        }
        [Test] public void OnlyCarriedLettersAndMapsAppear()
        {
            var t=s.summerStory;t.hadMap=true;t.letterWhere="mine";
            CollectionAssert.AreEquivalent(new[]{"summer_letter","summer_map_paper"},Keys());
            t.paperGiven=true;t.letterWhere="drawer";CollectionAssert.IsEmpty(Keys());
        }
        [Test] public void AllKeysHaveDifferentIconsAndNoMutation()
        {
            var t=s.summerStory;t.foundEraser=t.collectedButton=t.hadMap=t.receivedTruckPrint=t.photoGiven=true;
            t.letterWhere="mine";s.SetStoryFlag("summer_home_opening_plane_read");
            var held=SummerPossessions.Held(s).ToArray();
            Assert.AreEqual(7,held.Length);Assert.AreEqual(7,held.Select(x=>x.Icon).Distinct().Count());
            Assert.IsTrue(held.All(x=>x.Icon!=null && x.Count==1));Assert.That(s.itemInventory.ownedItems,Is.Empty);
            Assert.That(SummerPossessions.Held(new GameSessionState()),Is.Empty);
        }
    }
}
