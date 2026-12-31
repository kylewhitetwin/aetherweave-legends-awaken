using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// Room for the heroes by the fire (Kyle, 28 Dec 2026: "in 16:9 there are overlapping characters"). Each stands in a space as
    /// wide as his own body, all at one scale: as big as the screen's width allows, so they never cover each other on a 16:9
    /// screen and grow back to full size on a long phone. The widths are measured from the pictures by Tools/art/hearth_widths.py.
    /// </summary>
    public static class HearthFit
    {
        /// <summary>Where a hero stands: the middle of his picture, the middle of his body, and the picture's size.</summary>
        public struct Spot { public float art, body, size, left, right; }

        // picture:left:right, his body's edges in percent of the picture's width
        const string Widths =
            // widths: begin
            "ari:6:93 aurelian:30:76 aurelian_aztec-sea-emperor:8:78 aurelian_pirate-king:12:78 bartholomew:3:95 " +
            "bartholomew_aztec-thorn-emperor:16:88 bartholomew_winter-briar-king:5:96 bram:0:96 " +
            "bram_aztec-pit-champion:5:90 bram_pirate-brawler:0:96 bram_spanish-pit-fighter:0:96 brannoc:6:95 breno:11:90 " +
            "caelum:22:77 caelum_spanish-matador:18:84 caelum_sun-festival-dancer:2:88 caelum_winter-waltz-sovereign:23:76 " +
            "corin:16:79 corin_plague-doctor:17:79 corin_sun-festival-medic:14:90 cuica:10:72 durgan:0:96 " +
            "durgan_aztec-usurper:0:97 durgan_pirate-marauder:2:94 elden:11:90 elden_chinese-physician:11:90 " +
            "elden_sun-festival-healer:11:91 finn:10:91 finn_aztec-tide-warrior:9:93 finn_pirate-captain:14:91 " +
            "garrick:13:89 garrick_arena-pit-champion:13:89 garrick_molten-forge-lord:7:89 griff:25:70 " +
            "griff_aztec-blood-priest:27:71 griff_punk-riot:25:72 hector:7:89 hildergrant:17:87 " +
            "hildergrant_fortune-teller-mystic:15:87 hildergrant_western-cowboy:21:84 ishan:22:88 " +
            "ishan_chinese-astronomer:16:85 ishan_pirate-navigator:4:90 jasper:15:76 jasper_aztec-temple-runner:17:79 " +
            "jasper_desert-courier:14:80 kael:18:83 kael_aztec-ember-duelist:18:89 kael_ronin-ashwalker:14:89 kemmet:20:79 " +
            "kesh:23:69 kesh_brave-knight:25:77 kesh_vampire:19:76 kusi:20:81 lanu:0:100 lin:21:95 lucien:17:84 " +
            "lucien_aztec-dawn-lancer:7:99 lucien_spanish-lancer:14:87 lumen:4:93 lumen_comet-herald:2:89 " +
            "lumen_royal-court-minstrel:1:92 marrek:11:93 marrek_lantern-boatman:14:94 marrek_tide-admiral:16:93 nilo:3:91 " +
            "noct:10:81 noct_aztec-warrior-bard:5:93 noct_sun-festival-mourner:25:72 ollin:21:81 ozric:3:89 " +
            "ozric_ancient-chinese:5:92 ozric_conquistador-merchant:26:73 pip:15:84 pip_aztec-temple-guard:11:82 " +
            "pip_pirate-cabin-mouse:26:76 pizo:8:92 renzo:0:86 reyn:21:83 reyn_mirage-dancer:1:97 reyn_night-hunter:23:81 " +
            "rowan:20:81 rowan_blacksmiths-apprentice:23:83 rowan_cherry-blossom-monk:10:86 tavi:0:100 tezca:14:91 " +
            "tezca_eclipse-herald:20:90 tezca_prince:9:93 tezca_sun-festival-dancer:19:87 thane:9:94 " +
            "thane_sun-temple-elder:10:94 thane_winter-warden:2:99 toma:19:73 toma_aztec-sun-priest:3:87 " +
            "toma_winter-lantern-bearer:9:88 tzayul:0:98 vesper:20:79 vesper_aztec-eclipse-priest:16:79 " +
            "vesper_winter-eclipse-sovereign:17:90 xico:8:99 ";
            // widths: end

        static Dictionary<string, Vector2> table;
        /// <summary>The left and right edge of his body as shares of the picture; about the usual ones for a picture not measured yet.</summary>
        public static Vector2 Body(string picture)
        {
            if (table == null)
            {
                table = new Dictionary<string, Vector2>();
                foreach (var row in Widths.Split(' '))
                {
                    var p = row.Split(':');
                    if (p.Length == 3) table[p[0]] = new Vector2(int.Parse(p[1]) / 100f, int.Parse(p[2]) / 100f);
                }
            }
            Vector2 v;
            return picture != null && table.TryGetValue(picture, out v) ? v : new Vector2(0.12f, 0.88f);
        }
        public static bool Measured(string picture) { Body(picture); return picture != null && table.ContainsKey(picture); }

        /// <summary>Stands them side by side from left to right between two edges. pictures: their cut-outs' names; scale: how big each
        /// is beside the others (1 for the one in front). Room left over is shared out between them.</summary>
        public static Spot[] Row(IList<string> pictures, IList<float> scale, float left, float right, float most, float least)
        {
            int n = pictures.Count;
            var spots = new Spot[n];
            if (n == 0) return spots;
            float all = 0f;
            var body = new Vector2[n];
            for (int i = 0; i < n; i++) { body[i] = Body(pictures[i]); all += (body[i].y - body[i].x) * scale[i]; }
            float size = Mathf.Clamp((right - left) / Mathf.Max(0.01f, all), least, most);
            float gap = (right - left - size * all) / n;   // below zero only when even the smallest size doesn't fit
            float x = left + gap * 0.5f;
            for (int i = 0; i < n; i++)
            {
                float s = size * scale[i], w = (body[i].y - body[i].x) * s;
                spots[i] = new Spot { size = s, left = x, right = x + w, body = x + w * 0.5f, art = x - body[i].x * s + s * 0.5f };
                x += w + gap;
            }
            return spots;
        }
    }
}
