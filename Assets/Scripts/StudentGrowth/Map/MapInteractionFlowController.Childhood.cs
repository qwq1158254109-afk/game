using System;
using UnityEngine;

namespace StudentGrowth
{
    public sealed partial class MapInteractionFlowController
    {
        private bool childTalking;
        private const string BlocksTable="activity_home_family_dinner";
        private const string Backpack="activity_home_rest_early_sleep";

        private static bool IsChildSpot(MapInteractionTarget t,string id) =>
            t!=null && (t.interactionId==id || t.interactionPoint?.actionId==id);
        private static string ChildHint(GameSessionState s) => CampusWeekIdentity.BlocksDone(s)
            ? "入学前夜：回卧室，在床边按 E 收拾书包。"
            : "去客厅看看小桌上的积木桥。";

        // In this short flashback, free walking between the bedroom and living room is meaningful;
        // sleeping, farming dinner and leaving the house must not advance the calendar by accident.
        private bool ShowCampusChildPrompt(MapInteractionTarget t)
        {
            var s=sessionState;
            if(!CampusWeekIdentity.IsChild(s) || childTalking || promptView==null) return false;
            var door=t==null ? null : t.GetComponent<RoomDoor>();
            if(door!=null && (door.targetSceneName=="HomeBedroomScene" || door.targetSceneName=="HomeLivingRoomScene")) return false;
            string msg=IsChildSpot(t,BlocksTable) && !CampusWeekIdentity.BlocksDone(s) ? "按 E：看看倒掉的积木"
                : IsChildSpot(t,Backpack) && CampusWeekIdentity.BlocksDone(s) ? "按 E：整理明天的书包" : ChildHint(s);
            if (Time.unscaledTime>=promptHoldUntil) promptView.ShowMessage(msg);
            return true;
        }
        private bool TryCampusChildInteraction(MapInteractionTarget t)
        {
            var s=ResolveSessionState();
            if(!CampusWeekIdentity.IsChild(s)) return false;
            if(childTalking) return true;
            var door=t.GetComponent<RoomDoor>();
            if(door!=null && (door.targetSceneName=="HomeBedroomScene" || door.targetSceneName=="HomeLivingRoomScene"))
                return false;
            if(IsChildSpot(t,BlocksTable) && !CampusWeekIdentity.BlocksDone(s))
            {
                var ask=new DialogueOption { text="叫妈妈来看" };
                var sort=new DialogueOption { text="把长短先分开" };
                var d=ChildScene("blocks",
                    new DialogueLine {text="你一松手，桥面就滑到了桌沿。妈妈在桌对面叠衣服，听见响声，抬头叫了你一声：「{player_name}？」",options=new System.Collections.Generic.List<DialogueOption>{ask,sort}});
                bool? picked=null;
                ChildTalk(t,d,()=>{
                    if(!picked.HasValue || !CampusWeekIdentity.ChooseBlocks(s,picked.Value)) return;
                    var reply=ChildScene("blocks_reply",
                        new DialogueLine {speakerOverride="妈妈",text=picked.Value ? "你指给我看，哪边总在晃？" : "哦，你挑了两块一样高的。最后一块给你。"},
                        new DialogueLine {text=picked.Value ? "你指了指矮的那一边。换上一样高的桥脚，桥就不晃了。" : "你扶着两只桥脚，把最后一块轻轻放上去。它没倒。"});
                    ChildTalk(t,reply,()=>ShowPrompt("获得《读完题面》。"+ChildHint(s)));
                },o=>{if(o==ask)picked=true; else if(o==sort)picked=false;});
                return true;
            }
            if(IsChildSpot(t,Backpack) && CampusWeekIdentity.BlocksDone(s))
            {
                var d=ChildScene("bedtime",
                    new DialogueLine {speakerOverride="妈妈",text="明天就带这本吧。你的名字写在第一页，别拿成同桌的。"},
                    new DialogueLine {text="翻过名字，妈妈留的两道题都写着六和四。「一共几颗」后有个勾，「多几颗」底下点着两个小红点。"},
                    new DialogueLine {text="练习本的角卡住了拉链。你松开手，把纸塞平再拉一次。关好书包前，你把那页折了个角。"});
                ChildTalk(t,d,()=>{
                    if(!CampusWeekIdentity.PackBag(s)) return;
                    GameApplicationRuntime.Instance.RequestCampusCheckpoint(s);
                    ShowPrompt("获得《稳住呼吸》。周一早上：从客厅出口去学校。");
                    FindAnyObjectByType<FullscreenMapSceneController>()?.RefreshHud();
                });
                return true;
            }
            ShowPrompt(ChildHint(s)); return true;
        }
        private static DialogueData ChildScene(string id,params DialogueLine[] lines)
        {
            var d=ScriptableObject.CreateInstance<DialogueData>(); d.dialogueId="campus_week_"+id;
            d.lines.AddRange(lines); return d;
        }
        private void ChildTalk(MapInteractionTarget t, DialogueData d, Action after,Action<DialogueOption> pick=null)
        {
            childTalking=true;
            if(!BeginDialogue(t,d,()=>{ childTalking=false; Destroy(d); after?.Invoke(); },pick))
            { childTalking=false; Destroy(d); }
        }
    }
}
