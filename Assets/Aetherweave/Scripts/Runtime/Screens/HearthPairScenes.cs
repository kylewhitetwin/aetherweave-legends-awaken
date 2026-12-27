using Unity.Scripting.LifecycleManagement;
using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// Pair scenes and written banter (owner, 26 Dec 2026: "The Hearth plan", step 6; the approved text is in the review doc under
    /// "Pair scenes"). A pair has three scenes, a small arc of meeting, friction and friendship. Each opens once the two have done
    /// that many of their own pair favours together (Favours.PairCount) and both have the bond for it. They are listed under
    /// "With ..." in either hero's Spend time, don't use up the day's invitation, and give both heroes bond the first time.
    ///
    /// Lines use the outings' marks (Sc in LodgeInviteScenes.cs): the first hero's lines are bare ("H:"), the second's are
    /// "@id|H:". Part of LodgeCityScreen for that parser only; nothing here is the 3D city's.
    /// </summary>
    public partial class LodgeCityScreen
    {
        public const int PairBond = 60;

        class PairScene { public string title, place; public bool day, dusk, night; public HangLine[] lines; }

        class PairSet
        {
            /// <summary>The two card ids, and the stage their scenes wait for (null: none).</summary>
            public string a, b, need;
            public PairScene[] scenes;
            /// <summary>Written banter by the hearth: who speaks first (his id), his line, and the other's answer.</summary>
            public string[][] banter;
            /// <summary>How many of their scenes you must have watched before a banter line can come up (0 unless listed here by index).</summary>
            public Dictionary<int, int> banterAfter = new Dictionary<int, int>();
        }

        /// <summary>One pair scene as Spend time offers it. outing is its save key.</summary>
        public class PairOption : InviteOption { public string partner; public int number; }

        /// <summary>The bond both heroes need for scenes 1, 2 and 3 (owner, 26 Dec).</summary>
        static int PairBondNeed(int number) { return number + 1; }

        [NoAutoStaticsCleanup] static readonly List<PairSet> Pairs = BuildPairs();

        static List<PairSet> BuildPairs()
        {
            var kusiTavi = new PairSet
            {
                a = "kusi", b = "tavi", need = "9-16",   // Kusi first sees Tonatitlan at 9-16
                scenes = new[]
                {
                    new PairScene { title = "Eleven to nothing", place = "The Palace Stair", day = true, lines = Sc("kusi",
                        "~Morning at the Palace Stair. Tavi comes down it three steps at a time, with a painted message under his arm. At the bottom, Kusi is bent over with his hands on his knees.",
                        "H:There he is! Eleven. That's eleven!",
                        "@tavi|C:Eleven what? Is somebody hurt?",
                        "~Kusi straightens up and puts one hand behind his back. He isn't quick enough. There's a cord in it, with a row of little knots.",
                        "@tavi|C:What's that?",
                        "E:It's a list. Of things.",
                        "@tavi|C:What things?",
                        "E:...Races.",
                        "~Tavi looks at the cord. Then he looks up the hill, and back at the cord.",
                        "@tavi|U:We've been RACING?",
                        "N:Since the full moon. You take the roofs and I take the road. I didn't like to say. You might have tried harder.",
                        "@tavi|S:Eleven races. ...Who's winning?",
                        "E:Well. It depends how you count.",
                        "@tavi|S:How do YOU count?",
                        "E:Eleven to nothing. ...To you.",
                        "?Tavi turns to you. He's trying very hard not to look pleased.|\"You didn't notice?\"|\"Ask him why he kept going.\"",
                        "1>@tavi|H:I didn't know I was PLAYING! ...Eleven! I've got to tell my father. No. I've got to tell everyone.",
                        "2>H:Because he's good! On the great road there's nobody beside you. There's just the next station. I'd forgotten what it's like, having somebody to lose to.",
                        "~Tavi bounces once on his toes. Then he stops, and his ears go pink.",
                        "@tavi|E:There's an old conch-blower, up on the temple. I race him every morning. ...He doesn't know, either.",
                        "U:You do it TOO?",
                        "@tavi|H:Four hundred wins.",
                        "~For a moment neither of them says anything. It may be the first time.",
                        "H:Tomorrow, then. A proper one. You'll know about it and everything.",
                        "@tavi|S:Then we start again from nothing. It doesn't count if the other one doesn't know.",
                        "C:What about the conch-blower?",
                        "@tavi|E:...We're not talking about the conch-blower.",
                        "~He's gone, straight up the wall and over the roof. Kusi sets off after him at a run, in the wrong direction.") },
                    new PairScene { title = "The second bridge", place = "The West Gate", dusk = true, lines = Sc("kusi",
                        "~Sundown at the West Gate. Tavi stands in the middle of the road, holding his staff in both hands. He isn't bouncing.",
                        "@tavi|A:He had one message. ONE. There's a baby in the lower city with a fever, and the healer's out in the far fields. I gave it to him myself. He said he knew the road.",
                        "~Kusi comes through the arch at a jog. He sees Tavi's face, and slows down.",
                        "H:She's coming! She's got her bag, she's right behind me, she's...",
                        "@tavi|A:The sun's DOWN.",
                        "C:It's only just down.",
                        "@tavi|A:I'd have been there and back twice! You stopped. A farmer saw you, sitting at the second bridge.",
                        "S:...Yes. I stopped.",
                        "@tavi|A:You don't STOP! You run until it's out of your hands! If it's late, it isn't a message any more. It's just bad news!",
                        "~Kusi opens his mouth. For once, nothing comes out of it.",
                        "D:That's the thing I'm afraid of. You ought to know that. It's the only thing.",
                        "@tavi|S:Then why did you stop?",
                        "~Kusi looks at his feet. There's a puddle round them. His tunic is wet to the chest.",
                        "?Tavi hasn't noticed.|\"Kusi, why are you wet?\"|\"Tavi. Look at his tunic.\"",
                        "1>E:There was a boy in the canal, under the second bridge. He'd gone in after a ball. ...I don't like water. There wasn't time to not like it.",
                        "2>@tavi|C:...You don't even like canoes.",
                        "2>E:There was a boy under the second bridge. He'd gone in after a ball. It isn't very deep. It is if you're small.",
                        "~Tavi's ears go slowly down.",
                        "@tavi|D:You could have SAID.",
                        "D:You were right, though. It was late. He was in the water, and it was late. They're both true. I hate that.",
                        "~Tavi turns his staff round in his hands.",
                        "@tavi|D:I'd have been on time. ...I'd have gone straight over that bridge. I don't look down when I've got a message. I'd never have known he was there.",
                        "~Neither of them seems to like that very much.",
                        "S:At home, nobody runs the whole road. You run your piece as hard as you can, because somebody's waiting at the end of it. Then he runs his. So if one of you has to stop, the message doesn't.",
                        "@tavi|S:Two runners. For one message.",
                        "N:It's not because one of them's slow.",
                        "~Tavi thinks about it. It takes him nearly three breaths.",
                        "@tavi|S:...Next time, I'm at the second bridge.",
                        "~A torch comes along the causeway, moving fast. It's the healer. She lifts one hand as she goes by, and doesn't stop.",
                        "H:She's quick, isn't she? ...I could beat her.",
                        "@tavi|H:No, you couldn't.",
                        "~The baby's fever breaks before midnight. Tavi is first with the news. He takes it straight to Kusi.") },
                    new PairScene { title = "Somebody at the other end", place = "The West Gate", night = true, lines = Sc("kusi",
                        "~Night on the canal road. The old ceiba stands between you and the West Gate, black against the stars. Something in it says \"hoo\".",
                        "@tavi|E:The gate wants the watch list by midnight. I could go round. It's only twice as far.",
                        "~Kusi is looking up at the tree with great interest.",
                        "C:What's in it?",
                        "@tavi|D:Owls.",
                        "C:How many?",
                        "@tavi|D:ALL of them.",
                        "~Kusi doesn't laugh. He looks at the tree, and then at the road on the far side of it.",
                        "S:Well, it's two pieces, isn't it? I can take it past the tree. That's one. Or I can go and stand on the other side, and then you'd have somebody to run to. They're both proper pieces.",
                        "~Tavi is quiet for a long time.",
                        "@tavi|S:...The other side. Stand where I can see you.",
                        "N:You won't see me. It's dark. You'll hear me, though.",
                        "~That has never been in doubt. He jogs off under the branches, talking. His voice gets smaller and smaller, but it doesn't stop.",
                        "H:...so the THIRD station has the good soup, but you have to ask about the chili, because one time...",
                        "?Tavi's holding his staff so tightly that it shakes.|\"I'll walk on the tree side.\"|\"He's still on the soup.\"",
                        "1>@tavi|S:You did that before. ...No. Stay here. I'd like somebody at this end, too.",
                        "2>@tavi|S:He's not going to stop, is he? He's just going to keep going until I get there. ...All right. All right!",
                        "~He runs. Overhead, something very large opens its wings. Tavi's tail goes out straight, and he doesn't look up.",
                        "H:...and LOOK at the sky, it's a good one! Not the stars! Look in between! In the dark bits!",
                        "~Halfway across, Tavi looks up.",
                        "@tavi|U:...There's a LLAMA! In the SKY!",
                        "~By the time you catch up, the list has been delivered, and they're both lying flat on their backs in the middle of the causeway, out of breath.",
                        "N:Those are her eyes. That dark bit's her baby.",
                        "@tavi|N:I always thought the dark bits were owls.",
                        "H:Some of them are owls.",
                        "~Tavi laughs until he gets the hiccups.",
                        "@tavi|H:So who won?",
                        "H:Nobody! It was one message. You can't win half of it.",
                        "@tavi|C:Then what goes on the cord?",
                        "~Kusi takes out the cord and ties something new at the end of it: two strands, each one through the other.",
                        "E:That one's not a number. It means \"there was somebody at the other end\". It's one of the old knots. ...I'm almost sure.",
                        "~Tavi holds the end of the cord up against the sky, and looks at it for a while.",
                        "@tavi|N:The conch-blower gets up soon.",
                        "H:Does he know yet?",
                        "@tavi|H:No.",
                        "~They look at each other. Then they're both running.") },
                },
                banter = new[]
                {
                    new[] { "kusi", "Left at the fish stall. I've got it now.", "The fish stall moved." },
                    new[] { "kusi", "Palace to the West Gate, three hundred breaths!", "You talked for two hundred of them." },
                    new[] { "tavi", "Who tied a knot in my sash?", "It says \"lunch\"." },
                    new[] { "kusi", "Does this city have any stairs that only go down?", "Not when you're late." },
                    new[] { "tavi", "Twelve owls last night. I counted.", "Did you say hello?" },
                },
            };
            kusiTavi.banterAfter[4] = 3;   // the owls: only after "Somebody at the other end"
            return new List<PairSet> { kusiTavi };
        }

        static PairSet PairOf(string x, string y)
        {
            x = Game.Card(x); y = Game.Card(y);
            return Pairs.Find(p => (p.a == x && p.b == y) || (p.a == y && p.b == x));
        }

        static string PairKey(PairSet p, int number) { return "pair:" + Favours.PairKey(p.a, p.b) + "#" + number; }

        static bool PairSeen(PairSet p, int number) { return Game.Save.seenScenes != null && Game.Save.seenScenes.Contains(PairKey(p, number)); }

        static int PairsWatched(PairSet p) { int n = 0; for (int i = 1; i <= p.scenes.Length; i++) if (PairSeen(p, i)) n++; return n; }

        static CharacterData OwnedCard(string card) { return Game.OwnedCharacters().Find(c => Game.Card(c.id) == card); }

        /// <summary>The pairs written so far, as card ids (the tests, and the favours' pairs still to come).</summary>
        public static List<string[]> WrittenPairs() { return Pairs.ConvertAll(p => new[] { p.a, p.b }); }

        /// <summary>The pair scenes this hero shares with heroes you own, told from his side: his lines are his, the other's a guest's.
        /// why says what a shut one waits for: the story, favours together, or bond.</summary>
        public static List<PairOption> PairOptions(string heroId, bool withLines = true)
        {
            var list = new List<PairOption>();
            var c = Game.DB.Character(heroId);
            if (c == null || Game.Owned(c.id) == null) return list;
            var me = Game.Card(c.id);
            foreach (var p in Pairs)
            {
                if (p.a != me && p.b != me) continue;
                var other = OwnedCard(p.a == me ? p.b : p.a);
                if (other == null) continue;
                int bond = Mathf.Min(Game.Owned(c.id).bond, Game.Owned(other.id).bond), together = Favours.PairCount(p.a, p.b);
                for (int i = 0; i < p.scenes.Length; i++)
                {
                    var s = p.scenes[i];
                    int n = i + 1;
                    string why = p.need != null && !Game.Save.cleared.Contains(p.need) ? "(" + NeedLabel(p.need) + ")"
                        : together < n ? (n == 1 ? "(after a favour together)" : "(after " + n + " favours together)")
                        : bond < PairBondNeed(n) ? "(both at bond " + PairBondNeed(n) + ")" : "";
                    if (TestMode.On) why = "";   // TEST MODE (remove before release): every pair scene is open
                    var o = new PairOption { partner = other.id, number = n, outing = PairKey(p, n), name = s.title, place = s.place, why = why, seen = PairSeen(p, n),
                                             day = s.day, dusk = s.dusk, night = s.night, flashback = Hearth.Act2, lines = new List<SceneLine>() };
                    if (withLines)
                        foreach (var l in s.lines)
                        {
                            bool said = !string.IsNullOrEmpty(l.who);
                            bool his = said && l.who == me;
                            o.lines.Add(new SceneLine { who = his ? c.id : said ? other.id : "", guest = said && !his, name = said && !his ? other.ShortName : null, text = l.text, mood = l.mood, branch = l.branch, options = l.options });
                        }
                    list.Add(o);
                }
            }
            return list;
        }

        /// <summary>A pair scene watched to the end: ticked, with bond for both the first time. Returns what to say about it.</summary>
        public static string FinishPair(string heroId, PairOption o)
        {
            if (Game.Save.seenScenes == null) Game.Save.seenScenes = new List<string>();
            if (Game.Save.seenScenes.Contains(o.outing)) return "";
            Game.Save.seenScenes.Add(o.outing);
            Game.AddBond(heroId, PairBond); Game.AddBond(o.partner, PairBond);
            Game.Commit();
            return "+" + PairBond + " bond with " + Game.DB.Character(heroId).ShortName + " and " + Game.DB.Character(o.partner).ShortName;
        }

        /// <summary>A written exchange for two heroes by the hearth, or null when none is written (Act 2's come with the camp).</summary>
        public static List<HearthDay.Said> PairBanter(CharacterData x, CharacterData y, int roll)
        {
            var p = x == null || y == null || Hearth.Act2 ? null : PairOf(x.id, y.id);
            if (p == null || p.banter == null) return null;
            int watched = PairsWatched(p), after;
            var open = new List<string[]>();
            for (int i = 0; i < p.banter.Length; i++) if (!p.banterAfter.TryGetValue(i, out after) || watched >= after) open.Add(p.banter[i]);
            if (open.Count == 0) return null;
            var b = open[roll % open.Count];
            var first = Game.Card(x.id) == b[0] ? x : y;
            return new List<HearthDay.Said> { new HearthDay.Said { who = first, line = b[1] }, new HearthDay.Said { who = first == x ? y : x, line = b[2] } };
        }
    }
}
