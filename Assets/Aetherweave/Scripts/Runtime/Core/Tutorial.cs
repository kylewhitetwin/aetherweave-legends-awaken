using Unity.Scripting.LifecycleManagement;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>Features that open as the campaign goes on. Saves from before the tutorial have every feature open.</summary>
    public enum Feature { LevelUp, Summon, BuildTeam, Weapons, Skills, Shop, Login, Interact, Ascend, Towers, Events, Prism, Presets, Depths, Farm }   // Farm: Chinampa Fields (append-only)

    /// <summary>Which campaign stage opens which feature, and the gates the UI checks.</summary>
    public static class Unlocks
    {
        public class Rule
        {
            public Feature feature;
            public string stage, name, desc, scene, icon;
        }

        /// <summary>The unlock order. Stages are campaign stage ids; clearing the stage opens the feature. Each opens at the story beat that
        /// explains it, introduced by a hero the player has met (owner, 26 Dec): summoning, Build Team and the login the morning after
        /// the council makes Tezca the Weaver's keeper (1-3; owner, 27 Dec), the farm once the marigolds are picked (1-5; owner, 28 Dec), Ascension at 1-7, the festival at
        /// Cuica's Dance (1-8), the Fangforge at Ore for the Forge (1-9, Garrick), the Starlit Ascent at the end of Chapter 1 (1-11, Elden),
        /// team presets when the crew leaves (2-1), the market with Hildergrant (2-3).</summary>
        [NoAutoStaticsCleanup] public static readonly Rule[] Rules =
        {
            new Rule { feature = Feature.LevelUp, stage = "1-1", name = "Level up", icon = "heroes", desc = "Feed heroes dishes like Atole, or Train them with cacao beans, on the hero page's Stats tab." },
            new Rule { feature = Feature.Summon, stage = "1-3", name = "Summon", icon = "summon", scene = "tut_summon", desc = "Call new heroes on the banners. Your first ten summons are free." },
            new Rule { feature = Feature.BuildTeam, stage = "1-3", name = "Build Team", icon = "team", desc = "Choose your five heroes under Heroes > Build Team, or let Auto pick the strongest." },
            new Rule { feature = Feature.Weapons, stage = "1-9", name = "Fangforge and weapons", icon = "shop_armory", scene = "tut_forge", desc = "Forge weapons with Fang Crystals in Summon, and equip them on the Stats tab." },
            new Rule { feature = Feature.Skills, stage = "1-4", name = "Move levels", icon = "ev_story", scene = "tut_skills", desc = "Level Attack, Skill and Ultimate with Painted Codices on the hero page's Skills tab." },
            new Rule { feature = Feature.Shop, stage = "2-3", name = "Market", scene = "tut_market", icon = "nav_shop", desc = "Tickets, Atole and seeds, codices, Totems and daily deals." }, // 1-3 with the farm (owner, 22 Dec); its camp scene stays with 1-6
            new Rule { feature = Feature.Farm, stage = "1-5", name = "Chinampa Fields", scene = "tut_farm", icon = "ui_farm", desc = "Grow crops with your heroes and cook dishes that level them." },   // the Home button (owner, 22 Dec)
            new Rule { feature = Feature.Login, stage = "1-3", name = LoginUI.Title, icon = "login", desc = "Come by each day for gems and Fang Crystals." },
            new Rule { feature = Feature.Interact, stage = "1-6", name = "Hearth", icon = "nav_heroes", scene = "tut_camp", desc = "Visit your heroes at the Hearth (Heroes > Hearth) to raise their bond." },
            new Rule { feature = Feature.Events, stage = "1-8", name = "Dawnfeather Festival", icon = "nav_events", scene = "tut_events", desc = "The dawn feast is coming. Under Events: its own story, fights with goals to reach, a store and a game." },
            new Rule { feature = Feature.Ascend, stage = "1-7", name = "Ascension", icon = "shop_totems", scene = "tut_ascend", desc = "Spend Totems on a hero's Ascend tab to raise his rank." },
            new Rule { feature = Feature.Towers, stage = "1-11", name = "Starlit Ascent", icon = "nav_events", scene = "tut_towers", desc = "A tower of 100 floors for 3- and 4-star heroes, under Towers at Home. Every fifth floor pays well." },
            new Rule { feature = Feature.Prism, stage = "3-3", name = "Prism Spire", icon = "nav_events", scene = "tut_prism", desc = "A tower of 50 floors where each floor allows only one element." },
            new Rule { feature = Feature.Presets, stage = "2-1", name = "Team presets", icon = "team", scene = "tut_presets", desc = "Save up to ten teams on Build Team and switch before any battle." },
            new Rule { feature = Feature.Depths, stage = "3-6", name = "Serpent Roots", icon = "nav_events", scene = "tut_depths", desc = "A daily dungeon, under Towers at Home, with relics in its depths." },
        };

        public static Rule Of(Feature f)
        {
            foreach (var r in Rules) if (r.feature == f) return r;
            return null;
        }

        /// <summary>True when the feature is open. A stage missing from the content never locks anything.</summary>
        public static bool Has(Feature f)
        {
            var s = Game.Save;
            if (s == null || s.allUnlocked || TestMode.On) return true;   // test mode opens every feature at once
            if (s.keptUnlocks != null && s.keptUnlocks.Contains(f.ToString())) return true;   // opened in the old campaign (25 Dec)
            var r = Of(f);
            if (r == null || Game.DB == null || Game.DB.Stage(r.stage) == null) return true;
            return s.cleared.Contains(r.stage);
        }

        public static string LockText(Feature f)
        {
            var r = Of(f);
            return r == null ? "Locked" : "Clear stage " + r.stage + " to unlock " + r.name;
        }

        /// <summary>For buttons: true if open; otherwise shows how to unlock it.</summary>
        public static bool Gate(Feature f)
        {
            if (Has(f)) return true;
            AudioManager.I.Sfx("click", 0.8f);
            GameRoot.I.Toast(LockText(f));
            return false;
        }

        /// <summary>The feature a screen needs, if any (checked by GameRoot.Navigate).</summary>
        public static Feature? ForScreen(ScreenId id, object arg)
        {
            switch (id)
            {
                case ScreenId.Summon: return Feature.Summon;
                case ScreenId.Team: return Feature.BuildTeam;
                case ScreenId.Interact: case ScreenId.InteractRoom: case ScreenId.Lodge3D: case ScreenId.HearthMap: case ScreenId.CityPlace: case ScreenId.BallCourt: case ScreenId.YourRoom: return Feature.Interact;
                case ScreenId.Shop: return Feature.Shop;
                case ScreenId.Farm: return Feature.Farm;
                case ScreenId.Events: return Feature.Events; // the tab opens with the festival (1-6); its tower cards stay locked until 2-4
                case ScreenId.Event: return Feature.Events;
                case ScreenId.Dungeon: return Feature.Depths;
                case ScreenId.Armory: return Feature.Weapons; // opens with the Fangforge (1-3)
                case ScreenId.Tower: { var t = arg as TowerData; return t != null && t.id == "prism" ? Feature.Prism : Feature.Towers; }
            }
            return null;
        }

        /// <summary>Features that are open but not yet announced.</summary>
        public static List<Rule> Unseen()
        {
            var l = new List<Rule>();
            if (TestMode.On) return l;   // test mode: no "new feature" announcements holding things up
            foreach (var r in Rules) if (Has(r.feature) && !Game.Save.unlockSeen.Contains(r.feature.ToString())) l.Add(r);
            return l;
        }

        public static void MarkSeen(Feature f)
        {
            var k = f.ToString();
            if (!Game.Save.unlockSeen.Contains(k)) { Game.Save.unlockSeen.Add(k); Game.Commit(); }
        }

        /// <summary>Covers a card with a lock and the stage that opens it. Taps on it show the hint.</summary>
        public static void Cover(RectTransform card, Feature f)
        {
            if (card == null || Has(f)) return;
            var veil = UI.Image(card, new Color(0.047f, 0.039f, 0.033f, 0.78f), UI.Rounded, "Locked");
            UI.Fill(veil.rectTransform);
            veil.raycastTarget = true;
            var le = veil.gameObject.AddComponent<UnityEngine.UI.LayoutElement>(); le.ignoreLayout = true;
            UI.Click(veil, () => Gate(f), false);
            var lk = UI.Image(veil.transform, Color.white, Game.DB.MenuIcon("lock"), "Lock");
            lk.preserveAspect = true; lk.raycastTarget = false;
            UI.Place(lk.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 24), new Vector2(72, 72));
            var t = UI.Text(veil.transform, LockText(f), 24, UI.GoldLight, TextAnchor.UpperCenter, true, FontStyle.Bold);
            UI.Place(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 1), new Vector2(0, -24), new Vector2(560, 70));
        }

        /// <summary>A small lock badge on a button (top bar tabs, Heroes tabs).</summary>
        public static void Badge(Component button, Feature f, float size = 28)
        {
            if (button == null) return;
            var old = button.transform.Find("LockBadge");
            if (Has(f)) { if (old != null) UnityEngine.Object.Destroy(old.gameObject); return; }
            if (old != null) return;
            var lk = UI.Image(button.transform, Color.white, Game.DB.MenuIcon("lock"), "LockBadge");
            lk.preserveAspect = true; lk.raycastTarget = false;
            UI.Place(lk.rectTransform, new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(-12, -10), new Vector2(size, size));
            var le = lk.gameObject.AddComponent<UnityEngine.UI.LayoutElement>(); le.ignoreLayout = true;
        }
    }

    /// <summary>
    /// The new player tutorial's game logic: lesson progress, the one-time beginner banner (nine 3-stars, then the
    /// 4-star the player picked) and the free Fangforge summon (that 4-star's signature weapon).
    /// The guided steps on screen live in TutorialCoach.
    /// </summary>
    public static partial class Tutorial
    {
        public const int Version = 1;

        static SaveData S { get { return Game.Save; } }

        /// <summary>Guidance is on: a save made with the tutorial, which hasn't skipped it.</summary>
        public static bool Active { get { return S != null && S.tutorialVersion >= 1 && !S.tutorialSkipped; } }
        public static bool Done(string id) { return S != null && S.tutDone.Contains(id); }
        public static void Finish(string id) { if (S != null && !S.tutDone.Contains(id)) { S.tutDone.Add(id); Game.Commit(); } }

        public static void Skip()
        {
            S.tutorialSkipped = true;
            foreach (var id in new[] { "prologue", "battle", "levelup", "summon", "forge", "hearth" }) if (!S.tutDone.Contains(id)) S.tutDone.Add(id);
            Game.Commit();
        }

        // ---------- the beginner banner ----------

        public const string BeginnerName = "The First Light";

        /// <summary>The beginner banner shows until its one ten-summon is used.</summary>
        public static bool BeginnerAvailable { get { return S != null && S.tutorialVersion >= 1 && !S.beginnerDone && Unlocks.Has(Feature.Summon); } }

        public static CharacterData Pick { get { return S != null && !string.IsNullOrEmpty(S.beginnerPick) ? Game.DB.Character(S.beginnerPick) : null; } }

        /// <summary>4-stars the player can choose: in the summon pool, not limited, not already owned.</summary>
        public static List<CharacterData> PickOptions()
        {
            var l = new List<CharacterData>();
            foreach (var c in Game.DB.characters)
                if (c != null && c.rarity == 4 && c.inGachaPool && !c.limited && Game.Owned(c.id) == null) l.Add(c);
            // every one of them owned already (test mode, or lucky): any of them, for his Totems, so the free summon is never stuck
            if (l.Count == 0) foreach (var c in Game.DB.characters) if (c != null && c.rarity == 4 && c.inGachaPool && !c.limited) l.Add(c);
            l.Sort((a, b) => string.Compare(a.displayName, b.displayName, StringComparison.Ordinal));
            return l;
        }

        /// <summary>One line on what a class does in a team, for the picker.</summary>
        public static string RoleLine(Role r)
        {
            switch (r)
            {
                case Role.Tank: return "Guardian: taunts and shields the team. You already have Tlachi, so a second Guardian makes battles slower but safer.";
                case Role.DPS: return "Striker: heavy damage. Bosses fall faster.";
                case Role.Afflictor: return "Afflictor: poisons and paralyzes. Poisoned enemies take more damage from everyone.";
                case Role.Controller: return "Controller: slows enemies and pushes their turns back.";
                case Role.Support: return "Support: raises the team's attack and energy.";
                case Role.Healer: return "Healer: keeps the team alive.";
                case Role.Vanguard: return "Duelist: fast critical hits and counterattacks.";
                case Role.Specialist: return "Specialist: adapts to the fight, and can use any class's weapons.";
            }
            return "";
        }

        /// <summary>The one ten-summon: nine 3-stars, then the chosen 4-star. Uses nothing and doesn't touch any banner's pity.</summary>
        public static List<PullResult> BeginnerPull()
        {
            var res = new List<PullResult>();
            var pick = Pick;
            if (pick == null || !BeginnerAvailable) return res;
            var pool = Gacha.Pool(Game.DB, 3);
            var rng = new System.Random();
            for (int i = 0; i < 9 && pool.Count > 0; i++) res.Add(new PullResult { hero = pool[rng.Next(pool.Count)], pullNumber = i + 1 });
            res.Add(new PullResult { hero = pick, featured = true, pullNumber = 10 });
            foreach (var r in res)
            {
                Gacha.Grant(r);
                Game.Save.history.Insert(0, r.hero.id);
                Game.Save.summons++;
            }
            while (Game.Save.history.Count > 60) Game.Save.history.RemoveAt(Game.Save.history.Count - 1);
            // the First Light carries the team's experience: the new hero joins at the team's level
            var h = Game.Owned(pick.id);
            if (h != null)
            {
                int top = 1;
                foreach (var oh in Game.Save.heroes) top = Mathf.Max(top, oh.level);
                h.level = Mathf.Max(h.level, top);
            }
            S.beginnerDone = true;
            Game.Commit();
            return res;
        }

        // ---------- the free Fangforge summon ----------

        public static bool FreeForge { get { return S != null && S.tutorialVersion >= 1 && !S.freeForgeDone && Unlocks.Has(Feature.Weapons); } }

        public static WeaponData SignatureOf(CharacterData c)
        {
            if (c == null) return null;
            foreach (var w in Game.DB.weapons) if (w != null && w.signatureOwner == c) return w;
            return null;
        }

        /// <summary>The free forging: the beginner 4-star's signature (or a normal roll if he has none).</summary>
        public static List<Weapons.Result> FreeForgePull()
        {
            var list = new List<Weapons.Result>();
            if (!FreeForge) return list;
            var w = SignatureOf(Pick);
            bool featured = w != null;
            if (w == null) w = Weapons.Roll(Game.Save.weaponPity, new System.Random(), out featured);
            list.Add(new Weapons.Result { weapon = w, featured = featured, label = Weapons.Grant(w) });
            Weapons.Record(w);
            S.freeForgeDone = true;
            Game.Commit();
            return list;
        }

        /// <summary>A 3-star class weapon for a hero (the equip lesson's second weapon).</summary>
        public static WeaponData ClassWeaponFor(CharacterData c)
        {
            if (c == null) return null;
            WeaponData best = null;
            foreach (var w in Game.DB.weapons)
                if (w != null && w.signatureOwner == null && !w.anyClass && w.forClass == c.Class && (best == null || w.rarity < best.rarity)) best = w;
            return best;
        }

        /// <summary>Guidance notices from game code (equipping, summoning) for the coach.</summary>
        [AutoStaticsCleanup] public static event Action<string> Signalled;
        public static void Signal(string name) { if (Signalled != null) Signalled(name); }
    }
}
