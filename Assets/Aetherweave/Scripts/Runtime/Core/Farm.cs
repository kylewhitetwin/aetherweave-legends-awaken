using Unity.Scripting.LifecycleManagement;
using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Aetherweave
{
    /// <summary>
    /// Chinampa Fields (owner-approved plan, 22 Dec; Claude Doc "Sunweaver: Chinampa garden and kitchen plan"):
    /// your floating-garden plots, where heroes tend crops that grow on the real clock; the palace kitchen cooks
    /// them into dishes (EXP, bond, stamina) and the Tianguis buys and sells. Dishes replace Wild Tonics.
    ///
    /// Plots: 10 places in a row (index 0-9). 0-2 open with the farm; 3-7 open at account levels 8, 15, 25, 35, 45;
    /// 8 is Linden's herb bed (his bond 5); 9 is the Sun Plot (account level 60). A plot's neighbours are the plots
    /// either side of it in the row.
    ///
    /// Each hero has a specialty (his own plot) and a helper ability (his neighbours, or the whole farm). Growth time
    /// is fixed when a crop is planted (from the tenders then); the harvest is counted when it's picked (from the
    /// tenders then). Balance rules: a harvest is at most double its crop's base (luck doubles may pass it), growth
    /// at most 50% faster, whole-farm abilities give speed or chances (no flat +1s), tending bond is 1 point an hour
    /// grown (20 a day per hero), dish bond by tier, Chileatole +20 stamina within the 3 stamina items a day.
    /// </summary>
    public static partial class Farm
    {
        static SaveData S { get { return Game.Save; } }

        // =====================================================================
        // crops, dishes, traits
        // =====================================================================

        public class CropDef
        {
            public string id, name;
            public float hours;          // base growing time (Metzxochitl: hours of darkness)
            public int yield, seedPrice, sell, seedLevel;
            public Element element;
            public bool rare, night;
            public Color color;
        }

        [NoAutoStaticsCleanup] public static readonly CropDef[] Crops =
        {
            new CropDef { id = "maize", name = "Maize", hours = 2, yield = 6, element = Element.Solar, seedPrice = 4, sell = 2, color = new Color(0.98f, 0.82f, 0.3f) },
            new CropDef { id = "beans", name = "Beans", hours = 4, yield = 5, element = Element.Verdant, seedPrice = 5, sell = 2, color = new Color(0.45f, 0.3f, 0.2f) },
            new CropDef { id = "squash", name = "Squash", hours = 6, yield = 4, element = Element.Verdant, seedPrice = 6, sell = 4, color = new Color(0.95f, 0.55f, 0.15f) },
            new CropDef { id = "chili", name = "Chili", hours = 4, yield = 4, element = Element.Ember, seedPrice = 6, sell = 4, color = new Color(0.85f, 0.15f, 0.1f) },
            new CropDef { id = "tule", name = "Tule reeds", hours = 6, yield = 5, element = Element.Tide, seedPrice = 5, sell = 4, color = new Color(0.78f, 0.7f, 0.45f) },
            new CropDef { id = "amaranth", name = "Amaranth", hours = 8, yield = 4, element = Element.Solar, seedPrice = 15, sell = 6, seedLevel = 12, color = new Color(0.75f, 0.12f, 0.35f) },
            new CropDef { id = "marigold", name = "Marigold", hours = 12, yield = 4, element = Element.Solar, seedPrice = 15, sell = 6, seedLevel = 18, color = new Color(1f, 0.6f, 0.05f) },
            new CropDef { id = "cacao", name = "Cacao pods", hours = 16, yield = 3, element = Element.Tide, sell = 40, rare = true, color = new Color(0.55f, 0.3f, 0.15f) },
            new CropDef { id = "maguey", name = "Maguey", hours = 24, yield = 3, element = Element.Ember, sell = 45, rare = true, color = new Color(0.45f, 0.65f, 0.6f) },
            new CropDef { id = "metz", name = "Metzxochitl", hours = 8, yield = 2, element = Element.Arcane, sell = 60, rare = true, night = true, color = new Color(0.92f, 0.95f, 1f) },
        };

        public static CropDef Crop(string id) { foreach (var c in Crops) if (c.id == id) return c; return null; }
        static readonly string[] Sisters = { "maize", "beans", "squash" };

        public class DishDef
        {
            public string id, name, desc;
            public string[] need; public int[] count;
            public int exp, bond, stamina;
            public bool gift;            // a bond gift (Alegría)
        }

        [NoAutoStaticsCleanup] public static readonly DishDef[] Dishes =
        {
            new DishDef { id = "atole", name = "Atole", desc = "A warm maize drink.", need = new[] { "maize" }, count = new[] { 3 }, exp = 400, bond = 5 },
            new DishDef { id = "tamales", name = "Tamales", desc = "Maize dough and beans, steamed in husks.", need = new[] { "maize", "beans" }, count = new[] { 2, 2 }, exp = 1000, bond = 10 },
            new DishDef { id = "milpa", name = "Milpa Stew", desc = "The three sisters of the milpa in one pot.", need = new[] { "maize", "beans", "squash" }, count = new[] { 2, 2, 2 }, exp = 1750, bond = 20 },   // 2,500 gave ~57k EXP a day; 1,750 lands near the 40k target (owner, 22 Dec)
            new DishDef { id = "xocolatl", name = "Xocolatl", desc = "Frothed cacao with chili, the drink of temples and palaces.", need = new[] { "cacao", "chili" }, count = new[] { 2, 1 }, exp = 5000, bond = 30 },
            new DishDef { id = "metztea", name = "Metzxochitl Tea", desc = "Moon-flower and marigold, steeped after dark.", need = new[] { "metz", "marigold" }, count = new[] { 2, 1 }, exp = 8000, bond = 40 },
            new DishDef { id = "alegria", name = "Alegría", desc = "Amaranth cakes; the word means joy. A bond gift.", need = new[] { "amaranth" }, count = new[] { 3 }, gift = true },
            new DishDef { id = "chileatole", name = "Chileatole", desc = "A spicy maize drink that gets you moving.", need = new[] { "chili", "maize" }, count = new[] { 2, 1 }, stamina = 20 },
        };

        public static DishDef Dish(string id) { foreach (var d in Dishes) if (d.id == id) return d; return null; }
        public static bool IsExpDish(DishDef d) { return d != null && d.exp > 0; }

        /// <summary>Each hero's favourite dish (owner-approved, 22 Dec): it doubles that dish's bond.</summary>
        [NoAutoStaticsCleanup] public static readonly Dictionary<string, string> Favourite = new Dictionary<string, string>
        {
            { "tezca", "xocolatl" }, { "hildergrant", "xocolatl" }, { "caelum", "xocolatl" }, { "marrek", "xocolatl" },
            { "elden", "metztea" }, { "vesper", "metztea" }, { "noct", "metztea" }, { "ozric", "metztea" },
            { "kael", "chileatole" }, { "griff", "chileatole" }, { "reyn", "chileatole" }, { "finn", "chileatole" }, { "kesh", "chileatole" },
            { "durgan", "tamales" }, { "lucien", "tamales" }, { "garrick", "tamales" }, { "bram", "tamales" },
            { "bartholomew", "milpa" }, { "thane", "milpa" }, { "hector", "milpa" }, { "corin", "milpa" },
            { "aurelian", "alegria" }, { "brannoc", "alegria" }, { "lumen", "alegria" }, { "pip", "alegria" }, { "jasper", "alegria" },
            { "kemmet", "atole" }, { "rowan", "atole" }, { "ishan", "atole" }, { "toma", "atole" },
            { "tavi", "tamales" }, { "renzo", "milpa" }, { "nilo", "xocolatl" }, { "tzayul", "atole" }, { "breno", "chileatole" }, { "lanu", "metztea" }, { "pizo", "tamales" }, { "ollin", "atole" }, { "ari", "tamales" }, { "xico", "tamales" }, { "cuica", "chileatole" }, { "kusi", "atole" },
        };

        public static bool IsFavourite(string heroId, string dish) { string f; return (Favourite.TryGetValue(heroId ?? "", out f) || Favourite.TryGetValue(Game.Card(heroId) ?? "", out f)) && f == dish; }

        /// <summary>One farm ability: what it changes, and for which crops (any when both are empty).</summary>
        public class Mod
        {
            public string[] crops;       // these crops only
            public bool hasElement; public Element element;   // or crops of this element
            public int yield;            // flat extra harvest
            public float speed;          // faster growth (0.25 = 25%)
            public float nightSpeed;     // faster growth after dark (counted in full on Metzxochitl, half on day crops)
            public float doubleChance;   // the harvest doubles
            public float rareSeed, commonSeed;   // chance of a seed with each harvest
            public float sellBonus;      // gold on top of the crop's price (paid at harvest, or at the Tianguis for Kanek)
            public float bond;           // extra tending bond
            public bool seedDiscount, dailySeed, smallestPlus, nextOnly;
            public string text;

            public bool Fits(CropDef c)
            {
                if (c == null) return false;
                if (crops != null && crops.Length > 0) return Array.IndexOf(crops, c.id) >= 0;
                if (hasElement) return c.element == element;
                return true;
            }
        }

        public class Trait { public Mod own, help; public bool farmWide; }

        static Mod M(string text) { return new Mod { text = text }; }
        static Mod Crops_(string text, params string[] ids) { return new Mod { text = text, crops = ids }; }
        static Mod El(string text, Element e) { return new Mod { text = text, hasElement = true, element = e }; }
        static Trait T(Mod own, Mod help, bool farm) { return new Trait { own = own, help = help, farmWide = farm }; }

        /// <summary>Every hero's specialty and helper ability (owner-approved 22 Dec, then balanced: whole-farm abilities
        /// give speed or chances; rare seeds Elden 3%, Ozric 5%; Jasper's seeds are common).</summary>
        [NoAutoStaticsCleanup] public static readonly Dictionary<string, Trait> Traits = BuildTraits();

        static Dictionary<string, Trait> BuildTraits()
        {
            var t = new Dictionary<string, Trait>();
            Mod m, h;
            m = Crops_("Cacao +1", "cacao"); m.yield = 1; h = El("Solar crops grow 10% faster", Element.Solar); h.speed = 0.1f; t["tezca"] = T(m, h, true);
            m = M("20% chance his harvest doubles"); m.doubleChance = 0.2f; h = M("10% chance their harvest doubles"); h.doubleChance = 0.1f; t["hildergrant"] = T(m, h, false);
            m = Crops_("Squash +2", "squash"); m.yield = 2; h = M("+1 harvest"); h.yield = 1; t["bartholomew"] = T(m, h, false);
            m = Crops_("Metzxochitl +1", "metz"); m.yield = 1; h = M("3% chance of a rare seed on every harvest"); h.rareSeed = 0.03f; t["elden"] = T(m, h, true);
            m = Crops_("Maguey +2", "maguey"); m.yield = 2; h = M("Grow 10% faster"); h.speed = 0.1f; t["durgan"] = T(m, h, false);
            m = Crops_("Marigold +2", "marigold"); m.yield = 2; h = M("Their tenders get 50% more bond"); h.bond = 0.5f; t["caelum"] = T(m, h, false);
            m = Crops_("Cacao grows 20% faster", "cacao"); m.speed = 0.2f; h = El("Tide crops grow 15% faster", Element.Tide); h.speed = 0.15f; t["aurelian"] = T(m, h, true);
            m = Crops_("Metzxochitl grows 30% faster", "metz"); m.speed = 0.3f; h = Crops_("Metzxochitl grows 20% faster", "metz"); h.speed = 0.2f; t["vesper"] = T(m, h, false);
            m = Crops_("Amaranth grows 25% faster", "amaranth"); m.speed = 0.25f; h = M("The smallest harvest each round gets +1"); h.smallestPlus = true; t["kemmet"] = T(m, h, true);
            m = Crops_("Chili +2", "chili"); m.yield = 2; h = El("Ember crops grow 15% faster", Element.Ember); h.speed = 0.15f; t["kael"] = T(m, h, false);
            m = Crops_("Maize +2", "maize"); m.yield = 2; h = El("Tide crops +1", Element.Tide); h.yield = 1; t["brannoc"] = T(m, h, false);
            m = Crops_("Marigold and Metzxochitl +1", "marigold", "metz"); m.yield = 1; h = M("Every plot grows 10% faster"); h.speed = 0.1f; t["rowan"] = T(m, h, true);
            m = Crops_("Tule reeds +2", "tule"); m.yield = 2; h = M("Crops sell for 10% more at the Tianguis"); h.sellBonus = 0.1f; t["marrek"] = T(m, h, true);
            m = Crops_("Beans +2", "beans"); m.yield = 2; h = M("Grow 10% faster"); h.speed = 0.1f; t["lucien"] = T(m, h, false);
            m = Crops_("Metzxochitl +1", "metz"); m.yield = 1; h = M("Every plot grows 5% faster, 10% at night"); h.speed = 0.05f; h.nightSpeed = 0.05f; t["noct"] = T(m, h, true);
            m = M("His plot grows 15% faster at night"); m.nightSpeed = 0.15f; h = Crops_("Metzxochitl grows 15% faster", "metz"); h.speed = 0.15f; t["ishan"] = T(m, h, true);
            m = M("His crops sell for 25% more"); m.sellBonus = 0.25f; h = M("Their crops sell for 15% more"); h.sellBonus = 0.15f; t["griff"] = T(m, h, false);
            m = Crops_("Beans grow 25% faster", "beans"); m.speed = 0.25f; h = El("Verdant crops grow 15% faster", Element.Verdant); h.speed = 0.15f; t["thane"] = T(m, h, true);
            m = Crops_("Marigold +1, his plot gives 20% more bond", "marigold"); m.yield = 1; m.bond = 0.2f; h = M("Every tender gets 50% more bond"); h.bond = 0.5f; t["lumen"] = T(m, h, true);
            m = Crops_("Maguey and tule reeds +1", "maguey", "tule"); m.yield = 1; h = El("Ember crops +1", Element.Ember); h.yield = 1; t["garrick"] = T(m, h, false);
            m = Crops_("Squash +1 and grows 10% faster", "squash"); m.yield = 1; m.speed = 0.1f; h = M("+1 harvest on the plot after his"); h.yield = 1; h.nextOnly = true; t["pip"] = T(m, h, false);
            m = M("His plot grows 20% faster at night"); m.nightSpeed = 0.2f; h = M("Grow 15% faster at night"); h.nightSpeed = 0.15f; t["toma"] = T(m, h, false);
            m = Crops_("Maize grows 25% faster", "maize"); m.speed = 0.25f; h = El("Solar crops +1", Element.Solar); h.yield = 1; t["bram"] = T(m, h, false);
            m = Crops_("Beans and maize +1", "beans", "maize"); m.yield = 1; h = M("Tianguis seeds cost 20% less"); h.seedDiscount = true; t["hector"] = T(m, h, true);
            m = Crops_("Amaranth +2", "amaranth"); m.yield = 2; h = Crops_("Amaranth and maguey grow 15% faster", "amaranth", "maguey"); h.speed = 0.15f; t["reyn"] = T(m, h, true);
            m = Crops_("Tule reeds grow 25% faster", "tule"); m.speed = 0.25f; h = El("Tide crops grow 15% faster", Element.Tide); h.speed = 0.15f; t["finn"] = T(m, h, false);
            m = M("15% chance his plot also gives a common seed"); m.commonSeed = 0.15f; h = M("Brings back one common seed every day"); h.dailySeed = true; t["jasper"] = T(m, h, true);
            m = Crops_("Cacao +1", "cacao"); m.yield = 1; h = M("5% chance of a rare seed"); h.rareSeed = 0.05f; t["ozric"] = T(m, h, false);
            m = Crops_("Chili and amaranth +1", "chili", "amaranth"); m.yield = 1; h = El("Ember crops grow 15% faster", Element.Ember); h.speed = 0.15f; t["corin"] = T(m, h, true);
            m = Crops_("Maguey grows 25% faster", "maguey"); m.speed = 0.25f; h = Crops_("Maguey and chili +1", "maguey", "chili"); h.yield = 1; t["kesh"] = T(m, h, false);
            // the seven newest heroes (owner-approved doc "Bug check follow-ups", 23 Dec): neighbours only
            m = Crops_("Maize grows 25% faster", "maize"); m.speed = 0.25f; h = M("Grow 10% faster"); h.speed = 0.1f; t["tavi"] = T(m, h, false);
            m = Crops_("Beans, squash and maize +1", "beans", "squash", "maize"); m.yield = 1; h = M("+1 harvest"); h.yield = 1; t["renzo"] = T(m, h, false);
            m = Crops_("Marigold grows 25% faster", "marigold"); m.speed = 0.25f; h = M("Their crops sell for 10% more"); h.sellBonus = 0.1f; t["nilo"] = T(m, h, false);
            m = Crops_("Amaranth +1, his plot gives 20% more bond", "amaranth"); m.yield = 1; m.bond = 0.2f; h = M("Their tenders get 30% more bond"); h.bond = 0.3f; t["tzayul"] = T(m, h, false);
            m = M("20% chance his plot also gives a common seed"); m.commonSeed = 0.2f; h = M("15% chance of a common seed"); h.commonSeed = 0.15f; t["breno"] = T(m, h, false);
            m = Crops_("Metzxochitl +2", "metz"); m.yield = 2; h = M("Grow 15% faster at night"); h.nightSpeed = 0.15f; t["lanu"] = T(m, h, false);
            m = Crops_("Tule reeds and beans +1", "tule", "beans"); m.yield = 1; h = El("Tide crops +1", Element.Tide); h.yield = 1; t["pizo"] = T(m, h, false);
            // young Ollin (23 Dec): the palace steward; keeps the store full
            m = Crops_("Squash and beans +1", "squash", "beans"); m.yield = 1; h = El("Arcane crops +1", Element.Arcane); h.yield = 1; t["ollin"] = T(m, h, false);
            // Ari Riverdrum (owner-approved, 24 Dec): the river captain
            m = Crops_("Tule reeds and beans +1", "tule", "beans"); m.yield = 1; h = El("Tide crops grow 15% faster", Element.Tide); h.speed = 0.15f; t["ari"] = T(m, h, false);
            // Xico Notchear (owner-approved, 24 Dec): the Maizecrown war captain
            m = Crops_("Maize +1 and grows 10% faster", "maize"); m.yield = 1; m.speed = 0.1f; h = El("Verdant crops grow 10% faster", Element.Verdant); h.speed = 0.1f; t["xico"] = T(m, h, false);
            // Cuica Emberstep (owner-approved, 24 Dec): the fire dancer
            m = Crops_("Chili and marigold +1", "chili", "marigold"); m.yield = 1; h = El("Ember crops grow 10% faster", Element.Ember); h.speed = 0.1f; t["cuica"] = T(m, h, false);
            m = Crops_("Beans and maize +1", "beans", "maize"); m.yield = 1; h = El("Arcane crops grow 10% faster", Element.Arcane); h.speed = 0.1f; t["kusi"] = T(m, h, false);
            return t;
        }

        public static Trait TraitOf(string heroId) { Trait t; return heroId != null && (Traits.TryGetValue(heroId, out t) || Traits.TryGetValue(Game.Card(heroId), out t)) ? t : null; }

        // =====================================================================
        // plots
        // =====================================================================

        public const int PlotSlots = 10, SunPlot = 9, LindenPlot = 8;
        public const float MaxSpeed = 0.5f, ElementSpeed = 0.25f;
        static readonly int[] PlotLevel = { 1, 1, 1, 8, 15, 25, 35, 45, 0, 60 };

        public static int AccountLevel { get { return Game.Save != null && Game.DB != null ? Account.Level : 1; } }

        public static bool Unlocked(int i)
        {
            if (i < 0 || i >= PlotSlots) return false;
            if (i == LindenPlot) { var l = Game.Owned("rowan"); return l != null && l.bond >= 5; }
            return AccountLevel >= PlotLevel[i];
        }

        public static string UnlockText(int i)
        {
            if (i == LindenPlot) return "Mazātl's herb bed: reach bond 5 with Mazātl";
            return "Opens at account level " + PlotLevel[i];
        }

        public static FarmPlot Plot(int i)
        {
            while (S.farmPlots.Count < PlotSlots) S.farmPlots.Add(new FarmPlot());
            return S.farmPlots[i];
        }

        public static bool Growing(int i) { var p = Plot(i); return !string.IsNullOrEmpty(p.crop); }
        public static bool Ready(int i) { var p = Plot(i); return Growing(i) && DateTime.UtcNow.Ticks >= p.readyAt; }
        public static float Progress(int i)
        {
            var p = Plot(i);
            if (!Growing(i)) return 0f;
            if (p.readyAt <= p.plantedAt) return 1f;
            return Mathf.Clamp01((float)(DateTime.UtcNow.Ticks - p.plantedAt) / (p.readyAt - p.plantedAt));
        }
        public static TimeSpan Left(int i) { var p = Plot(i); var t = new TimeSpan(Math.Max(0, p.readyAt - DateTime.UtcNow.Ticks)); return t; }

        public static int ReadyCount()
        {
            if (S == null) return 0;
            int n = 0;
            for (int i = 0; i < PlotSlots; i++) if (Unlocked(i) && Ready(i)) n++;
            return n;
        }

        static IEnumerable<int> Neighbours(int i) { if (i > 0) yield return i - 1; if (i < PlotSlots - 1) yield return i + 1; }

        static string TenderOf(int i)
        {
            if (!Unlocked(i)) return null;
            var t = Plot(i).tender;
            return string.IsNullOrEmpty(t) || Game.Owned(t) == null ? null : t;
        }

        /// <summary>Who tends which plot, optionally with one hero tried on plot `tryAt` (for the live preview).</summary>
        static string[] Crew(int tryAt = -1, string tryHero = null)
        {
            var crew = new string[PlotSlots];
            for (int i = 0; i < PlotSlots; i++) crew[i] = TenderOf(i);
            if (tryAt >= 0)
            {
                for (int i = 0; i < PlotSlots; i++) if (crew[i] == tryHero) crew[i] = null;
                crew[tryAt] = tryHero;
            }
            return crew;
        }

        /// <summary>Every ability that reaches plot i: (mod, its tender, from his own plot).</summary>
        static List<Mod> ModsOn(int i, string[] crew)
        {
            var list = new List<Mod>();
            var own = TraitOf(crew[i]);
            if (own != null) list.Add(own.own);
            for (int j = 0; j < PlotSlots; j++)
            {
                if (crew[j] == null) continue;
                var t = TraitOf(crew[j]);
                if (t == null) continue;
                bool near = Math.Abs(j - i) == 1;
                if (t.farmWide) list.Add(t.help);
                else if (t.help.nextOnly) { if (j == i - 1) list.Add(t.help); }
                else if (near) list.Add(t.help);
            }
            return list;
        }

        static bool AnyTender(string heroId, string[] crew) { foreach (var c in crew) if (c == heroId) return true; return false; }

        /// <summary>How much faster crop c grows on plot i (capped at 50%).</summary>
        public static float Speed(int i, CropDef c, int tryAt = -1, string tryHero = null)
        {
            var crew = Crew(tryAt, tryHero);
            float s = 0f;
            var hero = crew[i] != null ? Game.DB.Character(crew[i]) : null;
            if (hero != null && hero.element == c.element) s += ElementSpeed;
            foreach (var m in ModsOn(i, crew))
            {
                if (!m.Fits(c)) continue;
                s += m.speed + m.nightSpeed * (c.night ? 1f : 0.5f);
            }
            if (AccountLevel >= 40) s += 0.1f;   // canal water
            return Mathf.Min(MaxSpeed, s);
        }

        /// <summary>Hours crop c takes on plot i (Metzxochitl: hours of darkness).</summary>
        public static float Hours(int i, CropDef c, int tryAt = -1, string tryHero = null) { return c.hours / (1f + Speed(i, c, tryAt, tryHero)); }

        /// <summary>The harvest crop c gives on plot i before luck (capped at double the crop's base).</summary>
        public static int Yield(int i, CropDef c, int tryAt = -1, string tryHero = null)
        {
            var crew = Crew(tryAt, tryHero);
            int y = c.yield;
            if (crew[i] != null) y += 1;
            foreach (var m in ModsOn(i, crew)) if (m.yield > 0 && m.Fits(c)) y += m.yield;
            if (AccountLevel >= 20) y++;
            if (AccountLevel >= 50) y++;
            if (Array.IndexOf(Sisters, c.id) >= 0)
                foreach (int n in Neighbours(i))
                {
                    var o = Plot(n).crop;
                    if (Unlocked(n) && o != c.id && Array.IndexOf(Sisters, o) >= 0) { y++; break; }
                }
            return Mathf.Min(y, c.yield * 2);
        }

        /// <summary>Whether plot i's crop grows only after dark (Metzxochitl).</summary>
        static long ReadyTicks(CropDef c, float hours, DateTime fromUtc)
        {
            if (!c.night) return fromUtc.AddHours(hours).Ticks;
            // count only the dark hours (20:00 to 06:00, local), in quarter-hour steps, at most four days
            double need = hours, step = 0.25;
            var t = fromUtc;
            for (int k = 0; k < 4 * 24 * 4 && need > 0; k++)
            {
                int h = t.ToLocalTime().Hour;
                if (h >= 20 || h < 6) need -= step;
                t = t.AddHours(step);
            }
            return t.Ticks;
        }

        // =====================================================================
        // items
        // =====================================================================

        [AutoStaticsCleanup] static readonly Dictionary<string, Sprite> art = new Dictionary<string, Sprite>();
        /// <summary>Farm art from Resources/Farm (crop_maize, dish_atole, seed_bag, seed_rare, ui_farm...), or null.</summary>
        public static Sprite Art(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            Sprite sp;
            if (!art.TryGetValue(key, out sp)) art[key] = sp = Resources.Load<Sprite>("Farm/" + key);
            return sp;
        }
        public static Sprite CropArt(CropDef c) { return c != null ? Art("crop_" + c.id) : null; }
        public static Sprite DishArt(DishDef d) { return d != null ? Art("dish_" + d.id) : null; }

        public static int Count(string id) { foreach (var p in S.farmItems) if (p.id == id) return p.count; return 0; }
        public static void Add(string id, int n)
        {
            foreach (var p in S.farmItems) if (p.id == id) { p.count = Math.Max(0, p.count + n); return; }
            if (n > 0) S.farmItems.Add(new PurchaseCount { id = id, count = n });
        }
        public static string SeedId(string crop) { return "seed:" + crop; }
        public static string CropId(string crop) { return "crop:" + crop; }
        public static string DishId(string dish) { return "dish:" + dish; }

        /// <summary>Old Wild Tonics become Atole, one for one (same 400 EXP). Returns true if anything changed.</summary>
        public static bool AfterLoad(SaveData s)
        {
            bool changed = false;
            if (s.farmPlots == null) { s.farmPlots = new List<FarmPlot>(); changed = true; }
            if (s.farmItems == null) { s.farmItems = new List<PurchaseCount>(); changed = true; }
            if (s.farmBondToday == null) { s.farmBondToday = new List<PurchaseCount>(); changed = true; }
            if (s.tonics > 0)
            {
                string id = DishId("atole");
                var row = s.farmItems.Find(x => x.id == id);
                if (row == null) s.farmItems.Add(new PurchaseCount { id = id, count = s.tonics }); else row.count += s.tonics;
                s.tonics = 0;
                changed = true;
            }
            return changed;
        }

        /// <summary>A bag of common seeds (shop, tutorial, rewards): n seeds spread over the everyday crops.</summary>
        public static string GiveSeedBag(int n)
        {
            string[] common = { "maize", "maize", "beans", "squash", "chili", "tule" };
            for (int k = 0; k < n; k++) Add(SeedId(common[k % common.Length]), 1);
            return "+" + n + " seeds (maize, beans, squash, chili, tule reeds)";
        }

        /// <summary>Rare seeds (bosses, events): cacao, maguey or Metzxochitl, in turn.</summary>
        public static string GiveRareSeeds(int n)
        {
            string[] rare = { "cacao", "maguey", "metz" };
            var got = new Dictionary<string, int>();
            for (int k = 0; k < n; k++)
            {
                var id = rare[Random.Range(0, rare.Length)];
                Add(SeedId(id), 1);
                int c; got.TryGetValue(id, out c); got[id] = c + 1;
            }
            var parts = new List<string>();
            foreach (var kv in got) parts.Add("+" + kv.Value + " " + Crop(kv.Key).name + " seed" + (kv.Value > 1 ? "s" : ""));
            return string.Join(", ", parts.ToArray());
        }

        /// <summary>Seeds from a campaign mission's first clear: 2 rare ones from a boss, and a 35% chance of an amaranth or marigold
        /// seed. Repeats give none: event bosses do (Kyle, 31 Dec). Returns a note for the results, or null.</summary>
        public static string StageSeeds(bool boss, bool first) { return first ? GiveSeeds(boss ? 2 : 0, Random.value < CommonSeedChance ? 1 : 0) : null; }

        public const float RareSeedChance = 0.3f, CommonSeedChance = 0.35f;

        /// <summary>Seeds from event bosses, fought or skipped: each win has a 30% chance of a rare seed and 35% of an amaranth or marigold one.</summary>
        public static string EventBossSeeds(int wins)
        {
            int rare = 0, common = 0;
            for (int i = 0; i < wins; i++) { if (Random.value < RareSeedChance) rare++; if (Random.value < CommonSeedChance) common++; }
            return GiveSeeds(rare, common);
        }

        static string GiveSeeds(int rare, int common)
        {
            var parts = new List<string>();
            if (rare > 0) parts.Add(GiveRareSeeds(rare));
            int am = 0; for (int i = 0; i < common; i++) if (Random.value < 0.5f) am++;
            foreach (var kv in new[] { new KeyValuePair<string, int>("amaranth", am), new KeyValuePair<string, int>("marigold", common - am) })
            {
                if (kv.Value <= 0) continue;
                Add(SeedId(kv.Key), kv.Value);
                parts.Add("+" + kv.Value + " " + Crop(kv.Key).name + " seed" + (kv.Value > 1 ? "s" : ""));
            }
            if (parts.Count == 0) return null;
            Game.Commit();
            return "Seeds for the Chinampa Fields: " + string.Join(", ", parts.ToArray());
        }

        // =====================================================================
        // planting, tending, harvesting
        // =====================================================================

        public static bool Plant(int i, string crop)
        {
            var c = Crop(crop);
            if (c == null || !Unlocked(i) || Growing(i) || Count(SeedId(crop)) <= 0) return false;
            Add(SeedId(crop), -1);
            var p = Plot(i);
            float h = Hours(i, c);
            var now = DateTime.UtcNow;
            p.crop = crop; p.hours = c.hours; p.watered = false; p.plantedAt = now.Ticks; p.readyAt = ReadyTicks(c, h, now);
            Game.Commit();
            return true;
        }

        /// <summary>Puts a hero on plot i (taking him off any other plot); null clears it.</summary>
        public static void Assign(int i, string heroId)
        {
            if (!Unlocked(i)) return;
            for (int j = 0; j < PlotSlots; j++) if (Plot(j).tender == heroId && heroId != null) Plot(j).tender = "";
            Plot(i).tender = heroId ?? "";
            Retime();
            Game.Commit();
        }

        /// <summary>After the crew changes: every growing crop keeps the growth it has and finishes the rest at the new crew's speed.</summary>
        public static void Retime()
        {
            var now = DateTime.UtcNow;
            for (int i = 0; i < PlotSlots; i++)
            {
                var p = Plot(i);
                var c = Crop(p.crop);
                if (c == null || !Unlocked(i) || Ready(i) || p.readyAt <= p.plantedAt) continue;
                double prog = Math.Max(0.0, Math.Min(0.999, (double)(now.Ticks - p.plantedAt) / (p.readyAt - p.plantedAt)));
                p.readyAt = ReadyTicks(c, (float)((1.0 - prog) * Hours(i, c)), now);
                p.plantedAt = now.Ticks - (long)((p.readyAt - now.Ticks) * prog / (1.0 - prog));   // the growth bar stays where it was
            }
        }

        public class Haul
        {
            public Dictionary<string, int> crops = new Dictionary<string, int>();
            public Dictionary<string, int> seeds = new Dictionary<string, int>();
            public List<string> notes = new List<string>();
            public int gold, plots;
            public void Crop(string id, int n) { int c; crops.TryGetValue(id, out c); crops[id] = c + n; }
            public void Seed(string id, int n) { int c; seeds.TryGetValue(id, out c); seeds[id] = c + n; }

            public string Summary()
            {
                var parts = new List<string>();
                foreach (var kv in crops) parts.Add("+" + kv.Value + " " + Farm.Crop(kv.Key).name);
                foreach (var kv in seeds) parts.Add("+" + kv.Value + " " + Farm.Crop(kv.Key).name + " seed" + (kv.Value > 1 ? "s" : ""));
                if (gold > 0) parts.Add("+" + gold.ToString("N0") + " cacao beans");
                var s = string.Join(" · ", parts.ToArray());
                if (notes.Count > 0) s += "\n" + string.Join("\n", notes.ToArray());
                return s;
            }
        }

        /// <summary>Picks every ready plot, or just one. Replant (account level 30) sows the same seed again where you have one.</summary>
        public static Haul HarvestAll(int only = -1)
        {
            var haul = new Haul();
            var crew = Crew();
            var ready = new List<int>();
            for (int i = 0; i < PlotSlots; i++) if (Unlocked(i) && Ready(i)) ready.Add(i);
            int waiting = ready.Count;
            if (only >= 0) ready.RemoveAll(i => i != only);   // one plot by hand
            if (ready.Count == 0) return haul;
            var yields = new Dictionary<int, int>();
            foreach (int i in ready) yields[i] = Yield(i, Crop(Plot(i).crop));
            // Kemmet: the smallest harvest this round gets +1 (still within its cap)
            bool kemmet = AnyTender("kemmet", crew);
            if (kemmet && ready.Count == waiting)   // his +1 is for a whole round, not for each plot picked on its own
            {
                int low = ready[0];
                foreach (int i in ready) if (yields[i] < yields[low]) low = i;
                var c = Crop(Plot(low).crop);
                if (yields[low] < c.yield * 2) { yields[low]++; haul.notes.Add("Kemmet weighed the harvest: +1 " + c.name + "."); }
            }
            ResetBondDay();
            foreach (int i in ready)
            {
                var p = Plot(i);
                var c = Crop(p.crop);
                int y = yields[i];
                var mods = ModsOn(i, crew);
                // luck: a double harvest (may pass the cap)
                foreach (var m in mods) if (m.doubleChance > 0f && Random.value < m.doubleChance) { y *= 2; haul.notes.Add(c.name + " came in double!"); break; }
                haul.Crop(c.id, y);
                Add(CropId(c.id), y);
                // gold from Nsaku's haggling, seeds from Elden, Ozric, Jasper and the Sun Plot
                foreach (var m in mods)
                {
                    if (m.sellBonus > 0f && m != TraitOf("marrek")?.help) haul.gold += Mathf.RoundToInt(c.sell * y * m.sellBonus);
                    if (m.rareSeed > 0f && Random.value < m.rareSeed) { var r = RareRoll(); Add(SeedId(r), 1); haul.Seed(r, 1); }
                    if (m.commonSeed > 0f && Random.value < m.commonSeed) { var r = CommonRoll(); Add(SeedId(r), 1); haul.Seed(r, 1); }
                }
                if (i == SunPlot && Random.value < 0.05f) { var r = RareRoll(); Add(SeedId(r), 1); haul.Seed(r, 1); haul.notes.Add("The Sun Plot gave a rare seed."); }
                // the tender's bond: an hour grown is a point (more with Lumen, Caelum), 20 a day per hero
                if (crew[i] != null)
                {
                    float bonus = 1f;
                    foreach (var m in mods) bonus += m.bond;
                    int pts = Mathf.RoundToInt(p.hours * bonus);
                    // the 20-a-day cap is per card (bond is shared by his forms)
                    int room = 20 - BondToday(Game.Card(crew[i]));
                    pts = Mathf.Clamp(pts, 0, room);
                    if (pts > 0) { AddBondToday(Game.Card(crew[i]), pts); Game.AddBond(crew[i], pts); }
                }
                haul.plots++;
                string crop = p.crop;
                p.crop = ""; p.readyAt = p.plantedAt = 0; p.hours = 0f;
                if (AccountLevel >= 30 && Count(SeedId(crop)) > 0) Plant(i, crop);
            }
            S.gold += haul.gold;
            Game.Commit();
            return haul;
        }

        static string RareRoll() { string[] r = { "cacao", "maguey", "metz" }; return r[Random.Range(0, r.Length)]; }
        static string CommonRoll() { string[] r = { "maize", "beans", "squash", "chili", "tule" }; return r[Random.Range(0, r.Length)]; }

        static string Today { get { return Game.Today; } }
        static void ResetBondDay() { if (S.farmBondDay != Today) { S.farmBondDay = Today; S.farmBondToday.Clear(); } }
        static int BondToday(string id) { foreach (var p in S.farmBondToday) if (p.id == id) return p.count; return 0; }
        static void AddBondToday(string id, int n)
        {
            foreach (var p in S.farmBondToday) if (p.id == id) { p.count += n; return; }
            S.farmBondToday.Add(new PurchaseCount { id = id, count = n });
        }

        // ---------- small things to do on a visit (Kyle, 29 Dec) ----------

        /// <summary>The share of a crop's whole growing time that watering takes off, once a crop.</summary>
        public const float WaterShare = 0.1f;
        public const int TalkBond = 3, FindsADay = 3, FindBeans = 25;

        public static bool CanWater(int i) { return Unlocked(i) && Growing(i) && !Ready(i) && !Plot(i).watered; }

        public static bool Water(int i)
        {
            if (!CanWater(i)) return false;
            var p = Plot(i);
            p.readyAt = Math.Max(DateTime.UtcNow.Ticks, p.readyAt - (long)((p.readyAt - p.plantedAt) * (double)WaterShare));
            p.watered = true;
            Game.Commit();
            return true;
        }

        static void ResetVisitDay()
        {
            if (S.farmTalked == null) S.farmTalked = new List<string>();
            if (S.farmVisitDay == Today) return;
            S.farmVisitDay = Today; S.farmTalked.Clear(); S.farmFinds = 0;
        }

        /// <summary>A word with the hero on plot i: a little bond the first time each day (inside the farm's 20 a day). Returns the bond given.</summary>
        public static int Talk(int i)
        {
            ResetVisitDay(); ResetBondDay();
            var id = Plot(i).tender;
            if (string.IsNullOrEmpty(id)) return 0;
            string card = Game.Card(id);
            if (S.farmTalked.Contains(card)) return 0;
            S.farmTalked.Add(card);
            int pts = Mathf.Clamp(TalkBond, 0, Math.Max(0, 20 - BondToday(card)));
            if (pts > 0) { AddBondToday(card, pts); Game.AddBond(id, pts); }
            Game.Commit();
            return pts;
        }

        public static bool FindLeft { get { ResetVisitDay(); return S.farmFinds < FindsADay; } }

        /// <summary>The golden butterfly (or firefly) was caught: a seed one time in three, else a few beans. Returns what it gave, or null.</summary>
        public static string Catch()
        {
            if (!FindLeft) return null;
            S.farmFinds++;
            string got;
            if (Random.value < 0.34f) { var r = CommonRoll(); Add(SeedId(r), 1); got = "+1 " + Crop(r).name + " seed"; }
            else { S.gold += FindBeans; got = "+" + FindBeans + " cacao beans"; }
            Game.Commit();
            return got;
        }

        /// <summary>Jasper brings back a common seed once a day while he tends a plot. Returns the note, or null.</summary>
        public static string DailySeed()
        {
            if (!AnyTender("jasper", Crew()) || S.farmJasperDay == Today) return null;
            S.farmJasperDay = Today;
            var r = CommonRoll();
            Add(SeedId(r), 1);
            Game.Commit();
            return "Mapach brought back a " + Crop(r).name + " seed from his rounds.";
        }

        /// <summary>Places the best crew: each open plot in turn gets the free hero who adds the most to the whole farm.</summary>
        public static void AutoAssign()
        {
            for (int i = 0; i < PlotSlots; i++) if (Unlocked(i)) Plot(i).tender = "";
            var free = new List<string>();
            foreach (var h in Game.ActiveHeroes()) if (Game.DB.Character(h.id) != null) free.Add(h.id);   // one per card (shifts)
            for (int i = 0; i < PlotSlots; i++)
            {
                if (!Unlocked(i) || free.Count == 0) continue;
                string best = null; float bestScore = float.MinValue;
                foreach (var id in free)
                {
                    Plot(i).tender = id;
                    float s = FarmScore();
                    if (s > bestScore + 0.0001f) { bestScore = s; best = id; }
                }
                Plot(i).tender = best ?? "";
                free.Remove(best);
            }
            Retime();
            Game.Commit();
        }

        /// <summary>The farm's harvest per hour across every open plot (empty plots counted as maize).</summary>
        static float FarmScore()
        {
            float s = 0f;
            for (int i = 0; i < PlotSlots; i++)
            {
                if (!Unlocked(i)) continue;
                var c = Crop(Growing(i) ? Plot(i).crop : "maize");
                s += Yield(i, c) * (1f + Speed(i, c)) / Mathf.Max(0.5f, c.hours) * c.sell;
            }
            return s;
        }

        // =====================================================================
        // the kitchen, the Tianguis, feeding heroes
        // =====================================================================

        public static int CookBatch { get { return AccountLevel >= 10 ? 10 : 1; } }

        public static int CanCook(DishDef d)
        {
            int n = int.MaxValue;
            for (int k = 0; k < d.need.Length; k++) n = Math.Min(n, Count(CropId(d.need[k])) / d.count[k]);
            return n == int.MaxValue ? 0 : n;
        }

        public static int Cook(DishDef d, int want)
        {
            int n = Math.Min(want, CanCook(d));
            if (n <= 0) return 0;
            for (int k = 0; k < d.need.Length; k++) Add(CropId(d.need[k]), -d.count[k] * n);
            Add(DishId(d.id), n);
            Game.Commit();
            return n;
        }

        static bool CrewHas(string id) { return AnyTender(id, Crew()); }
        public static int SellPrice(CropDef c) { return Mathf.RoundToInt(c.sell * (CrewHas("marrek") ? 1.1f : 1f)); }
        public static int SeedPrice(CropDef c) { return Mathf.RoundToInt(c.seedPrice * (CrewHas("hector") ? 0.8f : 1f)); }
        public static bool SeedOnSale(CropDef c) { return !c.rare && c.seedPrice > 0 && AccountLevel >= c.seedLevel; }

        public static int Sell(string crop, int n)
        {
            var c = Crop(crop);
            n = Math.Min(n, Count(CropId(crop)));
            if (c == null || n <= 0) return 0;
            Add(CropId(crop), -n);
            int g = SellPrice(c) * n;
            S.gold += g;
            Game.Commit();
            return g;
        }

        public static bool BuySeeds(string crop, int n)
        {
            var c = Crop(crop);
            if (c == null || !SeedOnSale(c)) return false;
            int cost = SeedPrice(c) * n;
            if (S.gold < cost) return false;
            S.gold -= cost;
            Add(SeedId(crop), n);
            Game.Commit();
            return true;
        }

        public const int StaminaItemsPerDay = 3;
        public static int StaminaItemsLeft()
        {
            if (S.staminaDay != Today) return StaminaItemsPerDay;
            return Math.Max(0, StaminaItemsPerDay - S.staminaUses);
        }
        public static void CountStaminaItem()
        {
            if (S.staminaDay != Today) { S.staminaDay = Today; S.staminaUses = 0; }
            S.staminaUses++;
        }

        /// <summary>Feeds hero h one dish. Returns a line for a toast, or null if it can't be used.</summary>
        public static string Feed(HeroSave h, DishDef d)
        {
            if (h == null || d == null || Count(DishId(d.id)) <= 0) return null;
            var c = Game.DB.Character(h.id);
            string name = c != null ? c.ShortName : "He";
            bool fav = IsFavourite(h.id, d.id);
            if (d.stamina > 0)
            {
                if (StaminaItemsLeft() <= 0) return null;
                CountStaminaItem();
                Add(DishId(d.id), -1);
                Account.Add(d.stamina);
                Game.Commit();
                return "+" + d.stamina + " stamina." + (fav ? " " + name + "'s favourite!" : "");
            }
            if (d.exp > 0 && h.level >= Game.LevelCap && h.bond >= Game.BondCap(h.id)) return null;
            if (d.gift && h.bond >= Game.BondCap(h.id)) return null;
            Add(DishId(d.id), -1);
            var parts = new List<string>();
            if (d.exp > 0 && h.level < Game.LevelCap) { Game.AddXp(h, d.exp); parts.Add("+" + d.exp.ToString("N0") + " EXP"); }
            int bond = d.gift ? Shop.GiftBond(h.id, true) / 2 : d.bond;
            if (fav) bond *= 2;
            if (bond > 0 && h.bond < Game.BondCap(h.id))
            {
                bool up = Game.AddBond(h.id, bond);
                parts.Add("+" + bond + " bond" + (up ? " (bond " + h.bond + "!)" : ""));
            }
            Game.Commit();
            return string.Join(" · ", parts.ToArray()) + (fav ? "\n" + FavouriteLine(name, d) : "");
        }

        static string FavouriteLine(string name, DishDef d) { return name + " lights up. " + d.name + " is his favourite!"; }

        /// <summary>Test mode: moves plot i's growth on to the given share (1 = ready now), keeping its total time.</summary>
        public static void TestGrow(int i, float share)
        {
            var p = Plot(i);
            if (!Growing(i) || p.readyAt <= p.plantedAt) return;
            long dur = p.readyAt - p.plantedAt, now = DateTime.UtcNow.Ticks;
            p.plantedAt = now - (long)(dur * Mathf.Clamp01(share));
            p.readyAt = p.plantedAt + dur;
            Game.Commit();
        }

        /// <summary>Test mode: plenty of every seed, crop and dish.</summary>
        public static void FillForTest()
        {
            foreach (var c in Crops) { if (Count(SeedId(c.id)) < 99) Add(SeedId(c.id), 99 - Count(SeedId(c.id))); if (Count(CropId(c.id)) < 99) Add(CropId(c.id), 99 - Count(CropId(c.id))); }
            foreach (var d in Dishes) if (Count(DishId(d.id)) < 99) Add(DishId(d.id), 99 - Count(DishId(d.id)));
        }
    }

    /// <summary>One plot in Chinampa Fields (Save.farmPlots, index 0-9).</summary>
    [Serializable]
    public class FarmPlot
    {
        public string crop = "", tender = "";
        public long plantedAt, readyAt;   // UTC ticks
        public float hours;               // the crop's base hours (tending bond)
        public bool watered;              // this crop has had its water (once each)
    }
}
