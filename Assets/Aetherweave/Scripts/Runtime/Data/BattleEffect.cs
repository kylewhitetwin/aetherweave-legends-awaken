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
    }
}
