namespace Aetherweave
{
    /// <summary>What the event page says about the levels of a game that has three (Kyle, 28 Dec 2026).</summary>
    public class MiniLevel
    {
        public string name, line, clean;
        public int seconds;

        public static MiniLevel[] Of(MiniGameKind k)
        {
            var l = new MiniLevel[3];
            for (int i = 0; i < 3; i++)
                if (k == MiniGameKind.OneCut) { var v = OneCutGame.Levels[i]; l[i] = new MiniLevel { name = v.name, line = v.line, seconds = v.seconds, clean = v.perfects + " perfect cuts as well" }; }
                else { var v = RapidsGame.Levels[i]; l[i] = new MiniLevel { name = v.name, line = v.line, seconds = v.seconds, clean = "One bump or none" }; }
            return l;
        }

        public static string Finish(MiniGameKind k) { return k == MiniGameKind.OneCut ? "Last until first light" : "Reach the lake"; }
        public static string HowTo(MiniGameKind k)
        {
            return k == MiniGameKind.OneCut
                ? "Tap anywhere to cut a bat just before it reaches Lin.\nIts eyes glow when it means it.\nOne life. A cut at nothing costs him half a second.\nWin a level to open the next."
                : "Slide to steer, and tap on the beat.\nReach the lake to open the next level.";
        }
        /// <summary>The pictures behind the three cards: Resources/EventGame/(this)1 to 3.</summary>
        public static string Art(MiniGameKind k) { return k == MiniGameKind.OneCut ? "EventGame/cut_level" : "EventGame/rapids_level"; }
    }
}
