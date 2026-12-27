#!/usr/bin/env python3
"""Quick continuity word-check for every hero's text (owner, 26 Dec).

Runs Tools/story/hero_review.py for each hero and flags the mechanical rule breaks the character review keeps
finding, so only judgement calls (timing, origin, tone) need a human read:

  - summoned-only heroes named in a hero's own lodge, bond or profile text
  - Old World things in a native hero's text (Old World heroes keep their own things)
  - old lore ("Sunwheel pulled me through", bound heroes, the Moth Weaver, stolen threads)
  - "lodge" in-world, "knight" outside Bartholomew and Lucien, writing words (only priests and scribes read glyphs)
  - tap lines or the quote repeated word for word inside a scene
  - bath or room scenes for minors

Usage:
  python3 -I Tools/story/lodge_lint.py                 # every hero
  python3 -I Tools/story/lodge_lint.py ozric toma      # just these
  python3 -I Tools/story/lodge_lint.py --summary       # hit counts per hero only

It is a word list, not a judge: a hit can be fine in context (a small copper bell, a door in Aldent's fort), and a
clean result doesn't mean a hero is done. Edit the lists below as the owner settles new rules.
"""
import json, os, re, subprocess, sys

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
CONTENT = os.path.join(ROOT, "Assets/Aetherweave/Content/default_content.json")

# heroes from across the Ashen Sea: their own Old World things are fine
OLD_WORLD_HEROES = {"hildergrant", "bartholomew", "durgan", "kael"}
MINORS = {"tezca", "tezca_prince", "tlachi", "rowan", "pip", "tzayul"}   # Tezca 15, Tlachi 16, Mazatl 14, Tochin 12, Tzayul 17
KNIGHT_OK = {"bartholomew", "lucien"}

# heroes who never appear in the campaign: other heroes' lodge text must not name them (display names as players see them)
SUMMONED_ONLY = ["Nsaku", "Ming", "Ishan", "Suamo", "Noct", "Lucien", "Huo", "Kesh", "Thane", "Lumen", "Acoatl",
                 "Kemmet", "Lin", "Xook"]

OLD_WORLD = [
    r"goats?", r"sheep", r"pigs?", r"chickens?", r"cows?", r"horses?", r"oxen", r"cats?", r"kittens?",
    r"wool(len)?", r"oranges?", r"bread", r"wheat", r"cinnamon", r"tea(pot|cup)?s?", r"kettles?", r"coffee",
    r"lemons?", r"limes?", r"mangoe?s?", r"bananas?", r"rice", r"sugar", r"spectacles", r"hinges?", r"latch(es)?",
    # door, minute and letter are fine (owner, 26 Dec: easy for an English reader), and so is Breno's "coin" (his sun-disc);
    # lamps are Old World again (owner, 27 Dec: natives use torches)
    r"lamp(s|light)?",
    r"locks?", r"keys?", r"coins?", r"gold pieces?", r"quills?", r"pens?", r"pencils?", r"(?<!bark )paper",
    r"ledgers?", r"steel", r"iron", r"brass", r"bellows", r"chimneys?", r"pigeons?", r"carts?", r"wheels?",
    r"barrels?", r"crates?", r"clocks?", r"candles?", r"lanterns?", r"compass(es)?", r"sails?", r"masts?",
    r"ships?", r"decks?", r"wine", r"beer", r"miles?", r"forks?", r"buckets?", r"cannon(ball)?s?",
    r"bells?", r"bonfires?",
]
OLD_LORE = [r"Sunwheel pulled me", r"pulled me through", r"\bbound\b", r"Moth Weaver", r"stolen threads?", r"freed me"]
WRITING = [r"\bwrit(e|es|ing|ten)\b", r"\bread(s|ing)? (it|the|my|his|her)\b", r"\bbooks?\b"]
OTHER = [(r"\blodge\b", "the word 'lodge' isn't used in-world (say the palace or the city)")]

def ids():
    d = json.load(open(CONTENT, encoding="utf-8"))
    return [c["id"] for c in d["characters"]], {c["id"]: c for c in d["characters"]}

def dump(hid):
    r = subprocess.run([sys.executable, "-I", os.path.join(ROOT, "Tools/story/hero_review.py"), hid],
                       cwd=ROOT, capture_output=True, text=True)
    return [l for l in r.stdout.splitlines() if "draft for approval" not in l]

def section_of(lines):
    """Pairs each line with the heading it sits under (profile, a bond story, a lodge scene...)."""
    sec, sub, out = "", "", []
    for l in lines:
        if l.startswith("### "): sec, sub = l[4:].strip(), ""; continue
        if l.startswith("**") and l.endswith("**") and ":" not in l: sub = l.strip("*"); continue
        out.append((sec + (" / " + sub if sub else ""), l))
    return out

def lint(hid, card):
    hits = []
    lines = dump(hid)
    own_name = (card.get("name") or "").split()[0] if card.get("name") else ""
    taps = [t.strip() for t in card.get("tapLines") or [] if t and len(t) > 25] + ([card["quote"]] if card.get("quote") else [])
    old_world_ok = hid in OLD_WORLD_HEROES
    for where, l in section_of(lines):
        if where.startswith("Campaign") or where.startswith("Hero card") or not l.strip(): continue
        text = re.sub(r"^\s*[-*]*\s*(\(after choice \d\)\s*)?(\*\*[^*]+:\*\*)?", "", l)
        low = text.lower()
        for n in SUMMONED_ONLY:
            if n != own_name and re.search(r"\b" + re.escape(n) + r"\b", text): hits.append((where, "summoned-only hero named: " + n, l))
        if not old_world_ok:
            for w in OLD_WORLD:
                m = re.search(r"\b" + w + r"\b", low)
                if m: hits.append((where, "Old World? '" + m.group(0) + "'", l))
        for w in OLD_LORE:
            if re.search(w, text, re.I): hits.append((where, "old lore? '" + w.strip("\\b") + "'", l))
        if not old_world_ok:
            for w in WRITING:
                m = re.search(w, low)
                if m: hits.append((where, "writing? '" + m.group(0) + "' (only priests and scribes read glyphs)", l))
        if hid not in KNIGHT_OK and re.search(r"\bknights?\b", low): hits.append((where, "'knight' (only Bartholomew and Lucien)", l))
        for pat, why in OTHER:
            if re.search(pat, low): hits.append((where, why, l))
        if where.startswith("Lodge outings") or where.startswith("Bond story") or where.startswith("Bonus"):
            for t in taps:
                if t.lower().rstrip(".!?") in low: hits.append((where, "repeats a tap line or the quote word for word", l))
    if hid in MINORS:
        for where, l in section_of(lines):
            if re.search(r"/ (Bath|Room)$", where): hits.append((where, "a minor has a bath or your-room scene", "")); break
    seen, uniq = set(), []
    for h in hits:
        if h not in seen: seen.add(h); uniq.append(h)
    return uniq

def main():
    args = [a for a in sys.argv[1:] if not a.startswith("--")]
    summary = "--summary" in sys.argv
    all_ids, cards = ids()
    todo = args or all_ids
    total = 0
    for hid in todo:
        if hid not in cards: print("no hero", hid); continue
        hits = lint(hid, cards[hid]); total += len(hits)
        if summary: print(f"{hid:14} {len(hits):3}"); continue
        print(f"\n## {cards[hid].get('name', hid)} ({hid}): {len(hits)} to look at")
        for where, why, l in hits:
            print(f"- [{where}] {why}\n    {l.strip()[:220]}")
    print(f"\n{total} hits in {len(todo)} heroes (word list only: check each in context)")

if __name__ == "__main__":
    main()
