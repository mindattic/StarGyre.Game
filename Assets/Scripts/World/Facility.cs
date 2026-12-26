using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// A secret research complex (RSG-T73): one endless industrial hall streaming past the rail. Its structure runs
    /// with the flight line - long beams, wall panels, cable trays and catwalks along the walls at uneven angles,
    /// machinery blocks bolted between them - so nothing here is a ring. Specimen tanks glow toxic green with a dark
    /// shape inside, robot arms work at the walls, conveyor belts carry crates, warning lights blink, holo screens
    /// flicker and steam vents breathe. Every so often an alarm strobes the hall red-orange. It is all scenery and
    /// keeps out of the middle of the view. railSpeed may run backwards: everything wraps round at whichever end it
    /// leaves. While shown it owns the fog and the camera's background.
    /// </summary>
    public sealed class Facility : MonoBehaviour
    {
        const int BeamCount = 16, PanelCount = 22, TrayCount = 10, MachineCount = 18, CatwalkCount = 8;
        const int TankCount = 10, ArmCount = 6, BeltCount = 4, CratesPerBelt = 4, LightCount = 16, ScreenCount = 10, SteamCount = 20;
        const float NearZ = Tunnel.CameraZ - 4f;
        const float FarZ = 150f;
        const float Span = FarZ - NearZ;
        const float BeltLength = 40f;

        static readonly Color Steel = new Color(0.62f, 0.68f, 0.76f);
        static readonly Color SteelDark = new Color(0.34f, 0.38f, 0.45f);
        static readonly Color Panel = new Color(0.78f, 0.83f, 0.9f);
        static readonly Color HazardOrange = new Color(1f, 0.5f, 0.1f);
        static readonly Color Toxic = new Color(0.35f, 1f, 0.4f);
        static readonly Color Holo = new Color(0.35f, 0.85f, 1f);
        static readonly Color Warn = new Color(1f, 0.25f, 0.15f);
        static readonly Color SteamColor = new Color(0.85f, 0.9f, 0.95f);
        static readonly Color FogColor = new Color(0.07f, 0.1f, 0.15f);
        static readonly Color AlarmFog = new Color(0.32f, 0.08f, 0.04f);
        static readonly Color Background = new Color(0.025f, 0.035f, 0.055f);

        sealed class Piece
        {
            public Transform T;
            public MeshRenderer R;
            public float Angle, Radius, Z, Phase, Tilt;
            public Vector3 Scale;
            public Transform[] Joints;      // an arm's two segments and gripper; a belt's crates; a tank's specimen
            public float[] Offsets;         // crates: how far along the belt
        }

        Railscape rail;
        Piece[] beams, panels, trays, machines, catwalks, tanks, arms, belts, lights, screens, steam;
        float clock, alarmIn, alarmLeft;

        public void Init(Railscape rail)
        {
            this.rail = rail;
            beams = Pool("Beam", BeamCount);
            panels = Pool("Panel", PanelCount);
            trays = Pool("Tray", TrayCount);
            machines = Pool("Machine", MachineCount);
            catwalks = Pool("Catwalk", CatwalkCount);
            lights = Pool("Light", LightCount);
            screens = Pool("Screen", ScreenCount);
            steam = Pool("Steam", SteamCount);
            tanks = new Piece[TankCount];
            for (int i = 0; i < TankCount; i++) tanks[i] = BuildTank();
            arms = new Piece[ArmCount];
            for (int i = 0; i < ArmCount; i++) arms[i] = BuildArm();
            belts = new Piece[BeltCount];
            for (int i = 0; i < BeltCount; i++) belts[i] = BuildBelt();

            for (int i = 0; i < BeamCount; i++) DressBeam(beams[i], i, Random.Range(NearZ, FarZ));
            for (int i = 0; i < PanelCount; i++) DressPanel(panels[i], Random.Range(NearZ, FarZ));
            for (int i = 0; i < TrayCount; i++) DressTray(trays[i], i, Random.Range(NearZ, FarZ));
            for (int i = 0; i < MachineCount; i++) DressMachine(machines[i], i, Random.Range(NearZ, FarZ));
            for (int i = 0; i < CatwalkCount; i++) DressCatwalk(catwalks[i], i, Random.Range(NearZ, FarZ));
            for (int i = 0; i < TankCount; i++) DressTank(tanks[i], Random.Range(NearZ, FarZ));
            for (int i = 0; i < ArmCount; i++) DressArm(arms[i], Random.Range(NearZ, FarZ));
            for (int i = 0; i < BeltCount; i++) DressBelt(belts[i], i, Random.Range(NearZ, FarZ));
            for (int i = 0; i < LightCount; i++) DressLight(lights[i], Random.Range(NearZ, FarZ));
            for (int i = 0; i < ScreenCount; i++) DressScreen(screens[i], Random.Range(NearZ, FarZ));
            for (int i = 0; i < SteamCount; i++) DressSteam(steam[i], Random.Range(NearZ, FarZ));
            Show(false);
        }

        Piece[] Pool(string name, int n)
        {
            var pool = new Piece[n];
            for (int i = 0; i < n; i++)
            {
                GameObject go = MeshKit.Make(name, MeshKit.Box(Vector3.one), Look.Lit(Steel), transform);
                pool[i] = new Piece { T = go.transform, R = go.GetComponent<MeshRenderer>(), Phase = Random.value * 10f };
            }
            return pool;
        }

        public void Show(bool on)
        {
            gameObject.SetActive(on);
            if (on) { clock = 0f; alarmIn = Random.Range(5f, 8f); alarmLeft = 0f; }
        }

        // ---------------------------------------------------------------- building the compound pieces

        Piece BuildTank()
        {
            // A tall glass tank of glowing green fluid with a dark shape floating inside.
            var root = new GameObject("Tank").transform;
            root.SetParent(transform, false);
            MeshKit.Child(root, "Base", MeshKit.Prism(8, 1.5f, 0.6f), Look.Lit(SteelDark), new Vector3(0f, 0.3f, 0f), new Vector3(90f, 0f, 0f));
            GameObject glass = MeshKit.Child(root, "Fluid", MeshKit.Prism(8, 1.25f, 5f), Look.Glow(Toxic, 0.75f), new Vector3(0f, 3.1f, 0f), new Vector3(90f, 0f, 0f));
            MeshKit.Child(root, "Cap", MeshKit.Prism(8, 1.5f, 0.5f), Look.Lit(SteelDark), new Vector3(0f, 5.85f, 0f), new Vector3(90f, 0f, 0f));
            Transform specimen = MeshKit.Child(root, "Specimen", MeshKit.Octa(0.55f, 1.4f, 0.5f), Look.Lit(new Color(0.05f, 0.12f, 0.06f)), new Vector3(0f, 3.1f, -0.6f), Vector3.zero).transform;
            return new Piece { T = root, R = glass.GetComponent<MeshRenderer>(), Joints = new[] { specimen }, Phase = Random.value * 10f };
        }

        Piece BuildArm()
        {
            // An industrial robot arm on the wall: a base, a shoulder, a forearm and a two-finger gripper.
            var root = new GameObject("Robot Arm").transform;
            root.SetParent(transform, false);
            MeshKit.Child(root, "Base", MeshKit.Box(new Vector3(1.6f, 0.6f, 1.6f)), Look.Lit(HazardOrange, 0.15f), new Vector3(0f, 0.3f, 0f), Vector3.zero);
            var shoulder = new GameObject("Shoulder").transform;
            shoulder.SetParent(root, false);
            shoulder.localPosition = new Vector3(0f, 0.6f, 0f);
            MeshKit.Child(shoulder, "Upper", MeshKit.Box(new Vector3(0.5f, 3f, 0.5f)), Look.Lit(HazardOrange, 0.15f), new Vector3(0f, 1.5f, 0f), Vector3.zero);
            var elbow = new GameObject("Elbow").transform;
            elbow.SetParent(shoulder, false);
            elbow.localPosition = new Vector3(0f, 3f, 0f);
            MeshKit.Child(elbow, "Joint", MeshKit.Prism(6, 0.4f, 0.7f), Look.Lit(SteelDark), Vector3.zero, new Vector3(0f, 90f, 0f));
            MeshKit.Child(elbow, "Fore", MeshKit.Box(new Vector3(0.4f, 2.4f, 0.4f)), Look.Lit(Steel), new Vector3(0f, 1.2f, 0f), Vector3.zero);
            var grip = new GameObject("Gripper").transform;
            grip.SetParent(elbow, false);
            grip.localPosition = new Vector3(0f, 2.4f, 0f);
            MeshKit.Child(grip, "FingerA", MeshKit.Box(new Vector3(0.12f, 0.7f, 0.25f)), Look.Lit(SteelDark), new Vector3(-0.22f, 0.35f, 0f), Vector3.zero);
            MeshKit.Child(grip, "FingerB", MeshKit.Box(new Vector3(0.12f, 0.7f, 0.25f)), Look.Lit(SteelDark), new Vector3(0.22f, 0.35f, 0f), Vector3.zero);
            MeshKit.Child(grip, "Lamp", MeshKit.Box(new Vector3(0.2f, 0.2f, 0.2f)), Look.Glow(HazardOrange, 2.5f), Vector3.zero, Vector3.zero);
            return new Piece { T = root, Joints = new[] { shoulder, elbow, grip }, Phase = Random.value * 10f };
        }

        Piece BuildBelt()
        {
            // A conveyor along the wall: a long dark belt on legs, crates riding it.
            var root = new GameObject("Conveyor").transform;
            root.SetParent(transform, false);
            MeshKit.Child(root, "Belt", MeshKit.Box(new Vector3(2.2f, 0.25f, BeltLength)), Look.Lit(new Color(0.12f, 0.13f, 0.15f)), Vector3.zero, Vector3.zero);
            MeshKit.Child(root, "Rail", MeshKit.Box(new Vector3(0.15f, 0.35f, BeltLength)), Look.Glow(HazardOrange, 1.2f), new Vector3(1.15f, 0f, 0f), Vector3.zero);
            var crates = new Transform[CratesPerBelt];
            var offsets = new float[CratesPerBelt];
            for (int k = 0; k < CratesPerBelt; k++)
            {
                Color c = k % 2 == 0 ? new Color(0.55f, 0.45f, 0.3f) : new Color(0.4f, 0.5f, 0.6f);
                crates[k] = MeshKit.Child(root, "Crate", MeshKit.Box(new Vector3(1.4f, 1.1f, 1.6f)), Look.Lit(c), Vector3.zero, Vector3.zero).transform;
                offsets[k] = k * BeltLength / CratesPerBelt;
            }
            return new Piece { T = root, Joints = crates, Offsets = offsets, Phase = Random.value * 10f };
        }

        // ---------------------------------------------------------------- dressing

        static Quaternion Wall(float angle, float tiltDeg = 0f) =>
            // Local +Y points at the hall's axis, X runs round the wall, Z along the flight line.
            Quaternion.Euler(0f, 0f, angle * Mathf.Rad2Deg + 90f) * Quaternion.Euler(0f, tiltDeg, 0f);

        void DressBeam(Piece p, int i, float z)
        {
            p.Z = z;
            p.Angle = (i + Random.Range(-0.25f, 0.25f)) * Tunnel.TwoPi / BeamCount;
            p.Radius = Random.Range(16f, 18.5f);
            p.Scale = new Vector3(Random.Range(0.6f, 1.1f), Random.Range(0.8f, 1.4f), Random.Range(26f, 44f));
            p.R.sharedMaterial = Skins.Of(Surface.Plate, Random.value < 0.6f ? Steel : SteelDark, 6f);
            p.T.localRotation = Wall(p.Angle, Random.Range(-4f, 4f));
        }

        void DressPanel(Piece p, float z)
        {
            p.Z = z;
            p.Angle = Random.value * Tunnel.TwoPi;
            p.Radius = Random.Range(19.5f, 21f);
            p.Scale = new Vector3(Random.Range(3.5f, 6f), 0.3f, Random.Range(6f, 12f));
            float tone = Random.Range(0.75f, 1f);
            p.R.sharedMaterial = Skins.Of(Surface.Plate, Panel * (tone > 0.87f ? 1f : 0.8f), 9f, 0.04f, new Color(0.7f, 1.5f, 1f));
            p.T.localRotation = Wall(p.Angle);
        }

        void DressTray(Piece p, int i, float z)
        {
            p.Z = z;
            p.Angle = (i + 0.5f) * Tunnel.TwoPi / TrayCount + Random.Range(-0.15f, 0.15f);
            p.Radius = Random.Range(15.2f, 15.8f);
            p.Scale = new Vector3(0.9f, 0.25f, Random.Range(20f, 36f));
            p.R.sharedMaterial = Skins.Of(i % 3 == 0 ? Surface.Hazard : Surface.Plate, i % 3 == 0 ? HazardOrange : SteelDark, i % 3 == 0 ? 3f : 5f, i % 3 == 0 ? 0.15f : 0f);
            p.T.localRotation = Wall(p.Angle);
        }

        void DressMachine(Piece p, int i, float z)
        {
            p.Z = z;
            p.Angle = Random.value * Tunnel.TwoPi;
            float h = Random.Range(1.5f, 4f);
            p.Radius = Random.Range(17.5f, 20f);
            p.Scale = new Vector3(Random.Range(2f, 4.5f), h, Random.Range(2.5f, 6f));
            // Keep the machine's face from reaching in past radius 14.
            p.Radius = Mathf.Max(p.Radius, 14f + h * 0.5f);
            p.R.sharedMaterial = Skins.Of(Surface.Plate, i % 4 == 0 ? HazardOrange : SteelDark, 5f, i % 4 == 0 ? 0.12f : 0f, new Color(1.4f, 1f, 0.4f));
            p.T.localRotation = Wall(p.Angle, Random.Range(-8f, 8f));
        }

        void DressCatwalk(Piece p, int i, float z)
        {
            // Long walkways hung along the walls at odd angles, a little tilted.
            p.Z = z;
            p.Angle = Random.value * Tunnel.TwoPi;
            p.Radius = Random.Range(14.6f, 15.4f);
            p.Scale = new Vector3(Random.Range(2.2f, 3f), 0.18f, Random.Range(18f, 30f));
            p.R.sharedMaterial = Look.Lit(new Color(0.5f, 0.55f, 0.6f));
            p.T.localRotation = Wall(p.Angle, Random.Range(-10f, 10f)) * Quaternion.Euler(0f, 0f, Random.Range(-15f, 15f));
        }

        void DressTank(Piece p, float z)
        {
            p.Z = z;
            p.Angle = Random.value * Tunnel.TwoPi;
            p.Radius = Random.Range(20f, 21.5f);   // its top (5.9 tall) stops near radius 14.5
            float s = Random.Range(0.85f, 1.1f);
            p.T.localScale = Vector3.one * s;
            p.T.localRotation = Wall(p.Angle);
        }

        void DressArm(Piece p, float z)
        {
            p.Z = z;
            p.Angle = Random.value * Tunnel.TwoPi;
            p.Radius = Random.Range(20f, 21f);    // fully stretched it reaches about radius 14
            p.T.localRotation = Wall(p.Angle);
        }

        void DressBelt(Piece p, int i, float z)
        {
            p.Z = z;
            p.Angle = (i + 0.5f) * Tunnel.TwoPi / BeltCount + Random.Range(-0.3f, 0.3f);
            p.Radius = 17f;
            p.Tilt = Random.value < 0.5f ? 1f : -1.4f;   // crates run with the flight or against it
            p.T.localRotation = Wall(p.Angle);
        }

        void DressLight(Piece p, float z)
        {
            p.Z = z;
            p.Angle = Random.value * Tunnel.TwoPi;
            p.Radius = Random.Range(15f, 16f);
            p.Scale = new Vector3(0.45f, 0.3f, 0.45f);
            p.R.sharedMaterial = Look.Glow(Color.white, 1f);
            p.T.localRotation = Wall(p.Angle);
            p.Tilt = Random.Range(1.2f, 3f);   // blink rate
        }

        void DressScreen(Piece p, float z)
        {
            p.Z = z;
            p.Angle = Random.value * Tunnel.TwoPi;
            p.Radius = Random.Range(16.5f, 18f);
            p.Scale = new Vector3(Random.Range(2.5f, 4.5f), 0.08f, Random.Range(1.6f, 2.8f));
            p.R.sharedMaterial = Look.Glow(Color.white, 1f);
            // Tilted to face back down the hall, toward you.
            p.T.localRotation = Wall(p.Angle) * Quaternion.Euler(-60f, 0f, 0f);
        }

        void DressSteam(Piece p, float z)
        {
            p.Z = z;
            p.Angle = Random.value * Tunnel.TwoPi;
            p.Radius = Random.Range(17f, 19f);
            p.Phase = Random.value;              // where in its puff it is
            p.Tilt = Random.Range(0.6f, 1.2f);   // how fast it puffs
            p.T.GetComponent<MeshFilter>().sharedMesh = Stones.Mesh(1f, 0, 0.25f, Random.Range(0, 6));
            p.R.sharedMaterial = Look.Glow(Color.white, 1f);
            p.T.localRotation = Random.rotation;
        }

        // ---------------------------------------------------------------- frame

        static bool Wrap(ref float z)
        {
            if (z < NearZ) { z += Span; return true; }
            if (z > FarZ) { z -= Span; return true; }
            return false;
        }

        Vector3 At(float angle, float radius, float z) =>
            new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, z) + rail.Bend(Mathf.Min(z, 200f));

        public void Tick(float dt, float railSpeed)
        {
            clock += dt;

            // Every so often the alarm goes: the hall strobes red-orange for a moment.
            alarmIn -= dt;
            if (alarmIn <= 0f) { alarmIn = Random.Range(7f, 11f); alarmLeft = 1.8f; }
            float alarm = 0f;
            if (alarmLeft > 0f)
            {
                alarmLeft -= dt;
                alarm = Mathf.Abs(Mathf.Sin(clock * 9f)) * Mathf.Clamp01(alarmLeft * 2f);
            }
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = Color.Lerp(FogColor, AlarmFog, alarm * 0.7f);
            RenderSettings.fogStartDistance = 15f;
            RenderSettings.fogEndDistance = 118f;
            if (Juice.I != null) Juice.I.Cam.backgroundColor = Color.Lerp(Background, AlarmFog * 0.4f, alarm * 0.6f);

            float move = railSpeed * dt;

            for (int i = 0; i < beams.Length; i++) Slide(beams[i], move, i, 0);
            for (int i = 0; i < panels.Length; i++) Slide(panels[i], move, i, 1);
            for (int i = 0; i < trays.Length; i++) Slide(trays[i], move, i, 2);
            for (int i = 0; i < machines.Length; i++) Slide(machines[i], move, i, 3);
            for (int i = 0; i < catwalks.Length; i++) Slide(catwalks[i], move, i, 4);

            for (int i = 0; i < tanks.Length; i++)
            {
                Piece p = tanks[i];
                p.Z -= move;
                if (Wrap(ref p.Z)) DressTank(p, p.Z);
                p.T.localPosition = At(p.Angle, p.Radius, p.Z);
                // The fluid glows and dims; the thing inside turns slowly.
                Tint(p.R, Toxic * 0.75f, 0.75f + 0.25f * Mathf.Sin(clock * 1.6f + p.Phase));
                p.Joints[0].localRotation = Quaternion.Euler(0f, clock * 12f + p.Phase * 30f, Mathf.Sin(clock * 0.7f + p.Phase) * 10f);
            }

            for (int i = 0; i < arms.Length; i++)
            {
                Piece p = arms[i];
                p.Z -= move;
                if (Wrap(ref p.Z)) DressArm(p, p.Z);
                p.T.localPosition = At(p.Angle, p.Radius, p.Z);
                float t = clock * 0.9f + p.Phase;
                // Shoulder sweeps along the hall, elbow folds, the gripper works open and shut.
                p.Joints[0].localRotation = Quaternion.Euler(Mathf.Sin(t) * 35f - 20f, Mathf.Sin(t * 0.6f) * 40f, 0f);
                p.Joints[1].localRotation = Quaternion.Euler(Mathf.Sin(t * 1.3f + 1f) * 40f + 30f, 0f, 0f);
                p.Joints[2].localRotation = Quaternion.Euler(0f, clock * 90f + p.Phase * 40f, 0f);
            }

            for (int i = 0; i < belts.Length; i++)
            {
                Piece p = belts[i];
                p.Z -= move;
                if (Wrap(ref p.Z)) DressBelt(p, i, p.Z);
                p.T.localPosition = At(p.Angle, p.Radius, p.Z);
                for (int k = 0; k < p.Joints.Length; k++)
                {
                    p.Offsets[k] = Mathf.Repeat(p.Offsets[k] + p.Tilt * 4f * dt, BeltLength);
                    p.Joints[k].localPosition = new Vector3(0f, 0.7f, p.Offsets[k] - BeltLength * 0.5f);
                }
            }

            for (int i = 0; i < lights.Length; i++)
            {
                Piece p = lights[i];
                p.Z -= move;
                if (Wrap(ref p.Z)) DressLight(p, p.Z);
                p.T.localPosition = At(p.Angle, p.Radius, p.Z);
                p.T.localScale = p.Scale;
                bool on = Mathf.Repeat(clock * p.Tilt + p.Phase, 1f) < 0.45f;
                Color c = i % 3 == 0 ? Warn : HazardOrange;
                Tint(p.R, c * 3f, on || alarm > 0.5f ? 1f : 0.08f);
            }

            for (int i = 0; i < screens.Length; i++)
            {
                Piece p = screens[i];
                p.Z -= move;
                if (Wrap(ref p.Z)) DressScreen(p, p.Z);
                p.T.localPosition = At(p.Angle, p.Radius, p.Z);
                p.T.localScale = p.Scale;
                // Holograms flicker, with the odd dropout.
                float flicker = 0.55f + 0.3f * Mathf.PerlinNoise(clock * 6f, p.Phase) + (Mathf.Repeat(clock * 0.37f + p.Phase, 1f) < 0.04f ? -0.5f : 0f);
                Tint(p.R, Holo * 1.6f, Mathf.Clamp01(flicker));
            }

            for (int i = 0; i < steam.Length; i++)
            {
                Piece p = steam[i];
                p.Z -= move;
                if (Wrap(ref p.Z)) DressSteam(p, p.Z);
                // A puff swells off the wall, drifts inward a little and fades, then starts again.
                p.Phase = Mathf.Repeat(p.Phase + dt * p.Tilt, 1f);
                float u = p.Phase;
                float r = p.Radius - u * 2.5f;
                p.T.localPosition = At(p.Angle, r, p.Z);
                p.T.localScale = Vector3.one * (0.6f + u * 2.2f);
                Tint(p.R, SteamColor * 0.9f, (1f - u) * 0.8f);
            }
        }

        /// <summary>Tint a glowing piece; never a full 1, which would drop the tint and show the plain white material.</summary>
        static void Tint(Renderer r, Color c, float f) => Look.Fade(r, c, Color.black, Mathf.Clamp(f, 0f, 0.999f));

        /// <summary>Move one of the plain structural pieces and wrap it, re-dressing by its kind.</summary>
        void Slide(Piece p, float move, int i, int kind)
        {
            p.Z -= move;
            if (Wrap(ref p.Z))
            {
                float z = p.Z;
                switch (kind)
                {
                    case 0: DressBeam(p, i, z); break;
                    case 1: DressPanel(p, z); break;
                    case 2: DressTray(p, i, z); break;
                    case 3: DressMachine(p, i, z); break;
                    default: DressCatwalk(p, i, z); break;
                }
            }
            p.T.localPosition = At(p.Angle, p.Radius, p.Z);
            p.T.localScale = p.Scale;
        }
    }
}
