using UnityEngine;

namespace Aetherweave
{
    /// <summary>Tezca as a carved jade game piece (gold base, belt, collar, feathers, shield and spear), about 0.6 tall,
    /// standing on its local origin. Used by the war room (beta 1) and the patolli board (beta 2).</summary>
    public static class JadeTezca
    {
        public static Transform Build(Transform parent)
        {
            var jade = RenderKit.Lit(null, new Color32(46, 164, 122, 255), 0.88f);
            RenderKit.Emit(jade, new Color(0.02f, 0.08f, 0.05f));
            var gold = RenderKit.Lit(null, new Color32(218, 170, 74, 255), 0.7f, 0.9f);
            var token = new GameObject("TezcaPiece").transform;
            token.SetParent(parent, false);
            var body = new GameObject("Body").transform; body.SetParent(token, false);
            // a slim standing figure (owner screenshot: the robe read as a bell): base, legs, belted tunic, arms, head
            P(body, "Base", Meshes.Cylinder(0.13f, 0.035f, 24, 1f), gold, 0f);
            P(body, "Plinth", Meshes.Cylinder(0.105f, 0.025f, 24, 1f), jade, 0.035f);
            foreach (var sx in new[] { -1f, 1f })
            {
                var leg = P(body, "Leg", Meshes.Cylinder(0.022f, 0.13f, 8, 1f), jade, 0.06f); leg.localPosition = new Vector3(sx * 0.03f, 0.06f, 0f);
                var arm = P(body, "Arm", Meshes.Cylinder(0.018f, 0.12f, 8, 1f), jade, 0.2f); arm.localPosition = new Vector3(sx * 0.068f, 0.3f, 0f);
                arm.localRotation = Quaternion.Euler(0f, 0f, 180f + sx * 14f);   // hanging down from the shoulder
            }
            P(body, "Tunic", Meshes.Cylinder(0.06f, 0.12f, 14, 1f), jade, 0.18f);
            P(body, "Belt", Meshes.Cylinder(0.058f, 0.02f, 14, 1f), gold, 0.19f);
            P(body, "Chest", Meshes.Cylinder(0.055f, 0.07f, 14, 1f), jade, 0.28f);
            P(body, "Collar", Meshes.Cylinder(0.05f, 0.015f, 14, 1f), gold, 0.345f);
            var head = P(body, "Head", Meshes.Blob(0.05f, 14, 21), jade, 0.4f);
            head.localScale = new Vector3(1f, 1.05f, 1.1f);
            foreach (var sx in new[] { -1f, 1f })
            {
                var ear = P(body, "Ear", Meshes.Pyramid(0.03f, 0.045f), jade, 0.43f);
                ear.localPosition = new Vector3(sx * 0.038f, 0.43f, -0.01f); ear.localRotation = Quaternion.Euler(0f, 0f, -sx * 18f);
            }
            for (int i = -2; i <= 2; i++)
            {
                var f = P(body, "Feather", Meshes.BevelBox(0.016f, 0.12f, 0.01f, 0.004f, 1f), gold, 0.41f);
                f.localPosition = new Vector3(0f, 0.41f, -0.04f); f.localRotation = Quaternion.Euler(-12f, 0f, i * 20f);
            }
            var shield = P(body, "Shield", Meshes.Cylinder(0.055f, 0.014f, 18, 1f), gold, 0.25f);
            shield.localPosition = new Vector3(-0.085f, 0.26f, 0.03f); shield.localRotation = Quaternion.Euler(0f, 0f, 90f);
            var boss = P(body, "ShieldBoss", Meshes.Cylinder(0.032f, 0.018f, 14, 1f), jade, 0.25f);
            boss.localPosition = new Vector3(-0.095f, 0.26f, 0.03f); boss.localRotation = Quaternion.Euler(0f, 0f, 90f);
            var spear = P(body, "Spear", Meshes.Cylinder(0.008f, 0.5f, 6, 1f), gold, 0.06f);
            spear.localPosition = new Vector3(0.09f, 0.06f, 0.02f);
            var tip = P(body, "SpearTip", Meshes.Pyramid(0.03f, 0.06f), jade, 0.56f);
            tip.localPosition = new Vector3(0.09f, 0.55f, 0.02f);
            return token;
        }

        static Transform P(Transform parent, string name, Mesh mesh, Material mat, float y)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            go.transform.localPosition = new Vector3(0f, y, 0f);
            return go.transform;
        }
    }
}
