using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Rock scenery the rail winds through (RSG-T103), coloured by the sector's theme so many sectors can share it:
    /// Rock paints the stone, Accent the lamps and the river. Like all scenery it never collides, and it keeps clear
    /// of everything within <see cref="Clear"/> of the rail's middle, which is where the ring and the fight are.
    /// </summary>
    public abstract class Rockway : Scenic
    {
        protected const float Clear = 12.5f;
        const int Shades = 4;
        protected readonly Material[] Stone = new Material[Shades], Masonry = new Material[Shades];     // as found, and as cut and laid
        protected Material Lamp, Girder;

        protected sealed override void Build()
        {
            // Its own materials, so one sector's colours never leak into another's.
            for (int i = 0; i < Shades; i++) Stone[i] = new Material(Skins.Of(StoneIs, new Color(0.4f, 0.4f, 0.4f), StoneTile, 0.08f)) { name = "rockway-" + i };
            for (int i = 0; i < Shades; i++) Masonry[i] = new Material(Skins.Of(Surface.Stone, new Color(0.4f, 0.4f, 0.4f), 10f, 0.08f)) { name = "masonry-" + i };
            Lamp = new Material(Look.Glow(Color.white, 1.2f)) { name = "rockway-lamp" };
            Girder = new Material(Skins.Of(Surface.Plate, new Color(0.3f, 0.3f, 0.3f), 6f, 0.05f, new Color(1.6f, 1.2f, 0.7f))) { name = "rockway-girder" };
            Raise();
        }

        protected abstract void Raise();

        protected internal override void Mine(System.Collections.Generic.List<Object> all)
        {
            base.Mine(all);
            all.AddRange(Stone); all.AddRange(Masonry); all.Add(Lamp); all.Add(Girder);
        }

        /// <summary>What this scenery's stone is, and how many metres one repeat of its surface covers (RSG-T173).</summary>
        protected virtual Surface StoneIs => Surface.Rock;
        protected virtual float StoneTile => 14f;

        static readonly int BaseColor = Shader.PropertyToID("_BaseColor"), EmissionColor = Shader.PropertyToID("_EmissionColor");

        protected override void Dress(Theme t)
        {
            for (int i = 0; i < Shades; i++)
            {
                Color c = Color.Lerp(t.Rock * (0.36f + 0.11f * i), t.Accent, 0.02f * i);
                c.a = 1f;
                Stone[i].SetColor(BaseColor, c);
                Stone[i].SetColor(EmissionColor, c * 0.1f);
                Masonry[i].SetColor(BaseColor, c * 1.15f);
                Masonry[i].SetColor(EmissionColor, c * 0.1f);
            }
            Color lamp = t.Accent * 1.5f;
            lamp.a = 1f;
            Lamp.SetColor(BaseColor, lamp);
            Color steel = Color.Lerp(t.Rock, new Color(0.35f, 0.38f, 0.45f), 0.6f) * 0.6f;
            steel.a = 1f;
            Girder.SetColor(BaseColor, steel);
            Girder.SetColor(EmissionColor, steel * 0.08f);
        }

        protected Material AnyStone => Stone[Random.Range(0, Shades)];

        /// <summary>A lattice bridge right across the way, its lamps lit, passing overhead (or below, for a negative y).</summary>
        protected void Bridge(float y, float yaw, float z)
        {
            Mesh box = MeshKit.Box(Vector3.one);
            Transform b = Node("Bridge", Vector3.zero);
            const float half = 32f;
            for (int k = -1; k <= 1; k += 2)
            {
                Part(b, "Chord", box, Girder, new Vector3(0f, 0f, k * 2.4f), Vector3.zero, new Vector3(half * 2f, 0.9f, 0.7f));
                Part(b, "Rail", box, Girder, new Vector3(0f, 3.4f, k * 2.4f), Vector3.zero, new Vector3(half * 2f, 0.45f, 0.45f));
                for (int i = 0; i < 10; i++)
                    Part(b, "Brace", box, Girder, new Vector3(-half + (i + 0.5f) * half * 0.2f, 1.7f, k * 2.4f), new Vector3(0f, 0f, i % 2 == 0 ? 28f : -28f), new Vector3(0.35f, 4f, 0.35f));
            }
            Part(b, "Deck", box, Girder, new Vector3(0f, 0.3f, 0f), Vector3.zero, new Vector3(half * 2f, 0.35f, 4.6f));
            for (int i = 0; i < 7; i++) Part(b, "Lamp", box, Lamp, new Vector3(-half + (i + 0.5f) * half * 2f / 7f, -0.55f, -2.5f), Vector3.zero, new Vector3(1.5f, 0.22f, 0.3f));
            b.localRotation = Quaternion.Euler(0f, yaw, 0f);
            Stream(b, new Vector3(0f, y, z));
        }

        /// <summary>A natural arch of stone: a rough half hoop standing over the way.</summary>
        protected void Arch(float radius, float lean, float z)
        {
            Transform a = Node("Arch", Vector3.zero);
            const int blocks = 11;
            for (int i = 0; i < blocks; i++)
            {
                float t = Mathf.Lerp(-0.25f, Mathf.PI + 0.25f, i / (blocks - 1f)), thick = 3.2f + 2.6f * Mathf.Abs(Mathf.Cos(t));
                Part(a, "Block", Stones.Mesh(1f, 1, 0.25f, i % 6), Stone[i % Shades], Around(t, radius + thick, 0f), new Vector3(0f, 0f, t * Mathf.Rad2Deg), new Vector3(thick, thick * 1.5f, thick * 1.2f));
            }
            a.localRotation = Quaternion.Euler(0f, 0f, lean);
            Stream(a, new Vector3(0f, -2f, z));
        }
    }

    /// <summary>A deep canyon: sheer walls close on both sides, a lit river far below, and bridges and arches overhead.</summary>
    public sealed partial class Canyon : Planted
    {
        async void Gorge()
        {
            const int perSide = 22;
            await Slices.Breath;
            for (int s = -1; s <= 1; s += 2)
                for (int i = 0; i < perSide; i++)
                {
                    float z = Back + (i + 0.5f + 0.25f * s) * Span / perSide;
                    // The near face: tall slabs, some leaning out as buttresses.
                    float w = Random.Range(5f, 8f), h = Random.Range(20f, 30f), deep = Random.Range(6.5f, 9f);
                    // Set back by the most it can bulge, whichever way it is turned: none of it comes in to where the ship flies.
                    float back = 10.5f + 1.28f * Mathf.Max(w, deep);
                    Stream("Slab", Stones.Mesh(1f, 1, 0.28f, i % 7), Stone[i % 4], new Vector3(s * (back + (i % 5 == 0 ? 0f : Random.Range(1f, 4f))), Random.Range(-6f, 4f), z),
                        new Vector3(Random.Range(-8f, 8f), Random.Range(0f, 360f), s * Random.Range(-4f, 9f)), new Vector3(w, h, deep));
                    // The rim behind it, higher, so the sky is a strip.
                    if (i % 2 == 0)
                        Stream("Rim", Stones.Mesh(1f, 1, 0.3f, (i + 3) % 7), Stone[(i + 1) % 4], new Vector3(s * Random.Range(38f, 46f), Random.Range(6f, 16f), z), new Vector3(0f, Random.Range(0f, 360f), 0f), new Vector3(14f, Random.Range(28f, 42f), 13f));
                }
            Mesh box = MeshKit.Box(Vector3.one);
            for (int i = 0; i < 18; i++)
            {
                await Slices.Breath;
                float z = Back + (i + 0.5f) * Span / 18f;
                Stream("Bed", Stones.Mesh(1f, 1, 0.3f, i % 7), Stone[i % 2], new Vector3(Random.Range(-3f, 3f), -26f, z), new Vector3(0f, Random.Range(0f, 360f), 0f), new Vector3(22f, 4.5f, 10f));
                Stream("River", box, Lamp, new Vector3(Mathf.Sin(i * Tunnel.TwoPi / 6f) * 3.5f, -21.2f, z), new Vector3(0f, Mathf.Cos(i * Tunnel.TwoPi / 6f) * 20f, 0f), new Vector3(1.6f, 0.1f, 12f));
            }
            Bridge(14.5f, 0f, Back + Span * 0.12f);
            Arch(14f, 8f, Back + Span * 0.36f);
            Bridge(18f, 24f, Back + Span * 0.58f);
            Bridge(-17f, -15f, Back + Span * 0.72f);
            Arch(15.5f, -12f, Back + Span * 0.88f);
        }
    }

    /// <summary>
    /// Out among asteroids. Giants the size of moons lie on the inside of the rail's bends, so the way visibly goes
    /// round each one; the canyon kind packs smaller rock into two broken walls with a slot between them.
    /// </summary>
    public class Asteroids : Rockway
    {
        protected virtual bool Walls => false;
        const int GiantCount = 3;
        readonly Item[] giants = new Item[GiantCount];
        readonly float[] giantSize = new float[GiantCount];

        protected override void Raise()
        {
            for (int i = 0; i < GiantCount; i++)
            {
                float r = giantSize[i] = Walls ? 20f + i * 3f : 25f + i * 5f;
                Transform g = Node("Giant", Vector3.zero);
                Part(g, "Body", Stones.Mesh(1f, 2, 0.14f, i + 1), Stone[1 + i % 2], Vector3.zero, Vector3.zero, new Vector3(r, r * 0.92f, r * 1.08f));
                // Craters: a dark floor sunk in a pale broken rim.
                for (int k = 0; k < 9; k++)
                {
                    Vector3 d = Random.onUnitSphere;
                    float c = r * Random.Range(0.12f, 0.26f);
                    Transform rim = Part(g, "Rim", MeshKit.Prism(9, 1f, 0.5f), Stone[3], Vector3.Scale(d, new Vector3(r, r * 0.92f, r * 1.08f)) * 0.955f, Vector3.zero, Vector3.one * c);
                    rim.localRotation = Quaternion.LookRotation(d);
                    Part(rim, "Floor", MeshKit.Prism(9, 0.74f, 0.1f), Stone[0], new Vector3(0f, 0f, 0.27f), Vector3.zero, Vector3.one);
                }
                giants[i] = Stream(g, Vector3.zero, new Vector3(1.5f, 4f, 2f));
                giants[i].Restless = true;
                giants[i].Pos.z = Back + (i + 0.6f) * Span / GiantCount;
                Side(giants[i]);
            }
            for (int i = 0; i < (Walls ? 84 : 34); i++)
            {
                float size = Walls ? Random.Range(3f, 8.5f) : Random.Range(1f, 4.5f);
                // The canyon's two walls stand left and right; in the open they lie anywhere.
                float a = Walls ? (i % 2 == 0 ? 0f : Mathf.PI) + Random.Range(-0.95f, 0.95f) : AnyAngle;
                float r = Clear + size * 1.1f + (Walls ? Mathf.Pow(Random.value, 2f) * 16f : Random.Range(2f, 26f));
                Stream("Rock", Stones.Mesh(1f, 1, 0.33f, i % 9), AnyStone, Around(a, r, Back + (i + 0.5f) * Span / (Walls ? 84f : 34f)), Random.insideUnitSphere * 180f,
                    new Vector3(size, size * Random.Range(0.7f, 1f), size * Random.Range(0.8f, 1.25f)), Random.insideUnitSphere * (Walls ? 9f : 26f));
            }
            for (int i = 0; i < 70; i++)
                Stream("Pebble", Stones.Mesh(1f, 0, 0.3f, i % 9), AnyStone, Around(AnyAngle, Random.Range(Clear, 30f), AnyZ), Vector3.zero, Vector3.one * Random.Range(0.15f, 0.6f), Random.insideUnitSphere * 120f, Random.Range(0.9f, 1.15f));
            // Someone mines here: tethers strung from rock to rock.
            Bridge(15f, 12f, Back + Span * 0.3f);
            if (Walls) { Bridge(-15.5f, -20f, Back + Span * 0.62f); Arch(14.5f, 20f, Back + Span * 0.85f); }
        }

        void Side(Item g)
        {
            int i = System.Array.IndexOf(giants, g);
            // On the inside of the bend it stands in: the rail comes in toward it and swings round.
            Vector2 turn = Rail.TurnAhead(g.Pos.z);
            Vector2 d = turn.sqrMagnitude > 0.01f ? turn.normalized : Vector2.right;
            float off = Clear + 2.5f + giantSize[i] * 1.12f;
            g.Pos = new Vector3(d.x * off, d.y * off, g.Pos.z);
        }

        protected override void Wrapped(Item it) { if (System.Array.IndexOf(giants, it) >= 0) Side(it); }
    }

    /// <summary>The slot between two walls of drifting rock.</summary>
    public sealed class AsteroidCanyon : Asteroids
    {
        protected override bool Walls => true;
    }
}
