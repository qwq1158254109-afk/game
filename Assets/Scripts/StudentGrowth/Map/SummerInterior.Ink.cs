using System;

namespace StudentGrowth
{
    // Logical top-left grid: 32 cells / world unit, each cell is 2 x 2 source px at 64 PPU.
    // Home: (448,256) = world zero. Store: (384,256) = world zero. The scene owns L0.
    internal sealed partial class SummerInteriorInk
    {
        internal readonly int x,y,w,h,order;
        internal readonly string label;
        internal readonly int[] colors;
        internal readonly byte opacity;
        internal readonly bool fade;

        private const int Ink=0x523f38, Deep=0x432f30, Umber=0x694335, Wood=0x99613f,
            Oak=0xc88752, Straw=0xe6b879, Sun=0xf7d58c, Cream=0xffedc0, White=0xfff5d6,
            Red=0xc3563e, Rust=0x923f35, Slate=0x38485b, Steel=0x586878, Blue=0x699bb2,
            Glass=0xa6d6da, Jade=0x54753a, Leaf=0x8eab43;

        private SummerInteriorInk(string title, int left,int top,int width,int height,int depth,byte alpha,bool soft)
        {
            label=title; x=left; y=top; w=width; h=height; order=depth; opacity=alpha; fade=soft;
            colors=new int[w*h];
        }

        private void B(int u,int v,int width,int height,int shade)
        {
            int right=Math.Min(u+width-x,w), end=Math.Min(v+height-y,h);
            for (int j=Math.Max(0,v-y);j<end;j++)
            for (int i=Math.Max(0,u-x);i<right;i++) colors[j*w+i]=shade;
        }

        private void L(int x1,int y1,int x2,int y2,int c)
        {
            int n=Math.Max(Math.Abs(x1-x2),Math.Abs(y1-y2));
            int d=Math.Max(1,n);
            for (int i=0;i<=n;i++) B(x1+i*(x2-x1)/d,y1+i*(y2-y1)/d,1,1,c);
        }

        private void O(int u,int v,int rx,int ry,int c)
        {
            for (int i=-ry;i<=ry;i++)
            {
                int r=(int)Math.Round(rx*Math.Sqrt(1d-i*i/(double)(ry*ry)));
                B(u-r,v+i,2*r+1,1,c);
            }
        }

        private void Frame(int u,int v,int width,int height,int body,int light,int shadow)
        {
            B(u,v,width,height,shadow);
            B(u+1,v+1,width-2,height-3,body);
            B(u+1,v+1,width-2,1,light);
            B(u+1,v+2,1,height-4,light);
        }

        private static int Depth(int foot) => 1000-(int)Math.Round((246-foot)*100/32d);

        internal static void Paint(string scene, Action<SummerInteriorInk> emit)
        {
            void Put(string title,int left,int top,int width,int height,int depth,
                Action<SummerInteriorInk> draw,byte alpha=255,bool soft=false)
            {
                var p=new SummerInteriorInk(title,left,top,width,height,depth,alpha,soft);
                draw(p); emit(p);
            }
            if (scene=="ShopMapScene") { PaintStore(emit); return; }

            // L1/L2 are the original authored oak floor and wall. Furniture casts toward the
            // lower right. Only low contrast contact shapes go in the walkable negative space.
            bool study=scene=="HomeStudyRoomScene", bed=scene=="HomeBedroomScene";
            Put("L4 Feet",84,84,736,360,8,p=>p.Feet(scene),63);
            if (!study)
            {
                if (bed)
                {
                    Put("Rain",400,18,101,43,114,p=>p.BedroomRain(),164);
                    return;
                }
                if (scene=="HomeLivingRoomScene")
                {
                    // Light from the entrance follows the four existing glazed door panes.
                    Put("Summer light",401,332,100,102,3,p=>p.DoorLight(),41);
                    Put("Rain",401,332,100,102,3,p=>p.DoorLight(),34);
                }
                return;
            }

            // L5: desk legs stop at the original DeskObject foot, not at the window.
            Put("Writing desk",224,76,113,79,680,p=>p.Desk());
            Put("Summer light",243,24,76,54,681,p=>p.Sky(0));
            Put("Rain",243,24,76,54,681,p=>p.Sky(1));
            Put("Dusk",243,24,76,54,681,p=>p.Sky(2));
            Put("Window and blinds",234,11,94,72,682,p=>p.Window());
            Put("Desk fan and books",225,44,107,61,683,p=>p.FanAndBooks());
            Put("Plane in window",260,58,38,22,684,p=>p.Plane(265,66));
            Put("Notebook",255,81,53,31,684,p=>p.Notebook());
            Put("Wish",266,88,28,13,685,p=>p.Script());
            Put("Eraser",286,83,14,9,686,p=>p.Eraser());
            Put("Envelope",171,93,28,15,624,p=>p.Envelope());

            // A woven summer mat beside the sunlit patch. The middle of the room remains open.
            Put("Bamboo mat",375,292,108,61,3,p=>p.Mat());
            Put("Runway",266,254,216,36,10,p=>p.Track());
            for(int i=1;i<=6;i++)
            {
                int n=i;
                Put("Mark "+n,Seam(n)-3,282,7,5,11,p=>{
                    p.B(Seam(n)-2,283,4,2,0xc98849);
                    p.B(Seam(n)-2,282,3,2,White);
                });
                Put("Again "+n,Seam(n)-3,285,7,5,11,p=>p.B(Seam(n)-2,286,4,2,White));
                Put("Clips "+n,Seam(n)-11,280,23,10,11,p=>{
                    p.B(Seam(n)-9,280,4,7,Glass);
                    p.B(Seam(n)+5,280,4,7,Straw);
                });
            }
            Put("Stool",0,242,36,39,Depth(278),p=>p.Stool(false),255,true);
            Put("Biscuit tin",0,242,36,39,Depth(278),p=>p.Stool(true),255,true);
            Put("Flight",0,254,48,26,12,p=>p.Plane(13,259));
            Put("Landed",0,242,44,25,Depth(279),p=>p.Plane(12,245),255,true);
        }

        internal static int Seam(int n) => 470-32*n;

        private void Feet(string scene)
        {
            void Cast(int left,int bottom,int span,int depth)
            {
                int c=0x452d3a;
                for (int i=0;i<depth;i++)
                {
                    int inset=i>depth-4?i-depth+4:0;
                    B(left+2+i+inset,bottom-depth+i+3,span-2*inset,1,c);
                }
            }
            switch(scene)
            {
                case "HomeStudyRoomScene":
                    Cast(225,153,108,14); Cast(153,135,40,9);
                    Cast(460,134,96,11); Cast(562,147,58,12); Cast(626,147,58,12);
                    Cast(439,424,82,9);
                    O(284,199,25,6,0x452d3a); break;
                case "HomeBedroomScene":
                    Cast(218,229,108,13); Cast(633,153,109,13);
                    Cast(170,137,43,9); Cast(330,135,38,9); Cast(415,134,76,9);
                    Cast(650,420,94,12); break;
                case "HomeKitchenScene":
                    Cast(284,262,105,15); Cast(582,313,92,10);
                    Cast(149,144,242,10); Cast(492,134,86,8);
                    Cast(641,134,37,8); break;
                case "HomeLivingRoomScene":
                    Cast(476,143,116,12); Cast(498,227,83,9);
                    Cast(348,135,80,9); Cast(673,131,70,9); Cast(752,136,38,8);
                    Cast(310,425,33,7); Cast(357,425,37,7); break;
            }
        }

        private void DoorLight()
        {
            for(int r=0;r<2;r++)
            for(int i=0;i<38;i++)
            for(int j=0;j<2;j++)
                B(407+r*10+i/4+34*j+i/10,339+r*44+i,28,1,label=="Rain"?0x81a5bb:0xffd78b);
        }

        private void BedroomRain()
        {
            // Bedroom glass is set back from the existing curtains; leave the cloth untouched.
            for(int i=0;i<2;i++)
            {
                int u=425+i*29;
                B(u,21,24,9,0x658a9a); B(u,34,24,26,0x608497);
                for(int j=0;j<4;j++) L(u+4+6*j,34+(13*j)%18,u+2+6*j,39+(13*j)%18,Glass);
            }
        }

        private void Desk()
        {
            // Match the walnut value steps on the scene's low cabinet. Keep the chair well open.
            const int edge=0x281106, recess=0x461c09, end=0x622e0e, grain=0x88451c;
            B(233,113,95,12,edge);
            B(234,114,93,10,end); B(235,118,91,4,0x713715);
            B(238,121,66,1,grain); B(236,123,84,1,recess);
            foreach (int leg in new[]{228,324})
            {
                B(leg,113,8,40,edge); B(leg+1,116,6,36,end);
                B(leg+1,121,5,30,0x773e19); B(leg+1,124,1,23,0xa25d27);
                B(leg+4,125,1,15,0x6a340f); B(leg+6,120,1,32,recess);
                B(leg+1,118,6,3,recess); B(leg+1,149,6,1,grain);
                B(leg+1,150,6,2,end); B(leg+1,153,6,1,edge);
            }
            // Recessed drawer pedestal and two small brass pulls in the right-hand shadow.
            B(304,113,21,36,edge); B(305,116,19,32,end);
            for (int v=120;v<=133;v+=13)
            {
                B(305,v,19,13,recess); B(306,v+1,17,11,edge);
                B(307,v+2,15,9,end); B(308,v+3,13,7,grain);
                B(307,v+2,15,1,0xa75e2b); B(307,v+3,1,6,0x985023);
                B(311,v+5,7,3,edge); B(312,v+5,5,1,0x83501b);
                B(312,v+6,5,1,0xb47b28); B(312,v+5,2,1,0xe4b85a);
                B(314,v+9,7,1,0x793c13);
            }

            // Plank edges are broken grain, not a grid. Light pools below the left windowpane.
            B(225,79,110,37,edge); B(226,78,108,39,edge); B(228,77,104,41,edge);
            B(226,80,108,35,end); B(227,79,106,32,grain);
            for (int i=0;i<4;i++)
            {
                int v=79+8*i;
                B(228,v,104,7,i==0?0x804018:i==2?0x985021:0x904b1b);
                B(232,v,94,7,i==0?0x8c471c:0x9a5423);
                B(246-i*3,v,55+i*3,7,i==0?0x9e5823:0xa55f28);
                B(228,v+7,104,1,grain); B(230+6*i,v+7,53-i*4,1,0x944d1d);
                B(230+i*3,v+2,15+i,1,0xa05922); B(315-i,v+4,13,1,grain);
                B(231+i,v+5,6+i,1,grain); B(254-i*2,v+1,18,1,0xb36a2d);
            }
            B(228,79,100,2,0x783913); B(231,81,97,1,grain);
            // Only a few knots at the exposed ends; keep the page and plane silhouettes clear.
            B(232,99,11,1,grain); B(236,98,5,1,0x783c16); B(238,99,2,1,0x68320e);
            B(235,100,8,1,0xac6026); B(246,106,12,1,0xb87231);
            B(316,102,9,1,0x803d15); B(319,103,3,1,0x733715);
            B(312,104,11,1,0xac6026); B(312,107,16,1,grain);
            B(226,85,1,24,0xb06d30); B(333,80,1,30,end);
            B(226,110,108,1,0xb27233); B(230,110,47,1,0xc88640);
            B(228,109,5,1,0xb97336); B(322,110,10,1,0x9c5420);
            B(226,111,108,4,0x713610); B(228,111,64,1,grain); B(294,111,36,1,grain);
            B(231,113,17,1,0x803c11); B(302,114,24,1,end);
            B(227,115,106,1,recess); B(228,116,104,1,0x361302);
            B(227,111,2,4,0x894919); B(331,111,3,4,end);
        }

        private void Sky(int light)
        {
            int sky=light==0?0x86c6d5:light==1?0x8193a8:0x51587b;
            int lower=light==0?0xd1e8d7:light==1?0xb3bdc6:0xba8385;
            B(243,24,76,54,sky); B(243,53,76,23,lower);
            if(light==0)
            {
                B(264,46,24,4,0xe5f0dc); B(268,44,12,3,White);
                B(270,42,6,3,White); B(260,49,29,1,White);
            }
            // The tank ties the child's window to the one recognisable point on the street.
            int metal=light==0?Steel:Slate;
            B(291,51,2,20,metal); B(304,51,2,20,metal);
            L(292,54,305,63,metal); L(292,63,305,54,metal);
            B(289,42,19,12,metal); B(290,43,16,8,light==0?Glass:Blue);
            B(289,49,19,2,light==0?Red:Rust); B(289,42,18,2,metal);
            B(291,41,14,1,metal); B(296,39,5,2,metal);
            for (int i=0;i<12;i++)
            {
                int u=243+i*7, v=65-(i<3?11-i*3:i>8?(i-8)*3:(i*7)%5);
                B(u,v,9,15,light==0?Jade:0x426269);
                B(u+2,v-2,5,4,light==0?Leaf:0x6c8881);
                if (light==0) B(u+2,v-2,3,1,0xb8c55b);
            }
            if(light==1) for(int i=0;i<13;i++)
            {
                int u=250+i*5, v=39+(i*13)%23;
                L(u,v,u-2,v+6,0xbad1d5); B(u-1,v+6,1,2,0xf2eada);
            }
        }

        private void Window()
        {
            foreach(int u in new[]{239,278,316})
            {
                Frame(u,18,u==278?5:7,58,Wood,Straw,Umber);
                B(u+2,34,1,37,0xd28d53);
            }
            Frame(237,68,89,11,Oak,Straw,Deep);
            B(239,70,84,2,0xbc7541);
            B(243,75,78,2,Wood);
            B(275,71,9,2,Umber);B(277,70,5,1,Sun);
            Frame(236,12,90,9,Oak,Sun,Deep);
            B(237,15,87,2,0xc58740); B(239,17,55,1,0xe6ae58);
            for(int i=0;i<6;i++)
            {
                int v=21+i*3;
                B(243,v,76,2,Wood); B(243,v,74,1,i<2?0xc98643:0xeeb35e);
                B(250+(7*i)%43,v,13,1,Sun);
            }
            foreach(int u in new[]{249,271,290,312}) B(u,20,1,19,0x8e5632);
            B(311,34,1,20,Umber);B(310,52,3,4,Wood);B(310,52,2,2,Sun);
        }

        private void FanAndBooks()
        {
            // A turned wire cage sits in front of the motor, not a flat dial on the window.
            const int rim=0x30291a, dark=0x354440, patina=0x657d69, glint=0xb5bd91;
            O(247,90,15,4,0x773b15); O(245,89,13,3,0x55250c);
            O(244,87,12,4,rim); O(244,86,11,3,dark);
            O(244,85,10,2,patina); B(236,85,7,1,glint);
            B(251,85,2,2,rim); B(251,85,2,1,0xd69256);
            B(240,66,7,18,rim); B(241,69,5,15,dark); B(242,74,2,9,patina);
            B(241,77,1,5,glint); B(238,84,12,1,dark);

            // The one-sided rear motor and the neck show where the fan head is supported.
            O(238,63,9,10,rim); O(237,62,8,8,dark);
            B(231,61,2,6,patina); B(234,57,2,1,glint);
            B(235,60,1,5,patina); B(235,68,3,1,0x262e2a);
            O(246,63,14,15,rim); O(246,63,13,14,0x35413b);
            O(246,63,12,13,0x72816d); O(246,63,11,12,0x293430);

            // Three tapered blades show through sparse metal wires at play scale.
            B(245,57,3,6,0x8ca698); B(246,53,5,7,0xa8bd9d); B(246,53,4,2,0xc4cda8);
            B(248,60,2,2,0x647e75); B(246,62,2,2,0x647e75);
            B(240,64,6,3,0x8ca698); B(237,64,3,6,0xa8bd9d); B(238,66,5,5,0xa8bd9d);
            B(237,66,2,3,0xc4cda8); B(241,66,2,3,0x647e75);
            B(247,64,5,2,0x8ca698); B(249,66,6,3,0xa8bd9d); B(251,69,3,2,0x8ca698);
            B(251,66,3,2,0xc4cda8);

            // Offset guard arcs are thinner than the blades; lone bolts are not minute ticks.
            L(242,53,238,57,0x76847b); L(238,57,238,64,0x76847b); L(238,64,242,71,0x60736d);
            L(242,71,249,73,0x60736d); L(249,73,253,68,0x76847b);
            L(252,55,254,61,0x76847b); L(254,61,253,68,0x76847b);
            L(243,52,251,53,0x76847b);
            L(237,59,243,62,0x6b7d74); L(247,64,255,67,0x6b7d74);
            L(250,53,247,61,0x6b7d74); L(244,65,242,73,0x6b7d74);
            B(243,50,6,1,glint); L(237,58,240,52,glint); B(235,59,1,4,glint);
            B(256,65,1,4,0x515b50); B(249,75,4,1,0x515b50);
            O(246,63,3,3,0x26302c); O(246,63,2,2,0x969b78); B(245,62,2,1,0xdad3a4);

            // Staggered cloth bindings, broken page edges and a cast shadow on the writing surface.
            B(304,87,25,6,0x743513); B(307,88,22,4,0x54240c);
            void Volume(int u,int v,int width,int binding,int seam)
            {
                B(u,v,width,7,0x351b0c); B(u+1,v+1,width-2,5,binding);
                B(u+2,v+1,width-5,1,seam); B(u+3,v+3,width-5,2,0xb28b5c);
                B(u+4,v+3,width-7,1,0xe1c99a); B(u+width-6,v+3,2,1,0xb99c76);
                B(u+2,v+3,1,2,seam);
            }
            Volume(303,85,24,0x4b3925,0x89714d);
            Volume(305,80,23,0x782e19,0xb45030);
            Volume(302,75,22,dark,patina);
            B(302,71,22,5,rim); B(303,72,20,4,0x4c6252);
            B(304,72,16,1,patina); B(306,73,6,2,0xceae77);
        }

        private void Notebook()
        {
            // A bowed open spread. Keep the fold and the ink line anchors for Script / Eraser.
            B(261,89,42,16,0x733613); B(263,105,39,2,0x783a16);
            B(260,87,41,19,0x5f2b15); B(261,87,39,18,0xb08a63);
            for(int side=0;side<=1;side++)
            {
                int u=side==0?261:281;
                B(u,86,19,17,0xdbc199); B(u+2,85,15,18,0xecd4aa);
                B(u+3,84,12,16,0xf2dfb9); B(u+1,86,16,15,0xffedca);
                B(u+3,85,12,16,0xffefcd); B(u+4,85,10,1,0xfff6dc);
                B(u+3,102,13,1,0xd4b891); B(u+5,103,10,1,0xf3dcb8);
                for(int i=0;i<4;i++) B(u+2,90+3*i,14,1,0xe7cda8);
            }
            B(278,86,1,16,0xecd3a9); B(279,87,1,17,0xc89965); B(280,88,1,17,0x986032);
            B(282,88,1,13,0xf5ddb5); B(265,88,8,1,Rust); B(265,91,4,1,Ink);
            B(271,91,5,1,Wood); B(265,94,3,1,Wood);
            B(296,100,2,7,Rust); B(296,100,1,6,Red);
            L(302,104,307,92,Deep); L(301,104,306,92,Sun); B(306,91,2,2,Red);
        }

        private void Script()
        {
            B(267,97,7,1,Steel); B(283,91,12,1,Steel); B(283,94,8,1,Ink);
            B(283,97,4,1,Wood); B(290,97,5,1,Steel);
        }

        private void Eraser()
        {
            Frame(288,84,10,6,0xcc7960,White,Wood);
            B(290,85,4,3,Blue); B(291,85,2,1,Glass);
        }

        private void Envelope()
        {
            Frame(172,94,24,13,0xdbc69e,White,Ink);
            L(174,96,184,101,Wood); L(194,96,184,101,Wood);
            B(182,99,4,3,Red);
        }

        private void Plane(int u,int v)
        {
            // Three folds; nose points toward the lower-numbered screen x coordinate.
            L(u,v+6,u+20,v,Steel); L(u,v+7,u+18,v+13,Slate);
            for(int i=1;i<=21;i++)
            {
                int h=i/3;
                B(u+i,v+6-h,1,h+1,White);
                if(i<=18) B(u+i,v+7,1,h,0xc5d7d3);
            }
            L(u+4,v+6,u+21,v,0xe5ddbb);
            L(u+5,v+7,u+19,v+4,0x7c9da8);
            L(u+9,v+8,u+18,v+12,0x81a9b4);
            L(u+14,v+8,u+15,v+14,Slate);
            L(u+15,v+13,u+18,v+7,Blue);
            B(u+16,v+2,2,2,Red);
        }

        private void Mat()
        {
            // The third floor seam is described relative to this mat. Leave its footprint alone.
            // Shallow slats and worn cloth tape, dimmer than the notebook and the patch of light.
            B(380,297,101,51,0x815332); B(379,296,101,51,0x70452a);
            B(377,293,101,53,0x65401f); B(376,294,103,51,0x65401f);
            B(377,294,101,50,0x876031); B(378,295,99,49,0xa07641);
            for (int i=0;i<24;i++)
            {
                int u=380+4*i;
                int tone=i%5==1?0xb78b50:i%5==3?0xc3985a:0xbf9256;
                B(u,297,3,45,tone); B(u,300+i%3,1,31+i%6,0xcca46b);
                B(u+3,299,1,41,0xa97e48); B(u+1,305+(i*13)%27,2,2,0xb68a4c);
            }
            foreach (int v in new[]{294,340})
            {
                B(378,v,99,4,0x72522d); B(379,v,97,2,0x948052);
                B(380,v,95,1,0xb29961);
                for (int i=0;i<16;i++) B(381+i*6,v+1,2,1,0xc4ad79);
            }
            B(378,295,2,48,0x8c7543); B(476,295,2,48,0x7c5c33);
            B(377,296,1,45,0xba9561); B(478,298,1,47,0x644529);
        }

        private void Track()
        {
            // Floor seams rather than UI numerals. Chalk appears only after the player sets a target.
            for(int i=0;i<=6;i++)
            {
                int u=Seam(i);
                B(u,262,1,15,0x875939); B(u+1,262,1,15,0xcb9259);
                B(u-1,277,4,1,Cream);
            }
            B(469,257,3,19,Straw); B(470,258,1,17,Cream);
            B(473,263,5,2,Cream);B(473,272,5,2,Cream);
        }

        private void Stool(bool tin)
        {
            if(tin)
            {
                O(19,y+32,16,4,0x764933);
                Frame(3,y+12,30,20,Blue,Glass,Ink);
                B(5,y+21,26,9,0x507388); B(8,y+22,20,6,Straw);
                B(4,y+29,28,1,Cream); B(5,y+16,25,3,0x83b4bf);
                O(18,y+25,4,3,Rust); B(17,y+24,2,2,Sun);
            }
            else
            {
                // Worn wood like the desk's drawer fronts; keep the plane-sized landing surface.
                O(14,y+32,8,2,0x825132); O(29,y+32,5,2,0x825132);
                B(8,y+32,3,2,0x673813); B(27,y+32,3,2,0x673813);
                B(6,y+13,4,20,0x351b0c); B(25,y+13,5,20,0x351b0c);
                B(7,y+14,2,17,0x935522); B(25,y+14,4,18,0x673813);
                B(26,y+22,1,8,0xa56731); B(7,y+22,1,6,0xad6f38);
                B(9,y+22,18,5,0x402010); B(10,y+23,15,3,0x885025);
                B(11,y+23,13,1,0xa26732); B(12,y+25,12,1,0x5d2d10);
                B(3,y+10,30,11,0x351b0c); B(5,y+9,26,12,0x351b0c);
                B(4,y+11,28,8,0x9c5b2a); B(5,y+10,25,1,0xbf824d);
                B(5,y+12,26,3,0xa46735); B(6,y+11,17,2,0xb67942);
                B(8,y+14,11,1,0x995425); B(13,y+13,6,1,0xb97942);
                B(23,y+13,4,1,0x925021); B(23,y+15,7,1,0xb06d36);
                B(5,y+16,26,1,0x925220); B(7,y+16,17,1,0xb8753b);
                B(4,y+17,28,2,0x774015); B(6,y+17,23,1,0x9a5626);
                B(5,y+19,26,1,0x542c10);

            }
        }
    }
}
