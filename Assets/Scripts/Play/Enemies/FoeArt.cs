using UnityEngine;

namespace StarGyre
{
    /// <summary>What the kinds in Foes are put together from (RSG-T249): a warship's hull, joints, lamps and engine flames.</summary>
    public static class FoeArt
    {
        public const string JetName = "Jet";
        public static readonly Color Steel = new Color(0.36f, 0.38f, 0.42f), Gunmetal = new Color(0.17f, 0.18f, 0.2f);

        /// <summary>One of the painted warships (Fleet), or without the pack a plated fighter of the same length. Nose at +z.</summary>
        public static Transform Ship(Transform root, string family, int pick, Livery livery, float length)
        {
            Transform t = Fleet.Make(root, family, pick, livery, length, 1.4f);
            if (t != null) return t;
            t = Joint(root, "Hull", Vector3.zero);
            Color paint = livery == Livery.Red ? new Color(0.42f, 0.13f, 0.11f) : livery == Livery.Blue ? new Color(0.14f, 0.22f, 0.4f) : Steel;
            Material skin = Skins.Of(Surface.Plate, paint, 1.2f), dark = Skins.Of(Surface.Plate, Gunmetal, 0.8f);
            float u = length;
            MeshKit.Child(t, "Fuselage", Foundry.Hull("foe body", new Foundry.Rib(-0.42f, 0.2f, 0.16f, 0.04f), new Foundry.Rib(-0.18f, 0.27f, 0.2f, 0.06f),
                new Foundry.Rib(0.12f, 0.2f, 0.15f, 0.05f), new Foundry.Rib(0.5f, 0.05f, 0.04f, 0.01f, -0.02f)), skin, Vector3.zero, Vector3.zero, u);
            MeshKit.Child(t, "Canopy", Foundry.Hull("foe canopy", new Foundry.Rib(-0.1f, 0.06f, 0.04f, 0.015f), new Foundry.Rib(0.04f, 0.11f, 0.09f, 0.04f), new Foundry.Rib(0.24f, 0.04f, 0.02f, 0.008f)),
                Look.Lit(new Color(0.05f, 0.08f, 0.1f), 0.2f), new Vector3(0f, 0.08f, 0.04f) * u, Vector3.zero, u);
            Mesh wing = Foundry.Sheet("foe wing", 4, 2, (a, b) => new Vector3(Mathf.Lerp(0.08f, 0.44f, a), -0.05f * a, Mathf.Lerp(-0.36f, Mathf.Lerp(0.14f, -0.2f, a), b)), (a, b) => 0.03f * (1f - 0.6f * a));
            MeshKit.Child(t, "Wing", wing, skin, Vector3.zero, Vector3.zero, u);
            MeshKit.Child(t, "Wing", wing, skin, Vector3.zero, new Vector3(0f, 0f, 180f), u);
            Mesh pod = Foundry.Lathe("foe engine", 10, new Vector2(-0.5f, 0.035f), new Vector2(-0.5f, 0.055f), new Vector2(-0.4f, 0.07f), new Vector2(-0.14f, 0.06f), new Vector2(-0.08f, 0.02f));
            for (int s = -1; s <= 1; s += 2) MeshKit.Child(t, "Engine", pod, dark, new Vector3(s * 0.12f, -0.01f, 0f) * u, Vector3.zero, u);
            Kitbash.Join(t);
            return t;
        }

        /// <summary>A named node to turn or slide.</summary>
        public static Transform Joint(Transform on, string name, Vector3 at, Vector3 degrees = default)
        {
            Transform t = new GameObject(name).transform;
            t.SetParent(on, false);
            t.localPosition = at;
            t.localEulerAngles = degrees;
            return t;
        }

        /// <summary>A small bright gem: a charge, a sensor, a warning light. Scale it to dim it.</summary>
        public static Transform Lamp(Transform on, string name, Vector3 at, Color color, float size)
        {
            Transform t = Joint(on, name, at);
            MeshKit.Child(t, "Light", MeshKit.Octa(0.5f, 0.5f, 0.5f), Look.Glow(color, 2.6f), Vector3.zero, Vector3.zero, size);
            return t;
        }

        /// <summary>An engine's flame out of the back; the style's Throttle draws it out.</summary>
        public static void Jet(Transform on, Vector3 at, float wide, float length, Color color)
        {
            Transform t = Joint(on, JetName, at);
            Transform f = Blaze.Rush(t, color);
            f.localRotation = Quaternion.Euler(0f, 180f, 0f);
            f.localScale = new Vector3(wide * 0.32f, wide * 0.32f, length);
        }

        /// <summary>Weld what never moves, leaving the named joints, lamps and flames free. Call it last.</summary>
        public static void Weld(Transform root, params Transform[] keep)
        {
            var all = new System.Collections.Generic.List<Transform>(keep);
            foreach (Transform t in root.GetComponentsInChildren<Transform>()) if (t != root && t.name == JetName) all.Add(t);
            Kitbash.Join(root, all.ToArray());
        }
    }
}
