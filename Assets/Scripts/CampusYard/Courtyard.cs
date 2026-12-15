using UnityEngine;

namespace AfterRain
{
    // Surfaces are painted at the reference camera's 1280 x 720, twice the 640 x 360
    // collision grid. All state and feet stay in RainSpace; material detail cannot move a wall.
    internal static class Courtyard
    {
        const int Outline=0x27190f, Coal=0x161914, Shade=0x23190f, Stone=0x827a56;
        static int Shift(int rgb,int d)
        {
            int r=Mathf.Clamp((rgb>>16)+d,0,255),g=Mathf.Clamp(((rgb>>8)&255)+d,0,255),b=Mathf.Clamp((rgb&255)+d,0,255);
            return (r<<16)|(g<<8)|b;
        }
        static void Dust(YardInk p,int x,int y,int w,int h,int amount,int light=0xffedb2,int dark=0x432d1a,int alpha=42)
        {
            for(int n=0;n<amount;n++)
            {
                int a=x+p.N(0,w-1),b=y+p.N(0,h-1),c=n%3==0?light:dark;
                p.B(a,b,p.N(1,3),1,c,p.N(6,alpha));
                if(n%5==0)p.B(a+1,b+1,1,1,c,alpha/2);
            }
        }
        // The project classroom is warm plaster and mortised dark wood, lit by one window.
        static void Wood(YardInk p,int x,int y,int w,int h,int rgb,bool vertical=false)
        {
            p.B(x,y,w,h,rgb);
            for(int i=0;i<w*h/34;i++)
            {
                int a=p.N(0,w-1),b=p.N(0,h-1);
                int len=p.N(3,23);
                p.B(x+a,y+b,vertical?1:Mathf.Min(w-a,len),vertical?Mathf.Min(h-b,len):1,
                    i%3==0?0xffc66b:0x3a2112,p.N(9,32));
            }
            Dust(p,x,y,w,h,w*h/68,0xf7cc86,0x43200e,52);
        }
        static void Timber(YardInk p,int x,int y,int w,int h,int c)
        {
            p.B(x,y,w,h,Outline);
            Wood(p,x+1,y+1,w-2,h-2,c,h>w);
            p.B(x+1,y+1,w-2,1,0xefad58,196);p.B(x+1,y+2,1,h-4,0xffbf6f,88);
            p.B(x+w-3,y+2,2,h-3,0x271000,108);p.B(x+1,y+h-3,w-2,2,0x271000,110);
        }
        static void Floor(YardInk p,int x,int y,int w,int h)
        {
            p.B(x,y,w,h,0x503423);
            for(int j=0;j<h;j+=15)
            {
                int bh=Mathf.Min(15,h-j);
                for(int i=0;i<w;)
                {
                    int bw=Mathf.Min(w-i,i==0?p.N(28,104):p.N(88,145));
                    if(w-i-bw<25)bw=w-i;
                    int c=Shift(0x99623b,p.N(-9,8));
                    Wood(p,x+i,y+j,bw-1,bh-1,c);
                    p.B(x+i+1,y+j,bw-3,1,0xe3ab66,p.N(70,132));
                    p.B(x+i+1,y+j+1,1,bh-3,0xffce77,38);
                    if(bh>5)
                    {
                        p.B(x+i+3,y+j+4,2,1,Outline,122);
                        if(p.N(0,4)==0)
                        {
                            int knot=x+i+p.N(6,bw-8);
                            p.O(knot,y+j+5,5,2,0x512d1a,60);p.B(knot-9,y+j+6,15,1,0x60331a,84);
                            p.B(knot-2,y+j+7,8,1,0xeaab63,80);
                        }
                    }
                    i+=bw;
                }
            }
        }
        static void Block(YardInk p,int x,int y,int w,int h,int c,int depth=3)
        {
            p.B(x+2,y,w-4,h,0x393023);p.B(x,y+2,w,h-4,0x393023);
            p.B(x+2,y+1,w-4,h-2,Shift(c,-36));p.B(x+1,y+3,w-2,h-6,Shift(c,-41));
            p.B(x+2,y+1,w-5,h-depth-1,c);p.B(x+1,y+3,w-3,h-depth-4,c);
            p.B(x+3,y+1,w-7,1,0xffebac,164);p.B(x+1,y+3,1,h-depth-5,0xe2d29a,132);
            p.B(x+w-4,y+4,2,h-depth-4,Shade,50);p.B(x+3,y+h-depth-1,w-8,1,0x624735,106);
            Dust(p,x+3,y+2,w-7,h-5,w*h/30,0xfcdf96,0x30201a,59);
        }
        static void Pave(YardInk p,int x,int y,int w,int h)
        {
            p.B(x,y,w,h,0x967148);
            for(int j=0;j<h/14;j++)for(int i=0;i<w/21;i++)
            {
                int a=x+21*i+(j&1)*10,b=y+j*14,c=Shift(0xbd9a63,p.N(-12,11));
                p.B(a+2,b,17,14,c);p.B(a,b+2,21,10,c);p.B(a+1,b+1,19,12,c);
                p.B(a+3,b,15,1,0xf8d896,137);p.B(a+1,b+2,1,9,0xfbd28d,84);
                p.B(a+2,b+13,17,1,0x714e2a,165);p.B(a+20,b+2,1,10,0x744c2c,119);
                p.B(a+2,b+12,16,1,0x6c4d33,33);
                Dust(p,a+3,b+1,15,11,9,0xffedaf,0x453421,60);
                if(p.N(0,32)==0){p.L(a+3,b+1,a+7,b+5,0x724e31,1,92);p.B(a+7,b+6,2,2,0x714d30,90);}
            }
        }
        static void Wet(YardInk p,int x,int y,int w,int h)
        {
            p.O(x+1,y+2,w+1,h+1,0x442f21,62);
            p.O(x,y,w,h,0x495d58,128);p.O(x+1,y-2,w-4,h-2,0x95afb1,130);
            for(int i=0;i<w/4;i++)
                p.B(x+p.N(-w+7,w-14),y+p.N(-h/2,h/2),p.N(3,15),1,i%3==0?0xfff7dc:0xa4c9c8,p.N(55,160));
            p.B(x-w/2,y-h/2,w/3,1,0xfff1ca);p.B(x+w/5,y+3,w/2,1,0xf3dfb0);
        }

        public static Sprite Ground()
        {
            var p=new YardInk(1280,720);
            p.B(0,0,1280,720,0x758b1f);
            Dust(p,0,0,1280,720,47000,0xd6d646,0x284f18,70);
            Pave(p,55,20,1157,646);
            // Cross-yard path tucked under the gate.
            for(int j=0;j<25;j++)Block(p,1198,167+j*20,20,20,Shift(Stone,p.N(-10,14)));
            for(int i=0;i<56;i++)Block(p,76+i*20,652,20,17,Shift(Stone,p.N(-10,12)));
            SportGround(p);
            Floor(p,55,154,940,141);
            Floor(p,55,293,242,362);
            Timber(p,56,151,10,504,0x59351e);Timber(p,290,292,10,362,0x724323);
            Timber(p,58,648,242,10,0x61371e);Timber(p,297,286,698,10,0x754025);
            Timber(p,989,170,9,124,0x633d23);
            p.B(998,171,12,126,Shade,72);p.B(1009,176,7,117,Shade,33);
            p.B(300,296,694,8,Shade,92);p.B(300,304,694,5,Shade,39);
            p.B(299,300,12,352,Shade,52);p.B(311,300,6,352,Shade,24);
            Architecture(p);
            WindowLight(p);
            WaterAndBeds(p);
            foreach(int a in RainSpace.Posts)PostShadow(p,a*2,286);
            foreach(int j in RainSpace.WestPosts)foreach(int a in new[]{48,138})PostShadow(p,a*2,j*2);
            for(int i=0;i<40;i++)
            {
                int x=p.N(69,1180),y=p.N(225,640);
                if(y>=280 && y<487 && x>=299 && x<950)continue;
                p.O(x+2,y+2,4,1,0x3b2312,83);p.L(x-3,y+1,x+1,y-2,0x814b17,2);p.B(x,y-2,3,2,0xe3ac34);
            }
            ActivityBoard(p);
            return p.Make("天井 · 午后光",32);
        }
        static void SportGround(YardInk p)
        {
            // A weathered clay-coloured rubber court, with the same chalk landmarks.
            p.Frame(297,491,901,162,0x6a4b31,0xa3543c,2);
            for(int j=0;j<10;j++)p.B(299,493+16*j,897,16,0x783520,p.N(0,24));
            Dust(p,302,496,888,153,10200,0xf7bc75,0x441705,43);
            p.B(340,514,797,3,0xe5c692);p.B(342,517,3,135,0xf0d29b);p.B(1132,517,3,135,0xf0d29b);
            p.B(742,516,3,136,0xf1d5a3);
            p.Edge(344,566,159,97,0xead0a1);p.Edge(345,567,159,97,0xebce96);
            p.Edge(968,566,165,97,0xead0a1);p.Edge(967,567,165,97,0xebce96);
            Chalk(p,743,617,85,52,0,360);
            Chalk(p,503,611,46,31,-90,90);
            Chalk(p,968,611,46,31,90,270);
            Dust(p,305,500,884,144,1900,0xdda65b,0x6a2914,86);
            Wet(p,1013,572,64,11);Wet(p,953,579,22,7);Wet(p,1070,360,69,14);Wet(p,1117,345,30,8);
            for(int i=0;i<11;i++){
                int x=980-i*14,y=616-i*6+(i%2)*9;
                p.O(x+1,y+3,3,2,0x6b3728,126+i*5);p.O(x,y-2,4,3,0x633829,114+i*6);
            }
            for(int i=0;i<9;i++){
                int x=508+i*10,y=532-i*4+(i&1)*5;
                p.O(x,y,3,2,0x54311e,154);p.B(x-2,y-4,4,1,0x492919);
            }
        }
        static void Chalk(YardInk p,int x,int y,int rx,int ry,int from,int to)
        {
            // A one-degree point arc leaves gaps after the 1280 -> 960 camera reduction.
            for(int i=from*2;i<=to*2;i++)
            {
                float t=i*(Mathf.Deg2Rad*.5f);
                p.B(x+Mathf.RoundToInt(rx*Mathf.Cos(t))-1,y+Mathf.RoundToInt(ry*Mathf.Sin(t))-1,3,3,0xecd199);
            }
        }
        static void PostShadow(YardInk p,int x,int y)
        {
            p.Oblong(x-12,y-2,25,13,19,Shade,71);
            p.Oblong(x-3,y+10,23,5,9,Shade,47);
            p.O(x+4,y+1,16,5,Shade,100);
        }
        static void Architecture(YardInk p)
        {
            p.B(0,0,994,174,0xcda57f);
            Dust(p,0,0,994,166,6700,0xffedcb,0x774524,55);
            for(int j=0;j<86;j++)
            {
                int x=p.N(7,974),y=p.N(45,136);
                p.O(x,y,p.N(2,6),p.N(1,3),0x88532f,p.N(11,44));p.B(x,y-1,2,2,0xb48461,136);
                p.B(x-1,y+2,4,1,0xe7c895,162);
            }
            for(int i=0;i<996;i+=19)Timber(p,i,136,19,35,Shift(0x674027,p.N(-9,9)));
            Timber(p,0,135,995,8,0x88502e);Timber(p,0,165,995,10,0x61351c);
            foreach(int x in new[]{10,191,298,550,735,968})
            {
                Timber(p,x,36,14,139,0x744125);
                p.B(x+14,42,5,125,Shade,57);p.B(x+19,42,3,125,Shade,23);
                Timber(p,x-4,42,22,10,0x694725);
            }
            p.B(6,46,989,15,Shade,76);p.B(6,61,990,8,Shade,43);p.B(6,69,992,7,Shade,19);
            for(int i=0;i<988;i+=42)Timber(p,i+7,36,13,19,0x693b1e);
            Roof(p,-4,-5,1004,50);
            Window(p,48,65,131,false);Window(p,315,59,178,true);
            Window(p,578,65,135,false);Window(p,775,65,144,false);
            // Door jamb and below-lintel desk-height stone threshold, not an extra interaction.
            Timber(p,210,49,80,125,0x573017);p.B(215,54,70,117,0x21160f);
            Wood(p,219,58,62,110,0x683d24,true);
            for(int i=0;i<2;i++)
            {
                int x=223+28*i;
                p.Frame(x,62,26,47,0x331c10,0x9a774a,2);
                p.Frame(x+2,64,22,43,0x47291d,0x37413b,2);
                p.Oblong(x+12,67,7,32,-5,0xb9cebc,62);
                p.B(x+3,85,19,2,0x352718);p.B(x+4,88,18,1,0x946445);
                Timber(p,x,115,26,46,0x502b19);Timber(p,x+3,119,20,38,0x724225);
            }
            p.Frame(273,108,5,12,0x2c190d,0xce8a37);p.B(268,111,9,2,0xe8b661);
            Timber(p,211,165,79,9,0x6b3a20);Block(p,209,173,83,9,0x998667,3);
            // Open gate, iron fence, stone feet. The two physical posts match RainSpace.Solid.
            p.B(994,0,50,175,0x608127);p.B(1170,0,110,175,0x648530);
            for(int a=987;a<1290;a+=14)if(a<=1030||a>=1171)
            {
                p.B(a,87,4,70,0x291f14);p.B(a+1,87,1,61,0xa79e78);
                p.L(a+1,85,a-1,91,0x28231a,2);p.L(a+1,85,a+4,91,0x28231a,2);
            }
            foreach(int x in new[]{996,1176})
            {
                p.Frame(x,107,49,5,0x241c11,0x64533b);p.Frame(x,140,49,5,0x241c11,0x52513a);
                for(int i=0;i<3;i++)Block(p,x+i*17,151,17,29,0x857b58,11);
            }
            for(int x=1020;x<=1168;x+=148)
            {
                p.Oblong(x-1,186,23,24,33,Shade,85);
                Timber(p,x,48,25,140,0x784423);
                p.B(x+17,52,6,121,Shade,83);p.B(x+5,56,2,120,0xc9924a,140);
                Block(p,x-6,166,37,31,0x847759,15);Block(p,x-3,157,31,14,0x968860,8);
                Timber(p,x-7,63,38,10,0x52311c);Timber(p,x-3,73,31,8,0x935329);
                p.O(x+12,113,28,33,0xffb746,35);p.Frame(x+1,96,23,32,Coal,0xb67c27,3);
                p.Frame(x+4,99,17,25,0xf6ad37,0xffe89f,2);p.B(x+12,99,1,25,0x795126);
                p.B(x+1,112,22,1,0x795126);p.Frame(x-1,126,26,6,Coal,0x806140);
            }
            Timber(p,1006,37,203,26,0x693717);Roof(p,986,-7,244,48);
            Timber(p,1057,43,105,40,0x98551e);p.Frame(1060,46,99,34,0xa86b27,0x304331,2);
            p.Oblong(1046,83,120,44,16,Shade,72);p.Oblong(1041,127,123,13,10,Shade,33);
            p.B(1047,181,115,6,0xebd59b,93);
        }
        static void Roof(YardInk p,int x,int y,int w,int h)
        {
            p.B(x,y,w,h,Outline);
            for(int j=0;j<3;j++)
            for(int i=x+4;i<x+w-5;)
            {
                int a=Mathf.Min(w+x-4-i,i==x+4&&j==1?14:27);if(w+x-4-i-a<8)a=w+x-4-i;
                int b=y+2+14*j,c=Shift(0x623c24,p.N(-10,12));
                p.B(i,b,a-1,13,c);p.B(i+1,b+2,1,9,0xae733e);p.B(i+1,b,a-2,1,0x99653a);
                p.B(i+1,b+10,a-4,2,0x3a2111,95);p.B(i+3,b+11,a-4,1,0x975c31);
                p.B(i+4,b+12,4,1,0xc37f45);
                Dust(p,i+1,b+2,Mathf.Max(1,a-3),8,6,0xffc766,0x251c14,70);
                i+=a;
            }
            Timber(p,x+1,y+h-5,w-2,10,0x533219);p.B(x+1,y+h+5,w-2,2,0x231710);
        }
        static void Window(YardInk p,int x,int y,int w,bool warm)
        {
            int h=137-y;
            p.B(x+5,y+6,w+5,h+5,Shade,72);
            Timber(p,x-4,y-3,w+9,h+4,0x804728);p.B(x,y,w,h,0x2a1b13);
            for(int j=1;j<h-2;j++)
            {
                int c=warm?Shift(0xd99046,j*4/5):Shift(0x38473e,j/2);
                p.B(x+2,y+j,w-4,1,c);
            }
            if(warm)
            {
                p.B(x+6,y+28,w-13,10,0xa55e2a);p.B(x+9,y+31,w-20,3,0xd2893f);
                p.Frame(x+15,y+24,37,28,0x9f693a,0xd9a764,2);p.B(x+19,y+29,20,2,0x97541f);
                p.Frame(x+w-50,y+32,35,32,0x9e5927,0xb36c34,2);
                for(int a=0;a<5;a++)p.B(x+w-47+a*6,y+39+a%3,4,18,a%2==0?0x7b583a:0x92512c);
                for(int i=0;i<3;i++)
                {
                    int a=x+26+i*62;p.B(a,y+3,2,12,Outline);p.O(a+1,y+16,12,4,0xaa6027);
                    p.O(a+1,y+17,9,3,0xffdb87);p.B(a-4,y+17,9,1,0xfff2a4);
                }
            }
            else
            {
                for(int i=0;i<4;i++)p.Oblong(x+20+i*29,y+5,7,h-9,-15,0xb9ccc0,53);
                for(int i=x+4;i<x+w-8;i+=6)
                {
                    int t=p.N(4,15);p.B(i,y+h-t-4,4,t,0x223522,126);p.B(i,y+h-t-2,4,2,0xa78f4c,101);
                }
                // The inside edges of the linen curtains catch the side light.
                for(int i=0;i<12;i++)
                {
                    int a=(i%2==0?x+4:x+w-7)-i%2*i+i/2;
                    p.B(a,y+3,1,h-11-i,Shift(0xbeb483,p.N(-38,12)));
                }
            }
            for(int i=1;i<4;i++)Timber(p,x+i*w/4-2,y,5,h,0x724224);
            Timber(p,x+1,y+19,w-2,5,0x724523);
            Timber(p,x-7,137,w+14,7,0x986334);
            p.B(x-4,144,w+12,4,Shade,88);p.B(x-3,138,w+10,1,0xe4b572);
        }
        static void WindowLight(YardInk p)
        {
            for(int i=0;i<11;i++)
            {
                p.B(63,175+i*3,932,3,Shade,Mathf.Max(1,106-i*10));
                p.B(65+5*i,178,5,473,Shade,Mathf.Max(1,95-i*9));
            }
            // Only the lit room and a break in the west wall cast sharply divided panes.
            for(int j=0;j<10;j++)
            {
                p.Oblong(316-j*3,174,172+6*j,63+3*j,44,0xffbc4b,7);
                p.Oblong(93-j*3,373-j*2,119+6*j,81+4*j,28,0xffbc4b,7);
            }
            for(int i=0;i<4;i++)for(int j=0;j<2;j++)
            {
                int x=324+i*41+j*17,y=179+30*j;
                p.Oblong(x-2,y-2,41,30,17,0xffdd7d,33);
                p.Oblong(x,y,36,26,16,0xffc568,j==0?124:96);
            }
            for(int i=0;i<3;i++)for(int j=0;j<3;j++)
                p.Oblong(93+i*38+j*9,373+26*j,32,22,8,0xffc15e,83-i*9);
            for(int i=0;i<20;i++)
            {
                p.O(414,207,61+4*i,20+i*2,0xffc266,3);
                p.O(160,411,44+3*i,26+i*2,0xffc670,3);
            }
        }
        static void Hedge(YardInk p,int x,int y,int length,bool side)
        {
            for(int k=0;k<length;k+=13)
            {
                int a=side?x:x+k,b=side?y+k:y;
                p.O(a+4,b+9,21,18,0x172c13,100);
            }
            for(int i=0;i<length;i+=13)
            {
                int a=side?x:x+i,b=side?y+i:y;
                int t=p.N(-4,2);
                p.O(a,b+5,19,18,0x142c18);p.O(a,b+t,17,16,0x225122);
                for(int k=0;k<20;k++)
                {
                    int dx=p.N(-13,12),dy=p.N(-16,12);
                    if(dx*dx+dy*dy>253)continue;
                    int c=dy+dx/3,yy=b+dy+t;
                    int mid=c<-8?0x669321:c<0?0x497923:c<6?0x2a601d:0x154721;
                    p.O(a+dx,yy+2,5,4,0x133a19);p.O(a+dx,yy,5,4,Shift(mid,p.N(-6,8)));
                    p.B(a+dx-3,yy-3,4,2,c<-8?0x94b52f:c<1?0x668c1c:0x3c711e);
                    p.B(a+dx-3,yy-1,2,2,c<-8?0xafc739:c<1?0x82ac26:0x4d7621);
                    p.B(a+dx+3,yy,2,2,0x1c441c,123);
                }
            }
        }
        static void WaterAndBeds(YardInk p)
        {
            p.Frame(314,352,625,140,0x46422d,0x1a434c,3);
            for(int i=0;i<113;i++)
            {
                int c=Shift(0x27636e,p.N(-3,4)-Mathf.Max(0,21-i/2)-Mathf.Max(0,(i-97)/2));
                p.B(327,361+i,598,1,c);
            }
            Dust(p,330,369,587,90,2200,0x588d90,0x13383c,50);
            for(int i=0;i<730;i++)
            {
                int x=p.N(332,895),y=p.N(385,454);
                p.B(x,y,p.N(4,24),1,i%3==0?0x438691:0x0e4153,p.N(35,114));
                if(i%9==0)p.B(x+5,y+1,p.N(2,8),1,0x9ed0be,p.N(73,135));
            }
            for(int j=0;j<25;j++)
            {
                int x=315+j*25;
                if(j<10||j>14)
                {
                    Block(p,x,365+p.N(-2,2),26,29,Shift(Stone,p.N(-9,12)),11);
                    p.B(x+1,395,24,4,0x0d3135,195);p.B(x+3,399,20,3,0x153942,90);
                    Block(p,x,464+p.N(-2,2),25,25,Shift(Stone,p.N(-8,10)),10);
                }
            }
            for(int j=0;j<5;j++)foreach(int x in new[]{313,915})Block(p,x,380+j*19,24,22,Shift(Stone,p.N(-6,11)),7);
            for(int x=344;x<922;x+=21)if(x<543||x>704)
            {
                int y=p.N(387,392);
                for(int j=0;j<8;j++)p.B(x+p.N(0,12),y+p.N(6,13),p.N(2,9),1,0x4b7d79,135);
            }
            // Landing and dark wooden bridge sockets, visually and physically the same gap.
            Pave(p,562,294,132,70);
            for(int j=0;j<6;j++)
            {
                Block(p,550,300+j*11,17,13,0x88795e,5);Block(p,691,300+j*11,17,13,0x88795e,5);
            }
            Timber(p,564,358,126,11,0x774024);
            foreach(int x in new[]{564,689})
            {
                Timber(p,x-5,345,11,23,0x7d4b2b);p.Frame(x-5,345,11,6,Outline,0xa76837);
                Timber(p,x-7,467,14,26,0x754323);p.Frame(x-7,467,14,7,Outline,0xbc793a);
            }
            for(int j=0;j<7;j++)
            {
                int x=j<4?359+j*38:753+(j-4)*59,y=p.N(411,438);
                p.O(x,y+1,11,5,0x0f3239);p.O(x,y-1,11,5,0x487337);
                p.B(x-8,y-4,10,2,0x719441);p.B(x-5,y-5,4,1,0x9ab754);
                p.L(x,y,x+10,y+1,0x204e4b,2);
                if(j%3==1){p.O(x,y-5,4,3,0xb7505a);p.B(x-2,y-8,4,3,0xfacad0);p.B(x-1,y-7,3,2,0xffca37);}
            }
            foreach(int x in new[]{326,708})
            {
                p.Frame(x,310,217,67,0x3f451e,0x627a26,2);
                Dust(p,x+2,315,202,54,510,0xcca024,0x0f300c,82);
                p.O(x+95,342,77,13,0x1a2910,100);
                for(int i=0;i<10;i++)Block(p,x+2+i*21,310,21,16,0x877955,5);
                Hedge(p,x+12,343,200,false);
                Hedge(p,x+6,456,190,false);
            }
            // The flower beds and the tree crowns are shared with the campus park,
            // rendered separately so they never become part of the actor collision mask.
        }
        static void ActivityBoard(YardInk p)
        {
            p.Oblong(804,526,95,17,29,Shade,96);
            for(int x=808;x<=889;x+=80)
            {
                Timber(p,x,488,10,55,0x613820);Block(p,x-3,531,16,12,0x765f45,5);
            }
        }
        // Remain independent of the underlying board's timber so reading changes only the paper.
        public static Sprite Notice(bool open)
        {
            var p=new YardInk(42,54);
            p.B(4,5,36,44,0x311f0c,119);p.Frame(2,3,35,45,0x714829,0xf1d7a3);
            p.B(4,4,31,2,0xffefcd);p.B(5,8,29,7,0x9c3920);p.B(9,10,17,1,0xffdb9d);
            p.Frame(18,1,6,6,0x512f14,0x975528);p.B(19,2,3,1,0xffbd72);
            for(int j=19;j<39;j+=5)p.B(8,j,j==29?13:22,1,0x704423);
            if(!open)
            {
                p.B(3,29,33,17,0x896135);p.Oblong(8,24,32,18,-5,0xeebc6f);
                p.B(8,23,32,3,0xffe6ad);p.B(9,27,28,1,0xce8538);p.B(25,42,7,4,0xb44b29);
            }
            else
            {
                p.B(6,23,26,5,0xb93a1f);p.B(9,24,13,1,0xffbc7c);
                p.L(7,38,30,36,0xa22a18,2);p.L(24,33,32,39,0xd03b24,2);p.L(27,40,32,39,0xcf3920);
            }
            return p.Make("雨天改场通知",32);
        }
        public static Sprite Crossing(int stage)
        {
            var p=new YardInk(130,140,31);
            if(stage==0)
            {
                p.B(0,124,130,11,0x391b0d);
                for(int i=0;i<4;i++)
                {
                    Timber(p,4+2*i,115-i*6,122-i*4,12,Shift(0xa55e25,i*10));
                    p.B(7+i*2,115-i*6,114-i*4,2,0xffc276);
                }
                foreach(int i in new[]{22,96})
                {
                    p.Frame(i,89,9,39,0x2b1e12,0x4f4f3c);
                    p.B(i+1,92,2,32,0x8c896c);p.B(i+4,103,3,3,0xb5ac95);
                    p.Frame(i-1,112,11,8,0x332821,0x9b8158);
                }
                p.Frame(44,84,42,14,0x5a260e,0xce501b,2);p.B(47,85,36,3,0xffae4a);p.B(50,88,30,3,0x6d2713);
            }
            else
            {
                int top=126-(stage*126/8);
                foreach(int x in new[]{14,106})Timber(p,x,top,11,137-top,0x56311b);
                for(int j=126;j>top;j-=16)
                {
                    Timber(p,4,j-12,122,17,j%3==0?0xb76e30:0xa7652a);
                    p.B(6,j-11,117,1,0xe8a654);
                    foreach(int x in new[]{16,110})
                    {
                        p.Frame(x,j-6,4,4,Outline,0x81734e);p.P(x+1,j-5,0xf3bf6e);
                    }
                }
                if(stage==8){p.B(5,0,120,2,0xd4a456);p.B(6,130,118,2,Outline);}
            }
            return p.Make("过水木板 "+stage,32);
        }
        public static Sprite Post()
        {
            var p=new YardInk(48,76);
            Timber(p,16,8,16,58,0x6b3b22);
            p.B(18,14,3,42,0xb8733e);p.B(28,14,3,43,0x45241a);p.B(16,16,16,6,0x291200,90);
            Block(p,10,56,28,16,Stone,7);
            Timber(p,9,5,30,12,0x603721);Timber(p,7,1,34,8,0x795433);
            p.B(11,1,23,1,0xc88a4d);
            return p.Make("廊柱",32);
        }
        public static Sprite Foreground()
        {
            var p=new YardInk(1280,720,179);
            for(int j=0;j<48;j++)Block(p,17+26*j,679,26,28,Shift(Stone,p.N(-10,5)),10);
            Hedge(p,20,668,1259,false);Hedge(p,12,696,1272,false);
            Hedge(p,32,26,658,true);Hedge(p,7,0,690,true);
            Hedge(p,1247,18,660,true);Hedge(p,1270,4,678,true);
            return p.Make("近景 · 树篱",32);
        }
    }
}