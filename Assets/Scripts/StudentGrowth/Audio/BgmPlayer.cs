using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace StudentGrowth
{
    [DisallowMultipleComponent]
    public sealed class BgmPlayer : MonoBehaviour
    {
        private const string Root = "Audio/BGM/";
        private const float DefaultFade = .9f;
        private static BgmPlayer instance;

        private sealed class Voice
        {
            public AudioSource Source;
            public AudioChannelSource Channel;
        }

        private Voice a, b, active;
        private Coroutine transition;
        private string requested;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            if (instance != null) return;
            var host = new GameObject("[Audio] BgmPlayer");
            DontDestroyOnLoad(host);
            instance = host.AddComponent<BgmPlayer>();
            instance.a = instance.MakeVoice("BgmA");
            instance.b = instance.MakeVoice("BgmB");
            // The game-flow object can be constructed after the first sceneLoaded notification.
            SceneManager.sceneLoaded += instance.FirstScene;
        }

        private void FirstScene(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Additive) return;
            SceneManager.sceneLoaded -= FirstScene;
            if (scene.name == "MainMenuScene") Play("menu");
            else if (scene.path.Contains("/Maps/")) Play("map");
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= FirstScene;
            if (instance == this) instance = null;
        }

        private Voice MakeVoice(string name)
        {
            var host = new GameObject(name);
            host.transform.SetParent(transform, false);
            var src = host.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = true;
            src.spatialBlend = 0f;
            var ch = host.AddComponent<AudioChannelSource>();
            ch.Configure(src, GameAudioChannel.Music, 1f);
            ch.SetEnvelope(0f);
            return new Voice { Source = src, Channel = ch };
        }

        public static void Play(string clipPath, float fade = DefaultFade)
        {
            var i = instance;
            if (i == null || string.IsNullOrEmpty(clipPath) || i.requested == clipPath) return;
            var clip = Resources.Load<AudioClip>(Root + clipPath);
            if (clip == null)
            {
                // There is no battle score yet: never leak exploration music into combat.
                if (clipPath == "battle") Stop(fade);
                return;
            }
            if (i.transition != null) i.StopCoroutine(i.transition);
            var dest = i.a.Source.clip == clip && i.a.Source.isPlaying ? i.a
                : i.b.Source.clip == clip && i.b.Source.isPlaying ? i.b
                : i.active == i.a ? i.b : i.a;
            if (dest.Source.clip != clip || !dest.Source.isPlaying)
            {
                dest.Source.Stop();
                dest.Channel.SetEnvelope(0f);
                dest.Source.clip = clip;
                dest.Source.Play();
            }
            i.active = dest; i.requested = clipPath;
            i.transition = i.StartCoroutine(i.Fade(dest, fade));
        }

        public static void Stop(float fade = DefaultFade)
        {
            var i = instance;
            if (i == null || i.requested == null) return;
            if (i.transition != null) i.StopCoroutine(i.transition);
            i.requested = null;
            i.transition = i.StartCoroutine(i.Fade(null, fade));
        }

        private IEnumerator Fade(Voice target, float duration)
        {
            float startA = a.Channel.Envelope, startB = b.Channel.Envelope;
            duration = Mathf.Max(.01f, duration);
            for (float t = 0; t < duration; t += Time.unscaledDeltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / duration);
                a.Channel.SetEnvelope(Mathf.Lerp(startA, target == a ? 1f : 0f, k));
                b.Channel.SetEnvelope(Mathf.Lerp(startB, target == b ? 1f : 0f, k));
                yield return null;
            }
            Finish(a, target == a); Finish(b, target == b);
            transition = null;
        }

        private static void Finish(Voice v, bool keep)
        {
            v.Channel.SetEnvelope(keep ? 1f : 0f);
            if (!keep) v.Source.Stop();
        }
    }
}

