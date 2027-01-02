using Unity.Scripting.LifecycleManagement;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    public class HeroStats
    {
        public int hp, atk, def, spd;
        public int Power { get { return Mathf.RoundToInt(hp / 8f + atk * 2.2f + def * 1.5f + spd * 2f); } }
    }

    /// <summary>Game state: the loaded database, the player's save and the rules that act on them.</summary>
    public static partial class Game
    {
        const string SaveKey = "aetherweave.save.v1";
        [AutoStaticsCleanup] public static GameDatabase DB { get; private set; }
        [AutoStaticsCleanup] public static SaveData Save { get; private set; }
        [AutoStaticsCleanup] public static event Action Changed;

        public static bool Load()
        {
            DB = Resources.Load<GameDatabase>("GameDatabase");
            if (DB == null) return false;
            string json = PlayerPrefs.GetString(SaveKey, "");
            Save = null;
            if (!string.IsNullOrEmpty(json))
            {
                try { Save = JsonUtility.FromJson<SaveData>(json); } catch (Exception) { Save = null; }
            }
            if (Save == null || Save.heroes == null || Save.heroes.Count == 0) { KeepUnread(json); Save = NewSave(); }
            while (Save.team.Count < 5) Save.team.Add("");
            if (!IsCurrentFormat(Save))
            {
                Debug.Log("Aetherweave: save is from an older prototype format; starting a new game.");
                KeepUnread(json);
                Save = NewSave();
                Commit();
            }
            AfterLoad();
            return true;
        }

        /// <summary>A save this build can't use is kept under its own key before a new game overwrites it, so it can still be recovered.</summary>
        static void KeepUnread(string json)
        {
            if (string.IsNullOrEmpty(json)) return;
            PlayerPrefs.SetString(SaveKey + ".unreadable", json);
            PlayerPrefs.Save();
        }

        public static SaveData NewSave()
        {
            var s = new SaveData { staminaUtc = true, beansDeflated = true, campaign = CampaignVersion, weaponScale = 1, ascensionScale = 1, gems = DB.startingGems, gold = DB.startingGold, created = DateTime.Now.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), migrated = SaveFormat, fangCrystals = 3, economy = EconomyVersion, tutorialVersion = Tutorial.Version };
            foreach (var c in DB.startingHeroes)
            {
                if (c == null) continue;
                s.heroes.Add(new HeroSave { id = c.id });
            }
            // the team: healers in the back row (slots 3 and 4), everyone else in front, in list order
            while (s.team.Count < 5) s.team.Add("");
            foreach (var c in DB.startingHeroes)
            {
                if (c == null) continue;
                bool back = c.Class == Role.Healer;
                int from = back ? 3 : 0, to = back ? 5 : 3, at = -1;
                for (int i = from; i < to && at < 0; i++) if (s.team[i] == "") at = i;
                for (int i = 0; i < 5 && at < 0; i++) if (s.team[i] == "") at = i;
                if (at >= 0) s.team[at] = c.id;
            }
            return s;
        }

        public static void Reset() { Save = NewSave(); Commit(); }

        /// <summary>1: a summon costs 100 gems instead of 160, so older gem balances are scaled by 0.625 once.</summary>
        public const int EconomyVersion = 1;

        /// <summary>The campaign version new saves start in (SaveData.campaign).</summary>
        public const int CampaignVersion = 14;   // 3: Chapter I has 11 missions, not 16; 4: Chapter II has 10, not 16; 5: Chapter III has 12, not 17; 6: Chapter 4 has 15; 7: Chapter 5 has 12; 8: Chapter 5 has 11; 9: Chapter 6 has 11; 10: Chapter 7 has 10; 11: Chapter 8 has 12; 12: Chapter 9 has 11; 13: Chapter 10 has 14, with One Day and The Whole Evening first; 14: Chapter 11 is the longer siege, 30 missions with new ones among them

        /// <summary>The story restarts in the new campaign (owner, 25 Dec): old stage clears, stars and seen intros go, the features
        /// they had opened stay open, and a player who had got anywhere gets a thank-you mail. Heroes, gear and currency are kept.</summary>
        static void RestartCampaign()
        {
            if (Save.keptUnlocks == null) Save.keptUnlocks = new List<string>();
            foreach (var r in Unlocks.Rules)
                if (r != null && Save.cleared.Contains(r.stage) && !Save.keptUnlocks.Contains(r.feature.ToString())) Save.keptUnlocks.Add(r.feature.ToString());
            bool played = Save.cleared.Count > 1;
            System.Predicate<string> campaignId = id => !string.IsNullOrEmpty(id) && System.Text.RegularExpressions.Regex.IsMatch(id, @"^\d+-\d+$");
            Save.cleared.RemoveAll(campaignId);
            Save.seenIntros.RemoveAll(campaignId);
            Save.stageStars.RemoveAll(p => p == null || campaignId(p.id));
            Save.campaign = CampaignVersion;
            if (played) MailSys.DeliverOnce(MailSys.CampaignRestart);
        }

        /// <summary>Chapters I to III lost their filler missions (Kyle, 28 Dec) and the ones after them moved up. A save keeps its
        /// clears, stars and seen intros under the new numbers. Each chapter runs once, for saves from before its cut.</summary>
        static void RenumberChapters()
        {
            if (Save.campaign < 3) Renumber("1-8 1-10 1-11 1-12 1-14", "1-9>1-8 1-13>1-9 1-15>1-10 1-16>1-11");
            if (Save.campaign < 4) Renumber("2-3 2-4 2-6 2-7 2-9 2-15", "2-5>2-3 2-8>2-4 2-10>2-5 2-11>2-6 2-12>2-7 2-13>2-8 2-14>2-9 2-16>2-10");
            if (Save.campaign < 5) Renumber("3-4 3-6 3-9 3-12 3-14", "3-5>3-4 3-7>3-5 3-8>3-6 3-10>3-7 3-11>3-8 3-13>3-9 3-15>3-10 3-16>3-11 3-17>3-12");
            if (Save.campaign < 6) Renumber("4-2 4-3 4-11 4-13 4-15 4-18 4-20", "4-4>4-2 4-5>4-3 4-6>4-4 4-7>4-5 4-8>4-6 4-9>4-7 4-10>4-8 4-12>4-9 4-14>4-10 4-16>4-11 4-17>4-12 4-19>4-13 4-21>4-14 4-22>4-15");
            if (Save.campaign < 7) Renumber("5-3 5-5 5-6 5-9 5-13 5-15", "5-4>5-3 5-7>5-4 5-8>5-5 5-10>5-6 5-11>5-7 5-12>5-8 5-14>5-9 5-16>5-10 5-17>5-11 5-18>5-12");
            if (Save.campaign < 8) Renumber("5-8", "5-9>5-8 5-10>5-9 5-11>5-10 5-12>5-11");
            if (Save.campaign < 9) Renumber("6-2 6-3 6-5 6-7 6-9 6-13 6-16", "6-4>6-2 6-6>6-3 6-8>6-4 6-10>6-5 6-11>6-6 6-12>6-7 6-14>6-8 6-15>6-9 6-17>6-10 6-18>6-11");
            if (Save.campaign < 10) Renumber("7-3 7-4 7-6 7-9 7-10 7-13 7-14", "7-5>7-3 7-7>7-4 7-8>7-5 7-11>7-6 7-12>7-7 7-15>7-8 7-16>7-9 7-17>7-10");
            if (Save.campaign < 11) Renumber("8-2 8-3 8-5 8-8 8-11 8-13 8-17", "8-4>8-2 8-6>8-3 8-7>8-4 8-9>8-5 8-10>8-6 8-12>8-7 8-14>8-8 8-15>8-9 8-16>8-10 8-18>8-11 8-19>8-12");
            if (Save.campaign < 12) Renumber("9-2 9-3 9-5 9-7 9-11", "9-4>9-2 9-6>9-3 9-8>9-4 9-9>9-5 9-10>9-6 9-12>9-7 9-13>9-8 9-14>9-9 9-15>9-10 9-16>9-11");
            if (Save.campaign < 13) Renumber("10-3 10-4 10-8 10-9", "10-1>10-3 10-2>10-4 10-5>10-5 10-6>10-6 10-7>10-7 10-10>10-8 10-11>10-9 10-12>10-10 10-13>10-11 10-14>10-12 10-15>10-13 10-16>10-14");
            if (Save.campaign < 14) Renumber("11-2 11-4 11-6 11-8 11-11 11-25", "11-3>11-2 11-5>11-3 11-7>11-4 11-9>11-6 11-10>11-7 11-12>11-9 11-13>11-10 11-14>11-11 11-15>11-12 11-16>11-14 11-17>11-16 11-18>11-17 11-24>11-25");
            Save.campaign = CampaignVersion;
        }

        static void Renumber(string cut, string moves)
        {
            var gone = new HashSet<string>(cut.Split(' '));
            var moved = new Dictionary<string, string>();
            foreach (var m in moves.Split(' ')) { var p = m.Split('>'); moved[p[0]] = p[1]; }
            System.Func<string, string> now = id => { string to; return id != null && moved.TryGetValue(id, out to) ? to : id != null && gone.Contains(id) ? null : id; };
            foreach (var l in new[] { Save.cleared, Save.seenIntros })
                for (int i = l.Count - 1; i >= 0; i--) { var to = now(l[i]); if (to == null) l.RemoveAt(i); else l[i] = to; }
            Save.stageStars.RemoveAll(p => p == null || now(p.id) == null);
            foreach (var p in Save.stageStars) p.id = now(p.id);
        }

        /// <summary>Small fix-ups for saves made by earlier builds. Safe to run on every load.</summary>
        static void AfterLoad()
        {
            bool changed = false;
            if (Save.formPicks == null) Save.formPicks = new List<FormPick>();
            // summoning, Build Team and the login moved from 1-2 to 1-3 (owner, 27 Dec): a save that had already met them keeps them
            if (Save.cleared.Contains("1-2") && !Save.cleared.Contains("1-3"))
                foreach (var f in new[] { "Summon", "BuildTeam", "Login" })
                    if (Save.unlockSeen.Contains(f) && !Save.keptUnlocks.Contains(f)) { Save.keptUnlocks.Add(f); changed = true; }
            // the farm moved from 1-3 to 1-5 and Ascension from 1-5 to 1-7 (owner, 28 Dec): the same
            if (Save.cleared.Contains("1-3") && !Save.cleared.Contains("1-5") && Save.unlockSeen.Contains("Farm") && !Save.keptUnlocks.Contains("Farm")) { Save.keptUnlocks.Add("Farm"); changed = true; }
            if (Save.cleared.Contains("1-5") && !Save.cleared.Contains("1-7") && Save.unlockSeen.Contains("Ascend") && !Save.keptUnlocks.Contains("Ascend")) { Save.keptUnlocks.Add("Ascend"); changed = true; }
            // shifts: saves from before the prince joined gain him (his card keeps its bond)
            if (DB.Character(PrinceId) != null && Owned(PrinceId) == null) { AddHero(PrinceId); changed = true; }
            NormalizeForms();
            // gold became cacao beans and every price and reward was divided by 10 (owner, 26 Dec): the old wallet shrinks the same, once
            if (!Save.beansDeflated) { Save.gold = Mathf.RoundToInt(Save.gold / 10f); Save.beansDeflated = true; changed = true; }
            // stamina used to count in local time: move an old stamp to UTC once
            if (!Save.staminaUtc)
            {
                if (Save.staminaStamp > 0) Save.staminaStamp -= (DateTime.Now - DateTime.UtcNow).Ticks;
                Save.staminaUtc = true;
                changed = true;
            }
            // the new two-act campaign (owner, 25 Dec): progress in the old campaign restarts at 1-1, once
            if (Save.campaign < 2) { RestartCampaign(); changed = true; }
            else if (Save.campaign < CampaignVersion) { RenumberChapters(); changed = true; }
            // weapons now climb to +10 at half the step: double old ranks once, so every weapon keeps its power
            if (Save.weaponScale < 1)
            {
                foreach (var w in Save.weapons) if (w != null) w.asc = Mathf.Min(WeaponData.MaxAscension, w.asc * 2);
                Save.weaponScale = 1;
                changed = true;
            }
            // every hero now climbs 20 ranks (Kyle, 30 Dec): old ranks keep their share of the climb, once
            if (Save.ascensionScale < 1)
            {
                foreach (var h in Save.heroes)
                {
                    var hc = h != null ? DB.Character(h.id) : null;
                    if (hc != null) Ascension.ConvertRank(hc.rarity, ref h.stars, ref h.awakening);
                }
                TestMode.ConvertKeptRanks();
                Save.ascensionScale = 1;
                changed = true;
            }
            if (Save.economy < EconomyVersion)
            {
                Save.gems = Mathf.RoundToInt(Save.gems * 0.625f);
                Save.economy = EconomyVersion;
                changed = true;
            }
            // signatures now fit their own hero only: take them off anyone else
            foreach (var h in Save.heroes)
            {
                if (string.IsNullOrEmpty(h.weapon)) continue;
                var d = Weapons.Data(Weapons.Item(h.weapon));
                var c = DB.Character(h.id);
                if (d != null && c != null && !d.CanEquip(c)) { h.weapon = ""; changed = true; }
            }
            // saves from before the tutorial keep their progress: every feature open, no guidance
            if (Save.tutorialVersion < 1)
            {
                Save.tutorialVersion = Tutorial.Version;
                Save.allUnlocked = true; Save.tutorialSkipped = true; Save.beginnerDone = true; Save.freeForgeDone = true;
                foreach (var r in Unlocks.Rules) if (!Save.unlockSeen.Contains(r.feature.ToString())) Save.unlockSeen.Add(r.feature.ToString());
                changed = true;
            }
            if (FixCostumes()) changed = true;
            if (Farm.AfterLoad(Save)) changed = true;   // Wild Tonics become Atole
            if (Relics.ConvertAll(Save)) changed = true;   // relics overhaul: old relics get a type, +0
            if (Save.heroRewards == null) Save.heroRewards = new List<string>();
            if (MissionHeroes.BackPay()) changed = true;   // heroes from missions cleared before they were rewards (quietly)
            if (Act1Gift.Grant()) changed = true;   // a save that finished Act 1 without the gift gets Ari now (quietly: no reward screen)
            if (Save.beyondPaid == null) Save.beyondPaid = new List<int>();
            if (Save.beyondBought == null) Save.beyondBought = new List<string>();
            if (!Save.beyondBackPay) { BeyondShop.BackPay(); changed = true; }   // Beyond Threads for chapters finished before they existed, once
            if (BeyondShop.GrantTitle()) changed = true;   // all three origins pins lit (heroes from banners count): the title
            if (changed) Commit();
        }

        // ---------- costumes ----------

        /// <summary>Whether a hero's costume can be worn: the default outfit always; others once owned (event rewards), or all of them in test mode.</summary>
        public static bool CostumeOpen(CharacterData c, int costume)
        {
            if (costume == 0) return true;
            if (c == null || c.Costume(costume) == null) return false;
            if (TestMode.On) return true;
            return Save != null && Save.costumesOwned != null && Save.costumesOwned.Contains(c.CostumeKey(costume));
        }

        /// <summary>The costume a hero wears, or 0 if what's saved isn't open (test mode ended, art removed).</summary>
        public static int Wearing(CharacterData c, HeroSave h) { return h != null && CostumeOpen(c, h.costume) ? h.costume : 0; }

        /// <summary>Puts heroes back in their default outfit when the saved costume isn't open. Returns true if any changed.</summary>
        public static bool FixCostumes()
        {
            if (Save == null || DB == null) return false;
            bool changed = false;
            foreach (var h in Save.heroes)
                if (h.costume != 0 && !CostumeOpen(DB.Character(h.id), h.costume)) { h.costume = 0; changed = true; }
            return changed;
        }

        /// <summary>Gives a costume ("hero id/costume id"). Returns its reward text, or null if there is no such costume.</summary>
        public static string GrantCostume(string key)
        {
            if (string.IsNullOrEmpty(key) || Save == null) return null;
            int slash = key.IndexOf('/');
            var c = slash > 0 ? DB.Character(key.Substring(0, slash)) : null;
            if (c == null) return null;
            for (int i = 1; i < c.CostumeCount; i++)
            {
                if (c.CostumeKey(i) != key) continue;
                if (Save.costumesOwned == null) Save.costumesOwned = new List<string>();
                if (!Save.costumesOwned.Contains(key)) Save.costumesOwned.Add(key);
                return "New costume: " + c.CostumeName(i) + " for " + c.ShortName;
            }
            return null;
        }

        /// <summary>Replaces the whole save (restoring a backup), then reloads it so migrations run.</summary>
        public static void Replace(SaveData s)
        {
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(s));
            PlayerPrefs.Save();
            Load();
            Commit();
        }

        /// <summary>The save format this build reads. Older prototype saves (before the class update) start a new game.</summary>
        public const int SaveFormat = 6;

        public static bool IsCurrentFormat(SaveData s) { return s != null && s.migrated >= SaveFormat; }

        public static void Commit()
        {
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(Save));
            PlayerPrefs.Save();
            if (Changed != null) Changed();
        }

        /// <summary>Today's date for daily resets. A clock set back reads as the latest day already seen, so the same day can't
        /// pay out twice; a clock more than 30 days behind is trusted again (a phone whose date had been wrong).</summary>
        public static string Today { get { return Clock.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture); } }

        /// <summary>Local time for daily resets: never earlier than the latest time this save has seen.</summary>
        public static DateTime Clock
        {
            get
            {
                var now = DateTime.Now;
                if (Save == null) return now;
                long t = now.Ticks;
                if (t >= Save.latestSeen || Save.latestSeen - t > TimeSpan.TicksPerDay * 30) { Save.latestSeen = t; return now; }
                return new DateTime(Save.latestSeen);
            }
        }

        public static HeroSave Owned(string id)
        {
            if (Save == null) return null;
            foreach (var h in Save.heroes) if (h.id == id) return h;
            return null;
        }

        /// <summary>One entry per hero card: a hero with several forms (shifts) shows only his active form.</summary>
        public static List<CharacterData> OwnedCharacters()
        {
            var list = new List<CharacterData>();
            foreach (var h in Save.heroes)
            {
                var c = DB.Character(h.id);
                if (c != null && ActiveForm(c.FormGroup) == c) list.Add(c);
            }
            list.Sort((a, b) => b.rarity != a.rarity ? b.rarity - a.rarity : Power(b.id) - Power(a.id));
            return list;
        }

        // ---------- forms (shifts: a hero's young and adult selves share one card) ----------

        /// <summary>The young prince, Tezca's first form: every save has him from the start.</summary>
        public const string PrinceId = "tezca_prince";

        // ---------- stage guests (heroes who fight a stage with you before you can recruit them) ----------

        [NoAutoStaticsCleanup] static readonly Dictionary<string, string[]> Guests = new Dictionary<string, string[]>
        {
            { "1-2", new[] { "hector", "reyn" } },   // the scene before it has them come along (Kyle, 27 Dec: 1-2 must be winnable before the levelling lesson)
            { "1-1", new[] { "hector", "bram" } },   // they join the fight in the market (Reyn only in the story)
        };

        /// <summary>The guests on a stage the player doesn't own (owned heroes fight from his own team).</summary>
        public static List<CharacterData> StageGuests(StageData st)
        {
            var l = new List<CharacterData>();
            string[] ids;
            if (st == null || DB == null || !Guests.TryGetValue(st.id, out ids)) return l;
            foreach (var id in ids) { var c = DB.Character(id); if (c != null && Owned(id) == null) l.Add(c); }
            return l;
        }

        /// <summary>The guests' level on a stage: the highest level in the team, at least 1.</summary>
        public static int GuestLevel()
        {
            int lv = 1;
            foreach (var id in Save.team) { var h = string.IsNullOrEmpty(id) ? null : Owned(id); if (h != null) lv = Mathf.Max(lv, h.level); }
            return lv;
        }

        /// <summary>The team for a stage: the player's team, and the stage's guests while there is room (five in all).
        /// With guests the rows are set by class (Guardians in front, healers at the back).</summary>
        public static List<HeroEntry> StageEntries(StageData st)
        {
            // Chapter XI: a duel is one hero alone (his own copy or a loan); a split team leaves out who fought its pair
            var solo = StageRules.SoloEntry(st);
            if (solo != null) return new List<HeroEntry> { solo };
            // with the story's required hero or the borrowed trial fighter in his place
            CharacterData sitsOut;
            var list = StageRules.Lineup(st, out sitsOut);
            var rested = StageRules.Rested(st);
            if (rested.Count > 0) list.RemoveAll(e => !e.loan && e.character != null && rested.Contains(e.character.id));
            var guests = StageGuests(st);
            if (guests.Count == 0) return list;
            var cfg = DB.battle;
            int lv = TestMode.MatchLevel ? StageRules.LoanLevel(st) : GuestLevel();
            foreach (var c in guests)
            {
                if (list.Count >= 5) break;
                list.Add(new HeroEntry { character = c, stats = BaseStats(c, cfg, lv, 0, 0), atkLv = 1, skillLv = 1, ultLv = 1, loan = true, level = lv });
            }
            // rows by class, as Auto does: front-line classes in the front slots (list order otherwise kept)
            var order = new List<int>();
            for (int i = 0; i < list.Count; i++) order.Add(i);
            order.Sort((x, y) => { int d = RowPreference(list[x].character.Class).CompareTo(RowPreference(list[y].character.Class)); return d != 0 ? d : x.CompareTo(y); });
            for (int k = 0; k < order.Count; k++) list[order[k]].slot = k;
            return list;
        }

        /// <summary>The card a hero id belongs to (a form's card; any other id as it is). Lodge, farm and profile
        /// tables are written per card, so a form uses his card's routines, lines and traits.</summary>
        public static string Card(string id)
        {
            var c = DB != null && !string.IsNullOrEmpty(id) ? DB.Character(id) : null;
            return c != null ? c.FormGroup : id;
        }

        /// <summary>Whether this hero stands for his card in a list of every hero (the Heroes grid): the owned form he
        /// shows as, or, with no form owned, his main form. Ordinary heroes always do.</summary>
        public static bool CardFace(CharacterData c)
        {
            if (c == null || !Visible(c)) return false;
            var af = ActiveForm(c.FormGroup);
            if (af != null) return af == c;
            // no form owned: the first form players may see (the main form, unless it isn't a hero or is hidden)
            foreach (var f in FormsOf(c.FormGroup)) if (Visible(f)) return f == c;
            return false;
        }

        /// <summary>Whether players may see this hero: released, owned, or test mode.</summary>
        public static bool Visible(CharacterData c)
        {
            return c != null && (!c.unreleased || TestMode.On || Owned(c.id) != null);
        }

        /// <summary>Every form of a card in switch order (one entry for an ordinary hero).</summary>
        public static List<CharacterData> FormsOf(string card)
        {
            var l = new List<CharacterData>();
            if (DB == null || string.IsNullOrEmpty(card)) return l;
            foreach (var c in DB.characters) if (c != null && c.FormGroup == card) l.Add(c);
            l.Sort((a, b) => a.formOrder != b.formOrder ? a.formOrder - b.formOrder : (a.id == card ? -1 : b.id == card ? 1 : string.CompareOrdinal(a.id, b.id)));
            return l;
        }

        /// <summary>The forms of a card the player owns, in switch order.</summary>
        public static List<CharacterData> OwnedForms(string card)
        {
            var l = FormsOf(card);
            l.RemoveAll(c => Owned(c.id) == null);
            return l;
        }

        /// <summary>The form a card shows as: the one picked on the hero page, else the owned form of highest rarity.
        /// Null when no form is owned.</summary>
        public static CharacterData ActiveForm(string card)
        {
            var owned = OwnedForms(card);
            if (owned.Count == 0) return null;
            if (owned.Count == 1) return owned[0];
            if (Save.formPicks != null)
                foreach (var p in Save.formPicks)
                    if (p.card == card) { var c = owned.Find(x => x.id == p.form); if (c != null) return c; }
            var best = owned[0];
            foreach (var c in owned) if (c.rarity > best.rarity) best = c;
            return best;
        }

        /// <summary>Switches a card to another owned form; teams and presets follow. Returns false if he doesn't own it.</summary>
        public static bool SetForm(CharacterData form)
        {
            if (form == null || Owned(form.id) == null) return false;
            string card = form.FormGroup;
            if (Save.formPicks == null) Save.formPicks = new List<FormPick>();
            var p = Save.formPicks.Find(x => x.card == card);
            if (p == null) Save.formPicks.Add(p = new FormPick { card = card });
            p.form = form.id;
            SwapForm(Save.team, card, form.id);
            if (Save.presets != null) foreach (var pr in Save.presets) if (pr != null) SwapForm(pr.members, card, form.id);
            // the farm: a plot he tends stays his, as the form he shows now
            if (Save.farmPlots != null)
                foreach (var fp in Save.farmPlots)
                {
                    var tc = fp == null || string.IsNullOrEmpty(fp.tender) ? null : DB.Character(fp.tender);
                    if (tc != null && tc.FormGroup == card) fp.tender = form.id;
                }
            Commit();
            return true;
        }

        /// <summary>Teams and presets hold each card once, as the form he shows now (a second form of one card is dropped).</summary>
        public static void NormalizeForms()
        {
            Fix(Save.team);
            if (Save.presets != null) foreach (var pr in Save.presets) if (pr != null) Fix(pr.members);
        }

        static void Fix(List<string> members)
        {
            if (members == null) return;
            var cards = new HashSet<string>();
            for (int i = 0; i < members.Count; i++)
            {
                var c = string.IsNullOrEmpty(members[i]) ? null : DB.Character(members[i]);
                if (c == null) continue;
                if (!cards.Add(c.FormGroup)) { members[i] = ""; continue; }
                var af = ActiveForm(c.FormGroup);
                if (af != null && af != c) members[i] = af.id;
            }
        }

        static void SwapForm(List<string> members, string card, string form)
        {
            if (members == null) return;
            for (int i = 0; i < members.Count; i++)
            {
                var c = string.IsNullOrEmpty(members[i]) ? null : DB.Character(members[i]);
                if (c != null && c.FormGroup == card) members[i] = form;
            }
        }

        /// <summary>The heroes as the world sees them (the 3D Lodge, the farm, the ball court): one HeroSave per card, its active form.</summary>
        public static List<HeroSave> ActiveHeroes()
        {
            var l = new List<HeroSave>();
            foreach (var h in Save.heroes)
            {
                var c = DB.Character(h.id);
                if (c == null || ActiveForm(c.FormGroup) == c) l.Add(h);
            }
            return l;
        }

        /// <summary>Adds a newly recruited hero; a new form starts with the bond its card already has.</summary>
        public static HeroSave AddHero(string id)
        {
            var h = Owned(id);
            if (h != null) return h;
            if (DB.Lent(id) != null) return null;   // only ever lent (Huemac): he can't join
            h = new HeroSave { id = id };
            var c = DB.Character(id);
            // a card that already shows a form keeps showing it when a new form joins (the player switches on the hero page)
            if (c != null && Save.formPicks != null && !Save.formPicks.Exists(x => x.card == c.FormGroup))
            {
                var shown = ActiveForm(c.FormGroup);
                if (shown != null) Save.formPicks.Add(new FormPick { card = c.FormGroup, form = shown.id });
            }
            if (c != null)
                foreach (var f in OwnedForms(c.FormGroup)) { var o = Owned(f.id); if (o != null && (o.bond > h.bond || (o.bond == h.bond && o.bondPoints > h.bondPoints))) { h.bond = o.bond; h.bondPoints = o.bondPoints; } }
            Save.heroes.Add(h);
            return h;
        }

        /// <summary>The team's formation: Shield Wall (3 front + 2 back) or Arrow Line (2 front + 3 back).</summary>
        public static Formation Formation
        {
            get { return Save.formation == 1 ? Formation.ArrowLine : Formation.ShieldWall; }
            set { Save.formation = (int)value; Commit(); }
        }

        /// <summary>Whether a team slot (0-4) stands in the front row for the current formation.</summary>
        public static bool FrontSlot(int slot) { return slot < BattleConfig.FrontCount(Formation); }

        /// <summary>Moves the hero in a team slot to the other row: into its first empty slot, else swapping with its last hero.</summary>
        public static void MoveRow(int slot)
        {
            while (Save.team.Count < 5) Save.team.Add("");
            int f = BattleConfig.FrontCount(Formation);
            bool front = slot < f;
            int from = front ? f : 0, to = front ? 5 : f;
            int dest = -1;
            for (int i = from; i < to; i++) if (string.IsNullOrEmpty(Save.team[i])) { dest = i; break; }
            if (dest < 0) dest = to - 1;
            var tmp = Save.team[dest]; Save.team[dest] = Save.team[slot]; Save.team[slot] = tmp;
            Commit();
        }

        /// <summary>The team as battle entries, each knowing its slot (and so its row).</summary>
        public static List<HeroEntry> TeamEntries(StageData st = null)
        {
            var list = new List<HeroEntry>();
            for (int i = 0; i < Save.team.Count && i < 5; i++)
            {
                var id = Save.team[i];
                if (string.IsNullOrEmpty(id) || Owned(id) == null) continue;
                var c = DB.Character(id);
                if (c == null) continue;
                var e = Entry(c, st);
                e.slot = i;
                list.Add(e);
            }
            return list;
        }

        /// <summary>Which row a class prefers, for Auto: lower goes in front (Guardians, Duelists, Strikers first).</summary>
        public static int RowPreference(Role r)
        {
            switch (r)
            {
                case Role.Tank: return 0;
                case Role.Vanguard: return 1;
                case Role.DPS: return 2;
                case Role.Specialist: return 3;
                case Role.Afflictor: return 4;
                case Role.Controller: return 5;
                case Role.Support: return 6;
                default: return 7;   // Healer
            }
        }

        public static List<CharacterData> Team()
        {
            var list = new List<CharacterData>();
            foreach (var id in Save.team)
            {
                if (string.IsNullOrEmpty(id) || Owned(id) == null) continue;
                var c = DB.Character(id);
                if (c != null) list.Add(c);
            }
            return list;
        }

        /// <summary>Stats for a hero at given progression, without save data. Used by the game and the Battle Lab.</summary>
        /// <summary>Stats from level, ascension and bond (multiplied together). Base stats always follow the birth rarity; stars (0 = birth rarity)
        /// is the tier reached by ascension, which sets what each rank is worth.</summary>
        public static HeroStats BaseStats(CharacterData c, BattleConfig cfg, int level, int awakening, int bond, int stars = 0)
        {
            var r = cfg.Rarity(c.rarity);
            var m = cfg.RoleOf(c.Class);
            float asc = cfg.AscensionBonus(c.rarity, Mathf.Max(c.rarity, stars), awakening);
            // level growth, Ascension and bond multiply (owner, 21 Dec): full Ascension and +3% a bond level
            // are real at any level (added together, the level-40 growth hid them: +25% came out as about +7%)
            float k = (1f + (level - 1) * cfg.growthPerLevel) * (1f + asc) * (1f + BondStatBonus(bond, cfg));
            var mod = c.statModifiers ?? new StatModifiers();
            return new HeroStats
            {
                hp = Mathf.RoundToInt(r.hp * m.hp * mod.hp * k),
                atk = Mathf.RoundToInt(r.atk * m.atk * mod.atk * k),
                def = Mathf.RoundToInt(r.def * m.def * mod.def * k),
                spd = m.speed + mod.speedBonus + cfg.AscensionSpeed(c.rarity, Mathf.Max(c.rarity, stars), awakening)   // +10 SPD at the top
            };
        }

        public static HeroStats Stats(string id)
        {
            var c = DB.Character(id);
            var o = Owned(id);
            var s = BaseStats(c, DB.battle, o != null ? o.level : 1, o != null ? o.awakening : 0, o != null ? o.bond : 0, o != null ? o.stars : 0);
            if (o == null) return s;
            var w = Weapons.Item(o.weapon);
            var wd = Weapons.Data(w);
            if (wd != null && wd.CanEquip(c)) s = wd.Arm(s, w.asc);
            var m = Mods(id);
            s.hp = Mathf.RoundToInt(s.hp * (1f + m.hpPct));
            s.atk = Mathf.RoundToInt(s.atk * (1f + m.atkPct));
            s.def = Mathf.RoundToInt(s.def * (1f + m.defPct));
            s.spd += Mathf.RoundToInt(m.spd);
            return s;
        }

        /// <summary>All weapon and relic modifiers on an owned hero.</summary>
        public static ModTotals Mods(string id)
        {
            var t = new ModTotals();
            var o = Owned(id);
            if (o == null) return t;
            var c = DB.Character(id);
            var w = Weapons.Item(o.weapon);
            var wd = Weapons.Data(w);
            if (wd != null && wd.CanEquip(c)) foreach (var m in wd.mods) t.Add(m, wd.Scale(w.asc));
            var r = Relics.Item(o.relic);
            if (r != null) foreach (var m in Relics.Effective(r)) t.Add(m);   // the main effect grows with the relic's level
            return t;
        }

        /// <summary>Power includes a share for move levels.</summary>
        public static int Power(string id)
        {
            var h = Owned(id);
            int moves = h != null ? h.atkLv + h.skillLv + h.ultLv - 3 : 0;
            return Mathf.RoundToInt(Stats(id).Power * (1f + moves * 0.02f));
        }

        /// <summary>A hero as he fights. st, when it is known, is only for test mode (TestMode.Fit: the fight's own level).</summary>
        public static HeroEntry Entry(CharacterData c, StageData st = null)
        {
            var h = Owned(c.id);
            var e = new HeroEntry
            {
                character = c, stats = Stats(c.id), costume = h != null ? h.costume : 0, mods = Mods(c.id),
                atkLv = h != null ? h.MoveLevel(MoveKind.Attack) : 1, skillLv = h != null ? h.MoveLevel(MoveKind.Skill) : 1, ultLv = h != null ? h.MoveLevel(MoveKind.Ultimate) : 1,
                milestones = h != null ? Ascension.Milestones(c.rarity, h.stars, h.awakening) : 0, level = h != null ? h.level : 1
            };
            TestMode.Fit(e, h, st);
            return e;
        }

        // ---------- move levels ----------

        public static bool CanLevelMove(HeroSave h, MoveKind k, out string why)
        {
            why = null;
            var cfg = DB.battle;
            int lv = h.MoveLevel(k);
            if (lv >= cfg.moveMaxLevel) { why = "Max level"; return false; }
            int gold, sc, tm;
            cfg.MoveCost(lv, out gold, out sc, out tm);
            if (Save.gold < gold) { why = "Not enough beans"; return false; }
            if (Save.scrolls < sc) { why = "Need " + sc + (sc > 1 ? " Painted Codices" : " Painted Codex"); return false; }
            if (Save.tomes < tm) { why = "Need " + tm + (tm > 1 ? " Old Codices" : " Old Codex"); return false; }
            return true;
        }

        public static bool LevelMove(HeroSave h, MoveKind k)
        {
            string why;
            if (h == null || !CanLevelMove(h, k, out why)) return false;
            int gold, sc, tm;
            DB.battle.MoveCost(h.MoveLevel(k), out gold, out sc, out tm);
            Save.gold -= gold; Save.scrolls -= sc; Save.tomes -= tm;
            h.SetMoveLevel(k, h.MoveLevel(k) + 1);
            WeeklyQuests.Count("skill");
            Commit();
            return true;
        }

        // ---------- team presets ----------

        public static List<TeamPreset> Presets()
        {
            while (Save.presets.Count < 10) Save.presets.Add(new TeamPreset { name = "Team " + (Save.presets.Count + 1) });
            foreach (var p in Save.presets) while (p.members.Count < 5) p.members.Add("");
            return Save.presets;
        }

        public static void SavePreset(int i)
        {
            var p = Presets()[i];
            p.members = new List<string>(Save.team);
            p.formation = Save.formation;
            Commit();
        }

        public static bool LoadPreset(int i)
        {
            var p = Presets()[i];
            // none of its heroes are owned: keep the team as it is
            if (!p.members.Exists(m => !string.IsNullOrEmpty(m) && Owned(m) != null)) return false;
            bool any = false;
            for (int k = 0; k < 5; k++)
            {
                string id = k < p.members.Count ? p.members[k] : "";
                if (!string.IsNullOrEmpty(id) && Owned(id) == null) id = "";
                Save.team[k] = id;
                if (id != "") any = true;
            }
            if (any) Save.formation = p.formation;
            Commit();
            return any;
        }

        public static bool PresetEmpty(int i)
        {
            foreach (var m in Presets()[i].members) if (!string.IsNullOrEmpty(m)) return false;
            return true;
        }

        /// <summary>
        /// Auto party: locked heroes already in the team keep their slots; the other slots get the strongest
        /// remaining owned heroes by power (ties go to higher rarity). Returns how many heroes are in the team.
        /// </summary>
        public static int AutoTeam(System.Predicate<CharacterData> may = null)   // may: only heroes a tower lets in
        {
            var owned = OwnedCharacters(); if (may != null) owned.RemoveAll(c => !may(c));
            owned.Sort((a, b) => { int d = Power(b.id).CompareTo(Power(a.id)); return d != 0 ? d : b.rarity.CompareTo(a.rarity); });
            while (Save.team.Count < 5) Save.team.Add("");
            var keep = new bool[5];
            for (int i = 0; i < 5; i++) keep[i] = !string.IsNullOrEmpty(Save.team[i]) && HeroExtras.IsLocked(Save.team[i]) && Owned(Save.team[i]) != null && (may == null || may(DB.Character(Save.team[i])));
            for (int i = 0; i < 5; i++) if (!keep[i]) Save.team[i] = ""; // unlocked slots are refilled from scratch
            int next = 0, n = 0;
            for (int i = 0; i < 5; i++)
            {
                if (keep[i]) { n++; continue; }
                while (next < owned.Count && Save.team.Contains(owned[next].id)) next++;
                Save.team[i] = next < owned.Count ? owned[next++].id : "";
                if (Save.team[i] != "") n++;
            }
            // rows: the picked heroes (not locked ones) are placed so front-line classes stand in front
            var free = new List<int>(); var ids = new List<string>();
            for (int i = 0; i < 5; i++) if (!keep[i]) { free.Add(i); ids.Add(Save.team[i]); }
            ids.Sort((a, b) =>
            {
                if (a == "" || b == "") return a == b ? 0 : a == "" ? 1 : -1;
                return RowPreference(DB.Character(a).Class).CompareTo(RowPreference(DB.Character(b).Class));
            });
            for (int k = 0; k < free.Count; k++) Save.team[free[k]] = ids[k];
            Commit();
            return n;
        }

        public static int TeamPower()
        {
            int p = 0;
            foreach (var c in Team()) p += Power(c.id);
            return p;
        }

        /// <summary>The highest level a hero can reach now: 60 in Act 1, 100 once Act 2 has started (Kyle, 26 Dec).</summary>
        public static int LevelCap { get { return DB == null || DB.battle == null ? 100 : Act2Started ? DB.battle.maxLevel : Mathf.Min(DB.battle.actOneMaxLevel, DB.battle.maxLevel); } }

        public static void AddXp(HeroSave h, int xp)
        {
            var cfg = DB.battle;
            int top = LevelCap;
            if (h.level >= top) return;
            h.xp += xp;
            int before = h.level;
            while (h.level < top && h.xp >= cfg.XpNeed(h.level)) { h.xp -= cfg.XpNeed(h.level); h.level++; }
            WeeklyQuests.Count("herolv", h.level - before);
        }

        /// <summary>3 for a won campaign stage (the campaign doesn't grade its fights since 27 Dec; older saves may hold 1 or 2), else 0.</summary>
        public static int Stars(string stageId)
        {
            foreach (var p in Save.stageStars) if (p.id == stageId) return p.count;
            return 0;
        }

        /// <summary>Records a star rating; returns the previous best.</summary>
        public static int SetStars(string stageId, int stars)
        {
            foreach (var p in Save.stageStars)
                if (p.id == stageId) { int was = p.count; if (stars > was) p.count = stars; return was; }
            Save.stageStars.Add(new PurchaseCount { id = stageId, count = stars });
            return 0;
        }

        // ---------- bond (owner: 21 Dec bond to 10; 22 Dec who reaches it) ----------
        // Bonds 1-5 are Act 1. Once Act 2 starts, every hero who isn't a child goes on to 10; a child (Tezca, the
        // prince, Linden, Pip, Tlachi, Tzayul) stops at 5; a later form of his carries the shared bond on to 10.

        public const int MaxBond = 10;
        static readonly int[] bondNeed = { 100, 100, 100, 100, 100, 150, 200, 250, 300, 350 };
        /// <summary>Points from bond level <paramref name="level"/> to the next (levels 6-10 take longer).</summary>
        public static int BondNeed(int level) { return bondNeed[Mathf.Clamp(level, 0, bondNeed.Length - 1)]; }

        /// <summary>Act 2 has started: the last stage of Act 1 is cleared (GameDatabase.act2StartsAfter). Test mode opens it.</summary>
        public static bool Act2Started
        {
            get { return TestMode.On || (Save != null && DB != null && !string.IsNullOrEmpty(DB.act2StartsAfter) && Save.cleared.Contains(DB.act2StartsAfter)); }
        }

        /// <summary>The highest bond this form can reach now: 5 in Act 1 and for a child; 10 once Act 2 starts.</summary>
        public static int BondCap(string id)
        {
            var c = DB != null ? DB.Character(id) : null;
            if (c == null || c.child) return 5;
            return Act2Started ? MaxBond : 5;
        }

        /// <summary>The name of a bond level (owner, 26 Dec: "The Hearth plan"): two levels to a stage.</summary>
        public static string BondStage(int bond) { return bond <= 2 ? "Stranger" : bond <= 4 ? "Friend" : bond <= 6 ? "Close friend" : bond <= 8 ? "Crew" : "Kin"; }

        /// <summary>Why the bond stops at 5 for this hero right now, or "" when it doesn't.</summary>
        public static string BondCapReason(string id)
        {
            var c = DB != null ? DB.Character(id) : null;
            if (c == null || BondCap(id) >= MaxBond) return "";
            return c.child ? "Bond 5 is as far as " + c.ShortName + " goes for now." : "Bonds 6-10 open in Act 2.";
        }

        public static bool BondMaxed(HeroSave h) { return h != null && h.bond >= BondCap(h.id); }

        /// <summary>The stat bonus from bond: 3% a level up to Bond 5, nothing more for 6-9, and bond10Bonus at Bond 10.</summary>
        public static float BondStatBonus(int bond, BattleConfig cfg)
        {
            return Mathf.Min(bond, 5) * cfg.bondBonus + (bond >= MaxBond ? cfg.bond10Bonus : 0f);
        }

        /// <summary>Adds bond points. Returns true if the bond level rose.</summary>
        public static bool AddBond(string id, int points)
        {
            var h = Owned(id);
            int cap = BondCap(id);
            if (h == null || h.bond >= cap) return false;
            h.bondPoints += points;
            bool up = false;
            while (h.bond < cap && h.bondPoints >= BondNeed(h.bond)) { h.bondPoints -= BondNeed(h.bond); h.bond++; up = true; }
            if (h.bond >= cap) h.bondPoints = 0;
            // one bond per card: every form of the hero shares it
            var c = DB.Character(id);
            if (c != null) foreach (var f in OwnedForms(c.FormGroup)) { var o = Owned(f.id); if (o != null && o != h) { o.bond = h.bond; o.bondPoints = h.bondPoints; } }
            if (up) Pad.BondUp();   // a gentle pulse on a controller in use
            return up;
        }

        // ---------- interact ----------

        /// <summary>Hearts left today in the shared pool (every hero together).</summary>
        public static int HeartsLeftToday()
        {
            if (TestMode.On) return DB.interactDailyTotal;   // TEST MODE (remove before release): no daily limit
            int used = Save.heartDay == Today ? Save.heartsToday : 0;
            return Mathf.Max(0, DB.interactDailyTotal - used);
        }

        /// <summary>Hearts this hero can still give today: his own daily cap, limited by the shared pool.</summary>
        public static int PetsLeft(string id)
        {
            var h = Owned(id);
            if (h == null) return 0;
            if (TestMode.On) return DB.interactTapsPerDay;   // TEST MODE (remove before release)
            int own = h.petDate != Today ? DB.interactTapsPerDay : Mathf.Max(0, DB.interactTapsPerDay - h.petCount);
            return Mathf.Min(own, HeartsLeftToday());
        }

        /// <summary>Hearts this hero has given today.</summary>
        public static int PetsToday(string id)
        {
            var h = Owned(id);
            return h == null || h.petDate != Today ? 0 : h.petCount;
        }

        /// <summary>A tap in the Interact room. Returns true if it gave a heart.</summary>
        public static bool Pet(string id, out bool bondUp)
        {
            bondUp = false;
            var h = Owned(id);
            if (h == null || PetsLeft(id) <= 0) return false;
            if (h.petDate != Today) { h.petDate = Today; h.petCount = 0; }
            if (Save.heartDay != Today) { Save.heartDay = Today; Save.heartsToday = 0; }
            h.petCount++;
            Save.heartsToday++;
            Save.heartsEver++;
            bondUp = AddBond(id, DB.interactBondPerTap);
            Commit();
            return true;
        }

        /// <summary>Hearts that can still be collected today: the shared pool, if any hero still has hearts to give.</summary>
        public static int PetsLeftAll()
        {
            int pool = HeartsLeftToday();
            if (pool <= 0) return 0;
            int n = 0;
            foreach (var h in Save.heroes) if (DB.Character(h.id) != null) n += PetsLeft(h.id);
            return Mathf.Min(pool, n);
        }

        // ---------- summon payment ----------

        /// <summary>Summon Tickets pay first when there are enough for the whole summon; otherwise gems.</summary>
        public static bool UsesTickets(int pulls) { return Save.tickets >= pulls; }

        public static bool CanAffordPulls(int pulls) { return UsesTickets(pulls) || Save.gems >= pulls * DB.gacha.costPerPull; }

        public static bool PayPulls(int pulls)
        {
            if (UsesTickets(pulls)) { Save.tickets -= pulls; return true; }
            int cost = pulls * DB.gacha.costPerPull;
            if (Save.gems < cost) return false;
            Save.gems -= cost;
            return true;
        }

        /// <summary>Bond needed for each bond story (owner, 21 Dec: six stories, the finale at Bond 10).</summary>
        public static readonly int[] EpisodeBonds = { 0, 2, 4, 6, 8, 10 };

        public static int EpisodeRequirement(int i)
        {
            var r = DB.episodeBondRequirements;
            if (r == null || r.Length < EpisodeBonds.Length) r = EpisodeBonds;   // a database saved before Bond 10 still has { 0, 2, 4 }
            return i < r.Length ? r[i] : i * 2;
        }

        public static string EpisodeKey(CharacterData c, int i) { return c.FormGroup + "#" + i; }   // per card: forms share their bond stories

        public static bool EpisodeUnlocked(CharacterData c, int i)
        {
            var h = Owned(c.id);
            return h != null && i < c.episodes.Count && c.episodes[i] != null && (TestMode.On || h.bond >= EpisodeRequirement(i));   // test mode: every bond story of an owned hero
        }

        public static int Unread(CharacterData c)
        {
            int n = 0;
            for (int i = 0; i < c.episodes.Count; i++)
                if (EpisodeUnlocked(c, i) && !Save.readStories.Contains(EpisodeKey(c, i))) n++;
            if (BonusOpen(c) && !BonusRead(c)) n++;
            return n;
        }

        /// <summary>Counts a repeat campaign win, and says whether it still gives hero EXP today.</summary>
        public static bool RepeatXp()
        {
            int cap = DB.battle.repeatXpDailyCap;
            if (Save.repeatXpDate != Today) { Save.repeatXpDate = Today; Save.repeatXpToday = 0; }
            if (cap > 0 && Save.repeatXpToday >= cap) return false;
            Save.repeatXpToday++;
            return true;
        }

        /// <summary>Repeat campaign wins left today that give hero EXP (-1 if there is no limit).</summary>
        public static int RepeatXpLeft()
        {
            int cap = DB.battle.repeatXpDailyCap;
            return cap <= 0 ? -1 : Save.repeatXpDate != Today ? cap : Mathf.Max(0, cap - Save.repeatXpToday);
        }

        /// <summary>Gems for a repeat campaign clear: the usual amount for the first few each day, then none.</summary>
        public static int RepeatGems()
        {
            var cfg = DB.battle;
            if (Save.repeatGemsDate != Today) { Save.repeatGemsDate = Today; Save.repeatGemsToday = 0; }
            if (cfg.repeatGemsDailyCap > 0 && Save.repeatGemsToday >= cfg.repeatGemsDailyCap) return 0;
            Save.repeatGemsToday++;
            return cfg.repeatGems;   // 0 since 31 Dec: repeats pay no gems
        }

        /// <summary>Fang Crystals for the repeat clear just counted by RepeatGems: only the last one of the day that pays (Kyle, 30 Dec).</summary>
        public static int RepeatFangs()
        {
            var cfg = DB.battle;
            if (cfg.repeatGemsDailyCap <= 0 || Save.repeatFangsDate == Today || Save.repeatGemsDate != Today || Save.repeatGemsToday < cfg.repeatGemsDailyCap) return 0;
            Save.repeatFangsDate = Today;
            return cfg.repeatFangs;
        }

        /// <summary>Repeat clears left today that still pay gems (-1 if there is no limit).</summary>
        public static int RepeatGemsLeft()
        {
            var cfg = DB.battle;
            if (cfg.repeatGemsDailyCap <= 0 || cfg.repeatGems <= 0) return -1;
            return Save.repeatGemsDate != Today ? cfg.repeatGemsDailyCap : Mathf.Max(0, cfg.repeatGemsDailyCap - Save.repeatGemsToday);
        }

        // ---------- bonus stories (free, opened by beating the hero's campaign boss stage) ----------

        public static bool BonusOpen(CharacterData c)
        {
            var b = DB.Bonus(c);
            return b != null && b.story != null && Save.cleared.Contains(b.stage);
        }

        public static bool BonusRead(CharacterData c) { return Save.readStories.Contains("bonus#" + c.id); }

        /// <summary>Marks a bonus story read. The first read pays the story gems, plus bond if the hero is owned. Returns true on that first read.</summary>
        public static bool FinishBonus(CharacterData c, out bool bondUp)
        {
            bondUp = false;
            if (BonusRead(c)) return false;
            Save.readStories.Add("bonus#" + c.id);
            Save.gems += DB.storyFirstReadGems;
            if (Owned(c.id) != null) bondUp = AddBond(c.id, DB.storyBondReward);
            Commit();
            return true;
        }

        // ---------- new stories (Kyle, 29 Dec: a dot on every hero said nothing) ----------
        // News is a story that opened since you last had his Bonds tab open. Whatever was open when this began isn't news.

        static List<string> OpenStories(CharacterData c)
        {
            var keys = new List<string>();
            for (int i = 0; i < c.episodes.Count; i++)
                if (EpisodeUnlocked(c, i) && !Save.readStories.Contains(EpisodeKey(c, i))) keys.Add(EpisodeKey(c, i));
            if (BonusOpen(c) && !BonusRead(c)) keys.Add("bonus#" + c.id);
            return keys;
        }

        public static bool HasNewStory(CharacterData c)
        {
            if (c == null || Save == null) return false;
            if (!Save.storiesShownSet)
            {
                Save.storiesShownSet = true;
                foreach (var o in OwnedCharacters()) foreach (var k in OpenStories(o)) if (!Save.storiesShown.Contains(k)) Save.storiesShown.Add(k);
            }
            foreach (var k in OpenStories(c)) if (!Save.storiesShown.Contains(k)) return true;
            return false;
        }

        public static bool AnyNewStory()
        {
            foreach (var c in OwnedCharacters()) if (HasNewStory(c)) return true;
            return false;
        }

        /// <summary>His Bonds tab is open: nothing in it is news any more.</summary>
        public static void SeeStories(CharacterData c)
        {
            if (!HasNewStory(c)) return;
            foreach (var k in OpenStories(c)) if (!Save.storiesShown.Contains(k)) Save.storiesShown.Add(k);
            Commit();
        }

        public static CharacterData Companion()
        {
            if (!string.IsNullOrEmpty(Save.companion) && Owned(Save.companion) != null) return DB.Character(Save.companion);
            var team = Team();
            if (team.Count > 0) return team[0];
            var owned = OwnedCharacters();
            return owned.Count > 0 ? owned[0] : null;
        }

        public static Dictionary<Element, int> Resonance(List<CharacterData> team)
        {
            var d = new Dictionary<Element, int>();
            foreach (var c in team)
            {
                int n;
                d.TryGetValue(c.element, out n);
                d[c.element] = n + 1;
            }
            return d;
        }

        public static bool IsStageOpen(int index)
        {
            if (index <= 0) return true;
            if (TestMode.On) return true;   // owner, 21 Dec: test mode opens every campaign stage (clears and stars stay real)
            var prev = DB.stages[index - 1];
            return prev != null && Save.cleared.Contains(prev.id);
        }

        /// <summary>
        /// Counts one summon on a banner. On the standard banner every GachaConfig.choiceLetterEvery-th summon (300, 600...)
        /// mails a 5-Star Choice Letter with a 5-Star Selector (choose any standard 5-star; one you own counts as a duplicate).
        /// True when a letter was sent.
        /// </summary>
        public static bool CountPull(BannerData b, PitySave p)
        {
            if (b == null || p == null || b.limited) return false;
            int every = DB != null && DB.gacha != null ? DB.gacha.choiceLetterEvery : 300;
            if (every <= 0) return false;
            p.pulls++;
            if (p.pulls % every != 0) return false;
            MailSys.Send(new MailDef
            {
                id = "choice-letter-" + b.id + "-" + p.pulls,
                from = "The Summoning Circle",
                title = "5-Star Choice Letter",
                body = "Your " + p.pulls.ToString("N0") + "th summon on " + b.name + ". Claim this letter for a 5-Star Selector, then choose any standard 5-star hero in Account > Inventory. A hero you already have counts as a duplicate.",
                rewards = new List<MailReward> { new MailReward { kind = ShopItemKind.Selector, amount = 1 } }
            });
            return true;
        }

        /// <summary>The pity record for a banner. Every limited hero banner shares one record ("limited"), so pity and the
        /// 50/50 guarantee carry from one limited banner to the next (owner, 23 Dec); other banners keep their own.</summary>
        public static PitySave Pity(string bannerId)
        {
            BannerData b = null;
            if (DB != null && DB.gacha != null) foreach (var x in DB.gacha.banners) if (x != null && x.id == bannerId) { b = x; break; }
            string key = b != null && b.limited ? LimitedPity : bannerId;
            foreach (var p in Save.pity) if (p.bannerId == key) return p;
            var n = new PitySave { bannerId = key };
            if (key == LimitedPity)
            {
                // first time: carry over the furthest pity any limited banner had reached
                foreach (var p in Save.pity)
                {
                    BannerData pb = null;
                    foreach (var x in DB.gacha.banners) if (x != null && x.id == p.bannerId) { pb = x; break; }
                    if (pb == null || !pb.limited) continue;
                    if (p.pity5 > n.pity5) n.pity5 = p.pity5;
                    if (p.pity4 > n.pity4) n.pity4 = p.pity4;
                    n.guaranteed |= p.guaranteed;
                }
            }
            Save.pity.Add(n);
            return n;
        }

        public const string LimitedPity = "limited";

        static readonly string[] WeaponNames = { "Sunforged Talon", "Thornsteel Edge", "Tidebreaker Fang", "Ember Gambit", "Moonshard Blade", "Jade Obsidian Claw" };
        static readonly string[] RelicNames = { "Owl-feather Charm", "Pearl Locket", "Hexglass Eye", "Briar Rosary", "Lucky Card", "Lantern of Dawn" };

    }
}
