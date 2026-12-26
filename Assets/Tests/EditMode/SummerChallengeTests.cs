using Newtonsoft.Json;
using NUnit.Framework;
using R = StudentGrowth.SummerChallengeRules;

namespace StudentGrowth.Tests
{
    public sealed class SummerChallengeTests
    {
        private static SummerChallengeState Reload(SummerChallengeState s)
            => JsonConvert.DeserializeObject<SummerChallengeState>(JsonConvert.SerializeObject(s),
                new JsonSerializerSettings { ObjectCreationHandling = ObjectCreationHandling.Replace });

        private static void Play(SummerChallengeState s, SummerChallengeTable b, string id, string target)
        {
            Assert.IsTrue(R.Preview(b, id), id + " unavailable");
            Assert.IsTrue(R.Apply(s, b, target), id + " → " + target);
        }

        [Test]
        public void EquipmentIsNotMemoryOrAFreeSeventhCard()
        {
            for (int mode = 0; mode < 3; mode++)
            {
                var s = new SummerChallengeState();
                if (mode != 0) Assert.IsTrue(R.Learn(s, "trial", "左翼压低，两次都在同一条缝。"));
                if (mode == 2) Assert.IsTrue(R.Equip(s, 5, "trial"));
                Assert.IsTrue(R.Begin(s, "map"));
                var b = s.map;
                Play(s, b, "feature", "shop");
                Play(s, b, "order", "arrow");
                Assert.IsTrue(b.wrongArrow && b.wrongLandmark);
                Assert.IsTrue(R.Cross(b, "arrow"));
                Assert.IsFalse(R.Cross(b, "landmark"));
                Assert.IsTrue(R.Next(b));
                Assert.AreEqual(3, b.focus);
                Assert.IsFalse(R.Begin(s, "map"));
                Assert.IsFalse(R.Preview(b, "feature"));
                if (mode == 1) Assert.IsTrue(R.Equip(s, 5, "trial")); // next table only
                s = Reload(s); b = s.map;
                Assert.AreEqual(6, b.hand.Count);
                Assert.AreEqual(2, b.round);
                Assert.IsTrue(b.crossedArrow && b.wrongLandmark);
                Assert.AreEqual(mode == 2, R.Preview(b, "trial"));
                Assert.IsFalse(R.Apply(s, b, "blue"));
                Play(s, b, mode == 2 ? "trial" : "recheck", "tower");
                Assert.AreEqual(mode == 2 ? 2 : 1, b.focus);
                Assert.AreEqual(mode == 2, R.Preview(b, "blue"));
                Play(s, b, mode == 2 ? "blue" : "clap", mode == 2 ? "blue" : "clap");
                Assert.AreEqual("tower", b.guide);
                Assert.IsTrue(b.resolved && !b.given);
                s = Reload(s); b = s.map;
                Assert.IsTrue(R.HandOver(b));
                Assert.IsFalse(R.HandOver(Reload(s).map));
                Assert.IsFalse(R.Pickup(b, "map"));
            }
        }

        [Test]
        public void RevisedPromisesRequireAcceptanceAndRetainCost()
        {
            foreach (var reply in new[] { "decline", "accept", "reverse" })
            {
                var s = new SummerChallengeState();
                R.Begin(s, "map");
                bool reverse = reply == "reverse";
                string first = reverse ? "clap" : "blue", other = reverse ? "blue" : "clap";
                Play(s, s.map, first, first);
                Assert.IsTrue(R.Preview(s.map, other));
                s = Reload(s);
                var b = s.map;
                Assert.AreEqual(first, b.meeting);
                Assert.AreEqual(other, b.pending);
                Assert.AreEqual(reverse ? 2 : 1, b.focus);
                if (reply == "decline") R.Decline(b);
                else Assert.IsTrue(R.Apply(s, b, other));
                Assert.AreEqual(reply == "decline" ? 1 : 0, b.focus);
                Assert.AreEqual(reply == "decline" ? 1 : 2, b.used.Count);
                Assert.AreEqual(reply == "accept", b.crossedBlue);
                Assert.AreEqual(reply == "accept" ? "clap" : "blue", b.meeting);
                Assert.IsTrue(R.Next(b));
                Play(s, b, "feature", "tower");
                Assert.AreEqual(1, b.focus);
                Assert.IsFalse(R.Preview(b, "clap"));
                Assert.IsFalse(R.Next(b));
                Assert.IsTrue(R.HandOver(b));
            }
        }

        [Test]
        public void VisibilityAndNoiseChangePlay()
        {
            var s = new SummerChallengeState();
            R.Begin(s, "map_shop");
            Assert.IsFalse(R.Preview(s.map, "clap"));
            Play(s, s.map, "order", "arrow");
            Play(s, s.map, "blue", "blue");
            Assert.IsTrue(s.map.resolved);
            Assert.AreEqual(1, s.map.round);
            s = new SummerChallengeState();
            R.Begin(s, "map_gallery");
            Assert.IsFalse(R.Preview(s.map, "blue"));
            Play(s, s.map, "reverse", "arrow");
            Assert.IsFalse(R.Preview(s.map, "order"));
            Play(s, s.map, "clap", "clap");
            Assert.IsTrue(s.map.resolved);
            Assert.AreEqual(0, s.map.focus);
            Assert.AreEqual(3, s.map.used.Count);
            Assert.AreEqual("arrow", s.map.guide);
            Assert.AreEqual("other", s.map.arrow);
        }

        [Test]
        public void TwoGoodDraftsLeaveOnlyOneInkStroke()
        {
            foreach (string guide in new[] { "tower", "arrow" })
            {
                var s = new SummerChallengeState();
                Assert.IsTrue(R.Begin(s, "map_shop"));
                Play(s, s.map, "feature", "tower");
                Play(s, s.map, "order", "arrow");
                Assert.IsTrue(R.Next(s.map));
                Play(s, s.map, "blue", "blue");
                Assert.IsTrue(R.NeedsGuide(s.map));
                Assert.IsFalse(R.HandOver(s.map));
                Assert.IsFalse(R.Seal(s.map, "shop"));
                Assert.IsTrue(R.Seal(s.map, guide));
                Assert.IsFalse(R.Seal(s.map, "arrow"));
                Assert.AreEqual(guide, s.map.guide);
            }
        }

        [Test]
        public void FailureOrMissingCardsCanOnlyArrangeAnActualPickup()
        {
            var s = new SummerChallengeState();
            s.equipped[0] = "unknown";
            Assert.IsFalse(R.Begin(s, "map"));
            Assert.AreEqual("unknown", s.equipped[0]);
            Assert.IsTrue(R.Pickup(s.map, "map"));
            Assert.IsFalse(s.map.given || s.map.resolved);
            Assert.IsFalse(R.Begin(s, "map"));
            s = new SummerChallengeState();
            R.Begin(s, "map_noisy");
            Play(s, s.map, "feature", "shop");
            Play(s, s.map, "order", "arrow");
            R.Cross(s.map, "arrow");
            R.Next(s.map);
            Play(s, s.map, "recheck", "tower");
            Assert.IsFalse(R.Preview(s.map, "clap"));
            Assert.IsFalse(R.Preview(s.map, "blue"));
            Assert.IsTrue(R.Next(s.map));
            Assert.IsTrue(s.map.exhausted);
            Assert.IsFalse(R.HandOver(s.map));
            Assert.IsTrue(R.Pickup(s.map, "map_noisy"));
            Assert.AreEqual("pickup", s.map.meeting);
            Assert.IsFalse(s.map.resolved || s.map.given);
        }

        [Test]
        public void TheSameTrialWorksOnPaperWithoutReissuingIt()
        {
            var s = new SummerChallengeState();
            Assert.IsTrue(R.Learn(s, "trial", "飞机"));
            Assert.IsFalse(R.Learn(s, "trial", "不覆盖"));
            Assert.AreEqual("飞机", s.learned[0].source);
            R.Learn(s, "split", "纸条");
            R.Equip(s, 2, "trial");
            R.Equip(s, 3, "split");
            Assert.IsFalse(R.Equip(s, 1, "split"));
            Assert.IsFalse(R.Begin(s, "map"));
            Assert.IsTrue(R.Begin(s, "strips"));
            var b = s.strips;
            Assert.IsFalse(R.Preview(b, "recheck"));
            Play(s, b, "split", "split");
            Play(s, b, "feature", "match");
            R.Next(b);
            Play(s, b, "trial", "gap");
            Assert.IsFalse(b.resolved);
            Play(s, b, "recheck", "seam");
            Assert.IsTrue(b.resolved);
            Assert.IsTrue(s.learned[0].usedOnStrips);
            Assert.IsFalse(s.learned[0].usedOnMap);
            s = new SummerChallengeState();
            R.Begin(s, "strips");
            Play(s, s.strips, "reverse", "edge");
            Assert.IsTrue(s.strips.resolved);
            Assert.AreEqual(1, s.strips.focus);
        }

        [Test]
        public void RainRequiresBothThePartnerAndTheEquippedMethod()
        {
            foreach (string mode in new[] { "absent", "notCarried", "together" })
            {
                var s = new SummerChallengeState();
                R.Learn(s, "team", "一起装袋");
                if (mode != "notCarried") R.Equip(s, 5, "team");
                Assert.IsTrue(R.Begin(s, mode == "absent" ? "rain" : "rain_team"));
                Assert.IsFalse(R.Next(s.rain));
                if (mode == "together")
                {
                    Play(s, s.rain, "team", "both");
                    Assert.IsFalse(R.SaveByHand(s.rain, "comic"));
                    Assert.AreEqual("both", s.rain.rainSaved);
                }
                else
                {
                    Assert.IsFalse(R.Preview(s.rain, "team"));
                    Assert.IsTrue(R.SaveByHand(s.rain, "comic"));
                    Assert.IsFalse(R.SaveByHand(s.rain, "package"));
                    Assert.AreEqual("comic", s.rain.rainSaved);
                }
            }
        }
        [Test]
        public void OnlyTheFinalMarkCanGuideFromASecondDirection()
        {
            foreach (bool tower in new[] { true, false })
            {
                var s = new SummerChallengeState();
                R.Begin(s, "map");
                Play(s, s.map, "blue", "blue");
                R.Next(s.map);
                Play(s, s.map, tower ? "feature" : "reverse", tower ? "tower" : "arrow");
                Assert.AreEqual(tower, R.CanRead(s.map, "map_shop"));
                Assert.AreEqual(!tower, R.CanRead(s.map, "map_gallery"));
                Assert.AreEqual("blue", s.map.meeting);
                Assert.IsFalse(s.map.given);
                Assert.IsTrue(R.HandOver(s.map));
            }
        }

        [Test]
        public void InvalidEquipmentDoesNotForceWetItemsOrGrantActions()
        {
            var s = new SummerChallengeState();
            s.equipped.Clear();
            Assert.IsFalse(R.Begin(s, "rain_team"));
            Assert.IsTrue(R.SaveByHand(s.rain, "package", "rain_team"));
            Assert.IsFalse(R.SaveByHand(s.rain, "comic", "rain_team"));
            Assert.IsFalse(s.rain.used.Contains("team"));
        }
    }
}
