using System.Collections.Generic;
using UnityEngine;

namespace StudentGrowth
{
    /// <summary>Native map-pixel props. A clipped blue or two folded scarlet corners
    /// carry Monday's choice into Tuesday; neither is the inventory bookmark.</summary>
    internal sealed class CampusExerciseBooks
    {
        readonly List<Sprite> owned = new List<Sprite>();
        readonly SpriteRenderer pile, echo;
        readonly Transform desk, stand;
        readonly int deskOrder, standOrder;
        readonly Sprite loose, tipping, neat, pointed, pair, single;

        public CampusExerciseBooks(SpriteRenderer marker, Transform podium)
        {
            desk = marker.transform;
            stand = podium;
            deskOrder = marker.sortingOrder + 2;
            var sorter = podium.GetComponent<MapObjectYSorter>();
            standOrder = sorter ? MapObjectYSorter.CalculateSortingOrder(
                podium.position.y + sorter.sortYOffset, sorter.baseOrder, sorter.orderScale) + 3 : 803;
            pile = Layer("练习本 · 书摞");
            echo = Layer("练习本 · 折角");
            SpriteRenderer Layer(string label)
            {
                var r = new GameObject(label, typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
                r.transform.SetParent(desk, false);
                r.sortingLayerID = marker.sortingLayerID;
                r.enabled = false;
                return r;
            }
            loose = Stack("歪在桌角", 2);
            tipping = Stack("快滑下来的练习本", 3);
            neat = Stack("两人一起垒齐", 0);
            pointed = Stack("独自放的一叠", 1);
            pair = Fold(true);
            single = Fold(false);
        }

        public void Show(bool waiting, bool carrying, bool received, bool shared, bool morningAfter)
        {
            pile.enabled = waiting || received;
            if (pile.enabled)
            {
                pile.sprite = waiting && !carrying ? loose : shared || carrying ? neat : pointed;
                pile.sortingOrder = waiting ? deskOrder : standOrder;
                pile.transform.position = waiting
                    ? desk.position + new Vector3(12f / 32f, 3f / 32f, -.04f)
                    : stand.position + new Vector3((shared ? -10f : 8f) / 32f, 57f / 32f, -.04f);
            }
            echo.enabled = morningAfter;
            if (morningAfter)
            {
                echo.sprite = shared ? pair : single;
                echo.sortingOrder = deskOrder;
                echo.transform.position = desk.position + new Vector3(-27f / 32f, 1f / 32f, -.04f);
            }
        }

        public Sprite Illustration => pile.enabled ? pile.sprite : echo.sprite;

        public void Tilt(bool close)
        {
            var face = close ? tipping : loose;
            if (pile.sprite != face) pile.sprite = face;
        }

        public void Follow(RpgPlayerController player)
        {
            var actor = player.spriteRenderer;
            var f = player.FacingDirection;
            // In profile the stack meets the leading hand. Looking up, peek round the
            // shoulder instead of pasting the books in front of the back of the head.
            bool away = f.y > .5f;
            float dx = away ? 15f : f.x * 15f;
            var pos = player.transform.position;
            pile.transform.position = new Vector3(Mathf.Round(pos.x * 32 + dx) / 32,
                Mathf.Round(pos.y * 32 - (away ? 9 : 13)) / 32, pos.z - .01f);
            if (actor) pile.sortingOrder = actor.sortingOrder + (away ? -1 : 1);
        }

        static readonly Color32 Outline = new Color32(69,45,42,255),
            Shade = new Color32(134,79,54,255), Shadow = new Color32(60,32,23,91),
            Paper = new Color32(255,240,194,255), Edge = new Color32(220,178,124,255),
            Blue = new Color32(58,111,136,255), Sky = new Color32(107,177,187,255),
            Red = new Color32(179,65,43,255), Coral = new Color32(226,107,72,255),
            Green = new Color32(93,121,83,255), Sage = new Color32(160,184,118,255);

        Sprite Stack(string label, int lean)
        {
            const int w = 39, h = 28;
            var px = new Color32[w*h];
            void Bar(int x, int y, int width, Color32 ink)
            {
                for (int i=0; i<width; ++i) px[y*w+x+i] = ink;
            }
            Bar(6,1,29,Shadow); Bar(4,2,32,Shadow); Bar(5,3,31,Shadow);
            // Each book has a warm block of pages, a coloured spine and a sunlit top.
            void Book(int x,int y,Color32 spine,Color32 cover)
            {
                Bar(x+1,y,24,Outline);
                for(int j=1;j<=13;j++) Bar(x,y+j,26,Outline);
                Bar(x+1,y+14,24,Outline);
                Bar(x+1,y+1,24,spine); Bar(x+3,y+2,22,Edge); Bar(x+4,y+3,20,Paper);
                Bar(x+1,y+4,24,Shade);
                for(int j=5;j<=13;j++) Bar(x+1,y+j,24,cover);
                Bar(x+1,y+5,24,spine);
                for(int j=2;j<=13;++j) Bar(x+2,y+j,2,spine);
                Bar(x+4,y+13,20,Edge);
            }
            Book(4,3,Blue,Sky);
            Book(4+lean,7,Green,Sage);
            int x = 4+3*lean;
            Book(x,11,Red,Coral);
            for(int y=18; y<=22; ++y) Bar(x+8,y,12,Paper);
            Bar(x+9,19,9,Edge); Bar(x+10,21,6,Shade);
            Bar(x+2,12,2,Coral); Bar(x+4,14,11,Paper);
            if (lean==0) { Bar(x+21,13,3,Red); Bar(x+21,12,3,Red); Bar(x+21,11,2,Red); }
            else { Bar(x+20,13,3,Blue); Bar(x+20,12,3,Blue); Bar(x+20,11,2,Blue); }
            return Make(label,w,h,px);
        }

        Sprite Fold(bool shared)
        {
            const int w=16,h=14;
            var data=new Color32[w*h];
            void Corner(int x,int y,Color32 bright,Color32 dark)
            {
                for(int j=0;j<9;j++)
                for(int i=0;i<10-j;i++)
                {
                    int k=(y+j)*w+x+i;
                    data[k]=i==0||j==0||i+j==9 ? Outline : i+j==8 ? Paper : j<=2 ? dark : bright;
                }
            }
            if (shared) { Corner(5,4,Coral,Red); Corner(1,1,Coral,Red); }
            else Corner(3,2,Sky,Blue);
            return Make(shared ? "并排的两个红折角" : "单个蓝折角",w,h,data);
        }

        Sprite Make(string label,int width,int height,Color32[] pixels)
        {
            var texture = new Texture2D(width,height,TextureFormat.RGBA32,false)
                { name=label, filterMode=FilterMode.Point, wrapMode=TextureWrapMode.Clamp, hideFlags=HideFlags.DontSave };
            texture.SetPixels32(pixels);
            texture.Apply(false,true);
            var sprite = Sprite.Create(texture,new Rect(0,0,width,height),new Vector2(.5f,.5f),32,0,SpriteMeshType.FullRect);
            sprite.name=label;
            sprite.hideFlags=HideFlags.DontSave;
            owned.Add(sprite);
            return sprite;
        }

        public void Release()
        {
            foreach (var sprite in owned)
            {
                if (!sprite) continue;
                Object.Destroy(sprite.texture);
                Object.Destroy(sprite);
            }
        }
    }
}
