using System;

namespace StudentGrowth
{
    // Two continuations of the old street, not a rescale of the park art.
    // Ground is continuous at x=0/768; the same grid is shared by shoulders,
    // street props and actors. Units are native two-texel clusters (64 PPU).
    internal sealed partial class SummerWorldInk
    {
        private static bool Ribbon(int x, int y, int x1, int y1, int x2, int y2, int radius)
        {
            int ax=x-x1, ay=y-y1, dx=x2-x1, dy=y2-y1;
            float t=(ax*dx+ay*dy)/(float)(dx*dx+dy*dy);
            if (t<0) t=0; else if (t>1) t=1;
            float u=ax-t*dx, v=ay-t*dy;
            return u*u+v*v <= radius*radius;
        }

        // The former through-court shortcut is NOT a route: the east lane goes
        // around the END of the tall wall. It still works after the court shuts.
        private static bool WingLane(int x, int y)
        {
            if (x < 252)
                return Ribbon(x,y,-77,259,115,239,28) || Ribbon(x,y,-77,256,-79,364,26)
                    || Ribbon(x,y,-79,364,-39,391,28) || Ribbon(x,y,-39,391,87,427,28)
                    || Ribbon(x,y,87,427,219,452,25) || Ribbon(x,y,219,452,250,447,23);
            return Ribbon(x,y,626,293,826,289,28) || Ribbon(x,y,826,289,823,196,30)
                || Ribbon(x,y,823,196,618,202,24) || Ribbon(x,y,826,286,817,407,23)
                || Ribbon(x,y,817,407,801,444,21);
        }

        internal static void PaintStreetWings(Action<SummerWorldInk> submit)
        {
            void Layer(string label, int x, int y, int width, int height, int foot, Action<SummerWorldInk> draw)
            {
                var ink=new SummerWorldInk(label,x,y,width,height,foot);
                draw(ink);
                submit(ink);
            }
            Layer("L2 West grass and cart lane",-160,0,160,512,-699,p=>p.WingFloor(true));
            Layer("L2 East grass and back lane",768,0,160,512,-699,p=>p.WingFloor(false));
            Layer("L2 Empty eaves catchment",-158,116,204,111,-683,p=>p.LoadingFloor());
            Layer("L2 East gutter and crossing",749,164,161,298,-682,p=>p.RainDrain());
            Layer("L2 Brick apron under the arrow",181,422,74,49,-682,p=>p.ShedApron());
            Layer("L4 East verge",728,169,144,323,-638,p=>p.WingDetails());
            Layer("L4 West verge",-155,451,62,20,-638,p=>p.WingDetails());
            Layer("L2 Arcade side floor",730,74,145,117,-686,p=>p.ArcadeBoards());
            Layer("L5 Loading wall",-160,0,188,124,117,p=>p.LoadingFrontage());
            Layer("L5 Orchard boundary",766,0,162,112,75,p=>p.BackBoundary());
            Layer("L5 Arcade extension posts",730,81,146,94,167,p=>p.ArcadePosts());
            Layer("L5 Arcade extension eave",735,47,143,80,168,p=>p.ArcadeEave());
            Layer("L5 East wire",741,289,20,207,360,p=>p.WireFence());
            Layer("L5 West outer kerb",-160,116,20,396,-627,p=>p.EdgeWall(true));
            Layer("L5 East outer kerb",907,77,21,435,-627,p=>p.EdgeWall(false));
            Layer("L5 West planting strip",-160,484,162,28,-625,p=>p.BoundaryPlanting(true));
            Layer("L5 East planting strip",765,484,163,28,-625,p=>p.BoundaryPlanting(false));
            Layer("Direction to bicycle lane",192,398,40,43,439,p=>p.ShedArrow());
        }

        private void WingFloor(bool west)
        {
            int left=west?-160:768, right=left+160;
            Box(left,0,160,512,0x9cae58);
            var r=new Random(west?7301:7302);
            for(int n=0;n<80;n++)
            {
                int u=r.Next(left-3,right+4),v=r.Next(79,518);
                int tone=n%6==0?0x79984d:n%5==0?0xacc261:n%3==0?0xb2b45c:0x8fa750;
                for(int k=0;k<5;k++) Oval(u+r.Next(-14,15),v+r.Next(-7,8),r.Next(7,18),r.Next(3,8),tone);
            }
            // The road shoulders scallop around a whole stone instead of appearing as an extruded strip.
            for(int v=138;v<482;v++) for(int u=left;u<right;u++)
                if(WingLane(u,v)) Box(u,v,1,1,0xb39b73);
            int[] slabs={0xc5b493,0xc1b699,0xcdbb9a,0xc6b79b,0xcbb99a,0xc4b18e};
            for(int v=139;v<475;)
            {
                int height=r.Next(10,15);
                for(int u=left-24+r.Next(15);u<right;)
                {
                    int width=r.Next(15,29), a=u+width/2, b=v+height/2;
                    if(WingLane(a,b))
                    {
                        int shade=slabs[r.Next(slabs.Length)];
                        int d=r.Next(2,6),e=r.Next(2,6),g=r.Next(1,4);
                        for(int k=0;k<height;k++)
                        {
                            int l=Math.Max(d-k, Math.Max(0,k-height+g)), rr=Math.Max(0,e-2*k);
                            Box(u+l,v+k,width-l-rr,1,0xa59176);
                            if(k<height-1) Box(u+l,v+k,width-l-rr-1,1,shade);
                            if(k==0&&d!=4)Box(u+l+1,v,width-l-rr-4,1,0xe0ccaa);
                        }
                        if(d==3) Box(u+4,v+4,5,1,0xd7c7a8);
                    }
                    u+=width;
                }
                v+=height;
            }
            for(int n=0;n<290;n++)
            {
                int a=r.Next(left,right),b=r.Next(96,487);
                if(!WingLane(a,b)&& n%3==0) Tuft(a,b,2,r);
            }
        }

        private void LoadingFloor()
        {
            // Dry, compact wheel bay under the tin roof. Keeping the street-facing apron clear tells
            // where bikes are actually wheeled out; there is no counter or imitation door at this end.
            for (int j=0;j<108;j++)
            {
                int indent=Math.Min(8,j/20);
                Box(-143+indent,116+j,157-indent,1,j%23==1?0xad9580:0xc2ad90);
            }
            for (int u=-132;u<15;u+=30)
                for (int v=137;v<221;v+=22)
                {Box(u+(v%3)*2,v,23,1,0xb5a188);Box(u+20+(v%3)*2,v+1,1,7,0xb6a38b);}
        }

        private void RainDrain()
        {
            // Rain from the public arcade runs into a shallow, grated channel outside the walking line.
            // Two stone covers are flush where the sightline turns: none are invisible blockers.
            for(int i=0;i<228;i++)
            {
                int y=211+i, u=876-(i<100?i/18:6+(i-100)/6);
                Box(u,y,8,1,0x92836d);Box(u+1,y,5,1,0x737975);Box(u+3,y,2,1,0x8c9990);
                if(i%23<17)Box(u+7,y,2,1,0xd5c3a0);
                if(i%42<8){Box(u-2,y,14,1,0xc4b79c); if(i%42==0)Box(u-2,y,14,1,0xe6d5af);}
            }
            for(int i=0;i<29;i++)
            {
                int u=748+4*i,v=205-i/7;
                Box(u,v,4,4,0x8e8774);Box(u,v+3,4,2,0xc9b799);
                if(i%5!=0)Box(u,v,4,1,0xb9ae98);
            }
        }

        private void ShedApron()
        {
            var r=new Random(5127);
            for(int i=0;i<22;i++)
            {
                int u=193+r.Next(45),v=434+r.Next(19);
                Box(u,v,r.Next(3,8),1,i%2==0?0xad997b:0xd8c6a5);
            }
        }

        private void WingDetails()
        {
            // Outside the clay court, dew gathers at the fence footing, never on a new doorway.
            var r=new Random(9325);
            for(int n=0;n<20;n++)
            {
                int y=346+7*n;
                Box(757+r.Next(3),y,r.Next(2,5),1,0xb1a47b);
                if(n%3==0)Tuft(764,y,2,r);
            }
            for(int i=0;i<7;i++)
            {
                int u=-149+i*8, y=458+i%2*4;
                if(i%3!=1) Tuft(u,y,3,r);
            }
            // A short, dry masonry threshold beyond the gallery is continuous at the old drawing edge.
            for(int n=0;n<14;n++)
            {int x=738+9*n;Box(x,174+n%2,10,2,0x958d75);Box(x,174+n%2,9,1,0xd1bf98);}
        }

        private void LoadingFrontage()
        {
            // Continuous shallow eave and high, closed windows. Unlike the shop to the right,
            // neither a doorstep nor a dark door-sized rectangle suggests entering this block.
            Box(-160,0,186,119,0xc4ad89);
            Box(-160,3,186,26,0x637380);
            for(int u=-163;u<27;u+=10)
            {Box(u,2,4,24,0x4e626e);Box(u+3,2,2,24,0x829399);}
            Box(-160,26,186,8,0x48505a);Box(-160,26,186,2,0xaab1a0);
            Box(-160,34,186,8,0xa89982);
            for(int n=0;n<3;n++)
            {
                int u=-142+n*48;
                Trim(u,53,31,21,0x778482,0xdad4b5,0x6a6059);
                Box(u+3,56,24,13,0x71878d);Box(u+5,57,12,4,0x93a2a0);
                Box(u+14,55,3,15,0x746b61);Box(u+2,64,27,2,0x8b8777);
                Trim(u-2,72,35,5,0xad9c84,0xe0c8a3,0x776c63);
            }
            // Subtle cream repairs and a tied downpipe distinguish the service frontage from a shop door.
            for(int k=0;k<13;k++)
            {
                int u=-155+(k*47)%168,v=81+(k*17)%8;
                Box(u,v,8+k%8,2,k%3==0?0xd1bc9a:0xbda688);
                Box(u+3,v-1,5,1,0xcbb594);
            }
            Box(-10,34,6,62,0x948a78);Box(-9,34,3,62,0xadb09f);
            Box(-12,54,9,2,0x8a8374);Box(-12,81,9,2,0x8a8374);
            Box(-160,92,186,25,0xa39283);
            for(int j=0;j<3;j++) for(int u=-175+(j%2)*10;u<27;u+=22)
            {Box(u,94+j*7,21,6,0xac9e8b);Box(u+1,94+j*7,18,1,0xbfaf99);}
            Box(-160,116,186,5,0x837c6c);
            Box(-160,117,186,1,0xd3bc99);
        }

        private void BackBoundary()
        {
            Box(766,0,162,77,0x878a6d);
            var r=new Random(41);
            for(int u=764;u<940;u+=14)
            {
                int v=24+r.Next(-7,8);
                Shrub(u,v,r.Next(14,22),r);
                Shrub(u-6,62+r.Next(-7,8),r.Next(15,22),r);
            }
            Box(766,74,162,11,0x978a74);
            for(int u=765;u<930;u+=19)
            {Trim(u,71,20,10,0xb7a58b,0xdfc9a3,0x827768);}
        }

        private void ArcadeBoards()
        {
            Trim(732,75,139,110,0x998369,0xd5b792,0x726354);
            var r=new Random(411);
            for(int y=79;y<182;y+=9)
            {
                int joint=752+r.Next(76);
                Box(733,y,135,8,y%2==0?0xc49b75:0xcb9e74);
                Box(733,y,135,1,0xdec397);Box(joint,y+1,1,6,0x9d8068);
                for(int k=0;k<3;k++)
                {int u=r.Next(739,851);Box(u,y+r.Next(3,7),r.Next(4,14),1,0xb58e6d);}
            }
            Trim(731,182,142,7,0xb29b7b,0xe4c9a2,0x776c5b);
            for(int u=742;u<870;u+=22)Box(u,183,1,4,0x8e7f6b);
        }

        private void ArcadePosts()
        {
            // Slender final bay shares the original arcade's beam and functions as the
            // covered return from the east alley. No ornamental freestanding gazebo.
            Box(733,106,139,8,0x664a3c);Box(733,106,139,3,0xba855c);
            Post(861,96,68);
            Line(861,132,839,110,0x614b42,4);
            Line(860,129,840,109,0xaa7c54,2);
            for(int j=0;j<5;j++)
            {
                Box(738,91+j*8,120,7,j%2==0?0xc19870:0xc79c72);
                Box(738,91+j*8,120,1,0xd7b089);
                Box(753+18*j,92+j*8,2,5,0xa08162);
            }
            // Two long bench boards at the back, not a new interactive prop in the thoroughfare.
            Box(746,132,104,3,0x986c4e);Box(746,132,104,1,0xcda276);
        }

        private void ArcadeEave()
        {
            for(int j=0;j<57;j++)
            {
                int l=741-j/10,w=120+j/3;
                Box(l,49+j,w,1,0x576f7b);
                for(int u=740-j/10;u<l+w;u+=11)
                {
                    Box(u,49+j,3,1,0x465f6d);Box(u+2,49+j,2,1,0x7b9297);
                    if(j%10<2)Box(u+4,49+j,6,1,0x93a49f);
                }
            }
            Trim(740,47,124,6,0x607780,0xaebbb0,0x374b58);
            Trim(735,104,144,8,0x74604e,0xc29a71,0x423f40);
            Box(740,112,133,5,0x9a7256);Box(741,112,131,2,0xc89b71);
        }

        private void WireFence()
        {
            // End the playing surface with narrow wire and masonry, so the viewer
            // in the public side lane cannot accidentally enter through an open-looking edge.
            for(int j=0;j<168;j++)
            {
                int v=297+j, u=747;
                if (j%7<2) Box(u+2,v,4,1,0x87958e);
                if (j%12<2)Box(u+5,v+8,3,2,0x7d8a84);
            }
            for(int v=296;v<476;v+=36)
            {Trim(745,v,7,31,0x727e78,0xabb9aa,0x475955);Trim(743,v-2,11,5,0x91a096,0xc3cbaf,0x58665e);}
            Box(750,322,2,148,0x8e9990);
            Box(746,339,3,150,0x5b6b64);
            Box(745,489,10,4,0x7c7a67);
        }

        private void EdgeWall(bool west)
        {
            var r=new Random(west?690:696);
            int u=west?-161:910, from=west?118:83;
            for(int v=from;v<516;v+=14)
            {
                Trim(u,v,18,15,0x9e9580,0xcbbc95,0x726d62);
                if ((v/14)%3==0) Box(u+3,v+2,9,1,0xd6c8a4);
                if ((v/14)%5<2) Tuft(u+(west?4:13),v+9,2,r);
            }
        }

        private void BoundaryPlanting(bool west)
        {
            var r=new Random(west?311:319);
            int from=west?-160:768;
            Box(from,495,161,17,0x9d8469);
            for(int i=0;i<168;i+=23)
            {
                Trim(from+i,492,25,12,0xb29e80,0xe0c79d,0x736754);
                if(i%3!=1)Shrub(from+i+7,511+r.Next(-3,4),r.Next(10,17),r);
            }
        }

        private void ShedArrow()
        {
            // A low sign at the original lane mouth keeps the old E position physically intelligible.
            // Only the high-contrast, two-wheel icon and a left arrow are salient.
            Trim(206,419,5,19,0x96795b,0xcaa780,0x655b50);
            Trim(193,402,34,21,0x647d83,0xc4c4a6,0x525957);
            Box(196,405,28,15,0x637878);
            Oval(209,414,3,3,0xf0dfb6);Oval(218,414,3,3,0xf0dfb6);
            Oval(209,414,2,2,0x637878);Oval(218,414,2,2,0x637878);
            Line(209,414,212,409,0xf0dfb6);Line(212,409,215,414,0xf0dfb6);
            Line(215,414,209,414,0xf0dfb6);Line(215,414,218,410,0xf0dfb6);
            Box(216,408,4,2,0xf0dfb6);Box(198,411,6,2,0xf0dfb6);
            Box(199,410,2,4,0xf0dfb6);Box(197,411,3,2,0xf0dfb6);
        }
    }
}

