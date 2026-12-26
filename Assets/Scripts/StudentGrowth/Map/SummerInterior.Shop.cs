using System;

namespace StudentGrowth
{
    internal sealed partial class SummerInteriorInk
    {
        // The scene's twelve solid groups stay put. Its two old promo stands are really in
        // the back row (their children are offset). Use the world positions, not prefab names.
        private static void PaintStore(Action<SummerInteriorInk> emit)
        {
            void Put(string title,int left,int top,int width,int height,int depth,
                Action<SummerInteriorInk> draw,byte alpha=255,bool soft=false)
            {
                var p=new SummerInteriorInk(title,left,top,width,height,depth,alpha,soft);
                draw(p); emit(p);
            }
            Put("L2 Glazed floor",0,0,768,512,49,p=>p.StoreFloor());
            Put("L4 Plinth shade",10,87,745,414,51,p=>p.StoreShade(),69);
            Put("Summer light",236,321,227,184,52,p=>p.StoreLight(false),66);
            Put("Rain",236,321,227,184,52,p=>p.StoreLight(true),51);
            Put("Dusk",231,91,258,153,52,p=>p.CounterPool(),44);
            Put("L5 Back wall",0,0,768,101,54,p=>p.StoreWall());
            Put("L5 Threshold",302,468,165,44,55,p=>p.Threshold());

            Put("Back door",45,4,114,102,56,p=>p.BackDoor());
            Put("Return crates",54,47,153,96,Depth(140),p=>p.BackCrates());
            Put("Counter back",216,12,207,87,58,p=>p.CounterBack());
            Put("Checkout base",213,88,212,55,Depth(139),p=>p.Checkout());
            Put("Countertop",213,66,119,46,Depth(139)+1,p=>p.Till());
            Put("Freezer lid",322,90,102,26,Depth(139)+2,p=>p.Lid());
            Put("Last ice",361,92,29,19,Depth(139)+3,p=>p.Ice(373,101));
            Put("Stock by cooler",434,48,83,90,Depth(133),p=>p.SodaBasket());
            Put("Cold case",517,19,220,120,Depth(135),p=>p.Cooler());

            // The sculpture of the centre shelf follows the T-footprint in the real store.
            // Its refill carton sits on the old Static Sprite collider, not in either aisle.
            Put("Refill box",365,221,39,54,Depth(272),p=>p.Crate(367,239,34,true),255,true);
            Put("Shelf base",245,291,300,40,Depth(328),p=>p.IslandPlinth());
            for(int n=0;n<3;n++)
            {
                int bay=n;
                Put("Shelf "+n,249+97*n,250,97,64,Depth(328)+1,p=>p.Island(bay),255,true);
            }
            Put("Long shelves left",27,109,72,362,Depth(468),p=>p.LongRack(false),255,true);
            Put("Long shelves right",675,110,66,315,Depth(422),p=>p.LongRack(true),255,true);
            Put("Bottle return",677,391,64,89,Depth(479),p=>p.ReturnBin(683,428),255,true);
            Put("Carrying baskets",190,396,61,87,Depth(480),p=>p.Baskets(),255,true);
            Put("Sorted returns",511,398,77,90,Depth(483),p=>p.ReturnBin(520,432),255,true);
        }

        private void StoreFloor()
        {
            B(0,0,768,512,Ink);
            // Warm worn tile, with understated joints instead of a field of noisy confetti.
            B(30,74,708,413,0xb1977d);
            int[] shades={0xd9bd97,0xd5b790,0xd8ba93,0xdabb95,0xd8bb94};
            for(int j=0;j<14;j++)
            for(int i=0;i<16;i++)
            {
                int u=32+i*44, v=88+j*28, k=(i*23+j*31+i*j*19)%131;
                B(u,v,43,27,shades[k%5]);
                B(u,v,42,1,0xe0c6a1);
                B(u,v,1,24,0xe0c49c);
                if (k%4==0)
                {
                    B(u+3+k%16,v+4+k%13,13,2,0xd5b68d);
                    B(u+7+k%16,v+6+k%13,8,1,0xd5b68d);
                }
                if (k%7==2) {B(u+35,v+23,6,3,0xcdae89);B(u+40,v+20,2,4,0xcdae89);}
                if (k%5==0) {B(u+4,v+2,5,1,0xe4c69e);B(u+6,v+3,2,1,0xe4c69e);}
            }
            // A single faded inlay round the island. Gaps at each end lead to the counter.
            foreach(int i in new[]{0,1})
            {
                int u=i==0?208:582;
                B(u,201,4,172,0xb99272);
                B(u+1,201,1,172,0xe4c69e);
                for(int t=0;t<2;t++)
                {
                    int v=t==0?199:372;
                    B(i==0?208:508,v,78,3,0xbb9875);
                    B(i==0?208:508,v+1,76,1,0xe7cd9f);
                    B(u-4,v-4,12,11,0xc29f7e);
                    B(u-2,v-2,8,7,0xe7cd9f); B(u,v,4,3,0xb99272);
                }
            }
            foreach(int u in new[]{0,736})
            {
                Frame(u,0,32,512,0x976448,0xe2b079,Ink);
                B(u+5,84,20,418,0xc39b72);
                B(u+7,84,2,414,0xe5bd89);
                for(int v=105;v<500;v+=64) B(u+2,v,28,2,0x77483c);
            }
            for(int u=0;u<768;u+=32)
                if(u<320 || u>=448)
                {
                    Frame(u,480,32,32,Wood,Straw,Ink);
                    B(u+2,483,29,8,0xc88c5b);
                    B(u+3,484,16,1,Straw);
                    B(u+2,493,30,2,Umber); B(u+3,496,26,12,0x81523b);
                }
        }

        private void StoreShade()
        {
            void Shadow(int left,int top,int width,int height)
            {
                for(int j=0;j<height;j++)
                {
                    int drift=(int)(j/(double)height*10);
                    B(left+drift,top+j,width-(j<height-3?0:2),1,0x4e3644);
                }
            }
            Shadow(33,93,696,21);
            Shadow(51,109,153,40);Shadow(219,114,198,37);
            Shadow(437,112,290,35);Shadow(32,153,72,316);
            B(676,153,60,312,0x53394a);
            Shadow(249,293,292,48);Shadow(368,244,35,37);
            Shadow(196,439,48,42);Shadow(520,443,60,40);
            B(34,470,283,10,0x523b3d); B(451,470,285,10,0x523b3d);
        }

        private void StoreLight(bool wet)
        {
            int color=wet?0x9ab7cb:0xffe2a0;
            for (int j=0;j<145;j++)
            {
                int u=242+j*7/13, v=335+j;
                if ((j>48 && j<54) || (j>102 && j<107)) continue;
                B(u,v,57,1,color); B(u+63,v,62,1,color);
            }
            if(!wet) return;
            foreach(var step in new[]{0,1,2})
            {
                int u=391+step*25,v=466-step*29;
                O(u,v,12,3,Blue); O(u+6,v-4,6,1,Blue);
                B(u-5,v-1,14,1,White);
            }
        }

        private void CounterPool()
        {
            O(351,142,117,64,0xffc462);O(409,145,63,43,Sun);
        }

        private void StoreWall()
        {
            B(0,0,768,99,Umber);
            B(7,8,754,79,0xd7a973); B(10,16,748,40,0xe7bf88);
            B(9,8,750,5,Wood); B(9,13,750,2,Straw);
            for(int u=10;u<737;u+=22)
            {
                B(u,54,21,38,0x875138); B(u+1,55,2,34,0xb97348);
                B(u+4,60,13,24,0x985d3c); B(u+5,61,5,1,Oak);
            }
            Frame(10,50,749,6,Wood,Straw,Umber);
            B(10,90,748,6,Wood); B(11,91,745,1,Oak);
            foreach(int u in new[]{9,202,422,739}) Frame(u,6,16,93,Wood,Oak,Deep);
            Frame(0,0,768,8,Wood,Oak,Deep);
        }

        private void Threshold()
        {
            // Side jambs coincide with the four-cell door opening, not the player's spawn.
            B(317,474,134,38,0xd0aa79);
            B(320,478,128,16,0xb68554);
            for(int u=323;u<446;u+=9) B(u,479,2,14,0x906344);
            B(318,473,132,4,Umber); B(318,475,132,1,Straw);
            B(318,493,132,3,Umber); B(319,494,131,1,Sun);
            B(320,496,128,16,0xdabb98); B(321,497,127,3,Cream);
            B(342,504,3,8,0xb7997b);B(410,501,2,11,0xb7997b);
            foreach(int u in new[]{305,447})
            {
                Frame(u,468,16,44,Wood,Oak,Deep); Frame(u+2,471,12,17,Straw,Sun,Umber);
                B(u+4,490,2,19,Oak);
            }
        }

        private void BackDoor()
        {
            Frame(51,9,90,86,Wood,Straw,Deep);
            B(56,15,80,78,Umber); B(58,18,74,75,0x734734);
            for(int j=0;j<4;j++) Frame(58+j*18,18,18,75,Wood,Oak,Ink);
            Frame(60,21,68,26,Slate,Oak,Umber);
            for(int i=0;i<3;i++)
            {
                B(63+21*i,24,17,18,0x698a94); B(63+21*i,24,17,4,Steel);
                L(65+21*i,37,72+21*i,30,Glass);
            }
            B(62,57,15,6,Deep); B(63,58,13,2,Sun);
        }

        private void Crate(int u,int v,int span,bool stock)
        {
            StoreWood(u,v-4,span,37,0xa36938,2);
            B(u+3,v-2,span-6,10,0x644023);
            if(stock)
            {
                for(int i=0;i<(span-6)/8;i++) Bottle(u+5+8*i,v-13,i%2==0?0x56858b:0x6a8f65);
            }
            else
            {
                B(u+6,v+3,span-12,3,0x84523a);
                for(int i=0;i<(span-6)/11;i++) B(u+6+i*11,v+3,7,2,0xa07151);
            }
            for(int i=0;i<2;i++)
            {
                int face=v+8+i*11;
                B(u+2,face,span-4,10,0xa9703b+i*0x050200);
                B(u+2,face,span-4,1,0x73431e); B(u+2,face+1,span-4,1,0xbf8851);
                B(u+7,face+7,span/3,1,0x98602e); B(u+span-15,face+4,7,1,0xbb8049);
                B(u+9+i*3,face+3,5,1,0x835125);
            }
            B(u+span/2-6,v+11,12,4,0x845227); B(u+span/2-5,v+11,10,2,0x4e2a17);
            foreach(int xx in new[]{u+3,u+span-7})
            {
                B(xx,v+8,4,23,0x926034); B(xx+1,v+10,1,19,0xba8049);
                B(xx+1,v+10,2,2,0x51361f); B(xx+1,v+26,2,2,0x51361f);
            }
        }

        private void BackCrates()
        {
            Crate(59,98,48,false);Crate(108,98,44,false);
            Crate(63,71,46,false);Crate(147,105,56,false);
            Crate(145,78,56,false);
        }

        private void CounterBack()
        {
            // Deep recessed wood, low-contrast paper wraps. A quiet recess frames the owner's head.
            Frame(219,14,201,78,Wood,Straw,Deep);
            B(223,18,193,68,0x64403a);
            for(int i=0;i<3;i++)
            {
                int v=26+i*21;
                for(int j=0;j<5;j++)
                {
                    int u=228+j*19;
                    Frame(u,v+j%2,16,16,j==3?0x946559:0x927454,0xbd9661,Ink);
                    B(u+2,v+4,12,4,0xbc976e); B(u+5,v+11,6,2,0x785143);
                }
                StoreWood(222,v+16,105,5,0x936139,i);
            }
            StoreWood(326,18,7,70,0x8c592f,6);
            B(338,24,72,51,0x765045); B(339,26,70,3,0x865d4e);
            StoreWood(219,14,201,7,0xa26a3c,3);
        }

        // Wood here is lighter and less glossy than the study desk, but uses the same edge,
        // bevel, recess and broken grain order. Apply only to structural wood, never packaging.
        private void StoreWood(int u,int v,int width,int height,int body,int seed)
        {
            Frame(u,v,width,height,body,0xb78047,0x4e2a17);
            B(u+width-2,v+2,1,height-4,0x724426);
            B(u+2,v+height-3,width-4,1,0x764b29);
            B(u+3,v+1,Math.Min(21,width-4),1,0xc48b53);
            for(int row=0;row<(height-3)/4;row++)
            {
                int span=Math.Min(15,width/4), sx=u+2+(12*row+seed*9)%(width-span-3);
                int sy=v+3+row*4;
                B(sx,sy,span,1,row%3==1?0xbc8047:0x8c592f);
                if(row%3==2) B(sx+2,sy+1,span/2,1,0xad713b);
            }
        }

        private void Checkout()
        {
            StoreWood(216,96,201,44,0x8a542c,1);
            B(218,105,109,31,0x603918);
            for(int i=0;i<4;i++)
            {
                int u=220+i*26;
                StoreWood(u,107,25,27,0xa26839,i+2);
                B(u+3,110,19,20,0x603718);
                StoreWood(u+4,111,17,17,i%2==0?0x9a5d30:0x965a2e,i+4);
                B(u+5,112,15,1,0x805025); B(u+6,126,13,1,0xb0773e);
            }
            B(218,134,109,4,0x704522); B(219,134,71,1,0x986235);
            StoreWood(214,92,118,16,0xa56a37,0);
            B(216,99,112,1,0xb47a43); B(216,101,112,1,0x754420);
            B(222,103,19,2,0xa56834); B(307,103,17,1,0xb47a43);
            // A ceramic-blue freezer with the enamel ice-pop emblem seen outside.
            Frame(326,96,95,44,0x598495,Glass,Slate);
            B(328,110,89,25,0x84bcc0);
            B(329,111,3,23,0xb6d7cf); B(414,112,3,22,Blue);
            B(335,113,31,20,Cream);
            B(337,114,27,17,White);
            for(int j=0;j<6;j++) L(340,125+j,354,116+j,j<2?0xf99d5e:0xe56539);
            L(355,119,360,116,Oak);L(355,120,360,117,Straw);
            B(393,116,17,2,Steel);B(393,120,17,2,Steel);B(393,124,17,2,Steel);
            B(400,130,6,2,Red); B(407,130,2,2,White);
            B(328,135,89,2,Steel);
        }

        private void Till()
        {
            // A metal change tray on the left; the folded rag sits by the nearest freezer lid.
            Frame(227,83,33,18,Steel,Glass,Slate);
            B(231,85,25,10,Slate); B(232,86,23,8,0x927156);
            foreach(int u in new[]{234,242,249})
            {
                O(u,91,3,2,Wood); O(u,90,3,1,Sun);
            }
            B(237,97,12,2,Slate); B(240,97,7,1,White);
            Frame(264,88,26,13,0xe6be83,Cream,Wood);
            B(266,90,22,8,White); B(277,89,1,10,Wood);
            for(int i=0;i<3;i++) B(268,91+i*2,8,1,0xc89b69);
            L(286,98,294,88,Ink);
            Frame(304,92,21,10,0xf2d8aa,White,Wood);
            B(307,90,16,7,0xfbe0ba); B(311,90,2,10,Red);B(315,90,1,10,Red);
            B(322,93,2,5,0xd39471);
            B(308,101,14,2,0xbb764e);
        }

        private void Lid()
        {
            Frame(323,92,100,20,0x6fa4b2,White,Slate);
            for(int i=0;i<2;i++)
            {
                int u=327+i*47;
                Frame(u,94,46,14,0x56899c,Glass,0x355a6d);
                B(u+3,101,38,4,0x7fadbc); B(u+3,103,17,2,0xbad6d5);
                L(u+7,104,u+17,96,Glass); L(u+10,104,u+19,97,Glass);
                B(u+33,97,9,2,0xe0efdd); B(u+32,105,9,1,Cream);
            }
        }

        private void Ice(int u,int v)
        {
            B(u-8,v-4,6,9,0xde7050); B(u-7,v-4,4,1,Sun);
            B(u-7,v-3,1,5,Straw);B(u-6,v+5,2,2,Oak);
        }

        private void Bottle(int u,int v,int c)
        {
            B(u+1,v,5,3,Ink); B(u+1,v+1,4,2,c); B(u+2,v,3,1,Straw);
            B(u+1,v+3,5,4,Slate);B(u+2,v+3,3,3,c);
            B(u,v+6,7,13,Ink);B(u+1,v+6,5,12,c);
            B(u+1,v+9,5,5,0xd2bd8e);B(u+2,v+10,3,2,0x965949);
            B(u+1,v+6,1,7,0xb9d1bc);B(u+2,v+16,3,1,0x71877f);
        }

        private void SodaBasket()
        {
            // A reserve case just under the stock shelf; labels face customers.
            Crate(440,100,70,true);
            Frame(441,70,68,21,Umber,Oak,Deep);
            for(int i=0;i<7;i++) Bottle(444+9*i,68,i<4?0x789650:0xc67a47);
            Frame(440,87,69,7,Wood,Straw,Umber);
        }

        private void Cooler()
        {
            Frame(519,20,215,116,0x698895,0xbecebd,Ink);
            B(522,23,207,104,Slate);
            Frame(520,22,211,20,0x4e7384,0x7fb3ba,Slate);
            for(int k=0;k<3;k++)
            {
                int u=524+k*68;
                Frame(u,42,68,84,0x425c68,0x8cb5b9,Slate);
                for(int i=0;i<3;i++)
                {
                    int v=48+i*24;
                    for(int j=0;j<7;j++)
                    {
                        int col=k==0?(j<3?0xb26647:0xd39444):k==1?0x728e5d:0x7199a2;
                        Bottle(u+4+j*8,v,col);
                    }
                    B(u+2,v+19,63,4,0x628693);
                    B(u+2,v+19,63,1,0x9ab7b9);
                }
                B(u+60,76,4,22,Slate);B(u+60,77,2,20,0xe1d1ac);
                L(u+4,62,u+20,46,0x9cbcc1);L(u+4,66,u+24,46,0x9cbcc1);
                B(u+7,124,55,2,Steel);B(u+4,129,49,1,0x4d6a76);
                B(u+4,132,49,1,0x4d6a76);
            }
            for(int i=0;i<5;i++)
            {
                int u=530+39*i;
                L(u,35,u+18,29,0x81a6a8);L(u+18,29,u+39,35,0x81a6a8);
            }
        }

        private void IslandPlinth()
        {
            StoreWood(251,293,288,36,0x89532c,3);
            for(int i=0;i<6;i++)
            {
                int u=255+47*i;
                StoreWood(u,305,46,19,i%2==0?0xa46b3a:0xa16637,i+3);
                B(u+3,308,40,12,0x774820);
                B(u+4,309,37,10,i%2==0?0xa46936:0x9b6131);
                B(u+5,309,35,1,0x855025); B(u+6,318,35,1,0xb87a44);
                B(u+18,311,11,4,0x503018); B(u+20,311,7,1,0x9f6b34);
                B(u+20,312,7,1,0xd9a468); B(u+20,312,3,1,0xecbc7e);
                B(u+5,316,8,1,0x995b2e); B(u+33,315,7,1,0xac733d);
            }
            B(253,325,284,2,0x704425); B(263,325,71,1,0x8a552b);
        }

        private void Island(int bay)
        {
            int u=249+97*bay;
            StoreWood(u,265,97,39,0x8b592f,bay);
            B(u+2,269,93,27,Umber);
            for(int j=0;j<2;j++)
            {
                int v=262+j*18;
                for(int i=0;i<5;i++)
                {
                    int x0=u+4+18*i;
                    if(bay==0)
                    {
                        int c=i<3?0xa95c43:0xbc8943;
                        Packet(x0,v+1,c);
                    }
                    else if(bay==1)
                    {
                        int c=i<3?0x779398:0xb89064;
                        Frame(x0,v+2,17,17,c,Straw,Ink);
                        B(x0+2,v+4,12,2,0xd6b780);
                        B(x0+6,v+8,7,4,0xe7d1ac); B(x0+7,v+9,4,1,Umber);
                    }
                    else
                    {
                        Bottle(x0+1,v,i<3?0x748861:0x9b6849);
                        Bottle(x0+9,v,i<2?0x748861:0x9b6849);
                    }
                }
                StoreWood(u,v+16,97,6,0x9b6536,bay+j);
            }
            B(u+2,300,94,1,Oak);
        }

        private void Packet(int u,int v,int c)
        {
            B(u,v+3,16,13,Ink); B(u+1,v+1,14,15,Umber);
            B(u+1,v+3,14,12,c); B(u+2,v+2,12,2,Straw);
            B(u+2,v+4,2,9,0xd78e53); B(u+5,v+7,6,4,0xe9ca8d);
            B(u+7,v+8,3,2,Wood);B(u+4,v+13,9,1,0xc89765);
        }

        private void LongRack(bool right)
        {
            int u=right?678:32, count=right?5:6;
            int top=right?123:115;
            StoreWood(u,top,60,count*58+5,0x86542d,right?9:3);
            for(int j=0;j<count;j++)
            {
                int v=top+j*58;
                B(u+3,v+3,54,51,0x5b3926);
                for(int k=0;k<2;k++)
                {
                    int t=v+9+22*k;
                    int shade=((j+2*k)%3)==0?0xad7b4c:((j+k)%2==0?0x748679:0xb76947);
                    if (right && j<3)
                    {
                        for(int n=0;n<6;n++) Bottle(u+6+8*n,t,shade);
                    }
                    else if(j%3==0)
                    {
                        for(int n=0;n<3;n++) Packet(u+5+17*n,t+2,shade);
                    }
                    else
                    {
                        for(int n=0;n<4;n++)
                        {
                            int pos=u+5+13*n;
                            Frame(pos,t,12,19,shade,Straw,Umber); B(pos+3,t+7,6,5,0xcfb488);
                            B(pos+4,t+8,4,2,Wood); B(pos+2,t+15,8,1,0xd69b60);
                        }
                    }
                    StoreWood(u+2,t+18,56,4,0xa16b3d,j+k);
                }
                StoreWood(u+1,v+2,58,7,0x9a6334,j);
            }
        }

        private void ReturnBin(int u,int v)
        {
            // Return bottles are sorted at the door before the next delivery.
            Crate(u,v+14,51,true);
            Frame(u,v-5,51,22,0x658781,0xb1c3a0,Slate);
            B(u+4,v,43,8,0x384b4a);
            for(int j=0;j<5;j++)
            {
                int a=u+8+8*j;
                O(a,v+4,3,2,0x779688);O(a,v+4,1,1,0x3f5b59);
            }
            B(u+4,v+12,42,2,0x96b29d);
            B(u+21,v+10,10,2,Straw);
        }

        private void Baskets()
        {
            for(int i=0;i<3;i++)
            {
                int u=196+i, v=444-i*12;
                Frame(u,v,48,31,0xa96043,0xde9663,Rust);
                B(u+4,v+3,40,9,0x723c35);
                for(int j=0;j<8;j++) B(u+5+j*5,v+17,2,8,0x774137);
                Frame(u-2,v+11,52,5,0xbf6747,0xeea972,Umber);
            }
            L(201,430,209,412,Slate);L(209,412,233,412,Slate);L(233,412,241,430,Slate);
            B(214,411,15,2,Wood);
        }
    }
}
