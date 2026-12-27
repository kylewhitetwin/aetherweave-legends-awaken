using UnityEngine;

namespace Aetherweave
{
    /// <summary>Simple pieces for the battle places, given as side, height and depth (StagePlace.At) so they stand square to
    /// the camera: boxes, floors, upright and lying pictures, discs, bending tubes.</summary>
    public static class StageDraw
    {
        /// <summary>Square to the camera's own left-right.</summary>
        public static Quaternion Facing { get { return Quaternion.Euler(0f, 30f, 0f); } }
        /// <summary>The camera's left-right and its depth, flat on the ground.</summary>
        public static Vector3 Right { get { return new Vector3(0.8660254f, 0f, -0.5f); } }
        public static Vector3 Away { get { return new Vector3(0.5f, 0f, 0.8660254f); } }

        /// <summary>A box standing square to the camera: its middle, its foot, and its size.</summary>
        public static void Block(StageMesh.Builder b, float side, float foot, float depth, float w, float h, float d, float tile, bool band = false)
        {
            b.Box(StagePlace.At(side, foot + h * 0.5f, depth), new Vector3(w, h, d), Facing, tile, false, band);
        }

        /// <summary>An upright picture facing the camera's way, flat to the back wall.</summary>
        public static void Panel(StageMesh.Builder b, float side, float foot, float depth, float w, float h, Vector2 uv0, Vector2 uv1, Color c)
        {
            int i = b.Count;
            b.Card(StagePlace.At(side, foot, depth), w, h, Right, uv0, uv1);
            for (int k = 0; k < 4; k++) b.col[i + k] = c;
        }

        /// <summary>A flat picture on the floor.</summary>
        public static void Lie(StageMesh.Builder b, float side, float y, float depth, float w, float d, Color c)
        {
            int i = b.Count;
            b.Quad(StagePlace.At(side - w * 0.5f, y, depth - d * 0.5f), StagePlace.At(side - w * 0.5f, y, depth + d * 0.5f), StagePlace.At(side + w * 0.5f, y, depth + d * 0.5f), StagePlace.At(side + w * 0.5f, y, depth - d * 0.5f),
                new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f));
            for (int k = 0; k < 4; k++) b.col[i + k] = c;
        }

        /// <summary>An upright disc (or ring, when inner isn't 0) facing the fight; uv is the picture's middle and half size.</summary>
        public static void Disc(StageMesh.Builder b, Vector3 mid, float inner, float outer, int sides, Vector2 uvMid, Vector2 uvHalf, Color c)
        {
            for (int i = 0; i < sides; i++)
            {
                float a0 = i * 2f * Mathf.PI / sides, a1 = (i + 1) * 2f * Mathf.PI / sides;
                Vector2 u0 = new Vector2(Mathf.Sin(a0), Mathf.Cos(a0)), u1 = new Vector2(Mathf.Sin(a1), Mathf.Cos(a1));
                System.Func<Vector2, float, Vector3> p = (u, r) => mid + Right * (u.x * r) + new Vector3(0f, u.y * r, 0f);
                System.Func<Vector2, float, Vector2> t = (u, r) => new Vector2(uvMid.x + u.x * uvHalf.x * r / outer, uvMid.y + u.y * uvHalf.y * r / outer);
                int k = b.Count;
                var n = -Away;
                b.QuadN(p(u0, inner), p(u0, outer), p(u1, outer), p(u1, inner), t(u0, inner), t(u0, outer), t(u1, outer), t(u1, inner), n, n, n, n);
                for (int q = 0; q < 4; q++) b.col[k + q] = c;
            }
        }

        /// <summary>A floor, its picture running along the camera's own left-right.</summary>
        public static void Floor(StageMesh.Builder b, float s0, float s1, float d0, float d1, float y, float tile)
        {
            b.QuadN(StagePlace.At(s0, y, d0), StagePlace.At(s0, y, d1), StagePlace.At(s1, y, d1), StagePlace.At(s1, y, d0),
                new Vector2(s0 / tile, d0 / tile), new Vector2(s0 / tile, d1 / tile), new Vector2(s1 / tile, d1 / tile), new Vector2(s1 / tile, d0 / tile),
                Vector3.up, Vector3.up, Vector3.up, Vector3.up);
        }

        /// <summary>A bending tube through these points (roots): thick at the start, thin at the end.</summary>
        public static void Tube(StageMesh.Builder b, Vector3[] path, float r0, float r1, int sides, float tile)
        {
            int n = path.Length;
            var ring = new Vector3[n, sides]; var nrm = new Vector3[n, sides];
            float run = 0f; var along = new float[n];
            for (int i = 0; i < n; i++)
            {
                var dir = (path[Mathf.Min(n - 1, i + 1)] - path[Mathf.Max(0, i - 1)]).normalized;
                var u = Vector3.Cross(dir, Away).normalized; var v = Vector3.Cross(dir, u);
                float r = Mathf.Lerp(r0, r1, i / (float)(n - 1));
                if (i > 0) run += (path[i] - path[i - 1]).magnitude;
                along[i] = run / tile;
                for (int k = 0; k < sides; k++)
                {
                    float a = k * 2f * Mathf.PI / sides;
                    nrm[i, k] = u * Mathf.Cos(a) + v * Mathf.Sin(a); ring[i, k] = path[i] + nrm[i, k] * r;
                }
            }
            for (int i = 0; i < n - 1; i++)
                for (int k = 0; k < sides; k++)
                {
                    int q = (k + 1) % sides; float u0 = k * 1.6f / sides, u1 = (k + 1) * 1.6f / sides;
                    b.QuadN(ring[i, k], ring[i, q], ring[i + 1, q], ring[i + 1, k], new Vector2(u0, along[i]), new Vector2(u1, along[i]), new Vector2(u1, along[i + 1]), new Vector2(u0, along[i + 1]),
                        nrm[i, k], nrm[i, q], nrm[i + 1, q], nrm[i + 1, k]);
                }
        }
    }
}
