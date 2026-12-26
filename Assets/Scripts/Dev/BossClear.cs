using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Does a boss cut through the place it is fought in (RSG-T329)? Each fight in its own stage, both forms, at several depths of damage,
    /// and every few frames the boss's own triangles against the scenery's:
    ///   -bossClear 8 (or 2,4,8 or all)   with -god; it quits by itself
    ///   -clearFor S       seconds to watch each form (default 12)
    /// "overlap 50: A in B" names the boss's piece, the scenery's, how many looks found it, how far in, and where.
    /// </summary>
    public sealed class BossClear : MonoBehaviour
    {
        const float Step = 1f / 30f;
        const int LookEvery = 12;

        sealed class Clash { public int Looks; public float Deep; public Vector3 At; public float When; }

        readonly List<int> stages = new List<int>();
        readonly Dictionary<string, Clash> clashes = new Dictionary<string, Clash>();
        float watch = 12f, clock;
        int looks, dirty;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            string[] args = System.Environment.GetCommandLineArgs();
            int at = System.Array.IndexOf(args, "-bossClear");
            if (at < 0 || at + 1 >= args.Length) return;
            var c = new GameObject("BossClear").AddComponent<BossClear>();
            if (args[at + 1] == "all") for (int n = 1; n <= 100; n++) c.stages.Add(n);
            else foreach (string s in args[at + 1].Split(',')) if (int.TryParse(s, out int n)) c.stages.Add(n);
            int f = System.Array.IndexOf(args, "-clearFor");
            if (f >= 0 && f + 1 < args.Length && float.TryParse(args[f + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out float w)) c.watch = w;
        }

        IEnumerator Start()
        {
            Time.captureDeltaTime = Step;       // as fast as it can, every frame the same length
            yield return null;
            yield return new WaitForSeconds(1f);
            foreach (int n in stages) yield return Fight(n);
            Debug.Log("[StarGyre] overlap: done");
            Application.Quit();
        }

        IEnumerator Fight(int stage)
        {
            System.Func<Boss> make = BossCatalog.For(stage);
            LevelDef level = Levels.Get(stage - 1);
            if (make == null || level == null) yield break;
            clashes.Clear();
            looks = dirty = 0;
            clock = 0f;
            Game.I.StartBossFight(level, stage - 1, make);
            Boss boss = null;
            for (float t = 0f; t < 25f; t += Step)
            {
                boss = Game.I.Boss;
                if (boss != null && boss.State == Boss.St.Fight) break;
                if (boss != null && Time.frameCount % LookEvery == 0) Look(boss);
                yield return null;
            }
            if (boss == null) { Debug.LogWarning("[StarGyre] overlap " + stage + ": the fight never started"); yield break; }
            yield return Watch(boss, watch);
            if (boss != null) boss.BringTo(0.45f);
            yield return Watch(boss, watch * 0.6f);
            if (boss != null) boss.BringTo(0f);
            yield return Watch(boss, 1f);
            if (boss != null && boss.Becoming)
            {
                for (int i = 0; i < 14 && boss != null && boss.Becoming; i++) yield return Watch(boss, 1f);
                yield return Watch(boss, watch * 1.5f);
                if (boss != null) boss.BringTo(0.45f);
                yield return Watch(boss, watch * 0.6f);
            }
            string name = boss != null ? boss.Title : "?";
            Debug.Log($"[StarGyre] overlap {stage} {name} ({Time.realtimeSinceStartup:0} s in): {(clashes.Count == 0 ? "clear" : clashes.Count + " pairs")}, {dirty} of {looks} looks; ms a look {string.Join("/", Solid.Cost.Select(c => (c * 1000.0 / System.Diagnostics.Stopwatch.Frequency / Mathf.Max(1, looks)).ToString("0")))}, counts {string.Join("/", Solid.Tally.Select(c => c / Mathf.Max(1, looks)))}");
            System.Array.Clear(Solid.Cost, 0, 4); System.Array.Clear(Solid.Tally, 0, 5);
            foreach (var kv in clashes.OrderByDescending(k => k.Value.Looks * k.Value.Deep).Take(12))
                Debug.Log($"[StarGyre] overlap {stage}: {kv.Key}, {kv.Value.Looks} looks, {kv.Value.Deep:0.0} m, at {kv.Value.At.x:0.0} {kv.Value.At.y:0.0} {kv.Value.At.z:0.0}, {kv.Value.When:0.0} s");
        }

        IEnumerator Watch(Boss boss, float seconds)
        {
            for (float t = 0f; t < seconds && boss != null; t += Step) { clock += Step; if (Time.frameCount % LookEvery == 0) Look(boss); yield return null; }
        }

        static string Trim(Transform t, Transform top)
        {
            string s = t.name;
            for (Transform p = t.parent; p != null && p != top && s.Length < 70; p = p.parent) s = p.name + "/" + s;
            return s;
        }

        void Look(Boss boss)
        {
            looks++;
            bool any = false;
            Solid.Meet(boss, (mine, theirs, deep, at) =>
            {
                any = true;
                string key = Trim(mine, boss.transform) + " in " + Trim(theirs, Railscape.I.transform);
                if (!clashes.TryGetValue(key, out Clash c)) clashes[key] = c = new Clash();
                c.Looks++;
                if (deep > c.Deep) { c.Deep = deep; c.At = at; c.When = clock; }
            });
            if (any) dirty++;
        }
    }
}
