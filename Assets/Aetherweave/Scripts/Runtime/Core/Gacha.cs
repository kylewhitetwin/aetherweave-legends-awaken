using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    public class PullResult
    {
        public CharacterData hero;
        /// <summary>A weapon instead of a hero (banners that mix them in); weaponLabel is what Weapons.Grant said ("New", "+1").</summary>
        public WeaponData weapon;
        public string weaponLabel = "";
        public bool isNew;
        public bool featured;
        public int pullNumber;
        public string dupLabel = "";
    }

    public class GachaSimulation
    {
        public int pulls, count5, count4, count3, featured5, offBanner5;
        public float averagePullsPer5;
        public int maxPullsFor5;
        public int[] histogram = new int[10];
        public Dictionary<string, int> perHero = new Dictionary<string, int>();
    }

    /// <summary>Summon logic. Pure: works on a PitySave so the Gacha Lab can simulate without touching the player's save.</summary>
    public static class Gacha
    {
        public static List<CharacterData> Pool(GameDatabase db, int rarity)
        {
            var list = new List<CharacterData>();
            foreach (var c in db.characters)
                if (c != null && c.rarity == rarity && db.gacha.InStandard(c)) list.Add(c);
            return list;
        }

        /// <summary>The heroes of a rarity a banner summons from: its own list when it has heroes of that rarity, else the standard pool.</summary>
        public static List<CharacterData> Pool(GameDatabase db, BannerData banner, int rarity)
        {
            if (banner != null && banner.pool != null && banner.pool.Count > 0)
            {
                var own = banner.pool.FindAll(c => c != null && c.rarity == rarity && !c.unreleased);
                if (own.Count > 0) return own;
            }
            return Pool(db, rarity);
        }

        static bool OwnPool(BannerData b, int rarity) { return b != null && b.pool != null && b.pool.Exists(c => c != null && c.rarity == rarity); }

        static CharacterData Pick(List<CharacterData> l, System.Random rng)
        {
            return l.Count == 0 ? null : l[rng.Next(l.Count)];
        }

        public static PullResult Roll(GameDatabase db, BannerData banner, PitySave p, System.Random rng)
        {
            var cfg = db.gacha;
            p.pity5++; p.pity4++;
            var res = new PullResult { pullNumber = p.pity5 };
            double r = rng.NextDouble();
            float p5 = cfg.Rate5At(p.pity5);
            int rarity = r < p5 ? 5 : (p.pity4 >= cfg.pity4 || r < p5 + cfg.rate4) ? 4 : 3;
            bool pity4Hit = rarity == 4 && r >= p5 + cfg.rate4;   // the every-10 guarantee made this a 4-star: it gives a hero
            bool mix = cfg.MixesWeapons(banner);
            if (rarity == 5)
            {
                p.pity5 = 0;
                if (banner.featured5 == null && OwnPool(banner, 5)) res.hero = Pick(Pool(db, banner, 5), rng);   // a banner with its own 5-stars
                else if (banner.featured5 != null)
                {
                    if (p.guaranteed || rng.NextDouble() < banner.featured5Chance) { res.hero = banner.featured5; res.featured = true; p.guaranteed = false; }
                    else { res.hero = Pick(Pool(db, 5), rng); p.guaranteed = true; }
                }
                else
                {
                    // standard banner: a wishlisted 5-star works like a featured one (50/50, then guaranteed)
                    var wish = WishHero(db, p);
                    if (wish != null)
                    {
                        if (p.guaranteed || rng.NextDouble() < 0.5) { res.hero = wish; res.featured = true; p.guaranteed = false; }
                        else
                        {
                            var others = Pool(db, 5); others.Remove(wish);
                            res.hero = Pick(others, rng) ?? wish; res.featured = res.hero == wish; p.guaranteed = res.hero != wish;
                        }
                    }
                    else res.hero = Pick(Pool(db, 5), rng);
                }
                if (res.hero == null) rarity = 4;
            }
            if (rarity == 4 && res.hero == null)
            {
                p.pity4 = 0;
                // weapons mixed in (owner, 23 Dec): a third of natural 4-stars are a 4-star weapon; the guarantee is always a hero
                if (mix && !pity4Hit && rng.NextDouble() < cfg.weaponShare4)
                {
                    var wp = Weapons.Pool(4);
                    if (wp.Count > 0) { res.weapon = wp[rng.Next(wp.Count)]; return res; }
                }
                if (banner.featured4 != null && banner.featured4.Count > 0 && rng.NextDouble() < banner.featured4Chance)
                { res.hero = Pick(banner.featured4, rng); res.featured = true; }
                else res.hero = Pick(Pool(db, banner, 4), rng);
                if (res.hero == null) rarity = 3;
            }
            if (res.hero == null && mix && rng.NextDouble() < cfg.weaponShare3)
            {
                var wp = Weapons.Pool(3);
                if (wp.Count > 0) { res.weapon = wp[rng.Next(wp.Count)]; return res; }
            }
            if (res.hero == null) res.hero = Pick(Pool(db, banner, 3), rng);
            return res;
        }

        /// <summary>The standard banner's wishlisted 5-star, if it's still in the standard pool.</summary>
        public static CharacterData WishHero(GameDatabase db, PitySave p)
        {
            if (p == null || string.IsNullOrEmpty(p.wish) || !db.gacha.WishlistOpen) return null;
            var c = db.Character(p.wish);
            return c != null && c.rarity == 5 && db.gacha.InStandard(c) ? c : null;
        }

        /// <summary>Adds a pulled hero to the save: new hero, or an awakening for a duplicate.</summary>
        public static void Grant(PullResult r)
        {
            if (r.weapon != null) { r.weaponLabel = Weapons.Grant(r.weapon); return; }   // a duplicate ascends the copy you own
            if (r.hero == null) return;
            var h = Game.Owned(r.hero.id);
            Game.Save.moonglints += Game.DB.gacha.Rebate(r.hero.rarity) * (h == null ? 1 : 2);
            if (h == null) { Game.AddHero(r.hero.id); r.isNew = true; BeyondShop.GrantTitle(); return; }   // a new form shares its card's bond; Corin, Lucien and Lumen from a banner light their origins pins too
            r.dupLabel = Ascension.Duplicate(r.hero);
        }

        public static GachaSimulation Simulate(GameDatabase db, BannerData banner, int pulls, int seed)
        {
            var rng = new System.Random(seed);
            var p = new PitySave { bannerId = "sim" };
            var s = new GachaSimulation { pulls = pulls };
            int since = 0, total5Pulls = 0;
            for (int i = 0; i < pulls; i++)
            {
                since++;
                var r = Roll(db, banner, p, rng);
                if (r.hero == null) continue;
                int n;
                s.perHero.TryGetValue(r.hero.id, out n);
                s.perHero[r.hero.id] = n + 1;
                if (r.hero.rarity == 5)
                {
                    s.count5++;
                    if (r.featured) s.featured5++; else s.offBanner5++;
                    total5Pulls += since;
                    s.maxPullsFor5 = Mathf.Max(s.maxPullsFor5, since);
                    int bucket = Mathf.Clamp((since - 1) / 10, 0, s.histogram.Length - 1);
                    s.histogram[bucket]++;
                    since = 0;
                }
                else if (r.hero.rarity == 4) s.count4++;
                else s.count3++;
            }
            s.averagePullsPer5 = s.count5 > 0 ? (float)total5Pulls / s.count5 : 0;
            return s;
        }
    }
}
