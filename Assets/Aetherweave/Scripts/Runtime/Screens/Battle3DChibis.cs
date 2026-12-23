using Unity.Scripting.LifecycleManagement;
using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// Chibis in the 3D battle (owner, 22 Dec 2026: the chibi sprites replace the battle cards). A hero with a chibi set
    /// (ChibiSet.ForHero) stands as his chibi instead of his card: a camera-facing bendable sprite on his spot, acted by
    /// ChibiActor (entrance, attack, hurt, guard, cheer, skill, ultimate, downed, revive, victory; low HP and stunned
    /// idles). The card's pieces are hidden, as for a 3D model; the overhead bars, ground glow, target ring and effects
    /// stay. A chibi takes precedence over a 3D model. Enemies keep their cards.
    /// </summary>
    public partial class Battle3DScreen
    {
        class ChibiView
        {
            public ChibiActor actor;
            public Transform t;
            public Mesh mesh;
            public Material mat;
            public bool shader;
            public Vector2[] px, uv;
            public Vector3[] verts;
            public float moteTick;
            public ChibiUltFx fx;
            public ChibiFxMesh[] fxMesh;   // behind him (soft, cards) and in front (soft, cards)
        }

        readonly Dictionary<View, ChibiView> chibis = new Dictionary<View, ChibiView>();
        [AutoStaticsCleanup] static int[] chibiTris;

        /// <summary>The chibi's idle height in world units (the card is 2.27 tall; chibis read a little bigger).</summary>
        const float ChibiHeight = 2.5f;

        /// <summary>Stand the hero as his chibi if he has a set. True when attached (then no card and no 3D model).</summary>
        bool AttachChibi(View v)
        {
            if (v == null || v.unit == null || !v.unit.isHero || v.pivot == null) return false;
            var set = ChibiSet.ForHero(v.unit.hero);
            if (set == null) return false;
            if (chibiTris == null) chibiTris = ChibiMesh.Triangles();
            int n = (ChibiMesh.Grid + 1) * (ChibiMesh.Grid + 1);
            var cv = new ChibiView { actor = new ChibiActor(set), px = new Vector2[n], uv = new Vector2[n], verts = new Vector3[n] };
            cv.actor.ranged = IsRanged(v.unit);   // the game's rule, not the art's guess
            var go = new GameObject("Chibi");
            go.transform.SetParent(world.transform, false);
            cv.t = go.transform;
            cv.mesh = new Mesh(); cv.mesh.MarkDynamic();
            cv.mesh.vertices = cv.verts; cv.mesh.uv = cv.uv; cv.mesh.triangles = chibiTris;
            go.AddComponent<MeshFilter>().sharedMesh = cv.mesh;
            var sh = Shader.Find("Aetherweave/ChibiSprite");
            cv.shader = sh != null;
            cv.mat = cv.shader ? new Material(sh) : new Material(UnlitShader);   // without the shader: no flash or grey-out
            cv.mat.mainTexture = set.tex["idle"];
            cv.mat.renderQueue = 3000;   // with the cards, sorted by distance
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = cv.mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (v.card != null) v.card.gameObject.SetActive(false);
            // the card's floor pedestal: seen edge-on from the diagonal camera it was a long teal bar through the chibis
            // in front of it (owner screenshot, 22 Dec); his own blob shadow stays
            var ped = v.pivot.Find("Pedestal");
            if (ped != null) ped.gameObject.SetActive(false);
            cv.actor.Play("entrance");
            cv.fx = new ChibiUltFx(set);
            cv.fxMesh = new[] { new ChibiFxMesh(world.transform, false, 2998), new ChibiFxMesh(world.transform, true, 2999), new ChibiFxMesh(world.transform, false, 3001), new ChibiFxMesh(world.transform, true, 3002) };
            chibis[v] = cv;
            return true;
        }

        bool HasChibi(View v) { return v != null && chibis.ContainsKey(v); }

        /// <summary>
        /// Chibis are drawn three-quarter, facing right. With any chibi on the field the camera swings 55 degrees round to a
        /// diagonal (owner, 22 Dec: try a side-on view; fully side-on would stack each row's heroes behind one another),
        /// so heroes stand on the left facing the enemies on the right, as the art expects. All the camera's own angles
        /// (drag, wave sweep, close-ups) turn with it.
        /// </summary>
        float SideYaw { get { return ChibiLayout ? -55f : 0f; } }

        bool? chibiLayout;
        /// <summary>Whether this battle is laid out for chibis: the style is on and at least one hero has a set. Known before
        /// any unit is placed (AddUnit turns the formations with it), so it doesn't wait for the first chibi to attach.</summary>
        bool ChibiLayout
        {
            get
            {
                if (chibiLayout == null) chibiLayout = Settings.ChibiBattle && eng != null && eng.heroes.Exists(h => h != null && ChibiSet.ForHero(h.hero) != null);
                return chibiLayout.Value;
            }
        }

        /// <summary>Play a chibi action on the unit, if he's a chibi.</summary>
        void ChibiAct(View v, string action)
        {
            ChibiView cv;
            if (v == null || !chibis.TryGetValue(v, out cv)) return;
            cv.actor.Play(action);
            cv.fx.Play(action);
        }

        /// <summary>A chibi who's standing idle (not mid-action), for reactions like cheering at a heal.</summary>
        bool ChibiIdle(View v)
        {
            ChibiView cv;
            return v != null && chibis.TryGetValue(v, out cv) && cv.actor.Action == "" && !cv.actor.Down;
        }

        /// <summary>Each frame, after the unit's spot is placed: act, bend the sprite and face the camera.</summary>
        void UpdateChibi(View v, float dt, float time)
        {
            ChibiView cv;
            if (!chibis.TryGetValue(v, out cv) || cv.t == null) return;
            var a = cv.actor;
            a.Low = !v.unit.dead && v.unit.HpRatio < 0.3f;
            a.Stunned = !v.unit.dead && v.unit.paralyzed > 0;
            var c = a.Step(dt * Speed);
            var set = a.set; var p = set.poses[c.pose];
            if (cv.mat.mainTexture != set.tex[c.pose]) cv.mat.mainTexture = set.tex[c.pose];
            ChibiMesh.Build(set, c.pose, c, a.HeadLag, cv.px, cv.uv);
            float scale = v.unit.isBoss ? 1.45f : 1f;
            float k = ChibiHeight * scale / set.HeightPx;           // world units per canvas pixel
            float u = ChibiHeight * scale / 300f;                   // world units per stage px (the actor's offsets)
            // the attack's dash comes from the unit's own lunge toward the target, so the actor's sideways dash is dropped
            float ox = a.Action == "attack" ? 0f : c.x * u, oy = c.y * u;
            for (int i = 0; i < cv.px.Length; i++) cv.verts[i] = new Vector3(cv.px[i].x * k + ox, -cv.px[i].y * k + oy, 0f);
            cv.mesh.vertices = cv.verts; cv.mesh.uv = cv.uv;
            cv.mesh.RecalculateBounds();
            cv.t.position = v.pivot.position + new Vector3(0, 0.12f, 0);
            var to = cv.t.position - cam.transform.position; to.y = 0;
            if (to.sqrMagnitude > 0.001f) cv.t.rotation = Quaternion.LookRotation(to);
            // torch-lit like the cards; the flash and grey-out come from the shader
            var lit = CardLight(v);
            cv.mat.color = new Color(lit.r, lit.g, lit.b, c.alpha);
            if (cv.shader) { cv.mat.SetColor("_Flash", new Color(c.fcol.r, c.fcol.g, c.fcol.b, c.flash)); cv.mat.SetFloat("_Sat", c.sat); }
            // the skill glow and the Ultimate's effect (card ring, sun disc, clover, fountain)
            cv.fx.Step(dt * Speed);
            float hM = ChibiHeight * scale;
            cv.fxMesh[0].Draw(cv.fx.Back, cv.t.position, hM, cam); cv.fxMesh[1].Draw(cv.fx.Back, cv.t.position, hM, cam);
            cv.fxMesh[2].Draw(cv.fx.Front, cv.t.position, hM, cam); cv.fxMesh[3].Draw(cv.fx.Front, cv.t.position, hM, cam);
            // motes rising from his hands while he gathers or casts power
            if ((c.pose == "skill" || c.pose == "ultimate" || c.pose == "skill_windup") && p.claws != null && p.claws.Length >= 2 && (cv.moteTick -= dt) <= 0)
            {
                cv.moteTick = 0.09f;
                Mote(v, set.FxColor, 0.22f, 1.1f);
            }
        }
    }
}
