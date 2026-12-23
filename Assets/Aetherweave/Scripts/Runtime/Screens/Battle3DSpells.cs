using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>Owner, 21 Dec (graphics questionnaire): each element's own hit and cast look, impact frames (a short hit-stop,
    /// a white flash and a crack on the screen for critical, weak-point and Ultimate hits), glowing arcs that follow melee
    /// swings, and the Ultimate camera move (the close-up slowly orbits and pushes in, then the view kicks in as the blow lands).</summary>
    public partial class Battle3DScreen
    {
        float hitStop;          // real seconds the fight holds still on a heavy hit
        float zoomKick;         // the camera pushes in for a moment as a big blow lands
        float focusStart;       // when the Ultimate close-up began (its slow orbit)
        float focusBaseYaw, focusBaseDist;
        bool ultLanding;        // the hits of an Ultimate or boss special that's just been cast
        Image impactFlash;

        // ---------- per-element looks ----------

        /// <summary>The element's own touch on a hit, added to the shared burst.</summary>
        void ElementHit(View tv, Element el, bool big)
        {
            if (tv == null || world == null) return;
            var at = Chest(tv);
            float sc = (tv.unit.isBoss ? 1.45f : 1f) * (big ? 1.3f : 1f);
            PlaySoundOnce(ElementSound(el), big ? 0.6f : 0.45f);
            switch (el)
            {
                case Element.Ember: Flames(tv.pivot.position, sc, big ? 9 : 6); break;
                case Element.Verdant: Leaves(at, sc, big ? 14 : 9); break;
                case Element.Tide: Splash(tv.pivot.position, at, sc, big ? 14 : 9); break;
                case Element.Solar: Rays(at, sc, big ? 10 : 7); break;
                case Element.Arcane: Runes(at, sc, big); break;
            }
        }

        /// <summary>A smaller version around the caster as a skill or Ultimate begins.</summary>
        void ElementCast(View sv)
        {
            if (sv == null || world == null) return;
            float sc = sv.unit.isBoss ? 1.2f : 0.85f;
            var at = Chest(sv);
            PlaySoundOnce(ElementSound(sv.unit.element), 0.35f);
            switch (sv.unit.element)
            {
                case Element.Ember: Flames(sv.pivot.position, sc, 5); break;
                case Element.Verdant: Leaves(at, sc, 8); break;
                case Element.Tide: Splash(sv.pivot.position, at, sc, 6); break;
                case Element.Solar: Rays(at, sc, 6); break;
                case Element.Arcane: Runes(at, sc, false); break;
            }
        }

        void Billboard(Transform t) { t.rotation = Quaternion.LookRotation(t.position - cam.transform.position); }

        /// <summary>Ember: tongues of fire leap up from the feet and sparks scatter.</summary>
        void Flames(Vector3 feet, float sc, int n)
        {
            for (int i = 0; i < n; i++)
            {
                var fl = Glow("Flame", new Color(1f, 0.45f + Random.value * 0.25f, 0.12f, 0.95f), 0.7f * sc, 1.8f * sc, 3004, world.transform);
                float a = Random.value * Mathf.PI * 2f, r = Random.Range(0.2f, 0.9f) * sc, delay = Random.value * 0.25f, h = Random.Range(1.2f, 2.6f) * sc;
                var p0 = feet + new Vector3(Mathf.Cos(a) * r, 0.2f, Mathf.Sin(a) * r);
                effects.Add(new Fx { t = fl.transform, r = fl, life = 0.75f, step = (f, k) =>
                {
                    float kk = Mathf.Clamp01((k - delay) / (1f - delay));
                    f.t.position = p0 + new Vector3(0, h * kk, 0);
                    Billboard(f.t);
                    f.t.localScale = new Vector3(1f - 0.6f * kk, 0.4f + kk, 1f);
                    var c = f.r.material.color; c.a = kk <= 0f ? 0f : 0.95f * (1f - kk); f.r.material.color = c;
                } });
            }
            FlashLight(feet + new Vector3(0, 1f, 0), new Color(1f, 0.5f, 0.2f), 2.2f, 7f, 0.6f);
        }

        /// <summary>Verdant: leaves whirl out around the target and drift down.</summary>
        void Leaves(Vector3 at, float sc, int n)
        {
            for (int i = 0; i < n; i++)
            {
                var col = Color.Lerp(new Color(0.45f, 0.9f, 0.35f, 1f), new Color(0.85f, 1f, 0.5f, 1f), Random.value);
                var lf = Piece("Leaf", Meshes.Quad(0.32f * sc, 0.2f * sc, 0.5f), Unlit(ProtoTextures.Petal(), col, 3004), world.transform);
                var lr = lf.GetComponent<MeshRenderer>();
                float a0 = i * Mathf.PI * 2f / n, spin = Random.Range(3f, 6f) * (Random.value < 0.5f ? 1f : -1f), rad = Random.Range(0.8f, 1.8f) * sc, rise = Random.Range(-0.6f, 0.9f);
                effects.Add(new Fx { t = lf.transform, r = lr, life = 0.9f, step = (f, k) =>
                {
                    float a = a0 + k * 4f;
                    f.t.position = at + new Vector3(Mathf.Cos(a) * rad * k, rise * k - 0.8f * k * k, Mathf.Sin(a) * rad * k);
                    f.t.rotation = Quaternion.LookRotation(f.t.position - cam.transform.position) * Quaternion.Euler(0, 0, k * 360f * spin * 0.3f);
                    var c = f.r.material.color; c.a = 1f - k * k; f.r.material.color = c;
                } });
            }
        }

        /// <summary>Tide: a ring of water rolls out across the floor and droplets fly up and fall.</summary>
        void Splash(Vector3 feet, Vector3 at, float sc, int n)
        {
            var ring = Piece("SplashRing", Meshes.Annulus(0.6f, 0.9f, 40, 1f), Unlit(null, new Color(0.55f, 0.85f, 1f, 0.8f), 2006), world.transform);
            ring.transform.position = feet + new Vector3(0, 0.08f, 0);
            effects.Add(new Fx { t = ring.transform, r = ring.GetComponent<MeshRenderer>(), life = 0.7f, step = (f, k) =>
            {
                float s = (1f + k * 2.8f) * sc; f.t.localScale = new Vector3(s, 1, s);
                var c = f.r.material.color; c.a = 0.8f * (1f - k); f.r.material.color = c;
            } });
            for (int i = 0; i < n; i++)
            {
                var d = Glow("Droplet", new Color(0.6f, 0.88f, 1f, 1f), 0.22f, 0.3f, 3004, world.transform);
                var v = new Vector3(Random.Range(-1f, 1f), Random.Range(1.5f, 3.2f), Random.Range(-1f, 1f)) * sc;
                var p0 = at + new Vector3(0, -0.4f, 0);
                effects.Add(new Fx { t = d.transform, r = d, life = 0.8f, step = (f, k) =>
                {
                    float tt = k * 0.8f;
                    f.t.position = p0 + new Vector3(v.x * tt, v.y * tt - 6f * tt * tt, v.z * tt);
                    Billboard(f.t);
                    var c = f.r.material.color; c.a = 1f - k; f.r.material.color = c;
                } });
            }
        }

        /// <summary>Solar: rays of light burst out in a turning star.</summary>
        void Rays(Vector3 at, float sc, int n)
        {
            float turn = Random.value * 360f;
            for (int i = 0; i < n; i++)
            {
                var ray = Piece("Ray", Meshes.Quad(0.22f * sc, 3.2f * sc, 0f), Unlit(ProtoTextures.Streak(), new Color(1f, 0.88f, 0.45f, 1f), 3005), world.transform);
                var rr = ray.GetComponent<MeshRenderer>();
                float ang = turn + i * 360f / n;
                effects.Add(new Fx { t = ray.transform, r = rr, life = 0.5f, step = (f, k) =>
                {
                    f.t.position = at;
                    f.t.rotation = Quaternion.LookRotation(at - cam.transform.position) * Quaternion.Euler(0, 0, ang + k * 40f);
                    f.t.localScale = new Vector3(1f, Mathf.Min(1f, k * 4f), 1f);
                    var c = f.r.material.color; c.a = 1f - k; f.r.material.color = c;
                } });
            }
            FlashLight(at, new Color(1f, 0.92f, 0.6f), 2.6f, 8f, 0.45f);
        }

        /// <summary>Arcane: a rune circle turns behind the target and sparkles are drawn into it.</summary>
        void Runes(Vector3 at, float sc, bool big)
        {
            var pivot = new GameObject("RuneCircle");
            pivot.transform.SetParent(world.transform, false);
            var col = new Color(0.72f, 0.45f, 1f, 0.9f);
            var outer = Piece("Rune", Meshes.Annulus(1.25f * sc, 1.4f * sc, 48, 1f), Unlit(null, col, 3003), pivot.transform);
            outer.transform.localRotation = Quaternion.Euler(-90f, 0, 0);
            var inner = Piece("Rune", Meshes.Annulus(0.8f * sc, 0.88f * sc, 6, 1f), Unlit(null, col, 3003), pivot.transform);   // a hexagon inside
            inner.transform.localRotation = Quaternion.Euler(-90f, 0, 0);
            var rs = new[] { outer.GetComponent<MeshRenderer>(), inner.GetComponent<MeshRenderer>() };
            effects.Add(new Fx { t = pivot.transform, life = 0.9f, step = (f, k) =>
            {
                var back = (at - cam.transform.position).normalized;
                f.t.position = at + back * 0.4f;
                f.t.rotation = Quaternion.LookRotation(back) * Quaternion.Euler(0, 0, k * 140f);
                float s = Mathf.Min(1f, k * 5f); f.t.localScale = new Vector3(s, s, s);
                foreach (var r in rs) { var c = r.material.color; c.a = 0.9f * (k < 0.6f ? 1f : 1f - (k - 0.6f) / 0.4f); r.material.color = c; }
            } });
            for (int i = 0; i < (big ? 12 : 8); i++)
            {
                var sp = Glow("ArcaneSpark", new Color(0.85f, 0.7f, 1f, 1f), 0.26f, 0.26f, 3004, world.transform);
                var from = at + Random.onUnitSphere * Random.Range(1.6f, 2.4f) * sc;
                effects.Add(new Fx { t = sp.transform, r = sp, life = 0.6f, step = (f, k) =>
                {
                    float e = k * k;
                    f.t.position = Vector3.Lerp(from, at, e);
                    Billboard(f.t);
                    var c = f.r.material.color; c.a = Mathf.Sin(k * Mathf.PI); f.r.material.color = c;
                } });
            }
        }

        // ---------- weapon trails ----------

        [AutoStaticsCleanup] static Mesh swingArc;
        /// <summary>A 130° ribbon of light, brightest along its middle and fading at the tail.</summary>
        static Mesh SwingArc()
        {
            if (swingArc != null) return swingArc;
            const int seg = 24;
            var v = new Vector3[(seg + 1) * 3]; var c = new Color[v.Length]; var uv = new Vector2[v.Length]; var n = new Vector3[v.Length];
            var tri = new int[seg * 12];
            for (int i = 0; i <= seg; i++)
            {
                float k = i / (float)seg, a = Mathf.Lerp(-65f, 65f, k) * Mathf.Deg2Rad;
                var d = new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0);
                float tail = k * k;   // the leading end is bright, the tail fades
                for (int j = 0; j < 3; j++)
                {
                    float rr = j == 0 ? 1.05f : j == 1 ? 1.3f : 1.5f;
                    v[i * 3 + j] = d * rr;
                    c[i * 3 + j] = new Color(1f, 1f, 1f, j == 1 ? tail : 0f);
                    uv[i * 3 + j] = new Vector2(k, j * 0.5f);
                    n[i * 3 + j] = Vector3.back;
                }
                if (i < seg)
                {
                    int b = i * 3, t = i * 12;
                    int[] q = { b, b + 1, b + 4, b, b + 4, b + 3, b + 1, b + 2, b + 5, b + 1, b + 5, b + 4 };
                    for (int x = 0; x < 12; x++) tri[t + x] = q[x];
                }
            }
            swingArc = new Mesh { vertices = v, colors = c, uv = uv, normals = n, triangles = tri };
            swingArc.RecalculateBounds();
            return swingArc;
        }

        /// <summary>A melee blow: a glowing arc in the attacker's element sweeps across the target.</summary>
        void SwingTrail(View tv, Color col, bool big)
        {
            if (tv == null || world == null) return;
            var at = Chest(tv);
            float sc = (tv.unit.isBoss ? 1.45f : 1f) * (big ? 1.25f : 1f);
            float tilt = Random.Range(-50f, 50f) + (Random.value < 0.5f ? 0f : 180f);
            var arc = Piece("SwingArc", SwingArc(), Unlit(null, Color.Lerp(col, Color.white, 0.45f), 3007), world.transform);
            var ar = arc.GetComponent<MeshRenderer>();
            effects.Add(new Fx { t = arc.transform, r = ar, life = 0.3f, step = (f, k) =>
            {
                f.t.position = at;
                f.t.rotation = Quaternion.LookRotation(at - cam.transform.position) * Quaternion.Euler(0, 0, tilt - 90f + k * 120f);
                f.t.localScale = Vector3.one * sc;
                var c = f.r.material.color; c.a = 1f - k * k; f.r.material.color = c;
            } });
        }

        // ---------- impact frames ----------

        [AutoStaticsCleanup] static Sprite crackSprite;
        /// <summary>White cracks spreading from a point, drawn once in code.</summary>
        static Sprite Crack()
        {
            if (crackSprite != null) return crackSprite;
            const int S = 256;
            var a = new float[S * S];
            var rng = new System.Random(7);
            System.Action<float, float, float, float, float> line = (x0, y0, x1, y1, w) =>
            {
                int steps = (int)(Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0)) * 2f) + 1;
                for (int s = 0; s <= steps; s++)
                {
                    float t = s / (float)steps, x = Mathf.Lerp(x0, x1, t), y = Mathf.Lerp(y0, y1, t);
                    int r = Mathf.CeilToInt(w + 1);
                    for (int dy = -r; dy <= r; dy++)
                        for (int dx = -r; dx <= r; dx++)
                        {
                            int px = (int)x + dx, py = (int)y + dy;
                            if (px < 0 || py < 0 || px >= S || py >= S) continue;
                            float d = Mathf.Sqrt((px - x) * (px - x) + (py - y) * (py - y));
                            float v = Mathf.Clamp01(w + 0.5f - d);
                            if (v > a[py * S + px]) a[py * S + px] = v;
                        }
                }
            };
            for (int i = 0; i < 9; i++)
            {
                float ang = i * Mathf.PI * 2f / 9f + (float)rng.NextDouble() * 0.4f;
                float x = S / 2f, y = S / 2f, w = 2.6f;
                for (int seg = 0; seg < 6; seg++)
                {
                    ang += ((float)rng.NextDouble() - 0.5f) * 0.6f;
                    float len = 12f + (float)rng.NextDouble() * 12f;
                    float nx = x + Mathf.Cos(ang) * len, ny = y + Mathf.Sin(ang) * len;
                    line(x, y, nx, ny, w);
                    if (seg == 2) { float b = ang + 0.7f; line(nx, ny, nx + Mathf.Cos(b) * 20f, ny + Mathf.Sin(b) * 20f, w * 0.6f); }
                    x = nx; y = ny; w = Mathf.Max(0.7f, w * 0.8f);
                }
            }
            var px32 = new Color32[S * S];
            for (int i = 0; i < px32.Length; i++) px32[i] = new Color32(255, 255, 255, (byte)(255 * a[i]));
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
            tex.SetPixels32(px32); tex.Apply();
            crackSprite = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f));
            return crackSprite;
        }

        /// <summary>A heavy hit: the fight holds for a beat, the screen flashes and cracks where the blow landed.</summary>
        void Impact(View tv, Color col, bool huge)
        {
            if (tv == null || popups == null) return;
            bool calm = Settings.ReduceMotion;
            PlaySoundOnce("impact_thud", huge ? 0.8f : 0.55f);
            PlaySoundOnce("impact_crack", huge ? 0.5f : 0.35f);
            if (!calm) { hitStop = huge ? 0.11f : 0.07f; zoomKick = Mathf.Max(zoomKick, huge ? 1f : 0.6f); }
            if (impactFlash == null)
            {
                impactFlash = UI.Image(popups, Color.white, null, "ImpactFlash");
                UI.Fill(impactFlash.rectTransform);
                impactFlash.raycastTarget = false;
            }
            impactFlash.transform.SetAsLastSibling();
            impactFlash.color = new Color(1f, 1f, 1f, calm ? 0f : huge ? 0.55f : 0.35f);
            Vector2 p;
            if (!ScreenToLocal(Chest(tv), out p)) return;
            var cc = Color.Lerp(col, Color.white, 0.6f); if (calm) cc.a = 0.35f;
            var crack = UI.Image(popups, cc, Crack(), "Crack");
            crack.raycastTarget = false;
            var rt = crack.rectTransform;
            rt.anchoredPosition = p; rt.sizeDelta = new Vector2(huge ? 620f : 440f, huge ? 620f : 440f);
            rt.localRotation = Quaternion.Euler(0, 0, Random.value * 360f);
            GameRoot.I.StartCoroutine(FadeCrack(crack));
        }

        System.Collections.IEnumerator FadeCrack(Image img)
        {
            float t = 0f;
            while (t < 1f && img != null)
            {
                t += Time.unscaledDeltaTime / 0.5f;
                var c = img.color; c.a = (Settings.ReduceMotion ? 0.35f : 1f) * (t < 0.3f ? 1f : 1f - (t - 0.3f) / 0.7f); img.color = c;
                img.rectTransform.localScale = Vector3.one * (1f + t * 0.08f);
                yield return null;
            }
            if (img != null) Object.Destroy(img.gameObject);
        }

        /// <summary>Called every frame: the flash fades, the hit-stop and the zoom kick run out.</summary>
        void UpdateImpact(float realDt)
        {
            WatchFrameRate(realDt);
            if (hitStop > 0f) hitStop -= realDt;
            if (zoomKick > 0f) zoomKick = Mathf.Max(0f, zoomKick - realDt * 3f);
            if (impactFlash != null && impactFlash.color.a > 0f)
            {
                var c = impactFlash.color; c.a = Mathf.Max(0f, c.a - realDt * 4f); impactFlash.color = c;
            }
        }

        float fpsTime; int fpsFrames; bool fpsStepped;
        /// <summary>Auto quality: if the battle runs under 24 fps for 5 seconds, step the level down once per battle and rebuild.</summary>
        void WatchFrameRate(float realDt)
        {
            if (!Settings.AutoQuality || fpsStepped || Paused || LoadingScreen.Covering) return;
            fpsTime += realDt; fpsFrames++;
            if (fpsTime < 5f) return;
            float fps = fpsFrames / fpsTime;
            fpsTime = 0f; fpsFrames = 0;
            if (fps < 24f && DeviceTier.StepDown())
            {
                fpsStepped = true;
                RenderKit.CameraFX(cam, ProtoSettings.Quality, false);
                BuildEnvironment();
                GameRoot.I.Toast("Graphics set to " + DeviceTier.Name(ProtoSettings.Quality) + " for smoother play");
            }
        }


        // ---------- the coached first fight (stage 1-1; owner, 21 Dec: the lesson now plays in 3D) ----------

        int coachStep = -1, required = -1;

        /// <summary>One lesson per hero turn: Attack, Skill, Ultimate, Defend, then tips on elements and Auto (as in the 2D battle).</summary>
        void CoachTurn(BattleUnit u)
        {
            required = -1;
            var coach = TutorialCoach.I;
            if (coach == null || coachStep < 0) return;
            switch (coachStep)
            {
                case 0: required = 0; coach.Hint("battle_attack", "Attack hits the targeted enemy and builds energy for the ultimate. Tap Attack.", true); break;
                case 1:
                    if (!eng.CanUse(u, ActionKind.Skill)) { coachStep++; CoachTurn(u); return; }
                    required = 1; coach.Hint("battle_skill", "Skills hit harder, then need a few turns to recharge: 3 to 5, by how strong they are. Tap Skill.", true); break;
                case 2:
                    u.energy = Cfg.ultimateCost;   // Tezca lends his strength for the lesson
                    required = 2; coach.Hint("battle_ult", "I've lent " + u.hero.ShortName + " my strength: energy is full! An Ultimate is each hero's strongest move. Tap Ultimate.", true); break;
                case 3: required = 3; coach.Hint("battle_defend", "Defend halves the damage this hero takes until his next turn, and builds energy. Tap Defend.", true); break;
                case 4: coach.Hint(null, "Elements matter. An enemy marked WEAK takes 150% damage from this hero. Tap an enemy card to target it, then pick any move. Drag to turn the camera; hold anything for details.", false); break;
                case 5: coach.Hint("battle_auto", "Auto lets your heroes fight on their own. Turn it on whenever you like.", false); break;
                default: coach.ClearHint(); coachStep = -1; Tutorial.Finish("battle"); break;
            }
        }

        void CoachDone(bool all)
        {
            required = -1;
            if (TutorialCoach.I != null) TutorialCoach.I.ClearHint();
            if (coachStep < 0) return;
            coachStep++;
            if (all || coachStep > 5) { coachStep = -1; if (Real && outcome.NeedsCoach) Tutorial.Finish("battle"); }
        }

        void ToggleAuto()
        {
            if (coachStep >= 0 && coachStep < 5 && Tutorial.Active) { GameRoot.I.Toast("Finish Tezca's lesson first"); return; }
            if (coachStep >= 0) CoachDone(true);
            auto = !auto;
            UI.SetStyle(autoBtn, auto ? BtnStyle.Gold : BtnStyle.Dark);
        }

        /// <summary>The Ultimate close-up's slow orbit and push-in (0..1 through the 1.25 s close-up).</summary>
        void UltimateCameraMove()
        {
            if (focusOn == null || Settings.ReduceMotion) return;
            float k = Mathf.Clamp01((Time.unscaledTime - focusStart) / 1.25f);
            float e = k * k * (3f - 2f * k);
            focusYaw = focusBaseYaw + Mathf.Lerp(-16f, 16f, e);
            focusDist = focusBaseDist * Mathf.Lerp(1.2f, 0.82f, e);
            focusPitch = Mathf.Lerp(17f, 7f, e);
        }
    }
}
