using System;

namespace StudentGrowth
{
    internal sealed partial class SummerWorldInk
    {
        // L1: one master plan. The bone-white main lane branches before the public
        // park; the balcony is intentionally not inside the gate. The small dirt trail
        // turns inside the park rather than continuing straight to the stone.
        internal static Surface[] OutdoorMaterials()
        {
            var bed = new Surface[768*512];
            void Bed(Surface kind,int u,int v,int rx,int ry)
            {
                for(int j=-ry;j<=ry;j++) {
                    if(v+j<0||v+j>=512)continue;
                    int reach=(int)Math.Round(rx*Math.Sqrt(1-j*j/(float)(ry*ry)));
                    for(int i=Math.Max(0,u-reach);i<=Math.Min(767,u+reach);i++)bed[i+(v+j)*768]=kind;
                }
            }
            void Path(Surface kind,int rx,int ry,params int[] p)
            {
                for(int i=2;i<p.Length;i+=2)
                {
                    int a=p[i-2], b=p[i-1], dx=p[i]-a, dy=p[i+1]-b;
                    int count=Math.Max(1,Math.Max(Math.Abs(dx),Math.Abs(dy))/6);
                    for(int n=0;n<=count;n++) Bed(kind,a+n*dx/count,b+n*dy/count,rx,ry);
                }
            }
            void Rect(Surface kind,int u,int v,int width,int height)
            {
                for(int j=v;j<v+height;j++)for(int i=u;i<u+width;i++)bed[i+j*768]=kind;
            }

            Path(Surface.Dust,41,25, 477,168,473,137,506,117,555,117,610,138,651,132,673,112);
            Bed(Surface.Dust,646,131,61,26);
            Path(Surface.Lane,40,27, 370,216,335,187,265,168,191,155);
            Path(Surface.Lane,34,31, 375,343,312,322,269,336,238,375,185,391);
            Bed(Surface.Dust,159,397,117,51);
            Path(Surface.Dust,46,27, 608,381,587,407,541,423,498,413,448,397,393,398);
            Bed(Surface.Dust,607,388,103,47);
            Path(Surface.Road,43,34, 384,519,382,447,401,393,400,367,376,338,373,290,
                382,237,403,210,459,198,477,172);
            Bed(Surface.Lane,171,148,111,54);
            Rect(Surface.Landing,69,81,190,89);
            Rect(Surface.Landing,56,282,213,93);
            Rect(Surface.Landing,515,280,193,98);
            Rect(Surface.Stairs,294,216,206,71);
            // Carry the pale lane continuously across the open gate, then let it turn to earth.
            Path(Surface.Road,35,16, 475,172,473,145,481,140);
            return bed;
        }


        internal static void PaintOutdoor(Action<SummerWorldInk> emit)
        {
            var bed=OutdoorMaterials();
            void Draw(string id,int u,int v,int width,int height,int anchor,Action<SummerWorldInk> fill)
            {
                var tile=new SummerWorldInk(id,u,v,width,height,anchor);
                fill(tile);
                emit(tile);
            }

            Draw("L2 Meadow",0,0,768,512,-700,p=>p.Verge(bed));
            Draw("L2 Packed earth",34,71,697,407,-696,p=>p.HillSoil(bed));
            Draw("L2 Pavers",25,67,541,445,-694,p=>p.HillStones(bed));
            Draw("L2 Deck",62,76,204,107,-690,p=>p.HillDeck(69,83,190,89,0));
            Draw("L2 Workshop",51,276,224,107,-689,p=>p.HillDeck(56,281,213,95,1));
            Draw("L2 Rain boards",510,271,203,115,-688,p=>p.HillDeck(515,280,193,98,2));
            Draw("L2 Ascent",286,193,219,115,-684,p=>p.Ascent());
            Draw("L2 Park sill",400,151,141,36,-682,p=>p.ParkSill());
            Draw("L2 Settled soil",631,105,63,34,-681,p=>p.HillMound());
            Draw("L3 Coursed rain",24,71,718,434,-657,p=>p.HillRain(bed));
            Draw("L4 Dapple",0,76,768,436,-652,p=>p.HillShade(false));
            Draw("L4 Contact shadows",13,55,745,413,-650,p=>p.HillShade(true));
            Draw("L4 Edges",0,42,768,470,-640,p=>p.HillVerge(bed));

            // The town is below the balcony. An open rail frames a familiar cistern;
            // there is no full screen vignette, occluding label or artificial arrow.
            Draw("L5 Town",0,0,768,97,57,p=>p.HillVista());
            Draw("L5 Lookout rail",22,43,262,48,87,p=>p.LookoutRail());
            Draw("L5 Ridge",352,36,64,143,167,p=>p.ParkSpur());
            Draw("L5 Garden",530,117,223,102,155,p=>p.ParkHedge());
            Draw("L5 Gate foot",371,143,194,32,170,p=>p.ParkPiers(false));
            Draw("L5 Top west gate",366,74,54,88,171,p=>p.ParkPiers(true));
            Draw("L5 Top east gate",518,74,50,88,171,p=>p.ParkPiers(true));
            Draw("L5 Boundary stone",653,61,48,48,102,p=>p.HillStone());
            Draw("L5 West revetment",0,192,295,89,211,p=>p.HillRetaining(0,209,294));
            Draw("L5 East revetment",498,194,270,89,219,p=>p.HillRetaining(500,217,268));
            Draw("L5 Back of shed",50,239,218,76,310,p=>p.RepairWall());
            Draw("L5 Tool stand",73,294,39,67,355,p=>p.ToolStand());
            Draw("L5 Shed posts",53,263,219,115,367,p=>p.HillPosts(61,252,367));
            Draw("L5 Top tin",44,182,238,115,368,p=>p.WorkshopRoof());
            Draw("L5 Parked",125,283,119,75,349,p=>p.HillBike(false));
            Draw("L5 Repair",125,283,119,75,349,p=>p.HillBike(true));
            Draw("L5 Shed spokes",194,294,43,43,350,p=>p.Spokes(215,315,true));
            Draw("L5 Wheel aligned",203,284,25,10,351,p=>p.ValveWitness());
            Draw("L5 Repair stool",228,345,36,39,377,p=>p.HillStool());

            Draw("L5 Arcade back",508,219,205,85,294,p=>p.RainBack());
            Draw("L5 Arcade posts",505,253,213,123,366,p=>p.HillPosts(520,692,366));
            Draw("L5 Top tiles",491,165,239,126,367,p=>p.RainRoof());
            Draw("L5 Delivered cloth",617,361,103,65,-620,p=>p.HillCloth());
            Draw("L5 Rolled cloth",649,295,40,39,329,p=>p.HillRoll());
            Draw("L5 Wrapped lunch",612,283,39,37,330,p=>p.LunchTin());
            Draw("L5 Comic",579,285,31,34,331,p=>p.LoanComic());
            Draw("L3 Drips",33,245,703,156,369,p=>p.RoofWater());
            Draw("L5 Verge",0,453,768,59,493,p=>p.HillFooter());
        }

        private void HillSoil(Surface[] plan)
        {
            var r=new Random(78013);
            for(int n=0;n<3200;n++)
            {
                int a=r.Next(42,714),b=r.Next(81,460);
                if(plan[a+b*768]!=Surface.Dust)continue;
                int c=n%5==0?0xd3a46f:n%3==0?0xe6bf88:0xdcb37a;
                if(n<2100) Oval(a,b,r.Next(7,18),r.Next(3,9),c);
                else
                {
                    Box(a,b,r.Next(2,8),1,n%3==0?0xc99c6a:0xefd197);
                    if(n%7==0)Box(a+2,b+2,3,1,0xefcf9c);
                }
            }
            // A short pair of worn curves below the stand, not a track through the lawn.
            for(int i=0;i<101;i++)
            {
                int v=402+i*i/260;
                if(r.Next(4)!=0)Box(143+i,v,2,1,0xc39866);
                if(r.Next(5)!=0)Box(143+i,v+3,2,1,0xe9c286);
            }
        }

        // A whole slab finishes each course even if its two corners overlap grass.
        // No pixels copied from the old street: the rake of the slope bends these courses.
        private void HillStones(Surface[] plan)
        {
            int[] chalk={0xdeccb0,0xe5d2af,0xe1c9a4,0xe3d2b4,0xdcc5a3,0xe8d5b3,0xdac4a5};
            int[] old={0xc4b593,0xbdb19a,0xd4bd98,0xc7b69b,0xcbb99a,0xcbbb9c,0xd3c1a3};
            var r=new Random(371);
            for(int y0=71;y0<513;)
            {
                int sy=r.Next(10,17);
                for(int x0=35+r.Next(17);x0<555;)
                {
                    int sx=r.Next(16,34),u=Math.Min(x0+sx/2,767),v=Math.Min(y0+sy/2,511);
                    var kind=plan[u+v*768];
                    if(kind==Surface.Road||kind==Surface.Lane)
                    {
                        bool bright=kind==Surface.Road;
                        int mid=(bright?chalk:old)[r.Next(7)];
                        int sun=bright?0xf3dfb9:0xe2cdab,trim=bright?0xc8b08c:0xab987f;
                        int a=r.Next(1,9),b=r.Next(1,7),c=r.Next(0,6),d=r.Next(0,5);
                        for(int i=0;i<sy;i++)
                        {
                            int k=Math.Max(0,Math.Max(a-i*2,b+i-sy));
                            int length=sx-k-Math.Max(0,Math.Max(c-i,(i+d-sy)*2));
                            Box(x0+k,y0+i,length,1,trim);
                            if(i!=sy-1)Box(x0+k,y0+i,length-1,1,mid);
                            if(i==0&&a>2)Box(x0+k+1,y0+i,length-4,1,sun);
                            if(i<a/2+1)Box(x0+k,y0+i,1,1,sun);
                        }
                        if(c>4)Box(x0+5,y0+4,6,1,sun);
                        if(b==6)
                        {
                            Box(x0+sx-7,y0+sy-3,3,1,trim);
                            Line(x0+5,y0+sy-2,x0+8,y0+sy-5,trim);
                        }
                    }
                    x0+=sx;
                }
                y0+=sy;
            }
            var raw=(int[])pixels.Clone();
            for(int j=3;j<h-3;j++)for(int i=3;i<w-3;i++)
            {
                int dx=Math.Abs((j+18)%45-22)/5-2,dy=Math.Abs((i+14)%68-34)/8-2;
                pixels[j*w+i]=raw[(j+dy)*w+i+dx];
            }
        }

        private void HillDeck(int u,int v,int width,int height,int variant)
        {
            var r=new Random(u);
            int[] timber=variant==0?new[]{0xb98961,0xc69c70,0xbb9064,0xca9c73}
                :variant==1?new[]{0xaaa094,0xbeb198,0xb6a894,0xc5b798}
                :new[]{0xa07960,0xb78f6e,0xb48d6a,0xba9470};
            int hi=variant==1?0xe1d1ad:0xe3b681;
            int seam=variant==1?0x7c736a:0x6b5148;
            Trim(u-2,v-2,width+4,height+7,0x927354,hi,0x574641);
            for(int j=v;j<v+height;j+=variant==1?22:12)
            {
                int depth=Math.Min(variant==1?22:12,v+height-j);
                for(int a=u;a<u+width;)
                {
                    int span=Math.Min(r.Next(variant==1?36:64,variant==1?56:96),u+width-a);
                    if(u+width-a-span<20)span=u+width-a;
                    Box(a,j,span,depth,seam);Box(a+1,j,span-2,depth-1,timber[r.Next(4)]);
                    Box(a+1,j,span-3,1,hi);
                    if(depth>5)
                    {
                        if(variant!=1)
                        {
                            for(int i=3;i<span;i+=span-7)Box(a+i,j+4,2,2,0x74534c);
                            Box(a+r.Next(6,12),j+3,r.Next(4,12),1,hi);
                            if(r.Next(4)==0)Box(a+span-14,j+depth-4,9,1,0x956d55);
                        }
                        else if(r.Next(3)==0)Line(a+7,j+depth-1,a+12,j+depth-6,0x84776b);
                    }
                    a+=span;
                }
            }
            for(int a=u+3;a<u+width;a+=width-12)Trim(a,v,8,height+2,variant==1?0x8f8474:Wood,hi,seam);
            Box(u+1,v+height,width-2,2,hi);
        }

        private void Ascent()
        {
            var r=new Random(9812);
            // The stone shoulders remain flush at the bend so crossing is possible.
            Box(294,216,206,71,0x928669);
            for(int k=0;k<9;k++)
            {
                int a=294, b=216+k*8;
                Box(a,b,206,8,0x756655);
                int first=14+(k*17)%42;
                for(int j=0;j<206;)
                {
                    int n=Math.Min(j==0?first:r.Next(31,72),206-j);
                    Box(a+j,b,n-1,5,0xdbc5a0);
                    Box(a+j,b,n-2,2,0xf5dfb8);
                    Box(a+j,b+5,n-1,2,0xa99177);
                    if(n>21&&r.Next(2)==0)Box(a+j+6,b+3,8,1,0xccb18a);
                    j+=n;
                }
            }
            // The actual walking surface stays flat w.r.t. the original camera.
            for(int k=0;k<7;k++)
            {
                int a=294,b=214+11*k;
                Trim(a,b,14,11,0xa19580,0xe3d7ad,0x665749);
                Trim(486,b,14,11,0xa19580,0xe3d7ad,0x665749);
            }
            Channel(311,289,39);Channel(435,289,46);
        }

        private void ParkSill()
        {
            // A jamb has a foot on each side, but in the middle the paving
            // continues without a line across it. A short pale bevel marks wear.
            foreach(int a in new[]{405,512})
            {
                Trim(a,161,21,14,0xae9073,0xeacb9c,0x76634e);
                Box(a+2,164,17,8,0xd4b789);
                Box(a+4,172,10,1,0xb5936e);
                int toe=a<500?a+21:a-12;
                for(int j=0;j<9;j++)Box(toe+(a<500?0:j/2),163+j,12-j/2,1,j<2?0xf5dcad:0xdabe8d);
            }
        }


        private void HillRain(Surface[] plan)
        {
            var r=new Random(7661);
            void Wash(int u,int v,int rx,int ry)
            {
                // Follow each material boundary. A board darkens where a drip lands;
                // a slab reflects sky. The roof itself is never washed blue.
                var type=plan[u+768*v];
                for(int j=-ry;j<=ry;j++)
                {
                    int span=rx-Math.Abs(j)*rx/ry/2-r.Next(1,6);
                    for(int i=-span;i<=span;i++)
                    {
                        int k=u+i+(v+j)*768;
                        if(plan[k]!=type)continue;
                        int rim=type==Surface.Dust?0xaf885f:0x8b8c85;
                        int c=i<=2-span||i>=span-2||j==-ry?rim:
                            j==ry?0xe2d9b6:j<0?0x89a2a0:0xb3cbbe;
                        Box(u+i,v+j,1,1,c);
                    }
                }
                Box(u-rx/2,v,rx-5,1,0xfff0d1);
                Box(u+rx/4,v-2,rx/3,1,0xe0e9cf);
            }
            Wash(161,395,24,5); Wash(461,395,23,5); Wash(346,333,18,4);
            Wash(633,387,32,6); Wash(384,453,20,4); Wash(447,201,28,4);
            Wash(287,172,19,4); Wash(585,134,18,5); Wash(543,414,18,4);
            for(int i=0;i<310;i++)
            {
                int u=r.Next(40,710),v=r.Next(99,494);
                var type=plan[u+768*v];
                if(type!=Surface.Lane&&type!=Surface.Road&&type!=Surface.Stairs)continue;
                Box(u,v,r.Next(5,12),1,0xb8c4ad);Box(u+3,v-1,4,1,0xf7ecd1);
            }
            for(int i=0;i<6;i++)
            {
                Box(527+11*i,365+(i%2)*3,7,1,0xc0beaa);
                Box(96+12*i,371+(i%2)*4,11,1,0xe9dfbc);
            }
        }

        private void RoofWater()
        {
            foreach(int u in new[]{52,79,264,509,677,701})
            {
                int top=(u<300?277:267)+u%11;
                Box(u,top,1,4,0xdfecdb);Box(u-1,top+7,2,3,0x9fc0c3);
                Box(u,top+27+u%5,2,5,0xa2c3c1);
                Box(u,top+29+u%5,1,3,0xeef0d3);
                int foot=375+(u%3)*7;
                Box(u-7,foot,13,2,0x849693);Box(u-5,foot-1,9,1,0xd6e6ce);
                Box(u-2,foot-3,4,1,0xfcecd3);
            }
        }

        private void HillShade(bool contact)
        {
            var r=new Random(438);
            foreach(var b in SummerOutdoorLayout.Solids)
            {
                int a=b.x,bottom=b.y+b.h;
                if(b.name.StartsWith("Tree",StringComparison.Ordinal))
                {
                    int spread=contact?27:52;
                    for(int i=0;i<(contact?22:53);i++)
                    {
                        int dx=r.Next(-spread,spread);
                        Oval(a+spread+1+dx,bottom+spread/2+dx/4+r.Next(-10,11),
                            r.Next(5,12),r.Next(3,8),i%2==0?0x394554:0x39334b);
                    }
                    if(contact)Oval(a+9,bottom,14,3,0x25263e);
                    continue;
                }
                if(!contact||b.x<=0||b.x>=744||b.y==0||b.name=="ParkFence"||b.name=="Arcade")continue;
                for(int i=0;i<(b.w<30?6:9);i++)Box(a+i,bottom+i,b.w,1,0x424051);
                Box(a+2,bottom,b.w,3,0x292637);
            }
            if(contact)
            {
                for(int i=0;i<20;i++)
                {
                    Box(664+i,95+i,18,2,0x3f3a4c);
                    Box(385+i,169+i,18,2,0x483d45);
                    Box(542+i,171+i,16,2,0x413d4b);
                }
                Box(140,348,89,4,0x2d2839);
                Box(522,290,179,8,0x38354b);
                for(int i=0;i<12;i++)
                {
                    Box(53+i,289+i,207,58,0x3b4152);
                    Box(514+i,290+i,199,55,0x39424e);
                }
                return;
            }
            Box(53,285,224,94,0x434359);
            Box(515,277,202,99,0x3f3c5a);
            for(int i=0;i<110;i++)
            {
                int a=r.Next(719);Oval(a,68+r.Next(-9,10),r.Next(12,25),r.Next(5,13),0x485364);
            }
        }

        private void HillVerge(Surface[] plan)
        {
            var r=new Random(329);
            for(int i=0;i<3300;i++)
            {
                int a=r.Next(24,743),b=r.Next(72,495),k=a+b*768;
                if(plan[k]!=Surface.Bank)continue;
                bool seam=plan[k-11]!=Surface.Bank||plan[k+11]!=Surface.Bank||
                    plan[k-7*768]!=Surface.Bank||plan[k+7*768]!=Surface.Bank;
                if((seam&&i%2==0)||i%7==0)Tuft(a,b,2,r);
                else Box(a,b,r.Next(3,8),2,i%3==1?0xb7c76a:0x839746);
            }
            for(int i=0;i<27;i++)
            {
                int v=68+17*i;
                Shrub(i%2==0?5:13,v,r.Next(18,25),r);
                Shrub(i%3==0?752:763,v,r.Next(17,26),r);
            }
            for(int u=57;u<278;u+=20)Shrub(u,205+r.Next(6),r.Next(12,20),r);
            foreach(int u in new[]{263,292,334,448,478,719})
            {
                int y0=u==719?456:u>427?414:458;
                for(int j=0;j<6;j++)
                {
                    int a=u+r.Next(-8,9),v=y0+r.Next(-6,7);
                    if(plan[a+768*v]!=Surface.Bank)continue;
                    Line(a,v,a+2,v+5,0x66834a,2);
                    Box(a-2,v-1,5,3,j%2==0?0xffe3a2:0xffca67);
                    Box(a,v-2,2,3,0xde813d);
                }
            }
        }

        private void HillFooter()
        {
            var r=new Random(322);
            for(int u=0;u<768;u+=17)
            {
                if(u>=330&&u<444)continue;
                Shrub(u,494+r.Next(-7,8),r.Next(16,33),r);
                if(u%3!=1)Shrub(u,518,28,r);
            }
            // Existing arrow language: a single downward chevron at the only exit.
            for(int i=0;i<=12;i++)
            {
                int dy=(12-Math.Abs(i-6))*2/3;
                Box(372+i*2,482+dy,2,5,0x926544);Box(372+i*2,481+dy,2,3,0xfff2bf);
            }
        }

        private void HillVista()
        {
            // A notch in the near ridge, repeated in the outline of a tiled roof,
            // lets the girl actually line up the old photograph on the west deck.
            var r=new Random(8832);
            Box(0,0,768,61,0x9cccc7);
            Box(0,16,768,44,0xb7d6c5);
            for(int i=0;i<17;i++)
            {
                int a=r.Next(450),v=r.Next(2,28);
                Box(a,v,r.Next(14,39),2,0xffecbd);Box(a+11,v-3,r.Next(5,18),3,0xe3dfb8);
            }
            for(int row=0;row<2;row++)
            {
                int height=23+row*13;
                for(int u=0;u<768;)
                {
                    int len=r.Next(17,51),v=(row==0?8:23)+r.Next(0,22);
                    for(int j=0;j<len;j++)
                    {
                        int b=(height+(v-height)*j/len)/2*2;
                        Box(u+j,b,1,69-b,row==0?0x82aba1:0x648d83);
                    }
                    u+=len;height=v;
                }
            }
            for(int row=0;row<2;row++)
            {
                for(int u=0;u<372;)
                {
                    int width=r.Next(24,45),v=r.Next(33,51)+row*17;
                    int roof=r.Next(2)==0?0x677981:0xad6e52;
                    Box(u+1,v,width,28,0x796557);
                    Box(u+3,v+5,width-6,21,row==0?0xe2c096:0xd3a979);
                    for(int j=0;j<7;j++)Box(u+3-j/2,v+j,width-4+j,1,j==0?0xffda98:roof);
                    for(int j=5;j<width-6;j+=10)
                    {
                        Box(u+j,v+11,5,7,0x64565a);Box(u+j+1,v+12,3,4,0x87a0a0);
                    }
                    u+=width-1;
                }
            }
            for(int u=382;u<772;u+=23)
            {
                Shrub(u,43+r.Next(-8,10),r.Next(24,39),r);
                Shrub(u+5,69+r.Next(-3,8),r.Next(20,32),r);
            }
            for(int u=251;u<386;u+=21)Shrub(u,66+r.Next(-9,10),r.Next(23,31),r);
            // Far cousin of the same blue tank from the street, not a new landmark.
            int q=230;
            for(int i=0;i<2;i++)Trim(q-12+21*i,27,4,38,0x66585a,0xb5a184,0x4d4c50);
            Line(q-10,38,q+10,55,0x5f5955,2);Line(q+10,38,q-10,55,0x655653,2);
            Oval(q,33,19,6,0x3c505b);Box(q-19,17,39,16,0x3e5769);
            Box(q-17,17,34,14,0x6d9dac);Box(q-16,23,31,3,0xe68a54);
            Box(q-16,20,31,3,0xffd7a1);Box(q-12,17,4,13,0xb9d4c8);
            Oval(q,16,19,5,0x455b65);Oval(q,15,17,4,0xbdd6c3);Oval(q+2,16,14,3,0x8eb8b5);
            Trim(q-4,9,9,6,0x525965,0xffebc5,0x494754);
        }

        private void LookoutRail()
        {
            for(int a=45;a<273;a+=8)
            {
                Trim(a,60,5,26,0x8f6340,0xdfab6c,0x5c4338);
            }
            Trim(39,55,230,9,Wood,Sun,0x493b3c);Trim(39,76,230,6,Wood,0xda985a,Ink);
            for(int a=39;a<270;a+=43)
            {
                Trim(a,52,10,36,0x8f5d40,0xffcb86,0x59403a);
                Trim(a-2,50,14,8,0x9b6a47,0xf8dc9b,0x604438);
                Box(a,85,10,2,0x5c4340);
            }
            // Only the two weathered screws remain where the old brass plate was.
            Trim(136,62,32,11,0xb58853,0xffcf7b,0x513e37);
            Box(139,65,2,2,0x795948);Box(163,65,2,2,0x795948);
            for(int i=0;i<3;i++)Box(145+i*6,66,4,2,0xe9bc72);
        }

        private void ParkSpur()
        {
            var r=new Random(196);
            for(int j=49;j<156;j+=13)
            {
                Trim(371,j,28,14,0x9d886e,0xe9ce97,0x6c564d);
                Box(376,j+3,18,4,0xc5ae8b);
                Shrub(382,j,18,r);
            }
        }

        private void ParkHedge()
        {
            var r=new Random(411);
            for(int a=550;a<763;a+=24)
            {
                Trim(a,153,26,64,0xa1815a,0xedc19a,0x624f47);
                for(int k=0;k<3;k++)Shrub(a+r.Next(-6,8),160+k*22,r.Next(18,28),r);
            }
        }

        private void ParkPiers(bool upper)
        {
            foreach(int a in new[]{376,535})
            {
                if(!upper)
                {
                    Trim(a-3,153,32,18,0x978269,0xf8d6a4,0x55493e);
                    Trim(a,151,26,13,0xbda783,0xffdeb0,0x685047);
                    Box(a+2,156,18,4,0xdbbd8d);
                    continue;
                }
                // Slow green verdigris in two small bands, clay below. The open
                // top leaves the road visible and a player unobstructed at the sill.
                Trim(a,97,26,61,0xb97c58,0xf4c48a,0x5d443b);
                for(int j=0;j<8;j++)
                {
                    int v=103+j*6;
                    Box(a+1,v,23,1,0x90563f);Box(a+1,v+1,18,1,0xe5a076);
                    Box(a+(j%2==0?6:17),v+1,1,5,0x92583f);
                }
                Box(a+2,102,3,49,0xeaac73);Box(a+20,102,4,49,0x936047);
                Trim(a-1,104,28,6,0x769894,0xebce91,0x514541);
                Trim(a-2,147,30,9,0x987559,0xf5ce9c,0x5c4539);
                Trim(a-3,94,32,9,0x9c8669,0xffe1ac,0x53453d);
                Trim(a-6,90,38,7,0x978970,0xf9dda4,0x61483a);
                Trim(a+7,82,12,9,0x7a6959,0xe9c891,0x56413d);
                Oval(a+13,83,8,7,0x574540);Oval(a+12,82,6,6,0xb99d77);Oval(a+10,80,3,3,0xffdfaa);
                if(a>500)
                {
                    // A relief on the park-side jamb instead of a floating map label.
                    Trim(a+5,112,16,27,0x51716e,0xe1bf7f,0x4b433e);
                    for(int i=0;i<4;i++)Box(a+12-i,116+i*2,2+i*2,2,0xf4d99c);
                    Box(a+12,124,2,6,0xf4d99c);Box(a+8,131,10,1,0xf4d99c);
                }
            }
        }

        private void HillStone()
        {
            // Three unequal, unlit cuts; no open box or shimmering treasure effect.
            Oval(676,101,15,4,0x776448);
            Trim(664,75,26,27,0x8c8170,0xecdbb0,0x64574a);
            Box(668,71,17,24,0xa99e80);
            Box(665,75,21,20,0xc2b79c);
            Box(665,73,21,4,0xdccda7);Box(668,71,14,2,0xede4c4);
            Box(686,76,3,22,0x918171);Box(668,76,2,19,0xe6c6a1);
            for(int i=0;i<3;i++)
            {
                Box(670,81+i*5,14-i*3,2,0x695749);
                Box(670,83+i*5,14-i*3,1,0xe6d2ab);
            }
            var r=new Random(113);
            Tuft(666,100,4,r);Tuft(688,99,5,r);
        }

        private void HillMound()
        {
            Oval(661,119,20,8,0xb38256);
            Oval(659,117,18,7,0xca925b);
            Oval(655,115,10,3,0xe2b375);
            Box(658,120,7,2,0xae754c);
            Box(669,116,3,2,0xae754c);
            var r=new Random(51);Tuft(675,125,2,r);
        }

        private void HillRetaining(int a,int top,int length)
        {
            var r=new Random(a+191);
            int[] mid={0xa78867,0xb89a70,0x9a836c,0xb39070,0xb8a27e};
            Box(a,top,length,273-top,0x6c5b50);
            for(int j=0;j<5;j++)
            {
                for(int k=0;k<length;)
                {
                    int span=Math.Min(r.Next(22,41),length-k);
                    int v=top+6+j*12;
                    Box(a+k+1,v,span-2,11,mid[r.Next(mid.Length)]);
                    Box(a+k+2,v,span-4,2,0xdbc79b);
                    Box(a+k+1,v+2,2,5,0xcab084);
                    if(r.Next(3)==0)Box(a+k+6,v+8,9,1,0x92765d);
                    k+=span;
                }
            }
            for(int k=0;k<length;k+=28)
                Trim(a+k,top-5,Math.Min(length-k,28),12,0xb8aa8b,0xffe1ab,0x624e43);
            int post=a==0?277:500;
            Trim(post,top-5,17,273-top+5,0x9d7961,0xd9b38c,0x624e42);
            for(int i=0;i<4;i++)Trim(post-1,top+i*16,19,16,0xc29e76,0xf0d6a1,0x6b5045);
            for(int i=0;i<length/30;i++)
            {
                int u=a+r.Next(length-19);
                if(Math.Abs(u-post)<21)continue;
                for(int j=0;j<r.Next(4,9);j++)
                {
                    u+=r.Next(-3,4);
                    Box(u,top-7+j*4,5,4,0x46643d);
                    Box(u-2,top-7+j*4,5,3,0x738943);
                    Box(u-1,top-8+j*4,3,2,0xa9ba55);
                }
            }
        }

        private void HillPosts(int left,int right,int foot)
        {
            Post(left,264,foot-265);Post(right,264,foot-265);
            Line(left+6,294,left+29,266,0x533936,5);
            Line(left+6,293,left+29,265,0xb8764a,3);
            Line(right+2,294,right-20,266,0x533936,5);
            Line(right+2,293,right-20,265,0xb47c50,3);
            foreach(int a in new[]{left,right})
            {
                Trim(a-2,315,13,6,0x6d7375,0xd5c39e,0x433b38);
                Box(a+3,318,2,2,0xd5c8a4);
            }
        }

        private void RepairWall()
        {
            var r=new Random(2801);
            Trim(61,246,202,64,0xa57955,0xffd490,Ink);
            for(int i=0;i<11;i++)
            {
                int a=65+18*i;
                Trim(a,253,18,55,0x987456,0xc49867,0x68473b);
                Box(a+6,267,2,r.Next(6,21),0x805746);
            }
            Box(64,257,189,12,0x694639);
            Trim(69,298,183,9,0x854b38,0xd39e66,0x463b39);
            // A peg strip keeps the spanner and pump beside the chain, not scattered on the road.
            Trim(78,272,56,8,0xb07949,0xf0b776,0x5a4339);
            foreach(int a in new[]{83,96,108})
            {
                int offset=5+(a%13);
                Trim(a+1,276,5,offset+8,0x899490,0xd6cbd0,0x433e44);
                Oval(a+3,279,4,4,0x464751);Oval(a+3,278,3,3,0xbec9bb);Oval(a+3,278,2,2,0x4d4543);
                Box(a,281+offset,7,4,a==83?Red:0x969d96);
            }
            Trim(118,279,8,31,0x835045,0xeeb776,0x4a3a39);
            Trim(115,276,14,5,0x644235,0xf1ac6a,0x4e3e3b);
            Trim(115,307,14,4,0x624542,Oak,0x433a3c);
            Line(120,305,114,316,Ink,2);Box(114,315,12,2,Ink);
        }

        private void ToolStand()
        {
            Trim(80,323,18,26,0x8b594a,0xe6ac6d,0x463a38);
            Trim(77,319,25,9,0xb57a51,0xf3c17c,0x463432);
            Box(84,333,12,3,0x63443d);
            Trim(83,309,9,13,0xb34c37,0xeb9e60,0x553c39);
            Box(85,306,4,4,0x565754);Box(85,314,5,4,0xefce94);
            // Water for tracing a puncture is tucked on the floor next to the bench.
            Oval(89,353,11,3,0x6a554a);
            Trim(81,340,17,14,0x577582,0x96a6a0,0x433d42);
            Oval(89,339,9,4,0x3b4547);Oval(89,339,8,3,0x99b7b2);
            Oval(89,340,6,2,0x5b8d9c);Box(87,340,5,1,0xd6e0bd);
        }

        private void HillStool()
        {
            Oval(245,375,12,3,0x806e55);
            foreach(int a in new[]{235,250})Trim(a,364,5,12,0xb77847,0xe9b86e,0x593f36);
            Trim(233,359,24,8,0xd7a15e,0xf8db90,0x6c4333);
            Box(235,362,19,1,0xb7814b);
        }

        private void WorkshopRoof()
        {
            // Sun on the ridges, rusty drip edge, supporting beam in one fading piece.
            var r=new Random(208);
            for(int i=0;i<61;i++)
            {
                int a=47+(60-i)/4,v=203+i,length=230-(60-i)/4*2;
                Box(a,v,length,1,0x344051);Box(a+3,v,length-6,1,0x657d86);
                for(int j=-10;j<=10;j++)
                {
                    int c=160+j*(90+i/4)/10;
                    Box(c,v,4,1,0x415461);Box(c+3,v,3,1,0x87a0a4);
                    Box(c+3,v,1,1,0xacb6ae);
                    if(i%19==4)Box(c,v,8,1,0x506570);
                    if(i%19==5)Box(c+2,v,5,1,0xb2c0b7);
                }
            }
            Trim(57,200,212,7,0x596f7b,0xb2b6a3,0x344052);
            Trim(47,263,230,9,0x71665c,0xb8b6a0,0x3d4148);
            for(int a=54;a<270;a+=16)
            {
                Box(a,266,2,2,0xc2c2a8);
                Box(a+4,271,6,3,0x684a39);
            }
            for(int i=0;i<27;i++)
            {
                int u=r.Next(61,247),v=r.Next(209,261);
                Box(u,v,r.Next(1,5),r.Next(1,3),i%5==0?0x8b6953:0xb58058);
            }
            for(int j=0;j<11;j++)
            {
                Box(55+j*4,261+r.Next(-3,2),5,2,0x4c6042);
                Box(55+j*4,258+r.Next(-3,2),3,2,0xb9ba63);
            }
        }


        private void Spokes(int a,int b,bool valve)
        {
            for(int i=0;i<12;i++)
            {
                double angle=Math.PI*(i+.5)/6;
                int dx=(int)Math.Round(20*Math.Cos(angle)),dy=(int)Math.Round(20*Math.Sin(angle));
                Line(a,b,a+dx,b+dy,i%3==0?0x85948f:0xffdbad);
            }
            Oval(a,b,4,4,0x393945);Oval(a,b,3,3,0x80999c);Oval(a-1,b-1,1,1,0xffedbf);
            if(!valve)return;
            Box(a-2,b-21,5,10,0x4b3738);Box(a-1,b-21,3,9,0xf7ae38);
            Box(a-1,b-19,1,6,0xfff1b4);
            Box(a-2,b-14,5,3,0xbd4c36);Box(a-1,b-14,2,1,Paper);
        }

        private void ValveWitness()
        {
            Box(209,285,13,2,0xf5d397);
            for(int i=0;i<5;i++)Box(211+i,287+i,9-2*i,1,0xffe3a3);
        }

        private void HillBike(bool inverted)
        {
            int b=inverted?315:326;
            // Ground feet and bearings line up in either orientation. Only the free
            // wheel is dynamic: fork terminates above its axle, never locks the valve.
            foreach(int a in new[]{151,215})
            {
                Oval(a,b,24,24,0x363844);Oval(a,b,22,22,0x837d73);
                Oval(a,b,21,21,0xf1d8ac);Oval(a,b,20,20,0);
                if(a==151||!inverted)Spokes(a,b,false);
            }
            void Tube(int x0,int y0,int x1,int y1,int color)
            {
                int v=inverted?1:-1;
                Line(x0-2,b+y0*v-2,x1-2,b+y1*v-2,0x433b40,4);
                Line(x0-1,b+y0*v-1,x1-1,b+y1*v-1,color,2);
            }
            int frame=0xce5842;
            Tube(151,0,167,21,frame);Tube(151,0,174,-4,frame);Tube(167,21,174,-4,frame);
            Tube(168,18,199,24,frame);Tube(174,-4,200,19,frame);
            Tube(200,19,215,0,0xc7bbb0);
            Tube(199,21,196,29,0xc0b9a8);
            Tube(196,29,204,33,0xc2c6b5);
            Tube(204,33,212,33,0x705344);
            Tube(166,22,164,30,0xa6b1a9);
            int sign=inverted?1:-1;
            Trim(153,b+31*sign-2,20,6,0x744134,0xeaaf6e,0x392d36);
            Oval(174,b-4*sign,7,7,0x48434a);Oval(174,b-4*sign,5,5,0xbebca7);
            Tube(174,-4,181,1,0x827c69);Trim(180,b+sign-2,8,4,0x896751,0xe7c085,0x504443);
            // The handlebar ends in a small round bell, with open air above the wheel.
            Oval(198,b+30*sign-1,3,3,0x58493f);
            Oval(197,b+30*sign-2,2,2,0xffcb68);
        }

        private void RainBack()
        {
            Trim(520,244,182,48,0x95785e,0xf0be86,Ink);
            for(int i=0;i<10;i++)
            {
                int a=521+18*i;
                Trim(a,248,18,45,0x956950,0xc49161,0x634139);
                Box(a+5,253,6,32,0x6b674a);
                Box(a+5,270,3,14,0x90a858);
            }
            Trim(520,274,182,8,0x8d553b,0xe7a068,Ink);
            Trim(520,286,182,10,0x8b5d42,0xcf9359,Ink);
        }

        private void RainRoof()
        {
            var r=new Random(752);
            // A short hipped roof, longer eave than the street's covered walk.
            for(int j=0;j<74;j++)
            {
                int left=502+(73-j)/2,v=187+j;
                int width=220-2*((73-j)/2);
                Box(left,v,width,1,0x364554);Box(left+2,v,width-4,1,0x536877);
                for(int i=-8;i<=8;i++)
                {
                    int a=608+i*(83+j/2)/10;
                    if(a<left+1||a>left+width-8)continue;
                    Box(a,v,7,1,0x314656);Box(a+2,v,4,1,0x728e93);Box(a+3,v,1,1,0x9eb3b0);
                }
                if(j%10==1)Box(left,v,width,1,0x324959);
                if(j%10==2)Box(left+1,v,width-2,1,0x889d9d);
            }
            Trim(502,259,218,10,0x754530,0xe0a569,0x56382d);
            for(int a=503;a<716;a+=12)
            {
                Trim(a,255,11,9,0x647d84,0xa8b9ad,0x303e4c);
                Box(a+4,265,5,6,0xbd7950);
                if(r.Next(5)==1)Box(a+4,250,5,1,0xa7af76);
            }
            Trim(524,183,178,10,0x667e83,0xbdc9b0,0x344655);
            for(int i=0;i<2;i++)
            {
                int x0=i==0?501:714, x1=i==0?534:680;
                Line(x0,255,x1,187,0x293a4e,8);Line(x0,254,x1,186,0x98b4b1,4);
                Trim(x1-5,178,19,11,0x526e79,0xc2c9ae,0x314253);
                Trim(x0-4,252,14,10,0x687d84,0xb1c2ad,0x34485c);
            }
            // A weighted bell marks the dry corner where the child can wait.
            Box(676,267,1,6,0x674334);
            Oval(676,275,6,4,0x38566c);Oval(675,274,4,3,0xa2c3bf);
            Box(676,278,1,5,Ink);Box(675,281,4,8,Red);Box(675,281,1,5,Sun);
        }

        private void HillCloth()
        {
            // Basket, mat and corner close enough to be picked up with one hand.
            // Leave the aisle below the bench open for approach from the stair.
            Trim(626,382,77,37,0xf8ddb1,0xffefc6,0x9e553d);
            for(int j=0;j<4;j++)for(int i=0;i<9;i++)
                if((i+j)%2==0)Box(628+i*8,384+j*8,8,8,0xd87655);
            for(int i=630;i<697;i+=8)Box(i,417,4,3,0xf8d8a0);
            Oval(683,389,16,4,0x9d6243);
            Trim(670,374,25,15,0xbf7e41,0xffc76e,0x5a453a);
            for(int a=673;a<693;a+=4)Box(a,378,2,8,0xe4aa60);
            Box(672,380,19,2,0x946038);
            Line(673,375,678,368,0x794a30,3);Line(678,368,685,368,0x794a30,3);
            Line(685,368,691,375,0x794a30,3);
            Box(673,375,17,3,0xf2d7b0);Box(680,375,6,5,0xc44836);
        }

        private void HillRoll()
        {
            // The same picnic blanket, rolled under the eave when it rains.
            Oval(669,323,17,4,0x694837);
            Trim(655,307,27,15,0xbb7c47,0xfbc778,0x5e4336);
            for(int a=657;a<680;a+=4)Box(a,310,2,9,0xe1a162);
            Box(657,314,23,2,0x926036);
            Line(659,308,664,300,0x62483a,3);
            Line(664,300,673,300,0x62483a,3);
            Line(673,300,677,308,0x62483a,3);
            Trim(653,305,31,8,0xe4a17d,0xffe3b6,0x714235);
            for(int a=655;a<681;a+=6)Box(a,307,3,5,0xffd9ac);
            Box(665,306,4,8,0x8a4237);
        }

        private void LunchTin()
        {
            Oval(631,311,14,4,0x614139);
            Trim(619,298,24,14,0xb44738,0xffc285,0x653939);
            Trim(618,295,26,10,0xf5deb4,0xfff3cb,0x754333);
            Box(629,304,5,5,0xf1c884);
            Box(622,298,7,3,0xf1895c);Box(632,298,7,3,0xf1895c);
        }

        private void LoanComic()
        {
            Oval(595,311,12,3,0x593e36);
            Trim(586,297,19,15,0xe4c69b,0xffdb96,0x573c36);
            Trim(585,295,20,14,0x628eb4,0x92c4ce,0x324456);
            Box(589,298,11,3,0xffdb8b);Box(591,303,5,3,0xf9f2cc);
        }
    }
}
