using UnityEngine;

namespace StudentGrowth
{
    // A trace on the next desk, never another trigger. Refresh follows the room's existing HUD lifecycle.
    [DisallowMultipleComponent]
    internal sealed class CampusEncounterDesk : MonoBehaviour
    {
        SpriteRenderer sheet, slip;
        int shown;

        internal static void Refresh(GameObject map, GameSessionState s)
        {
            var trace=map.GetComponent<CampusEncounterDesk>();
            bool due=CampusEncounterRoute.Pilot(s) && CampusWeekV2.Day(s)==4 && s.HasStoryFlag(CampusEncounterRoute.Peer+"settled");
            if(!due)
            {
                if(trace!=null && trace.sheet!=null && trace.shown!=0)
                { trace.sheet.gameObject.SetActive(false);trace.shown=0; }
                return;
            }
            bool corrected=s.HasStoryFlag(CampusEncounterRoute.Peer+"first");
            bool heard=s.HasStoryFlag(CampusEncounterRoute.Peer+"second");
            int key=1+(corrected?2:0)+(heard?4:0);
            if(trace==null) trace=map.AddComponent<CampusEncounterDesk>();
            if(trace.sheet==null && !trace.Bind())return;
            if(trace.shown==key)return;
            trace.shown=key;
            trace.sheet.gameObject.SetActive(true);
            trace.sheet.sprite=Resources.Load<Sprite>(CampusWeekMapProps.Art+(corrected?"board_slip":"desk_closed"));
            trace.sheet.enabled=(corrected||!heard) && trace.sheet.sprite!=null;
            trace.slip.enabled=heard && trace.slip.sprite!=null;
        }

        bool Bind()
        {
            var desk=GameObject.Find("StudentDesk_R01_C02");
            if(desk==null||desk.scene!=gameObject.scene)return false;
            var sprite=desk.GetComponentInChildren<SpriteRenderer>();
            if(sprite==null)return false;
            var root=desk.transform;
            var scale=root.lossyScale;
            var sorter=desk.GetComponent<MapObjectYSorter>();
            int order=sorter==null?sprite.sortingOrder:MapObjectYSorter.CalculateSortingOrder(
                (sorter.useRendererCenterAsSortY?sprite.bounds.center.y:root.position.y)+sorter.sortYOffset,
                sorter.baseOrder,sorter.orderScale);
            sheet=new GameObject("周三借阅单",typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
            sheet.transform.SetParent(root,false);
            sheet.transform.localScale=new Vector3(1f/scale.x,1f/scale.y,1);
            sheet.transform.localPosition=new Vector3(2f/(32*scale.x),48f/(32*scale.y),-.01f);
            slip=new GameObject("还书条",typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
            slip.transform.SetParent(sheet.transform,false);
            slip.transform.localPosition=new Vector3(10f/32,-3f/32,-.01f);
            slip.sprite=Resources.Load<Sprite>(CampusWeekMapProps.Art+"desk_bookmark");
            slip.color=new Color32(140,234,239,255);
            sheet.sortingLayerID=slip.sortingLayerID=sprite.sortingLayerID;
            sheet.sortingOrder=order+2;slip.sortingOrder=order+3;
            return true;
        }
    }
}
