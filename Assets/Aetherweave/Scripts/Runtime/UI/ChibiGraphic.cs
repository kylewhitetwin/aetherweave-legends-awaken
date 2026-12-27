using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>
    /// A chibi in the UI (the 2D battle): draws its ChibiActor's frame each Update as the bendable grid of ChibiMesh.
    /// The feet stand on the rect's pivot (bottom centre); the idle figure is <see cref="height"/> UI px tall, and the
    /// actor's stage offsets (about 300 px to his height) scale with it. Hit flash and grey-out come from the
    /// Aetherweave/ChibiSpriteUI shader (one material per chibi, since each flashes on its own); without the shader
    /// he draws plain. Not a tap target: the battle keeps its own invisible frame for taps and holds.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]   // without it Unity draws nothing (27 Dec: the 2D battle's figures were invisible)
    public class ChibiGraphic : MaskableGraphic
    {
        public ChibiActor actor;
        /// <summary>Idle figure height in UI px.</summary>
        public float height = 300f;
        /// <summary>Playback speed (the battle's fast mode).</summary>
        public float speed = 1f;
        /// <summary>A borrowed right-facing set on the enemy side (a Threadbound boss): the whole figure is flipped.</summary>
        public bool mirror;
        /// <summary>The frame drawn last (for hand points and pose checks).</summary>
        public ChibiFrame Frame { get { return frame; } }

        ChibiFrame frame;
        Material mat;
        bool fx;
        static int[] tris;
        static readonly Vector2[] verts = new Vector2[(ChibiMesh.Grid + 1) * (ChibiMesh.Grid + 1)];
        static readonly Vector2[] uvs = new Vector2[(ChibiMesh.Grid + 1) * (ChibiMesh.Grid + 1)];

        public static ChibiGraphic Make(RectTransform parent, ChibiActor actor, float height)
        {
            var go = new GameObject("Chibi", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var g = go.AddComponent<ChibiGraphic>();
            g.actor = actor; g.height = height; g.raycastTarget = false;
            var sh = Shader.Find("Aetherweave/ChibiSpriteUI");
            if (sh != null)
            {
                g.mat = new Material(sh);
                g.mat.SetColor("_Flash", new Color(1, 1, 1, 0)); g.mat.SetFloat("_Sat", 1f);
                g.material = g.mat; g.fx = true;
            }
            g.frame = actor.Step(0f);
            return g;
        }

        /// <summary>UI px per stage px (the actor's offsets are in stage px, about 300 to his height).</summary>
        public float StagePx { get { return height / 300f; } }

        public override Texture mainTexture
        {
            get
            {
                Texture2D t;
                if (actor != null && actor.set.tex.TryGetValue(frame.pose ?? "idle", out t)) return t;
                return actor != null ? actor.set.tex["idle"] : null;
            }
        }

        void Update()
        {
            if (actor == null) return;
            string was = frame.pose;
            frame = actor.Step(Time.unscaledDeltaTime * speed);
            if (fx && mat != null)
            {
                mat.SetColor("_Flash", new Color(frame.fcol.r, frame.fcol.g, frame.fcol.b, frame.flash));
                mat.SetFloat("_Sat", frame.sat);
            }
            if (was != frame.pose) SetMaterialDirty();   // the pose picture changed
            SetVerticesDirty();
        }

        /// <summary>A canvas-px point of the current pose (y down, feet at 0) in this graphic's local UI space.</summary>
        public Vector2 ToLocal(Vector2 canvasPx)
        {
            float s = height / actor.set.HeightPx;
            return new Vector2((canvasPx.x * s + frame.x * StagePx) * (mirror ? -1f : 1f), -canvasPx.y * s + frame.y * StagePx);
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (actor == null || !actor.set.poses.ContainsKey(frame.pose ?? "")) return;
            ChibiMesh.Build(actor.set, frame.pose, frame, actor.HeadLag, verts, uvs);
            var col = (Color32)new Color(color.r, color.g, color.b, color.a * frame.alpha);
            for (int i = 0; i < verts.Length; i++)
            {
                var p = ToLocal(verts[i]);
                vh.AddVert(new Vector3(p.x, p.y, 0f), col, new Vector4(uvs[i].x, uvs[i].y, 0f, 0f));
            }
            if (tris == null) tris = ChibiMesh.Triangles();
            for (int i = 0; i < tris.Length; i += 3) vh.AddTriangle(tris[i], tris[i + 1], tris[i + 2]);
        }

        protected override void OnDestroy()
        {
            if (mat != null) Destroy(mat);
            base.OnDestroy();
        }
    }
}
