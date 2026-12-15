using System;
using UnityEngine;
namespace StudentGrowth
{
    public sealed partial class MapInteractionFlowController
    {
        // Called after childhood/commerce/life routes and before the legacy dialogue/activity dispatcher.
        // Only named week props are intercepted. Never capture a scene door, a peer seat or the shop.
        private bool TryBeginCampusScheduleAt(MapInteractionTarget t)
        {
            var s=ResolveSessionState();
            if(t==null || !CampusWeekV2.IsActive(s) || !s.HasStoryFlag(CampusWeekV2.Prologue))return false;
            var scene=t.gameObject.scene;
            if (scene.path==CampusYardLink.Yard && t.interactionId=="yard_here")
            {
                t.GetComponentInParent<ICampusYardFloor>()?.Interact(t);
                return true;
            }
            string id=t.interactionId ?? "", key=t.interactionPoint?.actionId ?? "";
            bool Kind(string value)=>id==value||key==value;
            if (scene.path==CampusYardLink.School && id==CampusWindowWipe.PointId &&
                t.TryGetComponent(out CampusWindowWipe pane))
            {
                pane.Look(s);
                return true;
            }
            if (TryOpenCampusBookShelf(s, t)) return true;
            bool teacher=false,blackboard=false;
            if(scene.name=="SchoolMapScene")
            {
                for(var p=t.transform;p!=null;p=p.parent)
                {
                    teacher |= string.Equals(p.name,"TeacherDesk",StringComparison.Ordinal);
                    blackboard |= p.name.IndexOf("blackboard",StringComparison.OrdinalIgnoreCase)>=0;
                }
                if(teacher || Kind("activity_school_teacher_help") || Kind("school_teacher_help")) s.SetStoryFlag("campus_week_v2_found_teacher");
                else if(blackboard || Kind("activity_school_class_study") || Kind("school_blackboard_study")) s.SetStoryFlag("campus_week_v2_found_board");
                else return false;
            }
            else if(scene.name=="HomeStudyRoomScene" && Kind("activity_home_desk_plan")) s.SetStoryFlag("campus_week_v2_found_desk");
            else if(scene.name=="HomeBedroomScene" && Kind("activity_home_rest_early_sleep")
                && (CampusWeekV2.Moment(s)==TimePeriod.Night || CampusWeekV2.IsRecapDue(s))) {}
            else return false;
            foreach (var bridge in UnityEngine.Object.FindObjectsByType<BattleMapBridge>(FindObjectsSortMode.None))
            {
                if(bridge.gameObject.scene!=scene)continue;
                bridge.OpenCampusWeekAction();return true;
            }
            ShowPrompt("请从地图的校园日程打开这个时段。");return true;
        }
    }
}
