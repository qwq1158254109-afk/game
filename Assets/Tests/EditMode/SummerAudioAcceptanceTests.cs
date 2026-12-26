using System;
using NUnit.Framework;
using StudentGrowth;
using UnityEngine;

namespace StudentGrowth.Tests
{
    public sealed class SummerAudioAcceptanceTests
    {
        private sealed class Gain : IAudioSettingsProvider
        {
            public float master = 1, music = 1;
            public event Action<GameAudioChannel, float> VolumeChanged;
            public float GetVolume(GameAudioChannel channel) =>
                channel == GameAudioChannel.Master ? master : master * music;
            public void Set(float master, float music)
            {
                this.master = master; this.music = music;
                VolumeChanged?.Invoke(GameAudioChannel.Music, music);
            }
        }

        [Test]
        public void FadeCannotUnmuteOrOverrideNewSliders()
        {
            var go = new GameObject("EnvelopeTest");
            try
            {
                var src = go.AddComponent<AudioSource>();
                var channel = go.AddComponent<AudioChannelSource>();
                var gain = new Gain();
                channel.Configure(src, GameAudioChannel.Music, .8f, gain);
                channel.SetEnvelope(.5f); Assert.That(src.volume, Is.EqualTo(.4f).Within(.0001f));
                gain.Set(0f, 1f); channel.SetEnvelope(.98f); Assert.That(src.volume, Is.Zero);
                gain.Set(.5f, .4f); Assert.That(src.volume, Is.EqualTo(.1568f).Within(.0001f));
                channel.SetEnvelope(1); Assert.That(src.volume, Is.EqualTo(.16f).Within(.0001f));
            } finally { UnityEngine.Object.DestroyImmediate(go); }
        }

        [TestCase("BGM/menu", 2, 1365334)] [TestCase("BGM/map", 2, 1365334)]
        [TestCase("SFX/Campus/focus", 1, 2336)] [TestCase("SFX/Campus/tap_0", 1, 3136)]
        [TestCase("SFX/Campus/tap_1", 1, 3328)] [TestCase("SFX/Campus/change", 1, 8960)]
        [TestCase("SFX/Campus/hold", 1, 4288)] [TestCase("SFX/UI/TitleDesk/title_confirm", 1, 6880)]
        [TestCase("SFX/UI/TitleDesk/title_back", 1, 5440)] [TestCase("SFX/UI/TitleDesk/title_paper", 1, 4640)]
        public void ReleaseResourcesAreOriginalPcmAndLoadAtRuntimePaths(string path, int channels, int samples)
        {
            var clip = Resources.Load<AudioClip>("Audio/" + path);
            Assert.That(clip, Is.Not.Null, path);
            Assert.That(clip.channels, Is.EqualTo(channels), path);
            Assert.That(clip.frequency, Is.EqualTo(32000), path);
            Assert.That(clip.samples, Is.EqualTo(samples), path);
        }
    }
}

