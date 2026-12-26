using UnityEngine;
using UnityEngine.UI;
using static StudentGrowth.AutumnDayLife;

namespace StudentGrowth
{
    // Reuse the map, the painted football, and the game's input gate. No generated pixels.
    internal sealed class AutumnDailyMap : MonoBehaviour
    {
        FullscreenMapSceneController map;
        SpriteRenderer ball;
        float elapsed, duration;
        int born, station;
        bool live, flying, flipping; int frames;
        Texture2D sheet;float began; GameObject paperOverlay; RawImage paper;
        // The same three stances now sit at the eastern side of the relocated equipment room.
        static readonly Vector2 practiceStand=SchoolFieldLayout.PracticeStand;
        static readonly Vector3 targetWall=SchoolFieldLayout.PracticeWall;
        Vector3 origin, feetAt, bodyAt, reboundStart, reboundEnd;
        float displayFor, shown, resultPhase;int outcome;
        static AutumnDailyMap openInstance; static int escapeFrame=-2;
        internal static bool OwnEscape=>openInstance&&openInstance.live||escapeFrame==Time.frameCount;
        static bool Free(RpgPlayerController p,Vector2 center){
            if(!p||!p.bodyCollider||p.ClampMovePosition(center)!=center)return false;
            Physics2D.SyncTransforms();var box=p.bodyCollider.bounds;Vector2 offset=(Vector2)box.center-(Vector2)p.transform.position;
            foreach(var c in Physics2D.OverlapBoxAll(center+offset,(Vector2)box.size*.96f,0))if(c&&!c.isTrigger&&c.attachedRigidbody!=p.body&&!c.transform.IsChildOf(p.transform))return false;
            return true;}
        internal static void PlaceAtDesk(FullscreenMapSceneController m,RpgPlayerController p){
            var t=m.transform.Find(ClassDesk);if(!t||!p)return;
            foreach(float x in new[]{0f,-.35f,.35f,-.7f,.7f})foreach(float y in new[]{-.65f,-.35f,-.9f,0,.35f,-1.1f}){
                var at=(Vector2)t.position+new Vector2(x,y);if(!Free(p,at))continue;p.TeleportTo(at);p.SetFacingDirection(Vector2.up);return;}}
        static readonly Vector2 stanceStride=new Vector2(-.32f,-.16f);
        static bool TryStandRow(RpgPlayerController p,out Vector2 middle){
            // Reserve a short row with three genuinely walkable stances in front of the building.
            foreach(float down in new[]{0f,-.25f,-.5f,-.75f,-1f,-1.25f})foreach(float side in new[]{0f,-.25f,.25f,-.5f,.5f}){
                middle=practiceStand+new Vector2(side,down);
                if(Free(p,middle)&&Free(p,middle+stanceStride)&&Free(p,middle-stanceStride))return true;
            }
            middle=default;return false;
        }
        void PositionBall(int candidate){
            var p=map.playerController;Vector2 place=(Vector2)bodyAt+stanceStride*(candidate-1);
            if(!Free(p,place))return;station=candidate;p.TeleportTo(place);
            var bottom=p.bodyCollider.bounds.min.y;feetAt=new Vector3(p.transform.position.x+.22f,bottom+.09f,0);p.SetFacingDirection(targetWall-feetAt);ball.transform.position=feetAt;
        }
        internal static bool IsSpot(string id)=>id==ClassDesk||id==Gate||id==Wall;
        internal static void Install(FullscreenMapSceneController m){
            if(!Active(m.sessionState))return;
            string n=m.gameObject.scene.name;
            string id=n==CampusSchoolWalk.Classroom?ClassDesk:n==CampusFrontGate.SceneName?Gate:n==CampusSchoolWalk.Field?Wall:null;
            if(id!=null&&!m.transform.Find(id)){
                var t=new GameObject(id).AddComponent<MapInteractionTarget>();t.transform.SetParent(m.transform,false);
                // Classroom desk at window, existing south gate path, and north field brickwork.
                t.transform.position=id==ClassDesk?new Vector2(-5.72f,-.8f):id==Gate?new Vector2(.5f,-3.1f):practiceStand;
                t.interactionId=id;t.displayName=id==ClassDesk?"我的课桌":id==Gate?"校门口": "墙边的球";
                t.promptText="按 E · "+t.displayName;t.priority=23;t.requireFacing=t.consumeTimeOnInteraction=false;t.unlimitedUses=true;t.interactionRange=1.3f;
                if(id==Wall){var art=Resources.Load<Sprite>(SummerWorld.StreetBallStaticResource);
                    if(art){var r=new GameObject("Loose ball").AddComponent<SpriteRenderer>();r.transform.SetParent(t.transform,false);
                        r.transform.localPosition=new Vector3(.22f,-1.03f,0);r.sprite=art;r.sortingOrder=1200;}}
            }
        }
        internal static bool Available(FullscreenMapSceneController m,MapInteractionTarget t){
            return Active(m.sessionState)&&m.player&&t.gameObject.scene==m.gameObject.scene&&t.TrySelectionDistance(m.player.position,Vector2.zero,out _);
        }
        internal static void Open(FullscreenMapSceneController m,bool book){
            if(!Active(m.sessionState))return;
            var v=m.GetComponent<AutumnDailyMap>()??m.gameObject.AddComponent<AutumnDailyMap>();v.map=m;
            if(v.live)return;
            if(!book){
                var spot=m.transform.Find(Wall);
                if(!spot||!m.player||(spot.position-m.player.position).sqrMagnitude>9)return;
                v.ball=spot.GetComponentInChildren<SpriteRenderer>();if(!v.ball||!v.ball.sprite){GameToastView.Show("球还没放好。");return;}
                if(!TryStandRow(m.playerController,out var row)){GameToastView.Show("这里站不开，往器材室前面的空地挪挪。");return;}
                v.origin=v.ball.transform.position;v.bodyAt=row;v.station=1;v.flying=false;v.displayFor=0;v.feetAt=v.origin;v.PositionBall(1);
            }else{v.sheet=Resources.Load<Texture2D>("StudentGrowth/Art/AutumnDaily/Flipbook");
                if(!v.sheet){GameToastView.Show(Pages(D(m.sessionState)));return;}
                v.frames=Mathf.Clamp(D(m.sessionState).sketches,1,3);v.began=Time.unscaledTime;v.ShowPaper();}
            v.flipping=book;v.live=true;openInstance=v;v.born=Time.frameCount;GameplayInputGate.Acquire(v);
            if(!book)GameToastView.PracticeCue("← → 换站位；E 踢球 / 停球；Esc 收球");
        }
        static bool Key(KeyCode k,string name)=>MapInteractionConfirmView.Pressed(k,name);
        void Update(){
            if(!live||Time.frameCount<=born+1)return;
            if(!map||!Active(map.sessionState)||UnityEngine.SceneManagement.SceneManager.GetActiveScene()!=gameObject.scene){End(false);return;}
            if(GameplayInputGate.IsHeldByOthers(this)||PauseMenuRuntime.BlocksGameplayNavigation||SceneTransitionManager.HasActiveTransition)return;
            if(Key(KeyCode.Escape,"escapeKey")||flipping&&Key(KeyCode.E,"eKey")){escapeFrame=Time.frameCount;End(true);return;}
            if(flipping){UpdatePaper();return;}
            if(displayFor>0){shown+=Time.deltaTime;float t=Mathf.Clamp01(shown/displayFor);
                if(outcome<0)PutBallOnPath(Mathf.Lerp(resultPhase,1.13f,t));
                else ball.transform.position=Vector3.Lerp(reboundStart,reboundEnd,Mathf.SmoothStep(0,1,t));
                if(t>=1){displayFor=0;ball.transform.position=feetAt;}return;}
            if(!flying){
                int step=(Key(KeyCode.LeftArrow,"leftArrowKey")||Key(KeyCode.A,"aKey")?1:0)-(Key(KeyCode.RightArrow,"rightArrowKey")||Key(KeyCode.D,"dKey")?1:0);
                if(step!=0){PositionBall(Mathf.Clamp(station+step,0,2));GameToastView.PracticeCue(new[]{"贴近墙边","退开半步","退开一步"}[station]);}
                if(Key(KeyCode.E,"eKey"))Kick();
            }else Step(Time.deltaTime,Key(KeyCode.E,"eKey"));
        }
        internal void Kick(){
            if(!live||flipping||flying||displayFor>0)return;if(!Practice(map.sessionState,5,true,station)){GameToastView.Show("收球歇一会儿，也可以回家。");End(true);return;}
            GameToastView.PracticeCue("盯着球，回来时按 E 停球。");
            flying=true;elapsed=0;duration=.85f+.20f*station;
        }
        internal void Step(float seconds,bool trap){
            if(!flying)return;elapsed+=seconds;float p=elapsed/duration;
            PutBallOnPath(p);
            var d=D(map.sessionState);float window=Mathf.Min(.16f,.092f+.002f*(d.practiceMinutes/5));
            // Let a deliberately late E still meet a visibly escaping ball before an unanswered shot resolves.
            if(!trap&&p<=1+window+.19f)return;
            int result=Judge(p,window);d.lastBallResult=result;if(result==0)d.steady++;
            Touch(d);flying=false;displayFor=.58f;shown=0;outcome=result;resultPhase=p;
            reboundStart=ball.transform.position;reboundEnd=result==0?feetAt:reboundStart+(feetAt-targetWall).normalized*.70f;
            if(result==0)ball.transform.position=reboundStart=feetAt;
            GameToastView.PracticeCue(result<0?"脚抬早了，球还没回来。":result>0?"慢了半拍，球擦过鞋尖。":"鞋底轻轻一收，球停在脚边。");
            SummerRoute.Checkpoint(map.sessionState);map.RefreshHud();
        }
        void PutBallOnPath(float p){
            float u=p<=.47f?p/.47f:1-(p-.47f)/.53f;
            ball.transform.position=Vector3.LerpUnclamped(feetAt,targetWall,Mathf.Clamp(u,-.6f,1));
            ball.transform.rotation=Quaternion.Euler(0,0,Mathf.Round((feetAt-ball.transform.position).magnitude*120/15)*15);
        }
        void ShowPaper(){
            paperOverlay=new GameObject("Flipbook pages",typeof(RectTransform),typeof(Canvas));paperOverlay.transform.SetParent(transform,false);
            var c=paperOverlay.GetComponent<Canvas>();c.renderMode=RenderMode.ScreenSpaceOverlay;c.sortingOrder=18000;
            var leaf=new GameObject("Sketch on paper",typeof(RectTransform),typeof(RawImage));leaf.transform.SetParent(paperOverlay.transform,false);
            paper=leaf.GetComponent<RawImage>();paper.texture=sheet;paper.raycastTarget=false;UpdatePaper();
            Sfx.World.PageFlip();GameToastView.Show("拇指拨着纸角。按 E 或 Esc 合上。");
        }
        void UpdatePaper(){
            if(!paper)return;int frame=Mathf.FloorToInt((Time.unscaledTime-began)*4)%frames;
            int side=Mathf.Max(1,Mathf.FloorToInt(Mathf.Min(Screen.width,Screen.height)*.51f/128))*128;
            paper.rectTransform.sizeDelta=new Vector2(side,side);paper.uvRect=new Rect(frame/3f,0,1f/3,1);
        }
        void End(bool checkpoint){if(!live)return;live=flying=flipping=false;if(openInstance==this)openInstance=null;GameplayInputGate.Release(this,true);
            if(paperOverlay){paperOverlay.SetActive(false);Destroy(paperOverlay);paper=null;}if(ball){ball.transform.position=origin;ball.transform.rotation=Quaternion.identity;}if(checkpoint&&map){SummerRoute.Checkpoint(map.sessionState);map.RefreshHud();}}
        void OnDisable()=>End(false);
    }
}
