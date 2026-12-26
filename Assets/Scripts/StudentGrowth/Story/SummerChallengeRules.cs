using System;
using System.Collections.Generic;

namespace StudentGrowth
{
    /// <summary>Pure turn rules. The same options drive previews and checked commits.</summary>
    public static class SummerChallengeRules
    {
        public const int HandSize = 6;
        public const int FocusPerRound = 3;

        public static readonly IReadOnlyList<SummerMethod> Methods = Array.AsReadOnly(new[]
        {
            new SummerMethod("feature", "抓住特征", 2, "把认得出的地方描下来"),
            new SummerMethod("order", "理清顺序", 1, "沿来路描出转弯的一笔"),
            new SummerMethod("blue", "说清约定", 2, "说好在哪儿等对方"),
            new SummerMethod("clap", "彼此呼应", 1, "到了近处，一人拍一人回"),
            new SummerMethod("reverse", "换位想想", 1, "把纸转向另一头，再接一笔"),
            new SummerMethod("recheck", "再核一遍", 2, "看过错处，沿原笔校正"),
            new SummerMethod("trial", "反复试验", 1, "只改一处，马上再试", false),
            new SummerMethod("split", "拆解问题", 1, "分开两截，留住接点", false),
            new SummerMethod("team", "分工合作", 1, "和一起做过事的人各护一头", false)
        });

        public static SummerMethod Find(string id)
        {
            foreach (var method in Methods) if (method.Id == id) return method;
            return null;
        }

        public static bool Knows(SummerChallengeState s, string id)
        {
            var method = Find(id);
            return s != null && method != null && (method.Basic || s.learned?.Exists(m => m?.id == id) == true);
        }

        public static bool Learn(SummerChallengeState s, string id, string source)
        {
            if (s == null || Find(id) == null || Knows(s, id)) return false;
            if (s.learned == null) s.learned = new List<SummerMethodMemory>();
            s.learned.Add(new SummerMethodMemory { id = id, source = source ?? "" });
            return true;
        }

        public static bool ValidDeck(SummerChallengeState s, List<string> deck)
        {
            if (deck == null || deck.Count != HandSize) return false;
            for (int i = 0; i < deck.Count; i++)
                if (!Knows(s, deck[i]) || deck.IndexOf(deck[i]) != i) return false;
            return true;
        }

        // Backpacks can be repacked for a later scene. They never rewrite a table in progress.
        public static bool Equip(SummerChallengeState s, int slot, string id)
        {
            if (slot < 0 || slot >= HandSize || !Knows(s, id)) return false;
            if (s.equipped == null) s.equipped = new List<string>();
            if (s.equipped.Contains(id) || s.equipped.Count > HandSize) return false;
            while (s.equipped.Count <= slot) s.equipped.Add("");
            s.equipped[slot] = id;
            return true;
        }

        public static bool IsRain(string scenario) => scenario == "rain_team" || scenario == "rain";
        public static bool IsMap(string scenario) => scenario == "map" || scenario == "map_shop"
            || scenario == "map_gallery" || scenario == "map_noisy";
        public static SummerChallengeTable Table(SummerChallengeState s, string id)
        {
            if (s == null) return null;
            if (IsMap(id)) return s.map ?? (s.map = new SummerChallengeTable());
            if (id == "strips") return s.strips ?? (s.strips = new SummerChallengeTable());
            if (IsRain(id)) return s.rain ?? (s.rain = new SummerChallengeTable());
            return null;
        }

        public static bool TowerVisible(string scenario) => IsMap(scenario) && scenario != "map_gallery";
        public static bool ShopVisible(string scenario) => scenario == "map_shop";
        public static bool SharedBrick(string scenario) => IsMap(scenario) && scenario != "map_gallery";
        public static bool Audible(string scenario) => scenario == "map" || scenario == "map_gallery";

        public static string Preparation(SummerChallengeState s, string id)
        {
            var b = Table(s, id);
            if (b == null || b.closed) return "这一次已经结束了";
            if (b.round > 0)
                return b.scenario == id && ValidDeck(s, b.hand) ? "" : "纸上还是上次的走法，先别改动。";
            if (!ValidDeck(s, s.equipped)) return "有空位或不认识的办法，请先整理六格。";
            var cards = s.equipped;
            bool turn = cards.Contains("reverse") && cards.Contains("order");
            if (id == "strips")
                return turn || (cards.Contains("split") && cards.Contains("feature") &&
                    (cards.Contains("recheck") || cards.Contains("trial"))) ? "" : "换入「换位想想」和「理清顺序」就能从另一头试。";
            if (IsRain(id)) return "";
            if (!(cards.Contains("feature") && TowerVisible(id) || turn || cards.Contains("order") && ShopVisible(id)))
                return "没有能指路的一笔。试试带上换位和顺序。";
            if (!(SharedBrick(id) && cards.Contains("blue") || Audible(id) && cards.Contains("clap")))
                return SharedBrick(id) ? "先带上说清约定，约一处两人都知道的位置。" : "他不认识蓝砖，把彼此呼应带上吧。";
            return "";
        }

        public static bool Begin(SummerChallengeState s, string id)
        {
            var b = Table(s, id);
            if (b == null || b.round != 0 || Preparation(s, id) != "") return false;
            b.scenario = id;
            b.hand = new List<string>(s.equipped);
            b.round = 1;
            b.focus = FocusPerRound;
            b.feedback = id == "strips" ? "两截搭着。手指从头走到尾，别在中间走两回。" :
                IsRain(id) ? "雨水沿着长凳往两头淌。先伸手护住哪一样？" :
                "「我想自己找过去。你从我来的那头，指给我看看。」";
            return true;
        }

        public readonly struct Move
        {
            public readonly string Target, Caption;
            public readonly int Cost;
            internal Move(string target, string caption, int cost)
            {
                Target = target; Caption = caption; Cost = cost;
            }
        }

        public static bool Drawing(SummerChallengeTable b) => b != null && b.round > 0 &&
            !b.resolved && !b.exhausted && !b.closed;

        // A perspective change is offered only as a single atomic pair with the following stroke.
        public static List<Move> Moves(SummerChallengeTable b, string id, out string why)
        {
            var moves = new List<Move>(3);
            var card = Find(id);
            why = "";
            if (!Drawing(b) || NeedsGuide(b) || card == null || b.hand?.Contains(id) != true) why = "不在这一局里";
            else if (b.used == null || b.used.Contains(id)) why = "已用过";
            else if (b.focus < card.Cost) why = "笔点不够";
            else if (id == "reverse" && (!b.hand.Contains("order") || b.used.Contains("order")
                || b.focus < card.Cost + Find("order").Cost)) why = "须接顺序，共 2 点";
            else if (IsMap(b.scenario)) MapMoves(b, card, moves, out why);
            else if (b.scenario == "strips") StripMoves(b, card, moves, out why);
            else if (id == "team" && b.scenario == "rain_team")
                moves.Add(new Move("both", "她点头了，各护一头", card.Cost));
            else why = "顾不上这一招";
            return moves;
        }

        private static void MapMoves(SummerChallengeTable b, SummerMethod m, List<Move> options, out string why)
        {
            why = "";
            switch (m.Id)
            {
                case "feature":
                    options.Add(new Move("tower", "描水塔", m.Cost));
                    options.Add(new Move("shop", "描店招", m.Cost));
                    break;
                case "order":
                    options.Add(new Move("arrow", "从我这头画", m.Cost));
                    break;
                case "reverse":
                    options.Add(new Move("arrow", "转向他，接顺序", m.Cost + Find("order").Cost));
                    break;
                case "blue":
                    if (!SharedBrick(b.scenario)) why = "他不认得蓝砖";
                    else options.Add(new Move("blue", b.meeting == "clap" ? "说好改等蓝砖" : "点头，圈蓝砖", m.Cost));
                    break;
                case "clap":
                    if (!Audible(b.scenario)) why = "卸货声太响";
                    else options.Add(new Move("clap", b.meeting == "blue" ? "说好改为拍手" : "点头，约拍手", m.Cost));
                    break;
                case "trial":
                case "recheck":
                    if (b.wrongLandmark && !string.IsNullOrEmpty(b.landmark))
                    {
                        if (b.landmark != "tower" && (m.Id == "trial" || TowerVisible(b.scenario)))
                            options.Add(new Move("tower", "改画水塔", m.Cost));
                        if (b.landmark != "shop" && (m.Id == "trial" || ShopVisible(b.scenario)))
                            options.Add(new Move("shop", "改画店招", m.Cost));
                    }
                    if (b.wrongArrow && !string.IsNullOrEmpty(b.arrow))
                        options.Add(new Move("arrow", "反转箭头", m.Cost));
                    if (options.Count == 0) why = b.wrongLandmark ? "这里看不见地标" : "要先指到错处";
                    break;
                default: why = "没有合适的对象"; break;
            }
        }

        private static void StripMoves(SummerChallengeTable b, SummerMethod m, List<Move> options, out string why)
        {
            why = "";
            switch (m.Id)
            {
                case "split": options.Add(new Move("split", "分开，留接点", m.Cost)); break;
                case "feature":
                    if (!b.separated) why = "先分开两段";
                    else options.Add(new Move("match", "对齐两道刻痕", m.Cost));
                    break;
                case "reverse": options.Add(new Move("edge", "沿外沿反描", m.Cost + Find("order").Cost)); break;
                case "order": options.Add(new Move("trace", "照两段各描一次", m.Cost)); break;
                case "trial":
                case "recheck":
                    if (!b.redrawn || !b.matched) why = "先对齐，看重线";
                    else
                    {
                        options.Add(new Move("seam", "从接点起笔", m.Cost));
                        if (m.Id == "trial") options.Add(new Move("gap", "再往前挪一截", m.Cost));
                    }
                    break;
                default: why = "纸条上用不到"; break;
            }
        }

        public static bool Preview(SummerChallengeTable b, string id)
        {
            if (Moves(b, id, out _).Count == 0) return false;
            b.pending = id;
            return true;
        }

        public static void Decline(SummerChallengeTable b)
        {
            if (b == null) return;
            if (b.pending == "clap" && b.meeting == "blue") b.feedback = "「那还是在蓝砖等吧。」原来的圈还在。";
            if (b.pending == "blue" && b.meeting == "clap") b.feedback = "「还是拍手吧。」刚才的暗号没改。";
            b.pending = "";
        }

        // Basic methods are known from the start, but get no history until first real use.
        // Refuse to mint a learned card by accepting a forged record of a skill.
        internal static void Practise(SummerChallengeState s, string id, string where)
        {
            if (!Knows(s, id) || !(IsMap(where) || IsRain(where) || where == "strips" ||
                where == "sunday_bench" || where == "photo_outline")) return;
            var list = s.learned ?? (s.learned = new List<SummerMethodMemory>());
            var m = list.Find(x => x?.id == id);
            if (m == null)
            {
                m = new SummerMethodMemory { id = id, source = "" };
                list.Add(m);
            }
            if (IsMap(where)) m.usedOnMap = true;
            else if (where == "strips") m.usedOnStrips = true;
            else if (where == "photo_outline") m.usedOnPhoto = true;
            else m.usedInRain = true;
        }

        public static bool Apply(SummerChallengeState s, SummerChallengeTable b, string target)
        {
            if (b == null || b != Table(s, b.scenario) || !ValidDeck(s, b.hand) || string.IsNullOrEmpty(b.pending)) return false;
            string id = b.pending;
            var move = Moves(b, id, out _).Find(m => m.Target == target);
            if (move.Cost <= 0) return false;
            b.pending = "";
            b.focus -= move.Cost;
            b.used.Add(id);
            Practise(s, id, b.scenario);
            if (id == "reverse")
            {
                b.used.Add("order");
                Practise(s, "order", b.scenario);
            }
            if (IsMap(b.scenario)) Draw(b, target, id);
            else if (b.scenario == "strips") Trace(b, target);
            else { b.rainSaved = target; b.resolved = true; }
            return true;
        }

        private static void Draw(SummerChallengeTable b, string target, string id)
        {
            switch (target)
            {
                case "tower":
                case "shop":
                    b.landmark = target;
                    b.feedback = target == "tower" ? "「高高的那个，是水塔吧？」" : "在拐角旁画一块小卖部的招牌。";
                    break;
                case "arrow":
                    b.arrow = id == "order" ? "self" : "other";
                    b.feedback = b.arrow == "other" ? "他把纸转回来，沿自己的来路走了一遍。" : "沿我走来的路，画了一个拐弯。";
                    break;
                case "blue":
                case "clap":
                    if (b.meeting == "blue") b.crossedBlue = true;
                    b.meeting = target;
                    b.feedback = target == "blue" ? "「我知道在哪儿等了，可我怎么到？」" : "「那就墙这头拍两下，另一头应一声。怎么拐呢？」";
                    break;
            }
            if (b.focus == 0 || id == "trial" || id == "recheck" ||
                (!string.IsNullOrEmpty(b.meeting) && HasInk(b))) TestWalk(b);
        }

        private static bool HasInk(SummerChallengeTable b) => !string.IsNullOrEmpty(b.arrow) || !string.IsNullOrEmpty(b.landmark);

        private static void TestWalk(SummerChallengeTable b)
        {
            b.wrongLandmark = b.landmark == "tower" && !TowerVisible(b.scenario)
                || b.landmark == "shop" && !ShopVisible(b.scenario);
            b.wrongArrow = b.arrow == "self" && !ShopVisible(b.scenario);
            if (b.wrongArrow || b.wrongLandmark)
            {
                b.feedback = b.wrongArrow ? "「这箭头让我往回走了。」" : "";
                if (b.wrongLandmark) b.feedback += b.landmark == "tower" ? "「长廊顶把塔挡住啦。」" : "「我这头只能看见店的后墙。」";
                return;
            }
            if (!HasInk(b)) { b.feedback = "「到了我知道。可是，走到岔口往哪儿拐？」"; return; }
            if (string.IsNullOrEmpty(b.meeting)) { b.feedback = "指尖绕过墙，停在空地边：「那你呢？你在哪儿等我？」"; return; }
            if (!string.IsNullOrEmpty(b.arrow) && !string.IsNullOrEmpty(b.landmark))
            {
                b.feedback = "「都能走！把哪一笔描到岔口那一格？」另一笔折进纸边。";
                return;
            }
            Seal(b, string.IsNullOrEmpty(b.arrow) ? b.landmark : "arrow");
        }

        public static bool NeedsGuide(SummerChallengeTable b) => Drawing(b) && IsMap(b.scenario)
            && !string.IsNullOrEmpty(b.arrow) && !string.IsNullOrEmpty(b.landmark) &&
            !b.wrongArrow && !b.wrongLandmark && !string.IsNullOrEmpty(b.meeting);

        public static bool Seal(SummerChallengeTable b, string guide)
        {
            if (!Drawing(b) || b.wrongArrow || b.wrongLandmark || string.IsNullOrEmpty(guide) ||
                (b.meeting != "blue" && b.meeting != "clap")) return false;
            if (guide == "arrow")
            {
                if (b.arrow != "other" && !(b.arrow == "self" && ShopVisible(b.scenario))) return false;
            }
            else if (guide != b.landmark || !(guide == "tower" && TowerVisible(b.scenario) || guide == "shop" && ShopVisible(b.scenario))) return false;
            b.guide = guide;
            b.resolved = true;
            b.feedback = "他用指尖走到了空地。图还在你手里，递给他才带得走。";
            return true;
        }

        public static bool CanCross(SummerChallengeTable b) => Drawing(b) && !b.erasedOnce &&
            (b.wrongArrow || b.wrongLandmark);

        public static bool Cross(SummerChallengeTable b, string target)
        {
            if (!CanCross(b)) return false;
            if (target == "arrow" && b.wrongArrow) { b.arrow = ""; b.crossedArrow = true; }
            else if (target == "landmark" && b.wrongLandmark) { b.landmark = ""; b.crossedLandmark = true; }
            else return false;
            b.erasedOnce = true;
            b.pending = "";
            TestWalk(b);
            return true;
        }

        private static void Trace(SummerChallengeTable b, string target)
        {
            if (target == "split") { b.separated = true; b.feedback = "把两截分开，搭过的地方各留一道小记号。"; return; }
            if (target == "match") b.matched = true;
            b.trace = target;
            b.redrawn = target == "match" || target == "trace" || target == "gap";
            if (!b.redrawn)
            {
                b.resolved = true;
                b.feedback = target == "edge" ? "从另一头沿外边走回来，指尖经过接缝一次。" : "第二段从接点接上。这回没断，也没走回头路。";
            }
            else b.feedback = target == "gap" ? "两条描线中间空了一截。只动第二段起笔，再对一下。" : "手指在搭着的一截来回走了两遍。";
        }

        public static bool Next(SummerChallengeTable b)
        {
            if (!Drawing(b) || IsRain(b.scenario) || b.focus == FocusPerRound || NeedsGuide(b)) return false;
            b.pending = "";
            if (IsMap(b.scenario)) TestWalk(b);
            if (b.resolved) return true;
            if (b.round == 1) { b.round = 2; b.focus = FocusPerRound; }
            else b.exhausted = true;
            return true;
        }

        // An arrow remembers the approach, a landmark depends on what can actually be seen.
        // Trying a different approach on the desk does not give the paper to another person.
        public static bool CanRead(SummerChallengeTable b, string approach)
        {
            if (b == null || !b.resolved || !IsMap(b.scenario) || !IsMap(approach)) return false;
            switch (b.guide)
            {
                case "tower": return TowerVisible(approach);
                case "shop": return ShopVisible(approach);
                case "arrow": return ShopVisible(approach) == ShopVisible(b.scenario);
                default: return false;
            }
        }

        public static bool HandOver(SummerChallengeTable b)
        {
            if (b == null || !IsMap(b.scenario) || !b.resolved || b.given || b.closed ||
                !CanRead(b, b.scenario) || b.meeting != "blue" && b.meeting != "clap") return false;
            b.given = b.closed = true;
            return true;
        }

        // A pickup is a different promise, not a successful map. Never infer the meeting here.
        public static bool Pickup(SummerChallengeTable b, string scenario)
        {
            if (!IsMap(scenario) || b == null || b.closed || b.given || b.round > 0 && b.scenario != scenario) return false;
            b.scenario = scenario;
            b.crossedBlue |= b.meeting == "blue";
            b.meeting = "pickup";
            b.guide = "";
            b.resolved = false;
            b.pending = "";
            b.closed = true;
            return true;
        }

        public static bool SaveByHand(SummerChallengeTable b, string what, string unstarted = null)
        {
            if (b == null || b.closed || b.resolved || (what != "comic" && what != "package")) return false;
            if (b.round == 0 && IsRain(unstarted)) b.scenario = unstarted;
            else if (!Drawing(b) || !IsRain(b.scenario)) return false;
            b.rainSaved = what;
            b.pending = "";
            b.resolved = true;
            return true;
        }
    }
}
