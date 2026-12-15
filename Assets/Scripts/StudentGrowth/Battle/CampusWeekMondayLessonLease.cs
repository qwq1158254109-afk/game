using UnityEngine;

namespace StudentGrowth
{
    /// <summary>Keep the temporary challenge alive until the modal battle has safely returned.</summary>
    public sealed class CampusWeekMondayLessonLease : MonoBehaviour
    {
        GameSessionState session;
        ChallengeData challenge;

        public static void HoldUntilExit(GameSessionState session,ChallengeData challenge)
        {
            var host = new GameObject("CampusWeekMondayLessonAssets");
            DontDestroyOnLoad(host);
            var lease = host.AddComponent<CampusWeekMondayLessonLease>();
            lease.session = session;
            lease.challenge = challenge;
        }

        void LateUpdate()
        {
            if (session == null || !session.BattleFlow.BlocksSave || GameBootstrapper.SharedSession != session)
                Destroy(gameObject);
        }

        void OnDestroy() => CampusWeekMondayLesson.Release(challenge);
    }
}
