using UnityEngine;

namespace Aetherweave
{
    public partial class BattleStageScreen
    {
        /// <summary>The Threadbound's violet: their edge, their halo and the threads (Kyle, 1 Jan 2027, from the picture he liked).</summary>
        static readonly Color BoundEdge = new Color(0.62f, 0.36f, 1f, 1f);

        /// <summary>The threads that hold a Threadbound up, like a puppet's: from his back and arms into the dark above the picture. They
        /// follow him when he leaps, sway a little, and snap upward when he falls. One small mesh a fighter.</summary>
        class Strings
        {
            const int N = 5, Seg = 10; const float High = 11f;
            readonly GameObject go; readonly Mesh mesh; readonly Material mat;
            readonly float[] x = new float[N], y = new float[N], phase = new float[N], lean = new float[N];
            readonly Vector3[] verts = new Vector3[N * (Seg + 1) * 2]; readonly Color[] cols = new Color[N * (Seg + 1) * 2];
            float cut; Vector3 at; bool placed;

            public Strings(Transform world, int seed)
            {
                var r = new System.Random(seed * 31 + 5); var tris = new int[N * Seg * 6];
                for (int i = 0; i < N; i++)
                {
                    x[i] = (i - (N - 1) * 0.5f) * 0.13f + ((float)r.NextDouble() - 0.5f) * 0.08f; y[i] = 0.42f + 0.46f * (float)r.NextDouble(); phase[i] = (float)r.NextDouble() * 6.3f; lean[i] = ((float)r.NextDouble() - 0.5f) * 0.9f;
                    for (int s = 0; s < Seg; s++) { int v = (i * (Seg + 1) + s) * 2, t = (i * Seg + s) * 6; tris[t] = v; tris[t + 1] = v + 2; tris[t + 2] = v + 1; tris[t + 3] = v + 1; tris[t + 4] = v + 2; tris[t + 5] = v + 3; }
                }
                go = new GameObject("Threads"); go.transform.SetParent(world, false);
                mesh = new Mesh(); mesh.MarkDynamic(); mesh.vertices = verts; mesh.colors = cols; mesh.triangles = tris;
                mat = RenderKit.Unlit(null, Color.white, 2999);   // just behind the fighters
                go.AddComponent<MeshFilter>().sharedMesh = mesh; var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            public void Step(Vector3 feet, float h, Vector3 right, float time, float dt, bool down, float alpha)
            {
                cut = down ? cut + dt * 1.9f : 0f;   // he falls: they spring up and are gone
                bool on = cut < 1f && alpha > 0.02f; if (go.activeSelf != on) go.SetActive(on); if (!on) return;
                if (!placed) { at = feet; placed = true; }
                at = Vector3.Lerp(at, feet, 1f - Mathf.Exp(-dt * 7f));   // the far ends come after him
                for (int i = 0; i < N; i++)
                {
                    var foot = feet + right * (x[i] * h) + Vector3.up * (y[i] * h); var top = at + right * (x[i] * h * 0.6f + lean[i]) + Vector3.up * High;
                    for (int s = 0; s <= Seg; s++)
                    {
                        float k = s / (float)Seg, q = Mathf.Lerp(cut * cut, 1f, k); var p = Vector3.Lerp(foot, top, q);
                        p += right * (Mathf.Sin(time * 1.7f + phase[i] + q * 5f) * 0.07f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(q * 1.3f)) * (1f + 5f * cut));
                        float w = 0.018f; int v = (i * (Seg + 1) + s) * 2; verts[v] = p - right * w; verts[v + 1] = p + right * w;
                        float a = alpha * (1f - cut) * (0.9f - 0.55f * k) * (0.85f + 0.15f * Mathf.Sin(time * 2.3f + phase[i])); cols[v] = cols[v + 1] = new Color(0.80f, 0.64f, 1f, a);
                    }
                }
                mesh.vertices = verts; mesh.colors = cols; mesh.RecalculateBounds();
            }

            public void Free() { if (go != null) Object.Destroy(go); if (mesh != null) Object.Destroy(mesh); if (mat != null) Object.Destroy(mat); }
        }
    }
}
