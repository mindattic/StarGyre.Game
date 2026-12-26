using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// What a rail sector flies through (RSG-T52). None keeps the open-space look of sectors 1-3. Battle is the
    /// crystal field with a war going on around it (RSG-T56), Ocean the dive to an ocean planet (RSG-T57), Gut the
    /// inside of the sea eel that swallows you (RSG-T59), Rig the sea of oil platforms (RSG-T61, Ocean's surface
    /// with the platforms on it), Graveyard the wreck-strewn aftermath of the Glass Front battle (RSG-T63), Nebula the
    /// psychedelic cloud the endless worm lives in (RSG-T65); Ice, Lava, Jungle, Facility and Labyrinth
    /// the planet and station sectors (RSG-T70..T74); Clockwork, City, Storm, Prisms and BlackHole the far frontier's
    /// (RSG-T91), which share the <see cref="Scenic"/> base and are built the first time they are flown. The last ten are
    /// the campaign's (RSG-T120). From WarTrench on they are biomes, each in its own file, which registers it with
    /// <see cref="Biomes"/> (RSG-T223); a stage keeps the scenery it had until its biome does.
    /// </summary>
    public enum Scenery { None, Battle, Ocean, Cavern, Gut, Rig, Graveyard, Nebula, Ice, Lava, Jungle, Facility, Labyrinth, Clockwork, City, Storm, Prisms, BlackHole, Canyon, Asteroids, AsteroidCanyon,
                           Bridges, Antennas, RingPlane, Reef, Bones, Cathedral, Dunes, Tollway, Spindle, Amber,
                           WarTrench, SlotCanyon, Canopy, Underpass, SaltCliffs, StoneRiver, ScrapGorge, CableGorge, Basalt, ColdStore, TransmitterNave, CaptiveStar,
                           Flywheel, BearingRace, StormSea, Foundry,
                           SignalPlain, Crevasse, Geode, Sump, PatternHall, Ossuary, Throat, AssemblyHall, GlassFront, FlakCorridor, ShatteredMoon, TruceLine, FallenLine, LightBridge }

    /// <summary>
    /// The ride on a rail (RSG-T52): instead of concentric rings, space itself streams past - drifting dust, rocks
    /// sliding by outside the orbit, or the broken walls of a cavern. The rail winds (RSG-T102): what lies ahead is
    /// drawn along a path of S-bends, climbs and dives, so distant scenery swings in toward the centre as it nears
    /// and the view reads as a turning flight. The camera banks into each turn. None of it collides or blocks shots; the hazards stay on the cone of fire, where they were.
    /// Backdrop owns it and ticks it before laying out its stars, so both use the same bend.
    /// </summary>
    public sealed class Railscape : MonoBehaviour
    {
        const int DustCount = 520;
        const int PropCount = 230;
        const float NearZ = Tunnel.CameraZ - 2f;
        const float FarSpawnMin = 140f, FarSpawnMax = 175f   /* beyond the veil (RSG-T144) */;

        sealed class Prop
        {
            public Transform T;
            public MeshFilter Filter;
            public MeshRenderer Renderer;
            public float Angle, Radius, Z, SpeedMul;
            public Vector3 Spin;
            public bool Fixed;          // cavern wall: no tumbling, it's rock face
        }

        Theme theme = new Theme();
        Vector3[] dustPos;
        float[] dustMul, dustSize;
        Vector3[] dustVerts;
        Mesh dustMesh;
        MeshRenderer dustRenderer;
        Prop[] props;
        int livePropCount;
        float bendX, bendY, clock;
        bool banking;
        Battle battle;
        Ocean ocean;
        Gut gut;
        Rig rig;
        Graveyard graveyard;
        Nebula nebula;
        Ice ice;
        Lava lava;
        Jungle jungle;
        Facility facility;
        Labyrinth labyrinth;
        float scenicBreakIn;
        Scenic scenic;
        Surrounds surrounds;     // the land, roof and fog outside the course (RSG-T174)
        Atmosphere atmosphere;   // specks, mist and shafts of light (RSG-T291)
        internal Props Dressing => dressing;
        Props dressing;          // what makes a place lived in (RSG-T310)
        readonly System.Collections.Generic.Dictionary<Scenery, Scenic> scenics = new System.Collections.Generic.Dictionary<Scenery, Scenic>();
        readonly System.Collections.Generic.Dictionary<int, Scenic> places = new System.Collections.Generic.Dictionary<int, Scenic>();     // by stage (RSG-T253)

        /// <summary>Whether the backdrop's star streaks belong in this view (not inside rock or under water).</summary>
        public bool StarsVisible => theme.Scenery == Scenery.None || theme.Scenery == Scenery.Battle || theme.Scenery == Scenery.Graveyard
                                    || theme.Scenery == Scenery.BlackHole || theme.Scenery == Scenery.Asteroids || theme.Scenery == Scenery.AsteroidCanyon
                                    || theme.Scenery == Scenery.Antennas || theme.Scenery == Scenery.RingPlane
                                    || (theme.Scenery == Scenery.Ocean && ocean.StarsVisible)
                                    || (Biomes.Of(theme)?.Stars ?? false);

        /// <summary>Multiplies the rail's speed; negative flies backwards (the expulsion, RSG-T60).</summary>
        public float SpeedScale { get; set; } = 1f;

        /// <summary>
        /// The climb out of the atmosphere (RSG-T62): the whole scene sinks by this much, more the further away it
        /// is, so the world falls away below as you rocket upward.
        /// </summary>
        public float Lift { get; set; }

        /// <summary>
        /// A fog and sky laid over whatever the scenery sets, weighted 0..1 (the ascent's black smoke and thinning
        /// air, RSG-T62). Applied after the scenery ticks, so it wins; a theme change clears the weight (RSG-T75), so
        /// whoever drives it must set it again after switching theme.
        /// </summary>
        public Color OverrideColor { get; set; }
        public float OverrideStart { get; set; } = 2f;
        public float OverrideEnd { get; set; } = 30f;
        public float OverrideWeight { get; set; }

        /// <summary>Degrees added to the camera's bank: the expulsion tumbles you (RSG-T60).</summary>
        public float SpinDeg { get; set; }

        public Ocean OceanView => ocean;
        public Theme CurrentTheme => theme;
        /// <summary>The scenery now shown, when it is one of the Scenic kind.</summary>
        internal Scenic View => scenic;
        /// <summary>The banks of fog for a district (RSG-T252): new ones come in under the haze, unless all are to change now.</summary>
        internal void Air(Surrounds.Place place, bool now) => surrounds.Shift(place, now);

        /// <summary>The ocean sector's stage, set by its level steps (RSG-T57).</summary>
        public void SetOceanPhase(OceanPhase p) { if (theme.Scenery == Scenery.Ocean) ocean.SetPhase(p); }

        /// <summary>The rail's own speed here, before any surge: what a wall that stands in the scenery comes at (RSG-T184).</summary>
        public float Pace => Mathf.Max(8f, (Active ? theme.RailSpeed : OpenSpeed) * SpeedScale);
        /// <summary>How fast the scenery moved this frame.</summary>
        public float Speed { get; private set; } = OpenSpeed;
        float steadyFor, steady;

        // ---------------------------------------------------------------- from one world to the next (RSG-T295)

        Crossing crossing;
        float reachNow = -1f;
        /// <summary>One world is going and another coming: nothing outside the course is thrown away and scattered anew.</summary>
        internal bool Between => crossing != null && crossing.Busy;
        internal bool Changing => crossing != null && crossing.Swapping;

        /// <summary>The place a stage would fly through, if it stands ready.</summary>
        internal Scenic Built(Theme t)
        {
            if (t.Scenery == Scenery.None) return null;
            if (Biomes.Owned(t.Stage)) return places.TryGetValue(t.Stage, out Scenic own) ? own : null;
            return scenics.TryGetValue(StandIn(t.Scenery), out Scenic s) && s.MadeFor == t.Stage && t.Stage > 0 ? s : null;
        }

        /// <summary>A new one, not built yet, kept away from the rail; null for a scenery that is not of the Scenic kind.</summary>
        internal Scenic Bring(Theme t, Transform under)
        {
            if (t.Scenery == Scenery.None) return null;
            bool own = Biomes.Owned(t.Stage);
            var go = new GameObject(own ? "Stage " + t.Stage : t.Scenery.ToString());
            go.transform.SetParent(under, false);
            Scenic s = own ? Biomes.MakeOwn(t.Stage, go) : Put(StandIn(t.Scenery), go);
            if (s == null) Destroy(go);
            return s;
        }

        /// <summary>It is built: from now on SetTheme finds it.</summary>
        internal void Adopt(Theme t, Scenic s)
        {
            Scenic was = null;
            if (Biomes.Owned(t.Stage)) { places.TryGetValue(t.Stage, out was); places[t.Stage] = s; }
            else { scenics.TryGetValue(StandIn(t.Scenery), out was); scenics[StandIn(t.Scenery)] = s; }
            if (was != null && was != s && was != scenic) crossing.Discard(was);
            if (s.transform.parent == transform) return;
            s.gameObject.SetActive(false);
            s.transform.SetParent(transform, false);
        }

        internal void Forget(Scenic s)
        {
            int stage = -1;
            foreach (var kv in places) if (kv.Value == s) stage = kv.Key;
            if (stage >= 0) places.Remove(stage);
            Scenery kind = Scenery.None;
            foreach (var kv in scenics) if (kv.Value == s) kind = kv.Key;
            if (kind != Scenery.None) scenics.Remove(kind);
        }

        /// <summary>Every place but the one that is showing, and its land.</summary>
        internal void LetGoOthers(Crossing to)
        {
            var others = new System.Collections.Generic.List<Scenic>();
            foreach (Scenic s in places.Values) if (s != scenic) others.Add(s);
            foreach (Scenic s in scenics.Values) if (s != scenic) others.Add(s);
            foreach (Scenic s in others) to.Discard(s);
            surrounds.LetGoOthers(to);
        }

        internal void ReadyLand(Theme t) => surrounds.Ready(t);

        /// <summary>Something solid is standing in the scenery: for as long as this is called the ride neither surges with a roll
        /// nor with the slope, so a wall that moves with the world still arrives on the beat it was sent for.</summary>
        public void Hold() => steadyFor = 0.25f;
        float easedFor;
        /// <summary>Asked for each frame by what has to be shot from afar (RSG-T309): the bends open out, so that a shot can get to it.</summary>
        public void Ease() => easedFor = 0.25f;

        public static Railscape I { get; private set; }
        public bool Active => theme.Scenery != Scenery.None;

        // The rail is a real winding path (RSG-T102): it swings left and right, climbs and dives as a sum of waves along
        // its length, and we fly along it. What lies ahead is drawn where the path goes from here, so an S-bend shows as
        // an S and slides toward you. Curl is how tightly it turns; Reach how much track one bend takes, set by speed so a
        // full left-and-right lasts about six seconds in every sector.
        const int PathSamples = 110;
        const float PathStep = 2f, OpenSpeed = 30f;
        readonly Vector2[] path = new Vector2[PathSamples + 1];
        float along = 40f, curl, flown;
        // The same path for the Skin shader, which pins patterns to strips that slide along it (RSG-T173).
        readonly Vector4[] bends = new Vector4[PathSamples + 1];
        static readonly int RailBend = Shader.PropertyToID("_RailBend"), RailRide = Shader.PropertyToID("_RailRide");

        static Vector2 PathAt(float u) => new Vector2(
            Mathf.Sin(u) + 0.3f * Mathf.Sin(u * 1.63f + 1.7f) + 1.5f * Mathf.Sin(u * 0.41f + 0.6f),
            0.75f * Mathf.Sin(u * 0.79f + 2.1f) + 0.25f * Mathf.Sin(u * 1.37f) + 0.9f * Mathf.Sin(u * 0.33f + 4f));
        static Vector2 SlopeAt(float u) => new Vector2(
            Mathf.Cos(u) + 0.489f * Mathf.Cos(u * 1.63f + 1.7f) + 0.615f * Mathf.Cos(u * 0.41f + 0.6f),
            0.593f * Mathf.Cos(u * 0.79f + 2.1f) + 0.343f * Mathf.Cos(u * 1.37f) + 0.297f * Mathf.Cos(u * 0.33f + 4f));
        static Vector2 CurveAt(float u) => new Vector2(
            -Mathf.Sin(u) - 0.797f * Mathf.Sin(u * 1.63f + 1.7f) - 0.252f * Mathf.Sin(u * 0.41f + 0.6f),
            -0.468f * Mathf.Sin(u * 0.79f + 2.1f) - 0.469f * Mathf.Sin(u * 1.37f) - 0.098f * Mathf.Sin(u * 0.33f + 4f));

        float ReachHere => Mathf.Max(26f, Active ? theme.RailSpeed : OpenSpeed);
        float Reach => reachNow > 0f ? reachNow : ReachHere;

        /// <summary>Which way, and how sharply, the rail is turning at depth z.</summary>
        public Vector2 TurnAhead(float z) => CurveAt(along + (z - Tunnel.CameraZ) / Reach);

        void FollowPath(float dt, float speed)
        {
            reachNow = reachNow > 0f ? Mathf.MoveTowards(reachNow, ReachHere, dt * 7f) : ReachHere;       // never at a jump: the whole way ahead would jump with it (RSG-T295)
            float reach = Reach;
            along += speed / reach * dt;
            flown += speed * dt;
            float want = Active ? 0.0032f + 0.0042f * theme.RailBend + 0.0014f * theme.RailSwoop : 0.0075f;
            if ((easedFor -= dt) > 0f) want *= 0.45f;
            curl = Mathf.Lerp(curl, want, 1f - Mathf.Exp(-dt * 0.8f));
            float size = curl * reach * reach;
            Vector2 here = PathAt(along), slope = SlopeAt(along);
            for (int i = 0; i <= PathSamples; i++)
            {
                float u = i * PathStep / reach;
                path[i] = (PathAt(along + u) - here - slope * u) * size;
            }
            for (int i = 0; i <= PathSamples; i++) bends[i] = Bend(Tunnel.CameraZ + i * PathStep);
            Shader.SetGlobalVectorArray(RailBend, bends);
            Shader.SetGlobalVector(RailRide, new Vector4(flown, Tunnel.CameraZ, PathStep, 0f));
            // The turn right here, on the scale the bank and the sway have always used.
            Vector2 turn = CurveAt(along) * (curl / 0.0032f);
            bendX = turn.x;
            bendY = turn.y;
        }

        /// <summary>Sideways offset of the rail at depth z: zero at the camera, then wherever the path winds to.</summary>
        public Vector3 Bend(float z)
        {
            float d = Mathf.Max(0f, z - Tunnel.CameraZ);
            float at = Mathf.Min(d / PathStep, PathSamples - 1.001f);
            int i = (int)at;
            Vector2 p = Vector2.LerpUnclamped(path[i], path[i + 1], d / PathStep - i);   // past the last sample it runs on straight
            return new Vector3(p.x, p.y - (Active ? Lift * (0.3f + d * 0.02f) : 0f), 0f);
        }

        void Awake()
        {
            I = this;
            dustPos = new Vector3[DustCount];
            dustMul = new float[DustCount];
            dustSize = new float[DustCount];
            for (int i = 0; i < DustCount; i++) SpawnDust(i, Random.Range(NearZ + 1f, FarSpawnMax));
            dustVerts = new Vector3[DustCount * 4];
            var idx = new int[DustCount * 6];
            for (int i = 0; i < DustCount; i++)
            {
                int v = i * 4, t = i * 6;
                idx[t] = v; idx[t + 1] = v + 1; idx[t + 2] = v + 2;
                idx[t + 3] = v; idx[t + 4] = v + 2; idx[t + 5] = v + 3;
            }
            dustMesh = new Mesh { name = "dust" };
            dustMesh.MarkDynamic();
            dustMesh.vertices = dustVerts;
            dustMesh.triangles = idx;
            dustMesh.bounds = new Bounds(new Vector3(0, 0, 60), new Vector3(240, 240, 240));
            dustRenderer = MeshKit.Make("Dust", dustMesh, Look.Glow(theme.Dust, 0.8f), transform).GetComponent<MeshRenderer>();
            dustRenderer.enabled = false;

            props = new Prop[PropCount];
            for (int i = 0; i < PropCount; i++)
            {
                GameObject go = MeshKit.Make("Prop" + i, Stones.Mesh(1f, 1, 0.3f, i % 6), Look.Lit(theme.Rock), transform);
                props[i] = new Prop { T = go.transform, Filter = go.GetComponent<MeshFilter>(), Renderer = go.GetComponent<MeshRenderer>() };
                go.SetActive(false);
            }

            surrounds = new GameObject("Surrounds").AddComponent<Surrounds>();
            surrounds.transform.SetParent(transform, false);
            surrounds.Init(this);
            crossing = new GameObject("Crossing").AddComponent<Crossing>();
            crossing.transform.SetParent(transform, false);
            crossing.Init(this);
            atmosphere = new GameObject("Atmosphere").AddComponent<Atmosphere>();
            atmosphere.transform.SetParent(transform, false);
            atmosphere.Init(this);
            dressing = Props.Create(this);
            battle = new GameObject("Battle").AddComponent<Battle>();
            battle.transform.SetParent(transform, false);
            battle.Init(this);
            battle.Show(false);
            ocean = new GameObject("Ocean").AddComponent<Ocean>();
            ocean.transform.SetParent(transform, false);
            ocean.Init(this);
            ocean.Show(false);
            gut = new GameObject("Gut").AddComponent<Gut>();
            gut.transform.SetParent(transform, false);
            gut.Init(this);
            gut.Show(false);
            rig = new GameObject("Rig").AddComponent<Rig>();
            rig.transform.SetParent(transform, false);
            rig.Init(this);
            rig.Show(false);
            graveyard = new GameObject("Graveyard").AddComponent<Graveyard>();
            graveyard.transform.SetParent(transform, false);
            graveyard.Init(this);
            graveyard.Show(false);
            nebula = new GameObject("Nebula").AddComponent<Nebula>();
            nebula.transform.SetParent(transform, false);
            nebula.Init(this);
            nebula.Show(false);
            ice = new GameObject("Ice").AddComponent<Ice>();
            ice.transform.SetParent(transform, false);
            ice.Init(this);
            ice.Show(false);
            lava = new GameObject("Lava").AddComponent<Lava>();
            lava.transform.SetParent(transform, false);
            lava.Init(this);
            lava.Show(false);
            jungle = new GameObject("Jungle").AddComponent<Jungle>();
            jungle.transform.SetParent(transform, false);
            jungle.Init(this);
            jungle.Show(false);
            facility = new GameObject("Facility").AddComponent<Facility>();
            facility.transform.SetParent(transform, false);
            facility.Init(this);
            facility.Show(false);
            labyrinth = new GameObject("Labyrinth").AddComponent<Labyrinth>();
            labyrinth.transform.SetParent(transform, false);
            labyrinth.Init(this);
            labyrinth.Show(false);
        }

        public void SetTheme(Theme t)
        {
            if (!Changing) { crossing.Drop(); reachNow = -1f; }
            theme = t;
            dustRenderer.enabled = Active && (t.Scenery == Scenery.Battle || t.Scenery == Scenery.Cavern);   // the ocean brings its own spray and bubbles
            dustRenderer.sharedMaterial = Look.Glow(t.Dust, 0.85f);
            switch (t.Scenery)
            {
                case Scenery.Battle: livePropCount = 90; break;
                case Scenery.Cavern: livePropCount = Biomes.Owned(t.Stage) ? 0 : 215; break;
                default: livePropCount = 0; break;
            }
            for (int i = 0; i < PropCount; i++)
            {
                Prop p = props[i];
                bool live = i < livePropCount;
                p.T.gameObject.SetActive(live);
                if (live) Dress(p, i, Random.Range(NearZ + 4f, FarSpawnMax));
            }
            surrounds.SetTheme(t);
            atmosphere.SetTheme(t);
            battle.Show(t.Scenery == Scenery.Battle);
            ocean.Show((t.Scenery == Scenery.Ocean || t.Scenery == Scenery.Rig) && !Biomes.Owned(t.Stage));
            // The rig sector rides the sea already in place: a second Skim skips the levelling-out and the planet.
            if (t.Scenery == Scenery.Rig && !Biomes.Owned(t.Stage)) { ocean.SetPhase(OceanPhase.Skim); ocean.SetPhase(OceanPhase.Skim); }
            gut.Show(t.Scenery == Scenery.Gut && !Biomes.Owned(t.Stage));
            rig.Show(t.Scenery == Scenery.Rig && !Biomes.Owned(t.Stage));
            graveyard.Show(t.Scenery == Scenery.Graveyard && !Biomes.Owned(t.Stage));
            nebula.Show(t.Scenery == Scenery.Nebula && !Biomes.Owned(t.Stage));
            ice.Show(t.Scenery == Scenery.Ice && !Biomes.Owned(t.Stage));
            lava.Show(t.Scenery == Scenery.Lava && !Biomes.Owned(t.Stage));
            jungle.Show(t.Scenery == Scenery.Jungle && !Biomes.Owned(t.Stage));
            facility.Show(t.Scenery == Scenery.Facility && !Biomes.Owned(t.Stage));
            labyrinth.Show(t.Scenery == Scenery.Labyrinth && !Biomes.Owned(t.Stage));
            if (scenic != null && !crossing.Keeps(scenic)) scenic.Show(false);
            scenic = Active && Biomes.Owned(t.Stage) ? PlaceOf(t.Stage) : ScenicFor(t.Scenery);
            if (scenic != null) scenic.Show(true);
            dressing.SetTheme(t);
            Lift = 0f;
            // RSG-T75: quitting mid-ascent left the soot fog on for every later sector. The ascent's own loop sets the
            // weight again in the same step it switches theme, so clearing it here costs it nothing.
            OverrideWeight = 0f;
            SpeedScale = 1f;
            if (SpinDeg != 0f && Juice.I != null) { Juice.I.ShiftRoll(SpinDeg); SpinDeg = 0f; }
            if (!Active)
            {
                bendX = bendY = 0f;
                if (Juice.I != null) Juice.I.Sway = Vector3.zero;
                if (banking && Juice.I != null) Juice.I.Bank = 0f;
                banking = false;
            }
        }

        /// <summary>The place one stage has to itself, built on first use (RSG-T253).</summary>
        Scenic PlaceOf(int stage)
        {
            if (places.TryGetValue(stage, out Scenic s)) return s;
            var go = new GameObject("Stage " + stage);
            go.transform.SetParent(transform, false);
            Stones.For(stage);
            s = Biomes.MakeOwn(stage, go);
            s.Init(this);
            return places[stage] = s;
        }

        /// <summary>The frontier sectors' scenery, built on first use (RSG-T91); null for every other kind.</summary>
        Scenic ScenicFor(Scenery kind)
        {
            kind = StandIn(kind);
            if (scenics.TryGetValue(kind, out Scenic s)) return s;
            var go = new GameObject(kind.ToString());
            go.transform.SetParent(transform, false);
            s = Put(kind, go);
            if (s == null) { Destroy(go); return null; }
            s.Init(this);
            scenics[kind] = s;
            return s;
        }

        static Scenic Put(Scenery kind, GameObject go)
        {
            Scenic s;
            switch (kind)
            {
                case Scenery.Clockwork: s = go.AddComponent<Clockwork>(); break;
                case Scenery.City: s = go.AddComponent<City>(); break;
                case Scenery.Storm: s = go.AddComponent<Storm>(); break;
                case Scenery.Prisms: s = go.AddComponent<Prisms>(); break;
                case Scenery.BlackHole: s = go.AddComponent<BlackHole>(); break;
                case Scenery.Canyon: s = go.AddComponent<Canyon>(); break;
                case Scenery.Asteroids: s = go.AddComponent<Asteroids>(); break;
                case Scenery.AsteroidCanyon: s = go.AddComponent<AsteroidCanyon>(); break;
                case Scenery.Cathedral: s = go.AddComponent<Cathedral>(); break;
                case Scenery.Spindle: s = go.AddComponent<Spindle>(); break;
                case Scenery.Tollway: s = go.AddComponent<Tollway>(); break;
                case Scenery.Bridges: s = go.AddComponent<Bridges>(); break;
                case Scenery.Amber: s = go.AddComponent<Amber>(); break;
                case Scenery.Antennas: s = go.AddComponent<Antennas>(); break;
                case Scenery.Dunes: s = go.AddComponent<Dunes>(); break;
                case Scenery.Reef: s = go.AddComponent<Reef>(); break;
                case Scenery.Bones: s = go.AddComponent<Bones>(); break;
                case Scenery.RingPlane: s = go.AddComponent<RingPlane>(); break;
                default:
                    s = Biomes.Make(kind, go);
                    break;
            }
            return s;
        }

        /// <summary>
        /// What is shown for a scenery still to be made (RSG-T120). Make one: add it to ScenicFor, take its line out here,
        /// and say in StarsVisible and StageKit.OpenSky whether the stars show through it.
        /// </summary>
        static Scenery StandIn(Scenery kind)
        {
            switch (kind)
            {
                default: return kind;
            }
        }

        void SpawnDust(int i, float z)
        {
            // Dust fills the whole view, the middle of the tunnel included: it is what tells you you're moving.
            float a = Random.value * Tunnel.TwoPi;
            float r = Mathf.Sqrt(Random.value) * 26f + 0.5f;
            dustPos[i] = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z);
            dustMul[i] = Random.Range(0.8f, 1.25f);
            dustSize[i] = Random.Range(0.035f, 0.11f);
        }

        /// <summary>Give a prop its shape, place and spin for the current scenery.</summary>
        void Dress(Prop p, int i, float z)
        {
            p.Z = z;
            p.Angle = Random.value * Tunnel.TwoPi;
            p.SpeedMul = 1f;
            p.Fixed = false;
            Vector3 scale;
            Mesh mesh;
            Material mat;
            switch (theme.Scenery)
            {
                case Scenery.Battle:
                {
                    // What the war leaves behind: torn plate and burnt frames, with a few of the front's crystals among
                    // them, all well outside the ring. Scenery only - the crystals you can hit are the hazards.
                    p.Radius = Random.Range(17f, 48f);
                    float sz;
                    if (i % 4 == 0)
                    {
                        sz = Random.Range(0.6f, 1.8f);
                        scale = new Vector3(sz * 0.6f, sz * Random.Range(1.2f, 2f), sz * 0.6f);
                        mesh = MeshKit.Octa(1f, 1f, 1f);
                        Color c = Random.value < 0.5f ? theme.Rock : theme.Accent;
                        mat = Skins.Of(Surface.Ice, Shade(c * 0.6f, 0.15f), 3f, 0.12f, c * 0.5f);
                    }
                    else
                    {
                        sz = Random.value < 0.8f ? Random.Range(0.4f, 1.3f) : Random.Range(1.6f, 3.4f);
                        scale = new Vector3(sz * Random.Range(0.8f, 2.4f), sz * Random.Range(0.5f, 1.4f), sz * Random.Range(0.1f, 0.5f));
                        mesh = i % 3 == 0 ? MeshKit.Prism(5, 0.7f, 1f) : MeshKit.Box(Vector3.one);
                        mat = Skins.Of(Surface.Plate, Shade(i % 2 == 0 ? new Color(0.2f, 0.12f, 0.13f) : new Color(0.13f, 0.16f, 0.22f), 0.2f), 2.5f, 0.05f);
                    }
                    p.SpeedMul = Random.Range(0.8f, 1.1f);
                    p.Spin = Random.insideUnitSphere * Mathf.Lerp(50f, 8f, sz / 9f);
                    break;
                }
                default: // Cavern
                {
                    // An uneven rock tube: lumps, spikes reaching in from the walls, and the odd glowing crystal.
                    p.Fixed = true;
                    p.Spin = Vector3.zero;
                    float wobble = Mathf.PerlinNoise(p.Angle * 0.8f, z * 0.03f + i * 0.01f);
                    p.Radius = 16.5f + wobble * 6f;
                    float roll = Random.value;
                    if (roll < 0.62f)
                    {
                        float c = Random.Range(2.8f, 5f);
                        scale = new Vector3(c * Random.Range(0.8f, 1.3f), c * Random.Range(0.5f, 0.8f), c * Random.Range(0.9f, 1.6f));
                        mesh = Stones.Mesh(1f, 1, 0.38f, i % 6);
                        mat = Skins.Of(Surface.Rock, Shade(theme.Rock * 0.62f, 0.22f), 9f);
                    }
                    else if (roll < 0.9f)
                    {
                        // Tips stop short of the orbit so nothing scenic ever sits over the ship.
                        float h = Mathf.Min(Random.Range(3f, 7f), p.Radius - 11f);
                        scale = new Vector3(Random.Range(0.9f, 1.6f), h, Random.Range(0.9f, 1.6f));
                        mesh = MeshKit.Pyramid(5, 1f, 1f);
                        mat = Skins.Of(Surface.Rock, Shade(theme.Rock * 0.62f, 0.18f), 7f);
                        p.Radius += 1.5f;   // its base sits in the wall, its tip reaches toward you
                    }
                    else
                    {
                        float c = Random.Range(0.6f, 1.4f);
                        scale = new Vector3(c * 0.6f, c * 1.8f, c * 0.6f);
                        mesh = MeshKit.Octa(1f, 1f, 1f);
                        mat = Look.Glow(theme.Accent, Random.Range(1.2f, 2.2f));
                        p.Radius -= 1f;
                    }
                    break;
                }
            }
            p.Filter.sharedMesh = mesh;
            p.Renderer.sharedMaterial = mat;
            p.T.localScale = scale;
            if (p.Fixed)
            {
                // Point +Y (a spike's tip) at the rail's axis, with a little lean.
                p.T.localRotation = Quaternion.Euler(Random.Range(-15f, 15f), Random.Range(-25f, 25f), p.Angle * Mathf.Rad2Deg + 90f + Random.Range(-18f, 18f));
            }
            else p.T.localRotation = Random.rotation;
        }

        static Color Shade(Color c, float spread)
        {
            float k = 1f + Random.Range(-spread, spread);
            return new Color(Mathf.Clamp01(c.r * k), Mathf.Clamp01(c.g * k), Mathf.Clamp01(c.b * k));
        }

        /// <summary>Advance the rail: the bend, the dust and the props. speedBoost is the backdrop's (a roll surges it).</summary>
        public void Tick(float dt, float speedBoost)
        {
            clock += dt;

            // How fast the ride is going: quicker into each drop, slower up each climb.
            float surge = 1f + 0.3f * theme.RailSwoop * Mathf.Clamp(-bendY * 0.5f, -0.6f, 1f);
            steadyFor -= dt;
            steady = Mathf.MoveTowards(steady, steadyFor > 0f ? 1f : 0f, dt * 3f);
            float speed = (Active ? theme.RailSpeed : OpenSpeed) * Mathf.Lerp(speedBoost * surge, 1f, steady) * SpeedScale;
            Speed = speed;
            FollowPath(dt, speed);
            if (Juice.I != null)
            {
                Juice.I.Bank = Mathf.Clamp(-bendX * (9f + 4f * theme.RailSwoop), -30f, 30f) + SpinDeg;
                // The car you ride heaves with the track: up into a climb, dropping into a dive.
                Juice.I.Sway = new Vector3(-bendX * 0.3f, bendY * 0.4f, 0f) * theme.RailSwoop;
                banking = true;
            }
            if (AudioHub.I != null) AudioHub.I.Place.In(theme.Stage, scenic?.Here);
            crossing.Before(dt, speed);
            if (!Active) { crossing.After(dt, speed); surrounds.Tick(dt, speed); atmosphere.Tick(dt, speed); dressing.Tick(dt, speed); return; }

            if (theme.Scenery == Scenery.Battle) battle.Tick(dt, speed);
            if ((theme.Scenery == Scenery.Ocean || theme.Scenery == Scenery.Rig) && !Biomes.Owned(theme.Stage)) ocean.Tick(dt, speed);
            if (theme.Scenery == Scenery.Gut && !Biomes.Owned(theme.Stage)) gut.Tick(dt, speed);
            if (theme.Scenery == Scenery.Rig && !Biomes.Owned(theme.Stage)) rig.Tick(dt, speed);
            if (theme.Scenery == Scenery.Graveyard && !Biomes.Owned(theme.Stage)) graveyard.Tick(dt, speed);
            if (theme.Scenery == Scenery.Nebula && !Biomes.Owned(theme.Stage)) nebula.Tick(dt, speed);
            if (theme.Scenery == Scenery.Ice && !Biomes.Owned(theme.Stage)) ice.Tick(dt, speed);
            if (theme.Scenery == Scenery.Lava && !Biomes.Owned(theme.Stage)) lava.Tick(dt, speed);
            if (theme.Scenery == Scenery.Jungle && !Biomes.Owned(theme.Stage)) jungle.Tick(dt, speed);
            if (theme.Scenery == Scenery.Facility && !Biomes.Owned(theme.Stage)) facility.Tick(dt, speed);
            if (theme.Scenery == Scenery.Labyrinth && !Biomes.Owned(theme.Stage)) labyrinth.Tick(dt, speed);
            if (scenic != null) scenic.Tick(dt, speed);
            crossing.After(dt, speed);
            if (OverrideWeight > 0f)
            {
                float w = Mathf.Clamp01(OverrideWeight);
                RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, OverrideColor, w);
                RenderSettings.fogStartDistance = Mathf.Lerp(RenderSettings.fogStartDistance, OverrideStart, w);
                RenderSettings.fogEndDistance = Mathf.Lerp(RenderSettings.fogEndDistance, OverrideEnd, w);
                if (Juice.I != null) Juice.I.Cam.backgroundColor = Color.Lerp(Juice.I.Cam.backgroundColor, OverrideColor, w);
            }

            surrounds.Tick(dt, speed);
            atmosphere.Tick(dt, speed);
            dressing.Tick(dt, speed);

            for (int i = 0; i < DustCount && dustRenderer.enabled; i++)
            {
                Vector3 p = dustPos[i];
                p.z -= speed * dustMul[i] * dt;
                if (p.z < NearZ) { SpawnDust(i, Random.Range(FarSpawnMin, FarSpawnMax)); p = dustPos[i]; }
                dustPos[i] = p;
                Vector3 at = p + Bend(p.z);
                // A short streak along the flight line: longer the faster the rail runs.
                float len = Mathf.Clamp(speed * dustMul[i] * 0.012f, 0.08f, 2.2f);
                Vector3 tail = at + new Vector3(0f, 0f, len) + (Bend(p.z + len) - Bend(p.z));
                Vector3 radial = new Vector3(at.x, at.y, 0f);
                radial = radial.sqrMagnitude > 1e-4f ? radial.normalized : Vector3.right;
                Vector3 side = new Vector3(-radial.y, radial.x, 0f) * dustSize[i];
                Vector3 up = radial * dustSize[i];
                int v = i * 4;
                dustVerts[v] = at - side - up; dustVerts[v + 1] = at + side - up; dustVerts[v + 2] = dustVerts[v + 3] = tail + up;   // to a point (RSG-T99)
            }
            dustMesh.vertices = dustVerts;

            for (int i = 0; i < livePropCount; i++)
            {
                Prop p = props[i];
                p.Z -= speed * p.SpeedMul * dt;
                if (p.Z < NearZ - 6f) Dress(p, i, Random.Range(FarSpawnMin, FarSpawnMax));
                Vector3 basePos = new Vector3(Mathf.Cos(p.Angle) * p.Radius, Mathf.Sin(p.Angle) * p.Radius, p.Z);
                p.T.localPosition = basePos + Bend(p.Z);
                if (!p.Fixed) p.T.Rotate(p.Spin * dt, Space.Self);
            }

            // Now and then a crystal near the rail bursts apart in a stray shot (scenery, RSG-T56).
            if (theme.Scenery == Scenery.Battle)
            {
                scenicBreakIn -= dt;
                if (scenicBreakIn <= 0f && livePropCount > 0)
                {
                    scenicBreakIn = Random.Range(0.9f, 2.5f);
                    Prop p = props[Random.Range(0, livePropCount)];
                    if (p.Z > 15f && p.Z < 80f)
                    {
                        Effects.I.Burst(p.T.localPosition, theme.Accent, Mathf.Clamp(p.T.localScale.y, 2f, 6f), 14, false);
                        AudioHub.I.Play(Sfx.Boom, 0.1f, 1.4f);
                        Dress(p, System.Array.IndexOf(props, p), Random.Range(FarSpawnMin, FarSpawnMax));
                    }
                }
            }
        }
    }
}
