using System;
using UnityEngine;
using System.Collections.Generic;

namespace AfterRain
{
    internal sealed class CourtWorld : IDisposable
    {
        readonly Transform parent;
        readonly HashSet<Sprite> sprites=new HashSet<Sprite>();
        readonly CourtRig rig;
        bool disposed;
        readonly Sprite[] window=new Sprite[2],friend=new Sprite[2],cats=new Sprite[2],planks=new Sprite[9],notice=new Sprite[2],lights=new Sprite[2];
        readonly SpriteRenderer shadow,kitten,catShadow,crossing,bill,lanterns;
        readonly SpriteRenderer[] cast=new SpriteRenderer[2],castShadow=new SpriteRenderer[2],sound=new SpriteRenderer[3],rings=new SpriteRenderer[9];
        readonly List<(SpriteRenderer renderer,int y)> posts=new List<(SpriteRenderer,int)>();
        readonly List<SpriteRenderer> trees=new List<SpriteRenderer>();
        static readonly Vector2[] splashes={new Vector2(183,205),new Vector2(224,219),new Vector2(268,204),new Vector2(333,209),new Vector2(361,218),new Vector2(408,216),new Vector2(446,205),new Vector2(534,178),new Vector2(503,284)};
        public Rect View=>rig.View;
        public Vector2 RootForFeet(Vector2 feet)=>rig.RootForFeet(feet);
        public Vector2 FeetForRoot(Vector2 position)=>rig.FeetForRoot(position);
        Sprite Keep(Sprite sp){sprites.Add(sp);return sp;}
        SpriteRenderer Layer(string label,Sprite sprite,float x,float y,int order)
        {
            var g=new GameObject(label);
            g.transform.SetParent(parent,false); g.transform.localPosition=CourtRig.Local(x,y);
            var r=g.AddComponent<SpriteRenderer>(); r.sprite=Keep(sprite);r.sortingLayerID=rig.Layer;r.sortingOrder=rig.Depth(order);
            return r;
        }
        public CourtWorld(Transform root,RuntimeAnimatorController controller,Sprite idle)
            : this(root,null,controller,idle) { }

        // Bind only the environment to an existing room. The school continues to own
        // its camera, controls, movement bounds, player, animator and audio listener.
        public static CourtWorld BindSchool(Transform root,StudentGrowth.RpgPlayerController player,Camera camera)
            => new CourtWorld(root,new CourtRig(root,player,camera),null,null);

        CourtWorld(Transform root,CourtRig schoolRig,RuntimeAnimatorController controller,Sprite idle)
        {
            parent=new GameObject("天井 · 布景").transform;
            parent.SetParent(root,false);
            rig=schoolRig??new CourtRig(parent,controller,idle);
            Layer("场地 · 放学后",Courtyard.Ground(),0,0,0);
            Sprite ripple=RainActors.Ring();
            for(int n=0;n<rings.Length;n++)rings[n]=Layer("水纹",ripple,splashes[n].x,splashes[n].y,2);
            for(int i=0;i<9;i++)planks[i]=Keep(Courtyard.Crossing(i));
            crossing=Layer("活动木板",planks[0],282,180,4);
            Sprite post=Courtyard.Post();
            foreach(int x in RainSpace.Posts)posts.Add((Layer("连廊支柱",post,x-12,108,146),146));
            foreach(int y in RainSpace.WestPosts)foreach(int x in new[]{48,138})posts.Add((Layer("西廊支柱",post,x-12,y-33,y+4),y+4));
            for(int i=0;i<2;i++){notice[i]=Keep(Courtyard.Notice(i==1));lights[i]=Keep(RainActors.Flag(i==1));}
            bill=Layer("演出节目单",notice[0],417,231,268);
            lanterns=Layer("西廊串灯",lights[0],45,112,106);
            Sprite shade=RainActors.Shadow();
            shadow=Layer("脚印",shade,0,0,8);
            for(int i=0;i<2;i++){
                window[i]=Keep(RainActors.Child(i+1,0,0,true));friend[i]=Keep(RainActors.Child(i+1,0,0));
                castShadow[i]=Layer("排练 · 落地",shade,0,0,8);
                cast[i]=Layer(i==0?"小乔":"社团同学",window[i],0,0,60);
                cats[i]=Keep(RainActors.Cat(i));
            }
            catShadow=Layer("小猫 · 落地",shade,0,0,8);catShadow.transform.localScale=new Vector3(.7f,.7f,1);
            kitten=Layer("雨棚底下的小猫",cats[0],0,0,233);
            Sprite note=RainActors.Sound();for(int i=0;i<sound.Length;i++)sound[i]=Layer("练习声",note,208,41,350);
            Layer("前景 · 垂枝",Courtyard.Foreground(),0,0,365);
        }
        // The same imported objects that appear in SchoolMapScene/ParkMapScene.
        // Their sizes are in half-resolution design coordinates, not the source file's PPU.
        SpriteRenderer Prop(Sprite art,string label,float x,float y,float w,int order)
        {
            if(art==null){Debug.LogError("天井缺少场景引用："+label);return null;}
            float units=w/art.rect.width;
            var offset=(art.pivot-art.rect.size*.5f)*units;
            var r=Layer(label,null,x+offset.x,y-offset.y,order);
            r.sprite=art;
            r.transform.localScale=Vector3.one*(units*art.pixelsPerUnit/16f);
            return r;
        }
        public void Furnish(Sprite clock,Sprite board,Sprite tree,Sprite tallTree,Sprite bedA,Sprite bedB)
        {
            Prop(clock,"教学楼 · 挂钟",263,46,20,3);
            Prop(board,"活动栏 · 软木板",426,243,54,267);
            Prop(bedA,"花圃 · 西",216,177,111,183);
            var eastBed=Prop(bedB,"花圃 · 东",408,177,111,183);
            if(eastBed!=null)eastBed.flipX=true;
            trees.Add(Prop(tree,"天井 · 西树",186,130,48,161));
            trees.Add(Prop(tallTree,"天井 · 东树",422,135,51,161));
            Prop(tree,"边界 · 西北",10,79,56,368);Prop(tallTree,"边界 · 西",11,208,56,368);
            Prop(tree,"边界 · 西南",16,339,62,368);Prop(tallTree,"边界 · 东",634,175,66,368);
            Prop(tree,"边界 · 东南",623,342,58,368);
            Prop(tree,"校门 · 东侧",624,55,50,35);
        }
        public void Resize()=>rig.Resize();
        void Position(SpriteRenderer s,Vector2 p,int plus=0)
        {
            s.transform.localPosition=CourtRig.Local(p.x,p.y);s.sortingOrder=rig.Depth(Mathf.RoundToInt(p.y)+plus);
        }
        public void Draw(RainState s,bool running=false)
        {
            if(disposed || !rig.Sync(s,running))return;
            Resize();
            shadow.transform.localPosition=CourtRig.Local(s.Feet.x,s.Feet.y);
            shadow.sortingOrder=rig.Depth(5);
            int stage=s.Open?8:Mathf.Clamp(Mathf.FloorToInt(s.Extend*8),0,7);
            crossing.sprite=planks[stage];
            bill.sprite=notice[s.Read?1:0];
            float flick=s.Read?Mathf.Exp(-(s.Time-s.ReadAt)*5)*Mathf.Sin((s.Time-s.ReadAt)*16)*2.1f:Mathf.Sin(s.Time*3)*.45f;
            bill.transform.localPosition=CourtRig.Local(417,231+flick);
            lanterns.sprite=lights[s.Travel>.74f?1:0];
            foreach(var (post,order) in posts)
            {
                var p=post.transform.localPosition;
                bool behind=Mathf.Abs(p.x*16+12-s.Feet.x)<16 && s.Feet.y<=order && s.Feet.y>order-42;
                post.color=behind?new Color(1,1,1,.48f):Color.white;
            }
            foreach(var tree in trees)
            {
                if(tree==null)continue;
                float x=tree.transform.localPosition.x*16;
                bool behind=Mathf.Abs(x-s.Feet.x)<32 && s.Feet.y>103 && s.Feet.y<162;
                tree.color=behind ? new Color(1,1,1,.38f) : Color.white;
            }
            // Actors can leave their window and take the real west arcade route after the player speaks up.
            for(int n=0;n<2;n++)
            {
                float t=Mathf.Clamp01(s.Travel*1.16f-n*.16f);
                bool inside=!s.Sent || t<.24f;
                float bob=(s.Act>=2?1.65f:.65f)*Mathf.Sin(s.Time*5+n*2);
                Vector2 pos;
                if(inside)
                {
                    pos=new Vector2(190+n*25,84+bob);
                    if(s.Sent)pos.x-=Mathf.Clamp01(t/.24f)*23;
                    cast[n].sprite=window[n];castShadow[n].enabled=false;
                    float a=s.Sent?Mathf.Clamp01((.24f-t)/.064f):1;
                    cast[n].color=new Color(1,1,1,a);
                }
                else
                {
                    Vector2 door=new Vector2(125,90),corner=new Vector2(65+48*n,108);
                    pos=t<.54f?Vector2.Lerp(door,corner,(t-.24f)/.3f):Vector2.Lerp(corner,new Vector2(65+48*n,161), (t-.54f)/.46f);
                    cast[n].sprite=friend[n];castShadow[n].enabled=true;
                    castShadow[n].transform.localPosition=CourtRig.Local(pos.x,pos.y);castShadow[n].sortingOrder=rig.Depth(5);
                    pos.y+=bob;cast[n].color=new Color(1,1,1,Mathf.Clamp01((t-.24f)/.035f));
                }
                Position(cast[n],pos,-1);
            }
            for(int i=0;i<sound.Length;i++)
            {
                float p=Mathf.Repeat(s.Time*(s.Act>=2?.72f:.48f)+i*.43f,1);
                bool west=s.Act==4;
                sound[i].enabled=s.Act!=3 && (i==0 || s.Act>=2) && p<.72f;
                sound[i].transform.localPosition=CourtRig.Local((west?90:223)+Mathf.Sin(p*6+i*2)*7,(west?130:54)-p*28);
                sound[i].color=new Color(1,1,1,Mathf.Clamp01((.72f-p)*5));
                sound[i].transform.localScale=Vector3.one*(i==0?.75f:.5f);
            }
            float ct=s.Placed?Mathf.Max(0,s.Time-s.PlankAt-.7f):0;
            var cat=ct<1.6f?Vector2.Lerp(new Vector2(250,263),new Vector2(321,253),ct/1.6f):
                    Vector2.Lerp(new Vector2(321,253),new Vector2(333,165),(ct-1.6f)/2.1f);
            bool crossingCat=ct>0 && ct<3.7f;
            kitten.sprite=cats[crossingCat?(int)(ct*9)%2:0];
            kitten.flipX=ct>3.7f;
            catShadow.transform.localPosition=CourtRig.Local(cat.x,cat.y);catShadow.sortingOrder=rig.Depth(6);
            if(crossingCat)cat.y-=Mathf.Abs(Mathf.Sin(ct*13))*1.5f;
            Position(kitten,cat,0);
            for(int i=0;i<rings.Length;i++){
                float t=Mathf.Repeat(s.Time*(.34f+.07f*(i%3))+i*.24f,1);
                var ring=rings[i];ring.transform.localScale=Vector3.one*(.2f+t*1.1f);
                ring.color=new Color(1,1,1,(1-t)*.85f);
            }
        }
        public void Dispose()
        {
            if(disposed)return;
            disposed=true;
            if(parent!=null){parent.gameObject.SetActive(false);UnityEngine.Object.Destroy(parent.gameObject);}
            foreach(var sp in sprites)if(sp!=null)
            {
                var tex=sp.texture;
                UnityEngine.Object.Destroy(sp);UnityEngine.Object.Destroy(tex);
            }
            sprites.Clear();
        }
    }
}
