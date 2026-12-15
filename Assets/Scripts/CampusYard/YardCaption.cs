using System;
using System.Collections.Generic;
using UnityEngine;

namespace AfterRain
{
    // Small world-space captions. The signs, contextual verb and speech stay inside the
    // same orthographic frame as the actors; changing viewport cannot move them apart.
    internal sealed class YardCaption : IDisposable
    {
        readonly Font font;
        readonly bool hasTitle;
        readonly Transform canvas;
        readonly Sprite dot;
        readonly List<SpriteRenderer> boxes=new List<SpriteRenderer>();
        readonly List<TextMesh> labels=new List<TextMesh>();
        int nBox,nText,order;
        public YardCaption(Font projectFont,bool title,Transform parent)
        {
            font=projectFont;hasTitle=title;
            var one=new YardInk(1,1);one.P(0,0,0xffffff);dot=one.Make("色块");
            canvas=new GameObject("校牌与近距离提示").transform;
            canvas.SetParent(parent,false);
        }
        void Box(float x,float y,float w,float h,int color,byte a=255)
        {
            if(nBox==boxes.Count)
            {
                var item=new GameObject("纸条").AddComponent<SpriteRenderer>();
                item.transform.SetParent(canvas,false);item.sprite=dot;boxes.Add(item);
            }
            var box=boxes[nBox++];box.enabled=true;
            box.transform.localPosition=new Vector3(x/16f,(360-y)/16f,0);
            box.transform.localScale=new Vector3(w,h,1);
            box.color=YardInk.Ink(color,a);box.sortingOrder=order++;
        }
        void Text(float x,float y,float w,float h,string value,float size,int color)
        {
            if(nText==labels.Count)
            {
                var item=new GameObject("校牌文字").AddComponent<TextMesh>();
                item.transform.SetParent(canvas,false);
                item.font=font;item.GetComponent<MeshRenderer>().sharedMaterial=font.material;
                item.anchor=TextAnchor.MiddleCenter;item.alignment=TextAlignment.Center;
                item.richText=false; item.characterSize=.3125f;
                labels.Add(item);
            }
            var label=labels[nText++];var renderer=label.GetComponent<MeshRenderer>();
            renderer.enabled=true;renderer.sortingOrder=order++;
            label.transform.localPosition=new Vector3((x+w*.5f)/16f,(360-y-h*.5f)/16f,0);
            label.fontSize=Mathf.RoundToInt(size*2);Color paint=YardInk.Ink(color);
            label.color=QualitySettings.activeColorSpace==ColorSpace.Linear?paint.linear:paint;label.text=value;
        }
        void End()
        {
            for(int i=nBox;i<boxes.Count;i++)boxes[i].enabled=false;
            for(int i=nText;i<labels.Count;i++)labels[i].GetComponent<MeshRenderer>().enabled=false;
        }
        public void Dispose()
        {
            if(dot!=null){var tex=dot.texture;UnityEngine.Object.Destroy(dot);UnityEngine.Object.Destroy(tex);}
        }
        void Strip(float x,float y,float w,float h,int c)
        {
            Box(x+1,y+2,w,h,0x0b201e,85);
            Box(x+1,y,w-2,h,c);Box(x,y+1,w,h-2,c);
        }
        void Sign(float x,float y,float w,float h,string line)
        {
            Strip(x,y,w,h,0x294443);Text(x,y-.5f,w,h,line,10,0xffe8a4);
        }
        public void Draw(RainState s,bool readingNotice=false,bool schoolRoom=false)
        {
            if(font==null)return;
            nBox=0;nText=0;order=schoolRoom?2000:51;
            if(!schoolRoom)Text(530,23,49,17,"校 门",12,0xffedb4);
            else if(!RainSpace.Near(s.Feet,new Vector2(490,84),29,42))Sign(475,66,31,13,"校门");
            if(!RainSpace.Near(s.Feet,RainSpace.Club,50,43))Sign(174,73,58,13,"广播剧社");
            if(!RainSpace.Near(s.Feet,new Vector2(65,89),30,40))Sign(50,73,30,13,"西廊");
            if(schoolRoom)Sign(108,320,40,13,"回教室");
            order=schoolRoom?2100:500;
            if(s.Ended)
            {
                Box(0,0,640,360,0x132d2f,106);
                Strip(125,128,390,111,0x233d3f);
                Box(127,130,386,107,0xffeec3);Box(139,171,362,1,0xd9ba83);
                Text(125,138,390,26,"放 学 了",18,0x844332);
                Text(125,176,390,23,s.LastLine,12,0x304948);
                Text(125,205,390,19,hasTitle?"R  再走一次          E  回主菜单":"R  再走一次          E  退出",11,0x935436);
                End();return;
            }
            if(readingNotice)
            {
                // Pin the paper above its stand; leave the student, stage and doorway visible.
                const float w=222,h=48;
                float x=RainSpace.Bill.x-76, y=Mathf.Min(RainSpace.Bill.y-100,s.Feet.y-96);
                Strip(x,y,w,h,0x493b32);
                Box(x+1,y+1,w-2,h-2,0xffedc0);Box(x+7,y+2,2,h-4,0xb15c40);
                Box(x+16,y+25,w-24,1,0xdebd84);
                Text(x+9,y+2,w-12,22,RainLines.Read,12,0x412e28);
                Text(x+9,y+26,w-12,19,"E / Esc  收起",11,0x74432e);
                End();return;
            }
            if(!schoolRoom && s.Time<6.5f && s.Stride==0 && s.Actions==0)
            {
                string guide=hasTitle?"方向键 / WASD 走动     Shift 跑     E 互动     Tab 回主菜单":"方向键 / WASD 走动     Shift 跑     E 互动     Esc 退出";
                Strip(145,333,350,20,0x2b4440);Text(145,333,350,20,guide,11,0xffecc4);
            }
            var where=s.Available;
            if(!schoolRoom && where!=Spot.None)
            {
                string verb=s.Prompt;
                float w=Mathf.Max(78,33+verb.Length*11);
                float x=Mathf.Clamp(s.Feet.x-w*.5f,6,634-w), y=Mathf.Min(309,s.Feet.y+8);
                if(s.Feet.y>300)y=s.Feet.y-64;
                Strip(x,y,w,19,0x223d3d); Box(x+3,y+3,16,13,0xf4c45e);
                Text(x+3,y+1,16,16,"E",11,0x392d2e);
                Text(x+21,y,w-22,19,verb,11,0xfff4d2);
            }
            string message=s.ShowToast?s.Toast:
                (where==Spot.Club || where==Spot.Company?s.HeardLine:"");
            if(message.Length>0)
            {
                float w=Mathf.Clamp(message.Length*12+23,132,410);
                float x=Mathf.Clamp(s.Feet.x-w/2,8,632-w);
                float y=s.Feet.y>300?s.Feet.y-95:Mathf.Clamp(s.Feet.y-69,8,252);
                if(s.Feet.y<207){ x=schoolRoom?225-w/2:193-w/2; y=schoolRoom?10:6; }
                // Do not obscure the folded handbill, the plank or the reader's hair.
                if(where==Spot.Playbill){x=Mathf.Clamp(RainSpace.Bill.x-w*.33f,350,632-w);y=Mathf.Min(191,s.Feet.y-70);}
                if(where==Spot.Company || (s.Sent && s.Feet.x<140)){x=167;y=93;}
                Strip(x,y,w,23,0x473a35);
                Box(x+1,y+1,w-2,21,0xffedbc);
                Text(x,y-.5f,w,23,message,12,0x503936);
            }
            End();
        }
    }
}