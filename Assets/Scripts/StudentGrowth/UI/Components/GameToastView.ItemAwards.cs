using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace StudentGrowth
{
    // Item notices are separate from warning/info toasts. A gain must come from a committed award,
    // not a HUD refresh, scene load, item inspection, or a full-inventory comparison on Update.
    public sealed partial class GameToastView
    {
        sealed class Award
        {
            internal GameSessionState session;
            internal string run,key,name;
            internal bool story;
            internal int count;
            internal Sprite icon;
        }
        const float ItemIn=.15f,ItemHold=2f,ItemFade=.18f,SlideDistance=12f;
        const float GainHeight=49f, GainNameLeft=133f, GainGap=10f, GainRightPad=10f;
        const float GainRight=18f, GainBottom=97f, StackGap=6f;
        readonly List<Award> pendingItems=new List<Award>();
        sealed class GainLine
        {
            internal Award award;
            internal RectTransform paper;
            internal Image icon;
            internal CanvasGroup group;
            internal Canvas canvas;
            internal Text name,count;
            internal float age;
        }
        // Keep a separate fixed lane for each notice. A late arrival never nudges
        // another line over a shortcut, and a third distinct award waits its turn.
        readonly GainLine[] gainLines={new GainLine(),new GainLine()};
        int VisibleGainCount
        {
            get
            {
                int count=0;
                foreach(var l in gainLines) if(l.award!=null && l.paper && l.paper.gameObject.activeInHierarchy)count++;
                return count;
            }
        }

        internal static void StoryChanged(GameSessionState s,int before)
        {
            if(!Application.isPlaying || s==null || GameBootstrapper.RestoringSession!=null) return;
            int added=SummerPossessions.Mask(s) & ~before;
            if(added==0) return;
            foreach(var entry in SummerPossessions.Enumerate(added))
                Ensure().Enqueue(s,entry.Key,entry.Label,entry.Icon,entry.Count,true);
        }

        void Enqueue(GameSessionState s,string key,string name,Sprite icon,int amount,bool story)
        {
            if(amount<=0 || GameBootstrapper.RestoringSession!=null) return;
            var run=GameApplicationRuntime.CurrentRuntimeSessionId;
            bool Same(Award a) => a!=null && a.key==key && ReferenceEquals(a.session,s) && a.run==run && a.story==story;
            // A,B,A is one badge for A even while B is also visible. A story flag is
            // idempotent; only real stackable inventory acquisitions raise the quantity.
            foreach(var line in gainLines)
            {
                if(!Same(line.award)) continue;
                if(!story) line.award.count+=amount;
                line.age=Mathf.Min(line.age,ItemIn); // extend hold without jumping back right
                LayOutGainText(line,line.award);
                return;
            }
            foreach(var waiting in pendingItems)
            {
                if(!Same(waiting)) continue;
                if(!story) waiting.count+=amount;
                return;
            }
            pendingItems.Add(new Award{session=s,run=run,key=key,name=name,count=amount,icon=icon,story=story});
        }

        static bool Valid(Award a)
        {
            var live=GameBootstrapper.SharedSession;
            return a!=null && a.run==GameApplicationRuntime.CurrentRuntimeSessionId &&
                GameBootstrapper.RestoringSession==null && (a.session==null || live==null || ReferenceEquals(a.session,live)) &&
                (!a.story || SummerPossessions.Holds(a.session,a.key));
        }

        void LateUpdate()
        {
            UpdateStoryArrivalRows();
            if(gainLines[0].award==null && gainLines[1].award==null && pendingItems.Count==0)return;
            bool covered=GameplayInputGate.IsBlocked || SceneTransitionManager.HasActiveTransition ||
                (MapEventChoiceView.Instance && MapEventChoiceView.Instance.IsOpen) || SummerWorldMap.IsOpen;

            for(int i=0;i<gainLines.Length;i++)
            {
                var line=gainLines[i];
                if(line.award!=null && !Valid(line.award)) ClearGain(line);
                if(covered)
                {
                    if(line.paper && line.paper.gameObject.activeSelf)line.paper.gameObject.SetActive(false);
                    continue; // pause its timer under the modal, never steal input
                }
                while(line.award==null && pendingItems.Count>0)
                {
                    var next=pendingItems[0];pendingItems.RemoveAt(0);
                    if(!Valid(next))continue;
                    line.award=next;
                    if(!line.paper) BuildGain(line,i);
                    line.icon.sprite=next.icon;line.icon.enabled=next.icon!=null;
                    LayOutGainText(line,next);
                    line.age=0;
                }
                if(line.award==null)continue;
                if(!line.paper.gameObject.activeSelf)line.paper.gameObject.SetActive(true);
                float left=1f-Mathf.Clamp01(line.age/ItemIn);
                var canvas=line.canvas;
                float scale=canvas?Mathf.Max(.01f,canvas.scaleFactor):1f;
                // Integer physical-pixel shifts, not a scaled or filtered paper edge.
                float dx=Mathf.Round(SlideDistance*left*left*scale)/scale;
                var pos=new Vector2(-GainRight+dx,GainBottom+i*(GainHeight+StackGap));
                if(line.paper.anchoredPosition!=pos)line.paper.anchoredPosition=pos;
                line.group.alpha=Mathf.Clamp01((ItemIn+ItemHold+ItemFade-line.age)/ItemFade);
                line.age+=Time.unscaledDeltaTime;
                if(line.age>=ItemIn+ItemHold+ItemFade)ClearGain(line);
            }
            if(GameBootstrapper.RestoringSession!=null)pendingItems.Clear();
        }

        static void ClearGain(GainLine line)
        {line.award=null;if(line.paper)line.paper.gameObject.SetActive(false);}

        static void LayOutGainText(GainLine line,Award award)
        {
            var gainPaper=line.paper; var gainName=line.name; var gainCount=line.count;
            gainName.text=award.name;
            SummerHudPrint.SetFace(gainName,award.name);
            gainCount.text="×"+award.count;
            float countWidth=Mathf.Max(40f, Mathf.Ceil(gainCount.preferredWidth)+8f);
            float width=Mathf.Clamp(GainNameLeft+Mathf.Ceil(gainName.preferredWidth)+GainGap+countWidth+GainRightPad,268f,392f);
            gainPaper.sizeDelta=new Vector2(width,GainHeight);
            gainName.rectTransform.sizeDelta=new Vector2(width-GainNameLeft-GainGap-countWidth-GainRightPad,44f);
            gainCount.rectTransform.sizeDelta=new Vector2(countWidth,44f);
            gainCount.rectTransform.anchoredPosition=new Vector2(width-countWidth-GainRightPad,-2f);
        }

        void BuildGain(GainLine line,int index)
        {
            var gainPaper=PrototypeUiKit.NewRect(layer,"EarnedItemNotice");line.paper=gainPaper;
            gainPaper.anchorMin=gainPaper.anchorMax=gainPaper.pivot=Vector2.right;
            gainPaper.anchoredPosition=new Vector2(-GainRight,GainBottom+index*(GainHeight+StackGap));
            gainPaper.sizeDelta=new Vector2(268,GainHeight);
            var gainGroup=line.group=gainPaper.gameObject.AddComponent<CanvasGroup>();gainGroup.interactable=false;gainGroup.blocksRaycasts=false;line.canvas=GetComponent<Canvas>();
            void Surface(string name,int dx,int dy,Color32 fill,Color32 ink,Color32 light,Color32 foot)
            {
                var plate=PrototypeUiKit.NewRect(gainPaper,name);
                plate.anchorMin=Vector2.zero;plate.anchorMax=Vector2.one;
                plate.offsetMin=plate.offsetMax=new Vector2(dx,dy);
                var im=SummerHudPrint.Press(plate,"paper");
                im.raycastTarget=false;
                // The raster frame rebuilds its mesh using these inks, not Image.color.
                plate.GetComponent<SummerHudSteppedEdge>().Print(im.sprite,fill,ink,light,foot,false);
            }
            var shade=new Color32(61,37,28,192);
            Surface("BlockShadow",3,-3,shade,shade,shade,shade);
            Surface("Paper",0,0,new Color32(255,235,200,255),new Color32(68,44,32,255),
                new Color32(255,247,224,255),new Color32(223,174,109,255));
            var r=SummerHudPrint.Part(gainPaper,"ItemIcon",10,5,42,38);
            var gainIcon=line.icon=r.gameObject.AddComponent<Image>();gainIcon.raycastTarget=false;gainIcon.preserveAspect=true;
            // Two small printed gold diamonds separate the icon from the action.
            SummerHudPrint.Icon(gainPaper,"SparkLarge",49,10,14,14,"spark");
            SummerHudPrint.Icon(gainPaper,"SparkSmall",49,26,9,9,"spark");
            Text Caption(string objectName,string value,int x,int w,int size,Color color,TextAnchor align){
                var text=CampusJournalUi.Label(gainPaper,objectName,x,2,w,44,value,size,color,align);
                SummerHudPrint.Type(text,size,color,align);
                text.horizontalOverflow=HorizontalWrapMode.Wrap;text.raycastTarget=false;return text;
            }
            Caption("Header","获得",78,49,21,new Color32(48,32,27,255),TextAnchor.MiddleLeft);
            line.name=Caption("ItemName","",(int)GainNameLeft,85,21,new Color32(48,32,27,255),TextAnchor.MiddleLeft);
            line.count=Caption("Quantity","",220,40,21,new Color32(164,92,12,255),TextAnchor.MiddleRight);
        }
    }
}
