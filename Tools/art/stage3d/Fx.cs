// Runs the battle stage's own effects (StageFx) on a script and writes every frame's quads. Used by fx.py.
using System; using System.IO; using System.Globalization; using System.Reflection; using UnityEngine; using Aetherweave;
static class FxDump {
  static float F(string s) { return float.Parse(s, CultureInfo.InvariantCulture); }
  static Vector3 V(string s) { var p = s.Split(','); return new Vector3(F(p[0]), F(p[1]), F(p[2])); }
  // FxDump out.bin eye frames  then "time kind args" ...   at 60 frames a second
  static void Main(string[] a) {
    var fx = new StageFx(new GameObject("world").transform, null); var cam = new GameObject("cam").AddComponent<Camera>(); cam.transform.position = V(a[1]); int n = int.Parse(a[2]); var done = new bool[a.Length];
    var bs = (Array)typeof(StageFx).GetField("batches", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(fx);
    using (var w = new BinaryWriter(File.Create(a[0]))) for (int f = 0; f < n; f++) {
      for (int i = 3; i < a.Length; i++) { var s = a[i].Split(' '); if (done[i] || f / 60f + 1e-4f < F(s[0])) continue; done[i] = true; var e = (Element)Enum.Parse(typeof(Element), s[2]);
        if (s[1] == "bolt") fx.Bolt(V(s[3]), V(s[4]), e, F(s[5])); else if (s[1] == "hit") fx.Impact(V(s[3]), V(s[4]), e, s[5] == "big", s.Length < 7 || s[6] != "left"); else if (s[1] == "swing") fx.Swing(V(s[3]), true, ElementInfo.Color(e), s[4] == "big"); else if (s[1] == "dust") fx.Dust(V(s[3]), F(s[4]), false); }
      fx.Tick(1f / 60f, cam);
      foreach (int b in new[] { 0, 1, 2, 4, 3 }) { var bt = bs.GetValue(b); var t = bt.GetType(); int u = (int)t.GetField("used").GetValue(bt); var v = (Vector3[])t.GetField("verts").GetValue(bt); var c = (Color[])t.GetField("cols").GetValue(bt); var q = (Vector2[])t.GetField("uvs").GetValue(bt);
        w.Write(b); w.Write(u); for (int i = 0; i < u * 4; i++) { w.Write(v[i].x); w.Write(v[i].y); w.Write(v[i].z); w.Write(q[i].x); w.Write(q[i].y); w.Write(c[i].r); w.Write(c[i].g); w.Write(c[i].b); w.Write(c[i].a); } }
    }
  }
}
