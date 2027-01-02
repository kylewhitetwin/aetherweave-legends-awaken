// Writes every enemy puppet's points for each frame of an action, from the game's own code. Used by puppets.py.
using System; using System.IO; using UnityEngine; using Aetherweave;
static class PuppetDump {
  static void Main(string[] a) {
    int fps = 30; var n = (EnemyPuppet.Grid + 1) * (EnemyPuppet.Grid + 1); var v = new Vector2[n]; var uv = new Vector2[n];
    foreach (var id in EnemyPuppet.Ids) using (var w = new BinaryWriter(File.Create(a[0] + "/" + id + ".bin"))) {
      var pup = EnemyPuppet.For(id); var tex = new Texture2D(1024, 1024); var set = ChibiSet.OnePicture(id, tex, 1024f, pup.feet * 102.4f); var act = new ChibiActor(set);
      act.ranged = id == "ironshod_crossbow" || id == "ironshod_surgeon" || id == "weeping_mask";
      foreach (var step in new[] { ":0.7", "attack:1.15", "hurt:0.9", "guard:0.95", "skill:1.7", "downed:0.7" }) {
        var k = step.Split(':'); if (k[0] != "") act.Play(k[0]); int f = (int)(float.Parse(k[1], System.Globalization.CultureInfo.InvariantCulture) * fps);
        for (int i = 0; i < f; i++) { var c = act.Step(1f / fps); pup.Build(act, c, 1024f, v, uv); w.Write((byte)(k[0] == "" ? 'i' : k[0][0])); w.Write(c.flash); foreach (var p in v) { w.Write(p.x); w.Write(p.y); } }
      }
    }
  }
}
