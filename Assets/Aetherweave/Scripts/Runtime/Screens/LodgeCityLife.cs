using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>The 3D Lodge's realism pass: a second ripple layer on the lake, torchlight shimmering on the water
    /// by the causeway after dark, ahuehuete cypresses on planter islets along the causeway, and a couple of
    /// canoes with paddlers drifting along the canoe route (they keep out of the way while you ride).</summary>
    public partial class LodgeCityScreen
    {
        Material rippleMat;
        readonly List<Material> shimmerMats = new List<Material>();
        readonly List<Transform> shimmers = new List<Transform>();
        class Drifter { public Transform t; public float s, speed, dir; }
        readonly List<Drifter> drifters = new List<Drifter>();
        float routeLength;

        void BuildRealism(Transform root)
        {
            var r = new GameObject("Realism").transform;
            r.SetParent(root, false);

            // ripples: the lake's texture again, fainter, larger, drifting the other way, so the two interfere
            var lakeTex = CityTex.Load("water_lake") ?? CityTex.Water();
            rippleMat = Unlit(lakeTex, new Color(Shade, Shade, Shade, Quality == 0 ? 0f : 0.28f), 2501);
            rippleMat.mainTextureScale = new Vector2(1.7f, 1.7f);
            if (Quality >= 1 && !urpWater)   // URP's water makes its own ripples
            {
                var rip = Piece("LakeRipple", Meshes.Disc(820f, 128, 6f, 10), rippleMat, r);
                rip.transform.position = new Vector3(0, -1.585f, 0);
            }

            // torchlight on the water either side of the causeway, after dark and at dusk
            if (tod == Tod.Night || tod == Tod.Dusk)
                for (int i = 0; i < 4; i++)
                    for (int side = -1; side <= 1; side += 2)
                    {
                        var m = Unlit(Soft, new Color(1f, 0.62f, 0.25f, 0.35f), 2502);
                        shimmerMats.Add(m);
                        var q = Piece("Shimmer", Meshes.FlatQuad(0.9f, 4.2f), m, r);
                        q.transform.position = new Vector3(side * 6.4f, -1.57f, -24f - i * 6.5f);
                        q.transform.rotation = Quaternion.Euler(0, side * 90f, 0);   // streaks run out from the wall
                        shimmers.Add(q.transform);
                    }

            // ahuehuete cypresses on round planter islets beside the causeway, between the torches
            var trees = new GameObject("Cypresses").transform;
            trees.SetParent(r, false);
            for (int i = 0; i < 3; i++)
                for (int side = -1; side <= 1; side += 2)
                    Cypress(trees, new Vector3(side * 6.6f, 0f, -27.25f - i * 6.5f), 60 + i * 2 + side);
            Merge(trees);

            // canoes with paddlers drifting along the route
            routeLength = 0f;
            for (int i = 0; i + 1 < Route.Length; i++) routeLength += Vector3.Distance(Route[i], Route[i + 1]);
            int count = Quality == 0 ? 0 : Quality == 1 ? 1 : 2;
            for (int k = 0; k < count; k++)
            {
                Canoe(r, Route[0], 0f, false);
                var boat = canoes[canoes.Count - 1].t;
                canoes.RemoveAt(canoes.Count - 1);   // not for boarding
                // a fisherman paddling (the otter, then the cormorant), cut out like the townsfolk; not for talking
                var ft = Citizens.Get(k == 0 ? "fisherman_otter" : "fisherman_cormorant");
                var fs = Citizens.Full(ft.key);
                float fh = ft.height * 0.75f, fw = fs != null && fs.rect.height > 0 ? fh * fs.rect.width / fs.rect.height : 0.7f;
                var fig = Piece("Paddler", Meshes.Card(fw, fh, fs, 0f, 0f), CitizenMat(ft, fs), boat);
                fig.transform.localPosition = new Vector3(0f, 0.05f, -0.4f);
                fig.transform.localRotation = Quaternion.Euler(0, 90f, 0);
                drifters.Add(new Drifter { t = boat, s = routeLength * (0.3f + 0.4f * k), speed = 1.1f + 0.3f * k, dir = k == 0 ? 1f : -1f });
            }
        }

        void Cypress(Transform root, Vector3 at, int seed)
        {
            Round("Islet", mStone, root, at + new Vector3(0, -2.2f, 0), 1.25f, 2.55f, 16, 1.5f, false);
            Round("Trunk", mBark, root, at + new Vector3(0, 0.3f, 0), 0.32f, 3.2f, 10, 1.5f, false);
            for (int k = 0; k < 3; k++)
            {
                var crown = Piece("Crown", Meshes.Rock(1.5f - k * 0.3f, seed * 5 + k, 0.35f), mLeaves, root);
                crown.transform.position = at + new Vector3(0, 3.2f + k * 1.7f, 0);
                crown.transform.localScale = new Vector3(1f, 1.45f, 1f);
            }
        }

        /// <summary>The point at distance s along the route (s in 0..routeLength) and the route's heading there.</summary>
        Vector3 RouteAt(float s, out Vector3 dir)
        {
            for (int i = 0; i + 1 < Route.Length; i++)
            {
                float len = Vector3.Distance(Route[i], Route[i + 1]);
                if (s <= len || i + 2 == Route.Length)
                {
                    dir = (Route[i + 1] - Route[i]).normalized;
                    return Vector3.Lerp(Route[i], Route[i + 1], Mathf.Clamp01(s / len));
                }
                s -= len;
            }
            dir = Vector3.forward;
            return Route[0];
        }

        void UpdateRealism(float dt)
        {
            float t = Time.time;
            if (rippleMat != null) rippleMat.mainTextureOffset = new Vector2(-t * 0.009f, t * 0.013f);
            for (int i = 0; i < shimmerMats.Count; i++)
            {
                float f = 0.22f + 0.12f * Mathf.PerlinNoise(t * 2.3f, i * 1.7f);
                shimmerMats[i].color = new Color(1f, 0.62f, 0.25f, f);
                var sc = shimmers[i].localScale; sc.x = 0.8f + 0.4f * Mathf.PerlinNoise(i * 3.1f, t * 1.4f); shimmers[i].localScale = sc;
            }
            foreach (var d in drifters)
            {
                bool hide = riding != null;
                if (d.t.gameObject.activeSelf == hide) d.t.gameObject.SetActive(!hide);
                if (hide) continue;
                d.s += d.speed * dt;
                // there and back between the two docks, keeping 8 m clear of the canoes moored at either end
                float span = routeLength - 16f;
                float k = Mathf.Repeat(d.s, span * 2f);
                bool back = k > span;
                float along = back ? span * 2f - k : k;
                if (d.dir < 0f) { along = span - along; back = !back; }
                Vector3 dir;
                var p = RouteAt(8f + along, out dir);
                if (back) dir = -dir;
                d.t.position = p + new Vector3(0, Mathf.Sin(t * 2.2f + d.speed) * 0.04f, 0);
                if (dir.sqrMagnitude > 0.01f) d.t.rotation = Quaternion.Slerp(d.t.rotation, Quaternion.LookRotation(dir), Mathf.Clamp01(dt * 2f));
            }
        }
    }
}
