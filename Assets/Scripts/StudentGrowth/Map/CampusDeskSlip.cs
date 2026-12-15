using System;
using UnityEngine;
using UnityEngine.UI;

namespace StudentGrowth
{
    /// <summary>Keep the classroom and the two tables visible. Single-action choices,
    /// not a second event screen. Uses the existing focus, Escape and input gate.</summary>
    internal static class CampusDeskSlip
    {
        internal static void Open(Sprite detail, string heading, string line,
            params (string id,string caption,Action action)[] options)
        {
            var host = MapEventChoiceView.Ensure();
            var root = PrototypeUiKit.NewRect((RectTransform)host.transform, "WindowDeskChoice");
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = root.offsetMax = Vector2.zero;
            var modal = CampusJournalModal.Build(root,"DeskSlip",new Vector2(752,166),true);
            modal.Closed += () => UnityEngine.Object.Destroy(root.gameObject);
            root.Find("Backdrop").GetComponent<Image>().color = new Color32(41,24,12,46);
            var card = modal.Sheet;
            card.anchorMin = card.anchorMax = new Vector2(.5f,0);
            card.pivot = new Vector2(.5f,0);
            card.anchoredPosition = new Vector2(0,26);
            PrototypeUiKit.Solid(card,"Thread",4,4,5,158,new Color32(165,77,50,255));
            var clip = PrototypeUiKit.Place(card,"ActualProp",24,14,84,72);
            var image = clip.gameObject.AddComponent<Image>();
            image.sprite = detail;
            image.preserveAspect = true;
            image.raycastTarget = false;
            CampusJournalUi.Label(card,"Speaker",116,12,608,30,heading,18,CampusJournalUi.Ink,TextAnchor.MiddleLeft)
                .fontStyle = FontStyle.Bold;
            CampusJournalUi.Label(card,"Line",116,39,622,54,line,19,CampusJournalUi.Ink,TextAnchor.MiddleLeft)
                .horizontalOverflow = HorizontalWrapMode.Wrap;
            PrototypeUiKit.Solid(card,"Rule",24,94,704,1,CampusJournalUi.Divider);
            int frame = Time.frameCount;
            float width = (704 - 10*(options.Length-1)) / (float) options.Length;
            var buttons = new Button[options.Length];
            for (int i = 0; i < options.Length; i++)
            {
                var choice = options[i];
                buttons[i] = CampusJournalUi.Button(card,"Desk_"+choice.id,24+i*(width+10),106,width,44,choice.caption,()=>
                {
                    if (!modal || !modal.IsOpen || frame == Time.frameCount || GameplayInputGate.IsHeldByOthers(modal))
                        return;
                    modal.Close();
                    choice.action?.Invoke();
                }, i == 0);
            }
            for (int i=0; i<buttons.Length; i++)
            {
                var prev = buttons[(i+buttons.Length-1)%buttons.Length];
                var next = buttons[(i+1)%buttons.Length];
                buttons[i].navigation = new Navigation { mode = Navigation.Mode.Explicit,
                    selectOnLeft=prev,selectOnUp=prev,selectOnRight=next,selectOnDown=next };
            }
            if (!modal.TryOpen(buttons[0],null)) UnityEngine.Object.Destroy(root.gameObject);
        }
    }
}
