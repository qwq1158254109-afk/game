using System;
using StudentGrowth;
using UnityEngine;

namespace AfterRain
{
    // The title-screen trial owns its camera and character. A school room can instead
    // borrow both, sampling the live pose without taking input or writing transforms.
    internal sealed class CourtRig
    {
        readonly Transform origin;
        readonly RpgPlayerController player;
        readonly MapObjectYSorter sorter;
        readonly Camera camera;
        readonly SpriteRenderer actor;
        readonly Animator animator;
        readonly float soleOffset;
        readonly bool borrowed;
        int lastWidth,lastHeight;

        static readonly int MoveX=Animator.StringToHash("MoveX"),MoveY=Animator.StringToHash("MoveY");
        static readonly int Speed=Animator.StringToHash("Speed"),IsMoving=Animator.StringToHash("IsMoving");
        static readonly int Moving=Animator.StringToHash("Moving");

        // Each PinkPlayer64 frame has one transparent row below the feet.
        static float Offset(Sprite sprite,float scale) => (sprite.pivot.y-1f)*scale/sprite.pixelsPerUnit;
        internal static Vector3 Local(float x,float y) =>
            new Vector3(Mathf.Round(x*2)/32f,(RainSpace.Height-Mathf.Round(y*2)*.5f)/16f,0);

        public CourtRig(Transform root,RpgPlayerController student,Camera existing)
        {
            if(root==null || student==null || existing==null || !existing.orthographic)
                throw new ArgumentException("A top-down room needs an existing orthographic camera and player.");
            if(root.rotation!=Quaternion.identity || root.lossyScale!=Vector3.one)
                throw new ArgumentException("The room origin may translate, not rotate or rescale.");
            origin=root;player=student;camera=existing;borrowed=true;
            actor=student.spriteRenderer;
            sorter=student.GetComponent<MapObjectYSorter>();
            if(actor==null || actor.transform!=student.transform || actor.sprite==null ||
               actor.sprite.rect.height!=64 || actor.sprite.rect.width!=64 || actor.sprite.pixelsPerUnit!=32 ||
               sorter==null || !sorter.enabled || sorter.useRendererCenterAsSortY || sorter.orderScale<=0)
                throw new ArgumentException("Unsupported school sprite, pivot or depth rig.");
            soleOffset=Offset(actor.sprite,actor.transform.lossyScale.y);
        }

        public CourtRig(Transform root,RuntimeAnimatorController controller,Sprite idle)
        {
            origin=root;
            var camObj=new GameObject("天井 · 正交相机");
            camObj.transform.SetParent(root,false);camObj.transform.localPosition=new Vector3(20,11.25f,-10);
            camera=camObj.AddComponent<Camera>();camera.orthographic=true;camera.orthographicSize=11.25f;
            camera.allowHDR=false;camera.allowMSAA=false;camera.clearFlags=CameraClearFlags.SolidColor;
            camera.backgroundColor=YardInk.Ink(0x243b38);camera.tag="MainCamera";
            if(UnityEngine.Object.FindAnyObjectByType<AudioListener>()==null)camObj.AddComponent<AudioListener>();
            var matte=new GameObject("天井 · 画幅衬底");matte.transform.SetParent(root,false);
            var blank=matte.AddComponent<Camera>();blank.cullingMask=0;blank.clearFlags=CameraClearFlags.SolidColor;
            blank.backgroundColor=YardInk.Ink(0x1c302d);blank.depth=camera.depth-1;blank.allowHDR=false;
            actor=new GameObject("小满").AddComponent<SpriteRenderer>();
            actor.transform.SetParent(root,false);actor.sprite=idle;
            const float schoolScale=1.25f;
            actor.transform.localScale=Vector3.one*schoolScale;
            soleOffset=Offset(idle,schoolScale);
            animator=actor.gameObject.AddComponent<Animator>();
            animator.runtimeAnimatorController=controller;
            animator.updateMode=AnimatorUpdateMode.UnscaledTime;
            Resize();
        }

        public int Layer => actor.sortingLayerID;
        public Rect View => camera.pixelRect;
        public void Resize()
        {
            if(borrowed)return;
            int w=Screen.width,h=Screen.height;
            if(w==lastWidth && h==lastHeight)return;
            lastWidth=w;lastHeight=h;
            float scale=Mathf.Min(w/640f,h/360f);
            camera.pixelRect=new Rect(Mathf.Round((w-640*scale)/2),Mathf.Round((h-360*scale)/2),640*scale,360*scale);
        }

        public Vector2 RootForFeet(Vector2 feet) =>
            (Vector2)origin.position+new Vector2(feet.x/16f,(RainSpace.Height-feet.y)/16f+soleOffset);
        public Vector2 FeetForRoot(Vector2 position)
        {
            var local=position-(Vector2)origin.position;
            return new Vector2(local.x*16f,RainSpace.Height-(local.y-soleOffset)*16f);
        }

        // Sort the props against the real player's existing sorter, never disable it
        // or override its per-frame result. Trial props use their original draw order.
        public int Depth(int order)
        {
            if(!borrowed)return order;
            float y=origin.position.y+(RainSpace.Height-order+1)/16f+soleOffset+sorter.sortYOffset;
            return MapObjectYSorter.CalculateSortingOrder(y,sorter.baseOrder,sorter.orderScale);
        }

        public bool Sync(RainState state,bool running)
        {
            if(borrowed)
            {
                if(player==null || actor==null || sorter==null || camera==null)return false;
                state.Feet=FeetForRoot(player.transform.position);
                var facing=player.FacingDirection;
                state.Face=new Vector2(facing.x,-facing.y);
                state.Moving=player.IsMoving;
                return true;
            }
            bool side=Mathf.Abs(state.Face.x)>.5f;
            animator.SetFloat(MoveX,side?Mathf.Sign(state.Face.x):0);
            animator.SetFloat(MoveY,side?0:-Mathf.Sign(state.Face.y));
            animator.SetFloat(Speed,state.Moving?(running?2:1):0);
            animator.SetBool(IsMoving,state.Moving);
            animator.SetBool(Moving,state.Moving);
            actor.transform.localPosition=Local(state.Feet.x,state.Feet.y)+Vector3.up*soleOffset;
            actor.sortingOrder=Mathf.RoundToInt(state.Feet.y)+1;
            return true;
        }
    }
}
