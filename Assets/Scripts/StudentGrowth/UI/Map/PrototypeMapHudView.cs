using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace StudentGrowth
{
    // One local palette for the map and its pocket journal. Leave the project-wide
    // theme, PixelText, EventSystem focus tint and input ownership untouched.
    internal static class MapStudyInk
    {
        public static readonly Color Dark = new Color32(54, 46, 41, 255);
        public static readonly Color Glass = new Color32(42, 36, 32, 232);
        public static readonly Color Paper = new Color32(246, 237, 219, 255);
        public static readonly Color Brass = new Color32(205, 171, 108, 255);
        public static readonly Color Mint = new Color32(209, 185, 156, 255);
        public static readonly Color Chalk = new Color32(229, 213, 190, 255);
        public static readonly Color Pen = new Color32(102, 82, 70, 255);
        public static readonly Color Line = new Color32(204, 190, 164, 255);

        // Keep the theme's top seam, but replace four heavy bevels with a single hairline.
        public static void Seam(RectTransform rect)
        {
            var seam = rect.Find("BorderTop") as RectTransform;
            if (seam != null) seam.sizeDelta = new Vector2(0f, 1f);
            foreach (var name in new[] { "BorderLeft", "BorderBottom", "BorderRight" })
            {
                Transform edge = rect.Find(name);
                if (edge != null) edge.gameObject.SetActive(false);
            }
        }

        public static void Style(Button button, bool night, bool chosen = false)
        {
            Seam((RectTransform)button.transform);
            button.image.color = night ? (Color)new Color32(111, 83, 66, 255) : Color.white;
            ColorBlock tint = button.colors;
            tint.normalColor = night
                ? (chosen ? new Color(0.91f, 0.94f, 0.91f, 1f) : new Color(0.59f, 0.65f, 0.67f, 0.70f))
                : (chosen ? Mint : (Color)new Color32(230, 219, 200, 255));
            tint.highlightedColor = night ? Color.white : Mint;
            tint.pressedColor = night ? new Color(0.39f, 0.52f, 0.47f, 1f) : Brass;
            tint.disabledColor = night ? new Color(0.53f, 0.47f, 0.42f, 0.42f) : (Color)new Color32(213, 203, 179, 255);
            tint.fadeDuration = 0.075f;
            button.colors = tint;
            var label = button.transform.Find("Label")?.GetComponent<Text>();
            if (label != null) label.color = night ? Paper : Dark;
        }
    }

    // Local to the summer HUD and its satchel; the school-term theme stays intact.
    internal static class SummerSchoolInk
    {
        internal static readonly Color Paper = new Color32(255, 241, 213, 255);
        internal static readonly Color Blue = new Color32(53, 92, 135, 255);
        internal static readonly Color Denim = new Color32(37, 62, 92, 255);
        internal static readonly Color Thread = new Color32(193, 214, 223, 255);
        internal static readonly Color Brick = new Color32(170, 70, 57, 255);

        internal static void Tag(Button button, bool marked = false)
        {
            var c = button.colors;
            c.normalColor = marked ? (Color)new Color32(255, 220, 154, 255) : Paper;
            c.highlightedColor = marked ? (Color)new Color32(255, 233, 188, 255) : DeskCollectionUi.Ivory;
            c.pressedColor = new Color32(231, 186, 122, 255);
            c.selectedColor = marked ? (Color)new Color32(255, 209, 126, 255) : Thread;
            c.disabledColor = new Color32(223, 212, 191, 255);
            c.fadeDuration = .1f;
            button.image.color = Color.white;
            button.colors = c;
        }
    }


    // Small native-resolution printed pictograms and stretchable stationery. Only instantiated
    // by the summer HUD. The one-texel ink edge is never stretched at the corners.
    internal static class SummerHudPrint
    {
        internal static readonly Color32 Ink = new Color32(68, 48, 49, 255), Paper = new Color32(255,242,209,255),
            Blue = new Color32(57,87,146,255), Brick = new Color32(156,65,58,255), Pale = new Color32(255,245,217,255);
        internal static RectTransform Part(RectTransform parent,string name,float x,float y,float w,float h)
            => PrototypeUiKit.Place(parent,name,x,y,w,h);
        static readonly System.Collections.Generic.Dictionary<string,Sprite> pool = new System.Collections.Generic.Dictionary<string,Sprite>();
        private static Font summerTypeface;
        private static bool resolvedTypeface;

        // The shipped Fusion Pixel face is the same OFL font as the journal and bag.
        // Prefer it on every platform. OS fonts are only a fallback for unsupported text;
        // do not change the shared atlas or a project-wide theme from this view.
        static bool Covers(Font font,string text)
        {
            if(!font) return false;
            if(string.IsNullOrEmpty(text)) return true;
            foreach(char c in text) if(!char.IsWhiteSpace(c) && !font.HasCharacter(c)) return false;
            return true;
        }
        static Font Face(string value)
        {
            var theme=GameUiStyle.ResolveTheme(null);
            if(theme.font && Covers(theme.font,value)) return theme.font;
            if(!resolvedTypeface)
            {
                resolvedTypeface=true;
                var installed=new System.Collections.Generic.HashSet<string>(Font.GetOSInstalledFontNames(),
                    System.StringComparer.OrdinalIgnoreCase);
                foreach (string family in new[]{"Microsoft YaHei UI","Microsoft YaHei","Noto Sans CJK SC","PingFang SC","WenQuanYi Micro Hei","SimHei"})
                {
                    if(!installed.Contains(family))continue;
                    var candidate=Font.CreateDynamicFontFromOSFont(family,18);
                    if(Covers(candidate,"书纸得")){summerTypeface=candidate;summerTypeface.hideFlags=HideFlags.HideAndDontSave;break;}
                    if(candidate) Object.Destroy(candidate);
                }
            }
            return summerTypeface && Covers(summerTypeface,value) ? summerTypeface : theme.ResolveFont();
        }
        internal static void SetFace(Text label,string value){ if(label)label.font=Face(value); }

        internal static void Type(Text label,int size,Color color,TextAnchor anchor)
        {
            if(!label)return;
            SetFace(label,label.text);
            label.fontStyle=FontStyle.Normal;label.fontSize=size;
            label.color=color;label.alignment=anchor;label.supportRichText=false;
            label.horizontalOverflow=HorizontalWrapMode.Wrap;label.verticalOverflow=VerticalWrapMode.Truncate;
            // Use a short fit range only for names/narrative and small panels. The clock and
            // shortcut captions retain their fixed hierarchy anywhere there is ample room.
            label.resizeTextForBestFit=true;label.resizeTextMinSize=Mathf.Min(12,size);
            label.resizeTextMaxSize=size;label.raycastTarget=false;
        }
        static Sprite Make(string name,int w,int h,Color32[] pixels,Vector4 border)
        {
            var tex=new Texture2D(w,h,TextureFormat.RGBA32,false){name="SummerHud."+name,filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.HideAndDontSave};
            tex.SetPixels32(pixels); tex.Apply(false,true);
            var sprite=Sprite.Create(tex,new Rect(0,0,w,h),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect,border);
            sprite.name=tex.name; sprite.hideFlags=HideFlags.HideAndDontSave; pool[name]=sprite; return sprite;
        }
        private static void ApplyStock(Image image,string stock)
        {
            Color32 body=Paper, rim=Ink, light=new Color32(255,249,226,255), foot=new Color32(213,178,130,255);
            switch(stock)
            {
                case "red": body=Brick; light=new Color32(190,94,77,255); foot=new Color32(127,54,52,255); break;
                case "blue": body=Blue; light=new Color32(91,126,176,255); foot=new Color32(46,71,118,255); break;
                case "note": body=new Color32(246,214,145,255); foot=new Color32(201,158,95,255); light=new Color32(255,231,174,255); break;
                case "tape": body=new Color32(194,143,80,255); foot=new Color32(161,108,71,255); light=new Color32(219,175,112,255);rim=new Color32(123,85,57,255);break;
                case "photo": body=new Color32(213,224,229,255);light=new Color32(238,239,224,255);foot=new Color32(155,179,197,255);rim=new Color32(112,123,131,255);break;
                case "seal": body=new Color32(252,227,191,255);foot=body; light=body;rim=new Color32(177,85,74,255);break;
                case "key": body=new Color32(83,65,59,255);foot=Ink;light=new Color32(113,88,74,255);break;
            }
            if(!pool.TryGetValue("native-frame-mask",out var mask)||!mask)
                mask=Make("native-frame-mask",1,1,new[]{(Color32)Color.white},Vector4.zero);
            image.sprite=mask;
            image.type=Image.Type.Simple;
            image.color=Color.white;
            if(!image.TryGetComponent(out SummerHudSteppedEdge edge)) edge=image.gameObject.AddComponent<SummerHudSteppedEdge>();
            edge.Print(mask,body,rim,light,foot,stock=="paper"||stock=="blue"||stock=="red"||stock=="note");
        }
        internal static Image Press(RectTransform rect,string stock)
        {
            var im=rect.GetComponent<Image>()??rect.gameObject.AddComponent<Image>();
            ApplyStock(im,stock);
            foreach(string n in new[]{"BorderTop","BorderBottom","BorderLeft","BorderRight"})
                if(rect.Find(n) is Transform old)old.gameObject.SetActive(false);
            return im;
        }
        internal static RectTransform Plate(RectTransform parent,string name,int x,int y,int w,int h,string stock)
        {
            var rect=Part(parent,name,x,y,w,h);
            Press(rect,stock).raycastTarget=false;return rect;
        }
        internal static void BindButton(Button button,string stock="paper")
        {
            var image=Press(button.transform as RectTransform,stock);image.raycastTarget=true;
            button.targetGraphic=image;button.transition=Selectable.Transition.ColorTint;
            var c=button.colors;c.normalColor=Color.white;c.highlightedColor=new Color32(255,242,212,255);
            c.pressedColor=new Color32(224,193,160,255);c.selectedColor=new Color32(251,220,178,255);c.disabledColor=new Color32(190,180,169,255);c.fadeDuration=.06f;button.colors=c;
            var state=button.GetComponent<SummerHudPaperFeedback>()??button.gameObject.AddComponent<SummerHudPaperFeedback>();
            state.Bind(button);
        }
        static string Pattern(string tag)
        {
            switch(tag)
            {
                case "bag":return
                    "......kkkk....../.....kbgwbk...../....kkbkkbkk..../...kBBBbbgBBk.../..kBggggggbgBk../..kgbbgggbbbBk../.kBgbbbbbbgbBBk./.kBkkkkkkkkbBBk./.kBgwwwwgggbBBk./.kBgBBbBBbgbBBk./.kBgggkGkggbBBk./.kBbbbbGbbbbBBk./.kBbkkkkkkkbBBk./..kBbbggggbbBk../..kkBBBBBBBBkk../...kkkkkkkkkk...";
                case "map":return
                    "..........kkk.../..kkk....ktttk../.ktwtkkkktTtTk../.kwwtTtkkTtTtk../.kwwtTtTtttTtk../.ktatTtTtttttk../.kaatTtTckkkTk../.kwatTaakrrrk.../.kwwtTackrPrk.../.kwatTakkrrrk.../.kaaattTtkrrk.../.ktttTtTttrkTk../.ktwtTtTtttTtk../.ktwkktTtkkttk../..kk..kkk..kk.../................";
                case "book":return
                    "....kkkkkkkkk.../...ktttttttttk../..krrrrrrrrrrk../..kRrRRRRRrrrk../..kRrRRRRRrrrk../..kRrRRRPRRrrk../..kRrRRPtPRrrk../..kRrRPtGtPRrk../..kRrRRPtPRrrk../..kRrRRRPRRrrk../..kRrRRRRRRrrk../..kRrRRRRRRrrk../..krrrrrrrrrrk../..ktttttttttkk../...kkkkkkkkkrr../............r...";
                case "purse":return
                    "....kk.kk.../...kGGkGGk../....kGGGk.../....kkkkk.../...kGGggGk../..kGGGggGGk./.kGGGGkkgGGk/.kGGGkGGkgGk/.kGGGkGGkgGk/.kkGGGkkGGkk/..kkGGGGGkk./....kkkkk...";
                case "fold-glint":return "..p../..P../pPPpp/..P../..p..";
                case "sun":return "...G.G.G.../....GGG..../..G.....G../...GgggG.../..GgpppgG../GGGgpppgGGG/..GgpppgG../...GgggG.../..G.....G../....GGG..../...G.G.G...";
                case "moon":return "....GGG..../...GppG..../..GppG...../..GppG...../.GpppG...G./.GpppgG..../..GpppgGGG./..GgppppgG./...GGggGG../.....GG..../...........";
                case "cloud":return ".........../....bbb..../...bwwwb.../..bwwwwbb../.bwwwwwwwb./.bwwwwwwwb./..bbbbbbb../...b..b..../..b..b..b../.......b.../...........";
                default:return ".....k...../....kGk..../..kkGpGkk../.kGpppppGk./..kkGpGkk../....kGk..../.....k.....";
            }
        }
        static Color32 Swatch(char c)
        {
            switch(c){case 'k':return Ink;case 'B':return new Color32(52,69,107,255);case 'b':return new Color32(91,123,157,255);
            case 'g':return new Color32(144,172,187,255);case 'w':return new Color32(228,232,215,255);case 't':return new Color32(240,214,160,255);
            case 'T':return new Color32(183,156,114,255);case 'G':return new Color32(209,148,69,255);case 'p':return new Color32(255,209,111,255);
            case 'a':return new Color32(130,146,109,255);case 'c':return new Color32(161,188,186,255);case 'r':return new Color32(154,64,56,255);
            case 'R':return new Color32(196,87,70,255);case 'P':return new Color32(252,229,188,255);default:return new Color32(0,0,0,0);}
        }
        internal static Sprite IconSprite(string tag)
        {
            if(pool.TryGetValue(tag,out var s)&&s)return s;
            string[] rows=Pattern(tag).Split('/');int n=rows[0].Length,h=rows.Length;var p=new Color32[n*h];
            for(int y=0;y<h;y++)for(int x=0;x<Mathf.Min(n,rows[y].Length);x++)p[(h-1-y)*n+x]=Swatch(rows[y][x]);
            return Make(tag,n,h,p,Vector4.zero);
        }
        internal static Image Icon(RectTransform parent,string name,int x,int y,int w,int h,string tag)
        {
            var rect=Part(parent,name,x,y,w,h);var im=rect.gameObject.AddComponent<Image>();
            im.raycastTarget=false;im.sprite=IconSprite(tag);im.preserveAspect=true;return im;
        }
    }

    // Shape feedback supplements tint: the folded corner and press mark stay readable
    // without colour. Decorative only; never handles a click/submit or changes its hit box.
    internal sealed class SummerHudPaperFeedback : MonoBehaviour,IPointerEnterHandler,IPointerExitHandler,
        IPointerDownHandler,IPointerUpHandler,ISelectHandler,IDeselectHandler
    {
        Button owner;
        RectTransform corner,pressedInk;
        bool hover,selected,pressed,enabledState;
        internal void Bind(Button button)
        {
            owner=button;
            if(!corner)
            {
                var host=(RectTransform)button.transform;
                corner=SummerHudPrint.Part(host,"FocusFold",6,5,6,6);
                var warm=(Color)new Color32(149,90,45,255);
                PrototypeUiKit.Solid(corner,"Lip",0,0,6,2,warm).raycastTarget=false;
                PrototypeUiKit.Solid(corner,"Step",0,2,3,2,warm).raycastTarget=false;
                PrototypeUiKit.Solid(corner,"Tip",0,4,1,2,warm).raycastTarget=false;
                pressedInk=SummerHudPrint.Part(host,"PressInset",13,3,38,2);
                PrototypeUiKit.Solid(pressedInk,"Ink",0,0,38,2,SummerHudPrint.Ink).raycastTarget=false;
            }
            Paint();
        }
        void Paint()
        {
            if(!owner||!corner)return;
            enabledState=owner.IsInteractable();
            corner.gameObject.SetActive(enabledState && !pressed && (hover||selected));
            pressedInk.gameObject.SetActive(enabledState && pressed);
        }
        void LateUpdate(){if(owner && enabledState!=owner.IsInteractable())Paint();}
        void OnDisable(){hover=selected=pressed=false;Paint();}
        public void OnPointerEnter(PointerEventData _){hover=true;Paint();}
        public void OnPointerExit(PointerEventData _){hover=false;pressed=false;Paint();}
        public void OnPointerDown(PointerEventData e){if(e.button==PointerEventData.InputButton.Left){pressed=true;Paint();}}
        public void OnPointerUp(PointerEventData e){if(e.button==PointerEventData.InputButton.Left){pressed=false;Paint();}}
        public void OnSelect(BaseEventData _){selected=true;Paint();}
        public void OnDeselect(BaseEventData _){selected=pressed=false;Paint();}
    }

    // These HUD layers use screen-pixel geometry, not a scaled UI sprite. The
    // four corners are clipped with discrete horizontal terraces; the ink rule
    // is one physical pixel, including at non-integer CanvasScaler values.
    [DisallowMultipleComponent]
    internal sealed class SummerHudSteppedEdge : BaseMeshEffect
    {
        private static readonly int[] Large = { 9, 7, 5, 4, 3, 2, 1, 1 };
        private static readonly int[] Medium = { 6, 4, 3, 2, 1 };
        private static readonly int[] Small = { 3, 2, 1 };
        private Color32 body, rim, upperInk, foot;
        private Sprite marker;
        private bool accent;
        private float drawnScale;
        private Vector2 drawnSize;

        internal void Print(Sprite mask, Color32 paper, Color32 ink, Color32 highlight, Color32 underside, bool printAccent)
        {
            marker = mask;
            body = paper;
            rim = ink;
            upperInk = highlight;
            foot = underside;
            accent = printAccent;
            graphic.SetVerticesDirty();
        }

        private void LateUpdate()
        {
            if (!IsActive() || !graphic.canvas || !(graphic is Image image) || image.sprite != marker) return;
            // A preview camera can change resolution without resizing the logical canvas.
            var pixelSize = graphic.canvas.pixelRect.size;
            if (Mathf.Approximately(drawnScale, graphic.canvas.scaleFactor) && drawnSize == pixelSize) return;
            graphic.SetVerticesDirty();
        }

        public override void ModifyMesh(VertexHelper mesh)
        {
            if (!IsActive() || !(graphic is Image image) || image.sprite != marker || !graphic.canvas) return;
            var canvas = graphic.canvas;
            drawnScale = canvas.scaleFactor;
            drawnSize = canvas.pixelRect.size;
            var rect = image.rectTransform;
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            var a = RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(rect.rect.min));
            var b = RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(rect.rect.max));
            var min = new Vector2(Mathf.Round(a.x), Mathf.Round(a.y));
            var max = new Vector2(Mathf.Round(b.x), Mathf.Round(b.y));
            int w = (int)(max.x - min.x), h = (int)(max.y - min.y);
            if (w < 4 || h < 4 ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, min, camera, out var lo) ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, max, camera, out var hi)) return;
            var unit = new Vector2((hi.x-lo.x)/w,(hi.y-lo.y)/h);
            int[] cut = w >= 51 && h >= 45 ? Large : w >= 35 && h >= 26 ? Medium : Small;
            mesh.Clear();
            for (int y=0; y<h; )
            {
                int outer = Inset(y,w,h,cut);
                int inner = Inner(y,w,h,cut,outer);
                byte tone = Tone(y,h);
                int next = y+1;
                while (next<h && Tone(next,h)==tone && Inset(next,w,h,cut)==outer && Inner(next,w,h,cut,outer)==inner) next++;
                if (inner*2>=w)
                    Quad(mesh,lo,unit,outer,y,w-outer,next,rim);
                else
                {
                    Quad(mesh,lo,unit,outer,y,inner,next,rim);
                    Quad(mesh,lo,unit,w-inner,y,w-outer,next,rim);
                    Color32 fill=tone==1?foot:tone==2?upperInk:body;
                    if (tone==2 && accent && w>=50 && inner+18<w-inner)
                    {
                        int split = inner + Mathf.Clamp(w/7,8,21);
                        Quad(mesh,lo,unit,inner,y,split,next,fill);
                        Quad(mesh,lo,unit,split,y,split+3,next,body);
                        Quad(mesh,lo,unit,split+3,y,w-inner,next,fill);
                    }
                    else Quad(mesh,lo,unit,inner,y,w-inner,next,fill);
                }
                y=next;
            }
        }

        private static int Inset(int y,int width,int height,int[] cut)
        {
            int depth=Mathf.Min(y,height-y-1);
            return depth<cut.Length ? Mathf.Min(cut[depth],(width-2)/2) : 0;
        }

        private static int Inner(int y,int width,int height,int[] cut,int outer)
        {
            if (y==0 || y==height-1) return (width+1)/2;
            return Mathf.Max(outer+1, Mathf.Max(Inset(y-1,width,height,cut), Inset(y+1,width,height,cut)));
        }

        private static byte Tone(int y,int height) => (byte)(y==1?1:y==height-2?2:0);

        private static void Quad(VertexHelper mesh,Vector2 lo,Vector2 unit,int x,int y,int endX,int endY,Color32 color)
        {
            int start=mesh.currentVertCount;
            float l=lo.x+unit.x*x, b=lo.y+unit.y*y, r=lo.x+unit.x*endX, t=lo.y+unit.y*endY;
            var uv=new Vector2(.5f,.5f);
            mesh.AddVert(new Vector3(l,b),color,uv); mesh.AddVert(new Vector3(l,t),color,uv);
            mesh.AddVert(new Vector3(r,t),color,uv); mesh.AddVert(new Vector3(r,b),color,uv);
            mesh.AddTriangle(start,start+1,start+2); mesh.AddTriangle(start+2,start+3,start);
        }
    }

    /// <summary>探索地图的日期、行动点、地点、精力与任务便签。</summary>
    public sealed class PrototypeMapHudView : MonoBehaviour
    {
        private const int DateSize = 16;
        private const int LabelSize = 16;
        private const int SmallSize = 15;
        private const int TaskKickerSize = 14;
        private const int TaskObjectiveSize = 18;
        private const int TaskRemainingSize = 14;
        private const float Margin = 24f;

        private static Color Ink => MapStudyInk.Paper;
        private static Color WoodDark => MapStudyInk.Chalk;
        private static Color Gold => MapStudyInk.Brass;
        private static Color Red => new Color32(255, 177, 133, 255);

        public UIThemeConfig theme;
        public Text dateText;
        public Text faceLabelText;
        public Text moneyText;
        public Text locationText;
        public Text energyValueText;
        public Text warningText;
        public Text periodBadgeText;
        public Image energyFill;
        public Image[] dotFills = new Image[3];
        public RectTransform warningRoot;
        public Button taskButton;
        public Text taskKickerText;
        public Text taskObjectiveText;
        public Text taskRemainingText;
        public Image periodIcon;
        public RawImage portraitImage;

        internal MapTaskBoardView Journal { get; set; }
        private GameObject energyCorner;
        private Text legacyActionLabel;
        private Text campusActionText;
        private Text openJournalText;
        private bool classroomHeader;
        private Button campusScheduleButton;
        private UnityAction openCampusSchedule;
        private Button worldMapButton;
        private UnityAction openWorldMap;
        private Sprite portraitSprite;
        internal bool HoldingExerciseBooks { get; set; }
        private GameSessionState summerSession;
        private Button backpackButton;
        private string activeWarning;
        private float warningHideAt;

        public static PrototypeMapHudView Create(RectTransform parent, UIThemeConfig theme)
        {
            GameObject root = new GameObject("PrototypeMapHud", typeof(RectTransform));
            RectTransform rect = root.transform as RectTransform;
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.pivot = new Vector2(0.5f, 0.5f);

            PrototypeMapHudView view = root.AddComponent<PrototypeMapHudView>();
            view.theme = theme;
            view.Build(rect);
            view.ApplyStyle(theme);
            return view;
        }

        public void ApplyStyle(UIThemeConfig config)
        {
            theme = config != null ? config : theme;
            ApplyLabel(dateText, DateSize, Ink);
            ApplyLabel(faceLabelText, LabelSize, Ink);
            ApplyLabel(moneyText, DateSize, Ink);
            ApplyLabel(locationText, DateSize, MapStudyInk.Mint);
            locationText.horizontalOverflow = HorizontalWrapMode.Wrap;
            locationText.verticalOverflow = VerticalWrapMode.Truncate;
            locationText.resizeTextForBestFit = true;
            locationText.resizeTextMinSize = 11;
            locationText.resizeTextMaxSize = DateSize;
            ApplyLabel(energyValueText, LabelSize, Ink);
            ApplyLabel(warningText, LabelSize, Red);
            ApplyLabel(legacyActionLabel, LabelSize, WoodDark);
            ApplyLabel(campusActionText, LabelSize, WoodDark);
            ApplyLabel(taskKickerText, TaskKickerSize, WoodDark);
            ApplyLabel(taskObjectiveText, summerHeader ? DateSize : TaskObjectiveSize, summerHeader ? MapStudyInk.Dark : Ink);
            ApplyLabel(taskRemainingText, TaskRemainingSize, WoodDark);
            if (taskObjectiveText != null)
            {
                taskObjectiveText.fontStyle = summerHeader || classroomHeader || guideLayout ? FontStyle.Normal : FontStyle.Bold;
                if (classroomHeader) taskObjectiveText.fontSize = DateSize;
                taskObjectiveText.verticalOverflow = VerticalWrapMode.Truncate;
            }

            Sprite face = Resources.Load<Sprite>("StudentGrowth/Art/Portraits/XiaomanHudFace");
            portraitSprite = face != null ? face : Resources.Load<Sprite>("StudentGrowth/Art/Portraits/pink_player_idle_256");
            ApplyLabel(periodBadgeText, 24, Gold);
            if (summerHeader) ApplySummerInk();

            // 头像只取上半身：用 RawImage 的 uvRect 裁头部，避免整只小人缩在 68×68 里。
            if (portraitImage != null && portraitSprite != null)
            {
                Texture2D texture = portraitSprite.texture;
                Rect tr = portraitSprite.textureRect;
                portraitImage.texture = texture;
                portraitImage.uvRect = face != null
                    ? new Rect(tr.x / texture.width, tr.y / texture.height,
                        tr.width / texture.width, tr.height / texture.height)
                    : new Rect((tr.x + tr.width * 0.12f) / texture.width,
                        (tr.y + tr.height * 0.32f) / texture.height,
                        tr.width * 0.76f / texture.width, tr.height * 0.52f / texture.height);
                portraitImage.enabled = true;
            }
            else if (portraitImage != null)
            {
                portraitImage.enabled = false;
            }
        }

        public void Refresh(GameSessionState state, string locationName)
        {
            PlayerState player = state == null ? null : state.playerState;
            TimeActionState time = state == null ? null : state.timeActionState;

            bool liveCampus = TaskBoardService.SchoolStart(state);
            SetClassroomHeader((liveCampus || (gameObject.scene.name == "SchoolMapScene" && CampusWeekV2.IsActive(state)
                && state.HasStoryFlag(CampusWeekV2.Prologue) && !CampusWeekV2.IsComplete(state)
                && CampusWeekV2.Moment(state) == TimePeriod.Morning)) && !CampusWeekV2.IsExamDue(state), liveCampus);
            if (SummerHomeOpening.IsActive(state))
            {
                summerSession = state;
                ArrangeSummerHeader();
            }
            RefreshIdentity(state, time);
            SetText(locationText, ShortLocation(locationName));
            SetText(moneyText, player == null ? "¥0" : "¥" + player.money);

            int energy = player == null ? 0 : player.energy;
            int maxEnergy = player == null ? 1 : Mathf.Max(1, player.maxEnergy);
            SetText(energyValueText, "精力 " + energy + " / " + maxEnergy);
            if (energyFill != null)
            {
                RectTransform fill = energyFill.rectTransform;
                float ratio = Mathf.Clamp01((float)energy / maxEnergy);
                fill.sizeDelta = new Vector2(Mathf.Round(((RectTransform)fill.parent).sizeDelta.x * ratio), summerHeader ? 8f : 4f);
                energyFill.color = summerHeader ? (ratio < 0.25f ? SummerSchoolInk.Brick : SummerSchoolInk.Blue)
                    : ratio < 0.25f ? Gold : MapStudyInk.Mint;
            }

            if (periodBadgeText != null)
            {
                periodBadgeText.text = PeriodBadge(time == null ? TimePeriod.Morning : time.currentPeriod);
            }

            FaceState face = ResolveFace(player);
            SetText(faceLabelText, (summerHeader ? "心情·" : "") + FaceLabel(face));

            string warning = ResolveWarning(state, player);
            if (!string.Equals(warning, activeWarning))
            {
                activeWarning = warning;
                warningHideAt = Time.unscaledTime + 3f;
            }

            bool show = !string.IsNullOrEmpty(warning) && Time.unscaledTime <= warningHideAt;
            if (warningRoot != null)
            {
                warningRoot.gameObject.SetActive(show);
            }
            SetText(warningText, warning);
            RefreshTaskCard(state);
        }

        private void RefreshIdentity(GameSessionState state, TimeActionState time)
        {
            bool summer = SummerHomeOpening.IsActive(state);
            bool campus = CampusWeekV2.IsActive(state) && state.HasStoryFlag(CampusWeekV2.Prologue);
            string phase = !campus ? string.Empty
                : classroomHeader && CampusWeekV2.Moment(state) == TimePeriod.Morning && !CampusWeekV2.IsExamDue(state)
                    ? "课前" : CampusWeekV2.PhaseName(state);
            if (summer) {
                RefreshSummerClock(state);
                string actualName=CampusWeekIdentity.NameOf(state);
                if(studentName && studentName.text!=actualName)
                {
                    SummerHudPrint.SetFace(studentName,actualName);
                    studentName.text=actualName;
                }
            }
            else SetText(dateText, campus
                ? CampusWeekV2.TermWeekday(state) + " · " + phase
                : time == null ? "第 1 天 · 早晨"
                : "第 " + time.currentDay + " 天 · " + TimeActionRules.GetPeriodDisplayName(time.currentPeriod));

            if (legacyActionLabel != null) legacyActionLabel.gameObject.SetActive(!campus && !summer);
            if (campusActionText != null)
            {
                campusActionText.gameObject.SetActive(campus && !classroomHeader);
                if (campus)
                {
                    SetText(campusActionText, CampusWeekV2.IsFreeBlock(state) ? (state.HasStoryFlag(CampusWeekIdentity.SchoolStart) ? "自由安排" : "可行动 1 次")
                        : CampusWeekV2.Moment(state) == TimePeriod.Night ? "无自由行动" : "固定日程");
                }
            }

            int remaining = !campus && time != null ? time.RemainingDailyActionPoints : 0;
            foreach (Image dot in dotFills)
            {
                if (dot == null) continue;
                dot.transform.parent.gameObject.SetActive(!campus && !summer);
            }
            if (!campus)
            {
                for (int i = 0; i < dotFills.Length; i++)
                {
                    if (dotFills[i] != null)
                    {
                        dotFills[i].color = i < remaining ? MapStudyInk.Mint : MapStudyInk.Pen;
                    }
                }
            }
        }

        internal void SetCampusScheduleControl(bool visible, bool interactable, UnityAction onOpen)
        {
            if (campusScheduleButton == null) return;
            if (onOpen != openCampusSchedule)
            {
                if (openCampusSchedule != null) campusScheduleButton.onClick.RemoveListener(openCampusSchedule);
                openCampusSchedule = onOpen;
                if (openCampusSchedule != null) campusScheduleButton.onClick.AddListener(openCampusSchedule);
            }

            if (campusScheduleButton.gameObject.activeSelf != visible)
                campusScheduleButton.gameObject.SetActive(visible);
            if (campusScheduleButton.interactable != interactable)
                campusScheduleButton.interactable = interactable;
        }

        // Use the existing journal opener below the date, not over the school door.
        // The exam still uses the right-hand TaskCard as the anchor for its entry button.
        private bool guideLayout;
        private void SetClassroomHeader(bool compact, bool campusGuide)
        {
            if ((classroomHeader == compact && guideLayout == campusGuide) || !taskButton || !openJournalText || !campusScheduleButton) return;
            guideLayout = campusGuide;
            classroomHeader = compact;
            var identity = (RectTransform)dateText.transform.parent;
            var schedule = (RectTransform)campusScheduleButton.transform;
            var task = (RectTransform)taskButton.transform;
            identity.sizeDelta = new Vector2(compact ? 324f : 240f, compact && campusGuide ? 96f : 80f);
            dateText.rectTransform.anchoredPosition = new Vector2(72f, compact ? -6f : -12f);
            dateText.rectTransform.sizeDelta = new Vector2(compact ? 180f : 160f, 28f);
            schedule.anchoredPosition = compact ? new Vector2(256f, -6f) : new Vector2(172f, -44f);

            // Keep the button, its listeners, and its no-navigation policy intact.
            task.SetParent(compact ? identity : transform, false);
            task.anchoredPosition = compact ? new Vector2(-8f, -40f) : new Vector2(-Margin, -(Margin + 50f));
            task.sizeDelta = compact ? new Vector2(244f, campusGuide ? 48f : 32f) : new Vector2(256f, 84f);
            taskKickerText.gameObject.SetActive(!compact);
            taskRemainingText.gameObject.SetActive(!compact || campusGuide);
            taskRemainingText.resizeTextForBestFit = campusGuide;
            taskRemainingText.resizeTextMinSize = 12;
            taskRemainingText.resizeTextMaxSize = TaskRemainingSize;
            var action = taskRemainingText.rectTransform;
            action.anchoredPosition = compact ? new Vector2(8f, -23f) : new Vector2(12f, -56f);
            action.sizeDelta = compact ? new Vector2(220f, 20f) : new Vector2(232f, 18f);
            var line = taskObjectiveText.rectTransform;
            line.anchoredPosition = compact ? new Vector2(8f, campusGuide ? -1f : 0f) : new Vector2(12f, -27f);
            line.sizeDelta = compact ? new Vector2(172f, campusGuide ? 24f : 32f) : new Vector2(232f, 24f);
            taskObjectiveText.fontStyle = compact || campusGuide ? FontStyle.Normal : FontStyle.Bold;
            taskObjectiveText.fontSize = compact ? DateSize : TaskObjectiveSize;
            var link = openJournalText.rectTransform;
            link.anchoredPosition = compact ? new Vector2(182f, 0f) : new Vector2(172f, -6f);
            link.sizeDelta = compact ? new Vector2(54f, 32f) : new Vector2(70f, 18f);
            openJournalText.fontSize = compact ? LabelSize : SmallSize;
        }

        // Each exploration scene owns its own HUD. Reuse its controls and callbacks;
        // the school timetable and school-day action dots have no place on this route.
        private bool summerHeader;
        private bool summerOverlayOpen;
        private Text summerClock, studentName;
        private Image skyEmblem;
        private RectTransform summerNote;
        private string summerDateLabel;
        private bool noteWanted;
        private static void Box(RectTransform r,float x,float y,float w,float h)
        {
            r.anchorMin=r.anchorMax=r.pivot=Vector2.up;
            r.anchoredPosition=new Vector2(x,-y); r.sizeDelta=new Vector2(w,h);
        }
        private static void Letters(Text t,float x,float y,float w,float h,int size,Color color,TextAnchor alignment)
        {
            Box(t.rectTransform,x,y,w,h);
            SummerHudPrint.Type(t,size,color,alignment);
        }
        private static void Quiet(RectTransform r, params string[] names)
        {
            foreach(var n in names)if(r.Find(n) is Transform el)el.gameObject.SetActive(false);
        }
        private void ArrangeSummerHeader()
        {
            if(summerHeader)return;
            summerHeader=true;
            var id=(RectTransform)dateText.transform.parent;
            id.anchoredPosition=new Vector2(18,-18);id.sizeDelta=new Vector2(166,94);
            SummerHudPrint.Press(id,"paper");Quiet(id,"Ribbon","Spine","PeriodBadge");
            var red=SummerHudPrint.Plate(id,"CalendarRedCap",0,0,166,31,"red");
            red.SetAsFirstSibling();
            foreach(int x in new[]{10,147})
            {
                var clip=SummerHudPrint.Plate(id,"Binder"+x,x,-5,9,14,"key");
                RectImage(clip,"Glint",3,2,3,6,new Color32(234,206,157,255));
            }
            skyEmblem=SummerHudPrint.Icon(id,"Daylight",21,37,23,23,"sun");
            summerClock=CampusJournalUi.Label(id,"Clock",52,33,99,31,"",22,SummerHudPrint.Ink,TextAnchor.MiddleCenter);
            Letters(summerClock,49,31,105,34,24,SummerHudPrint.Ink,TextAnchor.MiddleCenter);
            RectImage(id,"Perforation",13,65,140,1,new Color32(213,182,137,255));
            Letters(locationText,9,68,148,22,16,SummerHudPrint.Ink,TextAnchor.MiddleCenter);
            Letters(dateText,18,2,130,27,16,SummerHudPrint.Pale,TextAnchor.MiddleCenter);

            // The sticky note is a witnessed fact, not the opener: the red journal
            // below remains accessible even when there is no outstanding clue.
            var root=(RectTransform)transform;
            summerNote=Panel(root,"WitnessedNote",Vector2.one,Vector2.one,new Vector2(-21,-67),new Vector2(236,36));
            SummerHudPrint.Press(summerNote,"note");summerNote.GetComponent<Image>().raycastTarget=false;
            SummerHudPrint.Plate(summerNote,"Tape",100,-4,33,9,"tape");
            SummerHudPrint.Icon(summerNote,"Glint",9,10,13,15,"star");
            taskObjectiveText.rectTransform.SetParent(summerNote,false);
            Letters(taskObjectiveText,28,5,201,27,16,SummerHudPrint.Ink,TextAnchor.MiddleLeft);
            taskObjectiveText.fontStyle=FontStyle.Normal;
            taskKickerText.gameObject.SetActive(false);taskRemainingText.gameObject.SetActive(false);
            SetText(taskRemainingText,string.Empty);
            summerNote.gameObject.SetActive(false);

            ArrangeSummerStatus();ArrangeSummerControls(); ApplySummerInk();
        }

        private void RefreshSummerClock(GameSessionState state)
        {
            var label=SummerStory.TimeLabel(state);
            if(summerDateLabel==label)return;
            summerDateLabel=label;
            int split=label.LastIndexOf(' ');
            bool hasClock=split>=0 && split+6==label.Length && label[split+3]==':';
            SetText(dateText,hasClock?label.Substring(0,split):label);
            string clock=hasClock?label.Substring(split+1):"";
            SetText(summerClock,clock);summerClock.gameObject.SetActive(hasClock);skyEmblem.gameObject.SetActive(hasClock);
            if(hasClock)
            {
                int hour=(clock[0]-'0')*10+clock[1]-'0';
                skyEmblem.sprite=SummerHudPrint.IconSprite(SummerStory.IsWet(state.summerStory)?"cloud":hour>=19||hour<6?"moon":"sun");
            }
        }
        private void ApplySummerInk()
        {
            SummerHudPrint.Type(dateText,16,SummerHudPrint.Pale,TextAnchor.MiddleCenter);
            SummerHudPrint.Type(locationText,16,SummerHudPrint.Ink,TextAnchor.MiddleCenter);
            SummerHudPrint.Type(moneyText,18,SummerHudPrint.Ink,TextAnchor.MiddleLeft);
            SummerHudPrint.Type(energyValueText,16,SummerHudPrint.Ink,TextAnchor.MiddleCenter);
            SummerHudPrint.Type(faceLabelText,14,SummerHudPrint.Brick,TextAnchor.MiddleCenter);
            SummerHudPrint.Type(taskObjectiveText,16,SummerHudPrint.Ink,TextAnchor.MiddleLeft);
        }

        private void ArrangeSummerStatus()
        {
            var place=(RectTransform)moneyText.transform.parent;
            place.anchoredPosition=new Vector2(-18,-18);place.sizeDelta=new Vector2(261,40);
            SummerHudPrint.Press(place,"paper"); Quiet(place,"Coin","CoinRim","CoinInner");
            SummerHudPrint.Icon(place,"CoinPurse",11,7,25,25,"purse");
            Letters(moneyText,41,5,56,30,18,SummerHudPrint.Ink,TextAnchor.MiddleLeft);
            RectImage(place,"Divider",99,7,1,26,new Color32(181,147,115,255));
            energyValueText.rectTransform.SetParent(place,false);
            Letters(energyValueText,108,1,142,22,16,SummerHudPrint.Ink,TextAnchor.MiddleCenter);
            var track=(RectTransform)energyFill.transform.parent;track.SetParent(place,false);
            Box(track,111,25,137,8);track.GetComponent<Image>().color=new Color32(168,151,131,255);
            // Keep one continuous live fill. Thin divisions above it aid reading,
            // but each individual divider never adds stamina or quantises the value.
            Quiet(track,"Tick1","Tick2","Tick3");
            for (int i=1;i<5;i++)
                RectImage(track,"GaugeDivision"+i,Mathf.Round(137f*i/5f)-1,0,2,8,new Color32(255,242,209,255));
            var trackRim=SummerHudPrint.Plate(place,"GaugeRim",109,23,141,12,"key");trackRim.SetSiblingIndex(track.GetSiblingIndex());

            var badge=(RectTransform)energyCorner.transform;
            badge.anchoredPosition=new Vector2(18,18);badge.sizeDelta=new Vector2(187,91);
            SummerHudPrint.Press(badge,"paper");
            var bar=SummerHudPrint.Plate(badge,"CardHeader",0,0,187,24,"blue");
            var cardTitle=CampusJournalUi.Label(bar,"StudentIdTitle",9,0,115,24,"学生证",15,SummerHudPrint.Pale,TextAnchor.MiddleLeft);
            Letters(cardTitle,9,0,115,24,15,SummerHudPrint.Pale,TextAnchor.MiddleLeft);
            // Printed register lines are visual texture, not fake personal identifiers.
            RectImage(bar,"Register1",144,10,29,1,new Color32(186,204,211,255));
            RectImage(bar,"Register2",151,14,22,1,new Color32(146,168,191,255));
            var photo=(RectTransform)portraitImage.transform.parent; Box(photo,8,29,52,54);
            SummerHudPrint.Press(photo,"photo").enabled=true;
            portraitImage.rectTransform.offsetMin=new Vector2(2,2);portraitImage.rectTransform.offsetMax=new Vector2(-2,-2);
            studentName=CampusJournalUi.Label(badge,"StudentName",69,28,109,25,CampusWeekIdentity.NameOf(summerSession),18,SummerHudPrint.Ink,TextAnchor.MiddleLeft);
            Letters(studentName,69,28,109,25,18,SummerHudPrint.Ink,TextAnchor.MiddleLeft);
            RectImage(badge,"NameRule",70,55,106,1,new Color32(195,166,134,255));
            SummerHudPrint.Plate(badge,"MoodStamp",68,60,83,23,"seal");
            faceLabelText.transform.SetAsLastSibling();
            Letters(faceLabelText,70,59,79,25,14,SummerHudPrint.Brick,TextAnchor.MiddleCenter);
            warningRoot.anchoredPosition=new Vector2(18,115);
        }

        private void ArrangeSummerControls()
        {
            var root=(RectTransform)transform;
            var bag=Panel(root,"BackpackButton",Vector2.right,Vector2.right,Vector2.zero,Vector2.zero);
            backpackButton=CampusJournalUi.Button(bag);
            backpackButton.navigation=new Navigation{mode=Navigation.Mode.None};
            backpackButton.onClick.AddListener(OpenSummerBag);
            var bagText=CampusJournalUi.Label(bag,"Label",0,0,1,1,"书包",16,SummerHudPrint.Ink,TextAnchor.MiddleCenter);
            Shell(backpackButton,bagText,2,"Satchel","bag","书包");
            Shell(worldMapButton,worldMapButton.transform.Find("WorldMapLabel").GetComponent<Text>(),1,"FoldedMap","map","地图");
            Shell(taskButton,openJournalText,0,"Diary","book","手账");
        }
        private static void Shell(Button btn,Text caption,int index,string child,string glyph,string label)
        {
            var r=(RectTransform)btn.transform;r.anchorMin=r.anchorMax=r.pivot=Vector2.right;
            r.anchoredPosition=new Vector2(-18-index*75,18);r.sizeDelta=new Vector2(67,65);
            SummerHudPrint.BindButton(btn); SummerHudPrint.Icon(r,child,15,3,37,37,glyph);
            RectImage(r,"PrintRule",12,41,43,1,new Color32(214,191,153,255));
            caption.text=label; Letters(caption,3,42,61,21,16,SummerHudPrint.Ink,TextAnchor.MiddleCenter);
        }

        private void OpenSummerBag()
        {
            if (summerSession == null || GameplayInputGate.IsBlocked || SceneTransitionManager.HasActiveTransition
                || SummerWorldMap.IsOpen || AudioSettingsController.DisplayTransitionBlocked) return;
            var panel = InventoryPanelView.Ensure();
            if (!panel.CanOpen || panel.IsOpen) return;
            panel.OpenTab(summerSession, false, backpackButton);
            if (panel.IsOpen) Sfx.Ui.Open();
        }

        internal void ConfigureWorldMap(UnityAction open)
        {
            if (!worldMapButton || openWorldMap == open) return;
            if (openWorldMap != null) worldMapButton.onClick.RemoveListener(openWorldMap);
            openWorldMap = open;
            if (openWorldMap != null) worldMapButton.onClick.AddListener(openWorldMap);
            worldMapButton.gameObject.SetActive(openWorldMap != null);
        }

        private void RefreshSummerTab(string clue)
        {
            noteWanted=!string.IsNullOrEmpty(clue);
            SetText(taskObjectiveText,clue);
            if(summerNote && summerNote.gameObject.activeSelf!=(noteWanted&&!summerOverlayOpen))
                summerNote.gameObject.SetActive(noteWanted&&!summerOverlayOpen);
        }

        private void RefreshTaskCard(GameSessionState state)
        {
            if (taskObjectiveText == null || taskRemainingText == null)
            {
                return;
            }

            if (SummerHomeOpening.IsActive(state))
            {
                RefreshSummerTab(SummerStory.Glance(state));
                return;
            }

            if (TaskBoardService.SchoolStart(state))
            {
                var next = TaskBoardService.CampusNext(state, gameObject.scene.name);
                SetText(taskKickerText, "下一步");
                SetText(taskObjectiveText, HoldingExerciseBooks ? "帮忙收练习本" : next.goal);
                SetText(taskRemainingText, HoldingExerciseBooks ? "交到讲桌，也能放回原桌" : next.action);
                return;
            }
            SetText(taskKickerText,"下一步");
            if (CampusWeekV2.IsActive(state) && state.HasStoryFlag(CampusWeekV2.Prologue)
                && !CampusWeekV2.IsComplete(state) && CampusWeekV2.Moment(state) == TimePeriod.Morning)
            {
                if (classroomHeader)
                {
                    SetText(taskObjectiveText, HoldingExerciseBooks ? "讲台交本，原桌可放回"
                        : CampusWeekSocial.CanHelpAtDesk(state) ? "上课铃还没响"
                        : CampusWeekSocial.CanInviteAtDesk(state) ? "离上课还有一会儿"
                        : "点日程就能上课");
                    return;
                }
                bool examDue = CampusWeekV2.IsExamDue(state);
                SetText(taskObjectiveText, examDue ? (CampusEncounterRoute.Pilot(state) ? "主线 · 随堂小测" : "主线 · 参加课堂小测")
                    : CampusWeekV2.Day(state) == 1 ? "主线 · 到学校认识教室" : "主线 · 到学校上课");
                SetText(taskRemainingText, examDue && CampusEncounterRoute.Pilot(state) && gameObject.scene.name=="SchoolMapScene"
                    ? "点「随堂小测 · 不记分」" : CampusSchoolWalk.IsAnnex(state, gameObject.scene.name)
                    ? CampusSchoolWalk.WayToClass(gameObject.scene.name) : CampusMorningHint(gameObject.scene.name, examDue));
                return;
            }

            StageTaskProgress progress = TaskBoardService.DescribeStage(state);
            SetText(taskObjectiveText, "主线 · " + progress.Name);
            SetText(taskRemainingText, progress.NextStep);
        }

        private static string CampusMorningHint(string scene, bool examDue)
        {
            switch (scene)
            {
                case "HomeBedroomScene": return "卧室门按 E，先去客厅";
                case "HomeLivingRoomScene": return "客厅出口按 E，地图选学校";
                case "HomeKitchenScene":
                case "HomeStudyRoomScene": return "从房门回客厅，再出发";
                case CampusFrontGate.SceneName: return "向上走到门口，按 E 进教学楼";
                case "SchoolMapScene": return examDue ? "点「参加课堂小测」" : "点左上「日程 ›」上课";
                default: return "返阶段地图，选择「学校」";
            }
        }

        private void Update()
        {
            if (warningRoot != null && warningRoot.gameObject.activeSelf && Time.unscaledTime > warningHideAt)
            {
                warningRoot.gameObject.SetActive(false);
            }
        }

        // The summer event paper, journal, map and other modal sheets own all
        // four corners. Do not let input's one-frame dismissal guard hide the HUD.
        private void LateUpdate()
        {
            var conversation = MapEventChoiceView.Instance;
            bool covered = (conversation && conversation.IsOpen) || (Journal && Journal.IsOpen)
                || (summerHeader && (SummerWorldMap.IsOpen || GameplayInputGate.IsHeldByOthers(null)));
            if (energyCorner && energyCorner.activeSelf == covered)
                energyCorner.SetActive(!covered);
            if (!summerHeader) return;
            if (taskButton && taskButton.gameObject.activeSelf == covered)
                taskButton.gameObject.SetActive(!covered);
            if (backpackButton)
            {
                bool visible = !covered && !SceneTransitionManager.HasActiveTransition;
                if (backpackButton.gameObject.activeSelf != visible) backpackButton.gameObject.SetActive(visible);
                backpackButton.interactable = !GameplayInputGate.IsBlocked;
            }
            if (worldMapButton)
            {
                bool visible = openWorldMap != null && !covered;
                if (worldMapButton.gameObject.activeSelf != visible) worldMapButton.gameObject.SetActive(visible);
                worldMapButton.interactable = !GameplayInputGate.IsBlocked && !SceneTransitionManager.HasActiveTransition;
            }
            if (warningRoot)
            {
                bool show = !covered && !string.IsNullOrEmpty(activeWarning) && Time.unscaledTime <= warningHideAt;
                if (warningRoot.gameObject.activeSelf != show) warningRoot.gameObject.SetActive(show);
            }
            if(summerNote && summerNote.gameObject.activeSelf != (noteWanted&&!covered))
                summerNote.gameObject.SetActive(noteWanted&&!covered);
            if (covered != summerOverlayOpen)
            {
                summerOverlayOpen = covered;
                dateText.transform.parent.gameObject.SetActive(!covered);
                moneyText.transform.parent.gameObject.SetActive(!covered);
            }
        }

        private void Build(RectTransform root)
        {
            RectTransform identity = Panel(root, "IdentityPanel", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(Margin, -Margin), new Vector2(240f, 80f));
            // The time and the place belong to the same little timetable, not opposite corners.
            RectImage(identity, "Ribbon", 0f, 0f, 3f, 80f, Gold);
            RectImage(identity, "Spine", 62f, 10f, 1f, 60f, MapStudyInk.Pen);
            RectTransform badge = PrototypeUiKit.Place(identity, "PeriodBadge", 9f, 6f, 48f, 34f);
            periodBadgeText = Label(badge, "PeriodText", Vector2.zero, new Vector2(48f, 48f), "晨", TextAnchor.MiddleCenter);
            RectTransform badgeTextRect = periodBadgeText.rectTransform;
            badgeTextRect.anchorMin = Vector2.zero;
            badgeTextRect.anchorMax = Vector2.one;
            badgeTextRect.offsetMin = badgeTextRect.offsetMax = Vector2.zero;
            badgeTextRect.pivot = new Vector2(0.5f, 0.5f);

            locationText = Label(identity, "LocationText", new Vector2(5f, 39f), new Vector2(55f, 35f),
                "学校", TextAnchor.MiddleCenter);
            dateText = Label(identity, "DateText", new Vector2(72f, 12f), new Vector2(160f, 28f), "第 1 天 · 早晨", TextAnchor.MiddleLeft);
            // 行动标签与行动点挪到日期下方，避开左侧 48×48 的时段徽章。
            legacyActionLabel = Label(identity, "ActionLabel", new Vector2(72f, 50f), new Vector2(44f, 16f), "行动", TextAnchor.MiddleLeft);
            for (int i = 0; i < dotFills.Length; i++)
            {
                RectTransform dot = RectImage(identity, "Dot" + i, 122f + i * 26f, 50f, 16f, 16f, Ink);
                dotFills[i] = RectImage(dot, "Fill", 2f, 2f, 12f, 12f, Gold).GetComponent<Image>();
            }

            campusActionText = Label(identity, "CampusWeekActionText", new Vector2(72f, 46f), new Vector2(96f, 24f), string.Empty, TextAnchor.MiddleLeft);
            campusActionText.gameObject.SetActive(false);
            RectTransform schedule = PrototypeUiKit.Place(identity, "CampusWeekSchedule", 172f, 44f, 56f, 28f);
            campusScheduleButton = CampusJournalUi.Button(schedule, true);
            CampusJournalUi.Label(schedule, "Label", 0f, 0f, 56f, 28f, "日程 ›", LabelSize, Ink, TextAnchor.MiddleCenter);
            MapStudyInk.Style(campusScheduleButton, true, true);
            schedule.gameObject.SetActive(false);

            RectTransform place = Panel(root, "PlacePanel", Vector2.one, Vector2.one,
                new Vector2(-Margin, -Margin), new Vector2(112f, 36f));
            // A stepped bronze token, drawn on the same integer grid as the energy gauge.
            RectImage(place, "Coin", 13f, 11f, 10f, 14f, Gold);
            RectImage(place, "CoinRim", 11f, 13f, 14f, 10f, Gold);
            RectImage(place, "CoinInner", 16f, 16f, 4f, 4f, MapStudyInk.Dark);
            moneyText = Label(place, "MoneyText", new Vector2(30f, 4f), new Vector2(70f, 28f), "¥0", TextAnchor.MiddleRight);

            RectTransform worldMap = Panel(root, "WorldMapButton", Vector2.one, Vector2.one,
                new Vector2(-Margin - 120f, -12f), new Vector2(76f, 36f));
            worldMapButton = CampusJournalUi.Button(worldMap);
            worldMapButton.navigation = new Navigation { mode = Navigation.Mode.None };
            MapStudyInk.Style(worldMapButton, true);
            CampusJournalUi.Label(worldMap, "WorldMapLabel", 0f, 0f, 76f, 36f,
                "地图", DateSize, MapStudyInk.Paper, TextAnchor.MiddleCenter);
            worldMap.gameObject.SetActive(false);

            RectTransform task = Panel(root, "TaskCard", new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-Margin, -(Margin + 42f + 8f)), new Vector2(256f, 84f));
            taskButton = CampusJournalUi.Button(task);
            MapStudyInk.Style(taskButton, true);
            // 地图移动和 UI 导航共享方向键。便签通过指针打开，手账内仍可用键盘导航。
            taskButton.navigation = new Navigation { mode = Navigation.Mode.None };
            taskKickerText = Label(task, "TaskKicker", new Vector2(12f, 6f), new Vector2(160f, 18f), "下一步", TextAnchor.MiddleLeft);
            openJournalText = CampusJournalUi.Label(task, "OpenJournal", 172f, 6f, 70f, 18f,
                "手账 ›", SmallSize, MapStudyInk.Mint, TextAnchor.MiddleRight);
            taskObjectiveText = Label(task, "TaskObjective", new Vector2(12f, 27f), new Vector2(232f, 24f), "主线 · 当前阶段", TextAnchor.MiddleLeft);
            taskRemainingText = Label(task, "TaskRemaining", new Vector2(12f, 56f), new Vector2(232f, 18f), "剩余 0 次行动", TextAnchor.MiddleLeft);

            RectTransform energy = Panel(root, "EnergyPanel", Vector2.zero, Vector2.zero, new Vector2(Margin, Margin), new Vector2(224f, 52f));
            energyCorner = energy.gameObject;
            RectTransform portraitRect = RectImage(energy, "Portrait", 8f, 6f, 40f, 40f, Color.white);
            portraitRect.GetComponent<Image>().enabled = false;
            GameObject rawObject = new GameObject("PortraitFace", typeof(RectTransform), typeof(RawImage));
            RectTransform rawRect = rawObject.transform as RectTransform;
            rawRect.SetParent(portraitRect, false);
            rawRect.anchorMin = Vector2.zero;
            rawRect.anchorMax = Vector2.one;
            rawRect.offsetMin = rawRect.offsetMax = Vector2.zero;
            portraitImage = rawObject.GetComponent<RawImage>();
            portraitImage.raycastTarget = false;
            portraitImage.enabled = false;
            faceLabelText = Label(energy, "FaceLabel", new Vector2(56f, 6f), new Vector2(46f, 22f), "平静", TextAnchor.MiddleLeft);
            energyValueText = Label(energy, "EnergyValue", new Vector2(102f, 6f), new Vector2(110f, 22f), "精力 0", TextAnchor.MiddleRight);
            RectTransform track = RectImage(energy, "EnergyTrack", 56f, 34f, 156f, 4f, MapStudyInk.Pen);
            energyFill = RectImage(track, "EnergyFill", 0f, 0f, 0f, 4f, MapStudyInk.Mint).GetComponent<Image>();
            for (int i = 1; i < 4; i++)
                RectImage(track, "Tick" + i, 39f * i - 1f, 0f, 2f, 4f, MapStudyInk.Dark);

            warningRoot = Panel(root, "Warning", Vector2.zero, Vector2.zero, new Vector2(Margin, 84f), new Vector2(414f, 34f));
            RectImage(warningRoot, "WarningBorderLeft", 0f, 0f, 3f, 34f, Red);
            warningText = Label(warningRoot, "WarningText", new Vector2(10f, 4f), new Vector2(400f, 26f), string.Empty, TextAnchor.MiddleLeft);
            warningRoot.gameObject.SetActive(false);

        }

        private static string PeriodBadge(TimePeriod period)
        {
            switch (period)
            {
                case TimePeriod.Afternoon: return "午";
                case TimePeriod.Evening: return "夕";
                case TimePeriod.Night: return "夜";
                default: return "晨";
            }
        }

        private static FaceState ResolveFace(PlayerState player)
        {
            if (player == null)
            {
                return FaceState.Calm;
            }

            if (player.pressure >= 70)
            {
                return FaceState.Tense;
            }

            if (player.mood <= 30)
            {
                return FaceState.Low;
            }

            if (player.pressure >= 55 || player.mood <= 45)
            {
                return FaceState.Tired;
            }

            return FaceState.Calm;
        }

        private static string FaceLabel(FaceState state)
        {
            switch (state)
            {
                case FaceState.Tense: return "紧绷";
                case FaceState.Low: return "低落";
                case FaceState.Tired: return "疲惫";
                default: return "平静";
            }
        }

        private static string ResolveWarning(GameSessionState state, PlayerState player)
        {
            if (player == null)
            {
                return string.Empty;
            }

            if (CampusWeekV2.IsActive(state))
            {
                if (!state.HasStoryFlag(CampusWeekV2.Prologue) || CampusWeekV2.IsComplete(state))
                    return string.Empty;
                if (player.energy < 25)
                    return "有些累：练习类收益降低，压力会上升";
                if (player.pressure >= 60)
                    return CampusEncounterRoute.Pilot(state) ? "压力偏高" : "压力偏高：小测开始时专注会减少";
                return string.Empty;
            }

            if (player.pressure >= 70)
            {
                return "压力高：行动消耗 +1";
            }

            if (player.mood <= 30)
            {
                return "心情低：交谈收益 −1";
            }

            return string.Empty;
        }

        private static string ShortLocation(string locationName)
        {
            if (string.IsNullOrEmpty(locationName))
            {
                return "地图";
            }

            string name = locationName;
            int cut = name.IndexOf('｜');
            if (cut < 0)
            {
                cut = name.IndexOf('|');
            }
            if (cut > 0)
            {
                name = name.Substring(0, cut);
            }

            return name.Length > 10 ? name.Substring(0, 10) : name;
        }

        private static void ApplyLabel(Text text, int size, Color color)
        {
            if (text == null)
            {
                return;
            }

            CampusJournalUi.ApplyLabel(text, size, color);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
        }

        private static RectTransform Panel(RectTransform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            RectTransform rect = PrototypeUiKit.NewRect(parent, name);
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            Image image = PrototypeUiKit.Fill(rect, MapStudyInk.Glass, false);
            CampusJournalUi.ApplySurface(image, MapStudyInk.Glass);
            MapStudyInk.Seam(rect);
            return rect;
        }

        private static Text Label(RectTransform parent, string name, Vector2 position, Vector2 size, string value, TextAnchor alignment)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            RectTransform rect = go.transform as RectTransform;
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(position.x, -position.y);
            rect.sizeDelta = size;
            Text text = go.AddComponent<Text>();
            text.text = value;
            text.alignment = alignment;
            return text;
        }

        private static RectTransform RectImage(RectTransform parent, string name, float x, float y, float width, float height, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            RectTransform rect = go.transform as RectTransform;
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
            Image image = go.AddComponent<Image>();
            image.sprite = GameUiStyle.GetSolidSprite();
            image.color = color;
            image.raycastTarget = false;
            return rect;
        }

        private static void SetText(Text target, string value)
        {
            if (target != null)
            {
                target.text = value;
            }
        }

        private enum FaceState
        {
            Calm,
            Tired,
            Low,
            Tense
        }
    }
}
