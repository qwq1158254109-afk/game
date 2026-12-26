using UnityEngine;
using static StudentGrowth.SummerWorldLayout;

namespace StudentGrowth
{
    public sealed partial class SummerWorld
    {
        // Motion reuses the exact mounted "Ball" SpriteRenderer and the real boy.
        // No new pixels, physics collider or game-state history comes from this layer.
        internal const string StreetBallStaticResource="StudentGrowth/Art/OldStreetLooseBall";
        private Vector3 streetBallHome,streetBallMotionFrom;
        private int streetBallGroundOrder;
        private float streetBallMotionAt,streetBallRestAngle;
        private bool streetBallBound,streetBallRolled;
        private StreetBallResponse streetBallMotion;
        // The reused front sprite's near hand is left of the torso and above the shoe line.
        static Vector2 BallHeld()=>At(514,369);

        private void SetStreetBall(GameSessionState s)
        {
            if(!ball)return;
            if(!streetBallBound)
            {
                streetBallHome=ball.transform.localPosition;
                streetBallGroundOrder=ball.sortingOrder;
                streetBallBound=true;
            }
            bool pilot=StreetBallPilot.Active(s);
            var t=s?.summerStory;
            bool hasBall=pilot&&(t.returnedByHand||t.ballRetrieved||t.streetBallSelfCollected);
            ball.enabled=!closing && (!hasBall || athlete);
            if(streetBallMotion!=StreetBallResponse.None&&!closing)return;
            var floor=streetBallHome;
            if(pilot&&!streetBallRolled&&StreetBallPilot.Offered(s))floor+=Vector3.right*.36f;
            ball.transform.localPosition=hasBall?(Vector3)BallHeld():floor;
            ball.transform.localRotation=Quaternion.Euler(0,0,pilot&&!hasBall?streetBallRestAngle:0);
            ball.sortingOrder=hasBall&&athlete?athlete.sortingOrder+1:streetBallGroundOrder;
        }

        internal void ShowStreetBallResponse(StreetBallResponse response)
        {
            if(outdoor||closing||!ball||!athlete||response==StreetBallResponse.None||
                !StreetBallPilot.Active(map.sessionState))return;
            streetBallMotionFrom=ball.transform.localPosition;
            streetBallMotionAt=Time.unscaledTime;
            streetBallMotion=response;
            ball.enabled=true;
            if(response!=StreetBallResponse.Roll)ball.transform.localRotation=Quaternion.identity;
        }

        private void AnimateStreetBall(Vector2 playerFoot)
        {
            if(!ball||!athlete||closing||!StreetBallPilot.Active(map.sessionState))return;
            if(streetBallMotion==StreetBallResponse.None && !streetBallRolled &&
                !GameplayInputGate.IsBlocked && StreetBallPilot.Offered(map.sessionState) &&
                (playerFoot-new Vector2(505,391)).sqrMagnitude<=62*62)
            {
                streetBallRolled=true;
                ShowStreetBallResponse(StreetBallResponse.Roll);
            }
            if(streetBallMotion==StreetBallResponse.None)return;
            const float seconds=.59f;
            float t=Mathf.Clamp01((Time.unscaledTime-streetBallMotionAt)/seconds);
            // Snap translation to the existing sprite pixel grid; the map's shadows/tiles are unchanged.
            var to=streetBallMotion==StreetBallResponse.Roll?streetBallHome:(Vector3)BallHeld();
            var at=Vector3.LerpUnclamped(streetBallMotionFrom,to,Mathf.SmoothStep(0,1,t));
            if(streetBallMotion==StreetBallResponse.Roll)
                ball.transform.localRotation=Quaternion.Euler(0,0,15f*Mathf.Round(6f*Mathf.SmoothStep(0,1,t)));
            if(streetBallMotion==StreetBallResponse.HandOff)at.y+=4f*t*(1f-t)*.17f;
            if(streetBallMotion==StreetBallResponse.OwnPickup)
                Stand(athlete,524-Mathf.RoundToInt(8*Mathf.Sin(Mathf.PI*t)),385);
            ball.transform.localPosition=new Vector3(Mathf.Round(at.x*64)/64,Mathf.Round(at.y*64)/64,at.z);
            ball.sortingOrder=streetBallMotion==StreetBallResponse.Roll?streetBallGroundOrder:athlete.sortingOrder+1;
            if(t<1)return;
            if(streetBallMotion==StreetBallResponse.Roll)streetBallRestAngle=90;
            streetBallMotion=StreetBallResponse.None;
            SetStreetBall(map.sessionState);
        }
    }
}
