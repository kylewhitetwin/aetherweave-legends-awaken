"""Markdown of every player-visible line for one hero (and his other forms), for the character continuity review doc.

Usage: python3 -I Tools/story/hero_review.py <hero_id>   (forms that point at him, formOf, are folded in)
"""
import json, re, sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from hero_dump import block_after, STR, ROOT, CONTENT, CODE

PROFILE = ["Species", "Age", "Birthday", "Height", "Weight", "Blood type", "Homeland", "Origin", "Favourite food",
           "Favourite drink", "Favourite place", "Pastime", "Likes", "Dislikes", "Temperament", "Fear", "Secret",
           "Journal 1", "Journal 2", "Journal 3"]
MOOD = {"H": "", "E": "", "N": "", "S": "", "U": "", "A": "", "D": "", "C": "", "F": ""}


def unq(s):
    return s.replace('\\"', '"').replace("\\n", " / ").replace("\\u2014", "\u2014")


def strings(block):
    return [unq(s) for s in STR.findall(block)]


def read(rel):
    return open(os.path.join(CODE, rel), encoding="utf-8").read()


def find_block(text, pattern):
    m = re.search(pattern, text)
    return block_after(text, m.start()) if m else ""


def scene_lines(lines, name, names):
    out = []
    for s in lines:
        m = re.match(r"^(\d>)?([A-Z~?])(:)?(.*)$", s)
        if not m:
            out.append("*" + s + "*"); continue
        branch, code, _, rest = m.groups()
        pre = "  (after choice %s) " % branch[0] if branch else ""
        if code == "~":
            out.append(pre + "*" + rest + "*")
        elif code == "?":
            parts = rest.split("|")
            out.append(pre + "*" + parts[0] + "*")
            for i, p in enumerate(parts[1:], 1):
                out.append("  - choice %d: %s" % (i, p))
        else:
            out.append(pre + "**%s:** %s" % (name, rest))
    return out


def main():
    hid = sys.argv[1]
    d = json.load(open(CONTENT, encoding="utf-8"))
    chars = {c["id"]: c for c in d["characters"]}
    weapons = {w["id"]: w for w in d["weapons"]}
    forms = [c for c in d["characters"] if c["id"] == hid or c.get("formOf") == hid]
    forms.sort(key=lambda c: c.get("formOrder", 99))
    names = {c["id"]: c["name"] for c in d["characters"]}
    name = chars[hid]["name"]
    out = []
    P = out.append

    P("## %s" % name)
    P("")
    P("### Hero card")
    P("")
    for c in forms:
        P("**%s, %s** (%s%d-star %s %s, %s)" % (c["name"], c["title"], (c.get("formLabel") + " form, ") if c.get("formLabel") else "",
                                               c["rarity"], c["element"].capitalize(), c["role"], c.get("personality")))
        P("")
        P("- Quote: " + c.get("quote", ""))
        P("- Skill: %s. Ultimate: %s. Weapon: %s." % (c.get("skillName"), c.get("ultName"), c.get("weapon")))
        for i, g in enumerate(c.get("greetings") or []):
            P("- Greeting (%s): %s" % (["morning", "afternoon", "evening", "night"][i] if i < 4 else i, g))
        for g in c.get("tapLines") or []:
            P("- Tap line: " + g)
        w = weapons.get("sig_" + c["id"])
        if w:
            P("- Signature weapon: %s%s" % (w.get("name"), (": " + w["description"]) if w.get("description") else ""))
        P("")

    prof = find_block(read("Data/HeroProfiles.cs"), r'\{\s*"%s"\s*,\s*P\(' % re.escape(hid))
    if prof:
        vals = strings(prof)[1:]
        P("### Profile")
        P("")
        for k, v in zip(PROFILE, vals):
            P("- %s: %s" % (k, v))
        P("")

    mb = read("Core/MilestoneBook.cs")
    for c in forms:
        b = find_block(mb, r'\{\s*"%s"\s*,\s*new Entry' % re.escape(c["id"]))
        if b:
            s = strings(b)[1:]
            P("### Milestones%s" % ((" (" + c.get("formLabel") + " form)") if c.get("formLabel") and len(forms) > 1 else ""))
            P("")
            P("- Passive: " + s[0])
            for i, t in enumerate(s[1:], 1):
                P("- Milestone %d: %s" % (i, t))
            P("")

    for c in forms:
        for s in d["stories"]:
            if s.get("owner") == c["id"] or s["id"] in ("bonus_" + c["id"], "arrival_" + c["id"]):
                kind = "Bonus story" if s["id"].startswith("bonus_") else "Arrival scene" if s["id"].startswith("arrival_") else "Bond story %d" % (int(s.get("episode", 0)) + 1)
                P("### %s: %s" % (kind, s.get("title")))
                P("")
                for l in s["lines"]:
                    sp = l.get("speaker") or ""
                    spn = names.get(sp, sp)
                    if l.get("text"):
                        P(("**%s:** %s" % (spn, l["text"])) if sp else "*%s*" % l["text"])
                    for i, ch in enumerate(l.get("choices") or [], 1):
                        P("- choice %d: %s → %s" % (i, ch.get("text"), ch.get("reply", "")))
                P("")

    inv = read("Screens/LodgeInviteScenes.cs")
    b = find_block(inv, r'd\["%s"\]\s*=' % re.escape(hid))
    if b:
        P("### Lodge outings and visits")
        P("")
        for m in re.finditer(r'\{\s*"([\w#]+)"\s*,\s*Sc\(\s*"\w+"', b):
            sc = block_after(b, m.start())
            ls = strings(sc)[2:]
            hm = re.search(r'Sc\(\s*"\w+"\s*,\s*(\w+)\(', sc)
            if hm:   # a scene built by a helper (e.g. BramYard(extra)): its lines, then the extra line
                fm = re.search(r'static string\[\] %s\(' % hm.group(1), inv)
                body = ""
                if fm:
                    pe = fm.end() - 1 + len(block_after(inv, fm.end() - 1))
                    body = block_after(inv, pe)
                ls = strings(body) + ls
            P("**%s**" % m.group(1).replace("_", " ").capitalize())
            P("")
            for l in scene_lines(ls, name, names):
                P(l)
            P("")

    ll = read("Screens/LodgeLines.cs")
    for label, pat in (("Ball-game results", r'\{\s*"%s"\s*,\s*new\[\]\s*\{\s*"'), ("Bathhouse", r'\{\s*"%s"\s*,\s*new\[\]\s*\{\s*L\(')):
        for m in re.finditer(pat % re.escape(hid), ll):
            sec = ll[:m.start()].rfind("Dictionary<string, string[]> Match") > ll[:m.start()].rfind("Line[]> Bath")
            if label == "Ball-game results" and not sec: continue
            P("### Lodge: %s" % label)
            P("")
            for s in strings(block_after(ll, m.start()))[1:]:
                P("- " + s)
            P("")
            break
    allpos = ll.find("Line[][]> All")
    m = re.search(r'\{\s*"%s"\s*,\s*new\[\]\s*\{\s*\n\s*new\[\]' % re.escape(hid), ll[allpos:])
    if m:
        P("### Lodge: things he says around the city")
        P("")
        for s in strings(block_after(ll, allpos + m.start()))[1:]:
            P("- " + s)
        P("")

    for m in re.finditer(r'public static readonly Line\[\] (\w+)\s*=', ll):
        if not m.group(1).lower().startswith(hid[:4]): continue
        words = re.sub(r"([A-Z])", r" \1", m.group(1)).split()
        P("### Lodge: at his home (%s)" % " ".join(words[1:]).lower())
        P("")
        for s in strings(block_after(ll, m.end())):
            P("- " + s)
        P("")

    lc = read("Screens/LodgeCityScreen.cs")
    for m in re.finditer(r'new Hangout \{ id = "(\w+)"[^\n]*members = new\[\] \{([^}]*)\}', lc):
        if '"%s"' % hid not in m.group(2): continue
        hb = block_after(lc, m.start() + len("new Hangout "))
        P("### Lodge hangout: %s (with %s)" % (m.group(1).replace("_", " "), ", ".join(names.get(x, x) for x in re.findall(r'"(\w+)"', m.group(2)) if x != hid)))
        P("")
        for hm in re.finditer(r'HangLine\("(\w+)",\s*Emotion\.\w+,\s*"((?:[^"\\]|\\.)*)"', hb):
            P("**%s:** %s" % (names.get(hm.group(1), hm.group(1)), unq(hm.group(2))))
        P("")

    chap = {}
    for c in forms:
        for s in d["stories"]:
            if not s["id"].startswith("stage_"): continue
            n = sum(1 for l in s["lines"] if l.get("speaker") == c["id"])
            if n:
                ch = s["id"][6:].split("-")[0]
                chap[ch] = chap.get(ch, 0) + n
    P("### Campaign")
    P("")
    if chap:
        P("Speaks in chapters " + ", ".join("%s (%d lines)" % kv for kv in sorted(chap.items(), key=lambda kv: int(kv[0]) if kv[0].isdigit() else 99)) + ".")
    else:
        P("Has no lines in the campaign.")
    P("")
    print("\n".join(out))


if __name__ == "__main__":
    main()
