using System.Collections.Generic;
using UnityEngine;

namespace StudentGrowth
{
    internal static class GrowthFarewell
    {
        internal const string Season="S04", Group="growth_graduation_group", Door="growth_graduation_courtyard", Print="growth_graduation_print_desk";
        internal const string EnterPreview="growthFarewellEnterPreview", Enter="growthFarewellEnter",
            MovePreview="growthFarewellMovePreview", MoveDay="growthFarewellMoveDay", ClosePreview="growthFarewellClosePreview", CloseDay="growthFarewellCloseDay";
        internal const string Pose="growthPhotoPose", Camera="growthPhotoCamera", Read="growthFarewellRead", Sign="growthFarewellSign",
            SeeOff="growthFarewellSeeOff", Collect="growthFarewellCollect", CheckDoor="growthFarewellCheck";
        internal const string PhotoItem="growth_graduation_print", SignedItem="growth_graduation_signature";
        internal static bool Active(GameSessionState s) => GrowthRelay.NewRun(s) && s.summerChallenge.growthSeason==Season;
        internal static bool BoxesVisible(GameSessionState s) => Active(s) && s.summerChallenge.farewellPhase<2;
        internal static bool NeighborVisible(GameSessionState s) => BoxesVisible(s) && s.summerChallenge.farewellPhase==1;
        internal static bool PrintReady(GameSessionState s) => Active(s) && s.summerChallenge.farewellPhase>=1;
        internal static bool HasOwnPrint(GameSessionState s) => GrowthRelay.NewRun(s)&&s.summerChallenge.farewellPrint;
        internal static bool HasSignature(GameSessionState s) => GrowthRelay.NewRun(s)&&s.summerChallenge.farewellSigned;
        internal static int ProgressStamp(SummerChallengeState d) =>
            (d.farewellPhase << 15) | (!string.IsNullOrEmpty(d.farewellPhotoRole)?1<<17:0) | (d.farewellReadNotice?1<<18:0) |
            (d.farewellPrint?1<<19:0) | (d.farewellSigned?1<<20:0) | (d.farewellSawOff?1<<21:0) | (d.farewellSawEmpty?1<<22:0);
        internal static string ShortHint(SummerChallengeState d) => d.farewellPhase==0?"校门毕业照 / 查看院门":d.farewellPhase==1?"老街院门 · 搬家日":"毕业暑假 · 可回看手记";
        internal static string Hint(SummerChallengeState d)
        {
            if(d.farewellPhase==0) return "毕业照在校门右手边。老街南端院门有新动静，也可以回卧室翻到搬家那天。";
            if(d.farewellPhase==1) return "想送她，就去老街南端的院门；冲印好的毕业照可在街西领取。卧室日历可以翻过这一天。";
            return d.farewellPrint ? "毕业暑假已经过去；手记和背包留下亲手接到的东西。" :
                "想看看旧院门，沿老街往南走；街西的冲印袋还可以亲自领取。";
        }
        internal static List<string> Facts(SummerChallengeState d)
        {
            var n=new List<string>();
            if(d.farewellReadNotice) n.Add("我在院门旁看了搬家的告示。");
            if(d.farewellPhotoRole=="pose") n.Add("我自己站进了小学毕业照。");
            if(d.farewellPhotoRole=="camera") n.Add("我替大家按下了快门，没有站进镜头。");
            if(d.farewellSigned) n.Add("我递出一页纸，她亲手签好了才递回来。");
            if(d.farewellSawOff) n.Add("搬家这天，我走到院门送了她一程。");
            if(d.farewellSawEmpty) n.Add("后来经过院门，我看到纸箱和人都不在了。");
            if(d.farewellPrint) n.Add("我在老街亲手领到一张冲印的毕业照。");
            return n;
        }

        internal static bool IsTarget(string id)=>id==Group||id==Door||id==Print;
        static string SceneFor(string id)=>id==Group?CampusFrontGate.SceneName:"ParkMapScene";
        internal static bool LiveTarget(FullscreenMapSceneController m,MapInteractionTarget t) =>
            m && m.player && t.gameObject.scene==m.gameObject.scene && m.gameObject.scene.name==SceneFor(t.interactionId) &&
            Active(m.sessionState) && t.TrySelectionDistance(m.player.position,Vector2.zero,out _);
        internal static void Install(FullscreenMapSceneController m) {
            var s=m.sessionState;
            if(!Active(s))return;
            string scene=m.gameObject.scene.name;
            void Spot(string id,string label,Vector2 at,float reach){
                if(m.transform.Find(id))return;
                var target=new GameObject(id).AddComponent<MapInteractionTarget>();
                target.transform.SetParent(m.transform,false);target.transform.position=at;
                target.interactionId=id;target.displayName=label;target.promptText="按 E · "+label;
                target.requireFacing=target.consumeTimeOnInteraction=false;target.unlimitedUses=true;
                target.interactionRange=reach;target.priority=42;
            }
            if(scene==CampusFrontGate.SceneName && s.summerChallenge.farewellPhase==0)
                Spot(Group,"校门右侧 · 毕业照",new Vector2(3.2f,.80f),1.28f);
            else if(scene=="ParkMapScene"&&!s.summerStory.outdoor){
                Spot(Door,BoxesVisible(s)?"院门 · 隔壁家的纸箱":"院门 · 看看门边",
                    SummerWorldLayout.At(432,456-SummerWorldLayout.FootOffset),.88f);
                if(PrintReady(s)) Spot(Print,"相机女孩 · 领冲印照",
                    SummerWorldLayout.At(113,305-SummerWorldLayout.FootOffset),1.08f);
            }
        }
    }

    public static partial class SummerStory
    {
        static bool TryGrowthFarewell(GameSessionState s,string id,string a,out SummerStoryBeat b)
        {
            b=null;
            bool home=s.locationState?.currentLocationId=="location_home";
            if(GrowthOrdinary.InSpring(s)){
                if(!home || id!=Rest)return false;
                if(a=="") b=Say("床头日历","这学期先过到这里吗？",(GrowthFarewell.EnterPreview,"预览毕业暑假"),("later","留在春天"));
                else if(a==GrowthFarewell.EnterPreview) b=Say("床头日历","翻过去就是小学毕业暑假。没写的同学录和没动笔的练习都会留空。",
                    (GrowthFarewell.Enter,"收起春天，进入毕业暑假"),("later","先不翻"));
                else if(a==GrowthFarewell.Enter){
                    s.summerChallenge.growthSeason=GrowthFarewell.Season;
                    b=Say("床头日历","毕业了。校门口要拍一张毕业照，院门南边堆起几只纸箱。想先去哪儿，由我决定。");
                }
                return b!=null;
            }
            if(!GrowthFarewell.Active(s))return false;
            var d=s.summerChallenge;
            if(a=="quietExit" || a=="later"){b=new SummerStoryBeat{closeDialogue=true};return true;}
            if(home&&id==Rest){
                if(a=="") b=d.farewellPhase==0 ?
                    Say("床头日历",string.IsNullOrEmpty(d.farewellPhotoRole) ? "今天还能去校门拍毕业照。也能把今天这页翻过去。" :
                        "毕业照已经拍过了。下一页是搬家那天。",(GrowthFarewell.MovePreview,"预览搬家那天"),("later","再留一会儿")) :
                    d.farewellPhase==1 ? Say("床头日历","翻过这一页，她就已经随家里人搬走了。",
                        (GrowthFarewell.ClosePreview,"预览搬完以后的日子"),("later","先留在搬家这天")) :
                    Say("床头日历","这个毕业暑假的页角已经折好。想看看实物和手记，再起来就行。");
                else if(a==GrowthFarewell.MovePreview && d.farewellPhase==0)
                    b=Say("床头日历","翻到搬家日后，校门的毕业照已经拍完。不替我站进镜头，也不替我按下快门。", (GrowthFarewell.MoveDay,"确认，翻到搬家那天"),("later","继续留在今天"));
                else if(a==GrowthFarewell.MoveDay && d.farewellPhase==0){
                    d.farewellPhase=1;b=Say("床头日历","今天家家都起得早。要去院门看看，可以自己下楼。");
                }
                else if(a==GrowthFarewell.ClosePreview && d.farewellPhase==1) b=Say("床头日历","搬家会按计划结束。没送的人不会补道别，没签、没拿的东西也不会出现在背包。",
                    (GrowthFarewell.CloseDay,"确认，翻过搬家日"),("later","再留一会儿"));
                else if(a==GrowthFarewell.CloseDay && d.farewellPhase==1){
                    d.farewellPhase=2;b=Say("床头日历","街坊都在过自己的日子。想知道楼下有什么不同，可以出门看看。");
                }
            }
            else if(id==GrowthFarewell.Group && s.locationState?.currentLocationId=="location_school" && d.farewellPhase==0){
                if(a==GrowthFarewell.Pose && string.IsNullOrEmpty(d.farewellPhotoRole)){
                    d.farewellPhotoRole="pose";b=Say("相机女孩","我站到给我留的地方。她说别眨眼，然后快门响了一声。冲印好的相片要过后再领。");
                }else if(a==GrowthFarewell.Camera && string.IsNullOrEmpty(d.farewellPhotoRole)){
                    d.farewellPhotoRole="camera";b=Say("相机女孩","她把相机带套到我手腕上。我等所有人站定，亲手按下快门。冲印好的相片要过后再领。");
                }else if(a=="") b=string.IsNullOrEmpty(d.farewellPhotoRole) ?
                    Say("相机女孩","「大家站这边。你要站进来，还是帮我们按一下快门？」",
                        (GrowthFarewell.Pose,"走进队伍，站进镜头"),(GrowthFarewell.Camera,"接过相机，替大家按快门"),("later","先离开，不参加")) :
                    Say("校门","这一张已经拍完；想拿一张纸照，等冲印后到老街找她。");
            }
            else if(id==GrowthFarewell.Door && s.locationState?.currentLocationId=="location_park" && !s.summerStory.outdoor){
                if(a==GrowthFarewell.Read && d.farewellPhase<2 && !d.farewellReadNotice){
                    d.farewellReadNotice=true;b=Say("院门告示","「毕业照拍完后的那个早晨搬家，车停在院门外。」纸角折了起来，还能看见院门旁压着的纸箱。");
                }else if(a==GrowthFarewell.Sign && d.farewellPhase==1 && !d.farewellSigned && !d.farewellSawOff){
                    d.farewellSigned=true;b=Say("隔壁女孩","我递上一页纸。她把最后一笔写得很慢，吹了吹纸，才把签好的一页递回来。");
                }else if(a==GrowthFarewell.SeeOff && d.farewellPhase==1 && !d.farewellSawOff){
                    d.farewellSawOff=true;b=Say("隔壁女孩","我走到院门。她在装纸箱的车边回头挥了挥手，我也挥了一下。车还没开，我先把路让了出来。");
                }else if(a==GrowthFarewell.CheckDoor && d.farewellPhase==2 && !d.farewellSawEmpty){
                    d.farewellSawEmpty=true;b=Say("院门","纸箱和人都不在了，门旁的砖露出了一块淡色印子。");
                }else if(a=="") {
                    if(d.farewellPhase==2) b=Say("院门","门边没有人，也没再摆纸箱。",
                        (!d.farewellSawEmpty?(GrowthFarewell.CheckDoor,"看看空下来的院门"):default),("later","走吧"));
                    else if(d.farewellPhase==1) b=Say("院门",d.farewellSawOff ? "已经在这里道过别了。" : "隔壁女孩站在纸箱旁，她家今天就要走。",
                        (!d.farewellSigned&&!d.farewellSawOff?(GrowthFarewell.Sign,"递上一页纸，请她留下签名"):default),
                        (!d.farewellSawOff?(GrowthFarewell.SeeOff,"走到院门外，亲自送她"):default),("later","先不打扰"));
                    else b=Say("院门","几只封好的纸箱靠着门边，门框上夹着一张告示。",
                        (!d.farewellReadNotice?(GrowthFarewell.Read,"到纸箱边读搬家告示"):default),("later","先走开"));
                }
            }
            else if(id==GrowthFarewell.Print && s.locationState?.currentLocationId=="location_park" && !s.summerStory.outdoor && d.farewellPhase>=1){
                if(a==GrowthFarewell.Collect && !d.farewellPrint) {
                    d.farewellPrint=true;b=Say("相机女孩","我从冲印袋里接过这张毕业照，手指只捏住白边。"+
                        (d.farewellPhotoRole=="camera" ? "里面站着那天让我按快门的人。" : d.farewellPhotoRole=="pose" ? "我在队伍里找到了自己。" : "我没在镜头里。"));
                }else if(a=="") b=d.farewellPrint ? Say("相机女孩","已经把这一张拿好啦。") :
                    Say("相机女孩","她手上有一只冲印袋。「多洗了一张，想要的话自己拿一张吧。」",
                        (GrowthFarewell.Collect,"从冲印袋里接过一张纸照"),("later","暂时不拿"));
            }
            if(b==null)b=new SummerStoryBeat{closeDialogue=true};
            return true;
        }
    }
}
