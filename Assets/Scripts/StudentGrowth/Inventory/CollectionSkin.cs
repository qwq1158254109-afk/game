using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using P = StudentGrowth.PrototypeUiKit;

namespace StudentGrowth
{
    // Texture atlas contains only isolated textile, metal, paper, wood and card-art components.
    // Numbers, names, focus, filters, rules and all buttons remain live uGUI controls.
    internal static class CollectionSkin
    {
        static readonly Dictionary<string,Sprite> cache=new Dictionary<string,Sprite>();
        static Texture2D texture;
        internal static readonly Color Navy=new Color32(24,46,72,255), Ink=new Color32(54,35,25,255), Cream=new Color32(255,242,214,255);
        static Rect Source(string key)
        {
            switch(key)
            {
            case "wood": return new Rect(0,999,230,25);
            case "denim": return new Rect(234,984,220,40);
            case "pocket": return new Rect(458,867,151,157);
            case "fabric": return new Rect(613,942,53,82);
            case "bag": return new Rect(670,939,112,85);
            case "backring": return new Rect(786,999,39,25);
            case "ring": return new Rect(829,989,71,35);
            case "fold": return new Rect(904,977,48,47);
            case "badge": return new Rect(0,803,68,60);
            case "paper": return new Rect(72,814,93,49);
            case "bookSpine": return new Rect(169,767,24,96);
            case "red": return new Rect(197,851,164,12);
            case "sleeveGlint": return new Rect(365,823,52,40);
            case "unknown": return new Rect(421,650,152,213);
            case "key": return new Rect(577,787,209,76);
            case "hotkey": return new Rect(0,568,233,78);
            case "cardFrame": return new Rect(237,403,190,243);
            case "cardHot": return new Rect(431,399,202,247);
            case "pocketHot": return new Rect(637,477,165,169);
            case "feature": return new Rect(806,522,165,124);
            case "order": return new Rect(0,271,165,124);
            case "blue": return new Rect(169,271,165,124);
            case "clap": return new Rect(338,271,165,124);
            case "reverse": return new Rect(507,271,165,124);
            case "recheck": return new Rect(676,271,165,124);
            case "trial": return new Rect(845,206,137,189);
            case "split": return new Rect(0,23,133,179);
            case "team": return new Rect(137,46,119,156);
            case "cloth": return new Rect(260,72,240,130);
            case "folio": return new Rect(504,80,240,122);
            case "paperFrame": return new Rect(748,74,112,128);
            case "sleeve": return new Rect(864,38,106,164);
                default: return Rect.zero;
            }
        }
        internal static Sprite SpriteOf(string key,int edge=0)
        {
            if(string.IsNullOrEmpty(key)) return null;
            var id=key+":"+edge;
            if(cache.TryGetValue(id,out var s) && s) return s;
            if(!texture) texture=Resources.Load<Texture2D>("StudentGrowth/Art/SummerCollectionAtlas");
            Rect rect=Source(key);
            if(!texture || rect.width<1) return null;
            s=Sprite.Create(texture,rect,new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect,new Vector4(edge,edge,edge,edge),false);
            s.name="Collection_"+key;cache[id]=s;return s;
        }
        internal static void Skin(Image im,string key,int border=0,bool tile=false)
        {
            Sprite sprite=SpriteOf(key,border);if(!im || !sprite)return;
            im.sprite=sprite;im.color=Color.white;
            im.type=tile?Image.Type.Tiled:border>0?Image.Type.Sliced:Image.Type.Simple;
        }
        internal static Image Art(RectTransform parent,string node,float x,float y,float w,float h,string key,int edge=0,bool tile=false)
        {
            Image im=P.Solid(parent,node,x,y,w,h,Cream);Skin(im,key,edge,tile);return im;
        }
        internal static void HideEdges(Transform root)
        {
            foreach(string key in new[]{"BorderTop","BorderBottom","BorderLeft","BorderRight","InsetTop","InsetBottom","InsetLeft","InsetRight"})
            {var t=root.Find(key);if(t)t.gameObject.SetActive(false);}
        }
        internal static void Key(Button b,bool active=false,string sprite=null)
        {
            if(!b)return;
            var im=b.targetGraphic as Image;if(im==null)return;
            string key=sprite??(active?"hotkey":"key");Skin(im,key,12);HideEdges(im.transform);
            var c=b.colors;c.normalColor=Color.white;c.highlightedColor=new Color32(255,246,211,255);c.pressedColor=new Color32(214,186,144,255);
            c.selectedColor=new Color32(255,233,179,255);c.disabledColor=new Color32(187,174,163,255);c.colorMultiplier=1;c.fadeDuration=.06f;b.colors=c;
        }
        internal static void At(RectTransform rt,float x,float y,float w,float h)
        {rt.anchorMin=rt.anchorMax=rt.pivot=new Vector2(0,1);rt.anchoredPosition=new Vector2(x,-y);rt.sizeDelta=new Vector2(w,h);}
        internal static void Dot(RectTransform rt,string name,float x,float y,float w,float h,Color color)
            =>P.Solid(rt,name,x,y,w,h,color);
        internal static void BindPage(RectTransform page,float w,float h)
        {
            Skin(page.GetComponent<Image>(),"paperFrame",7);HideEdges(page);
            foreach(string k in new[]{"Binding","FoldTop","FoldShadow","FoldRight"}) {var t=page.Find(k);if(t)t.gameObject.SetActive(false);}
            for(int i=0;i<18;i++) Dot(page,"Rule"+i,28,26+i*(h-46)/17,w-39,1,new Color32(198,207,206,255));
            Dot(page,"Margin",26,5,1,h-10,new Color32(211,171,134,255));
            for(int i=0;i<11;i++) Art(page,"Tie"+i,-4,15+i*(h-42)/10,25,14,"backring");
            Art(page,"Fold",w-29,2,27,27,"fold");
        }
    }
}