#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>What the Battle Stage Lab (Editor/Labs/BattleStageLab.cs) can do to the free test fight. Not in the shipped game.</summary>
    public partial class BattleStageScreen
    {
        int labQuality;
        Transform labGuides;
        CanvasGroup labHud;

        public bool LabIsRealFight { get { return Real; } }
        public bool LabReady { get { return !Real && world != null && stage != null && !LoadingScreen.Covering; } }
        public StagePlace LabStage { get { return stage; } }

        /// <summary>Rebuilds the place where it stands: the fighters and the screen stay.</summary>
        public void LabShow(StageChoice c, int quality, BattleStageLooks draft)
        {
            stage.Dispose();
            stageRoot.SetActive(false); Object.Destroy(stageRoot);
            stageRoot = new GameObject("Place"); stageRoot.transform.SetParent(world.transform, false);
            BattleStageLooks.Draft = draft;
            try { stage = BattleStagePlaces.Build(c, stageRoot.transform, quality); }
            finally { BattleStageLooks.Draft = null; }
            labQuality = quality;
            LabReadStage();
        }

        /// <summary>Tries a light without rebuilding (while a slider moves).</summary>
        public void LabLight(StageLight l) { stage.Use(l); LabReadStage(); }

        void LabReadStage()
        {
            // the old grade goes first; ReadStage makes a new one
            var old = world.transform.Find("PostFX");
            if (old != null) { old.name = "PostFX (old)"; old.gameObject.SetActive(false); Object.Destroy(old.gameObject); }
            if (post != null) Object.Destroy(post);
            post = null;
#if AW_URP
            dof = null;
#endif
            ReadStage(labQuality);
        }

        /// <summary>Stands these enemies against your team, everyone at home and still.</summary>
        public void LabLineUp(StageData fight)
        {
            stageData = fight;
            eng = new BattleEngine(fight, Game.TeamEntries(), Game.DB.battle, 7, Game.Formation);
            eng.NextWave();
            if (loop != null && GameRoot.I != null) GameRoot.I.StopCoroutine(loop);
            loop = null;
            if (fx != null) fx.Clear();
            if (cutIn != null) cutIn.Clear();
            acting = null; targeting = false; committed = false; paused = false; finished = false;
            hitStop = 0f; slowMo = 0f; dimTo = 0f; dimFocus = null; drift = false;
            PlaceAll();
            ShowTargets(false);
            if (scam != null) scam.Release(0f);
            if (hud != null) { hud.SetParty(eng.heroes); hud.SetEnemies(eng.enemies); hud.HideCommands(); }
            ShowWave();
        }

        /// <summary>A real fight against these enemies, from the start.</summary>
        public void LabPlay(StageData fight) { stageData = fight; drift = true; StartFight(true); }

        /// <summary>Shows or hides the fighters and the battle screen's buttons and bars.</summary>
        public void LabSee(bool fighters, bool screen)
        {
            foreach (var f in figs)
            {
                if (f.t != null && f.t.gameObject.activeSelf != fighters) f.t.gameObject.SetActive(fighters);
                if (f.shadow != null && f.shadow.gameObject.activeSelf != fighters) f.shadow.gameObject.SetActive(fighters);
                if (f.cast != null && !fighters) f.cast.SetActive(false);
                if (!fighters && f.ring != null) f.ring.gameObject.SetActive(false);
            }
            if (labHud == null) { labHud = root.GetComponent<CanvasGroup>(); if (labHud == null) labHud = root.gameObject.AddComponent<CanvasGroup>(); }
            labHud.alpha = screen ? 1f : 0f; labHud.blocksRaycasts = screen;
        }

        /// <summary>Green: the fighters' ground. Orange: the most a thing in front may rise. Blue rulers, marked every metre:
        /// how high the picture reaches at 6, 10, 15, 25 and 40 m.</summary>
        public void LabGuides(bool on)
        {
            if (labGuides != null) { if (!on) { Free(labGuides); labGuides = null; } return; }
            if (!on) return;
            var b = new StageMesh.Builder();
            const float L = StagePlace.ClearLeft, R = StagePlace.ClearRight, N = StagePlace.ClearNear, F = StagePlace.ClearFar, Y = 0.07f, W = 0.06f;
            System.Action<Vector3, Vector3, Vector3, Vector3, Color> quad = (p0, p1, p2, p3, c) => b.ColoredQuad(p0, p1, p2, p3, c, c, c, c, Vector2.zero);
            System.Action<float, float, float, float, Color> ground = (s0, s1, d0, d1, c) => quad(StagePlace.At(s0, Y, d0), StagePlace.At(s0, Y, d1), StagePlace.At(s1, Y, d1), StagePlace.At(s1, Y, d0), c);
            Color green = new Color(0.25f, 1f, 0.45f, 0.95f), wash = new Color(0.25f, 1f, 0.45f, 0.16f), orange = new Color(1f, 0.6f, 0.15f, 0.3f), blue = new Color(0.4f, 0.75f, 1f, 0.95f);
            ground(L, R, N, F, wash);
            ground(L, R, N - W, N + W, green); ground(L, R, F - W, F + W, green); ground(L - W, L + W, N, F, green); ground(R - W, R + W, N, F, green);
            float hn = StagePlace.FrontHeight(N), hf = StagePlace.FrontHeight(-7f);
            quad(StagePlace.At(L, hf, -7f), StagePlace.At(L, hn, N), StagePlace.At(R, hn, N), StagePlace.At(R, hf, -7f), orange);
            float[] depths = { 6f, 10f, 15f, 25f, 40f };
            for (int i = 0; i < depths.Length; i++)
            {
                float d = depths[i], s = -6f + i * 3.5f, w = 0.05f + d * 0.002f, top = StagePlace.PictureTop(d);
                quad(StagePlace.At(s - w, 0f, d), StagePlace.At(s - w, top, d), StagePlace.At(s + w, top, d), StagePlace.At(s + w, 0f, d), blue);
                for (float y = 0f; y < top; y += 1f) quad(StagePlace.At(s, y, d), StagePlace.At(s, y + w * 1.6f, d), StagePlace.At(s + w * 9f, y + w * 1.6f, d), StagePlace.At(s + w * 9f, y, d), blue);
            }
            labGuides = StageMesh.Piece("LabGuides", b.ToMesh("LabGuides"), RenderKit.Unlit(null, Color.white, 2999), world.transform, false).transform;
        }

        /// <summary>The place's cost: draw calls (one per mesh, before shadows), triangles, meshes that also cast a shadow,
        /// point lights. The fighters and the battle screen aren't in it.</summary>
        public void LabCount(out int draws, out int triangles, out int casters, out int lights)
        {
            draws = triangles = casters = lights = 0;
            foreach (var mf in stageRoot.GetComponentsInChildren<MeshFilter>(false))
            {
                var mr = mf.GetComponent<MeshRenderer>();
                if (mf.sharedMesh == null || mr == null) continue;
                draws++; triangles += mf.sharedMesh.triangles.Length / 3;
                if (mr.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off) casters++;
            }
            foreach (var l in stageRoot.GetComponentsInChildren<Light>(false)) if (l.type == LightType.Point) lights++;
        }
    }
}
#endif
