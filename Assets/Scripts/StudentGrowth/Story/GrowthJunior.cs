using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace StudentGrowth
{
    internal static class GrowthJunior
    {
        internal const string Season="S05", FirstRouteSource="S05/junior-first-route",
            Gate="growth_junior_roster", Floor="growth_junior_floor", Class="growth_junior_class_sign", EmptyDoor="growth_junior_empty_door";
        internal const string Preview="growthJuniorPreview", Enter="growthJuniorEnter", Own="growthOwnRoute", Group="growthFollowPupils",
            ReadFloor="growthReadJuniorFloor", ReadClass="growthReadJuniorClass", LookEmpty="growthLookAtOldDoor";
        internal const string ClassDoor="corridor_to_school", ClassArrival="school_from_corridor";
        internal static bool Active(GameSessionState s) => GrowthRelay.NewRun(s) && s.summerChallenge.growthSeason==Season;
        internal static bool IsTarget(string id)=>id==Gate||id==Floor||id==Class||id==EmptyDoor;
        internal static bool ChosenAndArrived(SummerChallengeState d)=>d.juniorGuidedSelf||d.juniorFollowed;
        internal static int ProgressStamp(SummerChallengeState d) =>
            (d.juniorNavigation==Own?1<<23:d.juniorNavigation==Group?1<<24:0) | (d.juniorEnteredHall?1<<25:0) |
            (d.juniorReadFloor?1<<26:0) | (d.juniorReadClass?1<<27:0) | (d.juniorReachedClass?1<<28:0) |
            (d.juniorGuidedSelf?1<<29:0) | (d.juniorFollowed?1<<30:0) | (d.juniorSawEmptyDoor?1<<31:0);
        internal static string ShortHint(SummerChallengeState d) => ChosenAndArrived(d) ? "初次报到 · 已到教室" :
            d.juniorNavigation==Group ? "跟队进楼 · 去教室" : d.juniorReadClass ? "在班牌旁进教室" :
            d.juniorReadFloor ? "找门框右侧班牌" : d.juniorNavigation==Own ? "进教学楼 · 认楼层" : "初中校门 · 新生报到";
        internal static string Hint(SummerChallengeState d)
        {
            if(d.juniorGuidedSelf) return "我找到自己的教室了。手记留下这趟路，卡册保留第一次学会认路的地点。";
            if(d.juniorFollowed) return "我跟着同学到了教室。跟队照常上课，不算自己认过路线。";
            if(d.juniorNavigation==Group) return "从校门登上教学楼门口的台阶，进门后跟着报到队走到一楼左侧教室。";
            if(d.juniorReadClass) return "班牌对上了。走到它左边的门前，按 E 进教室。";
            if(d.juniorReadFloor) return "我已经知道在一楼。找一找门框右边的班牌，再确认进哪扇门。";
            if(d.juniorNavigation==Own) return "进教学楼，在楼梯旁读楼层标记，再核对门边班牌。只看见门不等于认过路。";
            return "从地图去初中校门，或沿老街南巷步行。先到校门右边的报到牌看看。";
        }
        internal static List<string> Facts(SummerChallengeState d)
        {
            var n=new List<string>();
            if(d.juniorSawEmptyDoor)n.Add("上学路过旧院门，看见那里仍然空着。");
            if(d.juniorReadFloor)n.Add("我在楼梯旁看了 1F 和 ↑2F 的标记。");
            if(d.juniorReadClass)n.Add("我看见门框右边的班牌，确认它和报到单对得上。");
            if(d.juniorGuidedSelf)n.Add("我沿认过的标记找到门，亲自进了班。");
            else if(d.juniorFollowed)n.Add("我跟着报到的同学走到了一楼教室。");
            else if(d.juniorReachedClass)n.Add("我进过教室，没有按楼层和班牌自己认路。");
            return n;
        }

        static string SceneFor(string id)=>id==Gate ? CampusFrontGate.SceneName : id==EmptyDoor ? "ParkMapScene" : CampusSchoolWalk.Corridor;
        internal static bool LiveTarget(FullscreenMapSceneController map,MapInteractionTarget target)=>
            map && map.player && Active(map.sessionState) && target.gameObject.scene==map.gameObject.scene &&
            map.gameObject.scene.name==SceneFor(target.interactionId) && target.TrySelectionDistance(map.player.position,Vector2.zero,out _);
        internal static void Install(FullscreenMapSceneController map) {
            var s=map.sessionState;
            if(!Active(s))return;
            string scene=map.gameObject.scene.name;
            void Spot(string id,string name,Vector2 at,float reach){
                if(map.transform.Find(id))return;
                var t=new GameObject(id).AddComponent<MapInteractionTarget>();
                t.transform.SetParent(map.transform,false);t.transform.position=at;
                t.interactionId=id;t.displayName=name;t.promptText="按 E · "+name;
                t.requireFacing=t.consumeTimeOnInteraction=false;t.unlimitedUses=true;t.priority=18;t.interactionRange=reach;
            }
            if(scene==CampusFrontGate.SceneName) Spot(Gate,"校门右侧 · 报到牌",new Vector2(5.52f,1.80f),1.10f);
            if(scene==CampusSchoolWalk.Corridor){
                // Anchor by the existing 1F / ↑2F stair markings and the painted plaque
                // to the right of the class door, outside the auto-stair portal and each door radius.
                Spot(Floor,"楼梯旁 · 楼层标记",new Vector2(2.60f,2.12f),1.0f);
                Spot(Class,"门框右侧 · 班牌",new Vector2(-5.50f,2.95f),.80f);
            }
            if(scene=="ParkMapScene"&&!s.summerStory.outdoor)
                Spot(EmptyDoor,"南端院门 · 看看旧门边",SummerWorldLayout.At(432,456-SummerWorldLayout.FootOffset),.86f);
        }

        // The door coroutine calls after fading out and placing the player on the
        // named spawn. A lookup, click on a clue, wrong door, or direct restore cannot call this boundary.
        internal static void CampusArrival(GameSessionState s,string from,string to,string spawn)
        {
            if(!Active(s) || !ReferenceEquals(UnityGameSaveSource.CurrentSession(),s) || SceneManager.GetActiveScene().name!=to) return;
            var map=Object.FindAnyObjectByType<FullscreenMapSceneController>();
            if(!map || !map.player || map.gameObject.scene.name!=to || !ReferenceEquals(s,map.sessionState))return;
            bool correctSpawn=false;
            foreach(var point in Object.FindObjectsByType<PlayerSpawnPoint>())
                if(point.gameObject.scene==map.gameObject.scene && point.spawnPointId==spawn &&
                    ((Vector2)(point.transform.position-map.player.position)).sqrMagnitude<.25f) {correctSpawn=true;break;}
            if(!correctSpawn)return;
            int before=GrowthRelay.CheckpointStamp(s);
            string change=ApplyDoorArrival(s,from,to,spawn);
            if(before!=GrowthRelay.CheckpointStamp(s)) {
                map.RefreshHud();
                if(!string.IsNullOrEmpty(change)) GameToastView.ShowStoryArrival(change,map);
                SummerRoute.Checkpoint(s);
            }
        }
        internal static string ApplyDoorArrival(GameSessionState s,string from,string to,string spawn)
        {
            if(!Active(s) || s.locationState?.currentLocationId!="location_school")return "";
            var d=s.summerChallenge;
            if(from==CampusFrontGate.SceneName && to==CampusSchoolWalk.Corridor && spawn==CampusFrontGate.HallArrival){
                d.juniorEnteredHall=true;return "";
            }
            if(from!=CampusSchoolWalk.Corridor || to!=CampusSchoolWalk.Classroom || spawn!=ClassArrival)return "";
            d.juniorReachedClass=true;
            if(!d.juniorEnteredHall || ChosenAndArrived(d))return "";
            if(d.juniorNavigation==Group){
                d.juniorFollowed=true;return "跟着报到队，我到班了。";
            }
            if(d.juniorNavigation!=Own || !d.juniorReadFloor || !d.juniorReadClass)return "";
            d.juniorGuidedSelf=true;
            if(string.IsNullOrEmpty(d.c07FirstSource)){
                d.c07FirstSource=FirstRouteSource;return "我认对了教室。卡册留下「抓住特征」的来历。";
            }
            return "我凭班牌找到了教室。第一次学会认路的来历不变。";
        }
    }

    public static partial class SummerStory
    {
        static bool TryGrowthJunior(GameSessionState s,string id,string a,out SummerStoryBeat b)
        {
            b=null;bool home=s.locationState?.currentLocationId=="location_home", school=s.locationState?.currentLocationId=="location_school";
            var d=s.summerChallenge;
            if(GrowthFarewell.Active(s) && d.farewellPhase==2 && id==Rest && home) {
                if(a=="") b=Say("床头日历","小学已经毕业。新学校还没去过，想先翻到报到那天吗？",
                    (GrowthJunior.Preview,"预览初一的第一趟上学路"),("later","留在毕业暑假"));
                else if(a==GrowthJunior.Preview) b=Say("床头日历","翻到初一后，隔壁家已经搬走。手记只留下亲自做过的事；没拿的照片和签名不会再补。",
                    (GrowthJunior.Enter,"确认，进入初一秋"),("later","先不翻"));
                else if(a==GrowthJunior.Enter){
                    d.growthSeason=GrowthJunior.Season; b=Say("床头日历","新书包靠在床边。报到单上只写了班名；楼层和教室，要进了初中再看。也能跟着同学一道进去。");
                }
                return b!=null;
            }
            if(!GrowthJunior.Active(s))return false;
            if(a=="quietExit"||a=="later"){b=new SummerStoryBeat{closeDialogue=true};return true;}
            if(id==GrowthJunior.EmptyDoor && s.locationState?.currentLocationId=="location_park" && !s.summerStory.outdoor) {
                if(a==GrowthJunior.LookEmpty && !d.juniorSawEmptyDoor){
                    d.juniorSawEmptyDoor=true;b=Say("旧院门","院门还是空的。走到南巷口，把手里的报到单再捏紧一点。");
                } else if(a=="") b=Say("旧院门",d.juniorSawEmptyDoor?"门边已经很久没放纸箱了。":"院门旁的砖上只剩一小截掉色的胶带印。",
                    (!d.juniorSawEmptyDoor?(GrowthJunior.LookEmpty,"走近看一眼旧门边"):default),("later","继续上学"));
            } else if(school && id==GrowthJunior.Gate){
                if((a==GrowthJunior.Own || a==GrowthJunior.Group)&&!GrowthJunior.ChosenAndArrived(d)) {
                    d.juniorNavigation=a;
                    b=a==GrowthJunior.Own ? Say("报到牌","「初一报到，看班牌认教室。」我先拿上报到单，自己进教学楼找线索。") :
                        Say("报到牌","「初一的新生，一起上台阶。我们在一楼左手的教室见。」我打算跟队走，门口和进教室时都还得自己走过去。");
                } else if(a=="") b=GrowthJunior.ChosenAndArrived(d) ?
                    Say("报到牌","我已经报到进过班了。") : Say("报到牌","队伍正准备进楼。要跟着走，还是拿报到单自己认路？",
                        (GrowthJunior.Own,"拿报到单，自己认楼层和班牌"),(GrowthJunior.Group,"跟报到的同学进楼"),("later","先在校门看看"));
            } else if(school && id==GrowthJunior.Floor){
                if(a==GrowthJunior.ReadFloor && d.juniorNavigation==GrowthJunior.Own && !d.juniorReadFloor){
                    d.juniorReadFloor=true;b=Say("楼层标记","窗边写着 1F，楼梯牌的箭头才通向二楼。1F 牌旁贴的楼层索引正好列着报到单上的班，我不用上楼。");
                }else if(a=="") b=Say("楼层标记","窗边有块 1F；上楼的箭头在楼梯另一侧。",
                    (d.juniorNavigation==GrowthJunior.Own&&!d.juniorReadFloor?(GrowthJunior.ReadFloor,"对照报到单，确认当前楼层"):default),("later","转身走开"));
            } else if(school && id==GrowthJunior.Class){
                if(a==GrowthJunior.ReadClass && d.juniorNavigation==GrowthJunior.Own && d.juniorReadFloor && !d.juniorReadClass){
                    d.juniorReadClass=true;b=Say("门边班牌","「初一新生班」。字和报到单对得上。我确认了，要进的是班牌左边那扇门。");
                }else if(a=="") b=Say("门边班牌",d.juniorReadClass?"这就是我要找的班牌，门在它左边。":"门框右边钉着一块小班牌。",
                    (d.juniorNavigation==GrowthJunior.Own&&d.juniorReadFloor&&!d.juniorReadClass?(GrowthJunior.ReadClass,"看清班牌上的字，和报到单对一对"):default),("later","先不看"));
            } else if(home&&id==Rest&&a=="") b=Say("床边","已经要去新学校报到了，别把报到单忘在床头。");
            if(b==null)b=new SummerStoryBeat{closeDialogue=true};return true;
        }
    }
}
