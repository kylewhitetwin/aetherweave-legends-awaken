using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>The minigame lab's screen (GameLab): the games on the left; what to play and how it feels on the right.</summary>
    public class GameLabScreen : GameScreen
    {
        public override bool ShowTopBar { get { return false; } }

        class Entry { public string name, about; public Action<RectTransform> setup; public Action play; public GameLab.Dial[] dials; }

        [AutoStaticsCleanup] static int picked;
        readonly List<Entry> games = new List<Entry>();

        public override void Build()
        {
            games.Clear();
            games.Add(new Entry { name = "Fishing", about = "Cast at the shadows, tap the bite, and hold to reel.", dials = GameLab.FishDials, setup = FishSetup, play = () => GameLab.Play(ScreenId.Fishing, null) });
            games.Add(new Entry { name = "Ball Court", about = "Choose who you play on the court itself.", dials = GameLab.CourtDials, play = () => GameLab.Play(ScreenId.BallCourt, null) });
            games.Add(new Entry { name = "Liar\u2019s Beans", about = "Guess how many beans are on the table, or call a liar.", dials = GameLab.BeanDials, play = () => GameLab.Play(ScreenId.LiarsBeans, null) });
            games.Add(new Entry { name = "Turkey Roundup", about = "Drive the turkeys into the pen before the time runs out.", dials = GameLab.TurkeyDials, play = () => GameLab.Play(ScreenId.TurkeyRoundup, null) });
            games.Add(new Entry { name = "Follow the Bean", about = "Keep your eye on the cup. Hildergrant is the last of five.", dials = GameLab.CupsDials, play = () => GameLab.Play(ScreenId.FollowTheBean, null) });
            games.Add(new Entry { name = "Drum Circle", about = "He drums, you answer, and the circle grows.", dials = GameLab.DrumDials, play = () => GameLab.Play(ScreenId.DrumCircle, null) });
            games.Add(new Entry { name = "Nilo's Mural", about = "Paint by Maya numbers. No hurry at all.", dials = GameLab.MuralDials, play = () => GameLab.Play(ScreenId.Mural, null) });
            games.Add(new Entry { name = "Thirsty Garden", about = "Slide the water to the beds, then cross the lily pond.", dials = GameLab.GardenDials, play = () => GameLab.Play(ScreenId.ThirstyGarden, null) });
            var kinds = new HashSet<MiniGameKind>();
            foreach (var e in Game.DB.events)
            {
                if (e == null || !e.HasGame || !kinds.Add(e.miniGame)) continue;
                var ev = e; games.Add(new Entry { name = e.miniGameName, about = "From the event " + e.displayName + ".", play = () => GameLab.Play(ScreenId.EventGame, ev) });
            }
            picked = Mathf.Clamp(picked, 0, games.Count - 1);
            var dark = UI.Image(root, new Color(0.075f, 0.055f, 0.042f, 1f), UI.White, "Back"); dark.raycastTarget = true; UI.Fill(dark.rectTransform);
            var back = UI.Button(root, "‹ Home", () => GameRoot.I.Navigate(ScreenId.Home), BtnStyle.Dark, 30); UI.Place((RectTransform)back.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(36, -16), new Vector2(210, 100));
            var t = UI.Text(root, "Minigame lab", 46, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold); UI.Place(t.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(280, -16), new Vector2(480, 100));
            var sub = UI.Text(root, "Only in Test mode. Nothing you play here counts.", 28, UI.Mute, TextAnchor.MiddleRight); sub.rectTransform.anchorMin = new Vector2(0, 1); sub.rectTransform.anchorMax = Vector2.one; sub.rectTransform.pivot = new Vector2(0.5f, 1); sub.rectTransform.offsetMin = new Vector2(780, -116); sub.rectTransform.offsetMax = new Vector2(-40, -16);
            List(); Setup();
        }

        void Again() { GameRoot.I.Navigate(ScreenId.GameLab); }

        void List()
        {
            var side = UI.Panel(root); side.raycastTarget = true; var r = side.rectTransform; r.anchorMin = Vector2.zero; r.anchorMax = new Vector2(0, 1); r.pivot = new Vector2(0, 0.5f); r.offsetMin = new Vector2(36, 24); r.offsetMax = new Vector2(500, -134);
            var list = UI.Scroll(UI.Fill(UI.Node("List", r), 16, 20, 16, 20), 12, 8); UI.AddScrollBar(list);
            for (int i = 0; i < games.Count; i++) { int k = i; UI.Size(UI.Button(list, games[i].name, () => { if (picked == k) return; picked = k; Again(); }, i == picked ? BtnStyle.Gold : BtnStyle.Dark, 30), -1, 108); }
        }

        void Setup()
        {
            var g = games[picked];
            var box = UI.Panel(root); box.raycastTarget = true; UI.Fill(box.rectTransform, 524, 134, 36, 24);
            var n = UI.Text(box.transform, g.name, 42, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold); Top(n.rectTransform, 40, -18, 420, 60);
            var a = UI.Text(box.transform, g.about, 27, UI.Mute, TextAnchor.MiddleLeft); Top(a.rectTransform, 40, -80, 420, 40);
            var play = UI.Button(box.transform, "Play", g.play, BtnStyle.Gold, 38); UI.Place((RectTransform)play.transform, Vector2.one, Vector2.one, new Vector2(-32, -20), new Vector2(360, 108));
            var list = UI.Scroll(UI.Fill(UI.Node("List", box.transform), 24, 146, 24, 24), 14, 10); UI.AddScrollBar(list);
            if (g.setup != null) g.setup(list);
            if (g.dials == null) { UI.Size(UI.Text(list, "It plays as it does in its event. Dials can be added when you want to tune it.", 28, UI.Ink, TextAnchor.MiddleLeft), -1, 80, 1); return; }
            UI.Size(UI.Text(list, "How it feels: 50 is how the game is now, 100 is twice that, 0 is half.", 28, UI.GoldLight, TextAnchor.MiddleLeft, false, FontStyle.Bold), -1, 56, 1);
            foreach (var d in g.dials) { var dial = d; GameRoot.SliderRow(list, d.name, GameLab.Set(d.key), v => GameLab.Put(dial.key, v)); }
            var row = UI.Node("Buttons", list); UI.HLayout(row, 16, 0, TextAnchor.MiddleLeft); UI.Size(row, -1, 104, 1);
            UI.Size(UI.Button(row, "Copy the numbers", () => { GUIUtility.systemCopyBuffer = GameLab.Words(g.name, g.dials); GameRoot.I.Toast("Copied: " + GameLab.Words(g.name, g.dials)); }, BtnStyle.Dark, 28), 360, 100);
            UI.Size(UI.Button(row, "All back to 50", () => { foreach (var d in g.dials) GameLab.Put(d.key, 0.5f); Again(); }, BtnStyle.Dark, 28), 320, 100);
        }

        static void Top(RectTransform r, float left, float top, float right, float height) { r.anchorMin = new Vector2(0, 1); r.anchorMax = Vector2.one; r.pivot = new Vector2(0.5f, 1); r.offsetMin = new Vector2(left, top - height); r.offsetMax = new Vector2(-right, top); }

        /// <summary>A row of things to choose from.</summary>
        void Choices(RectTransform list, string[] names, int on, Action<int> pick)
        {
            var row = UI.Node("Choices", list); UI.HLayout(row, 12, 0, TextAnchor.MiddleLeft); UI.Size(row, -1, 102, 1);
            for (int i = 0; i < names.Length; i++) { int k = i; UI.Size(UI.Button(row, names[i], () => { pick(k); Again(); }, i == on ? BtnStyle.Gold : BtnStyle.Dark, 26), names[i].Length > 10 ? 266 : 230, 100); }
        }

        void FishSetup(RectTransform list)
        {
            Choices(list, new[] { "The Canals", "The Lake", "The Seaside" }, GameLab.Spot, k => GameLab.Spot = k);
            var hours = new[] { -1, 6, 12, 18, 22 }; Choices(list, new[] { "Now", "Dawn", "Day", "Dusk", "Night" }, Mathf.Max(0, Array.IndexOf(hours, GameLab.Hour)), k => GameLab.Hour = hours[k]);
            var pals = Fishing.Pals(); var names = new List<string> { "On your own" }; var ids = new List<string> { "alone" };
            foreach (var c in pals) { names.Add(c.ShortName); ids.Add(Game.Card(c.id)); }
            if (GameLab.Pal == "") GameLab.Pal = ids[ids.Count > 1 ? 1 : 0];
            Choices(list, names.ToArray(), Mathf.Max(0, ids.IndexOf(GameLab.Pal)), k => GameLab.Pal = ids[k]);
        }
    }
}
