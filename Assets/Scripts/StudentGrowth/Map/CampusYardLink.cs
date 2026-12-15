using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace StudentGrowth
{
    // The room renderer lives in Assembly-CSharp; runtime dependencies stay one way.
    public interface ICampusYardFloor
    {
        bool Bind(FullscreenMapSceneController map,RpgPlayerController player);
        bool StowNotice();
        Vector2 Walk(Vector2 from,Vector2 to);
        bool SafeLanding(Vector2 root);
        void Interact(MapInteractionTarget target);
    }

    // Only the two doors of the school detour use this extra lease. The normal school
    // exit, hub routes and all home doors keep their previous code and target names.
    [DefaultExecutionOrder(-24)]
    public sealed class CampusYardLink : MonoBehaviour
    {
        public const string School="Assets/Scenes/StudentGrowth/Maps/SchoolMapScene.unity";
        public const string Yard="Assets/Scenes/StudentGrowth/Maps/SchoolYardRoom.unity";
        public const string Prefix="campus_week_v2_yard_d3_";
        public const string Read=Prefix+"read", Told=Prefix+"sent", Tapped=Prefix+"tapped", Placed=Prefix+"placed";
        public static bool Enabled {get; set;}=true;
        public static bool InTransit {get; private set;}
        static readonly object lease=new object();
        static readonly Vector2 ReturnRoot=new Vector2(6.25f,1.25f);
        FullscreenMapSceneController map;
        RoomDoor door;
        MapInteractionTarget target;
        bool outward;
        GameObject trail;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetLease(){InTransit=false;Enabled=true;}

        static bool Loadable(string path) => SceneUtility.GetBuildIndexByScenePath(path)>=0 &&
            Application.CanStreamedLevelBeLoaded(path);
        static bool SchoolSession(GameSessionState s) =>
            s?.locationState?.currentLocationId=="location_school" &&
            s.HasStoryFlag(CampusWeekIdentity.ActiveFlag) && s.HasStoryFlag(CampusWeekV2.Prologue);
        public static bool CanVisit(GameSessionState s) =>
            Enabled && SchoolSession(s) && CampusWeekV2.IsFreeBlock(s) && CampusWeekV2.Day(s)==3 &&
            CampusWeekV2.Moment(s)==TimePeriod.Afternoon && !s.HasStoryFlag(CampusWeekPractice.Done) &&
            s.timeActionState.currentActionPoints>0 && !s.BattleFlow.BlocksSave;
        public static string RestorePath(LoadedGameState data)
        {
            string path=data.Record.scenePath;
            if(path!=Yard)return path;
            var s=data.Session;
            // Never apply room coordinates to a different location or to the classic campaign.
            if(!SchoolSession(s))return string.Empty;
            if(!s.HasStoryFlag(Read))s.ClearStoryFlag(Told);
            return CanVisit(s) && Loadable(Yard)?Yard:School;
        }
        public static bool Ready(FullscreenMapSceneController room,bool rechecking=false)
        {
            if(room==null || room.mapId!="location_school" || room.gameObject.scene!=SceneManager.GetActiveScene() ||
                AudioSettingsController.DisplayTransitionBlocked || PauseMenuRuntime.BlocksGameplayNavigation ||
                (!rechecking && (GameplayInputGate.IsBlocked || SceneTransitionManager.HasActiveTransition)) ||
                (rechecking && GameplayInputGate.IsHeldByOthers(lease)))return false;
            var s=room.sessionState;
            var app=GameApplicationRuntime.Instance;
            return s!=null && app!=null && app.UsesCampusSlots && app.Lifetime.IsActive && !app.Lifetime.Leaving &&
                app.Lifetime.RunId==s.runId && s.locationState.currentLocationId=="location_school" &&
                ReferenceEquals(s,GameBootstrapper.SharedSession) && !s.BattleFlow.BlocksSave &&
                !app.Backend.IsBusy && !app.SaveService.IsBusy && !app.SaveService.CommitUncertain &&
                room.playerController!=null && room.playerController==PlayerManager.Instance.CurrentPlayer &&
                (rechecking || room.playerController.canMove);
        }

        internal static void Install(FullscreenMapSceneController owner)
        {
            string path=owner.gameObject.scene.path;
            bool toYard=path==School;
            if((!toYard && path!=Yard) || !CampusWeekV2.IsActive(owner.sessionState) ||
                owner.GetComponentInChildren<CampusYardLink>(true)!=null)return;
            if(toYard && (!Enabled || !Loadable(Yard)))return;

            var go=new GameObject(toYard?"school_to_yard":"yard_back");
            go.transform.SetParent(owner.transform,false);
            go.transform.position=toYard?new Vector3(7.75f,0,0):new Vector3(5.625f,4.3359375f,0);
            go.AddComponent<BoxCollider2D>().isTrigger=true;
            var door=go.AddComponent<RoomDoor>();
            door.targetSceneName=toYard?"SchoolYardRoom":"SchoolMapScene";
            door.targetSpawnPointId=toYard?"yard_from_class":"school_from_yard";
            door.destinationDisplayName=toYard?"雨后天井":"教室";
            door.ConfigureInteraction();
            var c=go.AddComponent<CampusYardLink>();
            c.outward=toYard;c.map=owner;c.door=door;c.target=go.GetComponent<MapInteractionTarget>();
            c.target.interactionId=go.name;
            c.target.promptText=toYard?"按 E：去天井看看":"按 E：回教室";
            c.target.interactionRange=toYard?1.6f:1.45f;
            c.target.enabled=false;
            if(!toYard)return;
            var spawn=new GameObject("Spawn_school_from_yard").AddComponent<PlayerSpawnPoint>();
            spawn.transform.SetParent(owner.transform,false);
            spawn.transform.position=ReturnRoot;
            spawn.spawnPointId="school_from_yard";
            c.trail=new GameObject("湿脚印");
            c.trail.transform.SetParent(go.transform,false);
            var dot=GameUiStyle.GetSolidSprite();
            // Alternating heels and toes lead towards the existing door. Keep the
            // glints in the floor layer: neither a floating label nor a second exit.
            for(int i=0;i<7;i++)
            {
                float side=i%2==0?-1:1;
                Vector3 contact=new Vector3(i*.26f-.91f+.16f*side,i*.57f-2.55f,0);
                var turn=Quaternion.Euler(0,0,-24-10*side);
                var wet=new Color(.09f,.26f,.29f,.66f+.041f*i);
                void Part(float x,float y,float w,float h,Color color)
                {
                    var mark=new GameObject("鞋印").AddComponent<SpriteRenderer>();
                    mark.transform.SetParent(c.trail.transform,false);
                    mark.transform.localPosition=contact+turn*new Vector3(x,y,0);
                    mark.transform.localRotation=turn;
                    mark.sprite=dot;mark.sortingOrder=3;
                    mark.color=color;
                    mark.transform.localScale=new Vector3(w/dot.bounds.size.x,h/dot.bounds.size.y,1);
                }
                Part(0,-.12f,.14f,.10f,wet);
                Part(0,.066f,.185f,.17f,wet);
                Part(0,.17f,.116f,.05f,wet);
                Part(-.113f,.104f,.045f,.082f,new Color(.67f,.91f,.88f,.86f));
            }
            c.trail.SetActive(false);
        }
        bool Allowed(bool locked) =>
            Ready(map,locked) && (!outward || CanVisit(map.sessionState)) &&
            gameObject.scene.path==(outward?School:Yard) && Loadable(outward?Yard:School);
        void Update()
        {
            if(target==null)return;
            bool show=Allowed(false);
            target.enabled=show;
            if(trail!=null && trail.activeSelf!=show)trail.SetActive(show);
        }
        public void Cross()
        {
            if(InTransit || target==null || !Allowed(false) ||
                !target.CanSelect(map.player.position,map.playerController.FacingDirection))return;
            FadeController.Instance.StartCoroutine(Transfer(this));
        }
        static bool Place(bool toYard,GameSessionState s,string point)
        {
            var room=FindAnyObjectByType<FullscreenMapSceneController>();
            var player=PlayerManager.Instance.ResolvePlayerAfterSceneLoad();
            if(room==null || player==null || room.sessionState!=s ||
               room.gameObject.scene.path!=(toYard?Yard:School))return false;
            room.RebindPlayer(player);
            var court=room.GetComponent<ICampusYardFloor>();
            if(toYard && (court==null || !court.Bind(room,player)))return false;
            PlayerSpawnPoint found=null;
            foreach(var p in FindObjectsByType<PlayerSpawnPoint>())
            {
                if(p.gameObject.scene!=room.gameObject.scene || !p.Matches(point))continue;
                if(found!=null)return false;
                found=p;
            }
            if(found==null || (toYard && !court.SafeLanding(found.transform.position)))return false;
            if(!toYard && point=="school_from_yard" && Vector2.Distance(found.transform.position,ReturnRoot)>.01f)
                return false;
            player.TeleportTo(found.transform.position);
            player.SetFacingDirection(toYard?Vector2.up:Vector2.left);
            room.cameraController.SnapToTarget();
            return Vector2.Distance(player.transform.position,found.transform.position)<.01f;
        }

        static IEnumerator Transfer(CampusYardLink link)
        {
            InTransit=true;
            bool toYard=link.outward;
            var fade=FadeController.Instance;
            var session=link.map.sessionState;
            string spawn=link.door.targetSpawnPointId;
            var pm=PlayerManager.Instance;
            GameplayInputGate.Acquire(lease);
            pm.SetInputLocked(true);
            try
            {
                yield return fade.FadeIn(.17f);
                if(link==null || !link.Allowed(true) || link.map.sessionState!=session)yield break;
                GameBootstrapper.SetSharedSession(session);
                Sfx.World.DoorOpen();
                var op=Load(toYard?Yard:School);
                if(op==null)yield break;
                yield return op;
                yield return null;
                if(!Place(toYard,session,spawn))
                {
                    if(toYard && Loadable(School))
                    {
                        var back=Load(School);
                        if(back!=null){yield return back;yield return null;}
                    }
                    if(!Place(false,session,"school_entry"))
                    {
                        GameApplicationRuntime.Instance.Recovery.Show("学校门口暂时无法到达，请从标题页重新读取。");
                        yield break;
                    }
                }
                yield return fade.FadeOut(.21f);
                Sfx.World.DoorClose();
            }
            finally
            {
                fade.SetAlpha(0);
                InTransit=false;
                pm.SetInputLocked(false);
                GameplayInputGate.Release(lease,true);
            }
        }
        static AsyncOperation Load(string path)
        {
            try{return SceneManager.LoadSceneAsync(path,LoadSceneMode.Single);}
            catch(Exception ex){Debug.LogWarning("校内房间暂不可用："+ex.Message);return null;}
        }
    }
}
