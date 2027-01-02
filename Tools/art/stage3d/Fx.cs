// Runs the battle stage's own effects (StageFx) on a script and writes every frame's quads. Used by fx.py.
using System; using System.IO; using System.Globalization; using System.Reflection; using UnityEngine; using Aetherweave;
static class FxDump {
  static float F(string s) { return float.Parse(s, CultureInfo.InvariantCulture); }
  static Vector3 V(string s) { var p = s.Split(','); return new Vector3(F(p[0]), F(p[1]), F(p[2])); }
  // "time charge Emblem Element feet h seconds", "time finisher Element h feet;feet left|right", "time volley from h feet;feet", "time bless Emblem Element h feet;feet"
  static System.Collections.Generic.List<Vector3> Vs(string s) { var l = new System.Collections.Generic.List<Vector3>(); foreach (var q in s.Split(';')) l.Add(V(q)); return l; }
  static bool Ultimate(StageFx fx, string[] s) { Func<string, Element> E = x => (Element)Enum.Parse(typeof(Element), x); Func<string, Emblem> M = x => (Emblem)Enum.Parse(typeof(Emblem), x);
    switch (s[1]) { case "charge": fx.Charge(V(s[4]), F(s[5]), M(s[2]), E(s[3]), F(s[6])); return true; case "finisher": fx.Finisher(Vs(s[4]), F(s[3]), E(s[2]), s[5] != "left"); return true; case "gather": fx.Gather(V(s[3]), F(s[4]), E(s[2])); return true; case "skillhit": fx.SkillHit(V(s[3]), V(s[4]), F(s[5]), E(s[2]), s[6] == "big", s.Length < 8 || s[7] != "left"); return true; case "help": fx.SkillHelp(V(s[3]), F(s[4]), E(s[2])); return true; case "arrive": fx.Arrive(V(s[3]), F(s[4]), E(s[2])); return true; case "arriveA": fx.ArriveA(V(s[3]), F(s[4]), E(s[2])); return true; case "readyA": fx.ReadyA(V(s[3]), F(s[4]), E(s[2])); return true; case "arriveB": fx.ArriveB(V(s[3]), F(s[4]), E(s[2])); return true; case "readyB": fx.ReadyB(V(s[3]), F(s[4]), E(s[2])); return true; case "arriveC": fx.ArriveC(V(s[3]), F(s[4]), E(s[2])); return true; case "readyC": fx.ReadyC(V(s[3]), F(s[4]), E(s[2])); return true; case "warn": fx.Warn(V(s[2]), F(s[3]), Vs(s[4]), F(s[5])); return true; case "fall": fx.Fall(V(s[3]), F(s[4]), E(s[2])); return true;
      case "volley": fx.Volley(V(s[2]), Vs(s[4]), F(s[3])); return true; case "bless": fx.Blessing(Vs(s[5]), F(s[4]), M(s[2]), E(s[3])); return true; } return false; }
  // "time wear who feet height(minus: an enemy) shield,burn2,..." and "time healed|shieldup|shieldbreak|up|down|lit|poisoned|stunned|sealed|warded who"
  static bool Status(StageFx fx, string[] s, System.Collections.Generic.Dictionary<string, Aura> w, System.Collections.Generic.Dictionary<string, Vector3> at, System.Collections.Generic.Dictionary<string, float> hs) {
    if (s[1] == "wear") { Aura q; if (!w.TryGetValue(s[2], out q)) w[s[2]] = q = new Aura(); at[s[2]] = V(s[3]); hs[s[2]] = F(s[4]); var l = s.Length > 5 ? s[5].Split(',') : new string[0]; Func<string, bool> h = x => Array.IndexOf(l, x) >= 0;
      q.shield = h("shield"); q.ward = h("ward"); q.seal = h("seal"); q.stun = h("stun"); q.poison = h("poison"); q.up = h("up"); q.down = h("down"); q.regrow = h("regrow"); q.taunt = h("taunt"); q.counter = h("counter"); q.kiss = h("kiss"); q.mark = h("mark"); q.thorns = h("thorns"); q.rage = h("rage"); if (s.Length > 6) { var t = V(s[6] + ",0"); q.head = new Vector2(t.x, t.y); } q.burn = h("burn3") ? 3 : h("burn2") ? 2 : h("burn") ? 1 : 0; return true; }
    if (!at.ContainsKey(s[2])) return false; var f = at[s[2]]; float g = Mathf.Abs(hs[s[2]]);
    switch (s[1]) { case "healed": fx.Healed(f, g); return true; case "shieldup": fx.ShieldUp(f, g); return true; case "shieldbreak": fx.ShieldBreak(f, g); return true; case "up": fx.Raised(f, g, true); return true; case "down": fx.Raised(f, g, false); return true;
      case "lit": fx.Lit(f, g); return true; case "challenge": fx.Challenge(f, g); return true; case "poised": fx.Poised(f, g); return true; case "kissed": fx.Kissed(f, g); return true; case "marked": fx.Marked(f, g); return true; case "thorned": fx.Thorned(f, g); return true; case "enrage": fx.Enrage(f, g); return true; case "poisoned": fx.Poisoned(f, g); return true; case "stunned": fx.Stunned(f, g); return true; case "sealed": fx.Sealed(f, g); return true; case "warded": fx.Warded(f, g, Mathf.Sign(hs[s[2]])); return true; } return false; }
  // FxDump out.bin eye frames  then "time kind args" ...   at 60 frames a second
  static void Main(string[] a) {
    var fx = new StageFx(new GameObject("world").transform, null); var cam = new GameObject("cam").AddComponent<Camera>(); cam.transform.position = V(a[1]); int n = int.Parse(a[2]); var done = new bool[a.Length]; var worn = new System.Collections.Generic.Dictionary<string, Aura>(); var at = new System.Collections.Generic.Dictionary<string, Vector3>(); var hs = new System.Collections.Generic.Dictionary<string, float>();
    var bs = (Array)typeof(StageFx).GetField("batches", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(fx);
    using (var w = new BinaryWriter(File.Create(a[0]))) for (int f = 0; f < n; f++) {
      for (int i = 3; i < a.Length; i++) { var s = a[i].Split(' '); if (done[i] || f / 60f + 1e-4f < F(s[0])) continue; done[i] = true; if (Ultimate(fx, s)) continue; if (Status(fx, s, worn, at, hs)) continue; var e = (Element)Enum.Parse(typeof(Element), s[2]);
        if (s[1] == "bolt") fx.Bolt(V(s[3]), V(s[4]), e, F(s[5])); else if (s[1] == "hit") fx.Impact(V(s[3]), V(s[4]), e, s[5] == "big", s.Length < 7 || s[6] != "left"); else if (s[1] == "swing") fx.Swing(V(s[3]), true, ElementInfo.Color(e), s[4] == "big"); else if (s[1] == "dust") fx.Dust(V(s[3]), F(s[4]), false); }
      foreach (var q in worn) fx.Wear(q.Value, at[q.Key], Mathf.Abs(hs[q.Key]), Mathf.Sign(hs[q.Key]), 1f / 60f);
      fx.Tick(1f / 60f, cam);
      foreach (int b in new[] { 5, 0, 1, 2, 6, 4, 3 }) { var bt = bs.GetValue(b); var t = bt.GetType(); int u = (int)t.GetField("used").GetValue(bt); var v = (Vector3[])t.GetField("verts").GetValue(bt); var c = (Color[])t.GetField("cols").GetValue(bt); var q = (Vector2[])t.GetField("uvs").GetValue(bt);
        w.Write(b); w.Write(u); for (int i = 0; i < u * 4; i++) { w.Write(v[i].x); w.Write(v[i].y); w.Write(v[i].z); w.Write(q[i].x); w.Write(q[i].y); w.Write(c[i].r); w.Write(c[i].g); w.Write(c[i].b); w.Write(c[i].a); } }
    }
  }
}
