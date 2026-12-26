using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using System.Reflection;
using System.Collections.Generic;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace StudentGrowth.Tests
{
    public sealed class SummerAudioJourneyTests
    {
        [UnityTest]
        public IEnumerator TitleSettingsAndNewGameUseOnePersistentMusicPlayer()
        {
            if (!Application.isBatchMode) Assert.Ignore("Uses isolated batch saves, not player saves.");
            yield return SceneManager.LoadSceneAsync(GameApplicationRuntime.MainMenuPath, LoadSceneMode.Single);
            var app = GameApplicationRuntime.Instance;
            StringAssert.Contains("PauseBatchTests", app.SaveDirectory);
            yield return Ready(() => GameObject.Find("DeskTitleLayout") != null);
            var players = Object.FindObjectsByType<BgmPlayer>();
            Assert.That(players.Length, Is.EqualTo(1));
            var voices = players[0].GetComponentsInChildren<AudioSource>();
            Assert.That(voices.Length, Is.EqualTo(2));
            yield return Ready(() => voices.Any(v => v.clip && v.clip.name == "menu" && v.GetComponent<AudioChannelSource>().Envelope >= .99f));
            var title = voices.Single(v => v.clip && v.clip.name == "menu");
            Assert.IsTrue(title.loop);
            var settingsButton = GameObject.Find("DeskTitleSettings").GetComponent<Button>();
            var sfx = Object.FindAnyObjectByType<SfxPlayer>();
            var cursorField = typeof(SfxPlayer).GetField("cursor", BindingFlags.Instance | BindingFlags.NonPublic);
            var cacheField = typeof(SfxPlayer).GetField("cache", BindingFlags.Instance | BindingFlags.NonPublic);
            var cache = (Dictionary<string, AudioClip>)cacheField.GetValue(sfx);
            int before = (int)cursorField.GetValue(sfx);
            var click = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
            ExecuteEvents.Execute(settingsButton.gameObject, click, ExecuteEvents.pointerClickHandler);
            yield return null;
            Assert.AreEqual((before + 1) % sfx.GetComponentsInChildren<AudioSource>().Length, (int)cursorField.GetValue(sfx),
                "A semantic button click must not stack with its generic click.");
            Assert.True(cache.TryGetValue("UI/TitleDesk/title_paper", out var paper) && paper != null);
            yield return null;
            Assert.That(app.Coordinator.State, Is.EqualTo(PauseMenuState.Settings));
            Assert.AreEqual("menu", title.clip.name);
            SettingsMenuController.Instance.Close();
            yield return Ready(() => app.Coordinator.State == PauseMenuState.Title);
            GameObject.Find("CampusWeekEntry").GetComponent<Button>().onClick.Invoke();
            yield return Ready(() => GameObject.Find("CampusWeekPlayerName") != null);
            GameObject.Find("CampusWeekPlayerName").GetComponent<InputField>().text = "小满";
            GameObject.Find("CampusWeekStart").GetComponent<Button>().onClick.Invoke();
            yield return Ready(() => SceneManager.GetActiveScene().name == "HomeStudyRoomScene");
            yield return Ready(() => voices.Any(v => v.clip && v.clip.name == "map" && v.GetComponent<AudioChannelSource>().Envelope >= .99f));
            Assert.That(Object.FindObjectsByType<BgmPlayer>().Single(), Is.SameAs(players[0]));
            yield return Ready(() => title.GetComponent<AudioChannelSource>().Envelope == 0f);
            Assert.AreEqual(0f, title.GetComponent<AudioChannelSource>().Envelope, .001f);
            var map = voices.Single(v => v.clip && v.clip.name == "map");
            Assert.IsTrue(map.loop);
        }

        private static IEnumerator Ready(System.Func<bool> condition)
        {
            float until = Time.realtimeSinceStartup + 22;
            while (!condition() && Time.realtimeSinceStartup < until) yield return null;
            Assert.IsTrue(condition(), "Expected scene/audio/UI state timed out.");
        }
    }
}

