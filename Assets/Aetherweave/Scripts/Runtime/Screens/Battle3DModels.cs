using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// 3D hero models in the 3D battle: a hero with a prefab at Resources/Heroes3D/&lt;hero id&gt; (made by
    /// Aetherweave > 3D > Build Hero Prefabs) stands as that model instead of his card, sized to the card and
    /// facing the enemies. The card's pieces are hidden; the overhead bars, ground glow, target ring and effects stay.
    /// Battle moments play his HeroAnimator actions (attack, hit, KO, victory), which also set his tail's mood.
    /// </summary>
    public partial class Battle3DScreen
    {
        readonly Dictionary<View, HeroAnimator> models = new Dictionary<View, HeroAnimator>();

        /// <summary>Model height (feet to the top of the head) as a multiple of the unit's scale; the card is 2.27 tall.</summary>
        const float ModelHeight = 2.15f;

        void AttachModel(View v)
        {
            if (v == null || v.unit == null || !v.unit.isHero || v.unit.hero == null || v.pivot == null) return;
            var prefab = Resources.Load<GameObject>("Heroes3D/" + v.unit.hero.id);
            if (prefab == null) return;

            // built under an inactive holder so the springs start (Awake) at the final size and facing
            var holder = new GameObject("Model");
            holder.SetActive(false);
            holder.transform.SetParent(v.pivot, false);
            var go = Object.Instantiate(prefab, holder.transform, false);
            go.name = prefab.name;

            float h = BoneHeight(go.transform);
            float scale = v.unit.isBoss ? 1.45f : 1f;
            holder.transform.localScale = Vector3.one * (h > 0.01f ? ModelHeight * scale / h : 1f);

            // face across the arena: heroes look toward the enemies' side
            Vector3 want = v.unit.isHero ? Vector3.forward : Vector3.back;
            Vector3 faces = Facing(go.transform);
            float yaw = (Mathf.Atan2(want.x, want.z) - Mathf.Atan2(faces.x, faces.z)) * Mathf.Rad2Deg;   // a turn about the vertical only
            holder.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            holder.SetActive(true);
            if (v.card != null) v.card.gameObject.SetActive(false);
            var ha = go.GetComponent<HeroAnimator>();
            if (ha != null) models[v] = ha;
        }

        bool HasModel(View v) { return v != null && models.ContainsKey(v); }

        /// <summary>Play a battle action on the unit's model, if it has one. other: where the attacker or target stands.</summary>
        void ModelAct(View v, HeroAction a, Vector3 other)
        {
            HeroAnimator ha;
            if (v == null || !models.TryGetValue(v, out ha) || ha == null) return;
            Vector3 from = other - v.pivot.position; from.y = 0f;
            ha.Play(a, a == HeroAction.Hit ? from : Vector3.zero);
        }

        /// <summary>Height from the lowest to the highest bone (works while the model is inactive, unlike renderer bounds).</summary>
        static float BoneHeight(Transform root)
        {
            float lo = float.MaxValue, hi = float.MinValue;
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t == root) continue;
                lo = Mathf.Min(lo, t.position.y); hi = Mathf.Max(hi, t.position.y);
            }
            return hi > lo ? hi - lo : 0f;
        }

        /// <summary>Which way the model faces at rest: away from its tail if it has one, else its own forward.</summary>
        static Vector3 Facing(Transform root)
        {
            Transform hips = null, tip = null;
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.EndsWith("Hips")) hips = t;
                else if (t.name == "tail_end") tip = t;
            }
            if (hips != null && tip != null)
            {
                var d = hips.position - tip.position; d.y = 0f;
                if (d.sqrMagnitude > 1e-6f) return d.normalized;
            }
            var f = root.forward; f.y = 0f;
            return f.sqrMagnitude > 1e-6f ? f.normalized : Vector3.forward;
        }
    }
}
