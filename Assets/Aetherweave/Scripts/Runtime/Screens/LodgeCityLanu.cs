using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// Lanu's personal place (owner-approved 23 Dec, "Lanu's bond scenes: draft for approval"): the palace garden under the
    /// trees where he keeps by day (his spot is at x -14.5, z 5.2). A ring of moonflowers stands round that spot in the
    /// grass: closed green buds by day, wide white flowers after dark. They are flat decoration, with no colliders.
    /// </summary>
    public partial class LodgeCityScreen
    {
        void BuildMoonflowers(Transform root)
        {
            var st = Holder(Holder(root, "Moonflowers"), "MoonflowersStatic");
            bool open = tod != Tod.Day;
            var stem = Lit(null, C(70, 120, 60));
            var petal = open ? Unlit(null, Dim(C(244, 244, 232)), 2450) : Lit(null, C(150, 180, 110));
            const float cx = -14.6f, cz = 5.0f, r = 1.0f;
            for (int k = 0; k < 9; k++)
            {
                float a = k * Mathf.PI * 2f / 9f + 0.3f, rr = r + (k % 2) * 0.15f;
                var p = new Vector3(cx + Mathf.Cos(a) * rr, 0f, cz + Mathf.Sin(a) * rr);
                Round("MoonflowerStem", stem, st, p, 0.02f, 0.35f, 6, 1f, false);
                if (open) Round("Moonflower", petal, st, p + new Vector3(0f, 0.34f, 0f), 0.14f, 0.04f, 10, 1f, false);
                else Round("MoonflowerBud", petal, st, p + new Vector3(0f, 0.3f, 0f), 0.04f, 0.1f, 8, 1f, false);
            }
        }
    }
}
