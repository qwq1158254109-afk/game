using StudentGrowth;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace AfterRain
{
    // No YardWalk, trial camera, second listener or movement polling in a real room.
    // Movement and interaction are delegated by the same RpgPlayerController as school.
    [DefaultExecutionOrder(-12)]
    public sealed class SchoolYardRoom : MonoBehaviour, ICampusYardFloor
    {
        public Font projectFont;
        public Sprite schoolClock,schoolBoard,treeMedium,treeLarge,leftBed,rightBed;
        public bool Reading {get;private set;}
        public RainState State {get;private set;}
        FullscreenMapSceneController map;
        RpgPlayerController student;
        GameSessionState session;
        CourtWorld world;
        YardCaption signs;
        CourtSounds sounds;
        MapInteractionTarget action;
        int readFrame;

        // The classroom sees the same painted surfaces, not another room, camera, player
        // or simulation. Coordinates are the real CourtWorld contact points in design pixels.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void RegisterWindow()
        {
            CampusWindowWipe.DrawView = (paint, crossed, read) =>
            {
                paint(Courtyard.Ground(),0,0,false);
                paint(Courtyard.Crossing(crossed ? 8 : 0),282,180,false);
                var post=Courtyard.Post();
                foreach (int x in RainSpace.Posts) paint(post,x-12,108,false);
                foreach (int y in RainSpace.WestPosts) paint(post,126,y-33,false);
                paint(Courtyard.Notice(read),417,231,false);
                int catX=crossed?333:250, catY=crossed?165:263;
                paint(RainActors.Cat(0),catX,catY,crossed);
            };
#if ENABLE_INPUT_SYSTEM
            // This assembly already references Input System; the runtime UI does not.
            CampusWindowWipe.ReadKeys = () =>
            {
                var k=Keyboard.current;
                if (k==null) return (Vector2.zero,false,false);
                int x=(k.rightArrowKey.isPressed || k.dKey.isPressed ? 1:0) -
                      (k.leftArrowKey.isPressed || k.aKey.isPressed ? 1:0);
                int y=(k.downArrowKey.isPressed || k.sKey.isPressed ? 1:0) -
                      (k.upArrowKey.isPressed || k.wKey.isPressed ? 1:0);
                return (new Vector2(x,y), k.zKey.wasPressedThisFrame, k.eKey.wasPressedThisFrame);
            };
#endif
        }

        void Awake()
        {
            var obj=new GameObject("院内互动");
            obj.transform.SetParent(transform,false);
            var point=obj.AddComponent<MapInteractionPoint>();
            point.interactionType=MapInteractionType.LocationAction;
            point.locationId="location_school";point.requiresUnlockedLocation=false;
            action=obj.AddComponent<MapInteractionTarget>();
            action.interactionPoint=point;
            action.interactionId="yard_here";
            action.unlimitedUses=true;action.consumeTimeOnInteraction=false;
            action.requireFacing=false;action.priority=3;
            action.interactionRange=4.55f;action.enabled=false;
        }

        public bool Bind(FullscreenMapSceneController owner,RpgPlayerController player)
        {
            if(owner==null || player==null || owner.gameObject!=gameObject ||
                !CampusYardLink.CanVisit(owner.sessionState) ||
                owner.cameraController?.targetCamera==null || projectFont==null ||
                schoolClock==null || schoolBoard==null || treeMedium==null ||
                treeLarge==null || leftBed==null || rightBed==null)return false;
            if(world!=null)return map==owner && session==owner.sessionState && student==player;
            map=owner;student=player;session=owner.sessionState;
            var sorter=student.GetComponent<MapObjectYSorter>();
            if(sorter==null || sorter.renderers==null || System.Array.IndexOf(sorter.renderers,student.spriteRenderer)<0)
                return false;
            if(!session.HasStoryFlag(CampusYardLink.Read))session.ClearStoryFlag(CampusYardLink.Told);
            State=new RainState {
                Time=7f,Read=session.HasStoryFlag(CampusYardLink.Read),
                Sent=session.HasStoryFlag(CampusYardLink.Told),
                Tapped=session.HasStoryFlag(CampusYardLink.Tapped),
                PlankAt=session.HasStoryFlag(CampusYardLink.Placed)?0f:-100f
            };
            try{world=CourtWorld.BindSchool(transform,player,map.cameraController.targetCamera);}
            catch(System.ArgumentException ex)
            {
                Debug.LogWarning("天井角色或相机规格不匹配："+ex.Message);
                return false;
            }
            world.Furnish(schoolClock,schoolBoard,treeMedium,treeLarge,leftBed,rightBed);
            signs=new YardCaption(projectFont,false,transform);
            sounds=new CourtSounds(gameObject);
            sounds.Reset();
            world.Draw(State);
            return true;
        }

        public Vector2 Walk(Vector2 from,Vector2 to)
        {
            if(world==null || Reading || CampusYardLink.InTransit)return from;
            Vector2 start=world.FeetForRoot(from);
            var delta=world.FeetForRoot(to)-start;
            return world.RootForFeet(RainSpace.Walk(start,delta,State.Open,State.Act==4));
        }
        public bool SafeLanding(Vector2 root)
        {
            if(world==null || !float.IsFinite(root.x) || !float.IsFinite(root.y))return false;
            var p=world.FeetForRoot(root);
            return RainSpace.Allowed(p,State.Open) && (State.Act!=4 || RainSpace.OutsidePerformers(p));
        }

        public void Interact(MapInteractionTarget target)
        {
            if(target!=action || !action.isActiveAndEnabled || world==null || Reading ||
                !CampusYardLink.Ready(map) || !target.CanSelect(student.transform.position,student.FacingDirection))return;
            State.Feet=world.FeetForRoot(student.transform.position);
            if(State.Available==Spot.Gate){map.ReturnToStageMap();return;}
            Gesture g=State.Use();
            bool oldRead=session.HasStoryFlag(CampusYardLink.Read);
            switch(g)
            {
                case Gesture.Tap: session.SetStoryFlag(CampusYardLink.Tapped);break;
                case Gesture.Read:
                    session.SetStoryFlag(CampusYardLink.Read);
                    Reading=true;readFrame=Time.frameCount;
                    GameplayInputGate.Acquire(this);map.promptView?.ShowDefault();break;
                case Gesture.Move:
                    if(oldRead)session.SetStoryFlag(CampusYardLink.Told);break;
                case Gesture.Bridge: session.SetStoryFlag(CampusYardLink.Placed);break;
                case Gesture.None:return;
            }
            sounds.Step(State,g);
            if(g==Gesture.Tap || g==Gesture.Bridge || g==Gesture.Move || (g==Gesture.Read && !oldRead))
                GameApplicationRuntime.Instance.RequestCampusCheckpoint(session);
        }

        static bool Dismiss()
        {
#if ENABLE_INPUT_SYSTEM
            var k=Keyboard.current;
            return k!=null && (k.eKey.wasPressedThisFrame ||
                k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame);
#else
            return Input.GetKeyDown(KeyCode.E)||
                Input.GetKeyDown(KeyCode.Space)||Input.GetKeyDown(KeyCode.Return);
#endif
        }
        public bool StowNotice()
        {
            if(!Reading)return false;
            Reading=false;GameplayInputGate.Release(this,true);
            return true;
        }
        void Update()
        {
            if(world==null || student==null)return;
            if(Reading && Time.frameCount!=readFrame && !GameplayInputGate.IsHeldByOthers(this) && Dismiss())
                StowNotice();
            State.Feet=world.FeetForRoot(student.transform.position);
            var where=State.Available;
            action.enabled=!Reading && where!=Spot.None && CampusYardLink.Ready(map);
            if(!action.enabled)return;
            var anchor=where switch {
                Spot.Club=>RainSpace.Club,Spot.Company=>RainSpace.West,
                Spot.Playbill=>RainSpace.Bill,Spot.Plank=>RainSpace.Handle,_=>RainSpace.Gate
            };
            action.transform.position=world.RootForFeet(anchor);
            action.displayName=where==Spot.Gate?"离校，去阶段地图":State.Prompt;
            action.promptText="按 E："+action.displayName;
        }
        void LateUpdate()
        {
            if(world==null || student==null)return;
            State.Feet=world.FeetForRoot(student.transform.position);
            if(!GameplayInputGate.IsHeldByOthers(this))
                State.Step(Vector2.zero,Mathf.Min(Time.deltaTime,.08f),false);
            world.Draw(State);
            signs.Draw(State,Reading,true);
            if(!GameplayInputGate.IsHeldByOthers(this))sounds.Step(State,Gesture.None);
        }
        void OnDisable()
        {
            if(Reading)GameplayInputGate.Release(this,true);
            Reading=false;
        }
        void OnDestroy()
        {
            if(student!=null && ReferenceEquals(student.YardFloor,this))student.YardFloor=null;
            sounds?.Dispose();signs?.Dispose();world?.Dispose();world=null;
        }
    }
}
