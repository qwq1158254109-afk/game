#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Boss 数值推演工具：BattleEngine（Unified 规则）的 Python 模型。

这不是游戏引擎。它按下面两个文件里与正式 Boss 相关的规则重写，用来在把数值
填进 Unity 资产之前先算一遍；最终数值以 Unity 的 EditMode 测试为准。

    Assets/Scripts/StudentGrowth/Battle/BattleEngine.cs
    Assets/Scripts/StudentGrowth/Battle/BattleCompiler.cs

已建模的规则：
  - 每回合能量、抽牌数、手牌上限、回合上限（最后一回合结束回合时仍未达标即失败）
  - 卡牌效果：推进、格挡、抽牌、消耗
  - 学习牌的推进受「专注」「分心」修正，格挡受「防御削弱」修正
  - 意图效果：伤害、分心、防御削弱、等待；分心与防御削弱在敌方行动后的下一个玩家回合生效
  - 开场效果：推进、抽牌、能量（对应被动道具，例如幸运笔的 Boss 开局 +10 进度）
  - 推进倍率（规则 2C）：学习牌的推进随主导属性变化，默认每点 +2%，下限 0.5 倍、上限 2 倍，四舍五入取整

未建模的规则：
  - 长期属性效果（精力、压力的战后回写），以及保留、虚无关键字

两种出牌策略：
  - greedy：本回合能取胜就直接取胜；有生命危险时先格挡保命；否则在能量内打出推进最大的牌组合
  - random：把本回合手牌随机排序，按顺序把出得起的牌全部打出

用法：
  python Tools/boss_balance_sim.py                       # 运行内置场景表
  python Tools/boss_balance_sim.py --target 60 --turns 3 --intent 1:dist7500x1,2:dmg5,3:wait
  python Tools/boss_balance_sim.py --help                # 查看全部参数
"""

import argparse
import itertools
import random

FOCUS = "focus"
DISTRACTION = "distraction"
WEAKDEFENSE = "weakdefense"

REFERENCE_STAT = 35
DEFAULT_PER_POINT_BP = 200
FLOOR_BP = 5000
CAP_BP = 20000
SEED = 20261125
PLAYER_HP = 60
LUCKY_PEN = (("progress", 10),)


class Card:
    def __init__(self, card_id, cost, progress=0, block=0, study=False, subject=None, exhaust=False, draw=0):
        self.card_id = card_id
        self.cost = cost
        self.base_progress = progress
        self.base_block = block
        self.study = study
        self.subject = subject
        self.exhaust = exhaust
        self.draw = draw


def starter_deck():
    """起始牌组。数值取自 pool_starter.asset 引用的 6 张卡资产。"""
    return [
        Card("card_study_class_focus", 1, progress=6, study=True, subject="avg"),
        Card("card_study_math_practice", 1, progress=8, study=True, subject="math"),
        Card("card_study_mock_exam", 2, progress=18, study=True, subject="avg"),
        Card("card_study_wrong_book", 1, progress=10, study=True, subject="avg"),
        Card("card_study_english_words", 1, progress=7, study=True, subject="english"),
        Card("card_rest_good_sleep", 1, block=5),
    ]


class Boss:
    def __init__(self, target, turns, energy=3, hand=5, hand_limit=10, intents=None, fallback=None):
        self.target = target
        self.turns = turns
        self.energy = energy
        self.hand = hand
        self.hand_limit = hand_limit
        self.intents = intents or {}
        self.fallback = fallback if fallback is not None else (("dmg", 6),)

    def intent_for(self, turn):
        return self.intents.get(turn, self.fallback)


def parse_intent(spec):
    """把 '1:dmg5,2:dist7500x1,3:wait' 解析成 {回合: (效果, ...)}。"""
    intents = {}
    for part in spec.split(","):
        part = part.strip()
        if not part:
            continue
        turn, body = part.split(":")
        if body.startswith("dmg"):
            effects = (("dmg", int(body[3:])),)
        elif body.startswith("dist"):
            value, duration = body[4:].split("x")
            effects = ((DISTRACTION, int(value), int(duration)),)
        elif body.startswith("weak"):
            value, duration = body[4:].split("x")
            effects = ((WEAKDEFENSE, int(value), int(duration)),)
        elif body == "wait":
            effects = ()
        else:
            raise ValueError("无法识别的意图写法: " + body)
        intents[int(turn)] = effects
    return intents


def stat_value(stats, subject):
    if subject == "avg":
        return (stats["chinese"] + stats["math"] + stats["english"]) // 3
    return stats[subject]


def scale_bp(stat, per_point_bp):
    if per_point_bp <= 0:
        return 10000
    value = 10000 + (stat - REFERENCE_STAT) * per_point_bp
    return max(FLOOR_BP, min(CAP_BP, value))


def prepare_deck(deck, stats, per_point_bp):
    """按规则 2C 预先算好每张牌本场的推进值；返回 (卡, 推进) 实例的列表。倍率结算采用四舍五入。"""
    prepared = []
    for card in deck:
        progress = card.base_progress
        if card.study and progress > 0:
            progress = (progress * scale_bp(stat_value(stats, card.subject), per_point_bp) + 5000) // 10000
        prepared.append((card, progress))
    return prepared


def active_intensity(statuses, kind, fallback, turn):
    status = statuses.get(kind)
    if status and status[1] <= turn <= status[2]:
        return status[0]
    return fallback


def best_progress(hand, energy, distraction_bp, weak_bp, need_block=-1):
    """在能量内选牌：先满足保命所需的格挡，再让推进最大。返回 (推进, 格挡, 卡名元组)。"""
    values = []
    blocks = []
    for card, progress in hand:
        value = progress
        if card.study and value >= 0:
            value = value * distraction_bp // 10000
        values.append(value)
        blocks.append(card.base_block * weak_bp // 10000)

    best = None
    count = len(hand)
    for mask in range(1 << count):
        cost = 0
        progress = 0
        shield = 0
        names = []
        for i in range(count):
            if mask >> i & 1:
                cost += hand[i][0].cost
                progress += values[i]
                shield += blocks[i]
                names.append(hand[i][0].card_id)
        if cost > energy:
            continue
        if need_block >= 0 and shield < need_block:
            continue
        key = (progress, shield)
        if best is None or key > best[0]:
            best = (key, (progress, shield, tuple(sorted(names))))
    return best[1] if best else None


def take_cards(hand, names):
    """按卡名从手牌里取出实例；返回取出的实例列表。"""
    wanted = list(names)
    taken = []
    for instance in list(hand):
        if instance[0].card_id in wanted:
            wanted.remove(instance[0].card_id)
            taken.append(instance)
    return taken


def run_once(prepared, boss, policy, opening, rng, cache):
    draw_pile = list(prepared)
    rng.shuffle(draw_pile)
    hand = []
    discard = []
    hp = PLAYER_HP
    block = 0
    progress = 0
    turn = 1
    energy = boss.energy
    statuses = {}

    def draw_cards(count):
        nonlocal draw_pile, discard
        for _ in range(count):
            if boss.hand_limit and len(hand) >= boss.hand_limit:
                break
            if not draw_pile:
                if not discard:
                    break
                draw_pile = discard
                discard = []
                rng.shuffle(draw_pile)
            hand.append(draw_pile.pop(0))

    # Unified 规则：先抽初始手牌，再结算开场效果。
    draw_cards(boss.hand)
    for effect in opening:
        if effect[0] == "progress":
            progress += effect[1]
        elif effect[0] == "draw":
            draw_cards(effect[1])
        elif effect[0] == "energy":
            energy += effect[1]
    if progress >= boss.target:
        return "win", 0

    while True:
        intent = boss.intent_for(turn)
        incoming = sum(effect[1] for effect in intent if effect[0] == "dmg")
        distraction_bp = active_intensity(statuses, DISTRACTION, 10000, turn)
        weak_bp = active_intensity(statuses, WEAKDEFENSE, 10000, turn)

        if policy == "greedy":
            key = (tuple(sorted(card.card_id for card, _ in hand)), energy, distraction_bp, weak_bp)
            if key not in cache:
                cache[key] = best_progress(hand, energy, distraction_bp, weak_bp)
            win_now = cache[key]
            chosen = win_now
            if win_now is None or progress + win_now[0] < boss.target:
                threat = incoming - block
                if hp <= max(0, threat):
                    need_block = threat - hp + 1
                    safe = best_progress(hand, energy, distraction_bp, weak_bp, need_block)
                    if safe is not None:
                        chosen = safe
            to_play = take_cards(hand, chosen[2]) if chosen else []
        else:
            to_play = list(hand)
            rng.shuffle(to_play)

        remaining = energy
        for card, value in to_play:
            if card.cost > remaining or (card, value) not in hand:
                continue
            remaining -= card.cost
            hand.remove((card, value))
            amount = value
            if card.study and amount >= 0:
                amount = amount * distraction_bp // 10000
            progress = min(boss.target, progress + amount)
            if card.base_block > 0:
                block += card.base_block * weak_bp // 10000
            if card.draw > 0:
                draw_cards(card.draw)
            if not card.exhaust:
                discard.append((card, value))
            if progress >= boss.target:
                return "win", turn

        # 结束回合：最后一回合仍未达标即回合耗尽。
        if turn >= boss.turns:
            return "turn_limit", turn
        discard.extend(hand)
        hand = []
        for kind in [k for k in statuses if k != FOCUS and statuses[k][2] <= turn]:
            del statuses[kind]
        for effect in intent:
            if effect[0] == "dmg":
                hit = effect[1]
                shield = min(block, hit)
                block -= shield
                hp -= hit - shield
                if hp <= 0:
                    return "hp", turn
            else:
                kind, amount, duration = effect
                previous = statuses.get(kind)
                intensity = min(previous[0] if previous else 10000, amount)
                expires = max(previous[2] if previous else 0, (turn + 1) + duration - 1)
                starts = min(previous[1] if previous else turn + 1, turn + 1)
                statuses[kind] = (intensity, starts, expires)
        turn += 1
        block = 0
        energy = boss.energy
        draw_cards(boss.hand)


def simulate(deck, stats, per_point_bp, boss, policy, opening, runs, seed=SEED):
    prepared = prepare_deck(deck, stats, per_point_bp)
    rng = random.Random(seed)
    cache = {}
    outcomes = {"win": 0, "turn_limit": 0, "hp": 0}
    win_turns = []
    for _ in range(runs):
        result, turn = run_once(prepared, boss, policy, opening, rng, cache)
        outcomes[result] += 1
        if result == "win":
            win_turns.append(turn)
    return outcomes, win_turns


def per_turn_spread(deck, stats, per_point_bp, energy, hand, distraction_bp=10000):
    """枚举所有可能的初始手牌，返回 (最低, 平均, 最高) 的单回合推进。"""
    prepared = prepare_deck(deck, stats, per_point_bp)
    totals = []
    for combo in itertools.combinations(prepared, min(hand, len(prepared))):
        result = best_progress(list(combo), energy, distraction_bp, 10000)
        totals.append(result[0] if result else 0)
    return min(totals), sum(totals) / len(totals), max(totals)


def percent(part, total):
    return "{:.1f}%".format(100.0 * part / total) if total else "-"


def average(values):
    return "{:.2f}".format(sum(values) / len(values)) if values else "-"


SAMPLE_SCRIPT = "1:dist7500x1,2:dmg5,3:wait"  # 课堂小测样张：杂念干扰 → 基础题 → 铃响收卷


def run_builtin():
    starter = starter_deck()
    base = {"chinese": 35, "math": 35, "english": 35}
    # 课堂学习、老师答疑、电脑学习各做一次后的属性（语文 +2，数学 +13，英语不变）。
    studied = {"chinese": 37, "math": 48, "english": 35}
    runs = 50000
    columns = (
        ("会玩 · 带幸运笔 · 属性 35", "greedy", base, LUCKY_PEN),
        ("乱打 · 带幸运笔 · 属性 35", "random", base, LUCKY_PEN),
        ("会玩 · 无幸运笔 · 属性 35", "greedy", base, ()),
        ("乱打 · 无幸运笔 · 属性 35", "random", base, ()),
        ("会玩 · 带幸运笔 · 学习后", "greedy", studied, LUCKY_PEN),
        ("乱打 · 带幸运笔 · 学习后", "random", studied, LUCKY_PEN),
    )

    def cells(boss, per_point):
        result = []
        for _, policy, stats, opening in columns:
            outcomes, win_turns = simulate(starter, stats, per_point, boss, policy, opening, runs)
            result.append("{} / {}".format(percent(outcomes["win"], runs), average(win_turns)))
        return result

    print("| Boss（3 回合，每回合 3 能量、抽 5 张） | " + " | ".join(name for name, _, _, _ in columns) + " |")
    print("| --- | --- | --- | --- | --- | --- | --- |")
    print("| 占位数值：45 进度，无意图，倍率关闭 | " + " | ".join(cells(Boss(45, 3), 0)) + " |")
    for target in (55, 60, 65, 70, 75):
        boss = Boss(target, 3, intents=parse_intent(SAMPLE_SCRIPT), fallback=())
        print("| 样张意图表：{} 进度 | ".format(target) + " | ".join(cells(boss, DEFAULT_PER_POINT_BP)) + " |")
    print()
    print("每格是“胜率 / 平均取胜回合”。每个场景 {} 局，固定种子 {}。".format(runs, SEED))
    print()
    print("| 属性（语文, 数学, 英语） | 每回合最低推进 | 每回合平均推进 | 每回合最高推进 |")
    print("| --- | ---: | ---: | ---: |")
    for label, stats in (("35, 35, 35", base), ("37, 48, 35", studied), ("50, 50, 50", {"chinese": 50, "math": 50, "english": 50})):
        low, mean, high = per_turn_spread(starter, stats, DEFAULT_PER_POINT_BP, 3, 5)
        print("| {} | {} | {:.1f} | {} |".format(label, low, mean, high))
    print()
    print("学习牌在三个属性档位下的推进值（倍率四舍五入）：")
    for label, stats in (("35, 35, 35", base), ("37, 48, 35", studied), ("50, 50, 50", {"chinese": 50, "math": 50, "english": 50})):
        values = [(card.card_id.replace("card_study_", ""), value)
                  for card, value in prepare_deck(starter, stats, DEFAULT_PER_POINT_BP) if card.study]
        print("  {}：{}".format(label, "，".join("{} {}".format(name, value) for name, value in values)))


def main():
    import sys
    if len(sys.argv) == 1:
        run_builtin()
        return
    parser = argparse.ArgumentParser(description="Boss 数值推演（BattleEngine Unified 规则的 Python 模型）")
    parser.add_argument("--target", type=int, default=45)
    parser.add_argument("--turns", type=int, default=3)
    parser.add_argument("--energy", type=int, default=3)
    parser.add_argument("--hand", type=int, default=5)
    parser.add_argument("--intent", default="", help="回合:效果，例如 1:dmg5,2:dist7500x1,3:wait")
    parser.add_argument("--stats", default="35,35,35", help="语文,数学,英语")
    parser.add_argument("--per-point", type=int, default=DEFAULT_PER_POINT_BP,
                        help="规则 2C 每点属性的倍率增量（万分比），0 表示关闭倍率")
    parser.add_argument("--no-lucky-pen", action="store_true", help="不带幸运笔（Boss 开局 +10 进度）")
    parser.add_argument("--runs", type=int, default=100000)
    args = parser.parse_args()

    chinese, math, english = [int(value) for value in args.stats.split(",")]
    stats = {"chinese": chinese, "math": math, "english": english}
    intents = parse_intent(args.intent) if args.intent else {}
    fallback = () if args.intent else (("dmg", 6),)
    boss = Boss(args.target, args.turns, energy=args.energy, hand=args.hand, intents=intents, fallback=fallback)
    opening = () if args.no_lucky_pen else LUCKY_PEN
    for policy in ("greedy", "random"):
        outcomes, win_turns = simulate(starter_deck(), stats, args.per_point, boss, policy, opening, args.runs)
        print("{} 策略：胜率 {}，回合耗尽 {}，耐力耗尽 {}，平均取胜回合 {}".format(
            policy, percent(outcomes["win"], args.runs), percent(outcomes["turn_limit"], args.runs),
            percent(outcomes["hp"], args.runs), average(win_turns)))


if __name__ == "__main__":
    main()
