using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.Serialization;

namespace Aetherweave
{
    /// <summary>
    /// Where the fighters stand in the Battle Stage (the HD-2D battle), editable in the Inspector (owner, 23 Dec: "where
    /// can I directly edit the position of the battle sprites"). Open it with Aetherweave > Labs > Battle Stage Layout;
    /// changes show at once during Play mode (the fighters standing at home move to the new spots). The asset lives at
    /// Resources/BattleStageLayout.asset; without it the defaults below are used (the layout as it was on 23 Dec).
    ///
    /// Heroes stand on the left, enemies mirror them on the right. Each side has a front row (nearer the middle) and,
    /// when it has both kinds, a back row behind it. "Lateral" is left-right on the stage, "depth" is towards the far
    /// side (positive = further away, higher on screen).
    /// </summary>
    [CreateAssetMenu(fileName = "BattleStageLayout", menuName = "Aetherweave/Battle Stage Layout")]
    public class BattleStageLayout : ScriptableObject
    {
        [Header("Rows")]
        [Tooltip("How far the front row stands from the middle of the field (both sides).")]
        [Range(0f, 12f)] public float frontRow = 3.2f;
        [Tooltip("How far the back row stands from the middle of the field (both sides).")]
        [Range(0f, 14f)] public float backRow = 6.4f;
        [Tooltip("How much further away (deeper) the back row stands than the front row.")]
        [Range(-4f, 4f)] public float backRowDepth = 0.7f;

        [Header("Spacing in a row")]
        [Tooltip("Spacing between fighters in the same row (1 = the first layout).")]
        [Range(0.3f, 3f)] public float gap = 1.5f;
        [Tooltip("Depth of the first (far) fighter in a row, before Gap.")]
        [Range(-4f, 6f)] public float rowFar = 2.2f;
        [Tooltip("Depth of the last (near) fighter in a row, before Gap.")]
        [Range(-6f, 4f)] public float rowNear = -1.6f;
        [Tooltip("Depth of a fighter who is alone in his row.")]
        [Range(-4f, 4f)] public float alone = 0.4f;
        [Tooltip("How much the far end of a row angles outward (0 = a straight line front to back).")]
        [Range(-1f, 2f)] public float rowAngle = 0.45f;

        [Header("Sides")]
        [Tooltip("Moves the whole hero side right (positive) or left (negative).")]
        [Range(-6f, 6f)] public float heroShift = 1.2f;
        [Tooltip("Moves the whole enemy side right (positive) or left (negative).")]
        [Range(-6f, 6f)] public float enemyShift = 0f;
        [Tooltip("Moves the whole enemy side further away (positive) or nearer (negative).")]
        [Range(-6f, 6f)] public float enemyDepth = 0f;
        [Tooltip("Moves the whole hero side further away (positive) or nearer (negative).")]
        [Range(-6f, 6f)] public float heroDepth = 0f;

        [Header("Keeping enemies apart")]
        [Tooltip("Slides enemies toward the heroes when their figures or health bars would cover each other. Off = they stand exactly where the rows above put them.")]
        public bool spreadEnemies = true;
        [Tooltip("How much of a figure another enemy may cover (0.15 = 15%).")]
        [Range(0f, 0.6f)] public float enemyOverlap = 0.15f;

        [Header("Boss")]
        [Tooltip("How far a boss stands from the middle of the field.")]
        [Range(0f, 12f)] public float bossX = 4.9f;
        [Tooltip("A boss's depth.")]
        [Range(-4f, 6f)] public float bossDepth = 0.8f;

        [Header("One fighter at a time")]
        [Tooltip("Shield Wall (3 in front, 2 behind): a nudge for each hero, in team order (element 0 = the first hero in your team): X moves him right (positive) or left, Y further away (positive) or nearer. Added on top of the rows above.")]
        [FormerlySerializedAs("heroNudge")] public Vector2[] shieldWallNudge = new Vector2[6];
        [Tooltip("Arrow Line (2 in front, 3 behind): a nudge for each hero, in team order (element 0 = the first hero in your team): X right / left, Y further / nearer.")]
        public Vector2[] arrowLineNudge = new Vector2[6];
        [Tooltip("A nudge for each enemy, in the wave's order (element 0 = the first enemy): X right / left, Y further / nearer.")]
        public Vector2[] enemyNudge = new Vector2[6];

        /// <summary>The nudge for the i-th hero (by his team's formation) or enemy (zero when the list is shorter).</summary>
        public Vector2 Nudge(bool hero, int i, Formation formation)
        {
            var a = !hero ? enemyNudge : formation == Formation.ArrowLine ? arrowLineNudge : shieldWallNudge;
            return a != null && i >= 0 && i < a.Length ? a[i] : Vector2.zero;
        }

        [Header("Battle screen (HUD)")]
        [Tooltip("How big the battle screen is: party cards, the four action buttons, the turn order, the top buttons and the enemy bars. 1 = the old size, 2 = twice as big (owner, 23 Dec). Each part grows only as far as it fits on the screen, so on a narrow screen the top row may stop short of this.")]
        [Range(1f, 2.5f)] public float hudScale = 2f;

        [Header("Field")]
        [Tooltip("The middle point both sides are laid out around (also where a hero goes for a centre-stage move).")]
        public Vector3 centre = new Vector3(0f, 0f, 0.7f);

        /// <summary>Goes up whenever the asset is edited, so a running battle re-lays its fighters.</summary>
        [NoAutoStaticsCleanup] public static int Version;
        void OnValidate() { Version++; }

        [AutoStaticsCleanup] static BattleStageLayout current, defaults;

        /// <summary>The layout in use: the asset in Resources, else the defaults.</summary>
        public static BattleStageLayout Current
        {
            get
            {
                if (current == null) current = Resources.Load<BattleStageLayout>("BattleStageLayout");
                if (current != null) return current;
                if (defaults == null) defaults = CreateInstance<BattleStageLayout>();
                return defaults;
            }
        }
    }
}
