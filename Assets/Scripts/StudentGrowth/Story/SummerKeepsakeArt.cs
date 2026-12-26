using System.Collections.Generic;
using UnityEngine;
namespace StudentGrowth
{
    // Drawn on one 24-pixel grid. Transparent negative space survives at native HUD size.
    internal static class SummerKeepsakeArt
    {
        static readonly Dictionary<string,Sprite> Cache=new Dictionary<string,Sprite>();
        static readonly Color32 ink=new Color32(55,43,42,255), white=new Color32(255,249,224,255),
            blueWhite=new Color32(228,239,241,255), shade=new Color32(134,161,177,255),
            blue=new Color32(87,114,142,255), gold=new Color32(227,171,73,255),
            red=new Color32(181,94,76,255), paper=new Color32(239,205,146,255);
        public static Sprite Get(string key)
        {
            if(Cache.TryGetValue(key,out var cached)&&cached) return cached;
            const int n=24;
            var px=new Color32[n*n];
            void Dot(int x,int y,Color32 c){if((uint)x<n && (uint)y<n)px[(n-1-y)*n+x]=c;}
            void Line(Color32 c,int x,int y,int a,int b){
                int dx=Mathf.Abs(a-x),dy=-Mathf.Abs(b-y),sx=x<a?1:-1,sy=y<b?1:-1,e=dx+dy;
                while(true){Dot(x,y,c);if(x==a && y==b)break;int e2=e*2;
                    if(e2>=dy){e+=dy;x+=sx;}if(e2<=dx){e+=dx;y+=sy;}}
            }
            void Poly(Color32 c,params int[] p){
                int len=p.Length;
                for(int y=0;y<n;y++)for(int x=0;x<n;x++){bool inside=false;float X=x+.5f,Y=y+.5f;
                    for(int i=0,j=len-2;i<len;j=i,i+=2){
                        int ax=p[i],ay=p[i+1],bx=p[j],by=p[j+1];
                        if((ay>Y)!=(by>Y) && X<(float)(bx-ax)*(Y-ay)/(by-ay)+ax) inside=!inside;}
                    if(inside)Dot(x,y,c);}
                for(int i=0,j=len-2;i<len;j=i,i+=2) Line(c,p[i],p[i+1],p[j],p[j+1]);
            }
            void Box(Color32 c,int x,int y,int w,int h){for(int j=0;j<h;j++)for(int i=0;i<w;i++)Dot(x+i,y+j,c);}
            if(key=="summer_plane"){
                Poly(ink,1,11,21,3,23,3,22,6,17,20,15,21,11,18,7,21,6,20,6,15,1,13);
                Poly(blueWhite,3,12,21,5,9,14,7,14); Poly(shade,7,15,19,7,11,16,7,19);
                Poly(white,10,15,21,6,16,19); Line(blue,10,16,15,19);
            }else if(key=="summer_map_paper"){
                Poly(ink,2,7,8,4,15,6,20,3,22,17,16,20,9,18,3,21);
                Poly(paper,3,8,8,6,9,17,4,19); Poly(white,9,6,14,8,16,18,10,16);
                Poly(paper,15,8,19,5,20,16,17,18);
                Line(red,5,15,9,12);Line(red,9,12,13,13);Line(red,13,13,17,10);Dot(18,9,red);
            }else if(key=="summer_brass_snap"){
                Poly(ink,3,10,7,5,15,4,20,8,21,15,17,20,8,20,3,16);
                Poly(gold,5,10,8,7,14,6,18,9,19,14,16,18,9,18,5,15);
                Poly(paper,7,10,10,8,14,8,16,10,11,10,8,13);
                Poly(ink,8,14,10,11,14,11,16,14,14,16,10,16); Box(shade,11,13,3,2);
            }else if(key=="summer_eraser"){
                Poly(ink,2,13,10,5,17,5,22,10,22,14,14,21,7,20,2,16);
                Poly(paper,4,13,11,7,16,7,20,10,13,16,8,16);Poly(red,4,15,9,17,13,18,14,19,8,18,4,16);
                Poly(shade,14,16,20,11,20,14,15,18);Line(white,7,12,12,8);
            }else if(key=="summer_truck_print" || key=="summer_group_print" || key==GrowthFarewell.PhotoItem){
                Box(ink,2,4,20,16);Box(white,3,5,18,14);Box(shade,4,6,16,10);Box(blue,4,14,16,2);
                if(key=="summer_truck_print"){Box(white,6,9,8,4);Box(red,14,10,3,3);Box(ink,8,13,2,2);Box(ink,15,13,2,2);}
                else{foreach(int x in new[]{6,10,14}){Box(paper,x,8,2,2);Box(ink,x,10,3,3);}Box(red,10,11,3,2);}
                Box(paper,12,17,6,1);
            }else if(key==GrowthFarewell.SignedItem){
                Box(ink,4,3,16,18);Box(paper,5,4,14,16);Line(shade,7,9,16,9);
                Line(ink,7,14,10,11);Line(ink,10,11,11,15);Line(ink,11,15,15,12);Dot(16,12,red);
            }else if(key=="summer_letter"){
                Box(ink,2,5,20,15);Box(white,3,6,18,13);Line(paper,3,18,10,12);Line(paper,20,18,14,12);
                Line(ink,3,7,11,13);Line(ink,12,13,20,7);Box(red,10,12,4,3);
            }else return null;
            var tex=new Texture2D(n,n,TextureFormat.RGBA32,false){name=key,filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.HideAndDontSave};
            tex.SetPixels32(px);tex.Apply(false,true);
            var sp=Sprite.Create(tex,new Rect(0,0,n,n),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);
            sp.name=key;sp.hideFlags=HideFlags.HideAndDontSave;Cache[key]=sp;return sp;
        }
    }
}
