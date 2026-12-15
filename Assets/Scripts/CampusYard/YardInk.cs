using UnityEngine;
using System;

namespace AfterRain
{
    // Small, unfiltered pixel surfaces. All brushes use integer positions, not scaled image captures.
    internal sealed class YardInk
    {
        public readonly int W,H;
        readonly Color32[] data;
        readonly System.Random rng;
        public YardInk(int width=RainSpace.Width,int height=RainSpace.Height,int seed=26)
        {
            W=width;H=height;data=new Color32[W*H]; rng=new System.Random(seed);
        }
        public int N(int lo,int hi) => rng.Next(lo,hi+1);
        public static Color32 Ink(int rgb,byte a=255) => new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,a);
        public void P(int x,int y,int color)
        {
            if((uint)x<(uint)W && (uint)y<(uint)H) data[(H-1-y)*W+x]=Ink(color);
        }
        public void B(int x,int y,int w,int h,int color,int alpha=255)
        {
            int x0=Math.Max(x,0),x1=Math.Min(W,x+w);
            var c=Ink(color,(byte)alpha);
            for(int j=Math.Max(y,0);j<Math.Min(H,y+h);j++)
            {
                int start=(H-1-j)*W;
                for(int i=start+x0;i<start+x1;i++)
                {
                    Color32 s=data[i];
                    if(alpha==255 || s.a==0){data[i]=c;continue;}
                    int inv=255-alpha;
                    data[i]=new Color32((byte)((s.r*inv+c.r*alpha)/255),(byte)((s.g*inv+c.g*alpha)/255),
                                        (byte)((s.b*inv+c.b*alpha)/255),(byte)(255-(255-s.a)*inv/255));
                }
            }
        }
        public void O(int x,int y,int rx,int ry,int color,int alpha=255)
        {
            if(ry<1){ B(x-rx,y,2*rx+1,1,color,alpha);return;}
            for(int d=-ry;d<=ry;d++)
            {
                int half=(int)(rx*Math.Sqrt(1-d*d/(double)(ry*ry))+.35);
                B(x-half,y+d,2*half+1,1,color,alpha);
            }
        }
        public void L(int x,int y,int x2,int y2,int c,int thickness=1,int alpha=255)
        {
            int dx=Math.Abs(x2-x),dy=-Math.Abs(y2-y), sx=x<x2?1:-1,sy=y<y2?1:-1,err=dx+dy;
            while(true)
            {
                B(x,y,thickness,thickness,c,alpha);
                if(x==x2 && y==y2)break;
                int twice=err*2;if(twice>=dy){err+=dy;x+=sx;} if(twice<=dx){err+=dx;y+=sy;}
            }
        }
        public void Oblong(int x,int y,int w,int h,int offset,int c,int alpha=255)
        {
            for(int j=0;j<h;j++)B(x+j*offset/h,y+j,w,1,c,alpha);
        }
        public void Edge(int x,int y,int w,int h,int c)
        {
            B(x,y,w,1,c);B(x,y+h-1,w,1,c);B(x,y,1,h,c);B(x+w-1,y,1,h,c);
        }
        public void Frame(int x,int y,int w,int h,int edge,int fill,int size=1)
        {
            B(x,y,w,h,edge); B(x+size,y+size,w-2*size,h-2*size,fill);
        }
        public void LineArc(int x,int y,int w,int h,int a,int b,int color)
        {
            for(int angle=a;angle<=b;angle++)
            {
                double t=angle*Math.PI/180;
                P(x+(int)Math.Round(w*Math.Cos(t)),y+(int)Math.Round(h*Math.Sin(t)),color);
            }
        }
        public void ClipBelow(int y) { Array.Clear(data,0,W*Mathf.Clamp(H-y,0,H)); }
        public Sprite Make(string name,float ppu=16f,float pivotX=0,float pivotY=1)
        {
            var tex=new Texture2D(W,H,TextureFormat.RGBA32,false,false)
            {
                wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Point,name=name
            };
            tex.SetPixels32(data);
            tex.Apply(false,true);
            var sp=Sprite.Create(tex,new Rect(0,0,W,H),new Vector2(pivotX,pivotY),ppu,0,SpriteMeshType.FullRect);
            sp.name=name;return sp;
        }
    }
}