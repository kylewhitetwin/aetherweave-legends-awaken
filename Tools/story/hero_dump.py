"""Dump every player-visible line that belongs to one hero, for the character continuity review.

Usage: python3 -I Tools/story/hero_dump.py <hero_id> [more ids...]
Prints markdown: card text, greetings and taps, profile, Milestones, weapon, bond and bonus stories,
Lodge lines and scenes (code), and where he speaks in the campaign.
"""
import json, re, sys, os, glob

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
CONTENT = os.path.join(ROOT, "Assets/Aetherweave/Content/default_content.json")
CODE = os.path.join(ROOT, "Assets/Aetherweave/Scripts/Runtime")
STR = re.compile(r'"((?:[^"\\]|\\.)*)"')


def block_after(text, start):
    """The balanced (...) or {...} block that opens at or after start."""
    i = start
    while i < len(text) and text[i] not in "({":
        i += 1
    if i >= len(text):
        return ""
    op = text[i]; cl = ")" if op == "(" else "}"
    depth = 0; j = i; ins = False
    while j < len(text):
        ch = text[j]
        if ins:
            if ch == "\\": j += 1
            elif ch == '"': ins = False
        elif ch == '"': ins = True
        elif ch == op: depth += 1
        elif ch == cl:
            depth -= 1
            if depth == 0: return text[i:j + 1]
        j += 1
    return text[i:]


def prose(block, hid):
    """Quoted strings in a code block that read like text (skip ids, colours, keys)."""
    out = []
    for s in STR.findall(block):
        s = s.replace('\\"', '"').replace("\\n", " / ")
        if " " not in s and len(s) < 14:
            continue
        out.append(s)
    return out


def code_text(hid):
    sections = []
    key = re.compile(r'(\{\s*"%s"\s*,|d\["%s"\]\s*=|case "%s":)' % ((re.escape(hid),) * 3))
    hang = re.compile(r'(?:HangLine|L)\(\s*"%s"\s*,[^;]*?\)' % re.escape(hid))
    for path in sorted(glob.glob(os.path.join(CODE, "**/*.cs"), recursive=True)):
        name = os.path.relpath(path, CODE)
        if name.endswith("HeroProfiles.cs") or "Battle/" in name:
            pass
        t = open(path, encoding="utf-8").read()
        found = []
        for m in key.finditer(t):
            b = block_after(t, m.end() - 1 if m.group(0).startswith("{") else m.end())
            if m.group(0).startswith("{"):
                b = block_after(t, m.start())
            lines = prose(b, hid)
            if lines:
                found.append((t.count("\n", 0, m.start()) + 1, lines))
        for m in hang.finditer(t):
            ln = t.count("\n", 0, m.start()) + 1
            if any(a <= ln <= a + 400 for a, _ in found):
                continue
            lines = prose(m.group(0), hid)
            if lines:
                found.append((ln, lines))
        if found:
            sections.append((name, found))
    return sections


def main():
    d = json.load(open(CONTENT, encoding="utf-8"))
    chars = {c["id"]: c for c in d["characters"]}
    weapons = {w["id"]: w for w in d["weapons"]}
    for hid in sys.argv[1:]:
        c = chars[hid]
        print("# %s, %s (%d-star %s %s)\n" % (c["name"], c["title"], c["rarity"], c["element"], c["role"]))
        print("- Quote: " + c.get("quote", ""))
        print("- Skill: %s · Ultimate: %s · Weapon type: %s · Personality: %s%s" % (
            c.get("skillName"), c.get("ultName"), c.get("weapon"), c.get("personality"), " · child" if c.get("child") else ""))
        if c.get("formOf"): print("- Form of: %s (%s)" % (c["formOf"], c.get("formLabel")))
        for g in c.get("greetings") or []: print("- Greeting: " + g)
        for g in c.get("tapLines") or []: print("- Tap: " + g)
        w = weapons.get("sig_" + hid)
        if w: print("- Signature weapon: %s: %s" % (w.get("name"), w.get("description", w.get("lore", ""))))
        print()
        for s in d["stories"]:
            if s.get("owner") == hid or s["id"] in ("bonus_" + hid, "arrival_" + hid):
                print("## Story: %s (%s)\n" % (s.get("title"), s["id"]))
                for l in s["lines"]:
                    sp = l.get("speaker") or ""
                    print(("**%s:** %s" % (sp, l["text"])) if sp else "*%s*" % l["text"])
                    for ch in l.get("choices") or []:
                        print("  - choice: %s → %s" % (ch.get("text"), ch.get("reply", "")))
                print()
        for name, found in code_text(hid):
            print("## Code: %s\n" % name)
            for ln, lines in found:
                print("(line %d)" % ln)
                for s in lines: print("- " + s)
            print()
        chap = {}
        for s in d["stories"]:
            if not s["id"].startswith("stage"): continue
            n = sum(1 for l in s["lines"] if l.get("speaker") == hid)
            if n: chap[s["id"]] = n
        print("## Campaign: speaks in %d scenes, %d lines" % (len(chap), sum(chap.values())))
        print(", ".join("%s (%d)" % kv for kv in chap.items()))
        print()


if __name__ == "__main__":
    main()
