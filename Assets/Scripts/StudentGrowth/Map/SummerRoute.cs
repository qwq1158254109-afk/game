using System;
using UnityEngine;

namespace StudentGrowth
{
    // Narrow bridge: the ordinary map still owns E, doors, spawning, pause and saving.
    // A story beat cannot supply an arbitrary scene name or a command to the old campaign.
    internal static class SummerRoute
    {
        const string Street = "ParkMapScene", Store = "ShopMapScene", Study = "HomeStudyRoomScene";
        const string Bedroom = "HomeBedroomScene";
        const string Portraits = "StudentGrowth/Art/Portraits/";

        internal static string Chapter(GameSessionState s)
        {
            if (AutumnDayLife.Active(s)) return "六年级的上学日";
            if (GrowthOrdinary.Started(s)) return GrowthOrdinary.Heading(s);
            if (s?.summerStory?.day == 8) return "第一幕完";
            switch (SummerStory.Chapter(s))
            {
                case 1: return "飞进窗户的纸飞机";
                case 2: return "我们的暑假清单";
                case 3: return "长凳两头";
                default: return "写给十年后的自己";
            }
        }

        internal static bool Hillside(string destination) =>
            destination == "park_bike" || destination == SummerWorldLayout.WestBike || destination == "park_hill" || destination == "park_picnic";

        internal static string OnArrival(string entry, bool outside)
        {
            if (entry == SummerWorldLayout.SchoolReturn) return "老街 · 南巷口";
            if (entry == "summer_stall_entry") return "老街 · 小卖部门前";
            if (!outside) return "老街";
            if (entry == "summer_entry_bike") return "望城坡 · 铁皮车棚";
            if (entry == "summer_entry_picnic") return "望城坡 · 树下长廊";
            return "望城坡";
        }

        internal static bool Resolve(string destination, out string scene, out string entry, string previous = null)
        {
            switch (destination)
            {
                case "park":      scene = Street; entry = "park_entry"; return true;
                case "park_from_school": scene = Street; entry = SummerWorldLayout.SchoolReturn; return true;
                case "park_hill": scene = Street; entry = "summer_entry_hill"; return true;
                case SummerWorldLayout.WestBike:
                case "park_bike": scene = Street; entry = "summer_entry_bike"; return true;
                case "park_picnic": scene = Street; entry = "summer_entry_picnic"; return true;
                case "park_lane":
                    scene = Street;
                    entry = previous == SummerWorldLayout.WestBike ? "summer_lane_bike_west" : previous == "park_bike" ? "summer_lane_bike" :
                        previous == "park_picnic" ? "summer_lane_picnic" : "summer_lane_hill";
                    return true;
                case "park_stall": scene = Street; entry = "summer_stall_entry"; return true;
                case "park_shop": scene = Street; entry = "summer_shop_entry"; return true;
                case "shop":      scene = Store; entry = "shop_entry"; return true;
                case AutumnDayLife.ClassroomDest: scene=CampusSchoolWalk.Classroom;entry="school_from_corridor";return true;
                case AutumnDayLife.FieldDest: scene=CampusSchoolWalk.Field;entry=SchoolFieldLayout.ArrivalId;return true;
                case AutumnDayLife.ReturnHome: scene="HomeLivingRoomScene";entry="spawn_entry";return true;
                case "study":     scene = Study; entry = "spawn_from_living"; return true;
                case "bedroom":
                case SummerHomeOpening.WakeDestination: scene = Bedroom; entry = "spawn_from_living"; return true;
                case "home":      scene = "HomeLivingRoomScene"; entry = "spawn_entry"; return true;
                case "school":    scene = CampusFrontGate.SceneName; entry = CampusFrontGate.Arrival; return true;
                case GrowthWeekTable.HomeDest: case GrowthWeekTable.LibraryDest: case GrowthWeekTable.FieldDest:
                    scene=GrowthWeekTable.Scene(destination);entry=GrowthWeekTable.Spawn(destination);return true;
                case GrowthSchoolAfternoon.AutoLibrary: scene = CampusSchoolWalk.Library; entry = CampusSchoolWalk.LibraryArrival; return true;
                default:         scene = entry = null; return false;
            }
        }

        // The old computer interaction was centred on the study chair. It won the
        // E-key tie even when a player stood at the desk. Keep the actual chair and
        // collider in place; the book on the reading cushion is the deck shortcut.
        internal static void PrepareStudy(FullscreenMapSceneController map)
        {
            if (map.gameObject.scene.name != Study) return;
            var book = GameObject.Find("ReadingCushion");
            if (!book || book.scene != map.gameObject.scene || book.GetComponent<MapInteractionTarget>() != null) return;
            var target = book.AddComponent<MapInteractionTarget>();
            target.interactionId = "deck";
            target.displayName = "随身的牌";
            target.requireFacing = false;
            target.interactionRange = 1.6f;
            target.priority = 11;
        }

        internal static void Bind(FullscreenMapSceneController map)
        {
            SummerExplorationClock.Bind(map);
            var location = map.sessionState.locationState;
            location.currentLocationId = map.mapId;
            string familyGreeting = GrowthOrdinary.Started(map.sessionState) ? null : SummerStory.Arrived(map.sessionState.summerStory, map.mapId, SummerStory.HasPlane(map.sessionState));
            if (!string.IsNullOrEmpty(familyGreeting)) GameToastView.ShowStoryArrival(familyGreeting, map);
            if (!location.visitedLocationIds.Contains(map.mapId)) location.visitedLocationIds.Add(map.mapId);
            switch (map.gameObject.scene.name)
            {
                case Study: map.displayName = "书房"; break;
                case "HomeLivingRoomScene": map.displayName = "客厅"; break;
                case Bedroom: map.displayName = "卧室"; break;
                case "HomeKitchenScene": map.displayName = "厨房"; break;
                case Street: map.displayName = map.sessionState.summerStory.outdoor ? "望城坡" : "老街"; break;
                case Store: map.displayName = "小卖部"; break;
                case CampusFrontGate.SceneName: map.displayName = "校门"; break;
                case CampusSchoolWalk.Classroom: map.displayName = "教室"; break;
                case CampusSchoolWalk.Upper: map.displayName = "二楼"; break;
                case CampusSchoolWalk.Field: map.displayName = "操场"; break;
            }
            if (GrowthJunior.Active(map.sessionState) && CampusSchoolWalk.IsSchoolRoom(map.gameObject.scene.name)) map.displayName = "初中 · " + map.displayName;
            foreach (var t in map.interactionTargets)
            {
                if (t == null || t.GetComponent<RoomDoor>() != null) continue;
                if (GrowthOrdinary.Started(map.sessionState) && t.interactionId != null && t.interactionId.StartsWith("summer_", StringComparison.Ordinal) && !GrowthRelay.AutumnStreetStop(t.interactionId)) { t.enabled=false; continue; }
                if (t.interactionId == "shop_capsule_gacha" ||
                    (t.interactionId == "activity_home_computer_study" && map.gameObject.scene.name == Study))
                {
                    t.enabled = false;
                    continue;
                }
                if (t.interactionId != null && t.interactionId.StartsWith("summer_", StringComparison.Ordinal)) continue;
                if (t.interactionId == "action_shop_browse_goods")
                    t.interactionRange = Mathf.Max(t.interactionRange, 2.8f);
                t.promptText = Prompt(t);
                t.consumeTimeOnInteraction = false;
                t.unlimitedUses = true;
            }
        }

        internal static void Land(FullscreenMapSceneController map, RpgPlayerController player, string destination)
        {
            if (map == null || !SummerHomeOpening.IsActive(map.sessionState)) return;
            if (destination == GrowthWeekTable.HomeDest || destination == GrowthWeekTable.LibraryDest || destination == GrowthWeekTable.FieldDest) GrowthWeekTable.Land(map,destination);
            if(destination==AutumnDayLife.ClassroomDest) AutumnDailyMap.PlaceAtDesk(map,player);
            else if (destination == SummerHomeOpening.WakeDestination) SummerHomeOpening.PlaceAtBed(map, player);
            else if (map.gameObject.scene.name == Study) SummerHomeOpening.PlaceAtDesk(map, player);
            else if (map.gameObject.scene.name == CampusSchoolWalk.Field) player.SetFacingDirection(Vector2.down);
            else player.SetFacingDirection(Vector2.up);
            map.cameraController?.SnapToTarget();
            if (destination == GrowthSchoolAfternoon.AutoLibrary) GrowthSchoolAfternoon.CompleteLibraryArrival(map);
            map.RefreshHud();
            // The date is already on the timetable. Only the actual save result should trigger a toast.
        }

        // Never replace a different character's automatic slot. Capture only after the
        // scene transition has settled, so tomorrow's archive cannot reopen on yesterday's street.
        internal static void Checkpoint(GameSessionState state)
        {
            var app = GameApplicationRuntime.Instance;
            if (!app.UsesCampusSlots || !app.Lifetime.IsActive || app.SaveService.IsBusy ||
                app.SaveService.CommitUncertain || !SummerHomeOpening.IsActive(state)) return;
            var auto = app.SaveService.GetSlotSummaries()[0];
            if (auto.IsEmpty || (auto is SaveSlotSummary summary && summary.IsValid && summary.RunId == state.runId))
                app.RequestCampusCheckpoint(state);
        }

        static string Id(string target)
        {
            switch (target)
            {
                case "activity_home_desk_plan": return "desk";
                case "activity_home_family_dinner": return "family";
                case "activity_home_rest_early_sleep": return "rest";
                case "activity_home_computer_study": return "deck";
                case "action_shop_browse_goods": return "summer_counter";
                default: return target ?? "";
            }
        }

        internal static string Prompt(MapInteractionTarget target)
        {
            switch (Id(target.interactionId))
            {
                case "desk": return "按 E · 看看书桌";
                case "family": return "按 E · 和家里人说说话";
                case "rest": return "按 E · 床边休息";
                case "deck": return "按 E · 整理随身的六张牌";
                case "exit_home": return "按 E · 去老街";
                case "summer_counter": return "按 E · 看看冰柜";
                case "exit_shop": return "按 E · 回店门口";
                default: return string.IsNullOrEmpty(target.promptText) ? "按 E · " + target.displayName : target.promptText;
            }
        }

        internal static void Interact(FullscreenMapSceneController map, MapInteractionTarget target)
        {
            if (!map || target == null || !target.isActiveAndEnabled) return;
            string id = Id(target.interactionId);
            if (id == "rest" && (!map || !map.player || map.gameObject.scene.name != Bedroom ||
                target.gameObject.scene != map.gameObject.scene ||
                !target.TrySelectionDistance(map.player.position, Vector2.zero, out _))) return;
            if (AutumnDailyMap.IsSpot(id) && !AutumnDailyMap.Available(map,target)) return;
            if (GrowthOrdinary.IsSpecific(id) && !GrowthOrdinary.LiveTarget(map, target)) return;
            if (GrowthFarewell.IsTarget(id) && !GrowthFarewell.LiveTarget(map, target)) return;
            if (GrowthJunior.IsTarget(id) && !GrowthJunior.LiveTarget(map, target)) return;
            if (GrowthSchoolAfternoon.IsTarget(id) && !GrowthSchoolAfternoon.LiveTarget(map,target)) return;
            if (GrowthMeetWeek.IsTarget(id) && !GrowthMeetWeek.LiveTarget(map,target)) return;
            if (GrowthWeekTable.IsTarget(id) && !GrowthWeekTable.LiveTarget(map,target)) return;
            if (target.interactionId == CampusFrontGate.Exit || target.interactionId == SummerWorldLayout.SchoolWalk)
                WalkSchoolLane(map, target);
            else if (GrowthOrdinary.Started(map.sessionState) && (id == "exit_home" || id == "summer_home")) SummerWorldMap.Open(map);
            else if (GrowthRelay.IsFieldTarget(id) && (!map.player || map.gameObject.scene.name != CampusSchoolWalk.Field || target.gameObject.scene != map.gameObject.scene || !target.TrySelectionDistance(map.player.position, Vector2.zero, out _))) return;
            else if (map && map.gameObject.scene.name == Street && target.interactionId == "summer_home" &&
                SummerStory.NeighborAtCourtyard(map.sessionState?.summerStory) && map.player &&
                target.gameObject.scene == map.gameObject.scene && target.TrySelectionDistance(map.player.position, Vector2.zero, out _))
                Start(map, SummerStory.LetterRoad);
            else
                Start(map, id);
        }

        // This is a footpath between neighbours, not a second world-map selector.
        static void WalkSchoolLane(FullscreenMapSceneController map, MapInteractionTarget target)
        {
            if (!map || !map.player || target.gameObject.scene != map.gameObject.scene ||
                map.gameObject.scene != UnityEngine.SceneManagement.SceneManager.GetActiveScene() ||
                !SummerHomeOpening.IsActive(map.sessionState) || SummerWorldMap.IsOpen || GameplayInputGate.IsBlocked ||
                !target.TrySelectionDistance(map.player.position, Vector2.zero, out _)) return;
            var state = map.sessionState;
            if (!ReferenceEquals(state, UnityGameSaveSource.CurrentSession())) return;
            string origin = map.gameObject.scene.name;
            string destination;
            if (target.interactionId == SummerWorldLayout.SchoolWalk && origin == Street && !state.summerStory.outdoor)
                destination = "school";
            else if (target.interactionId == CampusFrontGate.Exit && origin == CampusFrontGate.SceneName)
                destination = "park_from_school";
            else return;
            string reason = DepartureIssue(state, destination);
            if (reason.Length != 0) { GameToastView.Show(reason); return; }
            SceneTransitionManager.Instance.VisitSummer(state, destination, false);
        }

        // Physical exits and map bookings must honour the same rules. No new time,
        // energy, stock, quest or chapter state is minted by crossing the scene boundary.
        internal static string TravelRestriction(GameSessionState state)
        {
            if (GrowthOrdinary.Started(state)) return string.Empty;
            var story = state.summerStory;
            if (SummerStory.UnfinishedMeal(story)) return "饭还没吃完，先从长廊出口说一声。";
            return !story.wentOut && state.locationState.currentLocationId == "location_home"
                ? "第一次出门，到客厅走院门。" : string.Empty;
        }

        internal static string DepartureIssue(GameSessionState state, string destination)
        {
            var app = GameApplicationRuntime.Instance;
            if (app.Backend.IsBusy || app.SaveService.IsBusy || app.SaveService.CommitUncertain ||
                SceneTransitionManager.HasActiveTransition || PauseMenuRuntime.BlocksGameplayNavigation ||
                AudioSettingsController.DisplayTransitionBlocked || state.BattleFlow.BlocksSave ||
                !string.IsNullOrEmpty(state.summerStory.pendingId)) return "稍等一下再出发。";
            string reason = TravelRestriction(state);
            if (reason.Length != 0) return reason;
            return Resolve(destination, out string scene, out _) && Application.CanStreamedLevelBeLoaded(scene)
                ? string.Empty : "这个地点暂时到不了。";
        }

        internal static void ReturnFrom(FullscreenMapSceneController map)
        {
            string scene = map.gameObject.scene.name;
            if (GrowthOrdinary.Started(map.sessionState) || CampusSchoolWalk.IsSchoolRoom(scene)) SummerWorldMap.Open(map);
            else if (scene == Street) Start(map, map.sessionState.summerStory.outdoor ? "summer_lane" : "summer_home");
            else Start(map, scene == Store ? "exit_shop" : "exit_home");
        }

        static void Start(FullscreenMapSceneController map, string id)
        {
            if (!map || !SummerHomeOpening.IsActive(map.sessionState) || SceneTransitionManager.HasActiveTransition ||
                PauseMenuRuntime.BlocksGameplayNavigation || GameplayInputGate.IsHeldByOthers(null)) return;
            var s = map.sessionState;
            if (GrowthWeekTable.Data(s)?.autoRunning==true)
            {
                GrowthWeekRunner.Interrupt(s,"你已接管地图。七天手账会保留执行位置。");
                Checkpoint(s);
            }
            if (!string.IsNullOrEmpty(s.summerStory.pendingId))
                id = s.summerStory.pendingId;
            else if (id == "exit_shop") { SceneTransitionManager.Instance.VisitSummer(s, "park_shop", false); return; }
            else if ((GrowthOrdinary.Started(s) || s.summerStory.day < 8) &&
                (id == SummerWorldLayout.OutsideCounter && map.gameObject.scene.name == Street && !s.summerStory.outdoor ||
                 id == "summer_counter" && map.gameObject.scene.name == Store))
            {
                if (!GrowthOrdinary.Started(s) && SummerStory.StoreClosed(s.summerStory)) GameToastView.Show(SummerStory.ShutterNote);
                else if (map.shopView) map.shopView.ShowSummerCounter(map);
                else GameToastView.Show("冰柜还没打开，等一会儿再试。");
                return;
            }
            else if (id == "deck")
            {
                SummerChallenge.OpenDeck(s, () => { if (map && ReferenceEquals(s, map.sessionState)) map.RefreshHud(); });
                return;
            }
            Present(map, s, id, "");
        }

        static void Present(FullscreenMapSceneController map, GameSessionState state, string id, string action, bool checkpointPending = false)
        {
            int before = state.summerStory.day;
            int progressBefore = GrowthRelay.CheckpointStamp(state);
            int plansBefore = GrowthSchoolAfternoon.Revision(state);
            int dailyBefore=AutumnDayLife.D(state)?.revision??0;
            int ballBefore=StreetBallPilot.Stamp(state);
            bool wasOutdoor = state.summerStory.outdoor;
            string oldEntry = state.summerStory.outdoorEntry;
            int heldBefore = SummerPossessions.Mask(state);
            var travel=AutumnDayTravel.Capture(state,action);
            var beat = SummerStory.Interact(state, id, action);
            GameToastView.StoryChanged(state, heldBefore);
            var t = state.summerStory;
            bool next = before != t.day;
            bool dailyChanged=dailyBefore!=(AutumnDayLife.D(state)?.revision??0);
            bool checkpointAtClose = dailyChanged || checkpointPending || next || action == "endCurtain" ||
                progressBefore != GrowthRelay.CheckpointStamp(state) || plansBefore != GrowthSchoolAfternoon.Revision(state) ||
                ballBefore!=StreetBallPilot.Stamp(state);
            SummerStory.SyncClock(state);
            if (beat.startWeekAuto)
            {
                GrowthWeekRunner.Start(state);
                if (string.IsNullOrEmpty(beat.destination))
                {
                    map.RefreshHud();return;
                }
            }
            if (!string.IsNullOrEmpty(beat.destination))
            {
                // Story rules can also be evaluated without a scene. In play, commit the
                // new district only once a real load request is accepted by Unity.
                t.outdoor = wasOutdoor;
                t.outdoorEntry = oldEntry;
                // Same bicycle event, two actual starting points. Preserve which lane to return to,
                // including after a save on the hillside; old "park_bike" saves retain their spawn.
                string destination=beat.destination;
                if(destination=="park_bike" && !wasOutdoor && map.player)
                {
                    Vector2 foot=SummerWorldLayout.Grid(map.player.position);
                    if((foot-SummerWorldLayout.ShedApproach).sqrMagnitude<=40*40)
                        destination=SummerWorldLayout.WestBike;
                }
                bool accepted=SceneTransitionManager.Instance.TryVisitSummer(state,destination, dailyChanged || next || plansBefore != GrowthSchoolAfternoon.Revision(state) || destination == GrowthSchoolAfternoon.AutoLibrary || destination == GrowthWeekTable.HomeDest || destination == GrowthWeekTable.LibraryDest || destination == GrowthWeekTable.FieldDest,travel);
                if(!accepted&&travel!=null){travel.Finish(false);map.RefreshHud();GameToastView.Show("这趟没走成，时间和书包都留在原处。");}
                return;
            }

            if(beat.streetBallResponse!=StreetBallResponse.None && map.TryGetComponent<SummerWorld>(out var ballWorld))
                ballWorld.ShowStreetBallResponse(beat.streetBallResponse);
            map.RefreshHud();
            if (beat.startWallPractice || beat.flipNotebook)
            {
                AutumnDailyMap.Open(map,beat.flipNotebook);if(checkpointAtClose) Checkpoint(state);return;
            }
            if (beat.openRelayBattle)
            {
                if (!GrowthRelayBattle.TryOpen(map,state,out string error)) GameToastView.Show(error??"暂时无法开始接力。");
                if (checkpointAtClose) Checkpoint(state);
                return;
            }
            if (beat.closeDialogue)
            {
                // A progress-making reply may offer a second choice before the player closes.
                if (checkpointAtClose) Checkpoint(state);
                return;
            }
            string run = GameApplicationRuntime.CurrentRuntimeSessionId;
            bool consumed = false;
            bool Current() => !consumed && map && map.gameObject.scene.isLoaded && ReferenceEquals(state, map.sessionState) &&
                run == GameApplicationRuntime.CurrentRuntimeSessionId && !SceneTransitionManager.HasActiveTransition;
            if (beat.spinWheel && map.TryGetComponent<SummerWorld>(out var world))
            {
                if (SummerShedWheel.TryShow(world.Spokes, result =>
                {
                    if (!Current() || t.day != 5 || t.rain != "bike" || !t.outdoor) return;
                    consumed = true;
                    Present(map, state, id, result);
                })) return;
                // A missing view must not silently award a win or strand input.
                GameToastView.Show("车轮慢下来了。靠近自行车还可以再试。");
                return;
            }
            if (!string.IsNullOrEmpty(beat.challengeId))
            {
                string origin = t.pendingId;
                SummerChallenge.Open(state, beat.challengeId, result =>
                {
                    if (!Current() || t.pendingId != origin || t.pendingChallenge != beat.challengeId) return;
                    consumed = true;
                    Present(map, state, origin, result);
                });
                return;
            }
            if (id == "desk" && action == "read" && beat.options.Length == 0)
            {
                GameToastView.Show(beat.text);
                return;
            }
            var choices = new EventChoiceData[Math.Max(1, beat.options.Length)];
            for (int i = 0; i < choices.Length; i++)
                choices[i] = new EventChoiceData { choiceText = i < beat.options.Length ? beat.options[i] : (beat.speaker == "日历" || beat.speaker == "作文本" ? "合上" : "继续") };
            bool paperPlane = id == "desk" && action == "airRecall";
            string speaker = paperPlane ? "我" : beat.speaker;
            Sprite portrait = null;
            if (speaker == "我")
            {
                speaker = CampusWeekIdentity.NameOf(state);
                portrait = Resources.Load<Sprite>(Portraits + "XiaomanDialogue");
            }
            else if (speaker == "妈妈") portrait = Resources.Load<Sprite>(Portraits + "MotherDialogue");
            else if (speaker == "小卖部大爷") portrait = Resources.Load<Sprite>(Portraits + "ShopOwnerElder");
            // The shared paper label has room for four ideographs. Keep full names
            // in the story, but never cut a sentence fragment out of a long speaker.
            switch (speaker)
            {
                case "举相机的女孩": speaker = "摄影女孩"; break;
                case "抱球的男孩": speaker = "抱球男孩"; break;
                case "画漫画的同学": speaker = "漫画同学"; break;
                case "小卖部大爷": speaker = "店主大爷"; break;
                case "坡顶小公园门口": speaker = "坡顶园门"; break;
                case "写给十年后的我": speaker = "信纸"; break;
                case "《难忘的暑假》": speaker = "作文纸"; break;
                case "选一句留下": speaker = "选一句"; break;
            }
            string heading = t.day == 8 && !GrowthOrdinary.Started(state) ? "难忘的暑假" : Chapter(state);
            // The tabletop vignette lives exactly as long as the indoor conversation.
            GameObject insert = null;
            bool neighborKitchen = t.outdoor && t.day == 5 && id == "summer_picnic" &&
                (beat.showNeighborKitchen || t.indoorMeal && !t.stormRoomVisited);
            if (neighborKitchen)
            {
                insert = new GameObject("Summer meal");
                insert.transform.SetParent(map.transform, false);
                SummerInterior.BuildMeal(insert.transform, t);
            }
            if (id == "summer_picnic" && action == "print" && map.TryGetComponent<SummerWorld>(out var album))
                insert = album.ShowPrint(t);
            void ClearInsert()
            {
                if (!insert) return;
                insert.SetActive(false);
                UnityEngine.Object.Destroy(insert);
            }
            MapEventChoiceView.Ensure().Open(heading, beat.text, choices, selected =>
            {
                ClearInsert();
                if (!Current()) return;
                consumed = true;
                int index = Array.IndexOf(choices, selected);
                if (index >= 0 && index < beat.choices.Length) Present(map, state, id, beat.choices[index], checkpointAtClose);
                else if (checkpointAtClose) Checkpoint(state);
            }, () =>
            {
                ClearInsert();
                if (Current() && checkpointAtClose) Checkpoint(state);
                consumed = true;
            }, neighborKitchen ? "隔壁女孩家" : map.displayName, speaker, portrait, paperPlane: paperPlane);
        }
    }
}
