using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>Owner, 21 Dec: the Fire Emblem-style tactics prototype (Campaign > "Tactics (Beta)"). One map, Rout the enemy,
    /// player phase then enemy phase. Each hero moves once and acts once (Attack, Skill, Ultimate or Wait). Elements are the
    /// weapon triangle, allies standing next to each other support one another, ivy gives cover, pools slow, ruins block.
    /// A hero who falls retreats (no permadeath). Pure rules: the screen (TacticsScreen) only draws and asks.</summary>
    public enum TTile { Floor, Ivy, Pool, Ruin }

    public enum TAction { Attack, Skill, Ultimate, Wait }

    public class TUnit
    {
        public BattleUnit u;
        public int x, y;
        public int move, minRange = 1, maxRange = 1;
        public bool moved, acted;
        public int skillWait;           // turns until the skill is ready again (0 = ready)
        public int startX, startY;      // where it stood at the start of this move (to undo a move)
        public bool IsHero { get { return u.isHero; } }
        public bool Down { get { return u.dead; } }
        public bool Done { get { return acted; } }
        public string Name { get { return u.name; } }
    }

    /// <summary>What an action would do, shown before the player confirms.</summary>
    public class TForecast
    {
        public int damage, counter, heal, shield;
        public bool weak, resisted, kills, counterKills, canCounter, helps;
        public float supportBonus;
        public readonly List<TUnit> hits = new List<TUnit>();
    }

    public class TEvent
    {
        public enum Kind { Move, Hit, Counter, Heal, Shield, Buff, Down, Phase, Ultimate, Skill }
        public Kind kind;
        public TUnit source, target;
        public int amount, fromX, fromY;
        public bool crit, weak;
        public string text;
        public List<Vector2Int> path;
    }

    public class TacticsBoard
    {
        public const int W = 12, H = 10;
        public readonly TTile[,] tiles = new TTile[W, H];
        public readonly List<TUnit> units = new List<TUnit>();
        public readonly BattleConfig cfg;
        public int round = 1;
        public bool playerPhase = true, over, won;
        readonly System.Random rng;

        public TacticsBoard(BattleConfig cfg, int seed) { this.cfg = cfg; rng = new System.Random(seed); }

        // ---------- the map ----------

        /// <summary>The Shattered Arches: broken arch ruins across the middle with gaps to fight through, ivy patches
        /// for cover, two still pools. Heroes start in the south rows (y 0-1), monsters in the north (y 7-9).</summary>
        public void LayoutArches()
        {
            string[] rows =
            {
                // y = 9 (north) down to y = 0 (south); . floor, v ivy, ~ pool, # ruin
                "..v.......v.",
                ".....v......",
                "#..~~......#",
                "#..~~..v.#..",
                "..##..##..##",
                "v..........v",
                "...#.v..#...",
                "..v....~~...",
                "...........v",
                "v.....v.....",
            };
            for (int r = 0; r < H; r++)
            {
                int y = H - 1 - r;
                for (int x = 0; x < W; x++)
                {
                    char c = rows[r][x];
                    tiles[x, y] = c == 'v' ? TTile.Ivy : c == '~' ? TTile.Pool : c == '#' ? TTile.Ruin : TTile.Floor;
                }
            }
        }

        public bool In(int x, int y) { return x >= 0 && y >= 0 && x < W && y < H; }
        public bool Passable(int x, int y) { return In(x, y) && tiles[x, y] != TTile.Ruin; }
        public static int Cost(TTile t) { return t == TTile.Pool ? 3 : t == TTile.Ivy ? 2 : 1; }
        public static string TileName(TTile t) { return t == TTile.Ivy ? "Ivy: cover, 20% less damage" : t == TTile.Pool ? "Pool: slow to cross" : t == TTile.Ruin ? "Ruins" : "Floor"; }

        public TUnit At(int x, int y) { foreach (var t in units) if (!t.Down && t.x == x && t.y == y) return t; return null; }
        public static int Dist(int ax, int ay, int bx, int by) { return Mathf.Abs(ax - bx) + Mathf.Abs(ay - by); }

        // ---------- units ----------

        public TUnit Add(BattleUnit u, int x, int y)
        {
            var t = new TUnit { u = u, x = x, y = y, startX = x, startY = y };
            if (u.isHero)
            {
                switch (u.cls)
                {
                    case Role.Tank: t.move = 4; break;
                    case Role.Healer: case Role.Afflictor: case Role.Controller: t.move = 4; break;
                    default: t.move = 5; break;
                }
                bool melee = u.cls == Role.DPS || u.cls == Role.Tank || u.cls == Role.Vanguard;
                t.minRange = 1; t.maxRange = melee ? 1 : 2;
            }
            else
            {
                t.move = u.isBoss ? 3 : 4;
                t.minRange = 1; t.maxRange = u.backRow ? 2 : 1;
            }
            u.energy = Mathf.Max(u.energy, 0f);
            units.Add(t);
            return t;
        }

        public IEnumerable<TUnit> Side(bool heroes) { foreach (var t in units) if (!t.Down && t.IsHero == heroes) yield return t; }

        // ---------- movement ----------

        static readonly int[] DX = { 1, -1, 0, 0 }, DY = { 0, 0, 1, -1 };

        /// <summary>Every tile the unit can stop on this turn, with the cost to get there. Allies can be walked through,
        /// foes can't; you can't stop on an occupied tile (except where you stand).</summary>
        public Dictionary<Vector2Int, int> Reach(TUnit t)
        {
            var cost = new Dictionary<Vector2Int, int>();
            var open = new List<Vector2Int> { new Vector2Int(t.x, t.y) };
            cost[open[0]] = 0;
            while (open.Count > 0)
            {
                // cheapest first (the map is tiny, a list is fine)
                int bi = 0; for (int i = 1; i < open.Count; i++) if (cost[open[i]] < cost[open[bi]]) bi = i;
                var p = open[bi]; open.RemoveAt(bi);
                for (int d = 0; d < 4; d++)
                {
                    int nx = p.x + DX[d], ny = p.y + DY[d];
                    if (!Passable(nx, ny)) continue;
                    var o = At(nx, ny);
                    if (o != null && o.IsHero != t.IsHero) continue;   // foes block
                    int c = cost[p] + Cost(tiles[nx, ny]);
                    if (c > t.move) continue;
                    var q = new Vector2Int(nx, ny);
                    int old;
                    if (cost.TryGetValue(q, out old) && old <= c) continue;
                    cost[q] = c; open.Add(q);
                }
            }
            var stops = new Dictionary<Vector2Int, int>();
            foreach (var kv in cost)
            {
                var o = At(kv.Key.x, kv.Key.y);
                if (o == null || o == t) stops[kv.Key] = kv.Value;
            }
            return stops;
        }

        /// <summary>The path a unit walks to a tile it can reach (start excluded), for the move animation.</summary>
        public List<Vector2Int> PathTo(TUnit t, int tx, int ty)
        {
            var prev = new Dictionary<Vector2Int, Vector2Int>();
            var cost = new Dictionary<Vector2Int, int>();
            var s = new Vector2Int(t.x, t.y); var goal = new Vector2Int(tx, ty);
            var open = new List<Vector2Int> { s }; cost[s] = 0;
            while (open.Count > 0)
            {
                int bi = 0; for (int i = 1; i < open.Count; i++) if (cost[open[i]] < cost[open[bi]]) bi = i;
                var p = open[bi]; open.RemoveAt(bi);
                if (p == goal) break;
                for (int d = 0; d < 4; d++)
                {
                    int nx = p.x + DX[d], ny = p.y + DY[d];
                    if (!Passable(nx, ny)) continue;
                    var o = At(nx, ny);
                    if (o != null && o.IsHero != t.IsHero) continue;
                    int c = cost[p] + Cost(tiles[nx, ny]);
                    var q = new Vector2Int(nx, ny);
                    int old;
                    if (cost.TryGetValue(q, out old) && old <= c) continue;
                    cost[q] = c; prev[q] = p; open.Add(q);
                }
            }
            var path = new List<Vector2Int>();
            if (!prev.ContainsKey(goal)) return path;
            for (var p = goal; p != s; p = prev[p]) path.Insert(0, p);
            return path;
        }

        /// <summary>Distance by walking (ignoring units), for the enemy's approach.</summary>
        int[,] WalkField(int gx, int gy)
        {
            var f = new int[W, H];
            for (int x = 0; x < W; x++) for (int y = 0; y < H; y++) f[x, y] = 9999;
            var open = new List<Vector2Int> { new Vector2Int(gx, gy) }; f[gx, gy] = 0;
            while (open.Count > 0)
            {
                int bi = 0; for (int i = 1; i < open.Count; i++) if (f[open[i].x, open[i].y] < f[open[bi].x, open[bi].y]) bi = i;
                var p = open[bi]; open.RemoveAt(bi);
                for (int d = 0; d < 4; d++)
                {
                    int nx = p.x + DX[d], ny = p.y + DY[d];
                    if (!Passable(nx, ny)) continue;
                    int c = f[p.x, p.y] + Cost(tiles[nx, ny]);
                    if (c < f[nx, ny]) { f[nx, ny] = c; open.Add(new Vector2Int(nx, ny)); }
                }
            }
            return f;
        }

        public void MoveTo(TUnit t, int x, int y)
        {
            t.startX = t.x; t.startY = t.y;
            t.x = x; t.y = y; t.moved = true;
        }

        /// <summary>Takes back a move the unit hasn't acted after.</summary>
        public void UndoMove(TUnit t)
        {
            if (t.acted || !t.moved) return;
            t.x = t.startX; t.y = t.startY; t.moved = false;
        }

        // ---------- what an action reaches ----------

        public bool InRange(TUnit a, int fx, int fy, TUnit target, int minR, int maxR)
        {
            int d = Dist(fx, fy, target.x, target.y);
            return d >= minR && d <= maxR;
        }

        public SkillType SkillOf(TUnit t) { return t.u.hero != null ? t.u.hero.skill.type : SkillType.Strike; }

        /// <summary>Heal, Guard, Rally and Inspire help allies; every other skill hits a foe.</summary>
        public static bool SkillHelps(SkillType s) { return s == SkillType.Heal || s == SkillType.Guard || s == SkillType.Rally || s == SkillType.Inspire; }

        public bool UltimateHelps(TUnit t)
        {
            if (t.u.hero == null) return false;
            var k = t.u.hero.ultimate.type;
            return k == UltimateType.Sanctuary || k == UltimateType.Bulwark || k == UltimateType.Anthem;
        }

        public void Ranges(TUnit t, TAction a, out int minR, out int maxR)
        {
            minR = t.minRange; maxR = t.maxRange;
            if (a == TAction.Skill)
            {
                var s = SkillOf(t);
                if (SkillHelps(s)) { minR = s == SkillType.Heal ? 1 : 0; maxR = s == SkillType.Heal ? 2 : 1; }
                else if (s == SkillType.Pounce) { minR = 1; maxR = t.maxRange + 1; }
            }
            else if (a == TAction.Ultimate) { if (UltimateHelps(t)) { minR = 0; maxR = 0; } else { minR = 1; maxR = Mathf.Max(2, t.maxRange); } }
        }

        public bool CanUse(TUnit t, TAction a)
        {
            if (t.acted || t.Down) return false;
            if (a == TAction.Skill) return t.IsHero && t.skillWait <= 0;
            if (a == TAction.Ultimate) return t.IsHero && t.u.energy >= cfg.ultimateCost;
            return true;
        }

        /// <summary>Who the action can be aimed at from (fx, fy).</summary>
        public List<TUnit> Targets(TUnit t, TAction a, int fx, int fy)
        {
            var list = new List<TUnit>();
            if (a == TAction.Wait) return list;
            int minR, maxR; Ranges(t, a, out minR, out maxR);
            bool helps = a == TAction.Skill ? SkillHelps(SkillOf(t)) : a == TAction.Ultimate && UltimateHelps(t);
            foreach (var o in units)
            {
                if (o.Down) continue;
                if (helps ? o.IsHero != t.IsHero : o.IsHero == t.IsHero) continue;
                int d = o == t ? 0 : Dist(fx, fy, o.x, o.y);
                if (d >= minR && d <= maxR) list.Add(o);
            }
            return list;
        }

        // ---------- the numbers ----------

        /// <summary>Allies standing next to a unit (supports), at most 2 counted.</summary>
        public int Supports(TUnit t, int x, int y)
        {
            int n = 0;
            foreach (var o in units) if (!o.Down && o != t && o.IsHero == t.IsHero && Dist(x, y, o.x, o.y) == 1) n++;
            return Mathf.Min(2, n);
        }
        public const float SupportStep = 0.1f, IvyCover = 0.2f;

        float ElementMul(TUnit a, TUnit d)
        {
            if (ElementInfo.Beats(a.u.element, d.u.element)) return cfg.advantageMultiplier;
            if (ElementInfo.Beats(d.u.element, a.u.element)) return cfg.disadvantageMultiplier;
            return 1f;
        }

        float Power(TUnit a, TAction act)
        {
            if (act == TAction.Attack) return a.u.isHero ? a.u.atkMul : 1f;
            if (act == TAction.Skill)
            {
                switch (SkillOf(a))
                {
                    case SkillType.Strike: case SkillType.Pounce: case SkillType.Riposte: case SkillType.Trick: return 1.6f * a.u.skillMul;
                    case SkillType.Blast: return 1.1f * a.u.skillMul;
                    default: return 1.25f * a.u.skillMul;
                }
            }
            return 2.6f * (a.u.isHero ? a.u.ultMul : 1f);
        }

        /// <summary>Expected damage (no crit, no spread) of a on d, with a standing at (ax, ay).</summary>
        public int Damage(TUnit a, TUnit d, TAction act, int ax, int ay)
        {
            float k = cfg.defenseConstant;
            float dmg = a.u.Stat(StatKind.ATK) * Power(a, act) * k / (k + d.u.Stat(StatKind.DEF)) * ElementMul(a, d);
            dmg *= 1f + SupportStep * Supports(a, ax, ay);
            dmg *= 1f - SupportStep * Supports(d, d.x, d.y);
            if (tiles[d.x, d.y] == TTile.Ivy) dmg *= 1f - IvyCover;
            return Mathf.Max(1, Mathf.RoundToInt(dmg));
        }

        public TForecast Forecast(TUnit a, TAction act, TUnit target, int ax, int ay)
        {
            var f = new TForecast();
            if (target == null) return f;
            bool helps = act == TAction.Skill ? SkillHelps(SkillOf(a)) : act == TAction.Ultimate && UltimateHelps(a);
            f.helps = helps;
            if (helps)
            {
                var s = act == TAction.Skill ? SkillOf(a) : SkillType.Heal;
                if (act == TAction.Ultimate)
                {
                    var k = a.u.hero.ultimate.type;
                    s = k == UltimateType.Bulwark ? SkillType.Guard : k == UltimateType.Anthem ? SkillType.Rally : SkillType.Heal;
                }
                if (s == SkillType.Heal) f.heal = Mathf.RoundToInt(target.u.maxHp * (act == TAction.Ultimate ? 0.4f : 0.35f) * (1f + a.u.healing));
                else if (s == SkillType.Guard) f.shield = Mathf.RoundToInt(target.u.maxHp * 0.25f);
                f.supportBonus = s == SkillType.Rally || s == SkillType.Inspire ? 0.2f : 0f;
                foreach (var o in HelpArea(a, act, target)) f.hits.Add(o);
                return f;
            }
            f.damage = Damage(a, target, act, ax, ay);
            f.weak = ElementInfo.Beats(a.u.element, target.u.element);
            f.resisted = ElementInfo.Beats(target.u.element, a.u.element);
            f.kills = f.damage >= target.u.hp + target.u.shield;
            f.hits.Add(target);
            if (act == TAction.Skill && SkillOf(a) == SkillType.Blast)
                foreach (var o in units) if (!o.Down && o != target && o.IsHero == target.IsHero && Dist(o.x, o.y, target.x, target.y) == 1) f.hits.Add(o);
            // Fire Emblem's counter: a plain Attack is answered if the defender survives and can reach back
            if (act == TAction.Attack && !f.kills)
            {
                int d = Dist(ax, ay, target.x, target.y);
                f.canCounter = d >= target.minRange && d <= target.maxRange;
                if (f.canCounter)
                {
                    f.counter = Damage(target, a, TAction.Attack, target.x, target.y);
                    f.counterKills = f.counter >= a.u.hp + a.u.shield;
                }
            }
            return f;
        }

        /// <summary>Who a helping skill or Ultimate reaches: the target, or (Rally, Inspire, and support Ultimates) every ally within 2.</summary>
        List<TUnit> HelpArea(TUnit a, TAction act, TUnit target)
        {
            var list = new List<TUnit>();
            bool area = act == TAction.Ultimate || SkillOf(a) == SkillType.Rally || SkillOf(a) == SkillType.Inspire;
            if (!area) { list.Add(target); return list; }
            foreach (var o in units) if (!o.Down && o.IsHero == a.IsHero && Dist(o.x, o.y, a.x, a.y) <= 2) list.Add(o);
            return list;
        }

        // ---------- doing it ----------

        public List<TEvent> Act(TUnit a, TAction act, TUnit target)
        {
            var ev = new List<TEvent>();
            if (!CanUse(a, act)) return ev;
            if (act == TAction.Wait) { a.acted = true; return ev; }
            var f = Forecast(a, act, target, a.x, a.y);
            if (act == TAction.Ultimate) { a.u.energy = 0f; ev.Add(new TEvent { kind = TEvent.Kind.Ultimate, source = a, target = target, text = a.u.hero != null ? a.u.hero.ultimate.name : "Ultimate" }); }
            if (act == TAction.Skill)
            {
                a.skillWait = Mathf.Max(1, a.u.hero != null && a.u.hero.skill.cooldown > 0 ? a.u.hero.skill.cooldown : cfg.strikeCooldown) + 1;
                a.u.energy = Mathf.Min(cfg.ultimateCost, a.u.energy + cfg.energyOnSkill);
                ev.Add(new TEvent { kind = TEvent.Kind.Skill, source = a, target = target, text = a.u.hero != null ? a.u.hero.skill.name : "Skill" });
            }
            if (f.helps)
            {
                foreach (var o in f.hits)
                {
                    if (f.heal > 0)
                    {
                        int h = Mathf.Min(Mathf.RoundToInt(o.u.maxHp * (act == TAction.Ultimate ? 0.4f : 0.35f) * (1f + a.u.healing)), Mathf.RoundToInt(o.u.maxHp - o.u.hp));
                        o.u.hp += h; ev.Add(new TEvent { kind = TEvent.Kind.Heal, source = a, target = o, amount = h });
                    }
                    if (f.shield > 0)
                    {
                        int s = Mathf.RoundToInt(o.u.maxHp * 0.25f);
                        o.u.shield = Mathf.Min(o.u.maxHp * 0.5f, o.u.shield + s); ev.Add(new TEvent { kind = TEvent.Kind.Shield, source = a, target = o, amount = s });
                    }
                    if (f.supportBonus > 0)
                    {
                        o.u.buffs.Add(new StatusEffect { stat = StatKind.ATK, value = f.supportBonus, turns = 2 });
                        ev.Add(new TEvent { kind = TEvent.Kind.Buff, source = a, target = o, amount = 20, text = "ATK" });
                    }
                }
                a.acted = true;
                return ev;
            }
            foreach (var o in f.hits)
            {
                int dmg = Hit(a, o, act, ev, o == target ? 1f : 0.6f);
                if (o == target && act == TAction.Skill) Hex(a, o, ev);
                if (dmg > 0 && o.Down) ev.Add(new TEvent { kind = TEvent.Kind.Down, source = a, target = o });
            }
            if (act == TAction.Attack) a.u.energy = Mathf.Min(cfg.ultimateCost, a.u.energy + cfg.energyOnAttack);
            // the counter
            if (act == TAction.Attack && !target.Down && !a.Down)
            {
                int d = Dist(a.x, a.y, target.x, target.y);
                if (d >= target.minRange && d <= target.maxRange)
                {
                    Hit(target, a, TAction.Attack, ev, 1f, true);
                    if (a.Down) ev.Add(new TEvent { kind = TEvent.Kind.Down, source = target, target = a });
                }
            }
            a.acted = true;
            CheckEnd();
            return ev;
        }

        int Hit(TUnit a, TUnit d, TAction act, List<TEvent> ev, float scale, bool counter = false)
        {
            float dmg = Damage(a, d, act, a.x, a.y) * scale;
            bool crit = rng.NextDouble() < cfg.critChance + a.u.critRate;
            if (crit) dmg *= cfg.critMultiplier + a.u.critDamage;
            dmg *= 1f + ((float)rng.NextDouble() * 2f - 1f) * cfg.damageVariance;
            int n = Mathf.Max(1, Mathf.RoundToInt(dmg));
            float left = n;
            if (d.u.shield > 0) { float s = Mathf.Min(d.u.shield, left); d.u.shield -= s; left -= s; }
            d.u.hp = Mathf.Max(0f, d.u.hp - left);
            d.u.energy = Mathf.Min(cfg.ultimateCost, d.u.energy + cfg.energyWhenHit);
            if (d.u.hp <= 0f) d.u.dead = true;
            ev.Add(new TEvent { kind = counter ? TEvent.Kind.Counter : TEvent.Kind.Hit, source = a, target = d, amount = n, crit = crit, weak = ElementInfo.Beats(a.u.element, d.u.element) });
            return n;
        }

        /// <summary>The lasting part of an offensive skill: Hex/Hinder lower DEF, Venom/Shock/Trick lower ATK, for 2 turns.</summary>
        void Hex(TUnit a, TUnit d, List<TEvent> ev)
        {
            if (d.Down) return;
            var s = SkillOf(a);
            StatKind k; float v;
            if (s == SkillType.Hex || s == SkillType.Hinder) { k = StatKind.DEF; v = -0.2f; }
            else if (s == SkillType.Venom || s == SkillType.Shock || s == SkillType.Trick) { k = StatKind.ATK; v = -0.15f; }
            else return;
            d.u.buffs.Add(new StatusEffect { stat = k, value = v, turns = 2 });
            ev.Add(new TEvent { kind = TEvent.Kind.Buff, source = a, target = d, amount = Mathf.RoundToInt(v * 100), text = k == StatKind.DEF ? "DEF" : "ATK" });
        }

        void CheckEnd()
        {
            bool heroes = false, foes = false;
            foreach (var t in units) if (!t.Down) { if (t.IsHero) heroes = true; else foes = true; }
            if (!foes) { over = true; won = true; }
            else if (!heroes) { over = true; won = false; }
        }

        public bool PhaseDone(bool heroes) { foreach (var t in Side(heroes)) if (!t.acted) return false; return true; }

        /// <summary>Hands the turn to the other side: their units are fresh, skill waits and buffs tick down.</summary>
        public List<TEvent> EndPhase()
        {
            var ev = new List<TEvent>();
            CheckEnd();
            if (over) return ev;
            playerPhase = !playerPhase;
            if (playerPhase) round++;
            foreach (var t in Side(playerPhase))
            {
                t.moved = false; t.acted = false; t.startX = t.x; t.startY = t.y;
                if (t.skillWait > 0) t.skillWait--;
                for (int i = t.u.buffs.Count - 1; i >= 0; i--) if (--t.u.buffs[i].turns <= 0) t.u.buffs.RemoveAt(i);
            }
            ev.Add(new TEvent { kind = TEvent.Kind.Phase, text = playerPhase ? "Player Phase" : "Enemy Phase", amount = round });
            return ev;
        }

        // ---------- the enemy (and auto) ----------

        /// <summary>Plays one unit's whole turn for the AI: the best attack it can reach this turn (damage, a kill, the
        /// weapon triangle, minus the counter it takes), else walk toward the nearest foe. A boss holds its ground until a
        /// foe comes within reach of a step.</summary>
        public List<TEvent> AutoTurn(TUnit t)
        {
            var ev = new List<TEvent>();
            if (t.Down || t.acted) return ev;
            var reach = Reach(t);
            TUnit bestT = null; Vector2Int bestP = new Vector2Int(t.x, t.y); float best = float.MinValue; TAction bestA = TAction.Attack;
            var acts = new List<TAction> { TAction.Attack };
            if (CanUse(t, TAction.Ultimate)) acts.Add(TAction.Ultimate);
            if (CanUse(t, TAction.Skill)) acts.Add(TAction.Skill);
            foreach (var kv in reach)
            {
                var p = kv.Key;
                if (t.u.isBoss && !t.IsHero && (p.x != t.x || p.y != t.y) && !FoeNear(t, t.move + t.maxRange + 1)) continue;
                foreach (var a in acts)
                {
                    int minR, maxR; Ranges(t, a, out minR, out maxR);
                    foreach (var o in units)
                    {
                        if (o.Down) continue;
                        bool helps = a == TAction.Skill ? SkillHelps(SkillOf(t)) : a == TAction.Ultimate && UltimateHelps(t);
                        if (helps ? o.IsHero != t.IsHero : o.IsHero == t.IsHero) continue;
                        int d = o == t ? 0 : Dist(p.x, p.y, o.x, o.y);
                        if (d < minR || d > maxR) continue;
                        float score;
                        if (helps)
                        {
                            float missing = 1f - o.u.HpRatio;
                            score = missing > 0.3f ? missing * 200f : 5f;
                        }
                        else
                        {
                            int ox = t.x, oy = t.y; t.x = p.x; t.y = p.y;
                            var f = Forecast(t, a, o, p.x, p.y);
                            t.x = ox; t.y = oy;
                            score = f.damage + (f.kills ? 250f : 0f) + (f.weak ? 30f : 0f) - f.counter * 0.6f - (f.counterKills ? 300f : 0f);
                            if (tiles[p.x, p.y] == TTile.Ivy) score += 8f;
                        }
                        if (a == TAction.Ultimate) score += 40f;
                        if (score > best) { best = score; bestT = o; bestP = p; bestA = a; }
                    }
                }
            }
            if (bestT == null)
            {
                // nobody in reach: walk toward the nearest foe (bosses wait)
                if (!(t.u.isBoss && !t.IsHero))
                {
                    TUnit near = null; int nd = int.MaxValue;
                    foreach (var o in Side(!t.IsHero)) { int d = Dist(t.x, t.y, o.x, o.y); if (d < nd) { nd = d; near = o; } }
                    if (near != null)
                    {
                        var field = WalkField(near.x, near.y);
                        Vector2Int go = new Vector2Int(t.x, t.y); int gd = field[t.x, t.y];
                        foreach (var kv in reach) { int fd = field[kv.Key.x, kv.Key.y]; if (fd < gd || (fd == gd && tiles[kv.Key.x, kv.Key.y] == TTile.Ivy)) { gd = fd; go = kv.Key; } }
                        if (go.x != t.x || go.y != t.y) ev.Add(MoveEvent(t, go.x, go.y));
                    }
                }
                t.acted = true;
                return ev;
            }
            if (bestP.x != t.x || bestP.y != t.y) ev.Add(MoveEvent(t, bestP.x, bestP.y));
            ev.AddRange(Act(t, bestA, bestT));
            t.acted = true;
            return ev;
        }

        bool FoeNear(TUnit t, int r) { foreach (var o in Side(!t.IsHero)) if (Dist(t.x, t.y, o.x, o.y) <= r) return true; return false; }

        TEvent MoveEvent(TUnit t, int x, int y)
        {
            var e = new TEvent { kind = TEvent.Kind.Move, source = t, fromX = t.x, fromY = t.y, path = PathTo(t, x, y) };
            MoveTo(t, x, y);
            return e;
        }

        // ---------- setting up the prototype fight ----------

        public StageData stage;   // the stage the monsters (and the heroes' stat build) come from
        int buildSeed;

        /// <summary>The deploy zone: the two south rows (y 0-1), where heroes start.</summary>
        public bool InStartZone(int x, int y) { return Passable(x, y) && y <= 1; }

        static readonly int[] HX = { 4, 6, 3, 8, 5, 7, 2, 9, 1, 10 }, HY = { 1, 1, 0, 1, 0, 0, 1, 0, 1, 0 };

        /// <summary>The hero line-up used when nothing has been picked: the team, then the strongest other heroes owned.</summary>
        public static List<string> DefaultPicks()
        {
            var ids = new List<string>();
            foreach (var e in Game.TeamEntries()) if (e.character != null) ids.Add(e.character.id);
            var rest = new List<CharacterData>(Game.OwnedCharacters());
            rest.RemoveAll(c => c == null || ids.Contains(c.id));
            rest.Sort((p, q) => Game.Stats(q.id).Power.CompareTo(Game.Stats(p.id).Power));
            foreach (var c in rest) { if (ids.Count >= 6) break; ids.Add(c.id); }
            return ids;
        }

        /// <summary>Builds one hero's battle unit (stats, level, gear) the same way a real battle does.</summary>
        BattleUnit HeroUnit(CharacterData c)
        {
            var e = Game.Entry(c); e.slot = 0;
            var eng = new BattleEngine(stage, new List<HeroEntry> { e }, cfg, buildSeed);
            if (eng.heroes.Count == 0) return null;
            var u = eng.heroes[0]; u.energy = 0f;
            return u;
        }

        /// <summary>Deploy: puts a hero on the first free start tile (false when six are already out or the zone is full).</summary>
        public TUnit AddHero(CharacterData c)
        {
            if (c == null || stage == null) return null;
            int n = 0; foreach (var t in Side(true)) n++;
            if (n >= 6) return null;
            for (int i = 0; i < HX.Length; i++)
                if (InStartZone(HX[i], HY[i]) && At(HX[i], HY[i]) == null)
                {
                    var u = HeroUnit(c);
                    return u != null ? Add(u, HX[i], HY[i]) : null;
                }
            for (int x = 0; x < W; x++) for (int y = 0; y <= 1; y++)
                if (InStartZone(x, y) && At(x, y) == null) { var u = HeroUnit(c); return u != null ? Add(u, x, y) : null; }
            return null;
        }

        public void RemoveUnit(TUnit t) { units.Remove(t); }

        /// <summary>Deploy: moves a hero to a start tile, swapping places with whoever stands there.</summary>
        public void Swap(TUnit t, int x, int y)
        {
            if (!InStartZone(x, y)) return;
            var other = At(x, y);
            if (other != null && other != t) { other.x = t.x; other.y = t.y; other.startX = other.x; other.startY = other.y; }
            t.x = x; t.y = y; t.startX = x; t.startY = y;
        }

        /// <summary>Six heroes (picked on the deploy screen, else the team and the strongest others) against about eight
        /// monsters from the next campaign stage (and the ones after it), at most one boss, on the Shattered Arches.</summary>
        public static TacticsBoard Prototype(int seed, List<string> picks = null)
        {
            var db = Game.DB;
            var b = new TacticsBoard(db.battle, seed);
            b.LayoutArches();
            b.buildSeed = seed;
            var start = CompanionTips.NextStage() ?? db.stages[db.stages.Count - 1];
            b.stage = start;
            if (picks == null || picks.Count == 0) picks = DefaultPicks();
            var chosen = new List<CharacterData>();
            foreach (var id in picks) { if (chosen.Count >= 6) break; if (Game.Owned(id) == null) continue; var c = Game.DB.Character(id); if (c != null && !chosen.Contains(c)) chosen.Add(c); }
            if (chosen.Count == 0) return b;
            var team = new List<HeroEntry>();
            foreach (var c in chosen) { var e = Game.Entry(c); e.slot = team.Count; team.Add(e); }
            // the monsters: from the first uncleared stage onward
            int si = db.stages.IndexOf(start);
            var foes = new List<BattleUnit>();
            bool boss = false;
            for (int s = si; s < db.stages.Count && foes.Count < 8; s++)
            {
                var st = db.stages[s];
                if (st == null || st.waves.Count == 0) continue;
                var eng = new BattleEngine(st, team.GetRange(0, Mathf.Min(5, team.Count)), db.battle, seed + s);
                for (int w = 0; w < st.waves.Count && foes.Count < 8; w++)
                {
                    eng.NextWave();
                    foreach (var u in eng.enemies)
                    {
                        if (foes.Count >= 8) break;
                        if (u.isBoss) { if (boss) continue; boss = true; }
                        u.maxHp = Mathf.Round(u.maxHp * 0.9f); u.hp = u.maxHp;   // spread over one map instead of waves
                        foes.Add(u);
                    }
                }
            }
            // the heroes' units (the engine builds their stats, levels and gear)
            var heroes = new List<BattleUnit>();
            for (int i = 0; i < team.Count; i += 5)
            {
                var eng = new BattleEngine(start, team.GetRange(i, Mathf.Min(5, team.Count - i)), db.battle, seed);
                heroes.AddRange(eng.heroes);
            }
            for (int i = 0; i < heroes.Count && i < 6; i++) { heroes[i].energy = 0f; b.Add(heroes[i], HX[i], HY[i]); }
            int[] ex = { 2, 9, 5, 7, 1, 10, 4, 6 }, ey = { 7, 7, 8, 8, 8, 8, 9, 9 };
            foes.Sort((p, q) => p.isBoss.CompareTo(q.isBoss));
            for (int i = 0; i < foes.Count; i++)
            {
                int x = foes[i].isBoss ? 6 : ex[i % ex.Length], y = foes[i].isBoss ? 9 : ey[i % ey.Length];
                if (!b.Passable(x, y) || b.At(x, y) != null) { for (int k = 0; k < ex.Length; k++) if (b.Passable(ex[k], ey[k]) && b.At(ex[k], ey[k]) == null) { x = ex[k]; y = ey[k]; break; } }
                foes[i].energy = 0f;
                b.Add(foes[i], x, y);
            }
            return b;
        }

        /// <summary>Every tile some living foe of the heroes could move to and hit next enemy phase (the danger zone).</summary>
        public HashSet<Vector2Int> DangerZone()
        {
            var zone = new HashSet<Vector2Int>();
            foreach (var t in Side(false))
            {
                // a reach ignoring heroes in the way, so the zone also covers tiles behind the front line
                var r = Reach(t);
                foreach (var kv in r)
                    for (int x = Mathf.Max(0, kv.Key.x - t.maxRange); x <= Mathf.Min(W - 1, kv.Key.x + t.maxRange); x++)
                        for (int y = Mathf.Max(0, kv.Key.y - t.maxRange); y <= Mathf.Min(H - 1, kv.Key.y + t.maxRange); y++)
                        {
                            int d = Dist(kv.Key.x, kv.Key.y, x, y);
                            if (d >= t.minRange && d <= t.maxRange && Passable(x, y)) zone.Add(new Vector2Int(x, y));
                        }
            }
            return zone;
        }
    }
}
