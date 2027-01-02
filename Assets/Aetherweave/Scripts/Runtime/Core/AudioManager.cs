using Unity.Scripting.LifecycleManagement;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>How a voice line ducks the rest of the mix while it plays (owner's standing mix rule, 23 Dec: music ducks
    /// whenever someone speaks).</summary>
    public enum VoiceDuck
    {
        /// <summary>Home, dialogue, hero-screen and townsfolk lines: music -8 dB.</summary>
        Dialogue,
        /// <summary>Battle barks (skill, hit, ko, win): music -5 dB and effects -3 dB, so impacts don't mask the first syllable.</summary>
        Bark,
        /// <summary>No automatic ducking: summon intros keep their own hand-mixed ducking.</summary>
        None
    }

    /// <summary>
    /// Music with crossfades, a small pool of sound-effect sources and the voice channel: three buses (Music, Effects,
    /// Voice), each with its own Settings slider. While a voice line plays, the voice channel ducks the other buses by
    /// its <see cref="VoiceDuck"/> kind: a fast attack (75 ms) when the line starts, a smooth release (500 ms) once it
    /// ends. Ducking is driven by the line starting and ending, not by listening to the audio. Phone speakers at about
    /// half volume are the reference: every word should be clear over the music at game level.
    /// </summary>
    public partial class AudioManager : MonoBehaviour
    {
        [AutoStaticsCleanup] public static AudioManager I { get; private set; }
        AudioSource musicA, musicB;
        readonly List<AudioSource> pool = new List<AudioSource>();
        MusicTrack current = MusicTrack.None;
        Coroutine fade;
        readonly Dictionary<string, float> lastPlayed = new Dictionary<string, float>();

        AudioClip currentClip;
        public MusicTrack CurrentTrack { get { return current; } }
        public AudioClip CurrentClip { get { return currentClip; } }
        public float MusicVolume { get { return PlayerPrefs.GetFloat("aw.music", 0.6f); } set { PlayerPrefs.SetFloat("aw.music", value); Apply(); } }
        public float SfxVolume { get { return PlayerPrefs.GetFloat("aw.sfx", 0.8f); } set { PlayerPrefs.SetFloat("aw.sfx", value); } }
        public bool SoundOn { get { return PlayerPrefs.GetInt("aw.sound", 1) == 1; } set { PlayerPrefs.SetInt("aw.sound", value ? 1 : 0); Apply(); } }
        /// <summary>Voice volume (Settings > Voice volume): heroes' recorded lines and townsfolk babble. 0 turns them off like the switch.</summary>
        public float VoiceVolume { get { return PlayerPrefs.GetFloat("aw.voice", 0.8f); } set { PlayerPrefs.SetFloat("aw.voice", value); } }
        /// <summary>Settings > Voices on/off switch, separate from the volume so turning voices back on keeps the old level.</summary>
        public bool VoicesEnabled { get { return PlayerPrefs.GetInt("aw.voices.on", 1) == 1; } set { PlayerPrefs.SetInt("aw.voices.on", value ? 1 : 0); if (!value) StopVoice(); } }
        public bool VoicesOn { get { return SoundOn && VoicesEnabled && VoiceVolume > 0.01f; } }
        AudioSource voice;

        public void PlayVoice(AudioClip clip, float volume = 1f, VoiceDuck duckKind = VoiceDuck.Dialogue)
        {
            if (clip == null || !VoicesOn) return;
            if (voiceFade != null) { StopCoroutine(voiceFade); voiceFade = null; }
            voice.Stop();
            voice.clip = clip;
            voice.volume = VoiceVolume * volume;
            voiceDuckKind = duckKind;
            voice.Play();
        }

        // ---- voice ducking (owner's mix rule, 23 Dec) ----
        const float AttackSeconds = 0.075f, ReleaseSeconds = 0.5f, HoldSeconds = 0.12f;
        const float DialogueMusicDb = -8f, BarkMusicDb = -5f, BarkSfxDb = -3f;
        VoiceDuck voiceDuckKind = VoiceDuck.None;
        float musicDuckDb, sfxDuckDb, lastSpokeAt = -10f;
        float musicReleaseRate, sfxReleaseRate;

        /// <summary>The music's voice-duck gain (1 = none); part of every music volume.</summary>
        float VoiceMusicGain { get { return Mathf.Pow(10f, musicDuckDb / 20f); } }
        /// <summary>The effects' voice-duck gain (1 = none). Sources outside the pool can multiply their volume by it.</summary>
        public float SfxDuckGain { get { return Mathf.Pow(10f, sfxDuckDb / 20f); } }

        // ---- a place's own sound (HearthSounds): one loop under the music, fading into the next ----
        AudioSource placeA, placeB; float placeFade = 1f;
        const float PlaceLoud = 0.5f;

        /// <summary>Plays a place's sound in a loop until the next one (null: silence). The same one goes on without a break.</summary>
        public void PlayPlace(AudioClip clip)
        {
            if (placeA == null)
            {
                if (clip == null) return;
                placeA = gameObject.AddComponent<AudioSource>(); placeB = gameObject.AddComponent<AudioSource>();
                foreach (var s in new[] { placeA, placeB }) { s.loop = true; s.playOnAwake = false; s.volume = 0f; }
            }
            if (placeA.clip == clip) return;
            var old = placeA; placeA = placeB; placeB = old;
            placeA.Stop(); placeA.clip = clip; placeA.volume = 0f;
            if (clip != null) placeA.Play();
            placeFade = 0f;
        }

        void UpdatePlace(float dt)
        {
            if (placeA == null) return;
            placeFade = Mathf.Min(1f, placeFade + dt / 1.2f);
            float full = SoundOn ? PlaceLoud * SfxVolume * VoiceMusicGain : 0f;   // it gives way to a voice, as the music does
            placeA.volume = full * placeFade;
            placeB.volume = full * (1f - placeFade);
            if (placeFade >= 1f && placeB.clip != null) { placeB.Stop(); placeB.clip = null; }
        }

        void Update()
        {
            UpdatePlace(Time.unscaledDeltaTime);
            UpdateChoir(Time.unscaledDeltaTime);
            if (voice == null) return;
            float now = Time.unscaledTime;
            bool speaking = voice.isPlaying && voiceDuckKind != VoiceDuck.None;
            if (speaking) lastSpokeAt = now;
            bool held = !speaking && now - lastSpokeAt < HoldSeconds;   // a short gap between two lines doesn't pump the music
            VoiceDuck kind = speaking || held ? voiceDuckKind : VoiceDuck.None;
            float musicTarget = kind == VoiceDuck.Dialogue ? DialogueMusicDb : kind == VoiceDuck.Bark ? BarkMusicDb : 0f;
            float sfxTarget = kind == VoiceDuck.Bark ? BarkSfxDb : 0f;
            float dt = Time.unscaledDeltaTime;
            float m0 = musicDuckDb, s0 = sfxDuckDb;
            musicDuckDb = Step(musicDuckDb, musicTarget, ref musicReleaseRate, dt);
            sfxDuckDb = Step(sfxDuckDb, sfxTarget, ref sfxReleaseRate, dt);
            if (musicDuckDb != m0 && fade == null && musicA.isPlaying) musicA.volume = TargetMusic;
            if (sfxDuckDb != s0) foreach (var src in pool) src.volume = SfxDuckGain;
        }

        /// <summary>Moves a duck level (dB, 0 or below) toward its target: down within the attack time, back up within the
        /// release time, whatever the depth.</summary>
        static float Step(float cur, float target, ref float releaseRate, float dt)
        {
            if (cur > target)   // attack: reach the target in AttackSeconds
            {
                releaseRate = 0f;
                return Mathf.Max(target, cur - Mathf.Abs(target) / AttackSeconds * dt);
            }
            if (cur < target)   // release: a constant rate set when it starts, so the whole rise takes ReleaseSeconds
            {
                if (releaseRate <= 0f) releaseRate = (target - cur) / ReleaseSeconds;
                float next = Mathf.Min(target, cur + releaseRate * dt);
                if (next >= target) releaseRate = 0f;
                return next;
            }
            return cur;
        }

        public bool VoicePlaying { get { return voice != null && voice.isPlaying; } }

        public void StopVoice() { if (voice != null) voice.Stop(); }

        Coroutine voiceFade;

        /// <summary>Fades the line being spoken out and stops it (leaving the summon results, summoning again).</summary>
        public void FadeVoice(float seconds = 0.35f)
        {
            if (voice == null || !voice.isPlaying) return;
            if (voiceFade != null) StopCoroutine(voiceFade);
            voiceFade = StartCoroutine(FadeVoiceRoutine(seconds));
        }

        IEnumerator FadeVoiceRoutine(float seconds)
        {
            float v0 = voice.volume, t = 0f;
            while (t < seconds && voice.isPlaying)
            {
                t += Time.unscaledDeltaTime;
                voice.volume = v0 * Mathf.Clamp01(1f - t / seconds);
                yield return null;
            }
            voice.Stop();
            voiceFade = null;
        }

        void Awake()
        {
            I = this;
            musicA = gameObject.AddComponent<AudioSource>();
            musicB = gameObject.AddComponent<AudioSource>();
            foreach (var m in new[] { musicA, musicB }) { m.loop = true; m.playOnAwake = false; m.volume = 0; }
            voice = gameObject.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            for (int i = 0; i < 10; i++)
            {
                var s = gameObject.AddComponent<AudioSource>();
                s.playOnAwake = false;
                pool.Add(s);
            }
        }

        float TargetMusic { get { return (SoundOn ? MusicVolume : 0f) * duck * trackScale * VoiceMusicGain * ChoirDip; } }
        // the menu (home) music plays a little quieter than the rest; see GameDatabase.homeMusicVolume
        float trackScale = 1f;
        float ScaleFor(AudioClip clip)
        {
            var db = Game.DB;
            return db != null && clip != null && clip == db.HomeMusic ? Mathf.Clamp01(db.homeMusicVolume) : 1f;
        }

        /// <summary>Volume for cinematics, which carry their own music and effects.</summary>
        public float CinematicVolume { get { return SoundOn ? Mathf.Max(MusicVolume, SfxVolume) : 0f; } }

        float duck = 1f;
        Coroutine duckRoutine;

        /// <summary>Fades the music to a share of its volume (0 = silent, 1 = normal), e.g. under a cinematic. Hand-mixed
        /// ducking (summon intros, cinematics); it stacks with the automatic voice ducking.</summary>
        public void Duck(float to, float seconds)
        {
            if (duckRoutine != null) StopCoroutine(duckRoutine);
            duckRoutine = StartCoroutine(DuckRoutine(Mathf.Clamp01(to), Mathf.Max(0.01f, seconds)));
        }

        IEnumerator DuckRoutine(float to, float seconds)
        {
            float from = duck, t = 0;
            while (t < seconds)
            {
                t += Time.unscaledDeltaTime;
                duck = Mathf.Lerp(from, to, t / seconds);
                if (fade == null && musicA.isPlaying) musicA.volume = TargetMusic;
                yield return null;
            }
            duck = to;
            if (fade == null) musicA.volume = TargetMusic;
            duckRoutine = null;
        }

        void Apply()
        {
            if (fade != null) return;
            if (musicA.isPlaying) musicA.volume = TargetMusic;
        }

        AudioClip Clip(MusicTrack t)
        {
            var db = Game.DB;
            if (db == null) return null;
            switch (t)
            {
                case MusicTrack.Home: return db.HomeMusic;
                case MusicTrack.Battle: return db.BattleMusic;
                case MusicTrack.Story: return db.storyMusic;
            }
            return null;
        }

        public void PlayMusic(MusicTrack t)
        {
            if (t == current && t != MusicTrack.Custom) return;
            if (t == MusicTrack.Custom) { PlayMusicClip(currentClip); return; }
            current = t; currentClip = null;
            if (fade != null) StopCoroutine(fade);
            fade = StartCoroutine(Crossfade(Clip(t)));
        }

        /// <summary>Plays a specific clip (an event's or tower's own music).</summary>
        public void PlayMusicClip(AudioClip clip)
        {
            if (clip == null) { PlayMusic(MusicTrack.Home); return; }
            if (current == MusicTrack.Custom && currentClip == clip) return;
            current = MusicTrack.Custom; currentClip = clip;
            if (fade != null) StopCoroutine(fade);
            fade = StartCoroutine(Crossfade(clip));
        }

        /// <summary>Returns to a track saved earlier with CurrentTrack and CurrentClip.</summary>
        public void Resume(MusicTrack t, AudioClip clip)
        {
            if (t == MusicTrack.Custom && clip != null) PlayMusicClip(clip); else PlayMusic(t);
        }

        IEnumerator Crossfade(AudioClip clip)
        {
            var from = musicA; var to = musicB;
            trackScale = ScaleFor(clip);
            to.clip = clip; to.volume = 0;
            if (clip != null) StartMusic(to, clip);
            float t = 0, start = from.volume;
            while (t < 0.6f)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / 0.6f);
                from.volume = start * (1 - k);
                to.volume = TargetMusic * k;
                yield return null;
            }
            from.Stop();
            musicA = to; musicB = from;
            fade = null;
            musicA.volume = TargetMusic;
        }

        public void Sfx(string key, float pitch = 1f)
        {
            if (key == "click") { UiSound.Play(pitch < 0.9f ? UiSound.No : UiSound.Tap); return; }   // the buttons' own set
            if (!SoundOn || Game.DB == null) return;
            float now = Time.unscaledTime, last;
            if (key != "blip" && lastPlayed.TryGetValue(key, out last) && now - last < 0.05f) return;
            lastPlayed[key] = now;
            var e = Game.DB.Sound(key);
            if (e == null || e.clip == null) return;
            PlayClip(e.clip, e.volume, pitch);
        }

        public AudioSource PlayClip(AudioClip clip, float volume = 1f, float pitch = 1f)
        {
            if (!SoundOn || clip == null) return null;
            AudioSource free = null;
            foreach (var s in pool) if (!s.isPlaying) { free = s; break; }
            if (free == null) free = pool[0];
            free.pitch = pitch;
            free.PlayOneShot(clip, volume * SfxVolume);
            return free;
        }

        public void PlayEffect(BattleEffect fx)
        {
            if (fx == null) return;
            if (fx.sound != null) PlayClip(fx.sound);
            else if (!string.IsNullOrEmpty(fx.soundKey)) Sfx(fx.soundKey);
        }
    }
}
