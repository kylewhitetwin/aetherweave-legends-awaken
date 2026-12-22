using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.UI;
using Random = UnityEngine.Random;
using Object = UnityEngine.Object;

namespace Aetherweave
{
    /// <summary>
    /// 3rd Person Mode (from the Home screen): the 3D Lodge's city with nobody in it, explored as the 3D Tezca the
    /// battle uses (Resources/Heroes3D/tezca, made by Aetherweave > 3D > Build Hero Prefabs). No heroes, townsfolk,
    /// animals, talk or things to use: only running, jumping and the sun coins (LodgeCityCoins.cs).
    ///
    /// Standing still he plays the battle animator's idle; walking, running, jumping, falling and landing are
    /// code-made poses on his rig, blended over it; his SpringBones swing the tail and cape (kicked on the double
    /// jump and on landing). If Mixamo clips are put in Resources/Anims3D as idle, walk, run, jump and fall (FBX,
    /// "In Place"; idle and walk at least), they play instead through a PlayableGraph, blended by speed.
    ///
    /// Jumps: a little grace after running off an edge, a press just before landing still counts, hold for a
    /// higher jump, and a second jump in the air (the cape flares). Shallow water slows you; deep water or
    /// falling off the world puts you back on the last solid ground.
    /// Phone: left thumb moves (push far to run), right thumb turns the camera, pinch zooms, Jump and Run buttons.
    /// PC: WASD, drag to look, scroll to zoom, Shift runs, Space jumps (twice for the double jump), P photo, Esc leaves.
    /// </summary>
    public partial class LodgeCityScreen
    {
        const float TpWalk = 3.2f, TpRun = 6.6f, TpJump = 6.4f, TpDouble = 4.8f, WaterY = -1.6f, TezcaHeight = 1.66f;
        const float ZoomMin = 2.2f, ZoomMax = 8f;

        Transform tzRoot, tzFix, tzModel;
        Animator tzAnim;
        SpringBones tzSprings;
        Renderer[] tzRenderers;
        bool tzShown = true;
        Vector3 tzFixBase;
        float tzYaw, tzYawPrev, zoomWant = 4.4f, camDistNow = 4.4f;
        Vector3 planar;
        bool doubleUsed, jumpCut, jumpHeld, wasGrounded = true;
        float coyote, jumpBuffer, airTime, landDip, lastVy, safeTimer, splashTimer, wade;
        Vector3 lastSafe;
        float stride, moveBlend, runBlend, airBlend;
        int jumpFinger = -1;
        bool mouseJump;
        float pinchLast = -1f;
        RectTransform jumpRect;
        Image tpFade;
        float respawnT = -1f;

        // ---------------------------------------------------------------------
        // Tezca's model and rig
        // ---------------------------------------------------------------------

        class TBone { public Transform t; public Quaternion rest, p; }
        TBone bHips, bSpine, bSpine1, bSpine2, bNeck, bHead, bLUp, bLLeg, bLFoot, bRUp, bRLeg, bRFoot, bLArm, bLFore, bRArm, bRFore;
        readonly List<TBone> bTail = new List<TBone>();
        readonly List<List<TBone>> bCapes = new List<List<TBone>>();
        Vector3 axF = Vector3.forward, axU = Vector3.up, axL = Vector3.left;
        float capeAng, capeVel, tailSide, tailSideVel, tailLift, tailLiftVel;

        // Mixamo clips (optional)
        bool useClips;
        PlayableGraph graph;
        AnimationMixerPlayable mixer;
        readonly AnimationClipPlayable[] clipPlay = new AnimationClipPlayable[5];
        readonly bool[] clipHave = new bool[5];
        static readonly string[] ClipNames = { "idle", "walk", "run", "jump", "fall" };

        void BuildTezca(Transform root)
        {
            tzRoot = new GameObject("Tezca").transform;
            tzRoot.SetParent(player, false);
            tzFix = new GameObject("Fix").transform;
            tzFix.SetParent(tzRoot, false);
            world.AddComponent<LodgeLateHook>().act = TzLate;

            // the 3D Tezca the battle uses (Aetherweave > 3D > Build Hero Prefabs): his model, the HeroBattle
            // animator (its idle plays while he stands), SpringBones on his tail and cape
            var prefab = Resources.Load<GameObject>("Heroes3D/tezca");
            if (prefab == null)
            {
                // no prefab built yet: a plain stand-in so the mode still plays
                var m = Lit(null, C(214, 160, 70));
                var b = Piece("StandIn", Meshes.Cylinder(0.3f, 1.6f, 16, 1f), m, tzFix);
                b.transform.localPosition = Vector3.zero;
                tzRenderers = tzFix.GetComponentsInChildren<Renderer>(true);
                return;
            }
            // set up while inactive, so the springs wake at his final size and facing
            tzFix.gameObject.SetActive(false);
            var inst = Object.Instantiate(prefab);
            inst.name = "TezcaModel";
            tzModel = inst.transform;
            tzModel.SetParent(tzFix, false);
            tzAnim = inst.GetComponent<Animator>();
            if (tzAnim == null) tzAnim = inst.GetComponentInChildren<Animator>();
            tzSprings = inst.GetComponent<SpringBones>();
            if (tzSprings == null) tzSprings = inst.GetComponentInChildren<SpringBones>();
            tzRenderers = inst.GetComponentsInChildren<Renderer>(true);
            foreach (var r in tzRenderers)
            {
                var sk = r as SkinnedMeshRenderer;
                if (sk != null) sk.updateWhenOffscreen = true;   // the bones move him outside his bind-pose box
            }

            // which way he faces: from his heels to his toes
            var lFoot = TzBone("LeftFoot"); var lToe = TzBone("LeftToeBase"); var rFoot = TzBone("RightFoot"); var rToe = TzBone("RightToeBase");
            var fwd = Vector3.zero;
            if (lFoot != null && lToe != null) fwd += lToe.position - lFoot.position;
            if (rFoot != null && rToe != null) fwd += rToe.position - rFoot.position;
            fwd.y = 0f;
            if (fwd.sqrMagnitude > 1e-6f) tzFix.localRotation = Quaternion.Euler(0f, -Mathf.Atan2(fwd.x, fwd.z) * Mathf.Rad2Deg, 0f);

            // his size: head top to soles, scaled to Tezca's height; feet on the ground, centred on the capsule
            var top = TzBone("HeadTop_End") ?? TzBone("Head");
            float floor = float.MaxValue;
            foreach (var n in new[] { "LeftToe_End", "RightToe_End", "LeftToeBase", "RightToeBase", "LeftFoot", "RightFoot" })
            {
                var t = TzBone(n);
                if (t != null) floor = Mathf.Min(floor, t.position.y);
            }
            if (top != null && floor < float.MaxValue && top.position.y - floor > 0.01f)
            {
                float s = TezcaHeight / ((top.position.y - floor) * 1.04f);
                tzFix.localScale = Vector3.one * s;
                floor = float.MaxValue;
                foreach (var n in new[] { "LeftToe_End", "RightToe_End", "LeftToeBase", "RightToeBase", "LeftFoot", "RightFoot" })
                {
                    var t = TzBone(n);
                    if (t != null) floor = Mathf.Min(floor, t.position.y);
                }
                var hipsT = TzBone("Hips");
                var off = new Vector3(0f, player.position.y - floor + 0.01f, 0f);
                if (hipsT != null) { off.x = player.position.x - hipsT.position.x; off.z = player.position.z - hipsT.position.z; }
                tzFix.localPosition = off;
            }
            tzFixBase = tzFix.localPosition;

            // his left, from the right shoulder to the left one (tzRoot's space)
            var la = TzBone("LeftArm"); var ra = TzBone("RightArm");
            if (la != null && ra != null)
            {
                var l = tzRoot.InverseTransformDirection(la.position - ra.position); l.y = 0f;
                if (l.sqrMagnitude > 1e-6f) axL = l.normalized;
            }

            bHips = TB("Hips"); bSpine = TB("Spine"); bSpine1 = TB("Spine1"); bSpine2 = TB("Spine2"); bNeck = TB("Neck"); bHead = TB("Head");
            bLUp = TB("LeftUpLeg"); bLLeg = TB("LeftLeg"); bLFoot = TB("LeftFoot");
            bRUp = TB("RightUpLeg"); bRLeg = TB("RightLeg"); bRFoot = TB("RightFoot");
            bLArm = TB("LeftArm"); bLFore = TB("LeftForeArm"); bRArm = TB("RightArm"); bRFore = TB("RightForeArm");
            // the code-made springs only when the model has no SpringBones
            for (int i = 1; i <= 8 && tzSprings == null; i++) { var b = TB("tail_" + i.ToString("00")); if (b != null) bTail.Add(b); }
            foreach (var side in tzSprings != null ? new string[0] : new[] { "cape_L_", "cape_M_", "cape_R_" })
            {
                var chain = new List<TBone>();
                for (int i = 1; i <= 6; i++) { var b = TB(side + i.ToString("00")); if (b != null) chain.Add(b); }
                if (chain.Count > 0) bCapes.Add(chain);
            }
            LoadClips();
            if (tzAnim != null) tzAnim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            tzFix.gameObject.SetActive(true);
        }

        readonly Dictionary<string, Transform> boneCache = new Dictionary<string, Transform>();

        /// <summary>A bone by the end of its name ("LeftArm" finds "mixamorig:LeftArm"), or null.</summary>
        Transform TzBone(string suffix)
        {
            if (tzModel == null) return null;
            Transform found;
            if (boneCache.TryGetValue(suffix, out found)) return found;
            found = FindBone(tzModel, suffix);
            boneCache[suffix] = found;
            return found;
        }

        static Transform FindBone(Transform t, string suffix)
        {
            string n = t.name;
            if (string.Equals(n, suffix, StringComparison.OrdinalIgnoreCase) || n.EndsWith(":" + suffix)) return t;
            foreach (Transform c in t)
            {
                var r = FindBone(c, suffix);
                if (r != null) return r;
            }
            return null;
        }

        TBone TB(string suffix)
        {
            var t = TzBone(suffix);
            if (t == null || t.parent == null) return null;
            return new TBone { t = t, rest = t.localRotation, p = Quaternion.Inverse(tzRoot.rotation) * t.parent.rotation };
        }

        /// <summary>Turns a bone by d, given in Tezca's own space (x his right... whichever way the axes were found),
        /// on top of its rest pose: d is carried into the parent's rest frame, so children follow their parents.</summary>
        /// <summary>How much the code-made pose covers the animator's: all of it when nothing else animates him,
        /// else only while he moves, jumps or lands (standing still shows the battle animator's idle).</summary>
        float poseWeight = 1f;

        void Pose(TBone b, Quaternion d)
        {
            if (b == null) return;
            var want = Quaternion.Inverse(b.p) * d * b.p * b.rest;
            b.t.localRotation = poseWeight >= 0.999f ? want : Quaternion.Slerp(b.t.localRotation, want, poseWeight);
        }

        static Quaternion A(float deg, Vector3 axis) { return Quaternion.AngleAxis(deg, axis); }

        void LoadClips()
        {
            if (tzAnim == null) return;
            int have = 0;
            var clips = new AnimationClip[5];
            for (int i = 0; i < 5; i++)
            {
                foreach (var c in Resources.LoadAll<AnimationClip>("Anims3D/" + ClipNames[i]))
                    if (c != null && !c.name.StartsWith("__preview__")) { clips[i] = c; break; }
                if (clips[i] != null) { clipHave[i] = true; have++; }
            }
            bool human = tzAnim.avatar != null && tzAnim.avatar.isHuman;
            if (!human || !clipHave[0] || !clipHave[1]) return;   // the battle animator's idle, code-made moves on top
            var keep = tzAnim.runtimeAnimatorController;
            tzAnim.runtimeAnimatorController = null;               // the clips' graph drives him instead
            try
            {
                graph = PlayableGraph.Create("TezcaAnim");
                graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
                var output = AnimationPlayableOutput.Create(graph, "Anim", tzAnim);
                mixer = AnimationMixerPlayable.Create(graph, 5);
                output.SetSourcePlayable(mixer);
                for (int i = 0; i < 5; i++)
                {
                    if (!clipHave[i]) continue;
                    clipPlay[i] = AnimationClipPlayable.Create(graph, clips[i]);
                    graph.Connect(clipPlay[i], 0, mixer, i);
                }
                tzAnim.applyRootMotion = false;
                tzAnim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                tzAnim.enabled = true;
                graph.Play();
                useClips = true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("3rd Person Mode: clips not used: " + e.Message);
                if (graph.IsValid()) graph.Destroy();
                tzAnim.runtimeAnimatorController = keep;
                useClips = false;
            }
        }

        void TpClose()
        {
            if (useClips && graph.IsValid()) graph.Destroy();
            useClips = false;
            Game.Commit();
        }

        // ---------------------------------------------------------------------
        // arriving and the frame
        // ---------------------------------------------------------------------

        void TpArrive()
        {
            PlacePlayer(new Vector3(0, Upper + 0.05f, 20.5f), 180f);
            pitch = 14f;
            tzYaw = tzYawPrev = 180f;
            if (tzRoot != null) tzRoot.rotation = Quaternion.Euler(0f, tzYaw, 0f);
            lastSafe = player.position;
            ScanCoins();
            ShowPlace(PlaceName(player.position), CoinPlaceSub(player.position));
            TpCamera(0f);
        }

        void TpUpdate(float dt)
        {
            TpReadInput(dt);
            TpMove(dt);
            TpCamera(dt);
            UpdateAmbience(dt);
            UpdateLife(dt);
            UpdateRealism(dt);
            UpdateCoins(dt);
            TpHud();
        }

        void TpReadInput(float dt)
        {
            moveInput = Vector2.zero;
            float turn = 0f, tilt = 0f;
            bool jumpWasHeld = jumpHeld;
            if (GameRoot.I.ModalOpen) { moveFinger = -1; lookFinger = -1; jumpFinger = -1; HideStick(); mouseLooking = false; jumpHeld = false; return; }

            // touch: the joystick on the left, the Jump button, look-drag and pinch on the right
            int lookers = 0;
            Vector2 p0 = Vector2.zero, p1 = Vector2.zero;
            for (int i = 0; i < Input.touchCount; i++)
            {
                var t = Input.GetTouch(i);
                if (t.phase == TouchPhase.Began)
                {
                    if (jumpRect != null && jumpRect.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(jumpRect, t.position, null))
                    {
                        jumpFinger = t.fingerId; jumpBuffer = 0.15f;
                        continue;
                    }
                    if (OverUi(t.fingerId)) continue;
                    if (t.position.x < Screen.width * 0.42f && moveFinger < 0) { moveFinger = t.fingerId; moveOrigin = t.position; ShowStick(t.position); }
                    else if (lookFinger < 0) { lookFinger = t.fingerId; lookLast = t.position; }
                }
                else if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
                {
                    if (t.fingerId == moveFinger) { moveFinger = -1; HideStick(); }
                    if (t.fingerId == lookFinger) lookFinger = -1;
                    if (t.fingerId == jumpFinger) jumpFinger = -1;
                }
                else
                {
                    if (t.fingerId == moveFinger)
                    {
                        float radius = Screen.height * 0.11f;
                        var v = (t.position - moveOrigin) / radius;
                        if (v.magnitude > 1f) v = v.normalized;
                        moveInput = v;
                        MoveKnob(v);
                    }
                    else if (t.fingerId == lookFinger)
                    {
                        var d = t.position - lookLast; lookLast = t.position;
                        float k = 150f / Mathf.Max(1f, Screen.height);
                        turn += d.x * k; tilt += d.y * k;
                    }
                }
                if (t.fingerId != moveFinger && t.fingerId != jumpFinger && t.phase != TouchPhase.Ended && t.phase != TouchPhase.Canceled && t.position.x >= Screen.width * 0.42f)
                {
                    if (lookers == 0) p0 = t.position; else if (lookers == 1) p1 = t.position;
                    lookers++;
                }
            }
            if (Input.touchCount == 0) { if (moveFinger >= 0) HideStick(); moveFinger = -1; lookFinger = -1; jumpFinger = -1; }
            // two fingers on the right pinch the camera in and out (and don't turn it)
            if (lookers >= 2)
            {
                float dist = (p1 - p0).magnitude;
                if (pinchLast > 0f) zoomWant = Mathf.Clamp(zoomWant - (dist - pinchLast) * 12f / Mathf.Max(1f, Screen.height), ZoomMin, ZoomMax);
                pinchLast = dist;
                turn = 0f; tilt = 0f;
            }
            else pinchLast = -1f;

            // the mouse: drag on empty space to look; press the Jump button with it too
            if (Input.touchCount == 0)
            {
                bool down = Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1);
                if (Input.GetMouseButtonDown(0) && jumpRect != null && jumpRect.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(jumpRect, Input.mousePosition, null))
                {
                    mouseJump = true; jumpBuffer = 0.15f; down = false;
                }
                if (!Input.GetMouseButton(0)) mouseJump = false;
                if (down && !OverUi(-1)) { mouseLooking = true; mouseLast = Input.mousePosition; }
                if (mouseLooking && (Input.GetMouseButton(0) || Input.GetMouseButton(1)))
                {
                    Vector2 mp = Input.mousePosition;
                    var d = mp - mouseLast; mouseLast = mp;
                    float k = 150f / Mathf.Max(1f, Screen.height);
                    turn += d.x * k; tilt += d.y * k;
                }
                else mouseLooking = false;
                if (Input.mouseScrollDelta.y != 0f && !OverUi(-1)) zoomWant = Mathf.Clamp(zoomWant - Input.mouseScrollDelta.y * 0.5f, ZoomMin, ZoomMax);
            }

            // the keyboard
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) moveInput.y += 1f;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) moveInput.y -= 1f;
            if (Input.GetKey(KeyCode.D)) moveInput.x += 1f;
            if (Input.GetKey(KeyCode.A)) moveInput.x -= 1f;
            if (Input.GetKey(KeyCode.RightArrow)) turn += 110f * dt;
            if (Input.GetKey(KeyCode.LeftArrow)) turn -= 110f * dt;
            if (moveInput.magnitude > 1f) moveInput = moveInput.normalized;
            if (Input.GetKeyDown(KeyCode.Space)) jumpBuffer = 0.15f;
            if (Input.GetKeyDown(KeyCode.P)) { if (photo) ExitPhoto(); else EnterPhoto(); }

            jumpHeld = jumpFinger >= 0 || mouseJump || Input.GetKey(KeyCode.Space);
            if (jumpHeld && !jumpWasHeld && jumpBuffer <= 0f) jumpBuffer = 0.15f;

            yaw += turn;
            pitch = Mathf.Clamp(pitch - tilt, photo ? -70f : -30f, 70f);
        }

        void TpMove(float dt)
        {
            if (photo) { PhotoFly(dt); return; }
            if (respawnT >= 0f) { RespawnStep(dt); return; }
            if (!body.enabled) return;

            bool g = body.isGrounded;
            if (g) { coyote = 0.12f; doubleUsed = false; } else coyote -= dt;
            jumpBuffer -= dt;

            float mag = Mathf.Clamp01(moveInput.magnitude);
            bool run = running || Shift || (moveFinger >= 0 && mag > 0.92f);
            float speed = (run ? TpRun : TpWalk) * (wade > 0.5f ? 0.55f : 1f);
            var camRot = Quaternion.Euler(0, yaw, 0);
            var want = (camRot * Vector3.forward * moveInput.y + camRot * Vector3.right * moveInput.x) * speed;
            planar = Vector3.Lerp(planar, want, 1f - Mathf.Exp(-(g ? 14f : 5f) * dt));

            // jumps: a buffered press, the grace after leaving an edge, the second jump in the air
            if (jumpBuffer > 0f && coyote > 0f)
            {
                vy = TpJump; coyote = 0f; jumpBuffer = 0f; jumpCut = false;
                JumpFx(false);
            }
            else if (jumpBuffer > 0f && !g && !doubleUsed && coyote <= 0f)
            {
                vy = TpDouble; doubleUsed = true; jumpBuffer = 0f; jumpCut = true;
                JumpFx(true);
            }
            if (!jumpHeld && !jumpCut && vy > 2.5f) { vy *= 0.55f; jumpCut = true; }   // let go early: a short hop

            if (g && vy < 0f) vy = -2f;
            vy += Gravity * (vy < 0f ? 1.35f : 1f) * dt;
            if (vy < -30f) vy = -30f;
            lastVy = vy;
            var v = planar; v.y = vy;
            body.Move(v * dt);

            bool now = body.isGrounded;
            if (!now) airTime += dt;
            if (now && !wasGrounded && airTime > 0.2f) Land(-lastVy);
            if (now) airTime = 0f;
            wasGrounded = now;

            // face the way he moves
            float spd = new Vector2(planar.x, planar.z).magnitude;
            tzYawPrev = tzYaw;
            if (spd > 0.25f) tzYaw = Mathf.LerpAngle(tzYaw, Mathf.Atan2(planar.x, planar.z) * Mathf.Rad2Deg, 1f - Mathf.Exp(-12f * dt));
            if (tzRoot != null) tzRoot.rotation = Quaternion.Euler(0f, tzYaw, 0f);

            // strides and footsteps (two steps a cycle)
            if (now && spd > 0.3f)
            {
                float before = stride;
                float cycle = Mathf.Lerp(1.7f, 2.6f, Mathf.Clamp01((spd - TpWalk) / (TpRun - TpWalk)));
                stride += dt * spd / cycle * Mathf.PI * 2f;
                if (Mathf.Floor(before / Mathf.PI) != Mathf.Floor(stride / Mathf.PI)) { if (wade > 0.5f) Splash(0.5f); else Footstep(spd > TpWalk + 0.5f); }
            }

            // water: wading slows you; deep water (or the void) sends you back to the last solid ground
            var pos = player.position;
            wade = pos.y < WaterY + 0.35f ? 1f : 0f;
            if (wade > 0.5f && spd > 0.5f) { splashTimer -= dt; if (splashTimer <= 0f) { splashTimer = 0.25f; Splash(0.3f); } }
            if (now && pos.y > WaterY + 0.6f) { safeTimer -= dt; if (safeTimer <= 0f) { safeTimer = 0.35f; lastSafe = pos; } }
            if (pos.y < WaterY - 0.8f || pos.y < -8f) StartRespawn(pos.y > WaterY - 3f);
        }

        void JumpFx(bool second)
        {
            if (second)
            {
                capeVel += 320f;   // the cape flares
                if (tzSprings != null) tzSprings.Kick(Vector3.down * 2.2f - tzRoot.forward * 1.2f);
                AudioManager.I.Sfx("whoosh");
                var at = player.position + Vector3.up * 0.4f;
                for (int i = 0; i < 10; i++)
                {
                    float a = i * Mathf.PI * 0.2f;
                    Spawn(mGlint, new Color(1f, 0.86f, 0.45f, 1f), at, new Vector3(Mathf.Cos(a) * 2.2f, -0.4f, Mathf.Sin(a) * 2.2f), 0.16f, 0.5f, 3);
                }
            }
            else if (sfxSource != null && stepStone != null) sfxSource.PlayOneShot(stepStone, 0.35f * AudioManager.I.SfxVolume);
        }

        void Land(float impact)
        {
            landDip = Mathf.Clamp01((impact - 3f) / 14f);
            if (tzSprings != null && impact > 4f) tzSprings.Kick(Vector3.down * Mathf.Clamp(impact * 0.12f, 0.5f, 2f));
            if (impact < 6f) return;
            if (sfxSource != null && stepStone != null) { sfxSource.pitch = 0.8f; sfxSource.PlayOneShot(stepStone, Mathf.Clamp(impact * 0.06f, 0.4f, 0.9f) * AudioManager.I.SfxVolume); }
            var at = player.position + Vector3.up * 0.08f;
            int n = impact > 12f ? 12 : 7;
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n + Random.value * 0.4f;
                Spawn(mSoftAdd, new Color(0.86f, 0.76f, 0.62f, 0.45f), at, new Vector3(Mathf.Cos(a) * 1.6f, 0.5f, Mathf.Sin(a) * 1.6f), 0.4f, 0.7f, 1);
            }
        }

        void Splash(float strength)
        {
            var at = new Vector3(player.position.x, WaterY + 0.05f, player.position.z);
            int n = Mathf.RoundToInt(4 + strength * 10f);
            for (int i = 0; i < n; i++)
            {
                float a = Random.value * Mathf.PI * 2f;
                Spawn(mSoftAdd, new Color(0.8f, 0.95f, 1f, 0.6f), at, new Vector3(Mathf.Cos(a) * 1.2f, 2f + strength * 3f, Mathf.Sin(a) * 1.2f) * (0.5f + strength), 0.22f, 0.6f, 3);
            }
        }

        void StartRespawn(bool water)
        {
            if (respawnT >= 0f) return;
            respawnT = 0f;
            if (water) { Splash(1.2f); AudioManager.I.Sfx("whoosh"); }
        }

        /// <summary>Fades out, puts Tezca back on the last solid ground he stood on, and fades in.</summary>
        void RespawnStep(float dt)
        {
            float before = respawnT;
            respawnT += dt;
            if (before < 0.35f && respawnT >= 0.35f)
            {
                PlacePlayer(lastSafe + Vector3.up * 0.05f, yaw);
                planar = Vector3.zero; vy = 0f; airTime = 0f;
            }
            if (tpFade != null) tpFade.color = new Color(0f, 0f, 0f, respawnT < 0.35f ? respawnT / 0.35f : Mathf.Clamp01(1f - (respawnT - 0.45f) / 0.35f));
            if (respawnT > 0.8f) { respawnT = -1f; if (tpFade != null) tpFade.color = Color.clear; }
        }

        void TpCamera(float dt)
        {
            var target = player.position + Vector3.up * 1.35f;
            var rot = Quaternion.Euler(pitch, yaw, 0f);
            var back = rot * Vector3.back;
            float allowed = zoomWant;
            RaycastHit hit;
            if (Physics.Raycast(target, back, out hit, zoomWant + 0.3f, ~0, QueryTriggerInteraction.Ignore)) allowed = Mathf.Max(0.45f, hit.distance - 0.3f);
            camDistNow = allowed < camDistNow || dt <= 0f ? allowed : Mathf.Lerp(camDistNow, allowed, 1f - Mathf.Exp(-4f * dt));
            cam.transform.position = target + back * camDistNow + photoOffset;
            cam.transform.rotation = rot;
            // too close to see past him: hide him
            bool show = camDistNow > 0.8f || photo;
            if (show != tzShown && tzRenderers != null)
            {
                tzShown = show;
                foreach (var r in tzRenderers) if (r != null) r.enabled = show;
            }
        }

        // ---------------------------------------------------------------------
        // posing (after Unity's animation pass)
        // ---------------------------------------------------------------------

        void TzLate()
        {
            if (tzRoot == null || player == null) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            bool g = body != null && body.isGrounded;
            float spd = new Vector2(planar.x, planar.z).magnitude;
            moveBlend = Mathf.Lerp(moveBlend, Mathf.Clamp01(spd / TpWalk), 1f - Mathf.Exp(-10f * dt));
            runBlend = Mathf.Lerp(runBlend, Mathf.Clamp01((spd - TpWalk) / (TpRun - TpWalk)), 1f - Mathf.Exp(-8f * dt));
            airBlend = Mathf.Lerp(airBlend, g || respawnT >= 0f ? 0f : 1f, 1f - Mathf.Exp(-(g ? 14f : 7f) * dt));
            landDip = Mathf.MoveTowards(landDip, 0f, dt * 3f);

            if (tzModel != null)
            {
                if (useClips) ClipWeights();
                else
                {
                    bool animated = tzAnim != null && tzAnim.enabled && tzAnim.runtimeAnimatorController != null;
                    poseWeight = animated ? Mathf.Clamp01(Mathf.Max(moveBlend * 1.6f, Mathf.Max(airBlend, landDip * 2f))) : 1f;
                    if (poseWeight > 0.001f) Procedural(dt);
                }
                poseWeight = 1f;
                if (tzSprings == null) Springs(dt, spd);
            }
            // a little bob in the stride and a dip on landing
            float bob = -Mathf.Abs(Mathf.Sin(stride)) * 0.035f * moveBlend * (1f - airBlend) - landDip * 0.14f;
            if (tzFix != null) tzFix.localPosition = tzFixBase + new Vector3(0f, bob, 0f);
        }

        void ClipWeights()
        {
            float ground = 1f - airBlend;
            var w = new float[5];
            w[0] = ground * (1f - moveBlend);
            w[1] = ground * moveBlend * (1f - (clipHave[2] ? runBlend : 0f));
            w[2] = clipHave[2] ? ground * moveBlend * runBlend : 0f;
            bool up = vy > 0f;
            int airClip = up ? (clipHave[3] ? 3 : clipHave[4] ? 4 : 0) : (clipHave[4] ? 4 : clipHave[3] ? 3 : 0);
            w[airClip] += airBlend;
            for (int i = 0; i < 5; i++) if (clipHave[i]) mixer.SetInputWeight(i, w[i]);
            if (clipHave[3] && airBlend < 0.05f) clipPlay[3].SetTime(0);   // the jump clip starts from its beginning each jump
        }

        /// <summary>Code-made idle, walk, run, jump and fall on the Mixamo-named bones (rest pose: T-pose).</summary>
        void Procedural(float dt)
        {
            float t = Time.time;
            float s = Mathf.Sin(stride);
            float ground = 1f - airBlend;
            float m = moveBlend * ground;
            var down = Vector3.down;
            var swingAx = Vector3.Cross(down, axF);   // + swings a hanging limb forward
            var leanAx = Vector3.Cross(axU, axF);     // + leans the body forward
            var axR = -axL;
            bool rising = vy > 0f;

            // legs
            float legA = Mathf.Lerp(28f, 44f, runBlend) * m;
            float kneeA = Mathf.Lerp(38f, 75f, runBlend) * m;
            float lSwing = s * legA, rSwing = -s * legA;
            float lKnee = 4f + Mathf.Max(0f, Mathf.Sin(stride + 1.2f)) * kneeA;
            float rKnee = 4f + Mathf.Max(0f, Mathf.Sin(stride + Mathf.PI + 1.2f)) * kneeA;
            // in the air: one knee tucked up, the other trailing (rising), both reaching for the ground (falling)
            lSwing = Mathf.Lerp(lSwing, rising ? 38f : 14f, airBlend); lKnee = Mathf.Lerp(lKnee, rising ? 70f : 30f, airBlend);
            rSwing = Mathf.Lerp(rSwing, rising ? -8f : 6f, airBlend); rKnee = Mathf.Lerp(rKnee, rising ? 35f : 22f, airBlend);
            // landing: knees give
            lKnee += landDip * 30f; rKnee += landDip * 30f; lSwing += landDip * 14f; rSwing += landDip * 14f;
            Pose(bLUp, A(lSwing, swingAx)); Pose(bLLeg, A(-lKnee, swingAx)); Pose(bLFoot, A(-(lSwing - lKnee) * 0.7f, swingAx));
            Pose(bRUp, A(rSwing, swingAx)); Pose(bRLeg, A(-rKnee, swingAx)); Pose(bRFoot, A(-(rSwing - rKnee) * 0.7f, swingAx));

            // body: a twist with the stride, a lean into speed, breathing when still
            float breathe = Mathf.Sin(t * 1.7f) * 1.3f * (1f - m);
            float lean = Mathf.Lerp(3f, 13f, runBlend) * m - 4f * airBlend + landDip * 10f;
            Pose(bHips, A(s * 7f * m, axU));
            Pose(bSpine, A(lean * 0.5f + breathe, leanAx) * A(-s * 5f * m, axU));
            Pose(bSpine1, A(lean * 0.3f + breathe * 0.6f, leanAx) * A(-s * 3f * m, axU));
            Pose(bSpine2, A(lean * 0.2f, leanAx));
            Pose(bNeck, A(-lean * 0.4f, leanAx));
            Pose(bHead, A(-lean * 0.3f + Mathf.Sin(t * 0.9f) * 1.5f * (1f - m), leanAx) * A(Mathf.Sin(t * 0.37f) * 6f * (1f - m), axU));

            // arms: down from the T-pose, swinging against the legs; out for balance in the air
            float lower = Mathf.Lerp(74f, 66f, runBlend * m) + Mathf.Sin(t * 1.7f) * 1.5f * (1f - m);
            lower = Mathf.Lerp(lower, rising ? 32f : 48f, airBlend);
            float armA = Mathf.Lerp(20f, 42f, runBlend) * m;
            float elbow = 10f + Mathf.Lerp(8f, 60f, runBlend) * m + airBlend * 25f;
            Pose(bLArm, A(-s * armA, swingAx) * A(lower, Vector3.Cross(axL, down)));
            Pose(bRArm, A(s * armA, swingAx) * A(lower, Vector3.Cross(axR, down)));
            Pose(bLFore, A(elbow, Vector3.Cross(axL, axF)));
            Pose(bRFore, A(elbow, Vector3.Cross(axR, axF)));
        }

        /// <summary>The cape and tail on springs: the cape streams back with speed, lifts as he falls and flares
        /// on the double jump; the tail sways against his turns and with his stride.</summary>
        void Springs(float dt, float spd)
        {
            if (dt <= 0f) return;
            float t = Time.time;
            float capeTarget = Mathf.Clamp(spd * 4.8f, 0f, 34f) + Mathf.Clamp(-vy * 2.2f, -8f, 26f) * airBlend;
            capeVel += ((capeTarget - capeAng) * 70f - capeVel * 10f) * dt;
            capeAng += capeVel * dt;
            capeAng = Mathf.Clamp(capeAng, -15f, 85f);
            var flareAx = Vector3.Cross(Vector3.down, -axF);
            float[] cw = { 0.5f, 0.24f, 0.16f, 0.1f, 0.06f, 0.04f };
            foreach (var chain in bCapes)
                for (int i = 0; i < chain.Count; i++)
                {
                    float flutter = Mathf.Sin(t * 8f + i * 1.3f + chain.Count) * Mathf.Min(spd, 6.6f) * 0.5f * (i + 1) * 0.5f;
                    Pose(chain[i], A(capeAng * cw[Mathf.Min(i, cw.Length - 1)] + flutter, flareAx));
                }

            float turnRate = dt > 0f ? Mathf.DeltaAngle(tzYawPrev, tzYaw) / dt : 0f;
            float sideTarget = Mathf.Clamp(-turnRate * 0.09f, -38f, 38f) + Mathf.Sin(t * 1.3f) * 7f * (1f - moveBlend) + Mathf.Sin(stride) * 9f * moveBlend;
            tailSideVel += ((sideTarget - tailSide) * 40f - tailSideVel * 7f) * dt;
            tailSide += tailSideVel * dt;
            float liftTarget = Mathf.Lerp(0f, 12f, runBlend) * moveBlend - Mathf.Clamp(vy * 1.6f, -14f, 14f) * airBlend;
            tailLiftVel += ((liftTarget - tailLift) * 40f - tailLiftVel * 7f) * dt;
            tailLift += tailLiftVel * dt;
            var liftAx = Vector3.Cross(-axF, axU);
            float[] tw = { 0.3f, 0.22f, 0.17f, 0.13f, 0.1f, 0.08f, 0.06f, 0.05f };
            for (int i = 0; i < bTail.Count; i++)
            {
                float w = tw[Mathf.Min(i, tw.Length - 1)];
                float wave = Mathf.Sin(t * 2.4f - i * 0.6f) * 3f;
                Pose(bTail[i], A((tailSide + wave) * w, axU) * A(tailLift * w, liftAx));
            }
        }

        // ---------------------------------------------------------------------
        // HUD
        // ---------------------------------------------------------------------

        void TpBuildHud()
        {
            hud = UI.Fill(UI.Node("Hud", root));

            var back = UI.Button(hud, "‹ Home", Leave, BtnStyle.Dark, 22);
            UI.Place(back.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -20), new Vector2(170, 58));

            var pl = UI.Node("Place", hud);
            UI.Place(pl, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -24), new Vector2(900, 110));
            placeGroup = pl.gameObject.AddComponent<CanvasGroup>();
            placeGroup.blocksRaycasts = false;
            placeText = UI.Text(pl, "", 46, UI.Gold, TextAnchor.UpperCenter, true, FontStyle.Bold);
            UI.Fill(placeText.rectTransform, 0, 0, 0, 44); UI.Shadow(placeText, 3);
            placeSub = UI.Text(pl, "", 24, UI.Ink, TextAnchor.LowerCenter, true, FontStyle.Italic);
            UI.Fill(placeSub.rectTransform, 0, 60, 0, 6); UI.Shadow(placeSub, 2);

            var tag = UI.Text(hud, "3rd Person Mode · Beta", 20, UI.GoldLight, TextAnchor.UpperRight, true, FontStyle.Bold);
            UI.Place(tag.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-28, -22), new Vector2(400, 28)); UI.Shadow(tag, 2);
            clockText = UI.Text(hud, "", 20, UI.Ink, TextAnchor.UpperRight);
            UI.Place(clockText.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-28, -52), new Vector2(400, 28)); UI.Shadow(clockText, 2);
            clockText.raycastTarget = false; tag.raycastTarget = false;

            stickBase = UI.Node("Stick", hud);
            stickBase.anchorMin = stickBase.anchorMax = new Vector2(0.5f, 0.5f);
            stickBase.sizeDelta = new Vector2(220, 220);
            var ring = UI.Image(stickBase, new Color(1f, 0.92f, 0.75f, 0.35f), UI.Ring, "Ring"); UI.Fill(ring.rectTransform); ring.raycastTarget = false;
            var disc = UI.Image(stickBase, new Color(0, 0, 0, 0.18f), UI.Circle, "Disc"); UI.Fill(disc.rectTransform, 10, 10, 10, 10); disc.raycastTarget = false;
            var knob = UI.Image(stickBase, new Color(1f, 0.85f, 0.5f, 0.85f), UI.Circle, "Knob"); knob.raycastTarget = false;
            stickKnob = knob.rectTransform;
            stickKnob.anchorMin = stickKnob.anchorMax = new Vector2(0.5f, 0.5f); stickKnob.sizeDelta = new Vector2(96, 96);
            stickBase.gameObject.SetActive(false);

            // bottom-right: a big Jump (pressed and held by hand, see TpReadInput) and Run beside it
            controlsHolder = UI.Node("Controls", hud);
            UI.Place(controlsHolder, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-30, 30), new Vector2(420, 220));
            var jump = RoundButton(controlsHolder, "Jump", new Vector2(-10, 20), 170, () => { });
            jumpRect = jump.rectTransform;
            var run = RoundButton(controlsHolder, "Run", new Vector2(-200, 10), 120, () => { running = !running; RefreshRun(); });
            runImg = run;
            RefreshRun();

            if (!Application.isMobilePlatform)
            {
                var hint = UI.Text(hud, "WASD move · drag to look · scroll zoom · Shift run · Space jump (again in the air) · P photo · Esc leave", 19, UI.Mute, TextAnchor.LowerLeft);
                UI.Place(hint.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(28, 22), new Vector2(1100, 28));
                UI.Shadow(hint, 2); hint.raycastTarget = false;
            }

            BuildCoinHud();
            BuildPhotoUi();

            tpFade = UI.Image(hud, Color.clear, null, "Fade");
            UI.Fill(tpFade.rectTransform); tpFade.raycastTarget = false;
        }

        void TpHud()
        {
            string place = PlaceName(player.position);
            if (place != currentPlace) ShowPlace(place, CoinPlaceSub(player.position));
            float age = Time.time - placeShown;
            placeGroup.alpha = age < 3f ? Mathf.Clamp01(age * 3f) : Mathf.Clamp01(1f - (age - 3f) / 0.8f);
            clockText.text = (tod == Tod.Dawn ? "Dawn" : tod == Tod.Day ? "Day" : tod == Tod.Dusk ? "Dusk" : "Night") + " · " + DateTime.Now.ToString("HH:mm");
            if (jumpRect != null)
            {
                bool held = jumpHeld;
                jumpRect.GetComponent<Image>().color = held ? new Color(0.62f, 0.42f, 0.1f, 0.85f) : new Color(0.08f, 0.06f, 0.05f, 0.6f);
            }
            UpdateCoinHud();
        }
    }
}
