using UnityEngine;
using UnityEngine.SceneManagement;
using System;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace AfterRain
{
    [DisallowMultipleComponent]
    public sealed class YardWalk : MonoBehaviour
    {
        [SerializeField] public Font projectFont;
        [SerializeField] RuntimeAnimatorController studentController;
        [SerializeField] Sprite studentIdle;
        [Header("天井 · 学校与公园的现有陈设")]
        [SerializeField] Sprite schoolClock,schoolBoard,treeMedium,treeLarge,leftBed,rightBed;
        CourtWorld world;
        YardCaption ui;
        CourtSounds sound;
        bool loading,ready;
        public RainState State {get;private set;}
        public bool ReadingNotice {get;private set;}
        public const string TitleScene="MainMenuScene";
        bool HasTitle => Application.CanStreamedLevelBeLoaded(TitleScene);
        void Awake()
        {
            if(studentController==null || studentIdle==null)
            {
                Debug.LogError("雨后天井缺少小满的学校动画控制器或 PinkPlayer64 正面帧。请重新打开 AfterRainYard 场景。",this);
                enabled=false;return;
            }
            world=new CourtWorld(transform,studentController,studentIdle);
            world.Furnish(schoolClock,schoolBoard,treeMedium,treeLarge,leftBed,rightBed);
            sound=new CourtSounds(gameObject);
            if(projectFont==null)projectFont=Resources.Load<Font>("FusionPixel12pxProportionalSC");
            ui=new YardCaption(projectFont,HasTitle,transform);
            Again();
        }
        public void Again()
        {
            ReadingNotice=false;
            State=new RainState();
            world.Draw(State);ui.Draw(State);
            sound.Reset();
            ready=false;
        }
        public void Tick(Vector2 move,float seconds,bool running,bool act)
        {
            // Keep time and the troupe moving while the player examines the paper.
            bool fixedFeet=ReadingNotice || (act && State.Available==Spot.Playbill);
            State.Step(fixedFeet?Vector2.zero:move,seconds,running);
            Gesture detail=Gesture.None;
            if(act)
            {
                if(ReadingNotice)ReadingNotice=false; // consume this key before any other action
                else
                {
                    detail=State.Use();
                    ReadingNotice=detail==Gesture.Read;
                }
            }
            world.Draw(State,running && !fixedFeet);ui.Draw(State,ReadingNotice);sound.Step(State,detail);
        }
        void Update()
        {
            if(loading || State==null)return;
            float x=0,y=0;
            bool act=false,run=false,restart=false,back=false;
#if ENABLE_INPUT_SYSTEM
            var k=Keyboard.current;
            if(k!=null)
            {
                x=(k.dKey.isPressed||k.rightArrowKey.isPressed?1:0)-(k.aKey.isPressed||k.leftArrowKey.isPressed?1:0);
                y=(k.sKey.isPressed||k.downArrowKey.isPressed?1:0)-(k.wKey.isPressed||k.upArrowKey.isPressed?1:0);
                act=k.eKey.wasPressedThisFrame||k.spaceKey.wasPressedThisFrame||k.enterKey.wasPressedThisFrame;
                run=k.leftShiftKey.isPressed||k.rightShiftKey.isPressed;
                restart=k.rKey.wasPressedThisFrame;
                back=(HasTitle&&k.tabKey.wasPressedThisFrame)||k.escapeKey.wasPressedThisFrame;
            }
#else
            x=(Input.GetKey(KeyCode.D)||Input.GetKey(KeyCode.RightArrow)?1:0)-(Input.GetKey(KeyCode.A)||Input.GetKey(KeyCode.LeftArrow)?1:0);
            y=(Input.GetKey(KeyCode.S)||Input.GetKey(KeyCode.DownArrow)?1:0)-(Input.GetKey(KeyCode.W)||Input.GetKey(KeyCode.UpArrow)?1:0);
            act=Input.GetKeyDown(KeyCode.E)||Input.GetKeyDown(KeyCode.Space)||Input.GetKeyDown(KeyCode.Return);
            run=Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift);restart=Input.GetKeyDown(KeyCode.R);
            back=Input.GetKeyDown(KeyCode.Escape)||(HasTitle&&Input.GetKeyDown(KeyCode.Tab));
#endif
            if(!ready){ready=true;return;}
            if(ReadingNotice && back){Tick(Vector2.zero,0,false,true);return;}
            if(back || (act && State.Ended)) { Leave(); return; }
            if(State.Ended && restart){Again();return;}
            Tick(new Vector2(x,y),Mathf.Clamp(Time.unscaledDeltaTime,0,.08f),run,act);
        }
        void Leave()
        {
            if(HasTitle) { loading=true;SceneManager.LoadScene(TitleScene,LoadSceneMode.Single); }
            else
            {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying=false;
#else
                Application.Quit();
#endif
            }
        }
        void OnDestroy()
        {
            sound?.Dispose();world?.Dispose();ui?.Dispose();
        }
    }

    // Short original cues, no file downloads and no changes to the project's mixer or volume.
    internal sealed class CourtSounds : IDisposable
    {
        readonly AudioSource src;
        readonly AudioClip step,wood,paper,bridge,taps,phrase,exit;
        float foot,repeat;
        public CourtSounds(GameObject host)
        {
            src=host.AddComponent<AudioSource>();src.playOnAwake=false;src.spatialBlend=0;
            host.AddComponent<StudentGrowth.AudioChannelSource>().Configure(src,StudentGrowth.GameAudioChannel.Sfx,1f);
            step=Make("court",.06f,155,0,.23f);wood=Make("hall",.1f,240,0,.14f);
            paper=Make("paper",.19f,840,960,.67f);bridge=Make("plank",.58f,104,74,.24f);
            taps=Make("two beats",.52f,328,392,.03f);phrase=Make("reply",.72f,523.25f,659.25f,.006f);
            exit=Make("bell",1.1f,659.25f,523.25f,.001f);
        }
        static AudioClip Make(string name,float duration,float f,float second,float rough)
        {
            const int hz=22050;var rng=new System.Random(10);
            var samples=new float[(int)(hz*duration)];
            for(int t=0;t<samples.Length;t++){
                float s=t/(float)hz,split=duration*.48f; bool next=second>0&&s>=split;
                float offset=next?s-split:s;float pitch=next?second:f;
                float env=Mathf.Min(1,offset*260)*Mathf.Exp(-offset*8/duration);
                float phase=offset*pitch*(2*Mathf.PI);
                samples[t]=env*(.44f*Mathf.Sin(phase)+.14f*Mathf.Sin(phase*2.03f)+rough*((float)rng.NextDouble()-.5f));
            }
            var clip=AudioClip.Create(name,samples.Length,1,hz,false);clip.SetData(samples,0);return clip;
        }
        public void Reset(){src.Stop();foot=0;repeat=1.7f;}
        public void Step(RainState s,Gesture g)
        {
            if(g!=Gesture.None)
            {
                AudioClip c=g==Gesture.Tap?taps:g==Gesture.Bridge?bridge:g==Gesture.Read?paper:g==Gesture.Leave?exit:phrase;
                src.PlayOneShot(c,g==Gesture.Read?.22f:.31f);repeat=s.Time+2;
            }
            if(s.Ended)return;
            if(s.Moving && s.Stride>foot+15)
            {
                foot=s.Stride;
                bool timber=s.OnBridge||s.Feet.x<150||s.Feet.y<148;
                src.PlayOneShot(timber?wood:step,timber?.105f:.075f);
            }
            if(s.Time>repeat)
            {
                repeat=s.Time+(s.Act==2||s.Act==4?3.8f:5.5f);
                Vector2 source=s.Sent?RainSpace.West:RainSpace.Club;
                float distance=(source-s.Feet).magnitude;
                if(distance<182)src.PlayOneShot(s.Act>=2?phrase:taps,Mathf.Lerp(.16f,0,distance/185));
            }
        }
        public void Dispose()
        {
            foreach(var c in new[]{step,wood,paper,bridge,taps,phrase,exit})if(c!=null)UnityEngine.Object.Destroy(c);
        }
    }
}