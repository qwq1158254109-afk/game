using NUnit.Framework;
using StudentGrowth;
using UnityEngine;

namespace StudentGrowth.Tests
{
    /// <summary>
    /// 脚步音改走全局 SfxPlayer 池之后，玩家身上不再挂循环 AudioSource。
    /// 这里守两件事：① 不再自建 AudioSource（避免旧行为回归）② 没有素材时播放不抛异常。
    /// </summary>
    public class PlayerMovementAudioControllerTests
    {
        private GameObject playerObject;

        [SetUp]
        public void SetUp()
        {
            playerObject = new GameObject("PlayerMovementAudioControllerTests");
            playerObject.AddComponent<RpgPlayerController>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(playerObject);
        }

        [Test]
        public void DoesNotCreateItsOwnAudioSource()
        {
            playerObject.AddComponent<PlayerMovementAudioController>();

            AudioSource source = playerObject.GetComponent<AudioSource>();
            Assert.IsNull(source, "脚步音应由 SfxPlayer 池统一播放，玩家身上不应再挂 AudioSource");
        }

        [Test]
        public void StepPlaybackDoesNotThrowWhenClipsAreMissing()
        {
            Assert.DoesNotThrow(() => Sfx.World.Step(false));
            Assert.DoesNotThrow(() => Sfx.World.Step(true));
        }

        [Test]
        public void CampusEffectsAreShortAndPresent()
        {
            foreach (var name in new[] {
                "step_tile_0", "step_tile_1", "step_wood_0", "step_wood_1", "step_yard_0", "step_yard_1",
                "tap_0", "tap_1", "paper_0", "paper_1", "hold", "shut_book", "change", "latch", "shut_door" })
            {
                var clip = Resources.Load<AudioClip>("Audio/SFX/Campus/" + name);
                Assert.IsNotNull(clip, name);
                Assert.AreEqual(1, clip.channels, name);
                Assert.AreEqual(44100, clip.frequency, name);
                Assert.That(clip.length, Is.InRange(.07f, .30f), name);
            }
        }

        [Test]
        public void SoundVariationDoesNotAdvanceGameRandom()
        {
            var saved = Random.state;
            try
            {
                Random.InitState(20261214);
                float expected = Random.value;
                Random.InitState(20261214);
                Sfx.World.Step(false);
                Sfx.World.PageFlip();
                Sfx.Ui.Click();
                Sfx.PlayVaried(new[] { "Campus/tap_0", "Campus/tap_1" });
                Assert.AreEqual(expected, Random.value);
            }
            finally { Random.state = saved; }
        }
    }
}
