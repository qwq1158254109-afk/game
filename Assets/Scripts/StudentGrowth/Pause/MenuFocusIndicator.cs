using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
namespace StudentGrowth
{
    public sealed class MenuFocusIndicator : MonoBehaviour, ISelectHandler, IDeselectHandler
    {
        // 默认值就是暂停菜单现有按钮的尺寸（76 高、28 号、3px 金边）；
        // 主菜单 54/36 高的按钮在构建时改这几个字段，不改其它界面的行为。
        public int indicatorFontSize = 28;
        public float indicatorWidth = 38f;
        public float indicatorHeight = 76f;
        public float indicatorX = 14f;
        public float outlineDistance = 3f;

        private Outline outline;
        private Text indicator;
        private void Awake()
        {
            outline=gameObject.AddComponent<Outline>(); outline.effectColor=new Color(1,.82f,.4f); outline.effectDistance=new Vector2(outlineDistance,outlineDistance); outline.enabled=false;
            indicator=MenuUi.Label((RectTransform)transform,GetComponentInChildren<Text>().font,indicatorX,0,indicatorWidth,indicatorHeight,indicatorFontSize); indicator.text="›"; indicator.gameObject.SetActive(false);
        }
        public void OnSelect(BaseEventData e) { if(outline!=null)outline.enabled=true; if(indicator!=null)indicator.gameObject.SetActive(true); }
        public void OnDeselect(BaseEventData e) { if(outline!=null)outline.enabled=false; if(indicator!=null)indicator.gameObject.SetActive(false); }
    }
}
