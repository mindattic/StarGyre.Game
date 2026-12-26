using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Rock, ice, sand or salt across the lane that you dig through (RSG-T309). Your shots break a way open ahead of you: each one that
    /// lands drives the hole on along the line you are flying, so keep to one line and it is through before you arrive. Hard seams
    /// take more. What is left standing is as solid as it looks: <see cref="Solid"/> holds the ship to the triangles drawn here, and is
    /// told whenever they change. Pieces cut off from the walls and the ground fall and break up; sand runs down to its angle of rest,
    /// but never back into a hole. Openings, thin places and things buried in it are the quicker or the richer ways.
    /// </summary>
    public sealed class Dig : Fixture
    {
        public enum Prize { Capsule, Crystals }
        public struct Buried { public Prize What; public float Angle; }

        sealed class Find { public Prize What; public float Z; public Transform Sign, Core; public bool Taken; }
        sealed class Lump { public Transform T; public Mesh Mesh; public Vector3 Vel, Spin; public float Left, Size; }

        // A shot of the plain laser does what the shape says; plasma nearly twice that, and it leaves the edges fused.
        const float Plasma = 1.7f;
        const int Lumps = 5;

        static readonly List<Dig> live = new List<Dig>();
        static readonly Stack<DigField> spare = new Stack<DigField>();
        static DigField offcut;

        DigField field;
        DigShape shape;
        Material[] skins;
        Color dust;
        Buried[] buried;
        Transform[] blocks;
        Mesh[] meshes;
        MeshRenderer[] drawn;
        readonly List<Find> finds = new List<Find>();
        readonly Lump[] lumps = new Lump[Lumps];
        bool filled, laid, dug, passed;
        int hanging = -1, redraws;
        float runs, trickle, lane = float.NaN;

        /// <summary>skins: as it lies, fresh cut, hard, fused. Up to three of these can be in play.</summary>
        public static Dig Create(Game g, string name, DigShape shape, Material[] skins, Color dust, float speed, params Buried[] buried)
        {
            var go = new GameObject(name);
            go.transform.SetParent(g.HazardRoot, false);
            var d = go.AddComponent<Dig>();
            d.shape = shape;
            d.skins = skins;
            d.dust = dust;
            d.buried = buried;
            d.field = spare.Count > 0 ? spare.Pop() : new DigField();
            d.field.Begin(shape);
            d.blocks = new Transform[d.field.BlocksX * d.field.BlocksY];
            d.meshes = new Mesh[d.blocks.Length];
            d.drawn = new MeshRenderer[d.blocks.Length];
            d.Join(speed);
            live.Add(d);
            DigDust.Ready();
            return d;
        }

        /// <summary>Once, as the game starts: the first use of all this costs a few hundredths of a second, which must not fall in a fight.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Warm()
        {
            offcut = new DigField();
            var f = new DigField();
            f.Begin(new DigShape { Of = DigShape.Grain.Sand, Crest = 4f });
            f.Fill(99);
            f.Bore(new Vector3(0f, -8f, -2f), -1.5f, 1f, false);
            f.Burst(new Vector3(4f, -8f, 0f), 2f, false);
            f.Slump(300, 30, out _);
            while (!f.Search(30000) && f.Searching) { }
            f.Loose(0, 0, offcut, out _);
            f.Draw(1, 1, false);
            f.ShotsLeft(0f, out _);
            spare.Push(f);
        }

        void OnDestroy()
        {
            live.Remove(this);
            if (field != null) { spare.Push(field); field = null; }
            if (meshes != null) foreach (Mesh m in meshes) if (m != null) Destroy(m);
            foreach (Lump l in lumps) if (l != null && l.Mesh != null) Destroy(l.Mesh);
        }

        /// <summary>It stands true to size in the world: its grid is in world units.</summary>
        protected override void Settle()
        {
            base.Settle();
            transform.localScale = Vector3.one;
        }

        float Half => shape.Thick * 0.5f;

        // ---------------------------------------------------------------- frame

        public override void Tick(float dt, Game game)
        {
            Fly(dt);
            if (Railscape.I != null && Depth > 0f) Railscape.I.Ease();       // a shot has to be able to reach it round the bends
            if (!laid) Lay();
            else
            {
                Crumble(dt);
                Redraw(2);
            }
            Fall(dt);
            Glint();
            foreach (Find f in finds) Uncover(f, game);
            if (!passed && Depth < -Half - 2f)
            {
                passed = true;
                if (dug && game.Player.Alive) { AudioHub.I.Play(Sfx.WallPass, 0.7f, 0.85f); game.AddScore(500, game.Player.Position); Juice.I.Shake(0.12f); }
            }
            if (Depth < Tunnel.CameraZ - 3f - Half - 4f) Remove();
        }

        /// <summary>It is worked out a little each frame while the haze still hides it.</summary>
        void Lay()
        {
            if (!filled) { filled = field.Fill(9); return; }
            bool loose = field.Search(30000);
            if (loose) for (int i = 0; i < blocks.Length; i++) field.Loose(i % field.BlocksX, i / field.BlocksX, null, out _);
            else if (field.Searching) return;
            for (int i = 0; i < blocks.Length; i++)
            {
                meshes[i] = new Mesh { name = "dig" };
                meshes[i].MarkDynamic();
                GameObject go = MeshKit.Make("Dug " + shape.Of, meshes[i], skins[0], transform);
                blocks[i] = go.transform;
                drawn[i] = go.GetComponent<MeshRenderer>();
                drawn[i].sharedMaterials = skins;
                drawn[i].enabled = false;
                field.Dirty[i] = 1;
            }
            laid = true;
            foreach (Buried b in buried) Bury(b);
            if (SelfTest.Active) Say();
        }

        /// <summary>What hangs on nothing comes down; sand runs.</summary>
        void Crumble(float dt)
        {
            if (hanging >= 0)
            {
                // One block of the loose stuff a frame, each a piece that falls by itself.
                bool sand = shape.Of == DigShape.Grain.Sand, far = Depth > 36f && !sand;
                while (hanging < blocks.Length)
                {
                    int i = hanging++;
                    int n = field.Loose(i % field.BlocksX, i / field.BlocksX, far ? offcut : null, out Vector3 mid);
                    if (n == 0) continue;
                    if (far && n > 9) { if (Break(i, mid, n)) redraws++; }
                    else DigDust.Puff(transform.TransformPoint(mid), dust, Mathf.Min(2.4f, 0.8f + n * 0.02f), Mathf.Min(14, 3 + n / 5), Rush);
                    break;
                }
                if (hanging >= blocks.Length) hanging = -1;
                return;
            }
            if (shape.Of == DigShape.Grain.Sand && field.Running && Depth > 10f)
            {
                int lost = field.Slump(300, 30, out Vector3 at);
                runs -= dt;
                if (lost > 0 && runs <= 0f) { runs = 0.05f; DigDust.Run(transform.TransformPoint(at), dust, 4, Rush); }
            }
            if (field.Search(5000)) hanging = 0;
        }

        /// <summary>The blocks that changed, those that were shot at first: so many a frame.</summary>
        void Redraw(int most)
        {
            most -= redraws;
            redraws = 0;
            for (int pass = 2; pass > 0; pass--)
                for (int i = 0; i < blocks.Length && most > 0; i++)
                {
                    if (field.Dirty[i] != pass) continue;
                    field.Dirty[i] = 0;
                    most--;
                    field.Draw(i % field.BlocksX, i / field.BlocksX, false);
                    Vector3 low = field.Low + new Vector3(i % field.BlocksX, i / field.BlocksX, 0f) * (DigField.Block * DigField.Cell) - Vector3.one * DigField.Cell;
                    Vector3 size = new Vector3(DigField.Block + 2, DigField.Block + 2, field.NZ + 1) * DigField.Cell;
                    Show(meshes[i], drawn[i], new Bounds(low + size * 0.5f, size));
                }
        }

        static void Show(Mesh m, MeshRenderer r, Bounds b)
        {
            int n = DigField.Verts, faces = DigField.Start[DigField.Skins];
            r.enabled = faces > 0;
            m.Clear();
            if (faces > 0)
            {
                m.SetVertices(DigField.V, 0, n);
                m.SetNormals(DigField.N, 0, n);
                m.subMeshCount = DigField.Skins;
                for (int s = 0; s < DigField.Skins; s++) m.SetTriangles(DigField.T, DigField.Start[s], DigField.Start[s + 1] - DigField.Start[s], s, false);
                m.bounds = b;
            }
            StarGyre.Solid.Changed(m, DigField.V, n, DigField.T, faces);
        }

        // ---------------------------------------------------------------- pieces

        /// <summary>A piece that has come away, cut from the block it was in. Gone to grit long before it could reach the ship.</summary>
        bool Break(int block, Vector3 mid, int cells)
        {
            Lump l = null;
            for (int i = 0; i < Lumps && l == null; i++)
            {
                if (lumps[i] == null)
                {
                    lumps[i] = new Lump { Mesh = new Mesh { name = "fallen" } };
                    lumps[i].Mesh.MarkDynamic();
                    GameObject go = MeshKit.Make("Fallen " + shape.Of, lumps[i].Mesh, skins[0], transform);
                    go.GetComponent<MeshRenderer>().sharedMaterials = skins;
                    lumps[i].T = go.transform;
                }
                if (lumps[i].Left <= 0f) l = lumps[i];
            }
            if (l == null) { DigDust.Puff(transform.TransformPoint(mid), dust, 2f, 10, Rush); return false; }
            offcut.Draw(block % field.BlocksX, block / field.BlocksX, true);
            float size = 0.5f;
            for (int i = 0; i < DigField.Verts; i++) { DigField.V[i] -= mid; size = Mathf.Max(size, DigField.V[i].sqrMagnitude); }
            l.Size = Mathf.Sqrt(size);
            l.T.gameObject.SetActive(true);
            Show(l.Mesh, l.T.GetComponent<MeshRenderer>(), new Bounds(Vector3.zero, Vector3.one * (l.Size * 2f)));
            l.T.localPosition = mid;
            l.T.localRotation = Quaternion.identity;
            l.Left = 1.1f;
            Vector2 outward = ((Vector2)mid).normalized;
            l.Vel = new Vector3(outward.x * 1.6f, -1f, -1.2f);
            l.Spin = new Vector3(Random.Range(-60f, 60f), Random.Range(-30f, 30f), Random.Range(-50f, 50f)) / Mathf.Max(1f, l.Size * 0.6f);
            DigDust.Puff(transform.TransformPoint(mid), dust, 1.6f, 6, Rush);
            return true;
        }

        void Fall(float dt)
        {
            foreach (Lump l in lumps)
            {
                if (l == null || l.Left <= 0f) continue;
                l.Left -= dt;
                l.Vel += new Vector3(0f, -17f * dt, 0f);
                l.T.localPosition += l.Vel * dt;
                l.T.localRotation = Quaternion.Euler(l.Spin * dt) * l.T.localRotation;
                if (l.Left > 0f && Depth > 24f) continue;
                l.Left = 0f;
                l.T.gameObject.SetActive(false);
                DigDust.Puff(l.T.position, dust, Mathf.Min(3f, l.Size), 12, Rush);
                Effects.I.Debris(l.T.position, dust, 3, 0.8f);
            }
        }

        // ---------------------------------------------------------------- shots

        public override bool ShotHits(float angle, float prevZ, float zz, Vector3 a, Vector3 b, int damage, Game game)
        {
            if (!laid || zz < Depth - Half - 6f || prevZ > Depth + Half + 6f) return false;
            Vector3 from = transform.InverseTransformPoint(a), to = transform.InverseTransformPoint(b);
            if (!field.Meets(from, to, out Vector3 at))
            {
                // Down the hole it goes: there it still works on the end of it, until that is through.
                float floor = field.FloorAt(angle, out _), ship = game.Player.Angle;
                // This gun's own line is open, and the ship's, between the two, not quite yet: it widens that.
                if (float.IsInfinity(floor) && Mathf.Abs(Tunnel.Delta(ship, angle)) < 0.13f) { angle = ship; floor = field.FloorAt(angle, out _); }
                if (float.IsInfinity(floor) || floor < from.z || floor > to.z || to.z - from.z < 0.01f) return false;
                at = Vector3.Lerp(from, to, (floor - from.z) / (to.z - from.z));
                if (((Vector2)at).sqrMagnitude > 14f * 14f) return false;
            }
            Strike(at, angle, damage >= 3, game);
            return true;
        }

        void Strike(Vector3 at, float angle, bool plasma, Game game)
        {
            float was = field.FloorAt(angle, out bool tough), now = field.Bore(at, angle, plasma ? Plasma : 1f, plasma);
            Vector3 hit = transform.TransformPoint(at);
            DigDust.Puff(hit, dust, plasma ? 1.3f : 0.8f, tough ? 4 : 7, Rush);
            AudioHub.I.Play(Sfx.Hit, 0.22f, tough ? 0.8f : 0.5f);
            if (tough) Effects.I.Sparks(hit, new Color(1f, 0.75f, 0.4f), 2);
            if (float.IsInfinity(was)) return;
            dug = true;
            Vector3 face = transform.TransformPoint(new Vector3(Mathf.Cos(angle) * DigField.Track, Mathf.Sin(angle) * DigField.Track, was));
            DigDust.Puff(face, dust, plasma ? 2.4f : 1.7f, plasma ? 12 : 8, Rush);
            if (shape.Of != DigShape.Grain.Sand) Effects.I.Debris(face, dust * 0.8f, plasma ? 3 : 1, 0.6f);
            if (float.IsInfinity(now))
            {
                // Through: daylight, and what was left blows out of the far side.
                DigDust.Puff(face + new Vector3(0f, 0f, Half), dust, 3f, 16, Rush);
                AudioHub.I.Play(Sfx.Rock, 0.5f, 0.9f);
            }
        }

        /// <summary>Something went off here: whatever stands to be dug within its reach goes with it. Called for every fireball.</summary>
        public static void Blast(Vector3 at, float size)
        {
            for (int i = live.Count - 1; i >= 0; i--)
            {
                Dig d = live[i];
                if (d == null || !d.laid || Mathf.Abs(at.z - d.Depth) > d.Half + 6f) continue;
                Vector3 local = d.transform.InverseTransformPoint(at);
                float radius = Mathf.Clamp(1.1f + size, 1.5f, 3.4f);
                if (local.sqrMagnitude > 24f * 24f || !d.field.Burst(local, radius, false)) continue;
                DigDust.Puff(at, d.dust, radius, 14, d.Rush);
            }
        }

        // ---------------------------------------------------------------- what is buried in it

        static readonly Color Green = new Color(0.4f, 1f, 0.5f), Gold = new Color(1f, 0.82f, 0.35f);
        static Color Tint(Prize p) => p == Prize.Capsule ? Green : Gold;

        /// <summary>Crystals show at the surface over it, so you know where to dig; the thing itself is two thirds of the way in.</summary>
        void Bury(Buried b)
        {
            float c = Mathf.Cos(b.Angle), s = Mathf.Sin(b.Angle);
            float top = field.FloorAt(b.Angle, out _);
            if (float.IsInfinity(top)) return;
            var f = new Find { What = b.What, Z = Mathf.Lerp(top, Half, 0.6f) };
            Material glow = Look.Glow(Tint(b.What), 2.2f);
            f.Sign = Cluster("Sign", glow, 5, 0.75f);
            f.Core = Cluster("Find", glow, 7, 1.1f);
            var on = new Vector3(c * 8f, s * 8f, 0f);
            field.Meets(on + Vector3.back * (Half + 1f), on + Vector3.forward * Half, out Vector3 face);
            // Right inside, or nothing is there to find.
            while (f.Z > face.z && !field.SolidAt(new Vector3(on.x, on.y, f.Z))) f.Z -= 0.4f;
            if (f.Z < face.z + 0.8f) { Destroy(f.Sign.gameObject); Destroy(f.Core.gameObject); return; }
            f.Sign.localPosition = face;
            f.Core.localPosition = new Vector3(on.x, on.y, f.Z);
            finds.Add(f);
        }

        /// <summary>The crystals go when what they grew on does; the find is yours as soon as it is laid bare.</summary>
        void Uncover(Find f, Game game)
        {
            if (f.Sign.gameObject.activeSelf && !field.SolidAt(f.Sign.localPosition + new Vector3(0f, 0f, 0.5f)))
            {
                f.Sign.gameObject.SetActive(false);
                Effects.I.Sparkle(f.Sign.position, Tint(f.What), 5, 0.7f);
            }
            if (!f.Taken && Depth > -Half && !field.SolidAt(f.Core.localPosition)) Give(f, game);
        }

        Transform Cluster(string name, Material m, int n, float size)
        {
            Transform t = new GameObject(name).transform;
            t.SetParent(transform, false);
            Mesh spike = MeshKit.Octa(0.13f, 0.13f, 0.62f);
            for (int i = 0; i < n; i++)
            {
                float a = i * 2.4f, lean = i == 0 ? 0f : 26f + 9f * (i % 3);
                Transform k = MeshKit.Child(t, "Crystal", spike, m, new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * (i == 0 ? 0f : 0.3f * size), Vector3.zero, size * (i == 0 ? 1.2f : 0.6f + 0.13f * (i % 4))).transform;
                k.localRotation = Quaternion.AngleAxis(a * Mathf.Rad2Deg, Vector3.forward) * Quaternion.Euler(0f, 180f - lean, 0f);
            }
            return t;
        }

        void Give(Find f, Game game)
        {
            f.Taken = true;
            Vector3 at = f.Core.position;
            f.Core.gameObject.SetActive(false);
            Color c = Tint(f.What);
            Effects.I.Burst(at, c, 1.6f, 16);
            Effects.I.Sparkle(at, c, 12, 1.2f);
            if (f.What == Prize.Capsule && game.Player.Power < 3)
            {
                game.Player.PowerUp();
                game.ShowBanner("", game.Player.Power >= 3 ? "PLASMA" : "TWIN LASER", 1.4f);
                AudioHub.I.Play(Sfx.PowerUp, 0.9f, 1f);
                Juice.I.Flash(c, 0.18f);
                return;
            }
            game.AddScore(f.What == Prize.Capsule ? 2000 : 1500, at);
            AudioHub.I.Play(Sfx.Coin, 0.8f, 1f);
        }

        /// <summary>Grit runs out of the thin places.</summary>
        void Glint()
        {
            trickle -= Time.deltaTime;
            if (!laid || trickle > 0f || Depth > 105f || Depth < 6f) return;
            trickle = 0.07f;
            foreach (var h in shape.Holes)
            {
                if (h.crust <= 0f) continue;
                float a = h.angle + Random.Range(-0.6f, 0.6f) * h.half, r = Random.Range(6.5f, 10f);
                DigDust.Run(transform.TransformPoint(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, -Half - 0.2f)), dust * 1.25f, 2, Rush);
            }
        }

        // ---------------------------------------------------------------- the autopilot (RSG-T88)

        /// <summary>Seconds until the ship's nose is at this depth of it.</summary>
        float Until(float floor) => (Depth + floor - 2f) / Mathf.Max(6f, Rush);

        /// <summary>From the first shot fired: its flight there, then the rest one after another, with a little to spare.</summary>
        float Takes(int shots) => shots == 0 ? 0f : Mathf.Max(0f, Depth) / (Tuning.D.shotSpeed + Rush) + (shots - 1) * Tuning.D.fireInterval + 0.12f;

        /// <summary>Only where there is no longer time to dig through.</summary>
        public override bool Threatens(float angle, float within)
        {
            if (!laid || Depth < -Half - 1.5f || Depth - Half > Rush * within + 2f) return false;
            int shots = field.ShotsLeft(angle, out float floor);
            return shots > 0 && Until(floor) < Takes(shots);
        }

        /// <summary>Picks one line, the nearest that will be open in time, and stays on it.</summary>
        public override float LaneAt(float angle)
        {
            if (!laid || Depth < -Half - 1.5f || Until(-Half) > 1.9f) return float.NaN;
            if (!float.IsNaN(lane) && !Threatens(lane, 9f)) return lane;
            float best = float.MaxValue;
            for (int i = 0; i < DigField.Angles; i++)
            {
                float a = i * Tunnel.TwoPi / DigField.Angles, off = Mathf.Abs(Tunnel.Delta(angle, a));
                if (off > 1.35f) continue;
                int shots = field.ShotsLeft(a, out float floor);
                float spare = Until(floor) - Takes(shots) - off / Tuning.D.orbitSpeed;
                float cost = off + shots * 0.12f + (shots > 0 && spare < 0f ? 10f - spare : 0f);
                if (cost < best) { best = cost; lane = Tunnel.Wrap(a); }
            }
            return lane;
        }

        /// <summary>In a self-test: how many shots the thickest line takes, and how far off the first of them has to be fired.</summary>
        void Say()
        {
            int most = 0, open = 0;
            for (int i = 0; i < DigField.Angles; i++)
            {
                int n = field.ShotsLeft(i * Tunnel.TwoPi / DigField.Angles, out _);
                most = Mathf.Max(most, n);
                if (n == 0) open++;
            }
            float shot = Tuning.D.shotSpeed, away = (most * Tuning.D.fireInterval + shape.Thick / shot) / (1f / Rush - 1f / (shot + Rush));
            string says = $"[StarGyre] {name}: at most {most} shots of the laser to dig through, begun {away:0} away or {away / Rush:0.0} s; {open} of {DigField.Angles} lines open";
            if (most > 8) Debug.LogError(says + " - too thick to dig in time"); else Debug.Log(says);
        }
    }

    /// <summary>The dust and grit of digging (RSG-T309): two sets of particles for all of it, that ride with the scenery and fall.</summary>
    public sealed class DigDust : MonoBehaviour
    {
        static DigDust me;
        ParticleSystem cloud, grit;

        public static void Ready()
        {
            if (me != null) return;
            var go = new GameObject("Dig Dust");
            go.transform.SetParent(Effects.I.transform, false);
            me = go.AddComponent<DigDust>();
        }

        void Awake()
        {
            cloud = Make("Dust", 260, Look.Smoke(), 0.5f, true);
            Material dots = Look.Particle(1f);
            dots.SetFloat("_Blend", 0f);
            dots.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            dots.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            grit = Make("Grit", 700, dots, 1f, false);
            ParticleSystem.ForceOverLifetimeModule down = grit.forceOverLifetime;
            down.enabled = true;
            down.space = ParticleSystemSimulationSpace.World;
            down.y = new ParticleSystem.MinMaxCurve(-19f);
        }

        ParticleSystem Make(string name, int max, Material m, float alpha, bool puffs)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = max;
            ParticleSystem.EmissionModule emission = ps.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule form = ps.shape;
            form.enabled = false;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      puffs ? new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(alpha, 0.12f), new GradientAlphaKey(alpha * 0.55f, 0.5f), new GradientAlphaKey(0f, 1f) }
                            : new[] { new GradientAlphaKey(alpha, 0f), new GradientAlphaKey(alpha, 0.75f), new GradientAlphaKey(0f, 1f) });
            ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = g;
            if (puffs)
            {
                ParticleSystem.SizeOverLifetimeModule size = ps.sizeOverLifetime;
                size.enabled = true;
                size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.35f), new Keyframe(0.3f, 0.85f), new Keyframe(1f, 1.3f)));
                ParticleSystem.TextureSheetAnimationModule sheet = ps.textureSheetAnimation;
                sheet.enabled = true;
                sheet.numTilesX = sheet.numTilesY = 2;
                sheet.startFrame = new ParticleSystem.MinMaxCurve(0f, 0.999f);
                sheet.frameOverTime = new ParticleSystem.MinMaxCurve(0f);
            }
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            ps.Play();
            return ps;
        }

        /// <summary>Dust thrown out of a struck face, and chips with it. pace: how fast the scenery it came from is coming.</summary>
        public static void Puff(Vector3 at, Color c, float size, int chips, float pace)
        {
            if (me == null) return;
            c.a = 1f;
            var e = new ParticleSystem.EmitParams();
            for (int i = 0, n = size > 1.5f ? 4 : 2; i < n; i++)
            {
                Vector3 d = Random.insideUnitSphere;
                e.position = at + d * 0.4f * size + Vector3.back * 0.4f;
                e.velocity = new Vector3(d.x * 2.6f, d.y * 2.2f, -pace - 1.5f);
                e.startColor = c * Random.Range(0.85f, 1.2f);
                e.startSize = Random.Range(1.3f, 2.1f) * size;
                e.startLifetime = Random.Range(0.45f, 0.95f);
                e.rotation = Random.value * 360f;
                me.cloud.Emit(e, 1);
            }
            e.rotation = 0f;
            for (int i = 0; i < chips; i++)
            {
                Vector2 d = Random.insideUnitCircle;
                e.position = at + (Vector3)d * 0.5f * size;
                e.velocity = new Vector3(d.x * 8f, d.y * 7f + 2f, -pace - Random.Range(2f, 9f));
                e.startColor = c * Random.Range(0.45f, 1.1f);
                e.startSize = Random.Range(0.12f, 0.34f);
                e.startLifetime = Random.Range(0.45f, 0.9f);
                me.grit.Emit(e, 1);
            }
        }

        static readonly Color Soot = new Color(0.07f, 0.065f, 0.065f);
        /// <summary>One breath of something that smoulders (RSG-T353): a lick of flame and black smoke going up, riding with what it comes from.</summary>
        public static void Flame(Vector3 at, float size, float pace)
        {
            if (me == null) return;
            if (me.flame == null) me.Kindle();
            Vector3 d = Random.insideUnitSphere;
            var e = new ParticleSystem.EmitParams
            {
                position = at + d * size * 0.45f, velocity = new Vector3(d.x * 0.5f, 1.4f + 1.6f * Random.value, -pace), startColor = new Color(1f, 0.42f, 0.12f) * Random.Range(0.6f, 1.1f),
                startSize = size * Random.Range(0.6f, 1.2f), startLifetime = Random.Range(0.25f, 0.55f), rotation = Random.value * 360f,
            };
            me.flame.Emit(e, 1);
            if (Random.value > 0.55f) return;
            e.position = at + d * size * 0.3f + Vector3.up * size * 0.5f;
            e.velocity = new Vector3(d.x * 0.8f, 2.6f + 1.8f * Random.value, -pace + 0.8f);
            e.startColor = Soot * Random.Range(0.8f, 1.5f);
            e.startSize = size * Random.Range(1.4f, 2.6f);
            e.startLifetime = Random.Range(1.1f, 2f);
            me.soot.Emit(e, 1);
        }

        /// <summary>A spark blown off it.</summary>
        public static void Ember(Vector3 at, float pace)
        {
            if (me == null) return;
            if (me.flame == null) me.Kindle();
            Vector3 d = Random.insideUnitSphere;
            me.ember.Emit(new ParticleSystem.EmitParams { position = at, velocity = new Vector3(d.x * 1.6f, 2.5f + 2.5f * Random.value, -pace + d.z), startColor = new Color(1f, 0.55f, 0.18f), startSize = Random.Range(0.06f, 0.15f), startLifetime = Random.Range(0.5f, 1.3f) }, 1);
        }

        ParticleSystem flame, soot, ember;
        void Kindle()
        {
            flame = Make("Smoulder Flame", 400, Look.Particle(1.6f), 0.7f, true);
            ParticleSystem.TextureSheetAnimationModule whole = flame.textureSheetAnimation;
            whole.enabled = false;
            soot = Make("Smoulder Smoke", 400, Look.Smoke(), 0.6f, true);
            ember = Make("Smoulder Embers", 300, Look.Particle(2.4f), 1f, false);
        }

        /// <summary>Grains running down from here.</summary>
        public static void Run(Vector3 at, Color c, int grains, float pace)
        {
            if (me == null) return;
            c.a = 1f;
            var e = new ParticleSystem.EmitParams();
            for (int i = 0; i < grains; i++)
            {
                e.position = at + Random.insideUnitSphere * 0.45f;
                e.velocity = new Vector3(Random.Range(-0.6f, 0.6f), Random.Range(-2f, 0f), -pace - Random.Range(0f, 1f));
                e.startColor = c * Random.Range(0.8f, 1.15f);
                e.startSize = Random.Range(0.1f, 0.24f);
                e.startLifetime = Random.Range(0.5f, 0.85f);
                me.grit.Emit(e, 1);
            }
        }
    }
}
