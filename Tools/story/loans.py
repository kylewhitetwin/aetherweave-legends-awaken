"""Trial fighters (Kyle, 27 Dec 2026): which campaign fights the story puts a hero in, and who may be borrowed elsewhere.
The chapter scripts call apply() on each stage they write, so a rerun keeps the rules. Run this file on its own to write
them into default_content.json as it stands (nothing else in it changes)."""
import json, os

# the story picks the fighter: alone (soloHero) or with the player's team (requiredHero). the siege's duels and second fights are in campaign_ch11.py.
RULES = {
    "10-6": {"joins": ["hildergrant"], "joinLines": ["I bet on winners. You aren't winning. I'm betting on you anyway."]},
    "10-5": {"joins": ["noct"], "joinLines": ["The living are a harder audience. I'll need the practice."]},
    "9-8": {"joins": ["kael"], "joinLines": ["I saved my words for years. I think I was saving them for you."]},
    "8-12": {"joins": ["kusi"], "joinLines": ["The road ends here. I've always wanted to see what's after the end."]},
    "8-6": {"joins": ["jasper"], "joinLines": ["It says 'come home with them'. And I always deliver."]},
    "7-6": {"joins": ["lanu"], "joinLines": ["I still want to be left alone. Just... not so far away."]},
    "7-3": {"joins": ["finn"], "joinLines": ["I'll swim in front. Always. That way it gets me first."]},
    "6-11": {"joins": ["marrek"], "joinLines": ["Everyone I know owes me something. You're the first I'd just like to know."]},
    "6-7": {"joins": ["pizo"], "joinLines": ["Nobody needs to go deeper than their knees. Unless it's for you lot."]},
    "5-9": {"joins": ["elden"], "joinLines": ["I teach children to be brave. Tonight I saw what it looks like."]},
    "5-8": {"joins": ["nilo"], "joinLines": ["One day I'll paint you on a wall. Then nobody can forget we were friends."]},
    "5-3": {"joins": ["tavi"], "joinLines": ["I'm not brave. I'm just fast. But I'll always be fast in your direction."]},
    "4-15": {"joins": ["breno"], "joinLines": ["Everybody checks their pockets when I walk in. You didn't. I noticed."]},
    "1-10": {"requiredHero": "bram"},   # the Iron-Stung Boar (Kyle, 28 Dec): he fights beside you, then joins
    "2-7": {"joins": ["thane"], "joinLines": ["I held the line once with nobody beside me. It's better like this."]},   # Kyle, 28 Dec
    "3-7": {"joins": ["tzayul"], "joinLines": ["I've never had friends to be loud for. I'll try to be worth the noise."]},
    "3-12": {"joins": ["ollin"], "joinLines": ["I always waited at the water stairs and counted you all home. Now I can count from the boat."]},
    "4-13": {"joins": ["xico"], "joinLines": ["I gave my old lord everything, and he sent a knife. You held out a hand. I know which one I'd follow."], "requiredHero": "tezca_prince"},
    "6-10": {"soloHero": "bram"},
    "10-9": {"requiredHero": "bram"},
    "11-7": {"joins": ["garrick", "griff"], "joinLines": ["I made swords for a man who never left his castle. This time I'll see who I'm making them for.", "I broke my own chain with a rock. Let's see what I can do with a hammer."]},
    "11-11": {"joins": ["ari"], "joinLines": ["There's always room in my boat. Now let's see if there's room in yours!"]},                 # with his oar (Act1Gift)
    "11-12": {"joins": ["ishan"], "joinLines": ["I've put you on my map. That means I can always find you. Mostly."]},
    "11-20": {"requiredHero": "tavi"},           # he carries the news down the street
    "11-24": {"requiredHero": "balam"},          # he holds the last bridge with the crew
    "11-26": {"requiredHero": "kael"},
    "11-29": {"joins": ["bartholomew"], "joinLines": ["You gave me back my name, small one. Let me stand in front of you for a while."]},
}

# hector = Tlachi, kael = Mateo, marrek = Kanek. Only heroes who are on the crew and in that scene, never one who is the enemy there.
LOANS = {}


def _set(ch, first, last, *heroes):
    for n in range(first, last + 1): LOANS["%d-%d" % (ch, n)] = list(heroes)


_set(1, 4, 9, "hector", "reyn", "bram")
_set(2, 2, 2, "hector", "reyn", "pizo")            # Pizo poles the canoe
_set(2, 3, 3, "hector", "reyn")
_set(2, 4, 10, "hector", "reyn", "hildergrant")    # he travels with them from 2-3's end to the gates of Tetzcatlan
_set(2, 7, 7, "hector", "hildergrant", "thane")    # Reyn is in the granary; Thane holds up its roof, then joins
_set(2, 10, 10, "hector", "hildergrant", "thane")
_set(3, 4, 7, "hector", "reyn")
_set(3, 8, 9, "hector", "reyn", "tzayul")          # he jumps into the canoe at 3-7's end
_set(4, 1, 5, "hector", "bram", "tzayul")          # Reyn stays in the east
_set(4, 7, 10, "hector", "bram", "ollin")         # the tunnel; Tzayul is at the feast
_set(4, 11, 12, "hector", "bram", "tzayul")
_set(4, 14, 14, "hector", "bram", "xico")          # he follows them once 4-13 is won
_set(5, 3, 5, "ari", "tavi", "nilo")
_set(5, 8, 9, "tavi", "nilo")                      # Ari stays with the canoe
_set(6, 2, 2, "xico", "bram", "pizo")             # Tlachi stays home; Pizo is found in the shed
_set(6, 4, 6, "xico", "bram", "pizo")             # Kanek keeps the boat
_set(6, 7, 8, "marrek", "xico", "pizo")
_set(6, 9, 9, "xico", "bram", "marrek")
_set(7, 2, 2, "xico", "pizo", "marrek")            # Bram goes home; Kanek waits with the boat after this
_set(7, 3, 5, "xico", "pizo", "finn")              # Xook swims in front from 7-2
_set(7, 6, 6, "xico", "finn", "lanu")              # Lanu sees in the dark
_set(7, 7, 8, "xico", "pizo", "finn")
_set(8, 2, 4, "hector", "reyn")
_set(8, 5, 6, "hector", "reyn", "kusi")
_set(8, 7, 11, "hector", "kusi", "jasper")
_set(9, 1, 3, "hector", "kusi", "jasper")
_set(9, 5, 7, "hector", "kusi", "kael")           # Mateo changes sides at 9-4
_set(9, 8, 8, "kael", "hector", "reyn")
_set(9, 10, 10, "ari", "kusi", "kael")
_set(10, 4, 13, "bram", "kael", "hector")
_set(11, 3, 3, "reyn", "xico", "kael")
_set(11, 6, 6, "hector", "reyn", "bram")
_set(11, 9, 9, "hector", "reyn", "bram")
_set(11, 11, 12, "ari", "marrek", "xico")          # 11-10 splits the crew: the lake...
_set(11, 13, 13, "hector", "reyn", "kael")         # ...and the south causeway
_set(11, 14, 14, "hector", "bram", "kael")
_set(11, 16, 16, "reyn", "kael")
_set(11, 19, 19, "pizo", "kusi", "ari")
_set(11, 21, 21, "kusi", "tavi", "rowan")
_set(11, 22, 22, "xico", "bram")


def apply(st):
    """Adds a stage's rule and its trial fighters. Stages without a battle, and those where the story picks the fighter, get none."""
    for k, v in RULES.get(st["id"], {}).items(): st[k] = v
    st.pop("loans", None)
    if st["waves"] and not st.get("soloHero") and not st.get("requiredHero") and st["id"] in LOANS:
        st["loans"] = list(LOANS[st["id"]])
    return st


if __name__ == "__main__":
    path = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "Aetherweave", "Content", "default_content.json")
    raw = open(path, encoding="utf-8").read()
    d = json.loads(raw)
    for s in d["stages"]: apply(s)
    with open(path, "w", encoding="utf-8") as f:
        f.write(json.dumps(d, ensure_ascii=False, indent=1) + ("\n" if raw.endswith("\n") else ""))
    fights = [s for s in d["stages"] if s["waves"] and s["chapter"] >= 0]
    print("fights", len(fights), "with trial fighters", sum(1 for s in fights if s.get("loans")),
          "without:", [s["id"] for s in fights if not s.get("loans")])
