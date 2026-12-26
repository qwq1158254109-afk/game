using UnityEngine;

namespace StudentGrowth
{
    // The Piskel flag is a race-day presentation layer, not a new interaction or collision.
    internal sealed class GrowthRelayFieldCue : MonoBehaviour
    {
        FullscreenMapSceneController owner;
        SpriteRenderer flag;

        internal static void Install(FullscreenMapSceneController map)
        {
            if (!map || map.gameObject.scene.name != CampusSchoolWalk.Field ||
                !GrowthMeetWeek.Active(map.sessionState) || GrowthMeetWeek.Day(map.sessionState) != GrowthMeetWeek.Friday ||
                map.GetComponentInChildren<GrowthRelayFieldCue>(true)) return;
            var artwork = Resources.Load<Sprite>("StudentGrowth/Art/RelayExchange/Flag");
            if (!artwork) return;
            var marker = new GameObject("GrowthRelayFieldFlag", typeof(SpriteRenderer)).AddComponent<GrowthRelayFieldCue>();
            marker.transform.SetParent(map.transform, false);
            // North verge, off the track (legacy Zone 267,176); the imported pivot is at the base.
            marker.transform.position = SchoolFieldLayout.Track(273f, 130f);
            marker.owner = map;
            marker.flag = marker.GetComponent<SpriteRenderer>();
            marker.flag.sprite = artwork;
            marker.flag.sortingOrder = 1;
            marker.LateUpdate();
        }

        void LateUpdate(){if(flag)flag.enabled=owner && GrowthMeetWeek.LiveRace(owner.sessionState);}
    }
}
