using System;
using UnityEngine;
using UnityEngine.UI;
namespace StudentGrowth
{
    public sealed class MainMenuView : MonoBehaviour
    {
        public event Action StartRequested,ContinueRequested,LoadRequested,SettingsRequested,QuitRequested;
        [SerializeField] private Button continueButton, startButton;
        [SerializeField] private Text summary,version;
        [SerializeField] private CanvasGroup controls;
        [SerializeField] private Button loadButton,settingsButton,quitButton;
        private void Awake()
        {
            if(startButton==null) return;
            startButton.onClick.AddListener(()=>StartRequested?.Invoke()); continueButton.onClick.AddListener(()=>ContinueRequested?.Invoke());
            loadButton.onClick.AddListener(()=>LoadRequested?.Invoke()); settingsButton.onClick.AddListener(()=>SettingsRequested?.Invoke()); quitButton.onClick.AddListener(()=>QuitRequested?.Invoke());
        }
        public void SetInteractive(bool value) { controls.interactable=value; controls.blocksRaycasts=value; }
        public void SetSummary(SaveSlotSummary latest,string notice,MenuTextService text)
        {
            continueButton.gameObject.SetActive(latest!=null);
            summary.text=latest==null ? notice ?? "从自己的房间出发，书写新的成长故事。" : text.Slot(latest)+(string.IsNullOrEmpty(notice) ? "" : "\n"+notice);
            version.text="v"+Application.version+"    ·    方向键 / Tab 选择    Enter 确认    Esc 返回";
            if(controls.interactable) (latest==null ? startButton : continueButton).Select();
        }
        public static MainMenuView Create(Font font,Texture2D background)
        {
            var root=new GameObject("MainMenuView",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            root.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
            var scaler=root.GetComponent<CanvasScaler>(); scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution=new Vector2(1920,1080); scaler.matchWidthOrHeight=.5f;
            root.AddComponent<SettingsCanvasFitView>();
            var view=root.AddComponent<MainMenuView>(); var rect=(RectTransform)root.transform;
            var back=MenuUi.Panel("RoomBackground",rect,new Color(.12f,.16f,.17f));
            if(background!=null) { var art=new GameObject("StaticRoom",typeof(RectTransform),typeof(RawImage)); art.transform.SetParent(back,false); var image=art.GetComponent<RawImage>(); image.texture=background; image.color=Color.white; var fit=art.AddComponent<AspectRatioFitter>(); fit.aspectMode=AspectRatioFitter.AspectMode.EnvelopeParent; fit.aspectRatio=(float)background.width/background.height; }
            var panel=MenuUi.Panel("MenuControls",rect,Color.clear); view.controls=panel.gameObject.AddComponent<CanvasGroup>();
            var shade=MenuUi.Panel("ReadingBackdrop",panel,new Color(.231f,.165f,.118f,.94f)); MenuUi.Place(shade,0,0,700,1080);

            // 纸标题卡：原型「木底 + 纸面板 + 金内框 + 折角」。
            var card=MenuUi.Panel("TitleCard",panel,new Color(.910f,.863f,.753f,1f)); MenuUi.Place(card,104,120,620,250);
            var cardBorder=MenuUi.Panel("CardBorder",card,new Color(.788f,.651f,.420f,1f));
            cardBorder.offsetMin=new Vector2(4,4); cardBorder.offsetMax=new Vector2(-4,-4);
            var cardInner=MenuUi.Panel("CardInner",card,new Color(.910f,.863f,.753f,1f));
            cardInner.offsetMin=new Vector2(5,5); cardInner.offsetMax=new Vector2(-5,-5);
            var fold=MenuUi.Panel("Fold",card,new Color(.612f,.482f,.306f,1f)); MenuUi.Place(fold,604,0,16,16);
            var kicker=MenuUi.Label(card,font,28,16,540,24,16); kicker.text="2D PIXEL / STUDENT LIFE"; kicker.alignment=TextAnchor.MiddleLeft; kicker.color=new Color(.612f,.482f,.306f);
            var title=MenuUi.Label(card,font,28,48,556,72,48); title.text="学生成长物语"; title.alignment=TextAnchor.MiddleLeft; title.color=new Color(.165f,.110f,.071f);
            var rule=MenuUi.Panel("TitleRule",card,new Color(.788f,.651f,.420f,1f)); MenuUi.Place(rule,28,132,556,2);
            var subtitle=MenuUi.Label(card,font,28,146,556,32,16); subtitle.text="学生成长 · 地图探索 · 卡牌挑战"; subtitle.alignment=TextAnchor.MiddleLeft; subtitle.color=new Color(.231f,.165f,.118f);

            view.summary=MenuUi.Label(panel,font,104,850,620,100,16); view.summary.alignment=TextAnchor.UpperLeft; view.summary.color=new Color(.949f,.910f,.824f); view.summary.text="正在检查存档…";
            view.continueButton=Make(panel,font,430,"继续游戏",()=>view.ContinueRequested?.Invoke());
            view.startButton=Make(panel,font,514,"开始游戏",()=>view.StartRequested?.Invoke());
            view.loadButton=Make(panel,font,598,"读取存档",()=>view.LoadRequested?.Invoke());
            view.settingsButton=Make(panel,font,682,"设置",()=>view.SettingsRequested?.Invoke());
            view.quitButton=Make(panel,font,766,"退出游戏",()=>view.QuitRequested?.Invoke());
            view.version=MenuUi.Label(panel,font,104,1010,1720,36,16); view.version.alignment=TextAnchor.MiddleLeft; view.version.color=new Color(.612f,.482f,.306f);
            root.AddComponent<MainMenuController>(); return view;
        }
        private static Button Make(RectTransform parent,Font font,float y,string text,Action click)
        {
            var b=MenuUi.Button(parent,font,104,y,420,68,click); b.GetComponentInChildren<Text>().text=text;
            b.GetComponentInChildren<Text>().fontSize=24;
            b.GetComponentInChildren<Text>().color=new Color(.949f,.910f,.824f);
            b.GetComponent<Image>().color=new Color(.478f,.353f,.227f);
            var colors=b.colors; colors.highlightedColor=new Color(.612f,.482f,.306f); colors.selectedColor=colors.highlightedColor; colors.pressedColor=new Color(.353f,.255f,.157f); colors.normalColor=new Color(.478f,.353f,.227f); colors.disabledColor=new Color(.42f,.39f,.35f,.72f); b.colors=colors;
            b.gameObject.AddComponent<MenuFocusIndicator>(); return b;
        }
    }
}
