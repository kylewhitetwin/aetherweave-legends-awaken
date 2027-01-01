#!/usr/bin/env python3
"""Economy and gacha simulation for Aetherweave: what three kinds of free player earn over 7-90 days
and what their summons turn into.

Numbers mirror GameDatabase / BattleConfig / GachaConfig / WeaversPath / MailSys / default_content.json
(checked 23 Dec). Edit CFG to try tuning, or pass overrides:
    python3 Tools/sim/economy.py firstClearGems=100 baseRate5=0.03 hardPity=70

Updated 23 Dec (owner): weapons mixed into every hero banner (a third of natural 4-stars and of 3-stars,
the every-10 guarantee always a hero), Moonglint rebate and its ticket exchange, the Fangforge rebate,
the repeat-gem daily cap, daily missions, 3-star clears, 154 stories, trials, weapons to +10, Weekly Quests chests (casual opens 3 a week,
others all 5), the roster
of 7 standard + featured 5-stars, 14 four-stars and 16 three-stars.

Updated 31 Dec (Kyle, the economy): beans on the game's own scale, the shop read from default_content.json, the farm,
favours and weekly chests' beans, a full event every 28 days, Gold Totems from the shop. The last table is the goal:
days to take a new featured 5-star from nothing to full Ascension after Act 1 (a casual player who shops: about 5 weeks).
"""
import json, os, random, sys, statistics as st

_shop = {i["id"]: i for i in json.load(open(os.path.join(os.path.dirname(os.path.abspath(__file__)),
         "../../Assets/Aetherweave/Content/default_content.json"), encoding="utf-8"))["shop"]["items"]}
def _p(i, k, none=0): return _shop[i].get(k, none) if i in _shop else none

CFG = dict(
    # gems and the like
    startingGems=3000, dailyGems=200, loginDay7Gems=200, loginFangs=[3, 3, 4, 3, 3, 4, 6],
    missionGems=40, missionBeans=1000, missionBeansStart=250, chapters=11, missions=3,   # mission beans grow by chapter
    stages=147, fights=91, firstClearGems=100, firstClearFangs=1, threeStarGems=20, repeatGems=0, repeatFangs=0, repeatBeans=0, repeatGemsDailyCap=10,   # repeats pay nothing since 31 Dec; repeatBeans=1 puts the beans back
    goldBase=30, goldPerLevel=14, storyGems=30, stories=154 + 6,
    mailGems=1000, mailFangs=10, codeGems=200, codeTickets=1, codeFangs=5,
    pathGems=1850, pathTickets=5, pathFangs=6,
    trialGems=100, trialBanners=3,
    exGoldPer60Gems=_p("gems_gold", "price"), exLimit=_p("gems_gold", "dailyLimit"),
    chestGold=_p("gems_chest", "price"), chestGems=_p("gems_chest", "amount"), chestFangs=_p("gems_chest", "fangs"),
    dealTicketGems=60, goldTickets=_p("ticket_gold", "dailyLimit"), goldTicketPrice=_p("ticket_gold", "price"),
    goldTotems=_p("th_gold_1", "dailyLimit"), goldTotemPrice=_p("th_gold_1", "price"), rankTotems=10, ranks=20,
    eventEveryDays=28, eventGems=800, eventTickets=25, eventFangs=5, eventTotems=5, eventSackBeans=10000,   # a full event: trials, store and game
    towerGems=480, towerTickets=4, towerFangs=3,   # Act 1's share of both towers (floors 1-16, 27 Dec)
    weeklyGems=[100, 150, 200, 200, 250], weeklyBeans=[1000, 0, 0, 1500, 0], weeklyTicketAt=4,     # Weekly Quests chests at 20/40/60/80/100 points
    beansPerStaminaEarly=10.0, beansPerStaminaLate=23.0, eventsOpenAt=8,   # event battles pay about this for each point spent, by campaign progress
    trainCostPerLevel=25, maxLevel=60,
    # hero banners
    costPerPull=100, baseRate5=0.05, softPityStart=40, softPityStep=0.06, hardPity=50,
    rate4=0.13, pity4=10, featured5Chance=0.5, std5=7, n4=14, n3=16,
    weaponsInHeroBanners=1, weaponShare4=1 / 3, weaponShare3=1 / 3,
    rebate3=1, rebate4=5, rebate5=15, moonglintsPerTicket=60,
    # the Fangforge
    weaponRate5=0.04, weaponRate4=0.25, weaponSoftStart=50, weaponSoftStep=0.08, weaponHard=60, weaponPity4=8,
    forgeRebatePerTicket=10, w5pool=10, w4pool=12, w3pool=12, weaponMax=10,
    dupTotems=10,
)
for a in sys.argv[1:]:
    k, v = a.split("=")
    CFG[k] = type(CFG[k])(float(v)) if not isinstance(CFG[k], list) else CFG[k]

# stamina: points spent in events a day. 244 = once a day with overflow; 668 = all of it, a gem refill and three drinks
# farm: beans a day from crops sold, butterflies and favours once the plots are open (estimates, 31 Dec)
PROFILES = {
    "Casual, no bean shop": dict(stamina=244, battles=4,  campaignDays=21, exchange=0, chest=False, deal=True, goldTix=False, totems=0, farm=620, towerDays=30, threeStar=1.0, weeklyChests=3),
    "Casual (10 min/day)":  dict(stamina=244, battles=4,  campaignDays=21, exchange=3, chest=False, deal=True, goldTix=True, totems=2, farm=620, towerDays=30, threeStar=1.0, weeklyChests=3),
    "Regular (30 min/day)": dict(stamina=320, battles=15, campaignDays=12, exchange=3, chest=False, deal=True, goldTix=True, totems=2, farm=1330, towerDays=20, threeStar=1.0, weeklyChests=5),
    "Grinder (2 h/day)":    dict(stamina=668, refillGems=100, drinkBeans=1800, battles=60, campaignDays=6,  exchange=5, chest=True,  deal=True, goldTix=True, totems=2, farm=2610, towerDays=10, threeStar=1.0, weeklyChests=5),
}


def rate5(n):
    if n >= CFG["hardPity"]: return 1.0
    r = CFG["baseRate5"]
    if n > CFG["softPityStart"]: r += (n - CFG["softPityStart"]) * CFG["softPityStep"]
    return min(1.0, r)


def wrate5(n):
    if n >= CFG["weaponHard"]: return 1.0
    return min(1.0, CFG["weaponRate5"] + max(0, n - CFG["weaponSoftStart"]) * CFG["weaponSoftStep"])


def run(p, days, rng, goal=None):
    """goal: the day a new featured hero opens; also returns the days from then until he is fully ascended."""
    C = CFG
    gems = C["startingGems"] + C["mailGems"] + C["codeGems"]
    tickets = C["codeTickets"] + 1   # beginner gifts
    fangs = 3 + C["mailFangs"] + C["codeFangs"]
    gold = 600
    goal_from = goal_day = None; totem5 = 0
    moon = 0; forge = 0
    pity = pity4 = 0; guaranteed = False
    owned5 = {}; count5 = 0; featured = 0
    h4 = {}; h3 = {}; w4h = 0; w3h = 0       # hero copies by hero; weapons from hero banners
    weapons = {}                              # weapon id -> copies
    pulls = 0; wpulls = 0; w5 = 0; wpity = 0; wpity4 = 0
    gold_spent_train = 0; first_all = None
    cleared = 0; read = 0; moon_tix = 0; forge_tix = 0
    mix = C["weaponsInHeroBanners"] > 0
    cap_cost = 4 * C["trainCostPerLevel"] * sum(range(1, C["maxLevel"]))

    def grant_weapon(key):
        weapons[key] = weapons.get(key, 0) + 1

    for day in range(1, days + 1):
        ld = (day - 1) % 7 + 1
        gems += C["dailyGems"] + (C["loginDay7Gems"] if ld == 7 else 0) + C["missions"] * C["missionGems"]
        fangs += C["loginFangs"][ld - 1]
        target = min(C["stages"], round(C["stages"] * day / p["campaignDays"]))
        new = target - cleared; cleared = target
        gems += new * (C["firstClearGems"] + p["threeStar"] * C["threeStarGems"] * C["fights"] / C["stages"]); fangs += new * C["firstClearFangs"]
        lvl = 1 + cleared * 55 / C["stages"]
        gold += p["farm"] * min(1.0, day / p["campaignDays"])
        gold += new * (C["goldBase"] + lvl * C["goldPerLevel"])
        reps = max(0, p["battles"] - new)
        rg = reps if not C["repeatGemsDailyCap"] else min(reps, int(C["repeatGemsDailyCap"]))
        gems += rg * C["repeatGems"]
        if C["repeatGemsDailyCap"] and rg >= C["repeatGemsDailyCap"]: fangs += C["repeatFangs"]
        ch = min(C["chapters"] - 1, int(C["chapters"] * cleared / C["stages"]))
        gold += C["missions"] * (C["missionBeansStart"] + (C["missionBeans"] - C["missionBeansStart"]) * ch / (C["chapters"] - 1))
        gold += C["repeatBeans"] * reps * (C["goldBase"] + lvl * C["goldPerLevel"])
        if cleared >= C["eventsOpenAt"]:
            prog = cleared / C["stages"]
            gold += p["stamina"] * (C["beansPerStaminaEarly"] + (C["beansPerStaminaLate"] - C["beansPerStaminaEarly"]) * prog) + C["eventSackBeans"] / C["eventEveryDays"]
            gold -= p.get("drinkBeans", 0); gems -= p.get("refillGems", 0)
        r = min(4 if p["battles"] < 10 else 8, C["stories"] - read); read += r; gems += r * C["storyGems"]
        if day <= p["towerDays"]:
            gems += C["towerGems"] / p["towerDays"]; tickets += C["towerTickets"] / p["towerDays"]; fangs += C["towerFangs"] / p["towerDays"]
        if day <= 7:
            gems += C["pathGems"] / 7; tickets += C["pathTickets"] / 7; fangs += C["pathFangs"] / 7
        if day <= C["trialBanners"]:
            gems += C["trialGems"]
        if ld == 7:   # the week's chests, opened by Sunday
            for i in range(p["weeklyChests"]):
                gems += C["weeklyGems"][i]
                gold += C["weeklyBeans"][i]
                if i == C["weeklyTicketAt"]: tickets += 1
        if day > 0:   # an event's prizes, spread over its run
            k = 1 / C["eventEveryDays"]; gems += k * C["eventGems"]; tickets += k * C["eventTickets"]; fangs += k * C["eventFangs"]; totem5 += k * C["eventTotems"]
        for _ in range(min(p["exchange"], C["exLimit"])):
            if gold >= C["exGoldPer60Gems"] + 200: gold -= C["exGoldPer60Gems"]; gems += 60
        if p["chest"] and gold >= C["chestGold"] + 200: gold -= C["chestGold"]; gems += C["chestGems"]; fangs += C["chestFangs"]
        if p["goldTix"]:
            for _ in range(C["goldTickets"]):
                if gold >= C["goldTicketPrice"] + 200: gold -= C["goldTicketPrice"]; tickets += 1
        for _ in range(min(p["totems"], C["goldTotems"])):
            if gold >= C["goldTotemPrice"] + 200: gold -= C["goldTotemPrice"]; totem5 += 1
        if p["deal"] and gems >= C["dealTicketGems"]: gems -= C["dealTicketGems"]; tickets += 1
        spend = max(0, min(gold - 5000, cap_cost - gold_spent_train))
        gold -= spend; gold_spent_train += spend
        # rebates into tickets
        while moon >= C["moonglintsPerTicket"]: moon -= C["moonglintsPerTicket"]; tickets += 1; moon_tix += 1
        while forge >= C["forgeRebatePerTicket"]: forge -= C["forgeRebatePerTicket"]; tickets += 1; forge_tix += 1
        # summon everything on the featured banner: tickets first, then gems
        n = int(tickets); tickets -= n
        g = int(gems // C["costPerPull"]); n += g; gems -= g * C["costPerPull"]
        for _ in range(n):
            pulls += 1; pity += 1; pity4 += 1
            roll = rng.random()
            p5 = rate5(pity)
            if roll < p5:
                pity = 0; pity4 = 0; count5 += 1
                if guaranteed or rng.random() < C["featured5Chance"]:
                    featured += 1; guaranteed = False; hero = "featured"
                else:
                    guaranteed = True; hero = rng.randrange(int(C["std5"]))
                moon += C["rebate5"] * (2 if hero in owned5 else 1)
                owned5[hero] = owned5.get(hero, 0) + 1
            elif pity4 >= C["pity4"] or roll < p5 + C["rate4"]:
                forced = roll >= p5 + C["rate4"]
                pity4 = 0
                if mix and not forced and rng.random() < C["weaponShare4"]:
                    w4h += 1; grant_weapon(("4", rng.randrange(int(C["w4pool"]))))
                else:
                    k = rng.randrange(int(C["n4"])); moon += C["rebate4"] * (2 if k in h4 else 1); h4[k] = h4.get(k, 0) + 1
            else:
                if mix and rng.random() < C["weaponShare3"]:
                    w3h += 1; grant_weapon(("3", rng.randrange(int(C["w3pool"]))))
                else:
                    k = rng.randrange(int(C["n3"])); moon += C["rebate3"] * (2 if k in h3 else 1); h3[k] = h3.get(k, 0) + 1
        if first_all is None and len(owned5) >= C["std5"] + 1: first_all = day
        if goal and day == goal: goal_from = featured; totem5 = 0   # nothing saved up for him
        if goal_from is not None and goal_day is None and featured - goal_from >= 1 and \
           featured - goal_from - 1 + totem5 // C["rankTotems"] >= C["ranks"]: goal_day = day - goal
        # the Fangforge: one Fang a pull, a rebate point each
        k = int(fangs); fangs -= k
        for _ in range(k):
            wpulls += 1; wpity += 1; wpity4 += 1; forge += 1
            rr = rng.random(); w5r = wrate5(wpity)
            if rr < w5r: w5 += 1; wpity = 0; wpity4 = 0; grant_weapon(("5", rng.randrange(int(C["w5pool"]))))
            elif wpity4 >= C["weaponPity4"] or rr < w5r + C["weaponRate4"]: wpity4 = 0; grant_weapon(("4", rng.randrange(int(C["w4pool"]))))
            else: grant_weapon(("3", rng.randrange(int(C["w3pool"]))))
    # how far copies take each group
    ranks4 = [min(20, c - 1) for c in h4.values()]          # each copy after the first is a rank; every climb is 20
    feat_ranks = owned5.get("featured", 0) - 1 if "featured" in owned5 else -1
    wmax = sum(1 for c in weapons.values() if c - 1 >= C["weaponMax"])
    wrank4 = [min(C["weaponMax"], c - 1) for k, c in weapons.items() if k[0] == "4"]
    return dict(pulls=pulls, five=count5, featured=featured, distinct=len(owned5), feat_ranks=max(0, feat_ranks),
                h4copies=sum(h4.values()), h4owned=len(h4), h4rank=(st.mean(ranks4) if ranks4 else 0),
                h3copies=sum(h3.values()), w_from_heroes=w4h + w3h, w4h=w4h,
                wpulls=wpulls, w5=w5, wmax=wmax, wrank4=(st.mean(wrank4) if wrank4 else 0),
                moon_tix=moon_tix, forge_tix=forge_tix,
                trained=gold_spent_train / cap_cost, all_day=first_all, goal_day=goal_day, pulls_day=pulls / days)


def main():
    rng = random.Random(7)
    runs = 400
    keys = ("firstClearGems", "baseRate5", "hardPity", "weaponShare4", "weaponShare3", "repeatGemsDailyCap")
    print("Settings:", {k: round(CFG[k], 3) if isinstance(CFG[k], float) else CFG[k] for k in keys})
    for name, p in PROFILES.items():
        print("\n" + name)
        print("  day | pulls | 5* | featured | 5* heroes (of %d) | featured ranks | 4* hero copies | 4* heroes owned | avg 4* rank | weapons from hero pulls | Moonglint tix | Fangforge pulls | 5* weapons | all 5* by day"
              % (CFG["std5"] + 1))
        for days in (7, 30, 60, 90):
            rs = [run(p, days, rng) for _ in range(runs)]
            m = lambda k: st.mean(r[k] for r in rs)
            ad = [r["all_day"] for r in rs if r["all_day"]]
            print("  %3d | %5.0f | %4.1f | %8.1f | %16.1f | %14.1f | %14.0f | %15.1f | %11.1f | %23.0f | %13.0f | %15.0f | %10.1f | %s" % (
                days, m("pulls"), m("five"), m("featured"), m("distinct"), m("feat_ranks"), m("h4copies"), m("h4owned"),
                m("h4rank"), m("w_from_heroes"), m("moon_tix"), m("wpulls"), m("w5"),
                ("%d (%d%% of players)" % (st.median(ad), 100 * len(ad) / runs)) if ad else "-"))
    print("\nDays to take a new featured 5-star to full Ascension, opened on day 57 (after Act 1), nothing saved for him")
    for name, p in PROFILES.items():
        g = [run(p, 240, rng, 57)["goal_day"] for _ in range(300)]
        g = sorted(x if x is not None else 999 for x in g)
        print("  %-22s median %3d days (%.1f weeks), middle half %d to %d" % (name, st.median(g), st.median(g) / 7, g[75], g[225]))


if __name__ == "__main__":
    main()
