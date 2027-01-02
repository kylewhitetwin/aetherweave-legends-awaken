using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// The choir over the summon music (Kyle, 2 Jan 2027): the menu plays harp and strings, and a choir rises out of the same
    /// music while a summon is on the screen, then melts away. Resources/Music/summon and summon_choir are exactly the same
    /// length and always play together, the choir at no volume until it is wanted, so nothing starts or stops to be heard.
    /// Both come from Tools/music/themes.py (summon_layers); change one and both must be made again.
    /// </summary>
    public partial class AudioManager
    {
        const string ChoirClip = "Music/summon_choir";
        const float ChoirRise = 1.5f, ChoirFall = 3f;
        const float ChoirRoom = 0.15f;        // the music under it steps back this much, to leave it room
        const int ChoirDrift = 1500;          // samples apart (about 1/30 second) before the silent choir is lined up again

        AudioSource choir; AudioClip choirOver;
        GameObject choirWhile; float choirGain, choirFixAt;

        /// <summary>The choir sings for as long as this object lives (a summon's overlay), if its music is playing.</summary>
        public void SingWhile(GameObject onScreen) { choirWhile = onScreen; }

        float ChoirDip { get { return choirOver != null && currentClip == choirOver ? 1f - ChoirRoom * choirGain : 1f; } }

        /// <summary>Starts a piece of music; the summon music starts with its choir on the same tick.</summary>
        void StartMusic(AudioSource to, AudioClip clip)
        {
            var db = Game.DB;
            var voices = db != null && clip == db.SummonMusic ? Resources.Load<AudioClip>(ChoirClip) : null;
            if (voices == null || voices.samples != clip.samples) { to.Play(); return; }
            if (choir == null) { choir = gameObject.AddComponent<AudioSource>(); choir.loop = true; choir.playOnAwake = false; }
            choir.Stop(); choir.clip = voices; choir.volume = 0f; choirGain = 0f; choirOver = clip;
            double at = AudioSettings.dspTime + 0.08;
            to.PlayScheduled(at); choir.PlayScheduled(at);
            choirFixAt = Time.unscaledTime + 1f;
        }

        void UpdateChoir(float dt)
        {
            if (choirOver == null) return;
            var main = musicA.clip == choirOver && musicA.isPlaying ? musicA : musicB.clip == choirOver && musicB.isPlaying ? musicB : null;
            if (main == null && Time.unscaledTime < choirFixAt - 0.5f) return;   // it is only just starting
            if (main == null) { choir.Stop(); choir.clip = null; choirOver = null; choirGain = 0f; return; }   // another screen's music took over

            bool sing = choirWhile != null;
            float g = Mathf.MoveTowards(choirGain, sing ? 1f : 0f, dt / (sing ? ChoirRise : ChoirFall));
            if (g != choirGain)
            {
                choirGain = g;
                if (fade == null && musicA.isPlaying) musicA.volume = TargetMusic;
            }
            // the music's own volume already carries the setting, the ducking and the fade between screens
            float eased = Mathf.Sin(choirGain * Mathf.PI * 0.5f);
            choir.volume = main.volume / Mathf.Max(0.5f, ChoirDip) * eased * eased;

            // only while nobody can hear it: if the two ever part (a phone call, headphones pulled out), line them up again
            if (choirGain <= 0f && Time.unscaledTime > choirFixAt)
            {
                int apart = Mathf.Abs(main.timeSamples - choir.timeSamples);
                apart = Mathf.Min(apart, choirOver.samples - apart);
                if (!choir.isPlaying) choir.Play();
                if (apart > ChoirDrift) choir.timeSamples = main.timeSamples;
                choirFixAt = Time.unscaledTime + 1f;
            }
        }
    }
}
