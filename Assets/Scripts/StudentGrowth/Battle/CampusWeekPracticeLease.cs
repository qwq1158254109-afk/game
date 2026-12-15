using UnityEngine;

namespace StudentGrowth
{
    // Lives outside the map: travel or reloading a scene cannot invalidate cards still displayed by BattleView.
    public sealed class CampusWeekPracticeLease : MonoBehaviour
    {
        GameSessionState session;
        ChallengeData challenge;
        public static void HoldUntilExit(GameSessionState s,ChallengeData c)
        {
            var host=new GameObject("CampusWeekPracticeAssets");
            DontDestroyOnLoad(host);
            var lease=host.AddComponent<CampusWeekPracticeLease>();lease.session=s;lease.challenge=c;
        }
        void LateUpdate()
        {
            if(session==null || !session.BattleFlow.BlocksSave || GameBootstrapper.SharedSession!=session)
                Destroy(gameObject);
        }
        void OnDestroy(){CampusWeekPractice.Release(challenge);challenge=null;session=null;}
    }
}
