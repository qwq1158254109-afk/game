using UnityEngine;
using UnityEngine.SceneManagement;

namespace StudentGrowth
{
    // The same stage map as the old campaign, opened over the current room.
    // Closing it never creates, loads or serializes another player/session.
    internal static class SummerWorldMap
    {
        private const string Resource = "StudentGrowth/UI/StageHubTravelAssets";
        private static StageHubSelectionController active;
        internal static bool IsOpen => active != null && active.isActiveAndEnabled;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => active = null;

        internal static bool TryClose()
        {
            if (!IsOpen) return false;
            var view = active;
            active = null;
            view.CloseTravel(true);
            return true;
        }

        internal static void Open(FullscreenMapSceneController origin)
        {
            var s = origin ? origin.sessionState : null;
            if (!origin || origin.gameObject.scene != SceneManager.GetActiveScene() ||
                !SummerHomeOpening.IsActive(s) || IsOpen || GameplayInputGate.IsBlocked ||
                SceneTransitionManager.HasActiveTransition || PauseMenuRuntime.BlocksGameplayNavigation ||
                AudioSettingsController.DisplayTransitionBlocked || s.BattleFlow.BlocksSave ||
                !string.IsNullOrEmpty(s.summerStory.pendingId)) return;
            var assets = Resources.Load<StageHubTravelAssets>(Resource);
            if (!assets || !assets.SelectionCanvas)
            {
                GameToastView.Show("小城地图暂时打不开。");
                return;
            }

            var view = Object.Instantiate(assets.SelectionCanvas);
            active = view;
            view.OpenTravel(s, CreateEntries(s), locationId =>
            {
                if (active != view || !origin || !ReferenceEquals(s, origin.sessionState) ||
                    !ReferenceEquals(s, UnityGameSaveSource.CurrentSession())) return;
                string destination = Destination(locationId);
                string reason = SummerRoute.DepartureIssue(s, destination);
                if (reason.Length != 0)
                {
                    view.locationInfoView?.SetResultMessage(reason);
                    return;
                }
                view.CloseTravel(true);
                active = null;
                SceneTransitionManager.Instance.VisitSummer(s, destination, false);
            });
        }

        private static string Destination(string location)
        {
            switch (location)
            {
                case "location_home": return "home";
                case CampusSchoolWalk.SchoolId: return "school";
                case "location_park": return "park";
                case "location_shop": return "park_stall";
                default: return null;
            }
        }

        private static StageMapLocationEntry[] CreateEntries(GameSessionState state)
        {
            var season = GrowthOrdinary.Started(state);
            string restriction = SummerRoute.TravelRestriction(state);
            StageMapLocationEntry Make(string id, string name, string description)
            {
                bool exists = SummerRoute.Resolve(Destination(id), out string scene, out _) &&
                    Application.CanStreamedLevelBeLoaded(scene);
                bool available = exists && (restriction.Length == 0 || state.locationState.currentLocationId == id);
                return new StageMapLocationEntry
                {
                    locationId = id, displayName = name, description = description, sceneName = scene,
                    defaultStatus = available ? StageMapLocationStatus.Unlocked : StageMapLocationStatus.Locked,
                    lockedReason = exists ? restriction : "这个地点暂时到不了。"
                };
            }

            return new[]
            {
                Make("location_home", "家里", GrowthFarewell.Active(state) ? "回家后去卧室，床头日历可以翻到搬家日或之后。" : GrowthOrdinary.InWinter(state) ? "回客厅听听电话；卧室的床头日历可以收起寒假。" : "先到客厅，再走进书房、卧室或厨房。"),
                Make(CampusSchoolWalk.SchoolId, GrowthJunior.Active(state) ? "初中" : "学校", GrowthJunior.Active(state) ? "到新校门后，在右侧报到牌决定自己认路还是跟队进楼。" : GrowthFarewell.Active(state) ? "毕业照安排在进校门右手边。" : GrowthOrdinary.InSpring(state) ? "进教学楼左门到教室；也可以从校门左翼去图书馆的阅读桌。" : "从校门进。图书馆在左翼；教学楼连着教室、社团和操场。"),
                Make("location_shop", "小卖部", season ? "到老街柜台买些零嘴，再顺南巷去学校。" : "到老街左手边的冰柜前买东西，门口可以问大爷送货车往哪儿走。"),
                Make("location_park", "老街", GrowthJunior.Active(state) ? "从南巷走可以到初中校门；老院门在路边。" : GrowthFarewell.Active(state) ? "南端院门旁是隔壁家的纸箱；冲印好的照片可以到街西领取。" : season ? "小卖部柜台在街西，沿南巷能步行到校门。" : "沿街去空地、望城坡；南巷路口的校门牌通往学校。")
            };
        }
    }
}
