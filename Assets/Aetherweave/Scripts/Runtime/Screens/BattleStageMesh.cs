using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Aetherweave
{
    /// <summary>Mesh helpers for the battle stages: a builder that writes boxes, frustums, quads and cards straight into
    /// one vertex list (so many pieces merge into one mesh per material), plus small stand-alone meshes.
    /// Normals are computed here (the builder never needs RecalculateNormals).</summary>
    public static class StageMesh
    {
        /// <summary>Accumulates geometry with transforms already applied; ToMesh turns it into one Mesh
        /// (32-bit indices when it passes 65k vertices).</summary>
        public class Builder
        {
            public readonly List<Vector3> v = new List<Vector3>();
            public readonly List<Vector3> n = new List<Vector3>();
            public readonly List<Vector2> uv = new List<Vector2>();
            public readonly List<Color> col = new List<Color>();
            public readonly List<int> t = new List<int>();
            /// <summary>Vertex colour for the pieces added next (used by unlit materials).</summary>
            public Color color = Color.white;

            public int Count { get { return v.Count; } }

            /// <summary>A quad from corners a, b, c, d given clockwise as seen from its front, with per-corner normals.</summary>
            public void QuadN(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud,
                Vector3 na, Vector3 nb, Vector3 nc, Vector3 nd)
            {
                int i = v.Count;
                v.Add(a); v.Add(b); v.Add(c); v.Add(d);
                n.Add(na); n.Add(nb); n.Add(nc); n.Add(nd);
                uv.Add(ua); uv.Add(ub); uv.Add(uc); uv.Add(ud);
                col.Add(color); col.Add(color); col.Add(color); col.Add(color);
                t.Add(i); t.Add(i + 1); t.Add(i + 2);
                t.Add(i); t.Add(i + 2); t.Add(i + 3);
            }

            /// <summary>A flat quad, corners clockwise as seen from its front; the normal comes from the winding.</summary>
            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
            {
                // a stone's top runs to a point: then the other half says which way it faces (no direction at all turned it black)
                var nm = Vector3.Cross(b - a, c - a);
                var other = Vector3.Cross(c - a, d - a);
                if (other.sqrMagnitude > nm.sqrMagnitude) nm = other;
                float len = nm.magnitude;
                nm = len > 1e-9f ? nm / len : Vector3.up;
                QuadN(a, b, c, d, ua, ub, uc, ud, nm, nm, nm, nm);
            }

            /// <summary>A flat quad with its own corner colours and one shared uv (for vertex-coloured unlit pieces).</summary>
            public void ColoredQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color ca, Color cb, Color cc, Color cd, Vector2 uvAll)
            {
                int i = v.Count;
                Quad(a, b, c, d, uvAll, uvAll, uvAll, uvAll);
                col[i] = ca; col[i + 1] = cb; col[i + 2] = cc; col[i + 3] = cd;
            }

            /// <summary>A flat floor quad at p (centre), w along x and d along z, facing up, UVs in world metres / tile.</summary>
            public void Plane(Vector3 p, float w, float d, float tile)
            {
                float x0 = p.x - w * 0.5f, x1 = p.x + w * 0.5f, z0 = p.z - d * 0.5f, z1 = p.z + d * 0.5f;
                Quad(new Vector3(x0, p.y, z0), new Vector3(x0, p.y, z1), new Vector3(x1, p.y, z1), new Vector3(x1, p.y, z0),
                    new Vector2(x0 / tile, z0 / tile), new Vector2(x0 / tile, z1 / tile), new Vector2(x1 / tile, z1 / tile), new Vector2(x1 / tile, z0 / tile));
            }

            /// <summary>An upright card standing on foot (its bottom centre), w wide and h tall, spanning along right
            /// (horizontal); seen from the side right × up faces away from (the camera side). UVs uvMin..uvMax.</summary>
            public void Card(Vector3 foot, float w, float h, Vector3 right, Vector2 uvMin, Vector2 uvMax)
            {
                var r = right * (w * 0.5f);
                var up = new Vector3(0f, h, 0f);
                Quad(foot - r, foot - r + up, foot + r + up, foot + r,
                    new Vector2(uvMin.x, uvMin.y), new Vector2(uvMin.x, uvMax.y), new Vector2(uvMax.x, uvMax.y), new Vector2(uvMax.x, uvMin.y));
            }

            /// <summary>A box at center with size (before rotation), turned by rot. UVs run in metres / tile from the box's
            /// own axes so neighbouring boxes continue the pattern. bottom adds the underside; band maps the side faces' v
            /// 0..1 over the box height (for trim strips such as the fret band).</summary>
            public void Box(Vector3 center, Vector3 size, Quaternion rot, float tile, bool bottom = false, bool band = false)
            {
                var h = size * 0.5f;
                // each face: outward normal axis, and two in-plane axes u, v with cross(u, v) = -normal so the
                // corner order (-u-v, -u+v, +u+v, +u-v) is clockwise from outside
                Face(center, h, rot, tile, band, size, new Vector3(0, 1, 0), new Vector3(1, 0, 0), new Vector3(0, 0, 1));
                if (bottom) Face(center, h, rot, tile, band, size, new Vector3(0, -1, 0), new Vector3(0, 0, 1), new Vector3(1, 0, 0));
                Face(center, h, rot, tile, band, size, new Vector3(1, 0, 0), new Vector3(0, 0, 1), new Vector3(0, 1, 0));
                Face(center, h, rot, tile, band, size, new Vector3(-1, 0, 0), new Vector3(0, 1, 0), new Vector3(0, 0, 1));
                Face(center, h, rot, tile, band, size, new Vector3(0, 0, 1), new Vector3(0, 1, 0), new Vector3(1, 0, 0));
                Face(center, h, rot, tile, band, size, new Vector3(0, 0, -1), new Vector3(1, 0, 0), new Vector3(0, 1, 0));
            }

            void Face(Vector3 center, Vector3 h, Quaternion rot, float tile, bool band, Vector3 size, Vector3 nrm, Vector3 u, Vector3 w)
            {
                var c = Mul(nrm, h);
                var hu = Mul(u, h); var hw = Mul(w, h);
                var la = c - hu - hw; var lb = c - hu + hw; var lc = c + hu + hw; var ld = c + hu - hw;
                QuadN(center + rot * la, center + rot * lb, center + rot * lc, center + rot * ld,
                    BoxUV(la, nrm, center, size, tile, band), BoxUV(lb, nrm, center, size, tile, band),
                    BoxUV(lc, nrm, center, size, tile, band), BoxUV(ld, nrm, center, size, tile, band),
                    rot * nrm, rot * nrm, rot * nrm, rot * nrm);
            }

            static Vector3 Mul(Vector3 a, Vector3 b) { return new Vector3(a.x * b.x, a.y * b.y, a.z * b.z); }

            /// <summary>Texture coordinates for a box corner: tops use x/z, x-facing sides z/y, z-facing sides x/y.</summary>
            static Vector2 BoxUV(Vector3 local, Vector3 nrm, Vector3 center, Vector3 size, float tile, bool band)
            {
                var p = local + center;
                float vSide = band ? (local.y + size.y * 0.5f) / size.y : p.y / tile;
                if (Mathf.Abs(nrm.y) > 0.5f) return new Vector2(p.x / tile, p.z / tile);
                if (Mathf.Abs(nrm.x) > 0.5f) return new Vector2(p.z / tile, vSide);
                return new Vector2(p.x / tile, vSide);
            }

            /// <summary>A tapered cylinder (cone when r1 is 0) standing on basePos, height h, smooth side normals;
            /// cap adds a flat top. rot turns it about its base.</summary>
            public void Frustum(Vector3 basePos, float r0, float r1, float h, int sides, float tile, bool cap, Quaternion rot)
            {
                float slope = (r0 - r1) / Mathf.Max(h, 0.001f);
                float around = 2f * Mathf.PI * Mathf.Max(r0, r1);
                for (int i = 0; i < sides; i++)
                {
                    float a0 = i * 2f * Mathf.PI / sides, a1 = (i + 1) * 2f * Mathf.PI / sides;
                    var d0 = new Vector3(Mathf.Sin(a0), 0f, Mathf.Cos(a0)); var d1 = new Vector3(Mathf.Sin(a1), 0f, Mathf.Cos(a1));
                    var n0 = rot * new Vector3(d0.x, slope, d0.z).normalized; var n1 = rot * new Vector3(d1.x, slope, d1.z).normalized;
                    var b0 = basePos + rot * (d0 * r0); var b1 = basePos + rot * (d1 * r0);
                    var t0 = basePos + rot * (d0 * r1 + new Vector3(0f, h, 0f)); var t1 = basePos + rot * (d1 * r1 + new Vector3(0f, h, 0f));
                    float u0 = around * i / sides / tile, u1 = around * (i + 1) / sides / tile, vt = h / tile;
                    // going from angle i+1 back to i keeps the winding clockwise seen from outside
                    QuadN(b1, t1, t0, b0, new Vector2(u1, 0f), new Vector2(u1, vt), new Vector2(u0, vt), new Vector2(u0, 0f), n1, n1, n0, n0);
                }
                if (cap && r1 > 0f)
                {
                    var up = rot * Vector3.up;
                    var ct = basePos + rot * new Vector3(0f, h, 0f);
                    int c = v.Count;
                    v.Add(ct); n.Add(up); uv.Add(new Vector2(0.5f, 0.5f)); col.Add(color);
                    for (int i = 0; i <= sides; i++)
                    {
                        float a = i * 2f * Mathf.PI / sides;
                        var d = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                        v.Add(ct + rot * (d * r1)); n.Add(up); uv.Add(new Vector2(0.5f + d.x * 0.5f, 0.5f + d.z * 0.5f)); col.Add(color);
                    }
                    for (int i = 0; i < sides; i++) { t.Add(c); t.Add(c + 1 + i); t.Add(c + 2 + i); }
                }
            }

            /// <summary>Merges an existing mesh in, moved, turned and scaled (normals turned and renormalised).</summary>
            public void Add(Mesh m, Vector3 pos, Quaternion rot, Vector3 scale)
            {
                if (m == null || m.vertices == null) return;
                int i0 = v.Count;
                var mv = m.vertices; var mn = m.normals; var mu = m.uv; var mc = m.colors; var mt = m.triangles;
                for (int i = 0; i < mv.Length; i++)
                {
                    v.Add(pos + rot * Mul(mv[i], scale));
                    var nn = mn != null && i < mn.Length ? mn[i] : Vector3.up;
                    var inv = new Vector3(scale.x != 0f ? nn.x / scale.x : 0f, scale.y != 0f ? nn.y / scale.y : 0f, scale.z != 0f ? nn.z / scale.z : 0f);
                    n.Add((rot * inv).normalized);
                    uv.Add(mu != null && i < mu.Length ? mu[i] : Vector2.zero);
                    col.Add(mc != null && i < mc.Length ? mc[i] : color);
                }
                if (mt != null) for (int i = 0; i < mt.Length; i++) t.Add(mt[i] + i0);
            }

            /// <summary>Merges some triangles of a model in, turned, evenly scaled and moved; only the corners they use.</summary>
            public void Add(Vector3[] mv, Vector3[] mn, Vector2[] mu, int[] mt, Vector3 pos, Quaternion rot, float scale)
            {
                var at = new Dictionary<int, int>();
                for (int i = 0; i < mt.Length; i++)
                {
                    int s = mt[i], d;
                    if (!at.TryGetValue(s, out d))
                    {
                        d = v.Count; at[s] = d;
                        v.Add(pos + rot * (mv[s] * scale));
                        n.Add(mn != null && s < mn.Length ? rot * mn[s] : Vector3.up);
                        uv.Add(mu != null && s < mu.Length ? mu[s] : Vector2.zero);
                        col.Add(color);
                    }
                    t.Add(d);
                }
            }

            /// <summary>The accumulated geometry as one mesh.</summary>
            public Mesh ToMesh(string name)
            {
                var m = new Mesh();
                m.name = name;
                if (v.Count > 65000) m.indexFormat = IndexFormat.UInt32;
                m.vertices = v.ToArray();
                m.normals = n.ToArray();
                m.uv = uv.ToArray();
                m.colors = col.ToArray();
                m.triangles = t.ToArray();
                m.RecalculateBounds();
                return m;
            }
        }

        /// <summary>A set of camera-facing soft quads in one dynamic mesh (one draw call), rewritten every frame.</summary>
        public class QuadBatch
        {
            readonly Mesh mesh;
            readonly Vector3[] verts;
            readonly Color[] cols;

            public QuadBatch(string name, int count, Material mat, Transform root)
            {
                verts = new Vector3[count * 4];
                cols = new Color[count * 4];
                var uvs = new Vector2[count * 4];
                var nrm = new Vector3[count * 4];
                var tris = new int[count * 6];
                for (int i = 0; i < count; i++)
                {
                    uvs[i * 4] = new Vector2(0f, 0f); uvs[i * 4 + 1] = new Vector2(0f, 1f); uvs[i * 4 + 2] = new Vector2(1f, 1f); uvs[i * 4 + 3] = new Vector2(1f, 0f);
                    for (int k = 0; k < 4; k++) nrm[i * 4 + k] = new Vector3(0f, 0f, -1f);
                    tris[i * 6] = i * 4; tris[i * 6 + 1] = i * 4 + 1; tris[i * 6 + 2] = i * 4 + 2;
                    tris[i * 6 + 3] = i * 4; tris[i * 6 + 4] = i * 4 + 2; tris[i * 6 + 5] = i * 4 + 3;
                }
                mesh = new Mesh();
                mesh.name = name;
                mesh.MarkDynamic();
                mesh.vertices = verts;
                mesh.normals = nrm;
                mesh.uv = uvs;
                mesh.colors = cols;
                mesh.triangles = tris;
                mesh.RecalculateBounds();
                Piece(name, mesh, mat, root, false);
            }

            /// <summary>The batch's own mesh (whoever made the batch destroys it).</summary>
            public Mesh Mesh { get { return mesh; } }

            /// <summary>Places quad i: standing on foot (bottom centre), w × h, spanning along right, tinted col.</summary>
            public void Set(int i, Vector3 foot, float w, float h, Vector3 right, Color col)
            {
                var r = right * (w * 0.5f);
                var up = new Vector3(0f, h, 0f);
                verts[i * 4] = foot - r; verts[i * 4 + 1] = foot - r + up; verts[i * 4 + 2] = foot + r + up; verts[i * 4 + 3] = foot + r;
                cols[i * 4] = col; cols[i * 4 + 1] = col; cols[i * 4 + 2] = col; cols[i * 4 + 3] = col;
            }

            /// <summary>Like Set, but the top edge is shifted by lean (a flame's sway); the foot stays put.</summary>
            public void SetLean(int i, Vector3 foot, float w, float h, Vector3 right, Vector3 lean, Color col)
            {
                var r = right * (w * 0.5f);
                var up = new Vector3(0f, h, 0f) + lean;
                verts[i * 4] = foot - r; verts[i * 4 + 1] = foot - r + up; verts[i * 4 + 2] = foot + r + up; verts[i * 4 + 3] = foot + r;
                cols[i * 4] = col; cols[i * 4 + 1] = col; cols[i * 4 + 2] = col; cols[i * 4 + 3] = col;
            }

            /// <summary>Uploads this frame's positions and colours.</summary>
            public void Apply()
            {
                mesh.vertices = verts;
                mesh.colors = cols;
                mesh.RecalculateBounds();
            }
        }

        /// <summary>The horizontal "right" direction of a quad at p turned (by yaw only) to face a viewer at eye.</summary>
        public static Vector3 YawRight(Vector3 p, Vector3 eye)
        {
            var d = p - eye; d.y = 0f;
            if (d.sqrMagnitude < 0.0001f) return Vector3.right;
            d = d.normalized;
            return new Vector3(d.z, 0f, -d.x);
        }

        /// <summary>A GameObject under parent with this mesh and material; shadows sets whether it casts.</summary>
        public static GameObject Piece(string name, Mesh mesh, Material mat, Transform parent, bool shadows)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return go;
        }

        /// <summary>A flat quad on y = 0 centred at the origin, w along x and d along z, UV 0..1, normal up
        /// (blob shadows, floor decals).</summary>
        public static Mesh Ground(float w, float d)
        {
            var b = new Builder();
            float x = w * 0.5f, z = d * 0.5f;
            b.Quad(new Vector3(-x, 0f, -z), new Vector3(-x, 0f, z), new Vector3(x, 0f, z), new Vector3(x, 0f, -z),
                new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f));
            return b.ToMesh("Ground");
        }

        /// <summary>An upright quad standing on y = 0, centred on x, from y 0 to h, in the local XY plane facing -z, so
        /// it is seen the right way round when looking along local +z (turn it with
        /// Quaternion.LookRotation(pos - camPos)). UVs from uvMin (bottom-left) to uvMax (top-right); normals -z.</summary>
        public static Mesh Card(float w, float h, Vector2 uvMin, Vector2 uvMax)
        {
            var b = new Builder();
            b.Card(Vector3.zero, w, h, Vector3.right, uvMin, uvMax);
            return b.ToMesh("Card");
        }

        /// <summary>Merges meshes into one, each moved, turned and scaled (null arrays mean no change).</summary>
        public static Mesh Merge(Mesh[] parts, Vector3[] pos, Quaternion[] rot, Vector3[] scale, string name)
        {
            var b = new Builder();
            for (int i = 0; i < parts.Length; i++)
                b.Add(parts[i], pos != null ? pos[i] : Vector3.zero, rot != null ? rot[i] : Quaternion.identity, scale != null ? scale[i] : Vector3.one);
            return b.ToMesh(name);
        }
    }
}
