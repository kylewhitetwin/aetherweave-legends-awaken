using Unity.Scripting.LifecycleManagement;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>Owner, 21 Dec: the boss phase (a boss falling to half health: a close-up with a roar and a banner, the arena
    /// turns red, the weather builds and the music moves to the boss track) and the 3D battle's sounds: weather loops,
    /// arena ambience, element hits and impact sounds. Clips live in Resources/Audio/Battle3D (cut from the owner's Sonniss
    /// pack); any clip that's missing is simply skipped.</summary>
    public partial class Battle3DScreen
    {
        readonly HashSet<BattleUnit> bossPhased = new HashSet<BattleUnit>();
        float thunderNext = -1f;

        [AutoStaticsCleanup] static readonly Dictionary<string, AudioClip> sounds = new Dictionary<string, AudioClip>();
        static AudioClip Sound(string name)
        {
            AudioClip c;
            if (!sounds.TryGetValue(name, out c)) { c = Resources.Load<AudioClip>("Audio/Battle3D/" + name); sounds[name] = c; }
            return c;
        }

        static void PlaySound(string name, float volume, float pitch = 1f)
        {
            var a = AudioManager.I; var c = Sound(name);
            if (a != null && c != null) a.PlayClip(c, volume, pitch);
        }

        [AutoStaticsCleanup] static readonly Dictionary<string, float> lastSound = new Dictionary<string, float>();
        static void PlaySoundOnce(string name, float volume)
        {
            float last; float now = Time.unscaledTime;
            if (lastSound.TryGetValue(name, out last) && now - last < 0.09f) return;
            lastSound[name] = now;
            PlaySound(name, volume, Random.Range(0.94f, 1.06f));
        }

        static string ElementSound(Element e)
        {
            switch (e)
            {
                case Element.Ember: return "el_ember";
                case Element.Verdant: return "el_verdant";
                case Element.Tide: return "el_tide";
                case Element.Solar: return "el_solar";
                default: return "el_arcane";
            }
        }

        /// <summary>A looping sound on the arena (removed with it when the arena is rebuilt or closed).</summary>
        void Loop(Transform root, string name, float volume)
        {
            var c = Sound(name);
            var a = AudioManager.I;
            if (c == null || a == null) return;
            var go = new GameObject("Loop_" + name);
            go.transform.SetParent(root, false);
            var s = go.AddComponent<AudioSource>();
            s.clip = c; s.loop = true; s.playOnAwake = false; s.spatialBlend = 0f;
            s.volume = a.SoundOn ? volume * a.SfxVolume : 0f;
            s.time = Random.value * Mathf.Max(0f, c.length - 0.1f);   // not every battle starts at the same spot
            s.Play();
        }

        /// <summary>The weather's loop and the arena's own ambience (and torches crackling where there are braziers).</summary>
        void BuildSounds(Transform root)
        {
            switch (weather)
            {
                case Weather.Rain: Loop(root, "wx_rain", 0.5f); thunderNext = Time.unscaledTime + Random.Range(8f, 18f); break;
                case Weather.Ash: Loop(root, "wx_ash", 0.3f); break;
            }
            if (arena == ProtoArena.Summit || arena == ProtoArena.SkyIsles) Loop(root, "wx_wind", 0.35f);
            switch (arena)
            {
                case ProtoArena.Jungle: Loop(root, "amb_jungle", 0.35f); break;
                case ProtoArena.Forest: case ProtoArena.ShatteredArches: if (timeOfDay != ProtoTime.Night) Loop(root, "amb_meadow", 0.3f); break;
                case ProtoArena.SkyIsles: Loop(root, "amb_market", 0.18f); break;
                case ProtoArena.Duskwood: case ProtoArena.RootHollow: Loop(root, "amb_duskwood", 0.3f); break;
                case ProtoArena.NightLoom: Loop(root, "amb_loom", 0.25f); break;
            }
            if (reflective.Count > 0 || arena == ProtoArena.Jungle || arena == ProtoArena.Forest) Loop(root, "amb_water", 0.15f);
            if (braziers.Count > 0) Loop(root, "amb_torches", 0.18f);
        }

        void UpdateSounds()
        {
            if (thunderNext > 0f && weather == Weather.Rain && Time.unscaledTime >= thunderNext)
            {
                thunderNext = Time.unscaledTime + Random.Range(14f, 28f);
                PlaySound("wx_thunder", 0.5f);
                FlashLight(new Vector3(Random.Range(-30f, 30f), 40f, 40f), new Color(0.8f, 0.85f, 1f), 1.5f, 120f, 0.35f);   // a flicker of lightning
            }
        }

        // ---------- the boss phase ----------

        bool NeedsBossPhase(BattleUnit u) { return u != null && u.isBoss && !u.dead && u.HpRatio <= 0.5f && !bossPhased.Contains(u); }

        IEnumerator BossPhase(View bv)
        {
            bossPhased.Add(bv.unit);
            FocusOn(bv);
            CastAura(bv, new Color(1f, 0.22f, 0.15f, 1f));
            PlaySound("boss_roar", 0.9f);
            PlaySound("boss_braam", 0.7f);
            Banner(bv.unit.name + " grows fierce", new Color32(255, 110, 90, 255));
            shake = 0.5f;
            Haptics.Hit(true);
            RedArena(1.6f);
            BuildWeather();
            var boss = ProtoMaps.Music(map != null && !string.IsNullOrEmpty(map.bossMusic) ? map.bossMusic : "boss", stage);
            if (boss != null && AudioManager.I != null) AudioManager.I.PlayMusicClip(boss);
            yield return Wait(1.4f);
            focusOn = null;
        }

        /// <summary>The light, fog and sky lean toward a deep red over a moment and stay there.</summary>
        void RedArena(float time)
        {
            if (world == null) return;
            var red = new Color(1f, 0.32f, 0.24f);
            Color sun0 = sunLight != null ? sunLight.color : Color.white, fill0 = fillLight != null ? fillLight.color : Color.white;
            Color fog0 = RenderSettings.fogColor, amb0 = RenderSettings.ambientLight, bg0 = cam.backgroundColor;
            var holder = new GameObject("BossRed");
            holder.transform.SetParent(world.transform, false);
            effects.Add(new Fx { t = holder.transform, life = time, step = (f, k) =>
            {
                float e = k * k * (3f - 2f * k);
                if (sunLight != null) sunLight.color = Color.Lerp(sun0, Color.Lerp(sun0, red, 0.55f), e);
                if (fillLight != null) fillLight.color = Color.Lerp(fill0, Color.Lerp(fill0, red, 0.4f), e);
                RenderSettings.fogColor = Color.Lerp(fog0, Color.Lerp(fog0, new Color(0.45f, 0.1f, 0.08f), 0.55f), e);
                var amb = Color.Lerp(amb0, Color.Lerp(amb0, new Color(0.5f, 0.15f, 0.12f), 0.45f), e);
                RenderSettings.ambientLight = amb;
                if (RenderKit.Urp) RenderKit.SetAmbient(amb * 1.1f, amb, amb * 0.75f);
                cam.backgroundColor = Color.Lerp(bg0, Color.Lerp(bg0, new Color(0.35f, 0.06f, 0.05f), 0.5f), e);
            } });
            torchBase *= 1.25f;
        }

        /// <summary>The weather builds: heavier rain and snow, thicker fog, ash turns to falling embers.</summary>
        void BuildWeather()
        {
            if (world == null) return;
            var root = drops.Count > 0 && drops[0].t != null ? drops[0].t.parent : world.transform;
            int q = ProtoSettings.Quality;
            switch (weather)
            {
                case Weather.Rain:
                {
                    int n = q == 0 ? 40 : q == 1 ? 90 : 150;
                    var col = new Color(0.85f, 0.85f, 0.95f, 0.42f);
                    for (int i = 0; i < n; i++) { var d = NewDrop(root, "Rain", ProtoTextures.Streak(), col, 0.05f, 1.2f, 19f + Random.value * 5f); Respawn(d, true); drops.Add(d); }
                    wind *= 1.6f;
                    break;
                }
                case Weather.Snow:
                    foreach (var d in drops) d.speed *= 1.6f;
                    wind *= 2.2f;
                    break;
                case Weather.Ash:
                    foreach (var d in drops) if (d.r != null) d.r.material.color = new Color(1f, 0.45f + Random.value * 0.2f, 0.18f, 0.9f);
                    break;
            }
            foreach (var f in fogBanks)
                if (f.r != null) { var c = f.r.material.color; c.a = Mathf.Min(0.6f, c.a * 1.6f); c = Color.Lerp(c, new Color(0.5f, 0.15f, 0.12f, c.a), 0.4f); f.r.material.color = c; }
        }
    }
}
