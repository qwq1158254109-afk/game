using UnityEngine;

namespace AfterRain
{
    // Prototype cast, drawn at 64x64. Their sprites do not use or recolour the existing protagonist.
    internal static class RainActors
    {
        const int Ink=0x342d39, Boot=0xa04135, Sole=0x542f34, Skin=0xf7c794, Blush=0xda865e;
        public static Sprite Child(int who,int facing,int phase,bool window=false)
        {
            var p=new YardInk(64,64);
            int bob=(phase==1||phase==3)?1:0;
            int y=5+bob;
            bool profile=facing==1,back=facing==2;
            int wool=who==0?0xfec43f:who==1?0xe36148:0x508d84;
            int light=who==0?0xffe477:who==1?0xffab73:0x8ec5a1;
            int shade=who==0?0xcc6f28:who==1?0xa1443a:0x326166;
            int hair=who==1?0x713a34:0x393142;
            int glint=who==1?0xb26040:0x625369;
            if(!window)
            {
                // Separately posed legs and heels. Only the lead boot contacts y=62.
                for(int i=0;i<2;i++)
                {
                    int d=(phase==1?1:phase==3?-1:0)*(i==0?1:-1);
                    int leg=profile?28+d*5:23+i*10;
                    int foot=62-(d<0?3:0);
                    p.B(leg,43,8,foot-42,Ink);p.B(leg+1,46,5,foot-47,i==1?0x45415a:0x675877);
                    p.Frame(leg-1,foot-8,10,8,Sole,Boot);
                    p.B(leg,foot-7,7,2,0xd95c40);
                    p.B(leg-(profile?0:i==0?2:0),foot-4,profile?13:10,5,Ink);
                    p.B(leg,foot-4,profile?11:9,3,0xc45139);p.B(leg+1,foot-4,4,1,0xffb06a);
                    p.B(leg,foot-1,profile?11:8,1,0xf3cf91);
                }
            }
            // Raincoat tapers at the neck and flares in two staggered hems.
            int w=profile?9:11;
            for(int j=0;j<21;j++)
            {
                int b=w+(j>12?2:0)-(j<2?2:0);int top=y+23+j;
                p.B(32-b,top,b*2+1,1,Ink);
                p.B(33-b,top,b*2-1,1,shade);p.B(33-b,top,b*2-5,1,wool);
                p.B(34-b,top,2,1,light);
            }
            p.B(32-w-1,y+41,w*2+3,2,shade);
            p.B(32-w,y+41,w+2,1,light);
            if(!back)
            {
                p.B(profile?38:32,y+28,1,13,shade);
                for(int a=29;a<40;a+=4)p.B(profile?37:31,y+a,2,2,0xfef2a0);
            }
            if(!profile)
            {
                for(int i=-1;i<=1;i+=2)
                {
                    int ax=i<0?17:42;
                    int ay=y+25+(phase==1?i:phase==3?-i:0);
                    p.Frame(ax,ay,6,14,Ink,i<0?wool:shade);p.B(ax+1,ay+1,3,3,light);
                    p.Frame(ax,ay+12,6,6,Ink,Skin);p.B(ax+1,ay+11,4,2,shade);
                }
            }
            if(profile)
            {
                p.Frame(17,y+24,10,17,Ink,0x3f6972);
                p.B(18,y+25,7,3,0x77a5a2);p.B(19,y+34,4,2,0xf1ad49);
                int d=phase==1?-3:phase==3?3:0;
                p.L(30,y+25,29+d,y+36,Ink,7);p.L(31,y+26,30+d,y+36,wool,5);
                p.Frame(30+d,y+37,6,6,Ink,Skin);
            }
            else if(back)
            {
                p.Frame(22,y+24,20,17,Ink,0x487280);p.B(23,y+25,18,5,0x86ad9a);
                p.Frame(24,y+33,16,6,Ink,0x67938f);p.B(29,y+29,5,4,0xd88e37);
                p.B(30,y+29,3,2,0xffdd91);
            }
            else
            {
                p.B(24,y+26,2,9,0x554144);p.B(39,y+26,2,9,0x554144);
                p.B(24,y+28,2,5,0x698f8b);p.B(39,y+28,2,5,0x698f8b);
                p.Frame(34,y+35,7,5,shade,wool);p.B(34,y+35,7,1,light);
            }
            // Hair is built of large asymmetrical clumps, with a small warm rim facing the sun.
            p.O(31,y+13,13,13,Ink);p.O(31,y+13,12,12,hair);
            p.O(25,y+9,7,6,hair);p.O(35,y+8,7,6,hair);
            if(who==1){p.O(20,y+14,5,6,Ink);p.O(20,y+13,4,5,hair);p.B(19,y+8,4,3,0xffba5c);}
            if(!back)
            {
                int fx=profile?36:32; int fw=profile?8:10;
                p.O(fx,y+16,fw,10,Ink);p.O(fx,y+16,fw-1,9,Blush);p.O(fx,y+17,fw-1,8,Skin);
                p.B(fx-4,y+23,8,1,0xe2986c);
                p.O(31,y+8,12,6,hair);
                p.L(25,y+9,22,y+15,hair,4);p.L(31,y+9,27,y+13,hair,3);
                if(!profile)p.L(38,y+8,40,y+15,hair,3);
                else{p.O(26,y+14,7,9,hair);p.B(30,y+13,4,6,hair);p.O(31,y+19,2,2,Blush);p.B(43,y+17,2,2,Skin);}
                int eyes=profile?1:2;
                for(int i=0;i<eyes;i++)
                {
                    int x=profile?39:26+i*9;
                    p.B(x,y+15,3,4,Ink);p.B(x+1,y+15,1,1,0xfff0d2);
                    p.B(x-1,y+19,4,1,0xf39372);
                    p.B(x,y+13,3,1,0x794439);
                }
                p.B(profile?41:31,y+21,profile?2:3,1,0x864636);
            }
            p.B(24,y+4,7,2,glint);p.B(22,y+6,4,2,glint);p.B(31,y+3,4,1,glint);
            if(who==0)
            {
                // Loose hood, brass snap and tiny vermilion scarf.
                p.B(20,y+23,7,3,shade);p.B(20,y+22,6,2,light);p.B(37,y+23,6,3,shade);
                if(!back){p.B(profile?33:27,y+25,10,3,0xa33634);p.B(profile?34:27,y+25,7,1,0xf46a3f);}
                p.B(20,y+12,5,2,0xf8b936);p.B(20,y+11,3,1,0xffeb91);
            }
            else
            {
                p.B(26,y+25,11,3,0xefe7cb);
                p.Frame(35,y+30,10,12,0x583930,0xffefbf);p.B(37,y+33,6,1,0x967452);p.B(37,y+36,5,1,0x967452);
                if(who==1){p.B(22,y+21,2,12,Ink);p.O(23,y+21,3,3,0x334241);p.B(21,y+19,4,1,0x81aaa1);}
            }
            if(window)p.ClipBelow(43);
            return p.Make(who==0?"黄雨衣 · 方向 "+facing+" / "+phase:"排练同学 "+who,24,.5f,1f/64);
        }

        public static Sprite Cat(int phase)
        {
            var p=new YardInk(30,24);
            p.L(8,15,3,8,Sole,3);p.L(2,8,3,5,0xad6237,3);p.B(3,5,3,3,0xffedbe);
            p.O(13,15,8,5,Sole);p.O(13,14,7,4,0xd68b42);p.O(14,16,6,3,0xffdb98);
            p.Frame(8+phase,18,4,4,Sole,0xffeace);p.Frame(16-phase,18,4,4,Sole,0xffeace);
            p.O(20,10,6,6,Sole);p.O(20,10,5,5,0xffb053);
            p.L(15,8,15,4,Sole,2);p.L(25,8,25,4,Sole,2);p.B(17,6,7,2,0xffb053);
            p.B(19,9,2,2,Ink);p.B(23,9,2,2,Ink);p.B(20,12,4,2,0xffe4b2);
            return p.Make("小橘猫",20,.5f,.08f);
        }
        public static Sprite Shadow()
        {
            var p=new YardInk(32,12);p.O(16,6,15,5,0x263635,65);p.O(16,6,10,3,0x393239,75);
            return p.Make("脚底阴影",16,.5f,.5f);
        }
        public static Sprite Flag(bool lit)
        {
            var p=new YardInk(96,25);
            p.L(0,2,47,13,0x514035);p.L(47,13,95,2,0x514035);
            for(int i=0;i<7;i++)
            {
                int x=i*13+8,y=3+(int)(10*Mathf.Sin((x-1)*Mathf.PI/96));
                if(!lit){p.B(x-1,y,4,5,0x635a43);p.B(x,y+1,2,3,0xc69562);continue;}
                p.O(x,y+4,6,6,0xffca52,65);p.O(x,y+5,4,4,0xff9631);
                p.O(x-1,y+4,3,3,i%2==0?0xffdf74:0xffb272);p.B(x-1,y+2,2,4,0xfff5ac);
            }
            return p.Make("西廊 · 串灯");
        }
        public static Sprite Sound()
        {
            var p=new YardInk(16,16);p.B(3,4,10,4,0x6d4326);p.B(3,3,10,3,0xffe794);p.B(3,4,2,8,0xffe794);
            p.B(11,4,2,7,0xffe794);p.O(2,12,2,2,0x824e38);p.O(2,11,2,2,0xffe794);
            p.O(10,11,2,2,0x824e38);p.O(10,10,2,2,0xffe794);
            return p.Make("响起");
        }
        public static Sprite Ring()
        {
            var p=new YardInk(24,8);p.LineArc(12,4,11,3,0,180,0xf6e9b9);p.LineArc(12,4,11,3,185,345,0xb4dbcb);
            return p.Make("涟漪",16,.5f,.5f);
        }
    }
}