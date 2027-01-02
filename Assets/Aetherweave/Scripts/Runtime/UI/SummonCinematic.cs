using UnityEngine;
using UnityEngine.Video;

namespace Aetherweave
{
    /// <summary>
    /// Keeps a UI rect over the whole screen, past the safe area (notches and camera holes),
    /// so full-screen colour and video have no strips at the edges. With an aspect set, it
    /// grows to cover the screen at that aspect and the overflow is cropped by the screen edge.
    /// </summary>
    public class CoverScreen : MonoBehaviour
    {
        public float aspect;
        readonly Vector3[] corners = new Vector3[4];

        void LateUpdate() { Apply(); }

        public void Apply()
        {
            var rt = transform as RectTransform;
            var parent = rt != null ? rt.parent as RectTransform : null;
            var cv = GetComponentInParent<Canvas>();
            if (parent == null || cv == null) return;
            var root = cv.rootCanvas != null ? cv.rootCanvas : cv;
            ((RectTransform)root.transform).GetWorldCorners(corners);
            Vector2 a = parent.InverseTransformPoint(corners[0]), b = parent.InverseTransformPoint(corners[2]);
            Vector2 size = b - a;
            if (aspect > 0 && size.y > 0)
            {
                if (size.x / size.y > aspect) size.y = size.x / aspect; else size.x = size.y * aspect;
            }
            rt.anchorMin = parent.pivot; rt.anchorMax = parent.pivot;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = (a + b) * 0.5f;
            rt.sizeDelta = size;
        }

        public static T On<T>(T g, float aspect = 0) where T : Component
        {
            var c = g.gameObject.AddComponent<CoverScreen>();
            c.aspect = aspect;
            c.Apply();
            return g;
        }
    }

    /// <summary>
    /// The pre-rendered summon cinematic, chosen by the best rarity in the pull.
    /// Clips live in Resources/Cinematics as summon_3star, summon_4star and summon_5star; a rarity
    /// with no clip plays the drawn summoning-circle flash instead. A 5-star pull with no
    /// 5-star clip yet plays the 4-star clip with a gold finish. The clip is prepared as soon as the
    /// summon starts, so the summoning circle hides the loading time.
    /// </summary>
    public class SummonCinematic
    {
        public const string Folder = "Cinematics/";

        /// <summary>False: the summon videos carry their own music, so the game's music is silent under them. Kyle is replacing them
        /// (2 Jan 2027): when the new ones have effects but no music, set this to true and the summon music and its choir play on through them.</summary>
        public static readonly bool MusicPlaysOn = false;

        public VideoPlayer player;
        public AudioSource audio;
        public RenderTexture texture;
        public bool Ready, Failed, Ended;
        /// <summary>A 5-star pull borrowing the 4-star clip.</summary>
        public bool Borrowed;
        public float Length = 12f;
        public float Aspect = 16f / 9f;
        GameObject go;

        public static VideoClip Clip(int rarity) { return Resources.Load<VideoClip>(Folder + "summon_" + rarity + "star"); }

        /// <summary>Starts loading the clip for this rarity. Null when there's no clip for it.</summary>
        public static SummonCinematic Prepare(int rarity)
        {
            var clip = Clip(rarity);
            bool borrowed = false;
            if (clip == null && rarity >= 5) { clip = Clip(4); borrowed = true; }
            if (clip == null) return null;

            var c = new SummonCinematic { Borrowed = borrowed };
            if (clip.length > 1) c.Length = (float)clip.length;
            int w = clip.width > 0 ? (int)clip.width : 1280, h = clip.height > 0 ? (int)clip.height : 720;
            c.Aspect = (float)w / h;
            c.go = new GameObject("SummonCinematic");
            c.texture = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32);
            c.texture.Create();
            c.audio = c.go.AddComponent<AudioSource>();
            c.audio.playOnAwake = false;
            c.audio.volume = AudioManager.I != null ? AudioManager.I.CinematicVolume : 1f;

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
            vp.errorReceived += (s, m) => { c.Failed = true; Debug.LogWarning("Summon cinematic: " + m); };
            vp.Prepare();
            return c;
        }

        public float Time { get { return player != null ? (float)player.time : 0f; } }

        public void Dispose()
        {
            if (player != null) player.Stop();
            if (texture != null) { texture.Release(); Object.Destroy(texture); }
            if (go != null) Object.Destroy(go);
            player = null; texture = null; go = null;
            if (AudioManager.I != null) AudioManager.I.Duck(1f, 1.2f);
        }
    }
}
