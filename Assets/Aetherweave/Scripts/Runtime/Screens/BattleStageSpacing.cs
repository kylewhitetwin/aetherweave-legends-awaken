using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// Keeps the enemies on the battle stage from covering each other (27 Dec). The Battle Stage Layout says where they
    /// would like to stand; this slides them toward the heroes, along the camera's left-right only, until their figures and
    /// health bars are clear of each other. The one furthest right stays put, the others keep their order and depth, so a
    /// line-up that is already clear isn't touched. All measured as seen by the resting camera, in canvas units.
    /// </summary>
    public static class StageSpacing
    {
        /// <summary>The resting camera and the canvas it draws on.</summary>
        public struct View
        {
            public Vector3 target;
            public float pitch, yaw, fov, dist;
            public float width, height;    // the canvas
            public float hudScale;         // the scale the enemy bars are drawn at
        }

        /// <summary>One enemy: where he stands, and his figure round his feet (stage units; bottom and top include a hover).</summary>
        public class Body
        {
            public Vector3 pos;
            public float left, right, bottom, top;
            public bool bar = true;        // a boss's bar is at the top of the screen instead
        }

        public struct Box
        {
            public float x0, x1, y0, y1;
            public float Area { get { return Mathf.Max(0f, x1 - x0) * Mathf.Max(0f, y1 - y0); } }
            public float Shared(Box o)
            {
                float w = Mathf.Min(x1, o.x1) - Mathf.Max(x0, o.x0), h = Mathf.Min(y1, o.y1) - Mathf.Max(y0, o.y0);
                return w > 0f && h > 0f ? w * h : 0f;
            }
        }

        // the bar as BattleStageHud draws it: 150 wide with the element icon on its left, the effect dots below
        const float BarHalf = 75f, BarIcon = 32f, BarTall = 38f, BarDrop = 14f, Edge = 15f, Step = 0.05f;
        const float BarLine = 14f, OnBody = 0.15f;   // the bar itself, and how much of it may lie across another enemy (27 Dec, seen in Unity)

        /// <summary>A stage point as the camera sees it: canvas units from the middle of the screen, and the size of one stage unit there.</summary>
        static Vector3 Project(View v, Vector3 p)
        {
            float r = v.yaw * Mathf.Deg2Rad, t = v.pitch * Mathf.Deg2Rad;
            float dx = p.x - v.target.x, dy = p.y - v.target.y, dz = p.z - v.target.z;
            float lat = dx * Mathf.Cos(r) - dz * Mathf.Sin(r), dep = dx * Mathf.Sin(r) + dz * Mathf.Cos(r);
            float up = dy * Mathf.Cos(t) + dep * Mathf.Sin(t), away = Mathf.Max(1f, v.dist + dep * Mathf.Cos(t) - dy * Mathf.Sin(t));
            float unit = v.height * 0.5f / Mathf.Tan(v.fov * 0.5f * Mathf.Deg2Rad) / away;
            return new Vector3(lat * unit, up * unit, unit);
        }

        public static Box Figure(View v, Body b)
        {
            var s = Project(v, b.pos);
            return new Box { x0 = s.x + b.left * s.z, x1 = s.x + b.right * s.z, y0 = s.y + b.bottom * s.z, y1 = s.y + b.top * s.z };
        }

        public static Box Bar(View v, Body b)
        {
            var s = Project(v, b.pos);
            if (!b.bar) return new Box();
            float y = s.y - BarDrop;
            return new Box { x0 = s.x - (BarHalf + BarIcon) * v.hudScale, x1 = s.x + BarHalf * v.hudScale, y0 = y - BarTall * v.hudScale, y1 = y };
        }

        /// <summary>Whether a bar lies across the other enemy's figure, where it would look like his.</summary>
        public static bool Across(View v, Body bar, Body other)
        {
            var b = Bar(v, bar);
            if (!bar.bar) return false;
            b.x0 += BarIcon * v.hudScale; b.y0 = b.y1 - BarLine * v.hudScale;
            return b.Shared(Figure(v, other)) > OnBody * Mathf.Max(1f, b.Area);
        }

        /// <summary>How far right of the middle of the view a point stands (stage units).</summary>
        public static float Lateral(View v, Vector3 p)
        {
            float r = v.yaw * Mathf.Deg2Rad;
            return (p.x - v.target.x) * Mathf.Cos(r) - (p.z - v.target.z) * Mathf.Sin(r);
        }

        /// <summary>
        /// Slides the bodies apart. Figures may share up to `overlap` of the smaller one (0.15 = 15%), bars nothing. Nobody
        /// goes further left than `leftmost` (stage units from the middle of the view); if they can't all fit, the figures
        /// may overlap a little more. Returns false, with nobody moved, when even that doesn't fit.
        /// </summary>
        public static bool Spread(View v, List<Body> bodies, float overlap, float leftmost)
        {
            if (bodies == null || bodies.Count < 2) return true;
            var order = new List<Body>(bodies);
            order.Sort((a, b) => { int c = Lateral(v, b.pos).CompareTo(Lateral(v, a.pos)); return c != 0 ? c : bodies.IndexOf(a).CompareTo(bodies.IndexOf(b)); });
            var start = new List<Vector3>();
            foreach (var b in order) start.Add(b.pos);
            for (float allow = overlap; ; allow += 0.1f)
            {
                // bars off the others' bodies first; where there's no room for that, at least off their bars
                for (int k = 0; k < 2; k++)
                {
                    if (Try(v, order, allow, leftmost, k == 0)) return true;
                    for (int i = 0; i < order.Count; i++) order[i].pos = start[i];
                }
                if (allow >= 1f) return false;
            }
        }

        static bool Try(View v, List<Body> order, float allow, float leftmost, bool apart)
        {
            float r = v.yaw * Mathf.Deg2Rad, sx = Mathf.Cos(r) * Step, sz = -Mathf.Sin(r) * Step;   // one step to the right, as the camera sees it
            for (int i = 0; i < order.Count; i++)
            {
                var b = order[i];
                while (!Clear(v, order, i, allow, apart))
                {
                    b.pos = new Vector3(b.pos.x - sx, b.pos.y, b.pos.z - sz);
                    if (Lateral(v, b.pos) < leftmost) return false;
                }
            }
            return true;
        }

        static bool Clear(View v, List<Body> order, int i, float allow, bool apart)
        {
            Box fig = Figure(v, order[i]), bar = Bar(v, order[i]);
            if (Mathf.Max(fig.x1, order[i].bar ? bar.x1 : fig.x1) > v.width * 0.5f - Edge) return false;   // off the right edge
            for (int j = 0; j < i; j++)
            {
                var f = Figure(v, order[j]);
                if (fig.Shared(f) > allow * Mathf.Max(1f, Mathf.Min(fig.Area, f.Area))) return false;
                if (bar.Shared(Bar(v, order[j])) > 0f) return false;
                if (apart && (Across(v, order[i], order[j]) || Across(v, order[j], order[i]))) return false;
            }
            return true;
        }
    }
}
