using System;
using System.Collections.Generic;

namespace StudentGrowth
{
    // Two live opportunities. No student is an opponent; the counter is a departing witness
    // or a gust scattering the name tags before a spring classroom exhibit.
    internal struct CampusSituation
    {
        public CampusEncounterKind Kind;
        public CampusEncounterOutcome Outcome;
        public bool First, Second, LostFirst, LostSecond, FirstEarlier;
        public bool Looked, Evidence, Compared, Held, Draft;
        public string Feedback;
        public bool Peer => Kind==CampusEncounterKind.Peer;
    }

    internal static class CampusEncounterRules
    {
        private const string Look="campus_look", Check="campus_check", Hold="campus_hold";
        private const string First="campus_first", Second="campus_second", Compare="campus_compare";

        internal static BattleDefinition Definition(CampusEncounterKind kind,bool learned)
        {
            bool peer=kind==CampusEncounterKind.Peer;
            var none=Array.Empty<BattleEffect>();
            BattleCardDefinition Card(string id,string text,int cost=1)
                => new BattleCardDefinition(id,text,cost,CardTargetType.None,none,exhaust:id==Compare,retain:true);
            var cards=new List<BattleCardDefinition>
            {
                Card(Look,"重看"),Card(Check,"再确认"),Card(Hold,peer?"叫住同学":"夹住名签"),
                Card(First,peer?"澄清传话":"挂上主画",2),Card(Second,peer?"听她说完":"配上名签",2)
            };
            if(learned) cards.Add(Card(Compare,"对照"));
            var intents=new[]{
                new BattleIntentDefinition(peer?"pass":"blank",peer?"话要传开了":"窗边起风了",1,none),
                new BattleIntentDefinition(peer?"leave":"bell",peer?"要去集合了":"展示开始",2,none)
            };
            // This deck is ephemeral: no changes to the player's permanent library, slots or practice deck.
            // No progress effects; the encounter alone decides completion from real actions.
            return new BattleDefinition(peer?"campus_peer":"campus_quiz",peer?"借书单上的误会":CampusEncounterRoute.ShowcaseLabel,
                false,BattleRulesVersion.Unified,cards.Count,1,2,3,cards.Count,
                BattleIntentMode.ByTurn,cards,intents,intents[1],none);
        }

        internal static CampusSituation Start(CampusEncounterKind kind,bool preparedByAhe=false)
        {
            bool prepared=kind==CampusEncounterKind.Quiz && preparedByAhe;
            return new CampusSituation
            {
                Kind=kind, Looked=prepared,
                Feedback=kind==CampusEncounterKind.Peer?
                    "有人说阿禾没还书。她捏着一张还书条，想开口。":prepared?
                    "阿禾抄好了两张画的名字，夹在画背。你可以直接用「再确认」。":
                    "《窗外的春天》就要开场了！主画还卷着，两张小画的名签混在一起。"
            };
        }

        internal static string Goal(CampusSituation p,bool first)
        {
            if(first)
            {
                if(p.Peer) return p.First?"传话已纠正":p.LostFirst?"传话已带走":p.Held?"传话的同学在等":"传话还没说清";
                return p.First?"主画挂好了":p.LostFirst?"主画没挂上":"主画还卷着";
            }
            if(p.Peer) return p.Second?"听完阿禾的话":p.LostSecond?"阿禾去集合了":"阿禾在等你开口";
            return p.Second?"两张名签贴好了":p.LostSecond?"没赶上贴名签":p.Draft?"名签还没核对":"两张名签混在一起";
        }

        internal static string Intent(CampusSituation p,int turn)
        {
            if(p.Outcome!=CampusEncounterOutcome.Active) return p.Outcome==CampusEncounterOutcome.Withdrew?
                "本次未结算，不占时段，可以重新尝试。":p.Peer?"集合了，两个人各自回到队伍里。":"展示开始，大家围到了黑板前。";

            if(turn==2)
            {
                if(p.Peer&&p.First&&!p.Held) return "阿禾正要走。先叫住她，这轮还能听完。";
                return p.Peer?"这轮结束就要集合，来不及的事下次再说。":"这轮结束就开场，没核对的名签不能贴。";
            }
            if(p.Peer)
            {
                if(p.First) return "传话停下了。下轮阿禾要走，得先叫住她。";
                if(p.Held) return "同学答应等一下，下轮还有机会澄清。";
                return "这轮结束，同学会把听来的话带走。";
            }
            if(p.Second||p.Evidence) return "名字已分清，下一轮结束就开场。";
            if(p.Held) return "夹子压住了名签，下轮核对就能贴好。";
            if(p.Draft) return "风要吹走名签了，夹住名签，或重看画背。";
            if(p.Looked) return "记住了画背的名字，下轮能接着核对。";
            return "风会吹走名签。先「重看」画背，就能找回名字。";
        }

        internal static CampusEncounterCard Preview(CampusSituation p,BattleSnapshot s,CardInstance card)
        {
            bool ok=true;
            string hint;
            switch(card.DefinitionId)
            {
                case Look:
                    ok=!p.Looked&&!p.Evidence&&EvidenceUseful(p);
                    hint=ok?(p.Peer?"重新看借书单，接着可用再确认。":"看画背的签名，下一轮仍可再确认。"):"现在不需要重看。";
                    break;
                case Check:
                    ok=p.Looked&&!p.Evidence&&EvidenceUseful(p);
                    hint=ok?(p.Peer?"核实两条记录，才能纠正传话。":p.Draft?"核实作者，贴好备下的名签。":"核实作者，接着就能贴名签。"):
                        p.Evidence?"已经分清了。":"需要先重看，且机会还在。";
                    break;
                case Compare:
                    ok=!p.Evidence&&EvidenceUseful(p);
                    hint=ok?(p.Peer?"一眼认出两本书，立即可以澄清。":p.Draft?"认出两张画，立刻贴好备下的名签。":"像整理书架时一样，直接认出两张画的作者。"):
                        "已经分清，或机会已经过去。";
                    break;
                case Hold:
                    if(p.Peer)
                    {
                        ok=s.Turn==1?!p.First:p.First&&!p.Second;
                        hint=ok?(s.Turn==1?"叫传话的同学等到下轮。":"叫住阿禾，这轮能听她说完。"):"现在不用叫人。";
                    }
                    else
                    {
                        ok=s.Turn==1&&p.Draft&&!p.Evidence;
                        hint=ok?"压住备好的名签，下轮核对后贴好。":"第一轮先配上名签，没核对时才需要夹子。";
                    }
                    break;
                case First:
                    ok=!p.First&&!p.LostFirst&&(!p.Peer||p.Evidence);
                    hint=p.First?"已经办好了。":p.LostFirst?"同学已经走了。":!p.Peer?"展开画卷，把主画挂到黑板上。":
                        p.Evidence?"让同学知道登记的不是同一本书。":"先分清借书单上的两条记录。";
                    break;
                case Second:
                    ok=!p.Second&&!p.LostSecond&&!p.Draft;
                    if(p.Peer)
                    {
                        if(s.Turn==2&&p.First&&!p.Held) ok=false;
                        hint=ok?"听完她的解释，但不会自动纠正传话。":p.Second?"已经听完了。":"要先叫住阿禾。";
                    }
                    else
                    {
                        if(s.Turn==2&&!p.Evidence) ok=false;
                        hint=p.Second?"名签已经贴好了。":p.LostSecond?"名签已经吹走了。":p.Draft?"先核对备好的名签。":
                            p.Evidence?"把名签贴在对应的小画旁。":s.Turn==1?"先配好名签，还要夹住或核对。":"先核实作者再贴。";
                    }
                    break;
                default: ok=false; hint="这张牌不属于当前事件。"; break;
            }
            if(ok&&s.Energy<card.Cost){ ok=false; hint="行动点不足。"+hint; }
            return new CampusEncounterCard(card,hint,ok);
        }

        private static bool EvidenceUseful(CampusSituation p) => p.Peer?!p.First&&!p.LostFirst:!p.Second&&!p.LostSecond;

        internal static void Play(ref CampusSituation p,int turn,string id)
        {
            switch(id)
            {
                case Look:
                    p.Looked=true;
                    p.Feedback=p.Peer?"两本书封面一样，借书单上却分了两行。":"两张画背后各留了个小记号，翻过名签确认一下。";
                    break;
                case Compare:
                case Check:
                    p.Compared=id==Compare; p.Evidence=true;
                    p.Feedback=p.Peer?"阿禾还的是上册。没还的那行，写的是下册。":"花枝背面是星，嫩芽背面是月，正好和名签对应。";
                    if(p.Draft){ p.Draft=false; p.Second=true; p.Feedback="两张小画都找到了作者，名签贴好了。"; }
                    break;
                case Hold:
                    p.Held=true;
                    p.Feedback=p.Peer?(turn==1?"同学停下来，等你把书单看清。":"阿禾把脚收回来，等你听她说。"):"木夹咔哒一声，名签不怕风吹了。";
                    break;
                case First:
                    p.FirstEarlier=!p.Second; p.First=true;
                    p.Feedback=p.Peer?"同学把那句“阿禾没还书”咽了回去。":"画卷在黑板上摊开，大家认出了窗外的树。";
                    break;
                case Second:
                    if(!p.Peer&&!p.Evidence){ p.Draft=true; p.Feedback="名签放到画边了。风掀起纸角，还得夹住或核对。"; }
                    else { p.Second=true; p.Feedback=p.Peer?"阿禾摊开纸条。原来她早上就还了上册。":"两张名签贴好了，画画的人凑过来看。"; }
                    break;
                default: throw new InvalidOperationException("Unknown encounter card.");
            }
            if(p.First&&p.Second) Finish(ref p);
        }

        internal static void End(ref CampusSituation p,int turn)
        {
            if(turn==2){ Finish(ref p);return; }
            if(p.Peer)
            {
                p.LostFirst=!p.First&&!p.Held;
                p.Feedback=p.LostFirst?"同学去排队了。传出去的话，今天拦不住了。":
                    p.First?"这边说清了，阿禾却要去集合了。":"同学还在等，能赶在集合前说明白。";
            }
            else if(!p.Second&&!p.Evidence&&!p.Held)
            {
                p.LostSecond=!p.Looked;
                p.Feedback=p.LostSecond?"风把名签吹走了。来不及找了，先顾主画吧。":
                    p.Draft?"名签飞了。好在看过签名，核实后还能重配。":"还记得画背的签名，再确认一下就能贴。";
                p.Draft=false;
            }
            else p.Feedback=p.Draft?"夹子压住了名签，核对后就能贴好。":"开场前还来得及做一件事。";
            p.Held=false;
            if((p.First||p.LostFirst)&&(p.Second||p.LostSecond)) Finish(ref p);
        }

        private static void Finish(ref CampusSituation p)
        {
            p.LostFirst=!p.First; p.LostSecond=!p.Second; p.Draft=false;
            if(p.First&&p.Second)
            {
                p.Outcome=CampusEncounterOutcome.Resolved;
                p.Feedback=p.Peer?(p.FirstEarlier?"传话止住了。你回过头，阿禾才把纸条摊开。":"阿禾拿出还书条。你们赶在集合前说清了。"):
                    (p.FirstEarlier?"主画先挂起来了。最后一张名签贴好，铃声刚响。":"名签各就各位。你一松手，主画正好展开。");
            }
            else if(p.First||p.Second)
            {
                p.Outcome=CampusEncounterOutcome.Partial;
                p.Feedback=p.Peer?(p.First?"传话止住了，没来得及听阿禾说完。":"阿禾说完了。传出去的话，还得找机会澄清。"):
                    (p.First?"主画挂好了，有人趴在小画前找自己的名字。":"两张小画留下了名字。主画还卷在桌边。");
            }
            else
            {
                p.Outcome=CampusEncounterOutcome.Missed;
                p.Feedback=p.Peer?"大家都去集合了，下次遇见还能再开口。":"铃响了。大家把画平铺在桌上，围成一圈看。";
            }
        }

        internal static void Withdraw(ref CampusSituation p)
        {
            p.Outcome=CampusEncounterOutcome.Withdrew; p.Feedback="已退出本次尝试，未写入结果。";
        }
    }
}
