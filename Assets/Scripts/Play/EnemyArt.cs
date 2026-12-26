using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// What each kind of enemy is (RSG-T90): the core kind it flies and fires like, its toughness, and its look - an
    /// animated sprite with a few simple polygons working around it. The polygons are real 3D parts, so an enemy keeps
    /// some depth as it swings round the tunnel: engines that flare, blades that turn, plates and orbs that circle.
    /// </summary>
    public sealed partial class Enemy
    {
        enum Trim { None, Engines, Blades, Orbs, Plates, Halo }

        sealed class Spec
        {
            public EnemyKind Role;
            public int Hp, Points;
            public float Radius, Size, Spin;     // Spin: degrees/s for round art; 0 sways instead
            public Trim Trim;
            public Color Color, Accent;
        }

        static Spec[] specs;

        static Color Rgb(int hex) => new Color(((hex >> 16) & 255) / 255f, ((hex >> 8) & 255) / 255f, (hex & 255) / 255f);

        static Spec SpecOf(EnemyKind kind)
        {
            if (specs == null)
            {
                specs = new Spec[System.Enum.GetValues(typeof(EnemyKind)).Length];
                void Add(EnemyKind k, EnemyKind role, int hp, float radius, int points, float size, Trim trim, int color, int accent, float spin = 0f)
                    => specs[(int)k] = new Spec { Role = role, Hp = hp, Radius = radius, Points = points, Size = size, Trim = trim, Color = Rgb(color), Accent = Rgb(accent), Spin = spin };
                const EnemyKind D = EnemyKind.Drone, W = EnemyKind.Weaver, G = EnemyKind.Gunner, B = EnemyKind.Bruiser;
                Add(D, D, 1, 0.60f, 100, 2.5f, Trim.Engines, 0x59BFFF, 0xFFA030);
                Add(W, W, 2, 0.62f, 150, 2.6f, Trim.Blades, 0xD966FF, 0x7A28B8, 90f);
                Add(G, G, 2, 0.62f, 200, 2.7f, Trim.Engines, 0xFF8040, 0xFF5020);
                Add(B, B, 4, 0.80f, 400, 3.5f, Trim.Plates, 0xF24050, 0x5A6070);
                Add(EnemyKind.Satellite, EnemyKind.Satellite, 1, 0.65f, 300, 2.7f, Trim.None, 0xB3BFCC, 0x5080FF);
                Add(EnemyKind.SatelliteCore, EnemyKind.SatelliteCore, 1, 0.65f, 1000, 2.6f, Trim.Halo, 0xFFD140, 0xFFFFFF, 40f);
                Add(EnemyKind.Gold, EnemyKind.Gold, 1, 0.65f, 500, 2.3f, Trim.Halo, 0xFFD140, 0xFFE890);
                Add(EnemyKind.Bat, EnemyKind.Bat, 1, 0.58f, 150, 2.7f, Trim.None, 0x8CFF59, 0xFF3030);
                Add(EnemyKind.Whale, B, 4, 0.80f, 400, 3.6f, Trim.Orbs, 0x4D99D9, 0x5AFFE0);
                Add(EnemyKind.Angler, G, 2, 0.62f, 250, 2.8f, Trim.Orbs, 0x80FF99, 0xA0FFB0);
                Add(EnemyKind.Germ, D, 1, 0.60f, 100, 2.4f, Trim.None, 0x8CFF59, 0xD8F24A, 35f);
                Add(EnemyKind.Bug, W, 2, 0.62f, 150, 2.6f, Trim.None, 0xF2A640, 0xFF4030);
                Add(EnemyKind.Leech, G, 3, 0.62f, 250, 2.8f, Trim.None, 0xC868A8, 0xFF3F86);
                Add(EnemyKind.Pincer, W, 2, 0.65f, 150, 2.7f, Trim.Engines, 0xFFB81A, 0xFF7A20);
                Add(EnemyKind.Claw, B, 4, 0.80f, 400, 3.4f, Trim.Plates, 0xF07A30, 0x707684);
                Add(EnemyKind.Crane, G, 2, 0.62f, 200, 2.8f, Trim.Engines, 0xFFC83A, 0xFF7A20);
                Add(EnemyKind.Turret, G, 3, 0.62f, 250, 2.8f, Trim.Plates, 0xC05048, 0x6C6A76);
                Add(EnemyKind.Scrap, W, 2, 0.62f, 200, 2.7f, Trim.Orbs, 0xB890D8, 0xFFA040);
                Add(EnemyKind.Frost, W, 1, 0.58f, 150, 2.5f, Trim.Blades, 0xA8E0FF, 0x4A9CE0, 80f);
                Add(EnemyKind.Glacier, B, 5, 0.80f, 350, 3.5f, Trim.Orbs, 0x80C0F0, 0xBFE8FF);
                Add(EnemyKind.Ember, G, 2, 0.62f, 200, 2.7f, Trim.Orbs, 0xFF7A1A, 0xFFB040);
                Add(EnemyKind.Magmite, B, 5, 0.85f, 450, 3.6f, Trim.Plates, 0xFF6A20, 0x5A3430);
                Add(EnemyKind.Wasp, W, 3, 0.62f, 250, 2.7f, Trim.None, 0xFFAE14, 0xFF4020);
                Add(EnemyKind.Spore, G, 6, 0.75f, 450, 3.1f, Trim.Orbs, 0xB04CB0, 0xC0FF4C);
                Add(EnemyKind.Sentry, G, 2, 0.60f, 200, 2.6f, Trim.Halo, 0xE4E8F0, 0xFF8A1E);
                Add(EnemyKind.Mech, B, 4, 0.82f, 400, 3.5f, Trim.Engines, 0xFF9430, 0x62E0FF);
                Add(EnemyKind.Guard, G, 3, 0.70f, 250, 2.9f, Trim.Engines, 0x8790A2, 0xFF2C24);
                Add(EnemyKind.Mine, D, 2, 0.58f, 120, 2.4f, Trim.Halo, 0x9098A8, 0xFF2A20, 60f);
                // Sectors 16-20 (RSG-T91)
                Add(EnemyKind.Cog, W, 3, 0.64f, 200, 2.7f, Trim.Blades, 0xD89A48, 0x8A5A22, 110f);
                Add(EnemyKind.Welder, G, 3, 0.66f, 300, 2.8f, Trim.Orbs, 0xD08838, 0xA0E8FF);
                Add(EnemyKind.Racer, D, 2, 0.60f, 250, 2.7f, Trim.Engines, 0xE81E8C, 0x38F8FF);
                Add(EnemyKind.Enforcer, B, 6, 0.85f, 600, 3.7f, Trim.Engines, 0x5A60C0, 0x38F8FF);
                Add(EnemyKind.Wisp, W, 2, 0.58f, 200, 2.6f, Trim.Orbs, 0x4AD8FF, 0xA0F4FF);
                Add(EnemyKind.Hulk, B, 7, 0.85f, 650, 3.7f, Trim.Orbs, 0x8490A8, 0x58D8FF);
                Add(EnemyKind.Prism, G, 3, 0.62f, 300, 2.7f, Trim.Blades, 0xFFFFFF, 0xFF5AC0);
                Add(EnemyKind.Mirror, W, 4, 0.66f, 350, 2.8f, Trim.Halo, 0xCFE4FF, 0x8A6CFF);
                Add(EnemyKind.Shade, G, 3, 0.64f, 350, 2.9f, Trim.None, 0x8A3CFF, 0xFF5AE0);
                Add(EnemyKind.Herald, B, 8, 0.88f, 800, 3.8f, Trim.Blades, 0xFFB84A, 0x5A3498);
            }
            return specs[(int)kind];
        }

        Spec look;
        MeshFilter sprite;
        MeshRenderer spriteR;
        Transform trim;
        Transform[] flares;
        Vector2 bell;
        int frame = -1;
        float animOffset;
        static Mesh sightMesh, slabMesh, bladeMesh;

        void Build()
        {
            look = SpecOf(Kind);
            role = look.Role;
            color = look.Color;
            Hp = look.Hp;
            Points = look.Points;
            Radius = look.Radius * 1.5f;

            model = new GameObject("Model").transform;
            model.SetParent(transform, false);
            GameObject s = MeshKit.Make("Sprite", SpriteKit.Quad(Kind, 0), SpriteKit.Normal, model);
            sprite = s.GetComponent<MeshFilter>();
            spriteR = s.GetComponent<MeshRenderer>();
            s.transform.localScale = Vector3.one * look.Size;
            animOffset = Random.value * SpriteKit.Frames;
            BuildTrim();
            renderers = trim.GetComponentsInChildren<MeshRenderer>();
            baseMats = new Material[renderers.Length];
            for (int i = 0; i < renderers.Length; i++) baseMats[i] = renderers[i].sharedMaterial;
        }

        /// <summary>Where a kind's right-hand engine bell opens, as a share of half its size (tools/make_sprites.py draws them there).</summary>
        static Vector2 Bell(EnemyKind kind)
        {
            switch (kind)
            {
                case EnemyKind.Drone: return new Vector2(0.27f, 0.52f);
                case EnemyKind.Gunner: return new Vector2(0.30f, 0.68f);
                case EnemyKind.Pincer: return new Vector2(0.20f, 0.74f);
                case EnemyKind.Crane: return new Vector2(0.73f, 0.40f);
                case EnemyKind.Mech: return new Vector2(0.16f, 0.79f);
                case EnemyKind.Guard: return new Vector2(0.24f, 0.84f);
                case EnemyKind.Racer: return new Vector2(0.17f, 0.75f);
                case EnemyKind.Enforcer: return new Vector2(0.44f, 0.87f);
                default: return new Vector2(0.30f, 0.60f);
            }
        }

        /// <summary>The polygons around the sprite: behind it, or circling just outside its edge.</summary>
        void BuildTrim()
        {
            trim = new GameObject("Trim").transform;
            trim.SetParent(model, false);
            float r = look.Size * 0.5f;
            switch (look.Trim)
            {
                case Trim.Engines:
                    // Thrust streams out of the engine bells drawn on the sprite, toward the tunnel's centre: a needle of
                    // flame drawn out to a point, in a soft glow.
                    bell = Bell(Kind) * r;
                    flares = new Transform[4];
                    for (int i = 0; i < 2; i++)
                    {
                        float x = (i * 2 - 1) * bell.x;
                        flares[i] = Blaze.Rush(trim, look.Accent);
                        flares[i].localPosition = new Vector3(x, bell.y, 0.2f);
                        flares[i].localRotation = Quaternion.Euler(-90f, 0f, 0f);
                        flares[i + 2] = MeshKit.Child(trim, "Plume", Look.HaloCard, Look.Halo(look.Accent, 1.1f), new Vector3(x, bell.y, 0.22f), Vector3.zero).transform;
                    }
                    break;
                case Trim.Blades:
                    // Four separate hooked blades turning behind it.
                    if (bladeMesh == null)
                        bladeMesh = MeshKit.Extrude("enemy-blade", new[] { new Vector2(-0.08f, 0.5f), new Vector2(0.13f, 0.52f), new Vector2(0.17f, 0.74f), new Vector2(-0.10f, 1f), new Vector2(-0.02f, 0.78f) }, 0.1f);
                    for (int i = 0; i < 4; i++)
                        MeshKit.Child(trim, "Blade", bladeMesh, Look.Lit(look.Accent * 0.75f, 0.2f), new Vector3(0f, 0f, 0.35f), new Vector3(0f, 0f, i * 90f), r * 0.94f);
                    break;
                case Trim.Orbs:
                    // Three slivers flying escort, nose along their path.
                    for (int i = 0; i < 3; i++)
                    {
                        float a = i * Tunnel.TwoPi / 3f;
                        MeshKit.Child(trim, "Sliver", MeshKit.Octa(0.06f, 0.26f, 0.08f), Look.Glow(look.Accent, 1.8f), new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * r * 1.02f, new Vector3(0f, 0f, a * Mathf.Rad2Deg));
                    }
                    break;
                case Trim.Plates:
                    // A broken belt of armour: four spans, each of three slabs with a gap between.
                    if (slabMesh == null) slabMesh = MeshKit.Arc(0.93f, 1.02f, 0f, 15f * Mathf.Deg2Rad, 1, 0.22f);
                    for (int i = 0; i < 12; i++)
                        MeshKit.Child(trim, "Slab", slabMesh, Look.Lit(look.Accent * (i % 3 == 1 ? 0.95f : 0.7f), 0.1f), Vector3.zero, new Vector3(0f, 0f, i / 3 * 90f + 19f + i % 3 * 18f), r * 0.98f);
                    break;
                case Trim.Halo:
                    // Three short pieces of a targeting arc, never a closed ring.
                    if (sightMesh == null) sightMesh = MeshKit.Arc(0.97f, 1f, 0f, 46f * Mathf.Deg2Rad, 7, 0.03f);
                    for (int i = 0; i < 3; i++)
                    {
                        MeshKit.Child(trim, "Sight", sightMesh, Look.Glow(look.Accent, 1.5f), new Vector3(0f, 0f, 0.15f), new Vector3(0f, 0f, i * 120f), r * 0.98f);
                        float a = (i * 120f + 23f) * Mathf.Deg2Rad;
                        MeshKit.Child(trim, "Tick", MeshKit.Octa(0.025f, 0.12f, 0.03f), Look.Glow(look.Accent, 1.5f), new Vector3(Mathf.Cos(a) * r * 0.92f, Mathf.Sin(a) * r * 0.92f, 0.15f), new Vector3(0f, 0f, a * Mathf.Rad2Deg - 90f));
                    }
                    break;
            }
        }

        /// <summary>The next frame of the loop, the polygons' motion, and the way it carries itself.</summary>
        void Animate(float dt)
        {
            int f = Mathf.FloorToInt(holdT * 7f + animOffset) % SpriteKit.Frames;
            if (f != frame) { frame = f; sprite.sharedMesh = SpriteKit.Quad(Kind, f); }

            // Round art turns; the rest sways, leaning further over in a dive.
            float turn = look.Spin != 0f ? holdT * look.Spin : Mathf.Sin(holdT * 2.2f + animOffset) * (State == Phase.Dive ? 16f : 9f);
            model.rotation = Tunnel.FaceCentre(Tunnel.AngleOf(transform.position)) * Quaternion.AngleAxis(turn, Vector3.forward);
            float beat = 1f + Mathf.Sin(holdT * 5f + animOffset * 2f) * 0.035f;
            model.localScale = State == Phase.Dive ? new Vector3(0.95f, 1.08f, 1f) : new Vector3(beat, 2f - beat, 1f);

            switch (look.Trim)
            {
                case Trim.Engines:
                    float burn = (State == Phase.Hold ? 0.55f : 1.15f) * (0.8f + 0.35f * Mathf.PerlinNoise(holdT * 9f, animOffset));
                    for (int i = 0; i < 2; i++)
                    {
                        flares[i].localScale = new Vector3(0.16f, 0.16f, burn * 0.9f);
                        flares[i + 2].localScale = new Vector3(0.55f, burn * 1.5f, 1f);
                        flares[i + 2].localPosition = new Vector3((i * 2 - 1) * bell.x, bell.y + burn * 0.38f, 0.22f);
                    }
                    break;
                case Trim.Blades: trim.localRotation = Quaternion.Euler(0f, 0f, holdT * -150f - turn); break;
                case Trim.Orbs: trim.localRotation = Quaternion.Euler(0f, 0f, holdT * 120f); break;
                case Trim.Plates: trim.localRotation = Quaternion.Euler(0f, 0f, holdT * 38f); break;
                case Trim.Halo: trim.localRotation = Quaternion.Euler(Mathf.Sin(holdT * 1.7f) * 40f, Mathf.Cos(holdT * 1.3f) * 40f, 0f); break;
            }

            // A Shade fades nearly out of sight while it waits, and is solid when it strikes (RSG-T91).
            if (Kind == EnemyKind.Shade && flash <= 0f)
                Look.Fade(spriteR, new Color(1.3f, 1.3f, 1.3f, State == Phase.Hold ? 0.35f + 0.5f * Mathf.Abs(Mathf.Sin(holdT * 1.6f + animOffset)) : 1f), Color.black, 0.999f);

            if (flash > 0f)
            {
                flash -= dt;
                if (flash <= 0f) ShowFlash(false);
            }
        }

        void ShowFlash(bool on)
        {
            if (on && Kind == EnemyKind.Shade) spriteR.SetPropertyBlock(null);
            if (spriteR != null) spriteR.sharedMaterial = on ? SpriteKit.Flash : SpriteKit.Normal;
            for (int i = 0; i < renderers.Length; i++) renderers[i].sharedMaterial = on ? Look.Flash : baseMats[i];
        }

        const int SporeShots = 7;

        /// <summary>A spore pod's end: a ring of slow seeds (RSG-T72).</summary>
        void SporeBurst(Game game)
        {
            if (game == null || game.Player == null || !game.Player.Alive) return;
            float from = Random.value * Tunnel.TwoPi;
            for (int i = 0; i < SporeShots; i++)
                game.Shots.FireEnemy(transform.position, from + i * Tunnel.TwoPi / SporeShots, 11f, 0.9f);
            Effects.I.Burst(transform.position, look.Accent, 1.2f, 18, false);
        }
    }
}
