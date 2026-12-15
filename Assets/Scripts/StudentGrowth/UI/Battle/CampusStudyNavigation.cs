using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace StudentGrowth
{
    // The existing UI input module handles arrows and submit. Do not poll physical keys
    // or replay a click: one submit must produce exactly one controller request.
    internal sealed class CampusStudyNavigation
    {
        readonly RectTransform content;
        readonly Text preview;
        readonly Button initial;
        readonly RectTransform frame;
        GameObject selected;
        BattleCardView hovered;
        BattleCardView focused;

        public CampusStudyNavigation(RectTransform root, Button end, List<BattleCardView> cards,
            List<Button> clips, Text previewLabel)
        {
            content = root;
            preview = previewLabel;
            var recovery = root.Find("Header/BattleSaveRetry")?.GetComponent<Button>();
            initial = end;
            if (cards.Count > 0)
            {
                var keys = cards.Select(c => c.GetComponent<Button>()).ToArray();
                for (int i = 0; i < cards.Count; i++)
                {
                    int left = (i + keys.Length - 1) % keys.Length;
                    int right = (i + 1) % keys.Length;
                    Connect(keys[i], keys[left], keys[right], clips.Count > 0 ? clips[i] : end, end);
                    if (clips.Count > 0) Connect(clips[i], clips[left], clips[right], end, keys[i]);
                    cards[i].OnCardHovered += OnHover;
                    cards[i].OnCardUnhovered += OnLeave;
                }
                if (clips.Count > 0)
                    initial = cards[0].InstancePreview.State.ClippedInstanceId == null ? clips[0] : end;
                else
                    initial = cards.FirstOrDefault(c => c.Playable)?.GetComponent<Button>() ?? end;
                Connect(end, keys[keys.Length - 1], keys[0], recovery, clips.Count > 0 ? clips[0] : keys[0]);
            }
            else Connect(end, null, null, recovery, recovery);
            if (recovery != null) Connect(recovery, null, null, end, end);
            frame = PrototypeUiKit.NewRect(content, "StudyFocus");
            PrototypeUiKit.AddOutline(frame, PrototypeUiKit.Hex("#FFD583"), 4);
            frame.gameObject.SetActive(false);
        }

        static void Connect(Button from, Button left, Button right, Button up, Button down)
        {
            from.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = left,
                selectOnRight = right, selectOnUp = up, selectOnDown = down };
        }

        public void RefreshFocus()
        {
            var events = EventSystem.current;
            if (initial == null || events == null || events.alreadySelecting) return;
            var current = events.currentSelectedGameObject;
            if (current == null || !current.activeInHierarchy || !current.transform.IsChildOf(content))
            {
                current = initial.gameObject;
                events.SetSelectedGameObject(current);
            }
            if (selected == current) return;
            selected = current;
            frame.SetParent(current.transform, false);
            frame.anchorMin = Vector2.zero;
            frame.anchorMax = Vector2.one;
            frame.offsetMin = -Vector2.one * 5;
            frame.offsetMax = Vector2.one * 5;
            frame.gameObject.SetActive(true);
            current.TryGetComponent(out focused);
            if (hovered == null) Show(focused);
        }

        void OnHover(BattleCardView card)
        {
            hovered = card;
            Show(card);
        }

        void OnLeave(BattleCardView card)
        {
            if (hovered != card) return;
            hovered = null;
            Show(focused);
        }

        void Show(BattleCardView card)
        {
            if (preview == null) return;
            if (card == null)
            {
                preview.text = "左右选牌 · 上下切换操作 · 回车确认";
                return;
            }
            var binding = card.InstancePreview;
            if (binding.State.Turn == 1 && binding.State.ClippedInstanceId == card.InstanceId)
            {
                preview.text = $"《{card.CardName}》已夹到第二页。要现在出，请先解除夹牌。";
                return;
            }
            string note = binding.Playable ? "本次" : "行动点不足 · 牌效";
            preview.text = $"《{card.CardName}》费用 {card.Cost}    {note}：{binding.Summary}";
        }
    }
}
