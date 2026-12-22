namespace UnityEngine { public struct Vector2Int { public int x, y; public Vector2Int(int x, int y) { this.x = x; this.y = y; }
 public static Vector2Int zero { get { return new Vector2Int(0,0); } } public static Vector2Int one { get { return new Vector2Int(1,1); } }
 public static Vector2Int up { get { return new Vector2Int(0,1); } } public static Vector2Int down { get { return new Vector2Int(0,-1); } }
 public static Vector2Int left { get { return new Vector2Int(-1,0); } } public static Vector2Int right { get { return new Vector2Int(1,0); } }
 public static Vector2Int operator +(Vector2Int a, Vector2Int b) { return new Vector2Int(a.x+b.x,a.y+b.y); }
 public static Vector2Int operator -(Vector2Int a, Vector2Int b) { return new Vector2Int(a.x-b.x,a.y-b.y); }
 public static Vector2Int operator *(Vector2Int a, int k) { return new Vector2Int(a.x*k,a.y*k); }
 public static bool operator ==(Vector2Int a, Vector2Int b) { return a.x==b.x&&a.y==b.y; } public static bool operator !=(Vector2Int a, Vector2Int b) { return !(a==b); }
 public override bool Equals(object o) { return o is Vector2Int && (Vector2Int)o==this; } public override int GetHashCode() { return x*7919+y; }
 public int sqrMagnitude { get { return x*x+y*y; } } public float magnitude { get { return (float)System.Math.Sqrt(x*x+y*y); } }
 public static implicit operator Vector2(Vector2Int v) { return new Vector2(v.x, v.y); }
 public static int Distance(Vector2Int a, Vector2Int b) { return (int)System.Math.Sqrt((a.x-b.x)*(a.x-b.x)+(a.y-b.y)*(a.y-b.y)); } } }
