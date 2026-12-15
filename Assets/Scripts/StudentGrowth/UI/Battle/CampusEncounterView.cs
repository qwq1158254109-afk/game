using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static StudentGrowth.PrototypeUiKit;
using Mark = StudentGrowth.CampusEncounterArt.Motif;

namespace StudentGrowth
{
    /// <summary>Hands, intent and two tangible stakes on the current map. Only the
    /// supplied encounter can spend energy, change a goal or produce an outcome.</summary>
    [DisallowMultipleComponent]
    public sealed class CampusEncounterView : MonoBehaviour
    {
        const int Slots = 6;
        static readonly Color Slate = Hex("#243E3C"), Jade = Hex("#34645B"), Chalk = Hex("#FFF4D3"),
            Rust = Hex("#9C4030"), Apricot = Hex("#FFCF77"), Mint = Hex("#BEE3CF");
        CampusEncounter encounter;
        CampusEncounterState state;
        CampusJournalModal modal;
        Action<CampusEncounterState> onClosed;
        Scene scene;
        int generation, lastActionFrame;
        struct VeilState
        {
            public CanvasGroup Group;
            public bool Created, Blocks, Interactable;
            public float Alpha;
        }
        readonly VeilState[] veils = new VeilState[4];
        static int lastVeilRelease = -1;
        int gapStart = 3;
        bool confirming, retired;
        RectTransform sheet, tray, confirmation, receipt, marker;
        Text title, round, intent, first, second, energy, preview, feedback, evidence, result;
        CampusEncounterArt firstArt, secondArt;
        CampusEncounterFocus end, exit, stay, withdraw, back, preferred, saved, marked;
        readonly CampusEncounterFocus[] cards = new CampusEncounterFocus[Slots];
        readonly CampusEncounterArt[] glyphs = new CampusEncounterArt[Slots];
        readonly Text[] names = new Text[Slots], costs = new Text[Slots], available = new Text[Slots];

        public static bool TryOpen(CampusEncounter encounter, Action<CampusEncounterState> onClosed, Button opener = null)
        {
            if (lastVeilRelease == Time.frameCount || encounter == null || onClosed == null || GameplayInputGate.IsHeldByOthers(null)
                || GameApplicationRuntime.BlocksGameplayNavigation || SceneTransitionManager.HasActiveTransition) return false;
            var snapshot = encounter.Snapshot();
            if (snapshot.Finished || snapshot.Hand.Count > Slots || string.IsNullOrEmpty(snapshot.SessionId)
                || snapshot.SessionId != GameApplicationRuntime.CurrentRuntimeSessionId
                || GameApplicationRuntime.Instance.Lifetime.Leaving) return false;
            var root = NewRect((RectTransform)MapEventChoiceView.Ensure().transform, "CampusEncounter");
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = root.offsetMax = Vector2.zero;
            var view = root.gameObject.AddComponent<CampusEncounterView>();
            view.encounter = encounter;
            view.state = snapshot;
            view.scene = SceneManager.GetActiveScene();
            view.onClosed = onClosed;
            view.lastActionFrame = Time.frameCount;
            view.Build(root);
            view.Render();
            // An authored map choice may have released its own modal this frame.
            // Do not bypass another owner, and never consume that same click.
            if (!GameplayInputGate.IsHeldByOthers(view.modal) && view.modal.TryOpen(view.preferred,opener,true))
            {
                view.StageClassroom();
                view.ArrangeHand();
                view.MarkFocus(view.preferred,true);
                return true;
            }
            root.gameObject.SetActive(false);
            Destroy(root.gameObject);
            return false;
        }

        bool Current => !retired && state != null && state.SessionId == GameApplicationRuntime.CurrentRuntimeSessionId
            && !GameApplicationRuntime.Instance.Lifetime.Leaving && !SceneTransitionManager.HasActiveTransition
            && SceneManager.GetActiveScene() == scene;

        void LateUpdate()
        {
            if (!Current) { Retire(false); return; }
            // A location or prompt fade may still be running under this modal.
            foreach (var veil in veils)
                if (veil.Group != null && veil.Group.alpha != 0f) veil.Group.alpha = 0f;
            if (GameApplicationRuntime.BlocksGameplayNavigation || GameplayInputGate.IsHeldByOthers(modal)) return;
            var events = EventSystem.current;
            if (events == null || events.alreadySelecting) return;
            var selected = events.currentSelectedGameObject;
            if (!selected || !selected.activeInHierarchy || !selected.transform.IsChildOf(preferred.transform.parent))
                preferred.Select();
        }

        // Only the four known exploration layers are veiled. Keep each authored
        // group intact, including its raycast flags; never add a duplicate.
        void StageClassroom()
        {
            var map = FindAnyObjectByType<FullscreenMapSceneController>();
            if (map == null || map.gameObject.scene != scene) return;
            Veil(0,map.hudView);
            Veil(1,map.promptView);
            Veil(2,map.locationToastView);
            Veil(3,map.timeActionHudView);
            if (map.player != null && Camera.main != null)
            {
                // Reserve two adjacent card slots around the actual actor, even
                // after loading a save with a different camera position.
                float x = Camera.main.WorldToViewportPoint(map.player.position).x;
                float width = ((RectTransform)transform).rect.width / Mathf.Max(.01f,sheet.localScale.x);
                gapStart = Mathf.Clamp(Mathf.RoundToInt(((x-.5f)*width+592f)/148f)-1,0,Slots);
            }
            float side = gapStart <= 3 ? 716 : 24;
            confirmation.anchoredPosition = new Vector2(side,-328);
            receipt.anchoredPosition = new Vector2(side,-350);
        }

        void Veil(int index, Component layer)
        {
            if (layer == null || layer.gameObject.scene != scene || layer.GetComponent<Canvas>() != null
                || transform.IsChildOf(layer.transform)) return;
            if (!layer.TryGetComponent<CanvasGroup>(out var group))
            {
                group = layer.gameObject.AddComponent<CanvasGroup>();
                if (group == null) return;
                veils[index] = new VeilState { Group = group, Created = true };
            }
            else
            {
                foreach (var existing in veils)
                    if (existing.Group == group) return;
                veils[index] = new VeilState { Group = group, Alpha = group.alpha,
                    Blocks = group.blocksRaycasts, Interactable = group.interactable };
            }
            group.alpha = 0f;
        }

        void ArrangeHand()
        {
            int count = state.Hand.Count;
            int left = Mathf.Clamp((count+1)/2, Mathf.Max(0,count+gapStart-Slots), gapStart);
            for (int i=0; i<count; i++)
            {
                int slot = i < left ? i : 8-count+i;
                ((RectTransform)cards[i].transform).anchoredPosition = new Vector2(7+148*slot,-190);
            }
        }

        void OnDisable()
        {
            for (int i=0; i<veils.Length; ++i)
            {
                var veil = veils[i];
                veils[i] = default;
                if (veil.Group == null) continue;
                if (veil.Created)
                {
                    // Destroy is deferred; don't lend the next modal a doomed group.
                    lastVeilRelease = Time.frameCount;
                    veil.Group.alpha = 1f;
                    Destroy(veil.Group);
                }
                else
                {
                    veil.Group.alpha = veil.Alpha;
                    veil.Group.blocksRaycasts = veil.Blocks;
                    veil.Group.interactable = veil.Interactable;
                }
            }
            retired = true;
            onClosed = null;
            if (modal != null)
            {
                modal.OnBackRequested = null;
                if (!enabled && gameObject.activeInHierarchy && modal.IsOpen) modal.Close();
            }
        }

        void Retire(bool deliver)
        {
            if (retired) return;
            var callback = deliver && Current && state.Finished ? onClosed : null;
            retired = true;
            modal.Close();
            Destroy(gameObject);
            callback?.Invoke(state);
        }

        bool Accept(int binding)
        {
            if (!this || binding != generation || !Current || !modal.IsOpen || lastActionFrame == Time.frameCount
                || GameApplicationRuntime.BlocksGameplayNavigation || GameplayInputGate.IsHeldByOthers(modal)) return false;
            lastActionFrame = Time.frameCount;
            return true;
        }

        void OnBack()
        {
            if (!Accept(generation)) return;
            if (state.Finished) Retire(true);
            else Confirm(!confirming);
        }

        void Confirm(bool open)
        {
            if (open) saved = EventSystem.current?.currentSelectedGameObject?.GetComponent<CampusEncounterFocus>();
            confirming = open;
            // The overlay owns all focus until a decision. Escape never closes and
            // reopens the modal, so the map cannot steal the same input.
            tray.gameObject.SetActive(!open);
            confirmation.gameObject.SetActive(open);
            preferred = open ? stay : saved != null && saved.isActiveAndEnabled && saved.transform.IsChildOf(tray) ? saved : end;
            preferred.Select();
            MarkFocus(preferred,true);
        }

        enum Command { Play, Pass, Leave }
        void Request(Command command, string instance = null)
        {
            var request = new BattleRequest(state.SessionId,state.BattleId,state.Revision,
                Guid.NewGuid().ToString("N"),instance);
            var response = command == Command.Play ? encounter.TryPlayCard(request)
                : command == Command.Pass ? encounter.TryEndTurn(request) : encounter.TryWithdraw(request);
            state = response.State;
            confirming = false;
            Render();
            if (!response.Accepted)
                feedback.text = response.Failure == BattleFailure.InsufficientEnergy
                    ? "这回合的行动点不够。" : "这次没有生效，已重新核对手牌。";
        }

        void Build(RectTransform root)
        {
            bool peer = state.Kind == CampusEncounterKind.Peer;
            sheet = Place(root,"Encounter_Field",0,0,1184,648);
            modal = CampusJournalModal.BuildAround(root,sheet);
            modal.OnBackRequested = OnBack;
            root.Find("Backdrop").GetComponent<Image>().color = new Color32(21,31,32,125);

            var header = Block(sheet,"IntentSlate",12,4,1160,80,Slate);
            Solid(header,"ChalkEdge",0,77,1160,3,Apricot);
            CampusEncounterArt.Place(header,"Pressure",12,8,64).Show(peer?Mark.Echo:Mark.Clock);
            title = Line(header,"Title",84,4,210,72,23,Chalk);
            Solid(header,"Divider",290,15,2,48,Jade);
            intent = Line(header,"Intent",306,4,710,70,22,Apricot);
            round = Line(header,"Turn",1018,3,132,72,20,Mint);
            var note = Block(sheet,"WhatChanged",166,88,852,48,PaperHi);
            feedback = Line(note,"Feedback",14,1,824,46,21,Ink);

            first = Goal(16,"First",out firstArt);
            second = Goal(842,"Second",out secondArt);
            tray = Place(sheet,"Hand",0,148,1184,500);
            var strip = Block(tray,"ReadBeforePlaying",352,0,480,124,Slate);
            energy = Line(strip,"Energy",4,0,166,48,22,Apricot);
            Solid(strip,"Divider",8,48,464,2,Jade);
            preview = Line(strip,"Preview",12,48,456,76,20,Chalk);
            var slip = Block(sheet,"EvidenceSlip",522,148,310,48,Jade);
            CampusEncounterArt.Place(slip,"Compared",4,0,48).Show(Mark.Compare);
            evidence = Line(slip,"Evidence",54,0,248,48,19,Chalk);
            for (int i=0;i<Slots;i++)
            {
                var card = cards[i] = Key(tray,"Empty"+i,0,190,134,166,PaperHi);
                var p = (RectTransform)card.transform;
                Solid(p,"Margin",5,5,124,4,Jade);
                Solid(p,"CostInk",6,9,34,34,Slate);
                costs[i] = Line(p,"Cost",6,8,34,36,21,Chalk);
                glyphs[i] = CampusEncounterArt.Place(p,"Method",36,22,72);
                names[i] = Line(p,"Name",3,94,128,36,20,Ink);
                available[i] = Line(p,"Availability",4,128,126,32,17,Jade);
            }
            end = ActionKey(tray,"End",760,408,194,72,"结束回合",Jade);
            exit = ActionKey(tray,"Exit",978,408,194,72,"先离开",WoodDark);
            Line(tray,"Controls",12,420,692,48,18,Chalk,"左右选牌    上下切换操作    回车确认    Esc 离开")
                .gameObject.AddComponent<Shadow>().effectDistance = new Vector2(2,-2);

            confirmation = Block(sheet,"ConfirmExit",716,328,444,212,PaperHi);
            Line(confirmation,"Question",12,8,420,60,25,Ink,"现在就离开吗？");
            Line(confirmation,"Note",10,60,424,64,18,WoodDark,"本次进展不保留，不占时段，可以重新尝试。");
            stay = ActionKey(confirmation,"Stay",16,136,198,58,"接着想办法",Jade);
            withdraw = ActionKey(confirmation,"Withdraw",230,136,198,58,"确定离开",Rust);
            stay.Connect(withdraw,withdraw,withdraw,withdraw);
            withdraw.Connect(stay,stay,stay,stay);
            receipt = Block(sheet,"Receipt",716,350,444,176,Slate);
            result = Line(receipt,"Result",12,4,420,86,24,Chalk);
            back = ActionKey(receipt,"Return",96,92,252,64,"回到教室",Jade);
            back.Connect(back,back,back,back);
            marker = NewRect(sheet,"Selected");
            marker.anchorMin = Vector2.zero;
            marker.anchorMax = Vector2.one;
            marker.offsetMin = -Vector2.one*5;
            marker.offsetMax = Vector2.one*5;
            AddOutline(marker,Apricot,4);
        }

        Text Goal(int x,string id,out CampusEncounterArt art)
        {
            var p = Block(sheet,id+"Prop",x,152,326,116,PaperHi);
            Solid(p,"Tape",109,-5,108,12,Apricot);
            art = CampusEncounterArt.Place(p,"Object",12,14,88);
            return Line(p,id,106,6,210,104,21,Ink);
        }

        static RectTransform Block(RectTransform parent,string id,int x,int y,int w,int h,Color color)
        {
            var rect = Place(parent,id,x,y,w,h);
            Solid(rect,"Shadow",4,5,w,h,new Color32(30,24,17,140));
            var face = Solid(rect,"Paper",0,0,w,h,color);
            AddOutline(face.rectTransform,Ink,2);
            return rect;
        }

        static Text Line(RectTransform parent,string id,int x,int y,int w,int h,int font,Color color,string value="")
        {
            var t = Label(parent,"Encounter_"+id,x,y,w,h,value,font,color,TextAnchor.MiddleCenter);
            t.supportRichText = false;
            return t;
        }

        CampusEncounterFocus Key(RectTransform p,string id,float x,float y,float w,float h,Color color)
        {
            var r = Place(p,"Encounter_"+id,x,y,w,h);
            var bg = Fill(r,color,true);
            AddOutline(r,Ink,2);
            var key = r.gameObject.AddComponent<CampusEncounterFocus>();
            key.targetGraphic = bg;
            key.transition = Selectable.Transition.None;
            key.Preview = MarkFocus;
            return key;
        }

        CampusEncounterFocus ActionKey(RectTransform p,string id,int x,int y,int w,int h,string label,Color color)
        {
            var key = Key(p,id,x,y,w,h,color);
            Line((RectTransform)key.transform,id+"Label",4,0,w-8,h,22,Chalk,label);
            return key;
        }

        void Render()
        {
            ++generation;
            bool peer = state.Kind == CampusEncounterKind.Peer;
            title.text = state.Title;
            round.text = state.Finished ? "已结束" : $"回合 {state.Turn} / {state.MaxTurns}";
            intent.text = state.Intent;
            feedback.text = state.Feedback;
            first.text = state.FirstGoal;
            second.text = state.SecondGoal;
            firstArt.Show(peer ? Mark.Note : Mark.Painting,state.FirstHeld,state.FirstLost);
            secondArt.Show(peer ? Mark.Bag : Mark.NameTags,state.SecondHeld,state.SecondLost);
            bool hasSlip = state.HasEvidence || state.HasDraft;
            evidence.transform.parent.gameObject.SetActive(hasSlip);
            energy.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, hasSlip ? 166 : 472);
            evidence.text = state.HasDraft ? "名签还没核对" : peer ? "两条记录已核实" : "两位作者已分清";
            tray.gameObject.SetActive(!state.Finished);
            confirmation.gameObject.SetActive(false);
            receipt.gameObject.SetActive(state.Finished);
            if (state.Finished)
            {
                result.text = state.Outcome switch
                {
                    CampusEncounterOutcome.Resolved => "两件事都赶上了。",
                    CampusEncounterOutcome.Partial => "保住了其中一件。",
                    CampusEncounterOutcome.Withdrew => "先回去，想好了再试。",
                    _ => "没赶上，还可以往下走。"
                };
                Bind(back,"",()=>Retire(true));
                preferred = back;
            }
            else
            {
                energy.text = $"行动点  {state.Energy}";
                int count = state.Hand.Count;
                preferred = end;
                for (int i=0; i<Slots; i++)
                {
                    var button = cards[i];
                    button.gameObject.SetActive(i<count);
                    if (i>=count) continue;
                    var card = state.Hand[i];
                    button.name = "Encounter_Card_" + card.Id;
                    names[i].text = card.Name;
                    costs[i].text = card.Cost.ToString();
                    available[i].text = card.Playable ? "可打出" : "暂不可用";
                    available[i].color = card.Playable ? Jade : WoodDark;
                    button.targetGraphic.color = card.Playable ? PaperHi : new Color32(202,191,171,255);
                    glyphs[i].Show(card.Id switch
                    {
                        "campus_first" => peer ? Mark.Note : Mark.Painting,
                        "campus_second" => peer ? Mark.Bag : Mark.NameTags,
                        "campus_compare" => Mark.Compare,
                        "campus_hold" => Mark.Hold,
                        "campus_check" => Mark.Check,
                        _ => Mark.Glass
                    });
                    button.Connect(i>0 ? cards[i-1] : exit, i<count-1 ? cards[i+1] : end, end,exit);
                    if (preferred == end && card.Playable) preferred = button;
                    Bind(button,$"《{card.Name}》  {card.Hint}",()=>
                    {
                        if (card.Playable) Request(Command.Play,card.InstanceId);
                        else MarkFocus(button,true);
                    });
                }
                ArrangeHand();
                var left = count>0 ? cards[count-1] : exit;
                var right = count>0 ? cards[0] : end;
                end.Connect(left,right,exit,exit);
                exit.Connect(left,right,end,end);
                Bind(end,state.Intent,()=>Request(Command.Pass));
                Bind(exit,"先看看是否离开。取消不会耗费行动点。",()=>Confirm(true));
                Bind(stay,"",()=>Confirm(false));
                Bind(withdraw,"",()=>Request(Command.Leave));
            }
            if (modal.IsOpen)
            {
                preferred.Select();
                MarkFocus(preferred,true);
            }
        }

        void Bind(CampusEncounterFocus button,string hint,Action action)
        {
            int stamp = generation;
            button.Generation = stamp;
            button.Hint = hint;
            button.onClick = new Button.ButtonClickedEvent();
            button.onClick.AddListener(()=>
            {
                if (button && button.isActiveAndEnabled && Accept(stamp)) action();
            });
        }

        void MarkFocus(CampusEncounterFocus key,bool enter)
        {
            if (retired || !modal.IsOpen || !marker) return;
            if (!enter)
            {
                if (key != marked) return;
                var current = EventSystem.current?.currentSelectedGameObject;
                key = current != null ? current.GetComponent<CampusEncounterFocus>() : null;
                if (key == null || !key.transform.IsChildOf(transform) || !key.isActiveAndEnabled) key = preferred;
            }
            marked = key;
            marker.SetParent(key.transform,false);
            marker.SetAsLastSibling();
            if (!confirming && !state.Finished) preview.text = key.Hint;
        }
    }
}
