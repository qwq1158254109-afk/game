using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace StudentGrowth.Tests
{
    public sealed class DeskTitlePlayModeTests
    {
        [UnityTest]
        public IEnumerator MainMenuHasFourLiveEntries()
        {
            if (!Application.isBatchMode) Assert.Ignore("Uses isolated batch save repositories.");
            yield return SceneManager.LoadSceneAsync(GameApplicationRuntime.MainMenuPath, LoadSceneMode.Single);
            var app = GameApplicationRuntime.Instance;
            StringAssert.Contains("PauseBatchTests", app.SaveDirectory);
            for (int i = 0; i < 90 && GameObject.Find("DeskTitleLayout") == null; i++) yield return null;
            yield return null;
            var stage = GameObject.Find("DeskTitleLayout");
            Assert.NotNull(stage);
            var buttons = stage.GetComponentsInChildren<Button>();
            Assert.That(buttons.Select(b => b.transform.Find("Caption").GetComponent<Text>().text),
                Is.EqualTo(new[] { "开始游戏", "继续游戏", "设置", "退出游戏" }));
            Assert.That(buttons.All(b => ((RectTransform)b.transform).anchoredPosition.x == 150f), Is.True);
            Assert.That(stage.transform.Find("ApprovedDeskCover").GetComponent<RawImage>().texture.width, Is.EqualTo(1672));
            foreach (var name in new[] { "paper", "confirm", "back" })
                Assert.NotNull(Resources.Load<AudioClip>("Audio/SFX/UI/TitleDesk/title_" + name));

            var classic = app.TitleLatest(false, out _);
            var campus = app.TitleLatest(true, out _);
            Assert.That(buttons[1].interactable, Is.EqualTo(classic != null || campus != null));
            buttons[2].onClick.Invoke();
            Assert.That(app.Coordinator.State, Is.EqualTo(PauseMenuState.Settings));
            SettingsMenuController.Instance.Close();
            for (int i = 0; i < 90 && app.Coordinator.State != PauseMenuState.Title; i++) yield return null;
            Assert.That(app.Coordinator.State, Is.EqualTo(PauseMenuState.Title));
            yield return null;
            buttons[3].onClick.Invoke();
            Assert.That(app.Coordinator.Confirmation, Is.EqualTo(PauseConfirmation.Quit));
            Assert.That(buttons[0].IsInteractable(), Is.False);
            app.Coordinator.Back();
            Assert.That(app.Coordinator.Confirmation, Is.EqualTo(PauseConfirmation.None));
            Assert.That(buttons[0].IsInteractable(), Is.True);
            Assert.That(Camera.allCameras.Any(c => c.isActiveAndEnabled && c.targetDisplay == 0 && c.targetTexture == null), Is.True);
            var backdrop = GameObject.Find("TitleBackdropCamera");
            if (backdrop != null)
            {
                Assert.AreEqual(0, backdrop.GetComponent<Camera>().cullingMask);
                Assert.IsNull(backdrop.GetComponent<AudioListener>());
            }
            Assert.That(Object.FindObjectsByType<AudioListener>().Count(l => l.isActiveAndEnabled), Is.LessThanOrEqualTo(1));

            yield return CampusWeekV2EndToEndPlayModeTests.Press("CampusWeekEntry");
            var input = GameObject.Find("CampusWeekPlayerName").GetComponent<InputField>();
            Assert.IsFalse(buttons[0].IsInteractable());
            Assert.IsNull(GameObject.Find("CampusWeekContinue"));
            Assert.IsNull(GameObject.Find("TitleClassicLoad"));
            Assert.IsTrue(stage.transform.Find("ApprovedDeskCover").gameObject.activeInHierarchy);
            Assert.AreEqual(0f, stage.transform.Find("DeskTitleActions").GetComponent<CanvasGroup>().alpha);
            if (app.CanStartCampusGame)
            {
                input.text = "<>";
                input.onSubmit.Invoke(input.text);
                Assert.IsFalse(app.Lifetime.IsActive, "An invalid name must never create a run.");
                input.text = "林知夏";
                Assert.IsTrue(GameObject.Find("CampusWeekStart").GetComponent<Button>().IsInteractable());
                CampusWeekV2EndToEndPlayModeTests.AssertHit(GameObject.Find("CampusWeekStart").GetComponent<Button>());
            }
            yield return CaptureTitle("desk-nameplate");
            yield return CampusWeekV2EndToEndPlayModeTests.Press("CampusWeekArchives");
            Assert.IsNull(GameObject.Find("CampusWeekPlayerName"));
            Assert.NotNull(GameObject.Find("TitleClassicStart"));
            Assert.NotNull(GameObject.Find("TitleClassicLoad"));
            Assert.NotNull(GameObject.Find("CampusWeekLoad"));
            Assert.That(GameObject.Find("CampusWeekContinue").GetComponent<Button>().interactable, Is.EqualTo(campus != null));
            yield return CampusWeekV2EndToEndPlayModeTests.Press("CampusWeekArchiveBack");
            if (app.CanStartCampusGame) Assert.AreEqual("林知夏", input.text, "Returning to the nameplate kept the draft.");
            yield return CampusWeekV2EndToEndPlayModeTests.Press("CampusWeekBack");
            Assert.IsTrue(buttons[0].IsInteractable());
            Assert.AreEqual(1f, stage.transform.Find("DeskTitleActions").GetComponent<CanvasGroup>().alpha);
            Assert.That(GameObject.Find("CampusWeekPlayerName"), Is.Null);
            Assert.That(app.TitleLatest(false, out _)?.Revision, Is.EqualTo(classic?.Revision));
            Assert.That(app.TitleLatest(true, out _)?.Revision, Is.EqualTo(campus?.Revision));

            yield return CaptureTitle("desk-title");
        }

        private static IEnumerator CaptureTitle(string label)
        {
            var output = Environment.GetEnvironmentVariable("STUDENTGROWTH_DESK_TITLE_CAPTURE");
            if (!string.IsNullOrEmpty(output) && SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
            {
                StringAssert.StartsWith(Path.GetFullPath("Logs") + Path.DirectorySeparatorChar, Path.GetFullPath(output));
                Directory.CreateDirectory(output);
                var capture = typeof(CampusWeekPresentationCapturePlayModeTests)
                    .GetMethod("Capture", BindingFlags.NonPublic | BindingFlags.Static);
                yield return (IEnumerator)capture.Invoke(null, new object[] { output, label });
            }
        }
    }
}
