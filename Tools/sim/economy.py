#!/usr/bin/env python3
"""Economy simulation for Aetherweave: income of gems, tickets, Fang Crystals, gold and Totems
over 30-90 days for three kinds of free player, against what they spend it on.

Numbers mirror GameDatabase / BattleConfig / GachaConfig / default_content.json. Edit CFG to try
tuning, or pass overrides:  python3 Tools/sim/economy.py repeatGemsDailyCap=8 dailyGems=400
"""
import random, sys, statistics as st

CFG = dict(
    startingGems=3000, dailyGems=500, loginDay7Gems=200, loginFangs=[2, 2, 3, 2, 2, 3, 5],
    firstClearGems=200, repeatGems=25, repeatGemsDailyCap=0,      # 0 = no cap
    goldBase=300, goldPerLevel=80, storyGems=30, stories=135,
    costPerPull=100, baseRate5=0.05, softPityStart=40, softPityStep=0.06, hardPity=50,
    rate4=0.13, pity4=10, featured5Chance=0.5, std5=9, std4=9,
    weaponRate5=0.08, weaponSoftStart=30, weaponSoftStep=0.08, weaponHard=40,
    mailGems=1000, mailFangs=10, codeGems=200, codeTickets=1, codeFangs=5,
    pathGems=1600, pathTickets=6, pathFangs=7,
    exGoldPer60Gems=5000, exDaily=5, chestGold=40000, chestGems=600,
    dealTicketGems=60, goldTickets=3, goldTicketPrice=12000,
    eventEveryDays=21, eventGems=200, eventTickets=5 + 10 + 3,  # minigame tickets + mission tickets + store
    towerGems=60 * 10, towerFangs=10,                     # two towers, gems every 5 floors
    trainCostPerLevel=250, maxLevel=40,
)
for a in sys.argv[1:]:
    k, v = a.split("=")
    CFG[k] = type(CFG[k])(float(v)) if not isinstance(CFG[k], list) else CFG[k]

# battles a day (campaign repeats once the campaign is done) and what each kind of player buys
PROFILES = {
    "Casual (10 min/day)":  dict(battles=4,  campaignDays=21, exchange=0, chest=False, deal=True, goldTix=False, towerDays=30),
    "Regular (30 min/day)": dict(battles=15, campaignDays=12, exchange=3, chest=False, deal=True, goldTix=True,  towerDays=20),
    "Grinder (2 h/day)":    dict(battles=60, campaignDays=6,  exchange=5, chest=True,  deal=True, goldTix=True,  towerDays=10),
}


def rate5(n):
    if n >= CFG["hardPity"]: return 1.0
    r = CFG["baseRate5"]
    if n > CFG["softPityStart"]: r += (n - CFG["softPityStart"]) * CFG["softPityStep"]
    return min(1.0, r)


def run(p, days, rng):
    C = CFG
    gems = C["startingGems"] + C["mailGems"] + C["codeGems"]
    tickets = C["codeTickets"] + 1   # beginner gifts
    fangs = 3 + C["mailFangs"] + C["codeFangs"]
    gold = 6000
    pity = pity4 = 0
    guaranteed = False
    owned5 = set(); count5 = 0; featured = 0; dup5 = 0
    pulls = 0; wpulls = 0; w5 = 0; wpity = 0
    gold_spent_train = 0
    first_all = None
    cleared = 0; read = 0
    for day in range(1, days + 1):
        ld = (day - 1) % 7 + 1
        gems += C["dailyGems"] + (C["loginDay7Gems"] if ld == 7 else 0)
        fangs += C["loginFangs"][ld - 1]
        # campaign: 30 stages spread over campaignDays
        target = min(30, round(30 * day / p["campaignDays"]))
        new = target - cleared
        cleared = target
        gems += new * C["firstClearGems"]
        lvl = 5 + cleared * 1.5
        gold += new * (C["goldBase"] + lvl * C["goldPerLevel"])
        reps = max(0, p["battles"] - new)
        rg = reps if not C["repeatGemsDailyCap"] else min(reps, int(C["repeatGemsDailyCap"]))
        gems += rg * C["repeatGems"]
        gold += reps * (C["goldBase"] + lvl * C["goldPerLevel"])
        # stories: about 4 a day while there are any
        r = min(4 if p["battles"] < 10 else 8, C["stories"] - read); read += r; gems += r * C["storyGems"]
        # towers over towerDays, Weaver's Path in week one, an event every three weeks
        if day <= p["towerDays"]:
            gems += C["towerGems"] / p["towerDays"]; fangs += C["towerFangs"] / p["towerDays"]
        if day <= 7:
            gems += C["pathGems"] / 7; tickets += C["pathTickets"] / 7; fangs += C["pathFangs"] / 7
        if day % C["eventEveryDays"] == 1:
            gems += C["eventGems"]; tickets += C["eventTickets"]
        # exchanges
        for _ in range(p["exchange"]):
            if gold >= C["exGoldPer60Gems"] + 20000: gold -= C["exGoldPer60Gems"]; gems += 60
        if p["chest"] and gold >= C["chestGold"] + 20000: gold -= C["chestGold"]; gems += C["chestGems"]
        if p["goldTix"]:
            for _ in range(C["goldTickets"]):
                if gold >= C["goldTicketPrice"] + 20000: gold -= C["goldTicketPrice"]; tickets += 1
        if p["deal"] and gems >= C["dealTicketGems"]: gems -= C["dealTicketGems"]; tickets += 1
        # training: gold left over goes into hero levels (4 heroes to the cap)
        cap_cost = 4 * C["trainCostPerLevel"] * sum(range(1, C["maxLevel"]))
        spend = max(0, min(gold - 10000, cap_cost - gold_spent_train))
        gold -= spend; gold_spent_train += spend
        # summon everything: tickets first, then gems in tens
        n = int(tickets); tickets -= n
        g = int(gems // C["costPerPull"]); n += g; gems -= g * C["costPerPull"]
        for _ in range(n):
            pulls += 1; pity += 1; pity4 += 1
            if rng.random() < rate5(pity):
                pity = 0; pity4 = 0; count5 += 1
                if guaranteed or rng.random() < C["featured5Chance"]:
                    featured += 1; guaranteed = False; hero = "featured"
                else:
                    guaranteed = True; hero = rng.randrange(C["std5"])
                if hero in owned5: dup5 += 1
                owned5.add(hero)
            elif pity4 >= C["pity4"] or rng.random() < C["rate4"]:
                pity4 = 0
        if first_all is None and len(owned5) >= C["std5"] + 1: first_all = day
        # weapons: one Fang a pull
        k = int(fangs); fangs -= k
        for _ in range(k):
            wpulls += 1; wpity += 1
            rr = 1.0 if wpity >= C["weaponHard"] else C["weaponRate5"] + max(0, wpity - C["weaponSoftStart"]) * C["weaponSoftStep"]
            if rng.random() < rr: w5 += 1; wpity = 0
    return dict(pulls=pulls, five=count5, featured=featured, distinct=len(owned5), dup5=dup5,
                wpulls=wpulls, w5=w5, gold=gold, trained=gold_spent_train / cap_cost, all_day=first_all)


def main():
    rng = random.Random(7)
    runs = 600
    print("Settings:", {k: CFG[k] for k in ("dailyGems", "repeatGems", "repeatGemsDailyCap", "exDaily", "chestGems")})
    for name, p in PROFILES.items():
        print("\n" + name)
        print("  day | pulls | 5-stars | featured | distinct (of %d) | weapon pulls | 5* weapons | team trained | all 5* by day" % (CFG["std5"] + 1))
        for days in (7, 30, 60, 90):
            rs = [run(p, days, rng) for _ in range(runs)]
            m = lambda k: st.mean(r[k] for r in rs)
            ad = [r["all_day"] for r in rs if r["all_day"]]
            print("  %3d | %5.0f | %7.1f | %8.1f | %15.1f | %12.0f | %10.1f | %11.0f%% | %s" % (
                days, m("pulls"), m("five"), m("featured"), m("distinct"), m("wpulls"), m("w5"),
                100 * m("trained"), ("%d (%d%% of players)" % (st.median(ad), 100 * len(ad) / runs)) if ad else "-"))


if __name__ == "__main__":
    main()
