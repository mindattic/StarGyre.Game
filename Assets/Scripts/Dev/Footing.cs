using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// How far what stands on the ground parts from it as the lane winds (RSG-T330). The ground is bent point by point, a standing piece
    /// is stiff and follows only at its middle; this measures the difference at the piece's own corners. With any run that flies a place:
    ///   -footing          "footing 20: Tower/Wall 1.4 m at 62" for the worst of each place, when the place is left
    /// </summary>
    public sealed class Footing : MonoBehaviour
    {
        sealed class Worst { public float Off, Z, Near; }
        readonly Dictionary<string, Worst> worst = new Dictionary<string, Worst>();
        readonly Dictionary<Transform, Bounds> sizes = new Dictionary<Transform, Bounds>();
        LevelDef level;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-footing") < 0) return;
            DontDestroyOnLoad(new GameObject("Footing").AddComponent<Footing>().gameObject);
        }

        void OnApplicationQuit() => Tell();

        void Tell()
        {
            if (level != null && worst.Count > 0)
            {
                int bad = worst.Values.Count(w => w.Off > 0.3f);
                Debug.Log($"[StarGyre] footing {Game.I.LevelIndex + 1} {level.Name}: {bad} of {worst.Count} pieces part from the ground by over 0.3 m");
                foreach (var kv in worst.OrderByDescending(k => k.Value.Off).Take(8)) Debug.Log($"[StarGyre] footing {level.Name}: {kv.Key} {kv.Value.Off:0.00} m at {kv.Value.Z:0}, near the ship {kv.Value.Near:0.00} m");
            }
            worst.Clear();
            sizes.Clear();
        }

        void LateUpdate()
        {
            Game g = Game.I;
            Railscape rail = Railscape.I;
            if (g == null || rail == null || rail.View == null) return;
            if (g.Level != level) { Tell(); level = g.Level; }
            if (Time.frameCount % 10 != 0) return;
            foreach (Scenic.Item it in rail.View.Streamed)
            {
                if (it.T == null || !it.T.gameObject.activeInHierarchy || it.Spin != Vector3.zero || it.Pos.z < -5f || it.Pos.z > 110f) continue;
                if (!sizes.TryGetValue(it.T, out Bounds b)) sizes[it.T] = b = SizeOf(it.T);
                if (b.size == Vector3.zero) continue;
                Quaternion straight = rail.View.Laid(it, out Quaternion rest) ? rest : it.T.localRotation;
                float off = 0f;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 c = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1));
                    Vector3 flat = it.Pos + straight * c;
                    flat += rail.Bend(flat.z);
                    off = Mathf.Max(off, Vector3.Distance(flat, it.T.localPosition + it.T.localRotation * c));
                }
                string name = it.T.name + (Mathf.Abs(it.Mul - 1f) > 0.001f ? $" (moves at {it.Mul:0.00})" : "");
                if (!worst.TryGetValue(name, out Worst w)) worst[name] = w = new Worst();
                if (off > w.Off) { w.Off = off; w.Z = it.Pos.z; }
                if (it.Pos.z < 40f) w.Near = Mathf.Max(w.Near, off);
            }
        }

        static Bounds SizeOf(Transform t)
        {
            Bounds all = default;
            bool any = false;
            foreach (MeshRenderer r in t.GetComponentsInChildren<MeshRenderer>())
            {
                var f = r.GetComponent<MeshFilter>();
                if (f == null || f.sharedMesh == null || !Solid.IsSolid(r.sharedMaterial)) continue;
                Bounds b = f.sharedMesh.bounds;
                Matrix4x4 m = Matrix4x4.TRS(t.position, t.rotation, Vector3.one).inverse * r.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 c = m.MultiplyPoint3x4(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1)));
                    if (!any) { all = new Bounds(c, Vector3.zero); any = true; } else all.Encapsulate(c);
                }
            }
            return all;
        }
    }
}
