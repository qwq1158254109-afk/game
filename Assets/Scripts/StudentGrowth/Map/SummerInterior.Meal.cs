using UnityEngine;

namespace StudentGrowth
{
    public sealed partial class SummerInterior
    {
        // Caller owns the lifetime of the dialogue root; no scene or camera hook.
        public static void BuildMeal(Transform parent, SummerStoryState t)
        {
            if (!parent || t == null) return;
            var scene = new GameObject("Rain in the neighbour's kitchen").AddComponent<SummerInterior>();
            scene.room = scene.transform;
            scene.room.SetParent(parent, false);
            scene.origin = 384;
            scene.Mount(SummerInteriorInk.Meal(t.delivered, t.metComic, t.indoorPose, t.shadowRabbit));
        }
    }

    internal sealed partial class SummerInteriorInk
    {
        internal static SummerInteriorInk Meal(bool cloth, bool comic, bool pose, bool rabbit)
        {
            var frame = new SummerInteriorInk("Lunch behind the eaves",264,36,240,136,5000,255,false);
            frame.Bay(rabbit);
            frame.Lunch(cloth,comic,pose);
            frame.Border();
            return frame;
        }

        // Local coordinates within the insert. An open window balances the warm lamp pool.
        private void R(int a,int b,int w,int h,int c) => B(x+a,y+b,w,h,c);
        private void D(int a,int b,int u,int v,int c) => L(x+a,y+b,x+u,y+v,c);
        private void E(int a,int b,int rx,int ry,int c) => O(x+a,y+b,rx,ry,c);

        private void Bay(bool rabbit)
        {
            R(1,1,238,134,0x8e5542);
            E(169,55,90,78,0xbc7a50);
            E(177,57,80,70,0xd6985c);
            E(168,55,69,56,0xedb96d);
            E(166,54,60,47,0xf9ce82);
            E(161,53,47,34,0xffde92);
            R(1,76,237,16,Wood); R(1,76,237,1,Umber); R(1,77,237,2,Straw);
            R(1,80,237,2,0x713c32);
            for(int i=2;i<240;i+=19) { R(i,82,1,10,Umber); R(i+1,82,1,10,Oak); }

            // Rain streaks stop at the sill and never run over the mullions.
            R(0,0,82,76,0x674039); R(0,2,79,65,0xb77d55);
            R(2,2,72,64,0x82adbd); R(2,28,72,32,0x6899a9);
            for(int i=0;i<4;i++)
            {
                int u=1+18*i, v=33+(i*11)%15;
                R(u,v,19,21,0x537b89); R(u+2,v-2,12,2,0x567787);
                R(u+4,v+4,3,6,0x9ec5c0); R(u+10,v+4,3,6,0x88b3b8);
            }
            for(int i=0;i<9;i++)
            {
                int u=4+i*8,v=58-(i*7)%13;
                E(u,v+6,10,10,0x446e72); E(u-3,v,7,5,0x538473); E(u-6,v-2,4,3,0x81a47a);
            }
            for(int i=0;i<27;i++)
            {
                int u=6+(23*i)%68,v=5+(13*i)%52;
                D(u,v,u-2,v+6,i%3==1?0xcde0d4:0xa4c9c6);
                if(i%6==0) R(u-2,v+6,2,2,White);
            }
            R(31,0,6,65,0x704337); R(31,0,1,64,Oak); R(35,0,1,64,0x976143);
            R(1,16,74,6,0x674039); R(1,17,74,2,Oak); R(1,22,74,2,0x54788a);
            R(71,1,5,63,Umber); R(75,1,2,63,Straw); R(2,62,76,4,0x694035);
            R(0,65,86,9,Umber); R(1,65,83,4,Oak); R(1,65,84,1,Straw);
            R(1,72,85,2,Deep); R(20,66,22,1,Sun);

            if (rabbit) Rabbit();
            // The lamp is the cause of the wall shadow, not an icon floating above the table.
            E(61,93,25,6,0x7b4935); E(58,90,21,6,Deep);
            E(58,88,20,6,Rust); E(58,86,19,5,Red); D(44,85,53,83,Straw);
            for(int n=0;n<6;n++)
            {
                int c=n==0||n==5?Deep:n==2?Sun:Umber;
                D(54+n,85,39+n,48,c); D(39+n,48,73+n,29,c);
            }
            E(42,48,6,6,Deep); E(42,48,4,4,Oak); E(41,47,2,2,Sun);
            E(73,29,8,8,Deep); E(73,29,6,6,Rust);
            for (int i=0;i<29;i++)
            {
                int v=28-i/2, h=9+i/2;
                R(72+i,v-h/2,1,h+10,Deep);
                R(72+i,v-h/2+2,1,h+6,Red);
                R(72+i,v-h/2+3,1,3,0xee9660);
                R(72+i,v+h/2+3,1,5,Rust);
            }
            E(99,20,7,16,Umber); E(100,20,6,15,Sun); E(101,20,5,12,Cream);
            E(103,21,5,6,White);
        }

        private void Rabbit()
        {
            // Two fingers and a bent thumb form the long-eared profile.
            const int c=0x704139;
            for(int i=0;i<33;i++)
            {
                R(164-i/3,37-i,8,2,c);
                R(177+i/4,39-i,8,2,c);
            }
            E(157,7,4,4,c); E(189,7,4,5,c);
            E(173,45,20,15,c); E(156,53,13,8,c);
            E(149,50,6,4,c); E(183,58,16,12,c);
            for(int j=0;j<35;j++) R(176+j,61+j/3,26,18,c);
            E(159,45,2,2,Sun);
        }

        private void Lunch(bool cloth,bool comic,bool pose)
        {
            R(0,89,240,49,0x9b5638);
            R(0,90,240,32,0xc08149);
            R(0,90,240,1,Straw); R(0,119,240,2,Sun);
            R(0,122,240,3,Umber); R(0,126,240,2,Oak);
            for(int i=0;i<11;i++)
                R(5+(i*41)%201,93+(i*13)%25,11+(i*7)%21,1,i%3==0?0xd49a56:0xa6663b);
            if (cloth)
            {
                R(55,95,132,41,Umber); R(54,93,130,43,0xf3ca93);
                for(int i=0;i<13;i++) R(56+10*i,93,5,43,0xdf8c62);
                for(int j=0;j<4;j++)
                {
                    R(54,96+10*j,130,5,j<3?0xe7885d:0xb25e48);
                    for(int i=0;i<13;i++) R(56+10*i,96+10*j,5,5,j<3?0xc05746:0x903f35);
                }
                R(54,119,130,1,Cream); R(54,125,130,1,Rust);
                for(int i=0;i<12;i++) R(54,93+i,12-i,1,0xc08149);
                for(int i=0;i<10;i++) R(56+i,105-i,10-i,1,Straw);
                D(55,104,66,93,Cream); D(57,105,67,95,White);
            }
            else
            {
                R(54,95,128,25,Wood); R(52,93,128,25,0xe3cda9);
                R(54,93,124,1,Cream); R(57,96,55,3,Steel); R(56,101,15,13,0x949b93);
                for(int i=0;i<6;i++)
                {
                    R(73,101+2*i,16-i%2,1,0x967f67);
                    R(146,97+3*i,26-i%3,1,0x988771);
                }
                R(114,94,1,23,0xbca07e);
            }
            // Enamel cup with the handle turned towards the nearby chair.
            E(30,111,15,4,Wood); E(15,101,7,6,Slate); E(15,101,6,5,Glass); E(15,101,3,3,Wood);
            E(28,108,11,4,Slate); R(17,93,23,16,Slate); R(18,93,21,15,0xc7e1d3);
            E(28,107,10,3,0xc7e1d3); R(33,97,6,10,Blue); R(20,94,3,13,White);
            E(28,93,12,5,Slate); E(28,93,10,4,White); E(28,94,9,2,Wood); R(24,101,5,3,Red);
            E(115,108,37,10,Wood); E(112,106,37,10,Steel); E(112,104,36,10,Cream);
            E(112,104,31,8,Blue); E(112,104,30,7,White);
            Sandwich(89,102); Sandwich(110,105);
            if (comic || pose) Book(pose);
        }

        private void Sandwich(int u,int v)
        {
            for(int i=0;i<26;i++)
            {
                int h=i<13?i:25-i;
                R(u+i,v-h,1,h+5,Wood);
                R(u+i,v-h+1,1,h+2,Straw);
                R(u+i,v-h+2,1,h-1,White);
                R(u+i,v+1,1,2,Red);
                R(u+i,v+3+i%2,1,2,i%4<2?Jade:Leaf);
                R(u+i,v+5,1,1,Cream);
            }
        }

        private void Book(bool pose)
        {
            R(157,93,68,22,Umber); R(154,91,68,22,Slate);
            R(156,90,64,21,Cream); R(187,91,2,20,Straw);
            R(158,93,25,16,Steel); R(159,94,23,14,Straw);
            R(161,96,9,10,Blue); R(173,96,7,10,Red);
            R(192,93,25,16,Steel); R(193,94,23,14,White);
            if(pose)
            {
                E(204,102,9,7,Ink); E(204,104,7,5,0xe39181);
                R(199,103,3,1,Ink); R(206,103,3,1,Ink);
                R(193,105,23,2,Wood); R(193,107,23,1,Straw);
            }
            else
            {
                R(195,96,12,8,Blue); R(209,96,5,8,Steel); R(195,105,13,1,Ink);
            }
            D(182,119,219,114,Deep); D(182,118,219,113,Sun); R(216,112,4,3,Red);
        }

        private void Border()
        {
            for(int i=0;i<3;i++)
            {
                int c=i==0?Deep:i==1?Straw:Umber;
                R(i,i,240-2*i,1,c); R(i,135-i,240-2*i,1,c);
                R(i,i,1,136-2*i,c); R(239-i,i,1,136-2*i,c);
            }
            for (int i=0;i<6;i++)
            {
                int w=6-i;
                R(0,i,w,1,0);R(240-w,i,w,1,0);R(0,135-i,w,1,0);R(240-w,135-i,w,1,0);
                D(i,w,i,w,Deep); D(239-i,w,239-i,w,Deep);
                D(i,135-w,i,135-w,Deep); D(239-i,135-w,239-i,135-w,Deep);
            }
        }
    }
}
