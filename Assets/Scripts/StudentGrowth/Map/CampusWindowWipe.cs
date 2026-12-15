using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static StudentGrowth.PrototypeUiKit;

namespace StudentGrowth
{
    /// <summary>
    /// A finger-width view through the real left classroom window. The backdrop is the same
    /// courtyard drawing used by SchoolYardRoom, never a loaded second scene or live actor.
    /// A draft lasts only while the pane is open; an accepted wipe is one bounded save entry.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CampusWindowWipe : MonoBehaviour
    {
        public const string PointId = "school_misted_window";
        const string Prefix = "campus_window_v1:";
        const int Cols = 40, Rows = 20, Bytes = Cols * Rows / 8, Scale = 4;
        const int X0 = 85, Y0 = 90, W = 800, H = 400;
        const int MapW = 40, MapH = 224;
        // Install from Assembly-CSharp. There is no reverse dependency from the runtime asmdef.
        public static Action<Action<Sprite,int,int,bool>,bool,bool> DrawView;
        public static Func<(Vector2 move, bool undo, bool keep)> ReadKeys;

        FullscreenMapSceneController map;
        MapInteractionTarget target;
        GameSessionState owner;
        string token, key;
        int day, opened;
        TimePeriod period;
        SpriteRenderer glass;
        Texture2D face, mist;
        RectTransform clip, finger;
        Text clue;
        Button undo;
        CampusJournalModal modal;
        readonly HashSet<Sprite> scenery = new HashSet<Sprite>();
        readonly List<byte[]> history = new List<byte[]>();
        readonly Color32[] pixels = new Color32[Cols * Rows * Scale * Scale];
        byte[] marks;
        bool dragging, walking;
        Vector2 cursor;

        internal static bool Available(GameSessionState s) => CampusWeekV2.IsActive(s)
            && s.HasStoryFlag(CampusWeekIdentity.SchoolStart) && s.HasStoryFlag(CampusWeekV2.Prologue)
            && !CampusWeekV2.IsComplete(s) && DrawView != null;
        internal static bool DoorOpen(GameSessionState s) => CampusYardLink.CanVisit(s)
            && SceneUtility.GetBuildIndexByScenePath(CampusYardLink.Yard)>=0
            && Application.CanStreamedLevelBeLoaded(CampusYardLink.Yard);
        static string Saved(GameSessionState s)
        {
            if (s?.storyFlags != null)
                foreach (var f in s.storyFlags)
                    if (f != null && f.Length==Prefix.Length+136 && f.StartsWith(Prefix,StringComparison.Ordinal))
                        return f;
            return null;
        }
        internal static bool Touched(GameSessionState s) => Saved(s)!=null;
        static byte[] ReadMask(string value)
        {
            if (value != null)
            {
                try
                {
                    var data=Convert.FromBase64String(value.Substring(Prefix.Length));
                    if (data.Length == Bytes) return data;
                }
                catch (FormatException) { /* A damaged optional mark never blocks the room. */ }
            }
            return new byte[Bytes];
        }
        static bool Clear(byte[] data,int x,int y)
        {
            int i = y * Cols + x;
            return (data[i>>3] & (1 << (i&7)))!=0;
        }

        internal static void Install(FullscreenMapSceneController host,GameObject shell)
        {
            if (!host || !shell || !Available(host.sessionState) || host.gameObject.scene.path!=CampusYardLink.School
                || host.GetComponentInChildren<CampusWindowWipe>(true) || !shell.TryGetComponent(out SpriteRenderer wall)
                || !wall.sprite) return;
            var go = new GameObject("左窗 · 玻璃上的雾");
            go.transform.SetParent(host.transform,false);
            go.transform.position = new Vector3(-10.1f,1.25f,0);
            var t=go.AddComponent<MapInteractionTarget>();
            t.interactionId=PointId;
            t.displayName="左侧窗玻璃";
            t.unlimitedUses=true; t.consumeTimeOnInteraction=false; t.requireFacing=false;
            t.priority=1; t.interactionRange=1.65f;
            var pane = go.AddComponent<CampusWindowWipe>();
            pane.map=host; pane.target=t;
            pane.MakeGlass(wall);
            pane.Restore(host.sessionState);
            pane.enabled=false; // idle glass needs no polling
        }

        void MakeGlass(SpriteRenderer wall)
        {
            // SchoolShell source pixels, independent of imported PPU and camera zoom.
            var edge=new GameObject("凝在玻璃上的水汽",typeof(SpriteRenderer));
            edge.transform.SetParent(wall.transform,false);
            var art=wall.sprite;
            edge.transform.localPosition=new Vector3((46f-art.pivot.x)/art.pixelsPerUnit,
                (art.rect.height-218f-art.pivot.y)/art.pixelsPerUnit,-.01f);
            glass=edge.GetComponent<SpriteRenderer>();
            face=Texture("玻璃",MapW,MapH);
            glass.sprite=Sprite.Create(face,new Rect(0,0,MapW,MapH),new Vector2(0,1),
                art.pixelsPerUnit,0,SpriteMeshType.FullRect);
            glass.sortingLayerID=wall.sortingLayerID;
            glass.sortingOrder=wall.sortingOrder+2;
        }

        void Restore(GameSessionState s)
        {
            key=Saved(s);
            marks=ReadMask(key);
            target.promptText=key==null ? "按 E：擦开春雨后的水汽" : "按 E：从擦过的地方再看一眼";
            var rgba=new Color32[MapW*MapH];
            // Inset each pane independently: the diagonal rail, central timber and left
            // curtain are already painted into SchoolShell. Do not glaze over their edges.
            for (int x=3;x<=34;x++)
            {
                if (x>=12 && x<=23)continue;
                int top=67-x*17/10, rail=118-x*19/10, lower=148-x*2, bottom=219-x*26/10;
                int u=x<=11 ? (x-3)*19/8 : 20+(x-24)*19/10;
                for (int y=top;y<bottom;y++)
                {
                    if (y>=rail && y<lower) continue;
                    int v=y<rail ? (y-top)*10/(rail-top) : 10+(y-lower)*10/(bottom-lower);
                    bool dry=Clear(marks,u,v);
                    bool drop=(7*x+11*y)%89<3;
                    // Warm sky and clustered young leaves reflected in the damp glass.
                    // Only the two inset panes receive colour; keep the saved wipe intact.
                    int crown = 10 + ((u / 4 * 7) % 5);
                    var haze = v < crown ? new Color32(173,212,200,149)
                        : (u / 3 + v / 2) % 3 == 0 ? new Color32(182,207,109,172)
                        : new Color32(132,175,100,155);
                    rgba[(MapH-1-y)*MapW+x]=dry ? default :
                        drop ? new Color32(255,249,211,245) : haze;
                }
            }
            face.SetPixels32(rgba); face.Apply(false,false);
        }
        static Texture2D Texture(string label,int width,int height) =>
            new Texture2D(width,height,TextureFormat.RGBA32,false)
                {name=label,wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Point,hideFlags=HideFlags.DontSave};

        bool Here(GameSessionState s) => map && target && Available(s) && map.playerController &&
            map.gameObject.scene == SceneManager.GetActiveScene() && ReferenceEquals(s,map.sessionState) &&
            ReferenceEquals(s,GameBootstrapper.SharedSession) && !SceneTransitionManager.HasActiveTransition &&
            !GameApplicationRuntime.BlocksGameplayNavigation && !AudioSettingsController.DisplayTransitionBlocked &&
            s.locationState?.currentLocationId=="location_school" && !s.BattleFlow.BlocksSave &&
            target.CanSelect(map.playerController.transform.position,map.playerController.FacingDirection);

        internal void Look(GameSessionState s)
        {
            if (modal || !Here(s) || GameplayInputGate.IsBlocked) return;
            owner=s; token=GameApplicationRuntime.CurrentRuntimeSessionId;
            day=CampusWeekV2.Day(s); period=CampusWeekV2.Moment(s);
            Restore(s);
            opened=Time.frameCount;
            cursor=new Vector2(19.5f,12.5f);
            dragging=walking=false;
            var root=NewRect((RectTransform)MapEventChoiceView.Ensure().transform,"ClassroomWindow");
            root.anchorMin=Vector2.zero; root.anchorMax=Vector2.one;
            root.offsetMin=root.offsetMax=Vector2.zero;
            modal=CampusJournalModal.Build(root,"窗边",new Vector2(W+32,H+112),true);
            modal.Closed+=Dismiss;
            try
            {
                BuildView();
                if (!modal.TryOpen(null,null)) { Dismiss(); return; }
                // The modal owns input now. Clear the old E text immediately; the player re-resolves it on release.
                if (map.promptView) map.promptView.ShowMessage(string.Empty);
                EventSystem.current?.SetSelectedGameObject(null);
                enabled=true;
            }
            catch (Exception ex)
            {
                Dismiss();
                Debug.LogWarning("窗外的景物暂时不能显示："+ex.Message);
                map.promptView?.ShowMessage("窗玻璃还蒙着一层雾。");
            }
        }

        void BuildView()
        {
            var sheet=modal.Sheet;
            // A picture frame made of actual window rails; no objective, score or completion meter.
            Solid(sheet,"外框",4,4,W+24,H+24,WoodDark);
            Solid(sheet,"木沿",7,7,W+18,H+18,Tan);
            Solid(sheet,"反光",8,8,W+16,3,Gold);
            Solid(sheet,"内框",12,12,W+8,H+8,Deep);
            clip=Place(sheet,"窗玻璃",16,16,W,H);
            clip.gameObject.AddComponent<RectMask2D>();
            DrawView(Paint,owner.HasStoryFlag(CampusYardLink.Placed),owner.HasStoryFlag(CampusYardLink.Read));
            mist=Texture("擦痕",Cols*Scale,Rows*Scale);
            var fog=Place(clip,"WindowMist",0,0,W,H).gameObject.AddComponent<RawImage>();
            fog.texture=mist;
            var events=fog.gameObject.AddComponent<EventTrigger>();
            void Bind(EventTriggerType type,Action<PointerEventData> action)
            {
                var e=new EventTrigger.Entry { eventID=type };
                e.callback.AddListener(data=>{if(data is PointerEventData p && p.button==PointerEventData.InputButton.Left && Active()) action(p);});
                events.triggers.Add(e);
            }
            Bind(EventTriggerType.PointerDown,p=>Swipe(p,true));
            Bind(EventTriggerType.Drag,p=>Swipe(p,false));
            Bind(EventTriggerType.PointerUp,p=>dragging=false);
            Bind(EventTriggerType.EndDrag,p=>dragging=false);
            foreach(int x in new[]{164,586})
            {
                Solid(clip,"窗棂",x,0,11,H,WoodDark);
                Solid(clip,"木纹",x+2,0,5,H,Tan);
                Solid(clip,"亮边",x+1,0,2,H,Gold);
            }
            finger=Place(clip,"指尖",0,0,24,24);
            for(int a=0;a<4;a++)
            {
                int x=a%2==0?0:21, y=a<2?0:21;
                Solid(finger,"角",x,y,3,3,Ink);
                Solid(finger,"边",x==0?x:x-4,y,7,2,PaperHi);
                Solid(finger,"边",x,y==0?y:y-4,2,7,PaperHi);
            }
            clue=CampusJournalUi.Label(sheet,"窗外",18,430,510,32,"",18,Ink,TextAnchor.MiddleLeft);
            CampusJournalUi.Label(sheet,"手势",18,462,514,31,
                "拖动或按方向键擦拭   ·   Esc 放弃本次擦痕   ·   不耗时",16,WoodDark,TextAnchor.MiddleLeft);
            undo=CampusJournalUi.Button(sheet,"WindowUndo",540,445,126,44,"撤回 Z",Undo);
            var keep=CampusJournalUi.Button(sheet,"WindowKeep",678,445,136,44,"收手 E",Keep,true);
            undo.navigation=keep.navigation=new Navigation { mode=Navigation.Mode.None };
            Refresh();
        }

        void Paint(Sprite sprite,int x,int y,bool flip)
        {
            if (!sprite) return;
            scenery.Add(sprite);
            float q=32f/sprite.pixelsPerUnit;
            var pic=Place(clip,sprite.name,(x-X0)*2-sprite.pivot.x*q,
                (y-Y0)*2-(sprite.rect.height-sprite.pivot.y)*q,sprite.rect.width*q,sprite.rect.height*q);
            var layer=pic.gameObject.AddComponent<Image>();
            layer.sprite=sprite;
            layer.raycastTarget=false;
            if(flip) {pic.localScale=new Vector3(-1,1,1);pic.anchoredPosition+=Vector2.right*pic.sizeDelta.x;}
        }

        bool Active() => modal && modal.IsOpen && opened!=Time.frameCount && !GameplayInputGate.IsHeldByOthers(modal)
            && Here(owner) && token==GameApplicationRuntime.CurrentRuntimeSessionId
            && day==CampusWeekV2.Day(owner) && period==CampusWeekV2.Moment(owner) && key==Saved(owner);

        void Update()
        {
            if (!modal || !modal.IsOpen) {enabled=false;return;}
            if (opened==Time.frameCount || GameplayInputGate.IsHeldByOthers(modal)) return;
            if (!Active()) { modal.Close();return; }
            if (ReadKeys==null) return;
            var keys=ReadKeys();
            if (keys.keep) { Keep();return; }
            if (keys.undo) { Undo();return; }
            if (dragging || keys.move==Vector2.zero) {walking=false;return;}
            Wipe(cursor+keys.move.normalized*(16*Mathf.Min(.1f,Time.unscaledDeltaTime)),!walking,false);
            walking=true;
        }

        void Swipe(PointerEventData p,bool start)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(clip,p.position,p.pressEventCamera,out var hit)) return;
            if(!start && !dragging)return;
            dragging=true;walking=false;
            Wipe(new Vector2(hit.x,-hit.y)/20f,start,start);
        }
        void Wipe(Vector2 next,bool begin,bool jump)
        {
            next.x=Mathf.Clamp(next.x,.5f,Cols-.5f);
            next.y=Mathf.Clamp(next.y,.5f,Rows-.5f);
            if (!begin && next==cursor) return;
            if (begin)
            {
                if (history.Count==24)history.RemoveAt(0);
                history.Add((byte[])marks.Clone());
            }
            if (jump)cursor=next;
            int n=Mathf.Max(1,Mathf.CeilToInt((next-cursor).magnitude));
            for (int k=0;k<=n;k++)
            {
                Vector2 p=Vector2.Lerp(cursor,next,(float)k/n);
                for (int y=Mathf.Max(0,(int)p.y-2);y<=Mathf.Min(Rows-1,(int)p.y+2);y++)
                for (int x=Mathf.Max(0,(int)p.x-2);x<=Mathf.Min(Cols-1,(int)p.x+2);x++)
                {
                    if ((new Vector2(x+.5f,y+.5f)-p).sqrMagnitude>4.84f) continue;
                    int i=y*Cols+x;
                    marks[i>>3]|=(byte)(1<<(i&7));
                }
            }
            cursor=next;
            Refresh();
        }
        void Undo()
        {
            if (!Active() || history.Count==0)return;
            dragging=walking=false;
            marks=history[history.Count-1];
            history.RemoveAt(history.Count-1);
            Refresh();
        }
        void Refresh()
        {
            // The same 40 x 20 mask drives the map glass, close-up and persisted view.
            int width=Cols*Scale,height=Rows*Scale;
            for (int j=0;j<height;j++)
            for (int i=0;i<width;i++)
            {
                int x=i/Scale,y=j/Scale;
                bool dry=Clear(marks,x,y);
                int seed=(i*13+j*19+(i/7)*(j/5))%313;
                byte a=(byte)(196+j/4+(i/7+j/12)%3*4);
                pixels[(height-1-j)*width+i]=dry ? default : seed<2 ? new Color32(255,250,216,213) :
                    seed<4 ? new Color32(132,163,140,208) : new Color32(209,226,196,a);
            }
            mist.SetPixels32(pixels); mist.Apply(false,false);
            undo.interactable=history.Count>0;
            finger.anchoredPosition=new Vector2(Mathf.Round(cursor.x*20)-12,12-Mathf.Round(cursor.y*20));
            bool crossed=owner.HasStoryFlag(CampusYardLink.Placed);
            bool plank=Clear(marks,22,13)&&Clear(marks,23,13);
            bool bill=Clear(marks,34,15)&&Clear(marks,34,14);
            bool cat=crossed ? Clear(marks,24,6) : Clear(marks,16,16);
            bool door=DoorOpen(owner);
            string lead="春雨刚停。擦开水汽，看看天井里什么在动。";
            if (bill) lead=owner.HasStoryFlag(CampusYardLink.Read) ? "改场的那一页，已经被你翻开了。"
                : "右边的告示翘起一角，隔着窗看不清字。";
            if (cat) lead=crossed ? "小橘猫已经跑到对岸去了。" : "小橘猫在积水前停了下来。";
            if (plank) lead=crossed ? "木板还搭着，水在下面流。"
                : door ? "木板卷在水边。教室右边的湿脚印通往天井。" : "水边的木板卷着，露出橙色的把手。";
            if (cat && plank) lead=crossed ? "小橘猫踩过你铺的木板，跑到对岸去了。"
                : door ? "小猫过不去。教室右边有一串湿脚印。" : "小猫绕着水走。旁边的木板还卷着。";
            clue.text=lead;
        }

        void Keep()
        {
            if (!Active()) return;
            var session=owner;
            var data=marks;
            var old=key;
            string value=Prefix+Convert.ToBase64String(data);
            bool changed=old!=value && Array.Exists(data,a=>a!=0);
            if (changed)
            {
                session.SetStoryFlag(value);
                if (old!=null)session.ClearStoryFlag(old);
                Restore(session);
            }
            modal.Close();
            if (!changed)return;
            map.RefreshHud();
            GameApplicationRuntime.Instance?.RequestCampusCheckpoint(session);
        }

        void Dismiss()
        {
            enabled=false;
            var previous=modal;
            modal=null;
            if (previous)
            {
                previous.Closed-=Dismiss;
                if(previous.IsOpen)previous.Close();
                Destroy(previous.gameObject);
            }
            history.Clear();
            foreach (var art in scenery) if(art){ Destroy(art.texture);Destroy(art); }
            scenery.Clear();
            if (mist) Destroy(mist);
            owner=null;
        }
        void OnDestroy()
        {
            Dismiss();
            if (glass) { if(glass.sprite)Destroy(glass.sprite); Destroy(glass.gameObject); }
            if (face)Destroy(face);
        }
    }
}
