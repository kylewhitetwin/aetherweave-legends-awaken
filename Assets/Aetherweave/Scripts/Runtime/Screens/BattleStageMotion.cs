using UnityEngine;

namespace Aetherweave
{
    /// <summary>How a fighter moves on the HD-2D battle stage (BattleStageScreen). Heroes by class, enemies by size/row.</summary>
    public enum MoveStyle { Steady, Nimble, Heavy, Graceful }

    /// <summary>Leap: to a melee strike spot or home. HalfLeap: a ranged hero to mid-field and back. Hop: a short hop between
    /// targets (multi-hit). Dash: a ground glide (counters). Step: a couple of small steps toward an ally (heals/buffs).</summary>
    public enum LeapKind { Leap, HalfLeap, Hop, Dash, Step }

    /// <summary>One frame of a StageMove. Pure data; the screen applies it to the fighter's sprite.</summary>
    public struct MovePose
    {
        /// <summary>World position of the feet.</summary>
        public Vector3 pos;
        /// <summary>1 = normal; &lt;1 squashed (take-off/landing), &gt;1 stretched (rising). Screen scales y by squash, x by 1/sqrt(squash).</summary>
        public float squash;
        /// <summary>Degrees of roll around the camera axis (a flip); 0 normally. Positive = counter-clockwise on screen.</summary>
        public float spin;
        /// <summary>Forward lean in the travel direction, already signed as a roll like spin (positive = counter-clockwise on
        /// screen), so moving right (+x) gives a negative value and moving left a positive one. Magnitude &lt;= 15.</summary>
        public float lean;
        public bool airborne;
    }

    /// <summary>
    /// A single cinematic move from one feet position to another: a crouch, a parabolic arc, a landing squash (Leap, HalfLeap,
    /// Hop), or a ground glide (Dash, Step). Pure maths: deterministic, no allocations in Sample. Built once per move by the
    /// screen and sampled each frame with the time since the move started.
    /// Timeline of the airborne kinds: [0, TakeOff) crouch at `from`; [TakeOff, Land) flight; [Land, Duration) landing
    /// squash recovering at `to`. Dash and Step glide on the ground: TakeOff 0, Land == Duration.
    /// </summary>
    public class StageMove
    {
        // ---------------------------------------------------------------- Leap (melee: home <-> strike spot)
        /// <summary>Total Leap time = LeapBaseTime + LeapTimePerMeter * distance, clamped, before the style factor. 7 m -> 0.45 s.</summary>
        const float LeapBaseTime = 0.31f, LeapTimePerMeter = 0.02f, LeapMinTime = 0.32f, LeapMaxTime = 0.7f;
        /// <summary>Leap apex = LeapApexPerMeter * distance, clamped. 7 m -> 1.6 m.</summary>
        const float LeapApexPerMeter = 0.23f, LeapMinApex = 1.1f, LeapMaxApex = 2.0f;
        /// <summary>Back-row hero leaping over the front row: a higher arc, a touch more time, and never lower than OverRowMinApex
        /// whatever the style (a Heavy hero still has to clear the 2.5 m sprites in front).</summary>
        const float OverRowApex = 2.6f, OverRowMinApex = 2.3f, OverRowExtraTime = 0.05f;

        // ---------------------------------------------------------------- HalfLeap (ranged: home <-> mid-field)
        const float HalfBaseTime = 0.25f, HalfTimePerMeter = 0.02f, HalfMinTime = 0.28f, HalfMaxTime = 0.5f;
        /// <summary>HalfLeap apex = HalfApexPerMeter * distance, clamped. A typical 4 m half leap -> 1.0 m.</summary>
        const float HalfApexPerMeter = 0.25f, HalfMinApex = 0.8f, HalfMaxApex = 1.15f;
        /// <summary>HalfLeap over the front row (back-row ranged heroes): lower than a full Leap's over-row arc.</summary>
        const float HalfOverRowApex = 2.1f, HalfOverRowMinApex = 1.9f;

        // ---------------------------------------------------------------- Hop (multi-hit, target to target)
        const float HopTime = 0.28f, HopApex = 0.8f;

        // ---------------------------------------------------------------- shared phases of the airborne kinds
        /// <summary>Anticipation crouch before take-off (Leap/HalfLeap; Hop uses HopCrouchTime).</summary>
        const float CrouchTime = 0.08f, HopCrouchTime = 0.04f;
        /// <summary>Landing squash recovery after touch-down (Leap/HalfLeap; Hop uses HopRecoverTime).</summary>
        const float RecoverTime = 0.1f, HopRecoverTime = 0.05f;
        /// <summary>Fraction of the crouch spent sinking; the rest springs back up to 1 right before take-off.</summary>
        const float CrouchSinkPart = 0.72f;
        /// <summary>Squash amounts (Steady/Nimble). Hop is gentler: its amounts are pulled HopSquashScale of the way toward 1.</summary>
        const float CrouchSquash = 0.82f, TakeOffStretch = 1.12f, LandSquash = 0.8f, FallStretch = 1.04f, HopSquashScale = 0.55f;
        /// <summary>Flight fraction over which the take-off stretch ramps in, then fades out by StretchFadeEnd.</summary>
        const float StretchRampIn = 0.1f, StretchFadeEnd = 0.5f, FallStretchStart = 0.8f;
        /// <summary>Horizontal easing of arcs: this much smoothstep blended with linear (pure smoothstep stalls at take-off
        /// and touch-down, which looks floaty against a true parabola). Graceful uses a full sine ease instead.</summary>
        const float ArcEaseBlend = 0.55f;
        /// <summary>Small forward lean in flight (degrees, peak mid-arc). Not applied during a flip.</summary>
        const float ArcLean = 6f;

        // ---------------------------------------------------------------- Dash (counters)
        const float DashTime = 0.18f;
        /// <summary>Peak forward lean of a dash (degrees), reached early (fast ease-out), back to 0 on arrival.</summary>
        const float DashLean = 12f;
        /// <summary>A small push-off squash at the start of a dash, recovered by DashSquashPart of the dash.</summary>
        const float DashSquash = 0.93f, DashSquashPart = 0.35f;

        // ---------------------------------------------------------------- Step (heals/buffs toward an ally)
        const float StepTime = 0.3f;
        /// <summary>Two little bobs of StepBob metres; squash dips by StepSquash at each foot fall.</summary>
        const float StepBob = 0.06f, StepSquash = 0.04f;
        const float StepLean = 4f;

        // ---------------------------------------------------------------- style modifiers
        /// <summary>Nimble: quicker and slightly higher; backflips home.</summary>
        const float NimbleTime = 0.9f, NimbleHeight = 1.1f;
        /// <summary>Heavy: lower arc, slower, deeper crouch and landing (the screen adds a bigger dust cloud).</summary>
        const float HeavyTime = 1.15f, HeavyHeight = 0.75f, HeavyCrouch = 0.76f, HeavyStretch = 1.08f, HeavyLand = 0.7f;
        /// <summary>Graceful: sine ease, soft squash, hang time at the apex (HangAmount: 0 = none, 1 = stops dead).</summary>
        const float GracefulTime = 1.05f, GracefulCrouch = 0.9f, GracefulStretch = 1.05f, GracefulLand = 0.9f, HangAmount = 0.4f;
        /// <summary>Nimble homeward flip: spins over this part of the flight (fraction of flight time).</summary>
        const float FlipStart = 0.08f, FlipEnd = 0.86f;

        readonly Vector3 from, to;
        readonly LeapKind kind;
        readonly MoveStyle style;
        readonly float dirX;            // +1 travelling right (+x), -1 left
        readonly float duration, takeOff, land;
        readonly float apex;            // metres over the straight line between the feet positions
        readonly float crouchSq, stretchSq, landSq, fallSq;
        readonly float flipDeg;         // 0, or +/-360 for a Nimble homeward backflip

        public float Duration { get { return duration; } }
        public float TakeOff { get { return takeOff; } }
        public float Land { get { return land; } }

        /// <summary>from/to: feet positions. overRow: a higher arc (a back-row hero leaping over the front row). homeward: the return trip.</summary>
        public StageMove(Vector3 from, Vector3 to, LeapKind kind, MoveStyle style, bool overRow, bool homeward)
        {
            this.from = from; this.to = to; this.kind = kind; this.style = style;
            float dx = to.x - from.x, dz = to.z - from.z;
            float dist = Mathf.Sqrt(dx * dx + dz * dz);
            dirX = dx > 0.0001f ? 1f : dx < -0.0001f ? -1f : (homeward ? -1f : 1f);

            float timeK = 1f, heightK = 1f;
            crouchSq = CrouchSquash; stretchSq = TakeOffStretch; landSq = LandSquash; fallSq = FallStretch;
            switch (style)
            {
                case MoveStyle.Nimble: timeK = NimbleTime; heightK = NimbleHeight; break;
                case MoveStyle.Heavy: timeK = HeavyTime; heightK = HeavyHeight; crouchSq = HeavyCrouch; stretchSq = HeavyStretch; landSq = HeavyLand; break;
                case MoveStyle.Graceful: timeK = GracefulTime; crouchSq = GracefulCrouch; stretchSq = GracefulStretch; landSq = GracefulLand; fallSq = 1.02f; break;
            }

            switch (kind)
            {
                case LeapKind.Leap:
                case LeapKind.HalfLeap:
                {
                    bool full = kind == LeapKind.Leap;
                    float total = full
                        ? Mathf.Clamp(LeapBaseTime + LeapTimePerMeter * dist, LeapMinTime, LeapMaxTime)
                        : Mathf.Clamp(HalfBaseTime + HalfTimePerMeter * dist, HalfMinTime, HalfMaxTime);
                    float h = full
                        ? Mathf.Clamp(LeapApexPerMeter * dist, LeapMinApex, LeapMaxApex)
                        : Mathf.Clamp(HalfApexPerMeter * dist, HalfMinApex, HalfMaxApex);
                    h *= heightK;
                    if (overRow)
                    {
                        h = full ? Mathf.Max(OverRowApex * heightK, OverRowMinApex) : Mathf.Max(HalfOverRowApex * heightK, HalfOverRowMinApex);
                        total += OverRowExtraTime;
                    }
                    duration = total * timeK;
                    takeOff = CrouchTime * timeK;
                    land = duration - RecoverTime * timeK;
                    apex = h;
                    // Backflip: on the way home the hero still faces the enemy, so it travels backwards. A backflip turns the
                    // head away from the facing side: facing +x (a hero returning left, dirX -1) -> counter-clockwise (+360);
                    // facing -x (an enemy returning right, dirX +1) -> clockwise (-360). So spin sign = -dirX.
                    flipDeg = (homeward && style == MoveStyle.Nimble) ? -dirX * 360f : 0f;
                    break;
                }
                case LeapKind.Hop:
                    duration = HopTime * timeK;
                    takeOff = HopCrouchTime * timeK;
                    land = duration - HopRecoverTime * timeK;
                    apex = HopApex * heightK;
                    crouchSq = Mathf.Lerp(crouchSq, 1f, HopSquashScale);
                    stretchSq = Mathf.Lerp(stretchSq, 1f, HopSquashScale);
                    landSq = Mathf.Lerp(landSq, 1f, HopSquashScale);
                    fallSq = Mathf.Lerp(fallSq, 1f, HopSquashScale);
                    break;
                case LeapKind.Dash:
                    duration = DashTime * timeK; takeOff = 0f; land = duration;
                    break;
                default: // Step
                    duration = StepTime * timeK; takeOff = 0f; land = duration;
                    break;
            }
        }

        /// <summary>t in seconds since the start (1x speed). t &lt;= 0 gives `from`, t &gt;= Duration gives `to` with squash 1.</summary>
        public MovePose Sample(float t)
        {
            MovePose p;
            p.pos = from; p.squash = 1f; p.spin = 0f; p.lean = 0f; p.airborne = false;
            if (t <= 0f) return p;
            if (t >= duration) { p.pos = to; return p; }

            if (kind == LeapKind.Dash) return SampleDash(t, p);
            if (kind == LeapKind.Step) return SampleStep(t, p);

            // ---- crouch at the start spot
            if (t < takeOff)
            {
                p.pos = from;
                float c = t / takeOff;
                if (c < CrouchSinkPart) p.squash = Mathf.Lerp(1f, crouchSq, EaseOut(c / CrouchSinkPart));
                else p.squash = Mathf.Lerp(crouchSq, 1f, EaseIn((c - CrouchSinkPart) / (1f - CrouchSinkPart)));
                return p;
            }
            // ---- landing squash at the end spot
            if (t >= land)
            {
                p.pos = to;
                float r = (t - land) / (duration - land);
                p.squash = Mathf.Lerp(landSq, 1f, EaseOut(r));
                return p;
            }

            // ---- flight
            float u = (t - takeOff) / (land - takeOff);
            float hx;
            if (style == MoveStyle.Graceful) hx = 0.5f - 0.5f * Mathf.Cos(u * Mathf.PI);
            else hx = Mathf.LerpUnclamped(u, u * u * (3f - 2f * u), ArcEaseBlend);
            // Height: a true parabola over a time warp v(u). Graceful warps time so it slows near the apex (hang),
            // v' = 1 - HangAmount at u = 0.5; v(0) = 0, v(1) = 1, so it still leaves/lands exactly at TakeOff/Land.
            float v = u;
            if (style == MoveStyle.Graceful) v = u + HangAmount * Mathf.Sin(2f * Mathf.PI * u) / (2f * Mathf.PI);
            float y = 4f * apex * v * (1f - v);

            p.pos = new Vector3(
                from.x + (to.x - from.x) * hx,
                from.y + (to.y - from.y) * hx + y,
                from.z + (to.z - from.z) * hx);
            p.airborne = true;

            if (u < StretchRampIn) p.squash = Mathf.Lerp(1f, stretchSq, u / StretchRampIn);
            else if (u < StretchFadeEnd) p.squash = Mathf.Lerp(stretchSq, 1f, (u - StretchRampIn) / (StretchFadeEnd - StretchRampIn));
            else if (u > FallStretchStart) p.squash = Mathf.Lerp(1f, fallSq, (u - FallStretchStart) / (1f - FallStretchStart));

            if (flipDeg != 0f)
            {
                float f = Mathf.Clamp01((u - FlipStart) / (FlipEnd - FlipStart));
                p.spin = flipDeg * f * f * (3f - 2f * f);
            }
            else p.lean = -dirX * ArcLean * Mathf.Sin(u * Mathf.PI);
            return p;
        }

        MovePose SampleDash(float t, MovePose p)
        {
            float u = t / duration;
            float k = 1f - u;
            float e = 1f - k * k * k; // fast ease-out
            p.pos = new Vector3(from.x + (to.x - from.x) * e, from.y + (to.y - from.y) * e, from.z + (to.z - from.z) * e);
            // lean peaks early (u = 0.25) while the glide is fastest, upright again on arrival
            p.lean = -dirX * DashLean * Mathf.Sin(Mathf.PI * Mathf.Sqrt(u));
            if (u < DashSquashPart) p.squash = Mathf.Lerp(DashSquash, 1f, EaseOut(u / DashSquashPart));
            return p;
        }

        MovePose SampleStep(float t, MovePose p)
        {
            float u = t / duration;
            float e = style == MoveStyle.Graceful ? 0.5f - 0.5f * Mathf.Cos(u * Mathf.PI) : u * u * (3f - 2f * u);
            float s = Mathf.Abs(Mathf.Sin(2f * Mathf.PI * u)); // two steps
            float bob = StepBob * s * (style == MoveStyle.Heavy ? 0.7f : 1f);
            p.pos = new Vector3(from.x + (to.x - from.x) * e, from.y + (to.y - from.y) * e + bob, from.z + (to.z - from.z) * e);
            p.squash = 1f - StepSquash * (1f - s) * Mathf.Sin(Mathf.PI * u); // dips at the mid foot fall, 1 at both ends
            p.lean = -dirX * StepLean * Mathf.Sin(Mathf.PI * u);
            return p;
        }

        static float EaseOut(float x) { x = Mathf.Clamp01(x); float k = 1f - x; return 1f - k * k; }
        static float EaseIn(float x) { x = Mathf.Clamp01(x); return x * x; }
    }

    /// <summary>Helpers the stage uses to pick move styles and destinations.</summary>
    public static class StageMoves
    {
        /// <summary>Gap in x between a melee attacker's landing spot and its target (boss is bigger).</summary>
        const float StrikeGap = 1.5f, BossStrikeGap = 2.3f;
        /// <summary>Ranged half-leap: this fraction of the way from home toward the target in x, never nearer than MidMinGap.</summary>
        const float MidFraction = 0.4f, MidMinGap = 3f;

        /// <summary>Heroes by class; enemies: boss Heavy, back row Graceful, else Steady.</summary>
        public static MoveStyle StyleFor(BattleUnit u)
        {
            if (u == null) return MoveStyle.Steady;
            if (u.isHero)
            {
                switch (u.cls)
                {
                    case Role.Specialist: case Role.Vanguard: return MoveStyle.Nimble;
                    case Role.DPS: case Role.Tank: return MoveStyle.Heavy;
                    case Role.Healer: case Role.Controller: return MoveStyle.Graceful;
                    case Role.Support: return MoveStyle.Steady;
                    default: return MoveStyle.Steady; // Afflictor and any future class
                }
            }
            if (u.isBoss) return MoveStyle.Heavy;
            return u.backRow ? MoveStyle.Graceful : MoveStyle.Steady;
        }

        /// <summary>Same rule as the game: DPS, Tank and Vanguard are melee; every other class is ranged.</summary>
        public static bool Ranged(BattleUnit u)
        {
            if (u == null) return false;
            return !(u.cls == Role.DPS || u.cls == Role.Tank || u.cls == Role.Vanguard);
        }

        /// <summary>Where a melee attacker lands: in front of the target on the attacker's side, StrikeGap away in x
        /// (BossStrikeGap for a boss), same z as the target, y 0.</summary>
        public static Vector3 StrikeSpot(Vector3 attackerHome, Vector3 targetPos, bool targetIsBoss)
        {
            float side = attackerHome.x > targetPos.x ? 1f : -1f;
            return new Vector3(targetPos.x + side * (targetIsBoss ? BossStrikeGap : StrikeGap), 0f, targetPos.z);
        }

        /// <summary>The ranged half-leap spot: MidFraction of the way from home toward the target in x, z halfway, y 0,
        /// never closer than MidMinGap to the target in x (and never behind home).</summary>
        public static Vector3 MidField(Vector3 attackerHome, Vector3 targetPos)
        {
            float side = attackerHome.x > targetPos.x ? 1f : -1f;
            float x = attackerHome.x + (targetPos.x - attackerHome.x) * MidFraction;
            float homeGap = Mathf.Abs(attackerHome.x - targetPos.x);
            float minGap = Mathf.Min(MidMinGap, homeGap);
            if ((x - targetPos.x) * side < minGap) x = targetPos.x + side * minGap;
            return new Vector3(x, 0f, (attackerHome.z + targetPos.z) * 0.5f);
        }
    }
}
