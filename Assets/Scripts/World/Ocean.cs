using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The legs of the ocean dive (RSG-T57), in the order a level plays them. Surface comes last: bursting back
    /// up out of the sea, after which it carries on as Skim.
    /// </summary>
    public enum OceanPhase { Descent, Skim, Plunge, Under, Surface }

    /// <summary>
    /// The ride down to an ocean planet (RSG-T57). Descent: the planet swells up from below while space is still
    /// around you. Skim: you level out just above a living sea, waves streaming under the ring, spray and rock
    /// spires flashing by at the sides. Plunge: the ship dives straight in - a big splash, the surface rising past
    /// the camera and a rush of bubbles (no tube, the owner's call: RSG-T67). Under: bubbles, light shafts from the
    /// surface far above, long seaweed swaying up from the seabed, and alien whales, jellyfish and schools of fish.
    /// Surface runs it back: the ceiling drops past the camera, spray bursts, and the sea is under you again. Skim
    /// never ends on its own, so a sector can keep its sea as long as it likes. The rail can run backwards (a
    /// negative speed): everything recycles at whichever end it leaves by.
    /// It is all scenery (nothing collides or can be shot) and keeps clear of the middle of the view, where the
    /// fight comes from. While shown it owns the fog and the camera's background, blending them between phases.
    /// Positions are kept straight and drawn through the rail's bend, like the rest of the Railscape.
    /// </summary>
    public sealed class Ocean : MonoBehaviour
    {
        const float WaterY = -11f;        // the sea's surface while skimming, just under the play ring
        const float CeilingY = 16f;       // the same surface seen from below, once under
        const float SeabedY = -34f;
        const float PlungeTime = 3f;
        const float SplashAt = 1.25f;     // seconds into the plunge when the surface passes the camera
        const float SurfaceTime = 2.5f;
        const float BreakAt = 1f;         // seconds into surfacing when the camera breaks out of the water
        const float NearZ = Tunnel.CameraZ - 4f;
        const float SpawnMin = 145f, SpawnMax = 185f;

        // ---------------------------------------------------------------- a scrolling height-field (sea, seabed)

        /// <summary>A flat-shaded grid whose heights are recomputed each frame; its rows scroll toward the camera.</summary>
        sealed class Sheet
        {
            public readonly int Nx, Nz;
            public readonly float X0, X1, Z0, Z1;
            public readonly Vector3[] Verts;
            public readonly int[] Up, Down;
            public readonly Mesh Mesh;
            public readonly MeshRenderer R;
            public bool FacingDown;

            public Sheet(string name, Transform parent, int nx, int nz, float x0, float x1, float z0, float z1, Material mat)
            {
                Nx = nx; Nz = nz; X0 = x0; X1 = x1; Z0 = z0; Z1 = z1;
                Verts = new Vector3[nx * nz * 6];
                Up = new int[Verts.Length];
                Down = new int[Verts.Length];
                for (int i = 0; i < Verts.Length; i += 3)
                {
                    Up[i] = i; Up[i + 1] = i + 1; Up[i + 2] = i + 2;
                    Down[i] = i; Down[i + 1] = i + 2; Down[i + 2] = i + 1;
                }
                Mesh = new Mesh { name = name };
                Mesh.MarkDynamic();
                Mesh.vertices = Verts;
                Mesh.triangles = Up;
                Mesh.bounds = new Bounds(new Vector3(0f, 0f, 90f), new Vector3(400f, 200f, 400f));
                R = MeshKit.Make(name, Mesh, mat, parent).GetComponent<MeshRenderer>();
            }

            public void Face(bool down)
            {
                if (down == FacingDown) return;
                FacingDown = down;
                Mesh.triangles = down ? Down : Up;
            }
        }

        // ---------------------------------------------------------------- pooled things

        sealed class Thing
        {
            public Transform T;
            public Vector3 Pos, Vel;
            public float Phase, Size;
            public Transform[] Joints;    // kelp segments, a whale's tail, a jelly's tendrils
        }

        Railscape rail;
        Transform root, planetGroup, skimGroup, underGroup;
        Transform planet, planetSpots;
        Transform[] atmosphere;
        Sheet sea, seabed;
        Material seaTop, seaBelow;

        // Specks (spray above the sea, bubbles under it) share one dynamic quad mesh each.
        const int SprayCount = 140, BubbleCount = 170;
        Vector3[] sprayPos, bubblePos, sprayVerts, bubbleVerts;
        float[] spraySize, bubbleSize;
        Mesh sprayMesh, bubbleMesh;
        MeshRenderer sprayR, bubbleR;

        Thing[] spires, shafts, kelp, whales, jellies, schools;
        const int FishPerSchool = 9, SchoolCount = 9, KelpCount = 24, KelpJoints = 5;

        OceanPhase phase;
        float phaseTime, clock, scroll;
        bool splashed;      // plunge: gone under; surface: broken out
        bool seaSettled;    // skim: the sea is already at its height (surfaced into it), so no levelling-out

        // Blended look.
        Color bg, fog;
        float fogStart, fogEnd;

        public OceanPhase Phase => phase;
        public bool StarsVisible => phase == OceanPhase.Descent;

        // ---------------------------------------------------------------- recycling, either way

        /// <summary>Which end z has left by: -1 past the camera (rail forward), +1 beyond the far spawn (rail
        /// backwards), 0 still in play.</summary>
        static int Leaving(float z, float margin) => z < NearZ - margin ? -1 : z > SpawnMax + margin ? 1 : 0;

        /// <summary>Where something re-enters after leaving by that end: far ahead going forward, just behind the
        /// camera going backwards (it then drifts away into view). Both lie inside the band Leaving accepts, so
        /// nothing re-enters already leaving.</summary>
        static float Reentry(int leftBy) => leftBy > 0 ? Random.Range(NearZ + 0.5f, Tunnel.CameraZ - 0.5f) : Random.Range(SpawnMin, SpawnMax);

        /// <summary>Re-entry for something that left sideways: whichever way the rail runs.</summary>
        static float Reentry(float railSpeed) => Reentry(railSpeed < 0f ? 1 : -1);

        // ---------------------------------------------------------------- build

        public void Init(Railscape rail)
        {
            this.rail = rail;
            root = transform;
            planetGroup = Group("Planet");
            skimGroup = Group("Skim");
            underGroup = Group("Under");

            // The planet: a deep blue sphere, a lumpier paler one just inside it whose bumps show as seas and
            // cloud, and two faint rings of glow at its rim for the atmosphere.
            planet = MeshKit.Make("Planet", MeshKit.Ico(1f, 2, 0f, 0), Look.Lit(new Color(0.1f, 0.25f, 0.55f), 0.35f), planetGroup).transform;
            planetSpots = MeshKit.Make("Planet Seas", MeshKit.Ico(0.985f, 2, 0.035f, 3), Look.Lit(new Color(0.3f, 0.7f, 0.85f), 0.45f), planet).transform;
            atmosphere = new Transform[2];
            atmosphere[0] = MeshKit.Make("Atmosphere", MeshKit.Circle(1f, 96), Look.Glow(new Color(0.45f, 0.85f, 1f), 1.6f), planetGroup).transform;
            atmosphere[1] = MeshKit.Make("Atmosphere Haze", MeshKit.Circle(1f, 96), Look.Glow(new Color(0.35f, 0.6f, 1f), 0.7f), planetGroup).transform;
            SkyDome.Landmark(planetGroup);

            // The sea, from above while skimming and from below once under; the seabed far beneath it.
            seaTop = Look.Lit(new Color(0.1f, 0.38f, 0.5f), 0.25f);
            seaBelow = Look.Glow(new Color(0.35f, 0.85f, 0.85f), 0.55f);
            sea = new Sheet("Sea", root, 28, 30, -110f, 110f, Tunnel.CameraZ - 6f, 200f, seaTop);
            seabed = new Sheet("Seabed", underGroup, 20, 20, -120f, 120f, Tunnel.CameraZ - 6f, 190f, Look.Lit(new Color(0.32f, 0.26f, 0.36f)));

            sprayPos = new Vector3[SprayCount]; spraySize = new float[SprayCount]; sprayVerts = new Vector3[SprayCount * 4];
            sprayMesh = SpeckMesh("Spray", SprayCount, sprayVerts);
            sprayR = MeshKit.Make("Spray", sprayMesh, Look.Glow(new Color(0.85f, 0.95f, 1f), 1.1f), skimGroup).GetComponent<MeshRenderer>();
            for (int i = 0; i < SprayCount; i++) SpawnSpray(i, Random.Range(NearZ, SpawnMax));

            bubblePos = new Vector3[BubbleCount]; bubbleSize = new float[BubbleCount]; bubbleVerts = new Vector3[BubbleCount * 4];
            bubbleMesh = SpeckMesh("Bubbles", BubbleCount, bubbleVerts);
            bubbleR = MeshKit.Make("Bubbles", bubbleMesh, Look.Glow(new Color(0.7f, 1f, 1f), 0.9f), underGroup).GetComponent<MeshRenderer>();
            for (int i = 0; i < BubbleCount; i++) SpawnBubble(i, Random.Range(NearZ, SpawnMax), true);

            BuildSpires();
            BuildShafts();
            BuildKelp();
            BuildWhales();
            BuildJellies();
            BuildSchools();
            Show(false);
        }

        Transform Group(string name)
        {
            var g = new GameObject(name).transform;
            g.SetParent(transform, false);
            return g;
        }

        static Mesh SpeckMesh(string name, int count, Vector3[] verts)
        {
            var idx = new int[count * 6];
            for (int i = 0; i < count; i++)
            {
                int v = i * 4, t = i * 6;
                idx[t] = v; idx[t + 1] = v + 1; idx[t + 2] = v + 2;
                idx[t + 3] = v; idx[t + 4] = v + 2; idx[t + 5] = v + 3;
            }
            var m = new Mesh { name = name };
            m.MarkDynamic();
            m.vertices = verts;
            m.triangles = idx;
            m.bounds = new Bounds(new Vector3(0f, 0f, 80f), new Vector3(300f, 200f, 300f));
            return m;
        }

        void BuildSpires()
        {
            spires = new Thing[12];
            for (int i = 0; i < spires.Length; i++)
            {
                var t = new Thing { T = MeshKit.Make("Spire", Stones.Mesh(1f, 1, 0.3f, i % 6), Skins.Of(Surface.Rock, new Color(0.2f, 0.19f, 0.25f), 11f, 0.04f), skimGroup).transform };
                spires[i] = t;
                DressSpire(t, Random.Range(10f, SpawnMax));
            }
        }

        void DressSpire(Thing t, float z)
        {
            float side = Random.value < 0.5f ? -1f : 1f;
            float h = Random.Range(8f, 26f);
            t.Size = h;
            t.Pos = new Vector3(side * Random.Range(16f, 70f), WaterY + h * 0.35f, z);
            t.T.localScale = new Vector3(Random.Range(2.2f, 4.5f), h, Random.Range(2.2f, 4.5f));
            t.T.localRotation = Quaternion.Euler(Random.Range(-6f, 6f), Random.Range(0f, 360f), Random.Range(-6f, 6f));
        }

        void BuildShafts()
        {
            shafts = new Thing[8];
            Mesh slab = MeshKit.Box(Vector3.one);
            for (int i = 0; i < shafts.Length; i++)
            {
                var t = new Thing { T = MeshKit.Make("Light Shaft", slab, Look.Glow(new Color(0.45f, 0.85f, 0.85f), 0.32f), underGroup).transform };
                shafts[i] = t;
                DressShaft(t, Random.Range(0f, SpawnMax));
            }
        }

        void DressShaft(Thing t, float z)
        {
            float side = Random.value < 0.5f ? -1f : 1f;
            t.Pos = new Vector3(side * Random.Range(16f, 60f), (CeilingY + SeabedY) * 0.5f, z);
            t.T.localScale = new Vector3(Random.Range(1.5f, 4.5f), CeilingY - SeabedY + 10f, 0.25f);
            t.T.localRotation = Quaternion.Euler(0f, Random.Range(-20f, 20f), side * Random.Range(10f, 22f));
        }

        void BuildKelp()
        {
            // Long seaweed (RSG-T67): tall ribbons of flat blades, five joints high, swaying.
            kelp = new Thing[KelpCount];
            Mesh blade = MeshKit.Box(new Vector3(1.2f, 6.5f, 0.12f));
            Material stalk = Look.Lit(new Color(0.25f, 0.45f, 0.3f), 0.15f);
            Material bulb = Look.Glow(new Color(0.9f, 0.5f, 1f), 2f);
            for (int i = 0; i < kelp.Length; i++)
            {
                var t = new Thing { T = new GameObject("Kelp").transform, Joints = new Transform[KelpJoints], Phase = Random.value * 10f };
                t.T.SetParent(underGroup, false);
                Transform parent = t.T;
                for (int s = 0; s < KelpJoints; s++)
                {
                    var joint = new GameObject("Joint").transform;
                    joint.SetParent(parent, false);
                    joint.localPosition = s == 0 ? Vector3.zero : new Vector3(0f, 6.2f, 0f);
                    MeshKit.Child(joint, "Blade", blade, stalk, new Vector3(0f, 3.1f, 0f), Vector3.zero);
                    t.Joints[s] = joint;
                    parent = joint;
                }
                MeshKit.Child(parent, "Bulb", MeshKit.Octa(0.5f, 0.8f, 0.5f), bulb, new Vector3(0f, 6.6f, 0f), Vector3.zero);
                kelp[i] = t;
                DressKelp(t, Random.Range(0f, SpawnMax));
            }
        }

        void DressKelp(Thing t, float z)
        {
            float side = Random.value < 0.5f ? -1f : 1f;
            t.Pos = new Vector3(side * Random.Range(15f, 75f), SeabedY, z);
            float s = Random.Range(0.7f, 1.25f);
            t.T.localScale = new Vector3(s, s, s);
        }

        void BuildWhales()
        {
            whales = new Thing[4];
            for (int i = 0; i < whales.Length; i++)
            {
                Color skin = i % 2 == 0 ? new Color(0.28f, 0.33f, 0.5f) : new Color(0.38f, 0.28f, 0.45f);
                Color spots = i % 2 == 0 ? new Color(0.4f, 1f, 0.9f) : new Color(1f, 0.6f, 0.95f);
                Material hide = Look.Lit(skin), belly = Look.Lit(skin * 1.35f);
                var t = new Thing { T = new GameObject("Whale").transform, Joints = new Transform[1], Phase = Random.value * 10f };
                t.T.SetParent(underGroup, false);
                // Built nose along +Z: a long body, a tail on a hinge with broad flukes, two fins, glowing spots.
                MeshKit.Child(t.T, "Body", MeshKit.Ico(1f, 1, 0.1f, i), hide, Vector3.zero, Vector3.zero).transform.localScale = new Vector3(5f, 4f, 14f);
                MeshKit.Child(t.T, "Fin L", MeshKit.Pyramid(3, 1f, 1f), belly, new Vector3(-4.2f, -1.6f, 3f), new Vector3(0f, 0f, 110f)).transform.localScale = new Vector3(2.2f, 7f, 0.4f);
                MeshKit.Child(t.T, "Fin R", MeshKit.Pyramid(3, 1f, 1f), belly, new Vector3(4.2f, -1.6f, 3f), new Vector3(0f, 0f, -110f)).transform.localScale = new Vector3(2.2f, 7f, 0.4f);
                var tail = new GameObject("Tail").transform;
                tail.SetParent(t.T, false);
                tail.localPosition = new Vector3(0f, 0f, -11f);
                MeshKit.Child(tail, "Stock", MeshKit.Ico(1f, 1, 0.08f, i + 2), hide, new Vector3(0f, 0f, -5f), Vector3.zero).transform.localScale = new Vector3(2.4f, 2f, 7f);
                MeshKit.Child(tail, "Flukes", MeshKit.Pyramid(3, 1f, 1f), hide, new Vector3(0f, 0f, -11f), new Vector3(-90f, 0f, 0f)).transform.localScale = new Vector3(9f, 4f, 0.5f);
                t.Joints[0] = tail;
                Material glow = Look.Glow(spots, 2.2f);
                for (int k = 0; k < 6; k++)
                {
                    float side = k % 2 == 0 ? -1f : 1f;
                    MeshKit.Child(t.T, "Spot", MeshKit.Octa(0.45f, 0.45f, 0.45f), glow, new Vector3(side * 4.4f, 0.8f, 8f - (k / 2) * 6f), Vector3.zero);
                }
                whales[i] = t;
                DressWhale(t, Random.Range(50f, SpawnMax));
            }
        }

        void DressWhale(Thing t, float z)
        {
            // Across the view above or below the middle, slow and huge.
            float dir = Random.value < 0.5f ? -1f : 1f;
            float y = (Random.value < 0.5f ? -1f : 1f) * Random.Range(20f, 34f);
            t.Pos = new Vector3(-dir * Random.Range(40f, 90f), y, z);
            t.Vel = new Vector3(dir * Random.Range(4f, 8f), Random.Range(-0.6f, 0.6f), Random.Range(-3f, 3f));
            t.Size = Random.Range(0.7f, 1.1f);
            t.T.localScale = Vector3.one * t.Size;
        }

        void BuildJellies()
        {
            jellies = new Thing[8];
            for (int i = 0; i < jellies.Length; i++)
            {
                Color c = i % 3 == 0 ? new Color(1f, 0.45f, 0.85f) : i % 3 == 1 ? new Color(0.5f, 0.7f, 1f) : new Color(0.6f, 1f, 0.7f);
                var t = new Thing { T = new GameObject("Jelly").transform, Joints = new Transform[3], Phase = Random.value * 10f };
                t.T.SetParent(underGroup, false);
                MeshKit.Child(t.T, "Dome", MeshKit.Ico(1f, 1, 0.05f, i), Look.Glow(c, 1.6f), Vector3.zero, Vector3.zero).transform.localScale = new Vector3(1.8f, 1.1f, 1.8f);
                Material strand = Look.Glow(c, 0.9f);
                for (int k = 0; k < 3; k++)
                {
                    var j = new GameObject("Tendril").transform;
                    j.SetParent(t.T, false);
                    float a = k * Tunnel.TwoPi / 3f;
                    j.localPosition = new Vector3(Mathf.Cos(a) * 0.8f, -0.6f, Mathf.Sin(a) * 0.8f);
                    MeshKit.Child(j, "Strand", MeshKit.Box(new Vector3(0.12f, 4.5f, 0.12f)), strand, new Vector3(0f, -2.25f, 0f), Vector3.zero);
                    t.Joints[k] = j;
                }
                jellies[i] = t;
                DressJelly(t, Random.Range(0f, SpawnMax));
            }
        }

        void DressJelly(Thing t, float z)
        {
            float a = Random.value * Tunnel.TwoPi;
            float r = Random.Range(16f, 45f);
            t.Pos = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r * 0.7f, z);
            if (new Vector2(t.Pos.x, t.Pos.y).magnitude < 16f) t.Pos.x = Mathf.Sign(t.Pos.x + 0.01f) * 16f;
            t.Size = Random.Range(0.7f, 1.4f);
        }

        void BuildSchools()
        {
            schools = new Thing[SchoolCount];
            Mesh fish = MeshKit.Pyramid(3, 0.35f, 1.2f);
            for (int i = 0; i < schools.Length; i++)
            {
                Material m = Look.Glow(i % 2 == 0 ? new Color(1f, 0.8f, 0.35f) : new Color(0.5f, 1f, 0.95f), 1.5f);
                var t = new Thing { T = new GameObject("School").transform, Joints = new Transform[FishPerSchool], Phase = Random.value * 10f };
                t.T.SetParent(underGroup, false);
                for (int k = 0; k < FishPerSchool; k++)
                {
                    // Fish point along +Z (the pyramid's tip turned forward).
                    Transform f = MeshKit.Child(t.T, "Fish", fish, m, Random.insideUnitSphere * 3f, new Vector3(90f, 0f, 0f)).transform;
                    t.Joints[k] = f;
                }
                schools[i] = t;
                DressSchool(t, Random.Range(10f, SpawnMax));
            }
        }

        void DressSchool(Thing t, float z)
        {
            float dir = Random.value < 0.5f ? -1f : 1f;
            float y = (Random.value < 0.5f ? -1f : 1f) * Random.Range(16f, 28f);
            t.Pos = new Vector3(-dir * Random.Range(30f, 60f), y, z);
            t.Vel = new Vector3(dir * Random.Range(10f, 18f), Random.Range(-1f, 1f), Random.Range(-4f, 2f));
            t.T.localRotation = Quaternion.LookRotation(t.Vel.normalized);
        }

        // ---------------------------------------------------------------- phases

        public void Show(bool on)
        {
            gameObject.SetActive(on);
            if (!on) return;
            clock = 0f;
            scroll = 0f;
            phase = OceanPhase.Descent;
            SetPhase(OceanPhase.Descent);
            // Start on the descent's look at once rather than blending from whatever the last sector left.
            Target(out bg, out fog, out fogStart, out fogEnd);
            ApplyLook();
        }

        public void SetPhase(OceanPhase p)
        {
            OceanPhase was = phase;
            phase = p;
            phaseTime = 0f;
            splashed = p == OceanPhase.Under;
            // Skimming straight after surfacing (or after a skip past the descent) the sea is already in place.
            seaSettled = p == OceanPhase.Skim && was != OceanPhase.Descent;
            bool below = p == OceanPhase.Under || p == OceanPhase.Surface;
            sea.Face(below);
            sea.R.sharedMaterial = below ? seaBelow : seaTop;
            planetGroup.gameObject.SetActive(p == OceanPhase.Descent || (p == OceanPhase.Skim && !seaSettled));
            skimGroup.gameObject.SetActive(p == OceanPhase.Skim || p == OceanPhase.Plunge);
            underGroup.gameObject.SetActive(p == OceanPhase.Under || p == OceanPhase.Surface);
            sea.R.enabled = p != OceanPhase.Descent;
            // RSG-T75: a phase set straight after Show (the rig's Skim, the expulsion's Under) starts on its own look,
            // not two seconds of blending out of the descent's black sky.
            if (clock == 0f && gameObject.activeSelf) { Target(out bg, out fog, out fogStart, out fogEnd); ApplyLook(); }
        }

        /// <summary>The look the current phase is heading for.</summary>
        void Target(out Color b, out Color f, out float start, out float end)
        {
            bool under = phase == OceanPhase.Under || (phase == OceanPhase.Plunge && splashed) || (phase == OceanPhase.Surface && !splashed);
            if (under)
            {
                b = new Color(0.0f, 0.07f, 0.09f); f = new Color(0.01f, 0.15f, 0.17f); start = 6f; end = 105f;
            }
            else if (phase == OceanPhase.Descent)
            {
                b = new Color(0.01f, 0.012f, 0.035f); f = new Color(0.02f, 0.03f, 0.07f); start = 220f; end = 700f;
            }
            else
            {
                // An alien dusk over the sea: the fog is the horizon, so the far water melts into the sky.
                b = new Color(0.32f, 0.3f, 0.48f); f = new Color(0.36f, 0.34f, 0.5f); start = 30f; end = 190f;
            }
        }

        void ApplyLook()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = fog;
            RenderSettings.fogStartDistance = fogStart;
            RenderSettings.fogEndDistance = fogEnd;
            if (Juice.I != null && Juice.I.Cam != null) Juice.I.Cam.backgroundColor = bg;
        }

        /// <summary>The rail's bend, held to what it is at mid distance so far-off things don't whip about.</summary>
        Vector3 B(float z) => rail != null ? rail.Bend(Mathf.Min(z, 200f)) : Vector3.zero;

        // ---------------------------------------------------------------- frame

        public void Tick(float dt, float railSpeed)
        {
            if (!gameObject.activeSelf) return;
            clock += dt;
            phaseTime += dt;
            scroll += railSpeed * dt;

            if (phase == OceanPhase.Plunge)
            {
                if (!splashed && phaseTime >= SplashAt) Splash();
                if (phaseTime >= PlungeTime) SetPhase(OceanPhase.Under);
            }
            else if (phase == OceanPhase.Surface)
            {
                if (!splashed && phaseTime >= BreakAt) BreakOut();
                if (phaseTime >= SurfaceTime) { SetPhase(OceanPhase.Skim); return; }
            }

            Target(out Color tb, out Color tf, out float ts, out float te);
            bool quick = splashed && (phase == OceanPhase.Plunge || phase == OceanPhase.Surface);
            float k = 1f - Mathf.Exp(-dt * (quick ? 5f : 1.6f));
            bg = Color.Lerp(bg, tb, k);
            fog = Color.Lerp(fog, tf, k);
            fogStart = Mathf.Lerp(fogStart, ts, k);
            fogEnd = Mathf.Lerp(fogEnd, te, k);
            ApplyLook();

            switch (phase)
            {
                case OceanPhase.Descent: TickPlanet(); break;
                case OceanPhase.Skim:
                    if (phaseTime > 3f && planetGroup.gameObject.activeSelf) planetGroup.gameObject.SetActive(false);
                    else if (planetGroup.gameObject.activeSelf) TickPlanet();
                    TickSkim(dt, railSpeed);
                    break;
                case OceanPhase.Plunge:
                    if (!splashed) TickSkim(dt, railSpeed);
                    else TickUnder(dt, railSpeed);
                    break;
                case OceanPhase.Surface:
                    if (splashed) TickSkim(dt, railSpeed);
                    else TickUnder(dt, railSpeed);
                    break;
                default:
                    TickUnder(dt, railSpeed);
                    break;
            }
            TickSea();
        }

        void Splash()
        {
            splashed = true;
            underGroup.gameObject.SetActive(true);
            sea.Face(true);
            sea.R.sharedMaterial = seaBelow;
            // A big splash: white water thrown up all round the ring as the ship goes in...
            for (int i = 0; i < 22; i++)
            {
                float a = i * Tunnel.TwoPi / 22f + Random.Range(-0.1f, 0.1f);
                float r = Random.Range(8f, 15f);
                Effects.I.Burst(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r * 0.8f, Random.Range(2f, 24f)), i % 3 == 0 ? Color.white : new Color(0.75f, 1f, 1f), Random.Range(3f, 5f), 14, false);
            }
            // ...and a rush of bubbles streaming past the camera.
            for (int i = 0; i < BubbleCount; i++)
            {
                float a = Random.value * Tunnel.TwoPi, r = Random.Range(3f, 20f);
                bubblePos[i] = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, Random.Range(NearZ + 2f, 45f));
                bubbleSize[i] = Random.Range(0.12f, 0.45f);
            }
            if (Juice.I != null) { Juice.I.Flash(Color.white, 0.75f); Juice.I.Shake(0.45f); }
            if (AudioHub.I != null) { AudioHub.I.Play(Sfx.BigBoom, 0.45f, 0.55f); AudioHub.I.Play(Sfx.Splash, 1f, 0.8f); }
            // Spray belongs to the air.
            skimGroup.gameObject.SetActive(false);
        }

        /// <summary>Surfacing: the camera breaks up through the sea; spray everywhere, and the sky is back.</summary>
        void BreakOut()
        {
            splashed = true;
            underGroup.gameObject.SetActive(false);
            skimGroup.gameObject.SetActive(true);
            sea.Face(false);
            sea.R.sharedMaterial = seaTop;
            for (int i = 0; i < 8; i++)
            {
                float a = i * Tunnel.TwoPi / 8f;
                Effects.I.Burst(new Vector3(Mathf.Cos(a) * 11f, Mathf.Sin(a) * 6f - 4f, Random.Range(3f, 16f)), new Color(0.85f, 0.97f, 1f), 2.5f, 12, false);
            }
            if (Juice.I != null) { Juice.I.Flash(new Color(0.85f, 0.95f, 1f), 0.4f); Juice.I.Shake(0.22f); }
            if (AudioHub.I != null) AudioHub.I.Play(Sfx.Splash, 0.9f, 1f);
        }

        void TickPlanet()
        {
            // The planet swells and its horizon climbs toward the middle over about twenty seconds of descent.
            float t = phase == OceanPhase.Descent ? Tunnel.EaseInOut(phaseTime / 22f) : 1f + phaseTime * 0.05f;
            float r = Mathf.Lerp(140f, 165f, Mathf.Clamp01(t));
            Vector3 c = Vector3.Lerp(new Vector3(0f, -232f, 330f), new Vector3(0f, -178f, 262f), Mathf.Clamp01(t));
            if (t > 1f) c.y -= (t - 1f) * 30f;   // skimming: it sinks below the horizon behind the fog
            c += B(c.z);
            planet.localPosition = c;
            planet.localScale = Vector3.one * r;
            planet.localRotation = Quaternion.Euler(18f, clock * 2.5f, 8f);
            atmosphere[0].localPosition = c + new Vector3(0f, 0f, -r * 0.2f);
            atmosphere[0].localScale = Vector3.one * r * 1.03f;
            atmosphere[1].localPosition = c + new Vector3(0f, 0f, -r * 0.2f);
            atmosphere[1].localScale = Vector3.one * r * 1.09f;
        }

        void TickSkim(float dt, float railSpeed)
        {
            // Spray: specks thrown up off the wave tops, streaming past.
            for (int i = 0; i < SprayCount; i++)
            {
                Vector3 p = sprayPos[i];
                p.z -= railSpeed * 1.1f * dt;
                p.y += Mathf.Sin(clock * 3f + i) * 0.8f * dt;
                int left = Leaving(p.z, 0f);
                if (left != 0) { SpawnSpray(i, Reentry(left)); p = sprayPos[i]; }
                sprayPos[i] = p;
                Speck(sprayVerts, i, p + B(p.z), spraySize[i], railSpeed * 0.02f);
            }
            sprayMesh.vertices = sprayVerts;

            foreach (Thing s in spires)
            {
                s.Pos.z -= railSpeed * dt;
                int left = Leaving(s.Pos.z, 10f);
                if (left != 0) DressSpire(s, Reentry(left));
                s.T.localPosition = s.Pos + B(s.Pos.z);
            }
        }

        void SpawnSpray(int i, float z)
        {
            float side = Random.value < 0.5f ? -1f : 1f;
            sprayPos[i] = new Vector3(side * Random.Range(2f, 70f), WaterY + Random.Range(0.3f, 3.5f), z);
            spraySize[i] = Random.Range(0.06f, 0.16f);
        }

        void SpawnBubble(int i, float z, bool anywhere)
        {
            float a = Random.value * Tunnel.TwoPi;
            float r = Mathf.Sqrt(Random.value) * 45f + 1f;
            bubblePos[i] = new Vector3(Mathf.Cos(a) * r, anywhere ? Random.Range(SeabedY, CeilingY) : SeabedY + Random.Range(0f, 8f), z);
            bubbleSize[i] = Random.Range(0.05f, 0.2f);
        }

        /// <summary>One speck as a small quad facing the camera, stretched a little along the flight line.</summary>
        static void Speck(Vector3[] verts, int i, Vector3 at, float size, float stretch)
        {
            Vector3 side = new Vector3(size, 0f, 0f), up = new Vector3(0f, size, 0f), tail = new Vector3(0f, 0f, Mathf.Max(size, stretch));
            int v = i * 4;
            verts[v] = at - side - up; verts[v + 1] = at + side - up; verts[v + 2] = verts[v + 3] = at + up + tail;   // to a point (RSG-T99)
        }

        void TickUnder(float dt, float railSpeed)
        {
            for (int i = 0; i < BubbleCount; i++)
            {
                Vector3 p = bubblePos[i];
                p.z -= railSpeed * 0.75f * dt;
                p.y += (1.5f + bubbleSize[i] * 12f) * dt;
                p.x += Mathf.Sin(clock * 2f + i) * 0.4f * dt;
                int left = Leaving(p.z, 0f);
                if (left != 0) { SpawnBubble(i, Reentry(left), true); p = bubblePos[i]; }
                else if (p.y > CeilingY) { SpawnBubble(i, p.z, false); p = bubblePos[i]; }
                bubblePos[i] = p;
                Speck(bubbleVerts, i, p + B(p.z), bubbleSize[i], 0f);
            }
            bubbleMesh.vertices = bubbleVerts;

            foreach (Thing s in shafts)
            {
                s.Pos.z -= railSpeed * 0.8f * dt;
                int left = Leaving(s.Pos.z, 6f);
                if (left != 0) DressShaft(s, Reentry(left));
                s.T.localPosition = s.Pos + B(s.Pos.z);
            }

            foreach (Thing kp in kelp)
            {
                kp.Pos.z -= railSpeed * dt;
                int left = Leaving(kp.Pos.z, 6f);
                if (left != 0) DressKelp(kp, Reentry(left));
                kp.T.localPosition = kp.Pos + B(kp.Pos.z);
                for (int s = 0; s < kp.Joints.Length; s++)
                    kp.Joints[s].localRotation = Quaternion.Euler(Mathf.Sin(clock * 0.9f + kp.Phase + s * 0.7f) * 6f, 0f, Mathf.Sin(clock * 1.3f + kp.Phase + s * 0.8f) * (6f + s * 3.5f));
            }

            foreach (Thing w in whales)
            {
                w.Pos += w.Vel * dt;
                w.Pos.z -= railSpeed * 0.3f * dt;
                int left = Leaving(w.Pos.z, 20f);
                if (left != 0) DressWhale(w, Reentry(left));
                else if (Mathf.Abs(w.Pos.x) > 110f) DressWhale(w, railSpeed < 0f ? Random.Range(20f, 60f) : Random.Range(80f, SpawnMax));
                float bob = Mathf.Sin(clock * 0.6f + w.Phase) * 1.2f;
                w.T.localPosition = w.Pos + new Vector3(0f, bob, 0f) + B(w.Pos.z);
                Quaternion face = Quaternion.LookRotation(w.Vel.normalized);
                w.T.localRotation = face * Quaternion.Euler(Mathf.Cos(clock * 0.6f + w.Phase) * 4f, 0f, Mathf.Sin(clock * 0.3f + w.Phase) * 6f);
                w.Joints[0].localRotation = Quaternion.Euler(Mathf.Sin(clock * 1.1f + w.Phase) * 16f, 0f, 0f);
            }

            foreach (Thing j in jellies)
            {
                j.Pos.z -= railSpeed * 0.7f * dt;
                float pulse = Mathf.Sin(clock * 2.2f + j.Phase);
                j.Pos.y += (0.6f + Mathf.Max(0f, pulse) * 1.6f) * dt;
                int left = Leaving(j.Pos.z, 4f);
                if (left != 0) DressJelly(j, Reentry(left));
                else if (j.Pos.y > CeilingY + 4f) DressJelly(j, Reentry(railSpeed));
                j.T.localPosition = j.Pos + B(j.Pos.z);
                j.T.localScale = new Vector3(1f - pulse * 0.12f, 1f + pulse * 0.15f, 1f - pulse * 0.12f) * j.Size;
                for (int k = 0; k < j.Joints.Length; k++)
                    j.Joints[k].localRotation = Quaternion.Euler(Mathf.Sin(clock * 1.7f + j.Phase + k * 2f) * 14f, 0f, Mathf.Cos(clock * 1.3f + k) * 14f);
            }

            foreach (Thing s in schools)
            {
                s.Pos += s.Vel * dt;
                s.Pos.z -= railSpeed * 0.6f * dt;
                int left = Leaving(s.Pos.z, 4f);
                if (left != 0) DressSchool(s, Reentry(left));
                else if (Mathf.Abs(s.Pos.x) > 90f) DressSchool(s, railSpeed < 0f ? Random.Range(10f, 60f) : Random.Range(30f, SpawnMax));
                s.T.localPosition = s.Pos + B(s.Pos.z);
                for (int k = 0; k < s.Joints.Length; k++)
                {
                    Transform f = s.Joints[k];
                    Vector3 lp = f.localPosition;
                    lp.y += Mathf.Sin(clock * 4f + k * 1.3f + s.Phase) * 0.6f * dt;
                    f.localPosition = lp;
                    f.localRotation = Quaternion.Euler(90f, Mathf.Sin(clock * 9f + k) * 18f, 0f);
                }
            }
        }

        void TickSea()
        {
            if (!sea.R.enabled) return;
            bool below = sea.FacingDown;
            float y;
            if (phase == OceanPhase.Skim) y = seaSettled ? WaterY : Mathf.Lerp(-42f, WaterY, Tunnel.EaseOut(phaseTime / 2.5f));   // levelling out over the water
            else if (phase == OceanPhase.Surface) y = Mathf.Lerp(CeilingY, WaterY, Tunnel.EaseInOut(phaseTime / (BreakAt + 0.6f)));   // the ceiling drops past you
            else if (phase == OceanPhase.Plunge) y = Mathf.Lerp(WaterY, CeilingY, Tunnel.EaseInOut(phaseTime / (SplashAt + 0.6f)));
            else y = CeilingY;
            FillSheet(sea, y, below ? 0.6f : 1f, false);
            if (underGroup.gameObject.activeSelf) FillSheet(seabed, SeabedY, 1f, true);
        }

        /// <summary>Lay out a sheet's cells for this frame: sea waves, or slow dunes for the seabed.</summary>
        void FillSheet(Sheet s, float baseY, float amp, bool dunes)
        {
            float dx = (s.X1 - s.X0) / s.Nx, dz = (s.Z1 - s.Z0) / s.Nz;
            Vector3[] v = s.Verts;
            int n = 0;
            for (int iz = 0; iz < s.Nz; iz++)
            {
                float z0 = s.Z0 + iz * dz, z1 = z0 + dz;
                Vector3 b0 = B(z0), b1 = B(z1);
                for (int ix = 0; ix < s.Nx; ix++)
                {
                    float x0 = s.X0 + ix * dx, x1 = x0 + dx;
                    Vector3 p00 = new Vector3(x0, baseY + H(x0, z0, amp, dunes), z0) + b0;
                    Vector3 p10 = new Vector3(x1, baseY + H(x1, z0, amp, dunes), z0) + b0;
                    Vector3 p01 = new Vector3(x0, baseY + H(x0, z1, amp, dunes), z1) + b1;
                    Vector3 p11 = new Vector3(x1, baseY + H(x1, z1, amp, dunes), z1) + b1;
                    v[n++] = p00; v[n++] = p01; v[n++] = p10;
                    v[n++] = p10; v[n++] = p01; v[n++] = p11;
                }
            }
            s.Mesh.vertices = v;
            s.Mesh.RecalculateNormals();
        }

        /// <summary>Height at (x, z): z is scrolled by the distance flown, so the shapes stream toward the camera.</summary>
        float H(float x, float z, float amp, bool dunes)
        {
            float wz = z + scroll;
            if (dunes)
                return (Mathf.PerlinNoise(x * 0.035f + 50f, wz * 0.03f) - 0.5f) * 9f + Mathf.Sin(x * 0.18f + wz * 0.05f) * 0.8f;
            return amp * (Mathf.Sin(x * 0.11f + clock * 1.1f) * 0.9f
                        + Mathf.Sin(wz * 0.17f - clock * 0.8f + x * 0.05f) * 0.75f
                        + Mathf.Sin((x + wz) * 0.31f + clock * 2.1f) * 0.35f);
        }
    }
}
