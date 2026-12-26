namespace StudentGrowth
{
    // The old shop: one fixed frontage, one overhanging roof, a sightline-controlled
    // enamel sign and a recessed comic rack. Coordinates share SummerWorldLayout's grid.
    internal sealed partial class SummerWorldInk
    {
        private const int ShopDark = 0x3e3236, ShopBeam = 0x794941, ShopWood = 0xbc794e,
            ShopRim = 0xe9af6a, ShopIvory = 0xffefca, ShopBlue = 0x3e6275, ShopRefl = 0x78aeb8;

        private void Store()
        {
            // Fixed masonry and skirting. The right cheek is in shade, not a second doorway.
            Box(22,55,256,125,Ink);
            Box(24,66,252,104,0xe3bd8f);
            Box(24,76,251,56,0xb88469);
            Box(24,79,250,46,0x855957);
            Box(24,126,8,30,0xf5d59c);
            Box(244,86,32,83,0xb58064);
            Box(244,86,32,42,ShopBeam);
            Box(244,129,30,16,0x966352);
            Box(24,155,253,21,0xb88268);
            Box(23,162,254,16,0x8e6855);
            for (int i=0; i<2; i++)
            for (int u=24+i*8; u<262; u+=17)
            {
                int v=163+i*7;
                Box(u,v,16,6,(u/17+i)%3==0?0xaa7359:0xb37f63);
                Box(u,v,13,1,0xca9371);
            }
            Box(23,158,253,2,0xdeb586);
            Box(23,177,254,2,0x644754);
            // A small exposed patch of brick and a shaded rainwater pipe.
            Box(25,146,11,6,0xcb8966);
            Box(26,147,9,1,0xe3aa7b);
            Box(25,152,6,1,Wood);
            Box(28,144,7,2,0xca9371);
            Box(265,80,10,91,ShopBeam);
            Box(264,81,7,90,Slate);
            Box(265,84,4,84,Steel);
            Box(265,105,1,48,0xb4bbb2);
            Trim(263,123,10,5,0x8f938c,0xcebd9c,Slate);
            // The awning's shadow is broken by the scallops, with no full-screen tint.
            for (int i=0; i<13; i++)
            {
                int u=23+i*18;
                Box(u,117,18,4,ShopBeam);
                Box(u+2,121,14,3,ShopBeam);
            }
            // A chalky sun patch, a repaired seam and tiny cracked plaster around the jamb.
            Box(24,126,3,20,0xf5d59c);
            Box(29,135,2,6,0xffe2a8);
            Box(29,141,3,2,0xe3bd8f);
            Box(246,138,11,2,0xab785e);
            Box(247,140,5,2,0xab785e);
            Box(260,145,3,7,0xc18864);
            Box(275,123,2,37,0x87564b);
            Box(273,130,2,27,0x98604b);
            WindowBay(35,false);
            WindowBay(179,true);
            // The recessed entry stays aligned to the original stop at x=140.
            Box(102,100,74,80,Ink);
            Box(104,102,69,75,ShopBeam);
            Box(105,121,5,55,ShopWood);
            Box(105,125,2,48,ShopRim);
            Box(168,123,4,53,Wood);
            Box(110,105,57,71,0x332b36);
            Box(125,120,38,35,0x534046);
            Box(130,125,30,8,0x7a5549);
            Box(132,126,4,6,0xbe7150);
            Box(137,128,8,4,0xd29a62);
            Box(147,126,5,6,0x968270);
            Box(153,126,6,6,0xae5d43);
            Box(131,133,29,2,ShopDark);
            Box(134,139,27,5,0x885f4c);
            Box(128,142,35,2,0xb57e50);
            Box(143,138,9,4,ShopWood);
            Box(144,138,8,1,ShopRim);
            Box(154,136,5,6,ShopBlue);
            Box(154,136,4,1,ShopRefl);
            Box(129,145,32,10,0x67433d);
            // Glimpses of sun across the wooden floor, clipped to the open half.
            for (int i=0; i<6; i++)
            {
                Box(128,158+3*i,34,2,i<3?0x533e42:0x6e4e43);
                Box(136,158+3*i,4+i*3,2,i<3?0x92614a:0xbf8151);
            }
            // Left wooden door, inset lower panel and brass latch.
            Box(110,110,26,65,ShopDark);
            Box(111,111,23,63,Wood);
            Box(112,120,2,50,ShopWood);
            Box(113,115,19,32,ShopBeam);
            Box(114,116,17,29,ShopBlue);
            Box(114,125,17,20,0x537d8a);
            Line(114,137,126,125,ShopRefl,2);
            Line(118,141,130,129,0x8abeca);
            Box(114,146,17,1,ShopRim);
            Box(115,152,15,17,ShopBeam);
            Box(116,154,13,15,0xaa6742);
            Box(115,169,15,1,ShopRim);
            Box(116,155,1,12,ShopWood);
            Box(118,166,5,1,Wood);
            Box(117,165,3,1,Wood);
            Box(125,158,4,1,ShopWood);
            Box(131,148,4,8,Ink);
            Box(131,148,2,6,Sun);
            Box(131,148,2,2,Paper);
            Box(104,172,6,5,0x82706a);
            Box(168,172,5,5,0x82706a);
            // Two dressed stone treads meet the wall; only the lower lip extends over paving.
            Box(102,176,74,9,Ink);
            Box(103,177,71,5,0xa58571);
            Box(106,175,67,3,0xd8b99a);
            Box(105,177,65,1,ShopIvory);
            Box(100,183,78,4,0x816552);
            Box(101,181,75,4,0xdaba96);
            Box(101,184,56,1,Paper);
            Box(121,181,2,3,0xb49883);
            Box(148,181,1,3,0xb49883);
            Box(157,182,8,1,0xcaaa8a);
            CoolerAndCrates();
        }

        private void WindowBay(int u,bool books)
        {
            // Sash, shaded glass and two shelves. Merchandise sits behind the reflections.
            Box(u-2,106,66,51,0x986548);
            Box(u-2,108,65,45,ShopDark);
            Box(u,110,61,42,ShopWood);
            Box(u+2,111,56,38,0x293947);
            Box(u+4,122,53,22,ShopBlue);
            Box(u+4,124,53,9,0x567e89);
            if (!books)
            {
                for (int i=0; i<7; i++)
                {
                    int x0=u+5+i*7+(i>=3?3:0), y0=129+(i*5)%4;
                    int bottle=i==0||i==4?Red:i==1||i==6?0x4f9995:0xd79540;
                    Box(x0+1,y0-3,3,5,bottle);
                    Box(x0,y0,5,144-y0,bottle);
                    Box(x0+1,y0-3,3,1,Paper);
                    Box(x0,y0+4,5,4,i==3?Red:Paper);
                    Box(x0+1,y0+1,1,4,Sun);
                    Box(x0,143,5,1,Ink);
                }
            }
            else
            {
                // Stationery and tied notebooks.
                for (int i=0; i<4; i++)
                {
                    Box(u+5,140-4*i,19-(i%2)*5,4,(i%2==0)?Red:Blue);
                    Box(u+8,141-4*i,16-(i%2)*5,2,Paper);
                }
                for (int i=0; i<4; i++)
                {
                    int a=u+34+i*5, b=127+(i%3)*2;
                    Box(a,b,4,144-b,i==0?Oak:i==1?Red:i==2?Leaf:Blue);
                    Box(a,b+3,4,2,Paper);
                }
                Box(u+41,128,3,16,Sun);
            }
            Box(u+3,144,54,2,0x987156);
            Line(u+6,132,u+16,122,ShopRefl,2);
            Line(u+14,131,u+22,123,Glass);
            Line(u+36,127,u+43,120,ShopRefl,2);
            Box(u+28,112,5,36,ShopDark);
            Box(u+29,122,3,24,Wood);
            Box(u+29,123,1,23,ShopRim);
            Box(u+1,124,1,24,ShopRim);
            Box(u-4,148,68,6,Ink);
            Box(u-4,148,66,4,ShopWood);
            Box(u-3,148,64,2,ShopRim);
            Box(u-2,148,27,1,Paper);
            Box(u+10,151,12,1,Wood);
        }

        private void CoolerAndCrates()
        {
            // Sliding-lid ice chest; no text texture, just a painted orange ice pop.
            Box(49,160,50,36,Slate);
            Box(51,165,45,28,0x72a4b2);
            Box(51,171,43,19,0x95c0c3);
            Box(51,172,2,18,ShopIvory);
            Box(95,164,3,26,ShopBlue);
            Box(57,175,31,13,0xffdfae);
            Box(58,175,29,11,ShopIvory);
            Box(49,193,6,3,ShopDark);
            Box(91,193,6,3,ShopDark);
            for (int i=0; i<3; i++) Box(89,179+3*i,4,1,ShopBlue);
            Box(47,154,54,16,Slate);
            Box(48,155,51,12,ShopIvory);
            for (int i=0; i<2; i++)
            {
                int x0=50+i*24;
                Box(x0,156,22,9,ShopBlue);
                Box(x0+1,158,20,7,Blue);
                Box(x0+2,158,19,2,ShopRefl);
                Line(x0+3,163,x0+8,158,Glass,2);
                Box(x0+7,164,8,1,Steel);
                Box(x0+8,163,6,1,Paper);
            }
            Box(48,167,51,2,0x689499);
            Line(72,182,81,178,Oak,2);
            Line(65,182,74,177,Clay,5);
            Line(64,181,73,176,0xe86e40,5);
            Line(65,181,71,178,0xffb549);
            // Dark glass soda bottles in two returnable wooden crates.
            for (int row=0; row<2; row++)
            {
                int v=167+17*row;
                Box(246,v-3,31,12,ShopDark);
                for (int i=0; i<4; i++)
                {
                    int u=248+i*7, neck=v-10+(i%2);
                    Box(u+1,neck,3,6,0x366467);
                    Box(u,neck+4,5,8,0x387879);
                    Box(u+1,neck,3,1,i%2==0?Sun:Paper);
                    Box(u+1,neck+2,1,5,Glass);
                    Box(u,v-3,5,3,i==0?Red:Paper);
                }
                Trim(246,v-1,32,11,ShopWood,ShopRim,ShopDark);
                Box(251,v+3,21,2,ShopBeam);
                Box(257,v+3,8,2,ShopDark);
                Box(248,v+1,2,6,Oak);
                Box(272,v+1,2,6,Wood);
            }
        }

        private void ComicStand()
        {
            // Set back into the right bay, not an obstacle in the player's lane.
            Box(179,153,66,27,ShopDark);
            Box(181,154,62,23,ShopBeam);
            Box(182,155,60,3,Wood);
            Box(181,169,62,7,ShopWood);
            for (int i=0; i<4; i++)
            {
                int u=182+i*15, v=154+(i==2?1:i==1?3:0);
                int cover=i==3?0x36839e:i==1?Leaf:i==2?0xcf483a:0xf2b655;
                Box(u,v,14,18,ShopDark);
                Box(u,v,13,17,ShopIvory);
                Box(u,v+1,13,15,cover);
                Box(u+1,v+1,1,13,Sun);
                Box(u+3,v+2,9,2,i==0?Red:Paper);
                Box(u+8,v+4,4,1,Paper);
                if (i==3)
                {
                    // A white rabbit cover, visible just to the right of the reader.
                    Box(u+4,v+6,2,5,Paper);
                    Box(u+8,v+5,2,6,Paper);
                    Oval(u+7,v+12,4,3,Paper);
                    Box(u+5,v+11,1,2,Ink);
                    Box(u+9,v+11,1,2,Ink);
                }
                else
                {
                    Oval(u+7,v+11,4,4,i==2?Sun:Ink);
                    Box(u+4,v+10,7,4,Paper);
                    Box(u+5,v+11,1,1,Ink);
                    Box(u+9,v+11,1,1,Ink);
                }
            }
            Box(179,171,65,8,Ink);
            Box(180,171,63,6,ShopWood);
            Box(180,171,62,2,ShopRim);
            Box(182,171,20,1,Paper);
            Box(187,175,18,1,Wood);
            Box(211,174,9,1,Oak);
            Box(227,172,13,5,Paper);
            Box(230,173,7,2,Red);
            Box(179,153,2,26,Oak);
            Box(243,155,1,23,Wood);
        }

        private void ShopRoof()
        {
            const int ridge=0x8596a0, tile=0x546779, trough=0x445365, lip=0x2d384a;
            // Shallow grey barrel tiles; the ribs fan out slightly towards the eaves.
            for (int r=0; r<65; r++)
            {
                int v=9+r, u=26-r/4, span=246+(r/4)*2;
                Box(u-2,v,span+4,1,lip);
                Box(u,v,span,1,r<6?Slate:trough);
                for (int i=0; i<23; i++)
                {
                    int a=u+i*span/23;
                    int b=u+(i+1)*span/23;
                    int sun=((i*5+(r/11)*7)%13);
                    int c=sun<3?Steel:sun>10?0x607483:tile;
                    if (r>=6)
                    {
                        Box(a+1,v,b-a-3,1,r%11==0?Slate:c);
                        if (r%11==10 && sun>3) Box(a+2,v,b-a-5,1,0x748792);
                        Box(a,v,2,1,r%11==1?tile:0x728796);
                        Box(a+2,v,1,1,trough);
                        if (r%11>=6 && i<11) Box(a,v,1,1,ridge);
                    }
                }
            }
            // Reflected sky catches a few tile ends, not the entire grid.
            Box(57,29,6,1,0x8596a0);
            Box(60,28,4,1,0x8596a0);
            Box(49,29,4,1,0x768b93);
            Box(233,52,5,1,0x8596a0);
            Box(22,6,253,9,lip);
            Box(24,7,249,5,Steel);
            Box(24,7,249,2,ridge);
            for (int i=26; i<273; i+=23)
            {
                Box(i,7,2,6,Slate);
                Box(i+2,7,2,4,0x9badac);
            }
            foreach (int u in new[]{18,271})
            {
                Box(u,6,8,10,lip);
                Box(u+1,5,6,9,Steel);
                Box(u+2,5,4,2,0xacc3bf);
                Box(u+2,8,4,4,trough);
            }
            Box(10,73,277,10,ShopDark);
            Box(11,75,275,5,ShopBeam);
            Box(14,76,271,1,ShopWood);
            for (int i=0; i<23; i++)
            {
                int u=16+i*12;
                Oval(u,72,5,3,lip);
                Box(u-4,71,8,2,tile);
                Box(u-4,71,2,2,ridge);
                Box(u-2,73,5,1,Steel);
            }
            // Backing pegs and stained eave. The tiles remain continuous behind the sign.
            foreach (int u in new[]{74,196})
            {
                Box(u+2,38,7,41,lip);
                Box(u,38,6,42,ShopBeam);
                Box(u,38,2,39,ShopWood);
                Box(u,39,6,2,ShopRim);
            }
            foreach (int u in new[]{20,251,269})
            {
                Trim(u,79,10,11,Wood,ShopRim,Ink);
                Box(u+2,90,6,5,ShopBeam);
            }
            // The side bay retains bare stucco; only the shopfront has a canvas canopy.
            Box(246,81,30,24,0x915d4b);
            Box(247,85,17,20,0xb7845f);
            Box(254,90,5,2,0xce9a73);
            Box(264,82,7,24,Slate);
            Box(265,83,4,23,Steel);
            Box(265,85,1,21,0xb4bbb2);
            Box(259,80,15,6,Slate);
            Box(260,81,13,3,Steel);
            Box(23,80,230,4,ShopDark);
            // Short folded metal arms brace the canvas against the wall.
            Line(34,113,21,96,ShopBeam,2);
            Line(242,116,255,97,ShopBeam,2);
            Line(243,111,255,96,ShopRim);
            Box(254,94,3,5,Steel);
            Box(254,94,3,1,Glass);
            // Each panel flares with perspective and has its own rounded, folded hem.
            for (int i=0; i<13; i++)
            {
                bool red=(i%2==0);
                int c=red?0xde5e46:ShopIvory;
                int hi=red?0xf68a53:0xfff5d5;
                int low=red?0xbd4838:0xe8c495;
                int hem=red?0x9d3d36:0xc49372;
                for (int r=0; r<24; r++)
                {
                    int start=27-r/3, width=218+2*(r/3);
                    int a=start+width*i/13, b=start+width*(i+1)/13;
                    Box(a,82+r,b-a,1,r<3?low:c);
                    Box(a,82+r,2,1,r<3?hem:low);
                    Box(a+2,82+r,2,1,hi);
                    if (r==21) Box(a+2,82+r,b-a-3,1,hi);
                    if (r==23) Box(a,82+r,b-a,1,hem);
                }
                int u=19+i*18;
                if (i==2 || i==8)
                {
                    Box(u+5,86,6,1,hi);
                    Box(u+4,87,5,1,hi);
                }
                Box(u,106,18,7,ShopDark);
                Box(u+1,113,16,3,ShopDark);
                Box(u+3,116,12,2,ShopDark);
                Box(u+5,118,8,1,ShopDark);
                Box(u,106,17,6,low);
                Box(u+1,112,15,2,low);
                Box(u+3,114,11,2,hem);
                Box(u+5,116,7,1,hem);
                Box(u+1,106,15,1,c);
                Box(u+1,107,2,4,c);
                Box(u+13,110,3,2,hem);
                Box(u+4,114,7,1,low);
            }
            Box(19,105,234,1,ShopBeam);
        }

        private void Board()
        {
            // Painted enamel over timber. A 13-cell grid keeps 小卖部 clear below the HUD.
            Box(65,46,153,37,ShopDark);
            Box(62,44,154,36,Ink);
            Box(64,42,150,39,Ink);
            Box(64,44,150,34,ShopRim);
            Box(66,43,146,36,ShopRim);
            Box(65,45,148,31,ShopIvory);
            Box(67,44,144,33,ShopIvory);
            Box(68,46,142,29,0xb03d33);
            Box(69,47,140,27,0xc74934);
            Box(69,47,140,1,0xe76b40);
            Box(69,74,140,1,Clay);
            foreach (int u in new[]{78,199})
            {
                Box(u-5,59,11,2,ShopRim);
                for (int i=-3; i<=3; i++)
                {
                    int d=3-System.Math.Abs(i);
                    Box(u-d,60+i,1+2*d,1,Sun);
                }
                Box(u-1,59,3,3,Paper);
                Box(u-1,51,3,1,ShopRim);
                Box(u-1,69,3,1,ShopRim);
            }
            // Each row is a hand-set 13-bit mask, most significant column on the left.
            int[][] letters={
                new[]{0x0040,0x0040,0x0040,0x0040,0x0248,0x0248,0x0444,0x0444,0x0842,0x1041,0x0040,0x0040,0x01c0},
                new[]{0x0040,0x0ffe,0x0040,0x1fff,0x0022,0x0424,0x0220,0x0820,0x0420,0x1fff,0x00e0,0x0318,0x1c06},
                new[]{0x0200,0x0100,0x1fdf,0x0011,0x0892,0x0514,0x1fd2,0x0011,0x0f91,0x0891,0x089e,0x0f90,0x0890}
            };
            for (int depth=1; depth>=0; depth--)
            for (int i=0; i<3; i++)
            for (int row=0; row<13; row++)
            for (int col=0; col<13; col++)
                if ((letters[i][row] & (1<<(12-col)))!=0)
                    Box(91+i*35+col*2+depth,48+row*2+depth,2,2,depth==1?Clay:ShopIvory);
        }
    }
}
