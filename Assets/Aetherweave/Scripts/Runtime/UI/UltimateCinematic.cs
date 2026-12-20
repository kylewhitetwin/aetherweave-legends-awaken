using UnityEngine;
using UnityEngine.Video;

namespace Aetherweave
{
    /// <summary>
    /// A hero's pre-rendered ultimate video (Resources/Cinematics/Ultimates/ult_&lt;hero id&gt;.mp4), played full screen
    /// in battle when that hero casts their ultimate. Each clip carries its own music and voice line.
    /// A battle prepares one per hero on the team when it opens, so the clip starts without a wait;
    /// after each play it rewinds and prepares again for the next ultimate.
    /// </summary>
    public class UltimateCinematic
    {
        public const string Folder = "Cinematics/Ultimates/";

        public VideoPlayer player;
        public AudioSource audio;
        public RenderTexture texture;
        public bool Ready, Failed, Ended;
        public float Length = 8f;
        public float Aspect = 16f / 9f;
        GameObject go;

        public static VideoClip Clip(string heroId) { return string.IsNullOrEmpty(heroId) ? null : Resources.Load<VideoClip>(Folder + "ult_" + heroId); }

        /// <summary>Starts loading this hero's clip. Null when the hero has no ultimate video.</summary>
        public static UltimateCinematic Prepare(string heroId)
        {
            var clip = Clip(heroId);
            if (clip == null) return null;
            var c = new UltimateCinematic();
            if (clip.length > 1) c.Length = (float)clip.length;
            int w = clip.width > 0 ? (int)clip.width : 1280, h = clip.height > 0 ? (int)clip.height : 720;
            c.Aspect = (float)w / h;
            c.go = new GameObject("UltimateCinematic_" + heroId);
            Object.DontDestroyOnLoad(c.go);
            c.texture = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32);
            c.texture.Create();
            c.audio = c.go.AddComponent<AudioSource>();
            c.audio.playOnAwake = false;

            var vp = c.player = c.go.AddComponent<VideoPlayer>();
            vp.playOnAwake = false;
            vp.source = VideoSource.VideoClip;
            vp.clip = clip;
            vp.isLooping = false;
            vp.skipOnDrop = true;
            vp.waitForFirstFrame = true;
            vp.renderMode = VideoRenderMode.RenderTexture;
            vp.targetTexture = c.texture;
            vp.aspectRatio = VideoAspectRatio.Stretch;
            vp.audioOutputMode = VideoAudioOutputMode.AudioSource;
            vp.controlledAudioTrackCount = 1;
            vp.EnableAudioTrack(0, true);
            vp.SetTargetAudioSource(0, c.audio);
            vp.prepareCompleted += s => c.Ready = true;
            vp.loopPointReached += s => c.Ended = true;
            vp.errorReceived += (s, m) => { c.Failed = true; Debug.LogWarning("Ultimate cinematic " + heroId + ": " + m); };
            vp.Prepare();
            return c;
        }

        public float Time { get { return player != null ? (float)player.time : 0f; } }

        public void Play()
        {
            if (player == null) return;
            Ended = false;
            if (audio != null) audio.volume = AudioManager.I != null ? AudioManager.I.CinematicVolume : 1f;
            player.Play();
        }

        /// <summary>Back to the first frame, ready for the next ultimate.</summary>
        public void Rewind()
        {
            if (player == null || Failed) return;
            player.Stop();
            Ready = false; Ended = false;
            player.Prepare();
        }

        public void Dispose()
        {
            if (player != null) player.Stop();
            if (texture != null) { texture.Release(); Object.Destroy(texture); }
            if (go != null) Object.Destroy(go);
            player = null; texture = null; go = null;
        }
    }
}
