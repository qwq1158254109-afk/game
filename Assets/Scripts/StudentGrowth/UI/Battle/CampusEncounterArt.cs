using UnityEngine;
using UnityEngine.UI;

namespace StudentGrowth
{
    // Original 24-unit drawings: the action and its target share a recognisable
    // object. No portraits, opponent hit bars, runtime textures or asset imports.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class CampusEncounterArt : MaskableGraphic
    {
        internal enum Motif { Echo, Note, Bag, Clock, Painting, NameTags, Glass, Check, Hold, Compare }
        static readonly Color32 Line = new Color32(44,48,46,255), Cream = new Color32(255,244,209,255),
            Shadow = new Color32(201,171,126,255), Teal = new Color32(76,139,126,255),
            Dark = new Color32(49,90,87,255), Clay = new Color32(201,83,58,255),
            Honey = new Color32(249,190,91,255), Sky = new Color32(166,205,202,255);
        Motif kind;
        bool held, lost;

        internal static CampusEncounterArt Place(RectTransform p, string id, float x, float y, float size)
        {
            var art = PrototypeUiKit.Place(p,id,x,y,size,size).gameObject.AddComponent<CampusEncounterArt>();
            art.raycastTarget = false;
            return art;
        }

        internal void Show(Motif next, bool secure = false, bool gone = false)
        {
            if (next == kind && secure == held && gone == lost) return;
            kind = next;
            held = secure;
            lost = gone;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = rectTransform.rect;
            float u = r.width / 24f;
            void R(int x,int y,int w,int h,Color32 c)
            {
                if (lost) c = Color32.Lerp(c,Shadow,.55f);
                int n=vh.currentVertCount;
                float a=r.xMin+x*u, b=a+w*u, t=r.yMax-y*u, l=t-h*u;
                vh.AddVert(new Vector3(a,t),c,Vector2.zero);
                vh.AddVert(new Vector3(b,t),c,Vector2.zero);
                vh.AddVert(new Vector3(b,l),c,Vector2.zero);
                vh.AddVert(new Vector3(a,l),c,Vector2.zero);
                vh.AddTriangle(n,n+1,n+2);
                vh.AddTriangle(n,n+2,n+3);
            }
            void Box(int x,int y,int w,int h,Color32 fill)
            {
                R(x,y,w,h,Line); R(x+1,y+1,w-2,h-2,fill);
            }
            void Paper(int x,int y,int w,int h,Color32 tab)
            {
                Box(x,y,w,h,Cream);
                R(x+w-2,y+2,1,h-3,Shadow);
                R(x+2,y+2,w-5,2,tab);
                R(x+2,y+6,w-5,1,Dark);
                R(x+2,y+9,w-6,1,Dark);
            }
            switch (kind)
            {
                case Motif.Echo:
                    Box(8,8,15,10,Sky); R(16,17,4,3,Line); R(17,16,2,3,Sky);
                    Box(1,3,17,11,Cream); R(4,13,4,3,Line); R(5,12,2,3,Cream);
                    R(4,6,11,2,Clay); R(4,10,7,1,Line);
                    R(19,3,2,2,Honey); R(21,1,2,2,Honey); break;
                case Motif.Note:
                    Paper(4,3,16,18,Clay); R(6,16,9,2,Teal);
                    Box(10,1,5,5,Honey); R(11,2,2,1,Cream); break;
                case Motif.Bag:
                    Box(8,2,8,6,Cream); Box(2,9,20,10,Dark); Box(4,5,16,16,Teal);
                    R(5,6,14,2,Sky); R(5,9,14,2,Dark);
                    Box(6,12,12,7,Honey); R(7,13,10,1,Cream); R(8,16,4,1,Clay);
                    R(16,9,2,3,Cream); break;
                case Motif.Clock:
                case Motif.Glass:
                    if (kind==Motif.Clock)
                    {
                        Box(8,1,8,5,Honey); R(3,4,3,2,Clay); R(18,4,3,2,Clay);
                        R(5,19,3,3,Line); R(16,19,3,3,Line);
                    }
                    else for(int i=0;i<6;i++) { R(13+i,13+i,5,5,Line); R(14+i,14+i,3,3,Clay); }
                    int k=kind==Motif.Clock?2:0;
                    R(5+k,2+k,10,16,Line); R(2+k,5+k,16,10,Line); R(3+k,3+k,14,14,Line);
                    R(5+k,4+k,10,12,Cream); R(4+k,5+k,12,10,Cream);
                    if (k==0) { R(6,6,8,8,Sky); R(7,7,4,2,Cream); R(6,9,2,2,Cream); }
                    else { R(11,7,2,6,Dark); R(11,11,5,2,Clay); R(6,11,2,1,Shadow); }
                    break;
                case Motif.Painting:
                    // Pinned landscape: sky, spring buds and the tree that the group drew.
                    Box(1,3,22,18,Cream); R(3,5,18,13,Sky); R(4,6,4,4,Honey);
                    R(3,15,18,3,Teal); R(13,10,2,7,Line); R(10,12,3,1,Line);
                    R(10,7,9,6,Dark); R(9,8,11,4,Teal); R(12,6,5,3,Teal);
                    R(10,9,2,2,Cream); R(14,7,2,2,Cream); R(16,10,2,2,Clay);
                    R(5,16,3,1,Cream); Box(10,1,4,5,Clay); break;
                case Motif.NameTags:
                    // The two reverse-side signatures are a little star and a moon.
                    Box(1,3,17,9,Cream); R(2,4,7,7,Clay); R(5,5,1,5,Cream);
                    R(3,7,5,1,Cream); R(4,6,3,3,Honey); R(10,7,6,1,Line);
                    Box(6,12,17,9,Cream); R(7,13,7,7,Dark); R(9,14,3,5,Honey);
                    R(8,15,5,3,Honey); R(10,14,3,3,Dark); R(15,16,6,1,Line); break;
                case Motif.Check:
                    Box(3,4,18,16,Cream); R(4,5,16,2,Shadow);
                    for(int j=0;j<4;j++) R(6+j,10+j,3,3,Dark);
                    for(int j=0;j<8;j++) R(10+j,14-j,3,3,Teal);
                    break;
                case Motif.Hold:
                    Paper(4,4,16,17,Teal); Box(11,2,7,13,Clay);
                    R(12,13,2,3,Clay); R(15,13,2,3,Clay); R(12,3,2,7,Honey); break;
                case Motif.Compare:
                    Paper(1,3,11,16,Teal); Paper(12,6,11,16,Clay);
                    R(4,14,5,2,Honey); R(15,17,5,2,Honey); break;
            }
            if (held)
            {
                Box(13,13,11,10,Dark);
                R(15,17,2,2,Cream); R(17,19,2,2,Cream);
                R(19,17,2,2,Cream); R(21,15,2,2,Cream);
            }
            else if (lost) { Box(13,15,11,7,Clay); R(15,18,7,1,Cream); }
        }
    }
}
