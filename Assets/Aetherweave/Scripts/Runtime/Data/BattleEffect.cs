using UnityEngine;

namespace Aetherweave
{
    [CreateAssetMenu(menuName = "Aetherweave/Battle Effect", fileName = "Effect")]
    public class BattleEffect : ScriptableObject
    {
        public string displayName = "Effect";
        public Color color = Color.white;
        [Range(0.2f, 4f)] public float burstScale = 1.4f;
        [Range(0.1f, 2f)] public float duration = 0.5f;
        [Range(0, 40)] public int particles = 10;
        [Range(0, 1)] public float screenShake = 0.2f;
        public bool screenFlash;
        [Tooltip("Sound key from the Game Database sound list.")]
        public string soundKey = "hit";
        [Tooltip("Optional clip that overrides the sound key.")]
        public AudioClip sound;

        [Header("Lingering aura (used by Defend)")]
        [Tooltip("Shows a shield around the unit for as long as the state lasts.")]
        public bool showAura;
        public AuraShape auraShape = AuraShape.Bubble;
        [Tooltip("Aura size relative to the portrait.")]
        [Range(0.6f, 2f)] public float auraScale = 1.15f;
        [Range(0, 1)] public float auraOpacity = 0.55f;
        [Tooltip("Pulses per second. 0 holds still.")]
        [Range(0, 6)] public float auraPulseSpeed = 2f;
        [Tooltip("How far the aura grows on each pulse.")]
        [Range(0, 0.3f)] public float auraPulseSize = 0.06f;
        [Tooltip("Glowing outer ring around the aura.")]
        public bool auraRim = true;
    }
}
