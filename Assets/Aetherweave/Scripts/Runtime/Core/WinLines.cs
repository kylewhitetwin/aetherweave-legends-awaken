using System.Collections.Generic;

namespace Aetherweave
{
    /// <summary>What a hero says when he was the best of a big fight (the results screen after a boss or a trial, Kyle 29 Dec).
    /// Text only. A hero without a line of his own uses his personality's.</summary>
    public static class WinLines
    {
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] static readonly Dictionary<string, string> Own = new Dictionary<string, string>
        {
            { "tezca", "Did you see that? Tell me you saw that!" },
            { "tezca_prince", "I wasn't scared. Well... only at the start." },
            { "hildergrant", "And that, Weaver, is why you never bet against me." },
            { "bartholomew", "I swore they would not pass. They did not." },
            { "elden", "Done. I believe I was in the middle of a page." },
            { "durgan", "HA! Brenna wants to go again. So do I!" },
            { "caelum", "Did I overdo it? Good." },
            { "aurelian", "We won that together. I only wore the crown." },
            { "vesper", "They never saw me. You did, though. Sharp eyes." },
            { "kael", "One cut." },
            { "brannoc", "The house stands. Now sit, all of you, and eat." },
            { "rowan", "We did it! And I didn't step on a single flower!" },
            { "marrek", "Smooth waters from here. You can thank me in pearls." },
            { "lucien", "A noble fight. I shall bow to them once they wake up." },
            { "noct", "Their requiem was short. I'll write them a longer one." },
            { "ishan", "The stars said we'd win! I checked. Twice!" },
            { "griff", "Heh! Fight's free today. Tomorrow I charge double." },
            { "thane", "They pushed. I stayed. That is all it takes." },
            { "lumen", "I feel a new song coming. Only fifty verses, promise." },
            { "garrick", "Not a dent in it! ...All right, one dent. Good story, though." },
            { "pip", "Did I do it right? I did it right! Great Warrior Weaver, look!" },
            { "toma", "Everyone's still here. That's all I wanted." },
            { "bram", "Still undefeated! Who's next? Come on, who's next?" },
            { "hector", "Nobody got past me. Tell my father. Please tell my father!" },
            { "reyn", "Clean work. No tracks left to follow." },
            { "finn", "Ha! Did they run from me, or from the smile?" },
            { "jasper", "Special delivery! One victory, signed and sealed!" },
            { "ozric", "The bog sends its regards. So does the second cup." },
            { "corin", "We won. Now line up, all of you. Yes, you too, Bram." },
            { "kesh", "Told you. The darts were for them." },
            { "tavi", "I was scared the whole time. Ran in anyway. Good, right?" },
            { "renzo", "All that fighting, and nobody's had lunch. Come here." },
            { "nilo", "Hold that pose, everyone! This one's going on a wall." },
            { "tzayul", "Hear ye, hear ye! We won! ...Was that loud enough?" },
            { "breno", "Heads, we win. Tails, we also win. My favorite coin." },
            { "lanu", "It's over? Good. I'm going back to my tree." },
            { "pizo", "I smelled that win coming three waves ago." },
            { "ollin", "Is everyone all right? Count again. ...Good. Once more." },
            { "kemmet", "Weighed, and found wanting. Rest well, all the same." },
            { "ari", "HA! Small crew, big splash! That's how you do it!" },
            { "lin", "My watch, my blade, my choice. It was a good one." },
            { "xico", "Tlaxcatlan doesn't kneel. Now they know it, too." },
            { "cuica", "Go on, clap. You know you want to." },
            { "kusi", "I'm running this news all the way home! Third bridge, singing rock, everywhere!" },
        };

        public static string For(CharacterData c)
        {
            if (c == null) return "";
            string s;
            if (Own.TryGetValue(c.id, out s) || Own.TryGetValue(Game.Card(c.id), out s)) return s;
            switch (c.personality)
            {
                case Personality.Cheerful: return "We did it! Let's do it again!";
                case Personality.Stoic: return "It's done. Good work.";
                case Personality.Brooding: return "They should have stayed home.";
                case Personality.Fierce: return "Ha! Is that all they had?";
                case Personality.Suave: return "I do hope you were watching.";
                case Personality.Gracious: return "Well fought, everyone. Thank you.";
                case Personality.Honorable: return "I gave my word, and I kept it.";
                default: return "Easy. You owe me a drink.";
            }
        }
    }
}
