using System;

namespace StudentGrowth
{
    // Original street tiles. Painting takes place once on entry; PNGs from the park
    // and the character pack are referenced directly by SummerWorld, never resampled here.
    internal sealed partial class SummerWorldInk
    {
        internal readonly string name;
        internal readonly int x, y, w, h, foot;
        internal readonly int[] pixels;
        private const int Ink=0x523f38, Wood=0x99613f, Oak=0xc88752, Sun=0xf7d58c;
        private const int Red=0xc3563e, Clay=0x923f35, Paper=0xffedc0, Steel=0x586878, Slate=0x38485b;
        private const int Blue=0x699bb2, Glass=0xa6d6da, Jade=0x54753a, Leaf=0x8eab43;

        private SummerWorldInk(string name, int x, int y, int width, int height, int foot)
        {
            this.name=name;
            this.x=x;
            this.y=y;
            w=width;
            h=height;
            this.foot=foot;
            pixels=new int[w*h];
        }

        // Move a complete, authored group without resampling its colours or allocating another bitmap.
        private SummerWorldInk(SummerWorldInk source, int dx, int dy)
        {
            name=source.name; x=source.x+dx; y=source.y+dy; w=source.w; h=source.h;
            foot=source.foot+dy; pixels=source.pixels;
        }

        internal static void Paint(Action<SummerWorldInk> submit,bool includeOriginalBall=true)
        {
            void Layer(string label, int x, int y, int width, int height, int foot, Action<SummerWorldInk> paint)
            {
                var ink=new SummerWorldInk(label,x,y,width,height,foot);
                paint(ink);
                submit(label == "Bike rack" || label == "Bike canopy"
                    ? new SummerWorldInk(ink, SummerWorldLayout.ShedDx, SummerWorldLayout.ShedDy) : ink);
            }

            // Fixed backplates sort below all actors. Upper layers share the original foot
            // anchors, so exchanging a canopy never moves a door, a step or a trunk.
            var ground=Materials();
            PaintStreetWings(submit);
            Layer("L2 Street",0,0,768,512,-700,p=>p.Verge(ground));
            Layer("L2 Worn clearing",378,81,245,132,-694,p=>p.Clearing(ground));
            Layer("L2 Stone lanes",0,69,768,443,-689,p=>p.Paving(ground));
            Layer("L2 Courtyard",544,328,212,166,-688,p=>p.Court());
            Layer("L2 Portico",604,73,136,122,-687,p=>p.Platform());
            Layer("L2 Stairway",284,15,105,111,-686,p=>p.Steps());
            Layer("L4 Puddles",18,85,732,418,-660,p=>p.Rain(ground));
            Layer("L4 Dapple",-160,0,1088,512,-652,p=>p.Dapple());
            Layer("L4 Contact shadows",-160,0,1088,512,-650,p=>p.Shadows());
            Layer("L4 Edges",0,0,768,512,-640,p=>p.Growth(ground));
            Layer("L2 Blue brick",528,196,55,36,-630,p=>p.Brick());
            Layer("Terrace bases",0,0,768,82,70,p=>p.Terrace());
            Layer("Terrace roofs",0,0,768,61,71,p=>p.Roofline());
            Layer("Terrace trees",0,0,768,97,72,p=>p.NorthTrees());
            Layer("Shop base",14,53,280,149,188,p=>p.Store());
            Layer("Shop awning",6,5,286,117,189,p=>p.ShopRoof());
            Layer("Comic stand",176,152,70,47,191,p=>p.ComicStand());
            Layer("Sign",60,35,161,51,190,p=>p.Board());
            Layer("Tower base",374,27,78,80,99,p=>p.TowerLegs());
            Layer("Tower",371,0,82,62,100,p=>p.Tank());
            Layer("Tower cover",357,0,134,78,101,p=>p.TowerCover());
            Layer("Wall return",274,124,25,145,259,p=>p.WallEnd());
            Layer("Wall west",277,211,145,57,262,p=>p.Wall(280,224,135,38));
            Layer("Wall east",491,211,260,57,262,p=>p.Wall(495,224,251,38));
            Layer("Veranda posts",608,90,128,81,168,p=>p.Posts());
            Layer("Veranda canopy",593,30,162,113,169,p=>p.Arcade());
            Layer("Goal wall",540,278,212,83,346,p=>p.Goal());
            Layer("Gate posts",538,397,22,102,484,p=>p.Pier());
            Layer("Court curb",549,469,202,29,493,p=>p.Curb());
            Layer("Gate closed",536,304,212,128,414,p=>p.ShutGate());
            Layer("Bike rack",139,333,152,75,401,p=>p.Bikes());
            Layer("Bike canopy",128,289,170,78,402,p=>p.TinRoof());
            Layer("Front gardens",0,464,768,48,499,p=>p.Gardens());
            Layer("School lane sign",326,421,24,41,460,p=>p.SchoolDirection());
            Layer("Street marker",398,418,32,61,472,p=>p.Home());
            if(includeOriginalBall)Layer("Ball",492,371,24,23,392,p=>p.Football());
            Layer("Blanket",632,149,87,46,-620,p=>p.Cover());
        }

        private void Box(int left,int top,int width,int height,int c)
        {
            int right=Math.Min(w,left+width-x), bottom=Math.Min(h,top+height-y);
            for(int v=Math.Max(0,top-y);v<bottom;v++)
                for(int u=Math.Max(0,left-x);u<right;u++) pixels[u+v*w]=c;
        }

        private void Oval(int cx,int cy,int rx,int ry,int c)
        {
            for(int v=-ry;v<=ry;v++)
            {
                int r=(int)Math.Round(rx*Math.Sqrt(1-v*v/(double)(ry*ry)));
                Box(cx-r,cy+v,1+2*r,1,c);
            }
        }

        private void Line(int x0,int y0,int x1,int y1,int c,int thickness=1)
        {
            int d=Math.Max(Math.Abs(x1-x0),Math.Abs(y1-y0));
            for(int i=0;i<=d;i++)
                Box(x0+(x1-x0)*i/Math.Max(1,d),y0+(y1-y0)*i/Math.Max(1,d),thickness,thickness,c);
        }

        private void Trim(int x0,int y0,int width,int height,int color,int hi,int lo)
        {
            Box(x0,y0,width,height,lo);
            Box(x0+1,y0+1,width-3,height-3,color);
            Box(x0+1,y0+1,width-3,2,hi);
            Box(x0+1,y0+2,1,height-5,hi);
        }


        // L1, the plan view: one shared classification for each road, its edge and its wet response.
        // Coordinates are cells of the original 768x512 grid. A pixel is never a new collider.
        internal enum Surface : byte { Bank, Road, Lane, Dust, Court, Stairs, Landing }
        internal static Surface[] Materials()
        {
            var ground = new Surface[768*512];
            void Bed(Surface kind, params int[] plan)
            {
                // Horizontal scan lines over a simple polygon. These areas guide the stone mason,
                // not the other way around: a stone is either completely laid or completely skipped.
                int top=512, bottom=0;
                for(int i=1;i<plan.Length;i+=2) { top=Math.Min(top,plan[i]); bottom=Math.Max(bottom,plan[i]); }
                var hits=new int[plan.Length/2];
                for(int v=Math.Max(0,top);v<Math.Min(512,bottom);v++)
                {
                    int n=0;
                    for(int a=0,b=plan.Length-2;a<plan.Length;b=a,a+=2)
                    {
                        int y0=plan[a+1], y1=plan[b+1];
                        if((y0<=v)==(y1<=v)) continue;
                        int u=plan[a]+(v-y0)*(plan[b]-plan[a])/(y1-y0);
                        int j=n;
                        while(j>0 && hits[j-1]>u) { hits[j]=hits[j-1]; j--; }
                        hits[j]=u;
                        n++;
                    }
                    for(int j=0;j<n-1;j+=2)
                        for(int i=Math.Max(0,hits[j]);i<Math.Min(768,hits[j+1]);i++)
                            ground[768*v+i]=kind;
                }
            }
            // West bench and cycle bays share the same narrow lane, not the broad sunny street.
            Bed(Surface.Lane, 52,234,121,234,142,322,173,345,281,351,296,390,364,404,387,432,
                349,462,292,453,259,468,174,460,112,430,69,444,40,414,61,359,49,332);
            // The little blind alley along the south face of the wall ends at the fence.
            Bed(Surface.Lane, 426,256,744,256,742,325,609,335,555,324,556,426,515,423,432,397,383,343);
            // In the back alley, a 54-cell throat opens to a sunlit clearing between trees.
            Bed(Surface.Lane, 421,287,429,237,412,205,353,188,329,203,297,185,292,91,374,88,
                382,131,440,147,477,166,518,182,606,164,675,161,675,206,584,221,496,207,478,228,483,307);
            Bed(Surface.Dust, 380,148,415,122,466,117,490,94,551,97,575,107,580,123,614,135,
                620,159,605,167,573,165,537,192,504,187,488,208,440,197,419,170,379,164);
            Bed(Surface.Landing, 613,72,732,72,732,187,714,195,611,186);
            Bed(Surface.Stairs, 305,37,366,37,374,119,298,119);
            Bed(Surface.Court, 546,334,748,334,748,485,546,485);
            // Warm irregular slabs fold around the big tree. Keep the sky-facing side of the shop
            // quiet, and deliberately leave a dark wedge behind the tree instead of a tile carpet.
            Bed(Surface.Road, 350,519,352,457,374,400,378,358,324,342,264,352,226,357,191,340,183,288,
                122,292,75,264,67,171,275,158,287,246,314,275,382,282,423,274,462,298,
                469,338,433,375,422,425,412,457,418,519);
            Bed(Surface.Bank, 203,272,229,266,247,277,246,301,226,312,208,302);
            // Join the original paving to both new strips in the SAME coordinate space.
            for (int v=132; v<475; v++)
            for (int u=0; u<768; u++)
                if ((u<252 || u>614) && ground[u+768*v]==Surface.Bank && WingLane(u,v))
                    ground[u+768*v]=Surface.Lane;
            return ground;
        }

        private void Verge(Surface[] ground)
        {
            Box(0,0,768,512,0x9cae58);
            var r=new Random(573);
            // Patches of meadow in shade, not a noise fill. Bare ochre shows between slabs.
            for(int i=0;i<355;i++)
            {
                int u=r.Next(766),v=r.Next(60,513);
                int color=i%6==0?0x79984d:i%5==0?0xacc261:i%3==0?0xb2b45c:0x8fa750;
                for(int j=0;j<5;j++)
                    Oval(u+r.Next(-22,23),v+r.Next(-12,13),r.Next(8,27),r.Next(4,11),color);
            }
            for(int v=0;v<512;v++)
            for(int u=0;u<768;u++)
            {
                int k=u+768*v;
                switch(ground[k])
                {
                    case Surface.Dust: pixels[k]=0xc99963; break;
                    case Surface.Road: pixels[k]=0xb59b79; break;
                    case Surface.Lane: pixels[k]=0xb39b73; break;
                    case Surface.Landing: pixels[k]=0x8b876b; break;
                }
            }
        }

        private void Clearing(Surface[] ground)
        {
            var r=new Random(1814);
            // Thumbprints of packed earth: the diagonal of the run-up is deliberately smoother.
            for(int i=0;i<475;i++)
            {
                int u=r.Next(382,623),v=r.Next(94,210);
                if(ground[u+768*v]!=Surface.Dust) continue;
                Oval(u,v,r.Next(4,14),r.Next(2,6),i%4==0?0xd2a465:0xddb677);
            }
            for(int i=0;i<95;i++)
            {
                int u=r.Next(412,595),v=r.Next(121,180);
                if(ground[u+768*v]!=Surface.Dust) continue;
                Oval(u,v,r.Next(9,21),r.Next(4,9),0xe2bd82);
            }
            for(int i=0;i<210;i++)
            {
                int u=r.Next(379,616),v=r.Next(89,210);
                if(ground[u+768*v]!=Surface.Dust) continue;
                Box(u,v,r.Next(2,7),1,i%4==0?0xc99d68:0xeccc90);
                if(i%7==0){Box(u+3,v+3,2,1,0xeccd98); Box(u+3,v+4,3,1,0xb68e5e);}
            }
            // Scuffed arc left by the children. No painted second court.
            for(int i=0;i<=75;i++)
            {
                int dy=(i-41)*(i-41)/146;
                if(i<6||i>67||r.Next(6)==0) continue;
                Box(488+i,160-dy,r.Next(2,6),i%3==0?1:2,0xf4d599);
                if(i%5==0) Box(488+i,163-dy,3,1,0xd8af73);
            }
            for(int i=0;i<4;i++)
            {
                int u=463+i*9,v=181-i*6+(i&1)*5;
                Line(u,v,u+5,v-2,0xc99a62,2);
                Box(u-2,v+3,3,1,0xf3d39a);
            }
        }

        // Each slab owns an entire slightly skewed cell, including its chipped corners.
        // Placement depends on its centre, not a rectangular crop through the road boundary.
        private void Paving(Surface[] ground)
        {
            var r=new Random(141);
            int[] limestone={0xdeccb0,0xe5d2af,0xe1c9a4,0xe3d2b4,0xdcc5a3,0xe8d5b3,0xdac4a5};
            int[] old={0xc4b593,0xbdb19a,0xd4bd98,0xc7b69b,0xcbb99a,0xcbbb9c,0xd3c1a3};
            for(int v=72;v<512;)
            {
                int sh=r.Next(10,18);
                for(int u=-17+r.Next(-8,9);u<768;)
                {
                    int sw=r.Next(15,36), a=Math.Max(0,Math.Min(767,u+sw/2)), b=Math.Min(511,v+sh/2);
                    var k=ground[a+b*768];
                    if(k==Surface.Road||k==Surface.Lane)
                    {
                        bool main=k==Surface.Road;
                        int color=(main?limestone:old)[r.Next(7)];
                        bool verge=ground[Math.Max(0,a-16)+768*b]!=k || ground[Math.Min(767,a+16)+768*b]!=k
                            ||ground[a+768*(b-10)]!=k||ground[a+768*Math.Min(511,b+10)]!=k;
                        int leftCut=r.Next(0,7),rightCut=r.Next(0,8),chip=r.Next(0,6),lower=r.Next(0,5);
                        int hi=main?0xf3dfb9:0xe2cdab,edge=main?0xc8b08c:0xab987f;
                        for(int j=0;j<sh;j++)
                        {
                            int l=Math.Max(0,Math.Max(leftCut-j*2,chip+j-sh))+(verge&&j<5?1:0);
                            int rr=Math.Max(0,Math.Max(rightCut-j,(j-sh+lower)*2));
                            int span=sw-l-rr;
                            Box(u+l,v+j,span,1,edge);
                            if(j<sh-1) Box(u+l,v+j,span-1,1,color);
                            if(j==0 && chip%3!=0) Box(u+l+1,v,Math.Max(1,span-6),1,hi);
                            if(j<leftCut) Box(u+l,v+j,2,1,hi);
                        }
                        if(r.Next(4)==1) Box(u+5,v+3,r.Next(2,8),1,hi);
                        if(verge||r.Next(11)==1)
                        {
                            Box(u+sw-7,v+sh-4,3,1,edge);
                            if(r.Next(9)==1)
                            {
                                Line(u+3,v+sh-2,u+7,v+sh-5,edge);
                                Line(u+7,v+sh-5,u+6,v+sh-8,edge);
                            }
                        }
                    }
                    u+=sw;
                }
                v+=sh;
            }
            // Worn beds settle unevenly. A continuous offset field bends mortar lines and
            // stone faces together; it cannot leave a hole between adjacent stones.
            var course=(int[])pixels.Clone();
            for(int j=3;j<h-3;j++)
            for(int i=3;i<w-3;i++)
            {
                int dx=((j+31)%50<25?(j+31)%50:50-(j+31)%50)/6-2;
                int dy=((i+18)%64<32?(i+18)%64:64-(i+18)%64)/8-2;
                pixels[i+j*w]=course[i+dx+(j+dy)*w];
            }
            // Open gutter runs along the foot, bridged at the gap, not across the main route.
            Channel(284,265,121);
            Channel(502,265,239);
            // A small flush grate at the foot of the shop step, not a streak across the street.
            Box(105,188,22,7,0xb4a285);
            Box(106,189,20,5,0xa6967f);
            Box(107,190,18,3,0x9d907b);
            Box(106,189,20,1,0xcdba96);
            Box(107,193,18,1,0x8d7b66);
            for(int i=0;i<5;i++)Box(109+i*3,191,2,2,0x6b6255);
            // A few hand-placed ties between back-lane cobbles and the lot.
            for(int i=0;i<6;i++)
            {
                int a=437+i*11, b=205-i*3+(i%2)*6;
                Box(a,b,9,4,0x9c895f); Box(a+1,b-1,8,4,0xcbb592); Box(a+1,b-1,6,1,0xe6cea1);
            }
        }

        private void Channel(int u,int v,int width)
        {
            Box(u,v,width,7,0x92836d);
            Box(u,v+1,width,4,0x615f5c);
            Box(u,v+5,width,2,0xb6a487);
            Box(u,v+7,width,1,0xe6cc9d);
            for(int i=0;i<width-13;i+=17)
            {
                Box(u+i,v,1,7,0x887868);
                if(i%51==0)
                {
                    Box(u+i,v,13,7,0x777773);
                    for(int k=1;k<12;k+=3)Box(u+i+k,v+1,2,5,0x43474b);
                }
                else Box(u+i+2,v+3,6,1,0x929c92);
            }
        }

        private void Brick()
        {
            // These two staggered glazed bricks sit *behind* the coping. Enough of each
            // projects beyond the leaves to stay legible from both sides of the breach.
            Trim(531,204,47,17,0x938878,0xddd0ab,0x716150);
            Trim(536,202,22,15,0x4e80a3,0xb2dcda,0x324c69);
            Trim(558,205,17,13,0x5286a5,0xa4d4d2,0x344e6e);
            Box(539,205,15,5,0x609cb6);
            Line(543,209,546,206,Glass);
            Box(560,208,6,1,Glass);
            Line(551,202,549,206,0x324c69); Line(549,206,551,208,0x324c69);
            Box(572,205,3,4,0xbca480); Box(569,205,3,2,0xbca480);
            Box(531,218,5,3,0x769251); Box(574,219,6,3,0x78904c);
        }

        private void Platform()
        {
            // Low, open-front arcade. Plank ends are recessed between two stone borders.
            Trim(611,75,124,113,0x967559,0xe6cea2,0x69574b);
            var r=new Random(461);
            for(int v=79;v<185;v+=9)
            {
                int end=r.Next(635,710);
                int c=v%2==0?0xc89a68:0xd5ac7c;
                Box(614,v,118,8,c); Box(614,v,118,1,0xf4d293);
                Box(end,v,2,8,0x967456);
                Box(end+2,v+2,1,2,0x766250);
                for(int i=0;i<4;i++)Box(r.Next(618,704),v+r.Next(2,8),r.Next(4,21),1,0xbb895d);
            }
            Trim(610,184,126,7,0xbc9873,0xf3d49e,0x63483c);
            for(int i=615;i<729;i+=22)Box(i,185,1,5,0x977564);
            Box(630,191,82,1,0x8e765b);
        }

        private void Steps()
        {
            // Projected retaining stones: the stair treads widen toward the player.
            for(int j=0;j<10;j++)
            {
                int v=40+8*j, u=312-j*2, width=48+j*4;
                Trim(u,v,width,10,0xa38c73,0xf9dfb1,0x695548);
                Box(u+1,v+1,width-2,5,j%2==0?0xd4c8ad:0xdecbb0);
                Box(u+3,v+4,width-7,2,0xf3e1bd);
                Box(u+width-6,v+2,4,5,0x978675);
                Box(u+5+(j*17%36),v+6,6,1,0xc2ac85);
                if(j%3==0)Box(u+width/2,v+1,1,6,0xb29a7a);
                foreach(int side in new[]{u-10,u+width})
                {
                    Trim(side,v-6,11,13,0xa58b72,0xf5d9a9,0x6d6559);
                    Box(side+1,v-4,8,4,0xd2b894);
                    Box(side+1,v+2,7,1,0x827660);
                }
            }
            for(int i=0;i<2;i++)
            {
                int x0=285+i*90;
                Trim(x0,103,12,20,0xa38970,0xf4d3a5,0x544c48);
                Trim(x0-1,101,14,9,0xd7c09c,0xffe5bc,0x736451);
            }
            // Worn sill planted at the foot of the climb, not a portal across the border.
            Box(297,120,78,4,0x675850); Box(299,119,74,3,0x9b806a);
            Box(300,118,71,2,0xc7b38d); Box(306,118,19,1,0xefdbb5);
            Box(341,118,24,1,0xe5cc9f); Box(334,118,1,5,0x786251);
            for(int j=0;j<5;j++) {
                Box(300+17*j,124,6,1,0x8e7864);
            }
        }

        private void Court()
        {
            var r=new Random(877);
            Box(545,332,205,154,0x985948);
            Box(555,340,184,141,0xbf7354);
            for(int j=0;j<72;j++)
            {
                int u=r.Next(559,735),v=r.Next(346,477);
                int c=j%3==0?0xc6805b:j%3==1?0xb96e53:0xca855e;
                for(int k=0;k<3;k++)Oval(u+r.Next(-3,5),v+r.Next(-2,4),r.Next(4,12),r.Next(1,4),c);
            }
            // Faded chalk, interrupted by dirt and two long cracks. A patched corner
            // survives the gate change: it is the same pitch, before and after closing.
            void Chalk(int a,int b,int c,int d)
            {
                Line(a,b,c,d,0xe4ae82,3);
                Line(a,b,c,d,0xefd5a5,2);
            }
            Chalk(570,349,570,463); Chalk(708,349,708,463); Chalk(570,463,708,463);
            Chalk(594,345,594,382); Chalk(683,345,683,382); Chalk(594,382,683,382);
            for(int u=-42;u<=42;u++)
            {
                int dy=(int)Math.Round(30*Math.Sqrt(1-u*u/1764.0));
                Box(638+u,463-dy,2,3,0xe6c293);
                if(Math.Abs(u)<31)Box(638+u,369+dy,2,2,0xebcb9b);
            }
            for(int i=0;i<90;i++)Box(r.Next(560,728),r.Next(347,475),r.Next(1,6),r.Next(1,3),i%3==0?0xd79265:0xb97151);
            for(int i=0;i<2;i++)
            {
                int n=i==0?582:693,m=i==0?428:365;
                Line(n,m,n-7,m+17,0x955f49);
                Line(n-7,m+17,n-20,m+23,0x955f49);
                Line(n-7,m+17,n-3,m+29,0xa6644b);
            }
        }

        private void Rain(Surface[] ground)
        {
            // Locally pooled water follows stone joints, the eaves and old clay. There is no
            // colour overlay. L3 has no permanent water body on this map.
            var r=new Random(84);
            void Pool(int u,int v,int rx,int ry)
            {
                var on=ground[u+768*v];
                bool sand=on==Surface.Dust||on==Surface.Court;
                for(int n=-ry;n<=ry;n++)
                {
                    int d=(ry-Math.Abs(n))*rx/ry;
                    int left=u-d/2-r.Next(2,7)-rx/3, right=u+d*2/3+r.Next(4,12);
                    int tone=sand?0xac885f:0x8f9695;
                    for(int j=left;j<right;j++)
                    {
                        if(on!=ground[j+(v+n)*768])continue;
                        int c=n<=-ry+1 || j<left+2 || j>right-3 ? tone :
                            (j<u-4&&n<1 ? 0x91aca9:n<ry-1?0xb4cfca:0xe6d9b1);
                        Box(j,v+n,1,1,c);
                    }
                }
                Box(u-10,v-1,14,1,0xf5eeda);
                Box(u+4,v+2,6,1,0xfff2d4);
                Box(u-13,v-3,6,1,0xe8ebd7);
            }
            Pool(169,233,23,6);Pool(428,324,20,5);Pool(406,388,13,6);
            Pool(594,280,25,7);Pool(472,179,20,5);Pool(641,410,32,8);
            Pool(119,393,17,4);Pool(212,434,13,5);Pool(454,246,11,4);
            for(int j=0;j<156;j++)
            {
                int u=r.Next(49,722),v=r.Next(124,497);
                var s=ground[u+768*v];
                if(s!=Surface.Road&&s!=Surface.Lane)continue;
                Box(u,v,r.Next(4,11),1,0xc2c7b6);
                Box(u+2,v-1,r.Next(3,8),1,0xf6eed7);
            }
        }

        private void Shadows()
        {
            // A short, dense contact band plus a longer broken projection. One translucent
            // renderer means overlapping leaves do not repeatedly darken the same corner.
            foreach(var b in SummerWorldLayout.Solids)
            {
                if(b.name=="North"||b.name=="South"||b.name=="West"||b.name=="East"||b.name=="CourtSouth") continue;
                int u=b.x,v=b.y+b.h;
                if(b.name.StartsWith("Tree",StringComparison.Ordinal))
                {
                    var r=new Random(u);
                    for(int k=0;k<16;k++)
                        Oval(u+8+k*4+r.Next(-4,5),v+1+k*2+r.Next(-5,5),r.Next(8,16),r.Next(4,9),0x34374e);
                    Oval(u+11,v,17,4,0x30283d);
                    continue;
                }
                for(int n=0;n<(b.h>90?19:10);n++) Box(u+n,v+n,b.w,1,0x4d4055);
                Box(u+2,v,b.w,3,0x2c293f);
            }
            for(int i=0;i<13;i++)
            {
                Box(608+i,111+i,120,64,0x394450);
                Box(733+i,112+i,131,51,0x394450);
                Box(144+SummerWorldLayout.ShedDx+i,350+SummerWorldLayout.ShedDy+i,136,49,0x3c4251);
            }
            Line(328,356,367,383,0x303649,3);
            Oval(369,383,8,4,0x303649);
            for(int j=0;j<6;j++)Box(280+j,168+j,13,93,0x483e4a);
            Box(107,181,68,7,0x30273a);
            Box(152+SummerWorldLayout.ShedDx,398+SummerWorldLayout.ShedDy,120,5,0x30273a);
            Box(619,168,12,4,0x312a43); Box(723,168,12,4,0x312a43);
            Box(383,99,55,3,0x373148);
            Line(388,101,421,124,0x36364b,6);
            Line(430,100,463,124,0x36364b,6);
            Oval(442,123,27,7,0x36364b);
        }

        private void Dapple()
        {
            var r=new Random(304);
            void Shade(int u,int v,int spread)
            {
                for(int j=0;j<72;j++)
                {
                    int dx=r.Next(-spread,spread),dy=r.Next(-18,20);
                    if(dx*dx*2+dy*dy*10>spread*spread*2)continue;
                    Oval(u+dx,v+dy+dx/5,r.Next(4,12),r.Next(2,6),j%4==1?0x2c344f:0x414661);
                }
            }
            Shade(84,303,61); Shade(271,328,64); Shade(-76,469,38);
            Shade(516,114,55); Shade(625,113,62); Shade(886,401,36);
            Shade(-118,290,36); Shade(-137,465,29); Shade(524,483,49);
            Shade(710,285,46); Shade(312,192,47);
            Box(141+SummerWorldLayout.ShedDx,348+SummerWorldLayout.ShedDy,157,74,0x454159);
            Box(615,101,137,89,0x3f4158);
            for(int u=30;u<752;u+=37) Box(u,70,38,r.Next(7,16),0x36404e);
            for(int i=0;i<26;i++)
            {
                Box(13+i,188+i,15,276,0x353951);
                Box(32+i,179+i,228,2,0x3e415b);
            }
        }

        private void Tuft(int u,int v,int size,Random r)
        {
            for(int k=0;k<size;k++)
            {
                int a=u+r.Next(-5,7),b=v+r.Next(-3,3);
                Box(a,b,4,2,0x6b8749);
                Line(a+2,b+1,a,b-r.Next(2,5),0x819e48,2);
                Box(a+2,b-3,1,4,0xb6c954);
                Box(a+3,b-4,2,2,0xd0d366);
            }
        }

        private void Growth(Surface[] ground)
        {
            var r=new Random(433);
            for(int j=0;j<3800;j++)
            {
                int a=r.Next(23,747),b=r.Next(78,497),k=a+768*b;
                if(ground[k]!=Surface.Bank) continue;
                bool seam=ground[k-10]!=Surface.Bank||ground[k+10]!=Surface.Bank||
                          ground[k-768*6]!=Surface.Bank||ground[k+768*6]!=Surface.Bank;
                if(j%4==0||seam&&j%2==0)Tuft(a,b,2,r);
                else Box(a,b,r.Next(3,8),2,j%2==0?0xb8c469:0x809947);
            }
            for(int i=0;i<10;i++)
            {
                int u=28+i*28;
                Shrub(u,484+(i%3)*9,21,r);
                if(i<6) Shrub(443+i*17,476+i%3*5,15,r);
            }
            for(int i=0;i<10;i++)
            {
                if(i<5)Shrub(711+i*9,225-i%2*12,16,r);
            }
            foreach(int u in new[]{296,311,326,391,402,582,623,705,713})
                Tuft(u,262+r.Next(1,5),4,r);
            for(int i=0;i<45;i++)
            {
                int u=r.Next(40,723),v=r.Next(100,462);
                if(ground[u+768*v]==Surface.Bank)continue;
                Box(u,v+1,5,1,0xbca171);
                Box(u,v,3,1,0xe7b557); Box(u+3,v-1,2,1,0xd88d4b);
            }
            // Wildflower drifts mark the edges of the seating area, never the lane centre.
            foreach(var position in new[]{(44,380),(133,451),(251,478),(714,220),(461,464),(376,209)})
                for(int j=0;j<8;j++)
                {
                    int u=position.Item1+r.Next(-13,13),v=position.Item2+r.Next(-6,7);
                    Line(u,v,u+1,v+4,0x638245);
                    Box(u-2,v-1,5,2,j%2==1?0xfddd78:0xf5e4bc); Box(u,v-2,2,3,0xe68b3c);
                }
        }

        // The ridge and town behind the steps are intentionally separate from the roof silhouettes.
        private void Terrace()
        {
            Box(0,0,768,77,0x68865a);
            var r=new Random(369);
            foreach(int a in new[]{225,376,476,555,674})
            {
                int b=a==225?303:Math.Min(767,a+(a==476?78:111));
                Trim(a,6,b-a,59,0xc7ae87,0xecdaae,0x66574e);
                Box(a+3,14,b-a-7,25,0x978575);
                Box(a+5,38,b-a-10,5,0xb49e82);
                for(int u=a+10;u<b-20;u+=27)
                {
                    Trim(u,30,18,23,0x726760,0xd0b78e,0x504b4b);
                    Box(u+2,33,14,16,0x546471);
                    Box(u+4,37,11,10,0x749298);
                    Box(u+9,32,2,19,0x554849); Box(u+2,38,14,1,0x4e5559);
                    Trim(u-1,51,20,4,0x957454,0xe4c290,0x624f45);
                }
            }
            // Recessed landing; tile the shoulders as retaining stone, not another staircase.
            for(int i=5;i<7;i++)
            {
                int v=15+i*9;
                for(int a=260-(i%2)*8;a<755;a+=18)
                {
                    int u=a+(i%3);
                    if(u>285&&u<366)continue;
                    int shade=r.Next(3);
                    Trim(u,v,19,10,shade==0?0x968673:shade==1?0x9f947b:0xb7a385,0xd8bd93,0x6f685f);
                }
            }
            Box(306,0,60,39,0x9c9c82);
            for(int i=0;i<5;i++)
            {
                int tread=i<3?0x6e7973:0x8f8c79;
                Trim(308,2+i*7,56,8,tread,i<3?0x848d7a:0xb0a184,0x545a56);
            }
            for(int j=0;j<2;j++)
            {
                int start=j==0?288:367;
                for(int i=0;i<6;i++)
                    Trim(start+(i%2),i*8,17,9,i%2==0?0xad9577:0xb3a183,0xd6c19d,0x655953);
            }
            // Re-open the painted upper treads in the gap cut through the terrace.
            for(int j=0;j<5;j++)
            {
                int v=40+8*j, u=312-j*2, width=48+j*4;
                Box(u,v,width,9,0x6c5e4f);
                Box(u+1,v+1,width-2,6,j<2?0xac9c85:0xd5c6a6);
                Box(u+1,v+5,width-3,2,j<2?0xcbbb98:0xf1dfb6);
                Trim(u-10,v-5,10,13,0xb69e7c,0xf2d7a2,0x625545);
                Trim(u+width,v-5,10,13,0xb49c7b,0xf1daae,0x625545);
            }
        }

        private void Roofline()
        {
            // Cool roofs, aerials and a short washing line above the old yard.
            for(int side=0;side<2;side++)
            {
                int u=side==0?0:374,width=side==0?290:396;
                Box(u,0,width,31,0x677689);
                for(int i=0;i<width;i+=8)
                {
                    Box(u+i,0,3,31,0x46586b);
                    Box(u+i+3,0,2,31,0x93a2a4);
                }
                Box(u,26,width,5,0x3a4350);
                Box(u,25,width,2,0x9c9e91);
                for(int i=0;i<width;i+=10)Box(u+i,31,6,3,0x50463f);
            }
            // Keep the tower silhouette separate from the quieter residential skyline.
        }

        // Overlapping dark, mid and sunlit clusters. No blended fringes or repeated hedge stamp.
        private void Shrub(int u,int v,int radius,Random r)
        {
            int size=Math.Max(2,radius/4);
            Oval(u,v,radius,radius/2,0x345044);
            for(int layer=0;layer<3;layer++)
            {
                int tone=layer==0?0x496946:layer==1?0x658246:0x8eab49;
                for(int i=0;i<14;i++)
                {
                    int dx=r.Next(-radius+size,radius-size);
                    int dy=(int)Math.Sqrt(radius*radius-dx*dx)/2;
                    int a=u+dx-layer,b=v+(1-layer)*dy/2-layer*size+r.Next(-size,size);
                    Oval(a,b,r.Next(size,size*2),size,tone);
                    if(layer==2)
                    {
                        Box(a-2,b-size,4,2,0xb3bd56);
                        if(i%3==1)Box(a+2,b-size+1,3,2,0xd3cc65);
                    }
                }
            }
        }

        private void NorthTrees()
        {
            var r=new Random(48);
            var hill=new Random(771);
            Shrub(311,18,26,hill); Shrub(336,5,19,hill); Shrub(354,13,20,hill);
            Shrub(360,33,17,hill); Shrub(307,34,13,hill);
            for(int u=0;u<306;u+=24)Shrub(u,r.Next(21,42),r.Next(15,25),r);
            for(int i=0;i<7;i++)
            {
                Shrub(277+i*3,53+i*5,r.Next(8,14),r);
                Shrub(374+i*3,29+i*7,r.Next(8,15),r);
            }
            for(int u=434;u<760;u+=16)
            {
                if(u<493||u>564) Shrub(u,r.Next(61,76),r.Next(10,19),r);
                if(u<492||u>570) Shrub(u+12,r.Next(7,21),r.Next(15,30),r);
            }
        }

        private void Side(int u)
        {
            var r=new Random(43+u);
            int v=u==0?174:73;
            Box(u,v,22,512-v,0x625746);
            for(int j=v;j<516;j+=15)
            {
                Trim(u+2,j,18,14,0x8a806a,0xc6ae85,0x544e45);
                Box(u+10,j+2,6,10,0x746859);
            }
            for(int j=v;j<519;j+=17)
                if(j%5!=0)Shrub(u+(u==0?5:18),j,r.Next(12,24),r);
        }

        private void Gardens()
        {
            var r=new Random(472);
            for(int side=0;side<2;side++)
            {
                int u=side==0?0:426, width=side==0?341:342;
                Trim(u,495,width,18,0x9a785f,0xe4c89c,0x584f47);
                for(int i=0;i<width-21;i+=21)
                {
                    Trim(u+i,491,22,12,0xb3a181,0xe1c99c,0x5e5149);
                    if(i%5!=1)Shrub(u+i,509+r.Next(-9,6),r.Next(11,19),r);
                }
            }
        }

        private void TowerLegs()
        {
            Trim(380,90,62,10,0x8a7965,0xe4d3b1,Ink);
            for(int u=385;u<440;u+=42)
            {
                Trim(u,45,9,52,0x958679,0xe3d3b4,0x514c4a);
                Box(u+2,58,3,32,0xc3af94);
                Trim(u-2,88,13,9,0x8a8071,0xe6cfab,0x524a48);
            }
            Line(391,54,428,88,0x3f5364,4); Line(391,53,428,87,0x7a929c,2);
            Line(391,88,428,54,0x384657,4); Line(391,87,428,53,0x8b9b9f,2);
            Box(438,43,2,53,Slate);Box(447,36,2,60,Slate);
            for(int i=0;i<9;i++) Box(437,43+6*i,13,2,0x676157);
            for(int i=0;i<3;i++) Box(437,49+12*i,12,1,0xbb9d6f);
            Trim(398,45,24,13,0x506e79,0x7897a5,Slate);
        }

        private void Tank()
        {
            Oval(410,42,37,12,Slate);
            Oval(410,41,35,10,0x3d657b);
            Box(373,14,75,29,Slate);
            Box(375,15,71,26,0x4d8498);
            Box(380,17,44,25,0x7db8c0);
            Box(385,20,13,22,0xb6dcd4);
            Box(429,17,15,26,0x39617a);
            for(int i=0;i<71;i++)
            {
                int j=32-(35-i)*(35-i)/220;
                Box(375+i,j,1,5,i<48?0xf5e5ba:0xbab196);
                Box(375+i,j+5,1,3,i<48?0xd96144:0x8e483e);
                Box(375+i,j+9,1,2,0x2c4b61);
                if(i%11==0)Box(375+i,j-2,1,1,0x365664);
            }
            Oval(410,15,38,10,0x385065);
            Oval(410,13,37,9,0xd4e5cf);
            Oval(410,13,34,7,0x84b3bc);
            Oval(410,11,10,4,0x446277);
            Oval(410,9,10,3,0xd7daae); Box(390,10,7,2,0xffe5ae);
            Box(437,23,2,20,0x41576b); Box(447,22,2,20,Slate);
            Line(439,22,446,22,Slate,2);
            for(int i=0;i<3;i++)Box(437,25+6*i,12,2,0x5c5950);
        }

        private void TowerCover()
        {
            // The player's view from under the arcade crosses a leafy crown, not empty sky.
            var r=new Random(763);
            Line(471,49,388,20,0x574434,5);
            for(int n=0;n<10;n++)Shrub(378+10*n,30+(n>6?10:4),r.Next(14,21),r);
            for(int n=0;n<6;n++)Shrub(389+11*n,46+n%2*7,r.Next(13,18),r);
        }

        private void Wall(int left,int top,int width,int height)
        {
            int bottom=top+height;
            var r=new Random(left+top);
            Box(left,top,width,height,0x69514b);
            // Selective flaked plaster exposes grouped old brick. Mortar stays cooler than the cap.
            for(int row=0;row<height-6;row+=6)
            {
                int u=left+1;
                while(u<left+width-2)
                {
                    int length=Math.Min(r.Next(11,20),left+width-1-u);
                    int c=r.Next(3);
                    Box(u,bottom-row-6,length-1,5,c==0?0x9e6552:c==1?0xc58769:0xae7359);
                    Box(u,bottom-row-6,length-3,1,0xe2a87e);
                    u+=length;
                }
            }
            int depth=height-8;
            for(int j=0;j<width-4;)
            {
                int width0=Math.Min(r.Next(4,13),width-2-j);
                int delta=r.Next(-6,5);
                if(j%7==0)delta-=6;
                depth=Math.Max(11,Math.Min(height-5,depth+delta));
                Box(left+2+j,top+3,width0,depth-1,0x987460);
                Box(left+2+j,top+3,width0,depth-3,0xd7bd92);
                Box(left+2+j,top+3,width0,depth/2,0xe0c69c);
                if(j%3==1)Box(left+j+3,top+depth-4,4,2,0xb89778);
                j+=width0;
            }
            Box(left+1,top+3,width-2,9,0xab9078);
            Box(left,top+height-4,width,4,0x624c46);
            Box(left+2,top+height-4,width-5,1,0x99785c);
            for(int i=0;i<width-2;i+=22)
            {
                int sw=Math.Min(23,width-i);
                Trim(left+i,top-3,sw,11,0xa59984,0xf2daae,0x584e49);
                Box(left+i+1,top,sw-4,3,0xc7b99b);
            }
            for(int i=0;i<2;i++)
            {
                int a=i==0?left:left+width-12;
                Trim(a,top-1,12,height+1,0xab866d,0xf6dbaf,0x604c43);
                Box(a+3,top+4,5,height-7,0xc69c76);
                Trim(a-2,top-6,16,13,0xb9a082,0xffe4b7,0x5c5049);
                Box(a-1,top-3,12,4,0xdec4a0);
            }
            for(int i=0;i<width/30;i++)
            {
                int a=left+18+r.Next(width-36);
                Box(a,top+13,2,r.Next(3,11),0xc2a682);
                Box(a+3,top+13,1,3,0xc8ad85);
            }
            // Ivy trails descend unevenly from the ends, avoiding stops and the breach.
            for(int i=0;i<width/37;i++)
            {
                int u=left+21+r.Next(width-47);
                if(left==495&&u>=520&&u<=587)u+=74;
                for(int j=0;j<r.Next(4,8);j++)
                {
                    int v=top-6+j*3;
                    u+=r.Next(-3,4);
                    Box(u,v,4,4,0x496847); Box(u-1,v,4,2,0x7d9949);
                    Box(u-1,v-1,2,1,0xb2c45c);
                }
            }
        }

        private void WallEnd()
        {
            Trim(280,133,14,129,0x8c6857,0xe0c198,0x624d44);
            for(int i=135;i<250;i+=14)
            {
                Trim(279,i,14,15,0xb2a389,0xe4d2b2,0x695c50);
                Box(281,i+3,6,9,0xc6b598);
            }
            Trim(278,130,17,11,0x9b8c76,0xf1d6ab,0x605753);
            Trim(278,173,15,21,0x697b79,0xbbc7b5,0x4c4848);
            Box(281,177,8,4,0x364253);Box(284,185,3,3,0xe4bd80);
            Line(285,169,285,139,0x464047);
        }

        private void Post(int u,int v,int height)
        {
            Trim(u,v,9,height,Wood,0xf6c289,0x4c3937);
            Box(u+2,v+4,2,height-10,0xba7a52);
            Trim(u-2,v+height-7,13,9,0x71695f,0xe4c49b,0x493f3b);
            Box(u+1,v+height-4,5,3,0x9f8d75);
        }

        private void Posts()
        {
            Post(614,93,74);
            Post(722,93,74);
            Line(618,137,646,107,0x543b39,6);
            Line(618,136,646,106,0xb8764a,3);
            Line(725,137,696,107,0x563c3a,6);
            Line(725,136,696,106,0xb36d44,3);
            Box(619,108,107,10,Ink); Box(619,109,107,5,Oak);
            Box(616,142,5,2,0xddab6f);Box(724,142,5,2,0xe6b373);
        }

        private void Arcade()
        {
            // Blue-grey glazed pantiles. Shorter rows toward the ridge, alternating exposed lips.
            var r=new Random(719);
            for(int v=38;v<110;v++)
            {
                int inset=(109-v)/3;
                Box(595+inset,v,158-inset*2,1,0x303f4e);
                Box(596+inset,v,154-inset*2,1,0x536877);
                for(int i=-6;i<=6;i++)
                {
                    int a=670+i*(94+(v-38)/2)/10;
                    if(a<597+inset||a>741-inset)continue;
                    Box(a,v,6,1,0x394f5d); Box(a+2,v,4,1,0x7a949a);
                    Box(a+2,v,1,1,0xabc1b6);
                }
                if(v%9==1)Box(596+inset,v,155-inset*2,1,0x394958);
                if(v%9==2)Box(596+inset,v,155-inset*2,1,0x708b95);
            }
            Trim(597,109,156,10,0x744c39,0xd09865,Ink);
            for(int i=600;i<746;i+=10)
            {
                Trim(i,105,9,8,0x506875,0x9db4af,0x2d3b4b);
                Box(i+2,114,4,5,0xc28c57);
                if(r.Next(3)==0)Box(i,102,5,1,0xb6ba89);
            }
            Trim(609,35,131,8,0x5d777e,0xaac2b6,0x30404b);
            foreach(int edge in new[]{602,743})
            {
                int next=edge<650?edge+16:edge-16;
                Line(edge,106,next,39,0x324150,7);
                Line(edge,106,next,39,0x8fa59f,3);
                Trim(next-2,31,11,9,0x606e71,0xc0bda1,0x424048);
            }
            // Small wind chime on the near post, well below the HUD.
            Box(705,119,1,6,0x675958);
            Oval(705,126,5,4,0x3d657a); Oval(704,125,3,3,0x96c6c5);
            Box(705,129,1,4,Steel); Box(704,132,4,8,0xc7634d); Box(704,132,1,6,Sun);
        }

        private void Goal()
        {
            Wall(545,295,201,51);
            // Faded white target line on the old back wall; no new imitation goal in the lot.
            Line(596,309,680,309,0x987d6a,5);
            Line(596,309,596,342,0x987d6a,5);
            Line(680,309,680,342,0x987d6a,5);
            Box(595,308,88,3,0xf7dfb4);Box(595,309,3,34,0xf2dcb6);Box(680,309,3,34,0xf5deb0);
            Box(598,341,10,2,0xe7cead); Box(671,341,9,2,0xe7cead);
            Box(643,309,5,1,0xccac88);Box(680,330,2,2,0xb5956f);
            // Hoop fastening marks and the lip that remains solid even with the gate open.
            Trim(545,330,12,29,0x657881,0x9db0a5,0x37444e);
            Box(549,335,3,19,0x485e65);
            Trim(544,350,14,9,0x8a7765,0xd8c39f,0x5a4a41);
            Trim(564,311,22,17,0x416477,0xb7c6b8,0x364857);
            Box(568,315,13,1,0xb6c5a4);Box(568,319,9,1,0xb6c5a4);Box(568,323,7,1,0xb6c5a4);
        }

        private void Pier()
        {
            Trim(545,425,12,70,0x6c7771,0xa4b1aa,0x3e474a);
            for(int i=434;i<486;i+=8)Box(549,i,4,5,0x47545a);
            Trim(543,417,16,16,0x957859,0xe0c28f,0x504c45);
            Trim(545,409,12,11,0x526678,0xb3c4af,0x3d4650);
        }

        private void Curb()
        {
            Trim(554,475,194,19,0x99735d,0xddbb8f,0x5b4540);
            for(int i=554;i<734;i+=17)Trim(i,473,18,10,0xb9a181,0xecd6b1,0x72594b);
        }

        private void ShutGate()
        {
            // Only the west gate changes footprint. The painted target is covered by bolted
            // sheet metal instead of silently replacing the entire playing surface.
            for(int i=0;i<10;i++)
            {
                int u=560+i*18;
                Trim(u,306,19,43,i%2==0?0x6d8791:0x627a85,0x9cabad,0x455260);
                for(int k=3;k<=13;k+=5)
                {
                    Box(u+k,309,1,36,0x8ca1a5);
                    Box(u+k+1,309,2,36,0x4e6676);
                }
                Box(u+3,315,2,2,0xc8b996);Box(u+9,341,2,2,0xc8b996);
            }
            Trim(560,310,180,6,0xa76447,0xdb9959,0x563e38);
            Trim(560,342,180,6,0xa86b46,0xd59052,0x554039);
            Line(654,339,706,312,0x4b403e,5); Line(654,338,706,311,0xcb8b52,3);
            Trim(544,351,13,77,0x435964,0xc3c5b1,0x2c3a44);
            for(int j=355;j<423;j+=7)
            {
                Box(546,j,9,2,0xa7b7ac);
                Line(546,j+1,553,j+6,0x778b8c);
                Line(553,j+1,546,j+6,0x778b8c);
            }
            Trim(540,386,16,11,0xc79a56,0xf5d085,0x584842);
            Box(546,389,3,4,0x574139);
        }

        private void Bikes()
        {
            // Separate frames, spokes and kick stands retain the shadow cast on the paving.
            Post(146,335,65);
            Post(271,335,65);
            Line(149,355,170,338,Wood,4);
            Line(275,355,254,338,Wood,4);
            Trim(151,357,123,5,0x6b7676,0xc8cac0,0x393f48);
            for(int k=0;k<2;k++)
            {
                int u=161+k*59, paint=k==0?0xb4513d:0x326d91;
                foreach(int offset in new[]{0,31})
                {
                    int a=u+offset;
                    Oval(a,386,13,13,0x343946);
                    Oval(a,386,11,11,0xabb5ac);
                    Oval(a,386,10,10,0);
                    for(int t=-1;t<=1;t++)
                    {
                        Line(a-9,386+t*6,a+9,386-t*6,0xcbd0bf);
                        Line(a+t*6,377,a-t*6,395,0xcbd0bf);
                    }
                    Box(a-2,385,4,3,0x47515a);
                }
                Line(u,385,u+13,369,Ink,3);
                Line(u,385,u+13,369,paint,2);
                Line(u+13,369,u+18,386,paint,3);
                Line(u+18,386,u,386,0x36404a,2);
                Line(u+31,386,u+25,361,0x3e4551,2);
                Line(u+27,369,u+19,386,paint,2);
                Line(u+26,371,u+14,371,paint,2);
                Line(u+13,369,u+11,364,Slate,2);
                Trim(u+5,362,13,5,0x69463c,0xc58452,0x382d32);
                if(k==0)Box(u+21,361,9,2,0x363646);
                else
                {
                    // Exposed front fork and a swept grip; no opaque basket floats above the wheel.
                    Line(u+29,382,u+25,366,0x9da5a0);
                    Line(u+26,369,u+24,356,0x404852,3);
                    Line(u+25,366,u+24,357,0xb3b6aa);
                    Line(u+24,357,u+19,354,0x525c60,2);
                    Box(u+16,353,5,3,0x383c45);
                }
                Oval(u+18,386,5,4,0x5a6064);
                Oval(u+17,385,3,2,0xb3b3a0);
                Line(u+18,386,u+20,393,0x443a3d,2);
                Box(u+19,393,6,2,0x4a4442);
                Trim(u-9,368,16,3,0x95674a,0xd4aa75,Slate);
                // Both wheels stay fully readable under the tin shelter.
            }
        }

        private void TinRoof()
        {
            // Oxidised corrugated tin has a longer pitch than the shop or arcade tiles.
            var r=new Random(705);
            for(int i=0;i<44;i++)
            {
                int cut=(43-i)/4, v=296+i;
                Box(128+cut,v,170-cut*2,1,0x364456);
                if(i==0||i==43)continue;
                Box(130+cut,v,166-cut*2,1,0x667d89);
                for(int j=-8;j<=8;j++)
                {
                    int a=211+j*(145+i/2)/18;
                    Box(a,v,3,1,0x475c6b);
                    Box(a+3,v,2,1,0x95a9ab);
                    if(i%17==2)Box(a+1,v,6,1,0x839895);
                }
            }
            for(int i=0;i<32;i++)
            {
                int a=r.Next(140,275),v=r.Next(298,337);
                Box(a,v,r.Next(1,4),r.Next(1,3),i%4==0?0xb47b57:0x8a725f);
            }
            Trim(138,292,150,6,0x5b6568,0xafb3aa,0x39434b);
            Trim(129,339,168,7,0x4f5455,0xabb5af,0x423a40);
            for(int u=137;u<291;u+=14)
            {
                Box(u,341,2,2,0xaba491);
                Box(u+5,345,4,3,0x5c5149);
            }
            for(int i=0;i<6;i++)
            {
                int u=136+i*8;
                Box(u,341,6,3,0x586846); Box(u+1,340,4,2,0x98a74f);
                Box(u+1,339,2,1,0xcabb6e);
            }
        }
        // The painted school-gate pictogram belongs on the verge, not in the walking lane.
        private void SchoolDirection()
        {
            Trim(337,438,4,22,Wood,Oak,Ink);
            Trim(327,425,22,15,Steel,Blue,Ink);
            Box(329,427,18,10,Slate);
            Box(332,431,12,2,Paper);
            Box(332,432,2,4,Paper); Box(342,432,2,4,Paper);
            Box(337,427,1,4,Paper); Box(338,427,4,2,Red);
            Line(329,435,327,437,Sun);
            Box(327,435,1,3,Sun); Box(327,437,3,1,Sun);
        }

        internal static void PaintFarewellBoxes(Action<SummerWorldInk> submit)
        {
            // Off the original 384 anchor, against the east edge of the courtyard path,
            // with a feet-sort at the ground contact. No collision footprint in the lane.
            var p = new SummerWorldInk("Farewell packed cartons", 426, 428, 38, 34, 456);
            p.Oval(445,457,18,3,0x997451);
            p.Trim(441,444,20,13,0xa67047,0xd7a66b,Ink);
            p.Trim(427,439,19,15,0xb78658,0xe5b779,Ink);
            p.Trim(430,429,14,11,0xc89661,0xe8c180,Ink);
            p.Box(437,431,3,8,0xd6a963); p.Box(434,440,3,12,0xe9c388);
            p.Box(449,445,2,10,0xc59862); p.Box(442,447,5,2,Paper);
            submit(p);
        }

        private void Home()
        {
            Trim(410,431,6,41,Wood,Sun,Ink);
            Trim(399,421,28,21,Oak,Sun,Ink);
            Box(408,431,10,7,Paper);
            for(int i=0;i<6;i++) Box(406+i,430-i,14-i*2,2,Paper);
            Box(411,434,4,4,Ink);
        }

        private void Football()
        {
            Oval(504,389,10,3,Wood);
            Oval(504,382,10,10,Slate);
            Oval(504,382,9,9,0xc7b7ab);
            Oval(502,380,8,8,Paper);
            Oval(502,381,3,3,Slate);
            Box(498,375,3,2,Slate);
            Line(506,382,511,380,Slate,2);
            Box(506,387,4,3,Slate);
        }

        private void Cover()
        {
            Trim(634,151,82,41,Paper,Sun,Clay);
            for(int i=0;i<8;i++) for(int j=0;j<4;j++)
                if((i+j)%2==0) Box(635+10*i,152+9*j,10,9,0xd87858);
            Trim(639,155,22,14,Oak,Sun,Ink);
            Box(642,156,12,7,Paper);
            Oval(661,160,5,4,Red);
        }
    }
}
