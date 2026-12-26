using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The lava world (RSG-T71): a black basalt crust cracked over a sea of molten rock, streaming past under the
    /// rail. The crust is a flat-shaded height-field whose valleys dip below the glowing lava sheet beneath it, so
    /// the lava shows through as rivers and pools between the plates. Volcanoes stand at the sides and far ahead,
    /// smoking, with lava running down their flanks, and now and then one explodes: a flash in its crater, a
    /// fireball and a fountain of glowing rock that arcs away and splashes down on the crust. Hexagonal basalt
    /// columns rise beside the line, and embers drift up through the red haze. Nothing comes inside the play
    /// field: the crust stays low under it, and every volcano, column and eruption keeps out at the sides.
    /// railSpeed may run backwards: everything wraps round at whichever end it leaves. While shown it owns the
    /// fog and the camera's background.
    /// </summary>
    public sealed class Lava : MonoBehaviour
    {
        const float NearZ = Tunnel.CameraZ - 4f;
        const float FarZ = 185f;
        const float SpawnMin = 145f, SpawnMax = 185f;
        const float CrustY = -13f;          // the crust's mean height
        const float LavaY = -14.6f;         // the molten sheet under it
        const float ClearX = 13f;           // under the play field the crust stays low out to here

        const int VolcanoCount = 9;
        const int ColumnCount = 26;
        const int BlobCount = 90;
        const int PuffCount = 70;
        const int EmberCount = 220;

        static readonly Color Basalt = new Color(0.13f, 0.1f, 0.1f);
        static readonly Color BasaltLight = new Color(0.22f, 0.16f, 0.14f);
        static readonly Color Ash = new Color(0.2f, 0.17f, 0.16f);
        static readonly Color Molten = new Color(1f, 0.38f, 0.06f);
        static readonly Color WhiteHot = new Color(1f, 0.82f, 0.42f);
        static readonly Color Smoke = new Color(0.1f, 0.08f, 0.08f);
        static readonly Color FogColor = new Color(0.3f, 0.08f, 0.035f);
        static readonly Color Background = new Color(0.13f, 0.03f, 0.02f);

        // ---------------------------------------------------------------- a scrolling height-field

        sealed class Sheet
        {
            public readonly int Nx, Nz;
            public readonly float X0, X1, Z0, Z1;
            public readonly Vector3[] Verts;
            public readonly Mesh Mesh;

            public Sheet(string name, Transform parent, int nx, int nz, float x0, float x1, float z0, float z1, Material mat)
            {
                Nx = nx; Nz = nz; X0 = x0; X1 = x1; Z0 = z0; Z1 = z1;
                Verts = new Vector3[nx * nz * 6];
                var tris = new int[Verts.Length];
                for (int i = 0; i < tris.Length; i++) tris[i] = i;
                Mesh = new Mesh { name = name };
                Mesh.MarkDynamic();
                Mesh.vertices = Verts;
                Mesh.triangles = tris;
                Mesh.bounds = new Bounds(new Vector3(0f, 0f, 90f), new Vector3(400f, 200f, 400f));
                Skins.Ride(MeshKit.Make(name, Mesh, mat, parent));
            }
        }

        // ---------------------------------------------------------------- pooled things

        sealed class Volcano
        {
            public Transform T, Crater;
            public MeshRenderer CraterR;
            public Vector3 Pos;
            public float Height, Radius, Side, NextErupt, Flare, SmokeIn;
        }

        sealed class Column
        {
            public Transform T;
            public Vector3 Pos;
        }

        sealed class Blob
        {
            public Transform T;
            public Vector3 Pos, Vel;
            public float Size;
            public bool Live;
        }

        sealed class Puff
        {
            public Transform T;
            public Vector3 Pos, Vel;
            public float Age, Life, Size;
            public bool Live;
        }

        Railscape rail;
        Sheet crust, lavaSheet;
        Volcano[] volcanoes;
        Column[] columns;
        Blob[] blobs;
        Puff[] puffs;
        Vector3[] emberPos, emberVerts;
        float[] emberSize, emberPhase, emberRise;
        Mesh emberMesh;
        float clock, scroll;

        // ---------------------------------------------------------------- build

        public void Init(Railscape rail)
        {
            this.rail = rail;
            lavaSheet = new Sheet("Lava Sea", transform, 10, 14, -140f, 140f, NearZ - 2f, 200f, Look.Glow(Molten, 1.6f));
            crust = new Sheet("Crust", transform, 26, 28, -130f, 130f, NearZ - 2f, 195f, Skins.Of(Surface.Molten, Basalt, 22f, 0.05f, Molten * 1.3f));

            volcanoes = new Volcano[VolcanoCount];
            for (int i = 0; i < VolcanoCount; i++) volcanoes[i] = BuildVolcano(i);
            columns = new Column[ColumnCount];
            for (int i = 0; i < ColumnCount; i++) columns[i] = BuildColumn(i);

            blobs = new Blob[BlobCount];
            Material hot = Look.Glow(Molten, 2.6f), white = Look.Glow(WhiteHot, 2.4f);
            for (int i = 0; i < BlobCount; i++)
            {
                GameObject go = MeshKit.Make("Ejecta", Stones.Mesh(1f, 0, 0.3f, i % 6), i % 3 == 0 ? white : hot, transform);
                go.SetActive(false);
                blobs[i] = new Blob { T = go.transform };
            }
            puffs = new Puff[PuffCount];
            for (int i = 0; i < PuffCount; i++)
            {
                Color c = Color.Lerp(Smoke, Ash, (i % 4) / 3f);
                GameObject go = MeshKit.Make("Smoke", Look.CloudCard(i), Look.Cloud(new Color(c.r, c.g, c.b, 0.85f), false), transform);
                go.SetActive(false);
                puffs[i] = new Puff { T = go.transform };
            }

            emberPos = new Vector3[EmberCount];
            emberSize = new float[EmberCount];
            emberPhase = new float[EmberCount];
            emberRise = new float[EmberCount];
            for (int i = 0; i < EmberCount; i++) SpawnEmber(i, Random.Range(NearZ, SpawnMax));
            emberVerts = new Vector3[EmberCount * 4];
            var idx = new int[EmberCount * 6];
            for (int i = 0; i < EmberCount; i++)
            {
                int v = i * 4, t = i * 6;
                idx[t] = v; idx[t + 1] = v + 1; idx[t + 2] = v + 2;
                idx[t + 3] = v; idx[t + 4] = v + 2; idx[t + 5] = v + 3;
            }
            emberMesh = new Mesh { name = "lava embers" };
            emberMesh.MarkDynamic();
            emberMesh.vertices = emberVerts;
            emberMesh.triangles = idx;
            emberMesh.bounds = new Bounds(new Vector3(0, 0, 80), new Vector3(260, 200, 260));
            MeshKit.Make("Embers", emberMesh, Look.Glow(new Color(1f, 0.55f, 0.15f), 1.8f), transform);
            Show(false);
        }

        Volcano BuildVolcano(int i)
        {
            var v = new Volcano();
            v.T = new GameObject("Volcano" + i).transform;
            v.T.SetParent(transform, false);
            // A unit cone (base radius 1, height 1, base at local y = 0), scaled per placement.
            MeshKit.Child(v.T, "Cone", MeshKit.Pyramid(7, 1f, 1f), Skins.Of(Surface.Molten, i % 2 == 0 ? Basalt : BasaltLight, 20f, 0.03f, Molten * 0.8f), Vector3.zero, new Vector3(0f, i * 23f, 0f));
            MeshKit.Child(v.T, "Shoulder", MeshKit.Pyramid(6, 0.55f, 0.55f), Skins.Of(Surface.Rock, BasaltLight, 14f), new Vector3(0.55f, 0f, 0.3f), new Vector3(0f, i * 41f, 0f));
            // Lava running down the flanks: thin glowing ribbons laid along the slope.
            for (int k = 0; k < 3; k++)
            {
                float a = (k * 120f + i * 37f) * Mathf.Deg2Rad;
                Vector3 mid = new Vector3(Mathf.Cos(a) * 0.49f, 0.5f, Mathf.Sin(a) * 0.49f);
                Quaternion lay = Quaternion.LookRotation(new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a))) * Quaternion.Euler(45f, 0f, 0f);   // along the slope, out and down
                MeshKit.Child(v.T, "Flow", MeshKit.Box(new Vector3(0.05f, 0.012f, 0.7f)), Look.Glow(Molten, 2.2f), mid, lay.eulerAngles);
            }
            // The crater: a glowing plug just under the summit (the cone is trimmed by the plug's flat top).
            v.Crater = MeshKit.Child(v.T, "Crater", MeshKit.Prism(7, 0.16f, 0.06f), Look.Glow(WhiteHot, 2.4f), new Vector3(0f, 0.86f, 0f), new Vector3(90f, 0f, 0f)).transform;
            v.CraterR = v.Crater.GetComponent<MeshRenderer>();
            v.T.gameObject.SetActive(false);
            return v;
        }

        Column BuildColumn(int i)
        {
            var c = new Column();
            c.T = new GameObject("Basalt Columns" + i).transform;
            c.T.SetParent(transform, false);
            // A cluster of hexagonal columns of uneven heights, one tipped with glowing lava.
            int n = 3 + i % 3;
            for (int k = 0; k < n; k++)
            {
                float h = Mathf.Round(Random.Range(3f, 11f));   // whole units: the prism mesh is cached per size
                Vector3 at = new Vector3(Random.Range(-1.6f, 1.6f), h * 0.5f, Random.Range(-1.6f, 1.6f));
                // Prism's depth runs along its local z: stand it up.
                MeshKit.Child(c.T, "Column", MeshKit.Prism(6, 0.9f, h), Skins.Of(Surface.Rock, k % 2 == 0 ? Basalt : BasaltLight, 8f), at, new Vector3(90f, 0f, 0f));
                if (k == 0) MeshKit.Child(c.T, "Glow", MeshKit.Prism(6, 0.7f, 0.2f), Look.Glow(Molten, 2f), at + new Vector3(0f, h * 0.5f + 0.05f, 0f), new Vector3(90f, 0f, 0f));
            }
            c.T.gameObject.SetActive(false);
            return c;
        }

        public void Show(bool on)
        {
            gameObject.SetActive(on);
            if (!on) return;
            clock = 0f;
            for (int i = 0; i < VolcanoCount; i++)
            {
                PlaceVolcano(volcanoes[i], Random.Range(20f, SpawnMax));
                volcanoes[i].T.gameObject.SetActive(true);
            }
            for (int i = 0; i < ColumnCount; i++)
            {
                PlaceColumn(columns[i], Random.Range(NearZ, SpawnMax));
                columns[i].T.gameObject.SetActive(true);
            }
            for (int i = 0; i < BlobCount; i++) { blobs[i].Live = false; blobs[i].T.gameObject.SetActive(false); }
            for (int i = 0; i < PuffCount; i++) { puffs[i].Live = false; puffs[i].T.gameObject.SetActive(false); }
        }

        // ---------------------------------------------------------------- placement

        void PlaceVolcano(Volcano v, float z)
        {
            v.Side = Random.value < 0.5f ? -1f : 1f;
            v.Height = Random.Range(16f, 34f);
            v.Radius = v.Height * Random.Range(0.75f, 1.05f);
            // Its foot stays well out to the side; the far ones may stand nearer the line, hazed by distance.
            float inner = z > 110f ? 18f : 26f;
            v.Pos = new Vector3(v.Side * (inner + v.Radius + Random.Range(0f, 50f)), CrustY - 1.5f, z);
            v.T.localScale = new Vector3(v.Radius, v.Height, v.Radius);
            v.NextErupt = Random.Range(1.5f, 9f);
            v.Flare = 0f;
            v.SmokeIn = Random.value;
        }

        void PlaceColumn(Column c, float z)
        {
            float side = Random.value < 0.5f ? -1f : 1f;
            c.Pos = new Vector3(side * Random.Range(17f, 45f), CrustY - 1f, z);
            c.T.localScale = Vector3.one * Random.Range(0.8f, 1.5f);
            c.T.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
        }

        void SpawnEmber(int i, float z)
        {
            emberPos[i] = new Vector3(Random.Range(-45f, 45f), Random.Range(-14f, 14f), z);
            emberSize[i] = Random.Range(0.05f, 0.16f);
            emberPhase[i] = Random.value * 10f;
            emberRise[i] = Random.Range(0.6f, 2.2f);
        }

        // ---------------------------------------------------------------- frame

        Vector3 B(float z) => rail.Bend(Mathf.Min(z, 200f));

        public void Tick(float dt, float railSpeed)
        {
            clock += dt;
            float move = railSpeed * dt;
            scroll += move;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            // The haze breathes a little brighter after an eruption.
            RenderSettings.fogColor = FogColor * (1f + 0.25f * glow);
            RenderSettings.fogStartDistance = 14f;
            RenderSettings.fogEndDistance = 125f;
            if (Juice.I != null) Juice.I.Cam.backgroundColor = Background * (1f + 0.4f * glow);
            glow = Mathf.MoveTowards(glow, 0f, dt * 1.2f);

            FillSheet(lavaSheet, true);
            FillSheet(crust, false);
            TickVolcanoes(dt, move);
            TickColumns(move);
            TickBlobs(dt, move);
            TickPuffs(dt, move);
            TickEmbers(dt, move);
        }

        float glow;

        /// <summary>Lay out a sheet's cells for this frame: the slow swell of the lava, or the crust's plates.</summary>
        void FillSheet(Sheet s, bool lava)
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
                    Vector3 p00 = new Vector3(x0, Height(x0, z0, lava), z0) + b0;
                    Vector3 p10 = new Vector3(x1, Height(x1, z0, lava), z0) + b0;
                    Vector3 p01 = new Vector3(x0, Height(x0, z1, lava), z1) + b1;
                    Vector3 p11 = new Vector3(x1, Height(x1, z1, lava), z1) + b1;
                    v[n++] = p00; v[n++] = p01; v[n++] = p10;
                    v[n++] = p10; v[n++] = p01; v[n++] = p11;
                }
            }
            s.Mesh.vertices = v;
            s.Mesh.RecalculateNormals();
        }

        /// <summary>Height at (x, z), z scrolled by the distance flown so the ground streams toward the camera.</summary>
        float Height(float x, float z, bool lava)
        {
            float w = z + scroll;
            if (lava) return LavaY + 0.35f * Mathf.Sin(x * 0.11f + w * 0.07f + clock * 0.8f);
            // Plates and ridges; the valleys sink below the lava. Under the play field it stays low and flat.
            float n = Mathf.PerlinNoise(x * 0.045f + 31.7f, w * 0.045f) * 2f - 1f;
            float ridge = Mathf.PerlinNoise(x * 0.11f + 7.3f, w * 0.09f);
            float h = n * 4.2f + ridge * 2.2f;
            float outward = Mathf.Clamp01((Mathf.Abs(x) - ClearX) / 25f);
            h = Mathf.Lerp(Mathf.Min(h, 0.6f), h + outward * 5f, outward);
            return CrustY + h;
        }

        void TickVolcanoes(float dt, float move)
        {
            for (int i = 0; i < VolcanoCount; i++)
            {
                Volcano v = volcanoes[i];
                v.Pos.z -= move;
                if (v.Pos.z < NearZ - v.Radius) PlaceVolcano(v, Random.Range(SpawnMin, SpawnMax));
                else if (v.Pos.z > FarZ + v.Radius)
                {
                    // RSG-T75: the radius is set first, then z goes just inside the "left behind" line; from the old
                    // radius, and further back, it failed that test next frame and flipped ends every frame.
                    PlaceVolcano(v, NearZ);
                    v.Pos.z = NearZ - v.Radius + Random.Range(0.1f, 3f);
                }
                v.T.localPosition = v.Pos + B(v.Pos.z);

                // The crater simmers, and flares white just before and during an eruption.
                v.NextErupt -= dt;
                float simmer = 0.75f + 0.25f * Mathf.Sin(clock * 3f + i);
                float warn = Mathf.Clamp01(1f - v.NextErupt / 0.8f);
                v.Flare = Mathf.MoveTowards(v.Flare, 0f, dt * 0.9f);
                float f = Mathf.Max(simmer * 0.7f, Mathf.Max(warn, v.Flare));
                Look.Fade(v.CraterR, WhiteHot * 2.4f, Color.black, Mathf.Clamp(f, 0.3f, 0.999f));
                v.Crater.localScale = new Vector3(1f, 1f, 1f) * (1f + 0.6f * Mathf.Max(warn, v.Flare));

                // A steady plume of smoke.
                v.SmokeIn -= dt;
                if (v.SmokeIn <= 0f && v.Pos.z > 5f)
                {
                    v.SmokeIn = Random.Range(0.35f, 0.7f);
                    EmitPuff(Summit(v), v.Side, Random.Range(2f, 3.5f) * v.Height / 24f);
                }

                if (v.NextErupt <= 0f)
                {
                    v.NextErupt = Random.Range(4f, 11f);
                    // Only the ones in view put on a show.
                    if (v.Pos.z > 10f && v.Pos.z < 150f) Erupt(v);
                }
            }
        }

        Vector3 Summit(Volcano v) => v.Pos + new Vector3(0f, v.Height * 0.88f, 0f);

        /// <summary>A volcano explodes: a flash and fireball at its crater, a burst of smoke and a fountain of
        /// glowing rock thrown up and out, away from the rail.</summary>
        void Erupt(Volcano v)
        {
            v.Flare = 1f;
            Vector3 top = Summit(v);
            Vector3 world = transform.TransformPoint(top + B(top.z));
            float size = v.Height / 24f;
            Effects.I.Burst(world, Molten, 3.5f * size, 18, false);
            Effects.I.Burst(world + Vector3.up * 2f * size, WhiteHot, 2f * size, 10, false);
            for (int k = 0; k < 4; k++) EmitPuff(top + Random.insideUnitSphere * 2f, v.Side, Random.Range(3.5f, 5.5f) * size);
            int count = Random.Range(8, 15);
            for (int k = 0; k < count; k++)
            {
                // Up and outward, mostly away from the rail; never back over it.
                Vector3 vel = new Vector3(v.Side * Random.Range(1f, 9f), Random.Range(16f, 30f), Random.Range(-7f, 7f)) * Mathf.Sqrt(size);
                EmitBlob(top, vel, Random.Range(0.5f, 1.3f) * size);
            }
            glow = Mathf.Min(1f, glow + (v.Pos.z < 70f ? 0.8f : 0.4f));
            if (v.Pos.z < 80f)
            {
                AudioHub.I.Play(Sfx.Fire, 0.35f, Random.Range(0.45f, 0.6f));
                if (Juice.I != null) Juice.I.Shake(0.08f);
            }
        }

        void EmitBlob(Vector3 at, Vector3 vel, float size)
        {
            for (int i = 0; i < BlobCount; i++)
            {
                Blob b = blobs[i];
                if (b.Live) continue;
                b.Live = true;
                b.Pos = at;
                b.Vel = vel;
                b.Size = size;
                b.T.localScale = Vector3.one * size;
                b.T.localRotation = Random.rotation;
                b.T.gameObject.SetActive(true);
                return;
            }
        }

        void EmitPuff(Vector3 at, float side, float size)
        {
            for (int i = 0; i < PuffCount; i++)
            {
                Puff p = puffs[i];
                if (p.Live) continue;
                p.Live = true;
                p.Age = 0f;
                p.Life = Random.Range(5f, 8f);
                p.Size = size;
                p.Pos = at;
                // Rising, and blown outward, away from the line.
                p.Vel = new Vector3(side * Random.Range(0.8f, 2.6f), Random.Range(4f, 6.5f), Random.Range(-0.5f, 1.5f));
                p.T.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
                p.T.gameObject.SetActive(true);
                return;
            }
        }

        void TickColumns(float move)
        {
            for (int i = 0; i < ColumnCount; i++)
            {
                Column c = columns[i];
                c.Pos.z -= move;
                if (c.Pos.z < NearZ - 4f) PlaceColumn(c, Random.Range(SpawnMin, SpawnMax));
                else if (c.Pos.z > FarZ + 4f) PlaceColumn(c, NearZ - Random.Range(0f, 4f));
                c.T.localPosition = c.Pos + B(c.Pos.z);
            }
        }

        void TickBlobs(float dt, float move)
        {
            for (int i = 0; i < BlobCount; i++)
            {
                Blob b = blobs[i];
                if (!b.Live) continue;
                b.Vel.y -= 22f * dt;
                b.Pos += b.Vel * dt;
                b.Pos.z -= move;
                b.T.localPosition = b.Pos + B(b.Pos.z);
                b.T.Rotate(90f * dt, 140f * dt, 0f, Space.Self);
                bool gone = b.Pos.z < NearZ || b.Pos.z > FarZ + 20f;
                if (!gone && b.Vel.y < 0f && b.Pos.y < Height(b.Pos.x, b.Pos.z, false) + 0.3f)
                {
                    // It splashes down on the crust.
                    if (b.Pos.z > 0f && b.Pos.z < 120f)
                        Effects.I.Sparks(transform.TransformPoint(b.T.localPosition), Molten, 2);
                    gone = true;
                }
                if (gone) { b.Live = false; b.T.gameObject.SetActive(false); }
            }
        }

        void TickPuffs(float dt, float move)
        {
            for (int i = 0; i < PuffCount; i++)
            {
                Puff p = puffs[i];
                if (!p.Live) continue;
                p.Age += dt;
                p.Pos += p.Vel * dt;
                p.Pos.z -= move;
                p.Vel.y = Mathf.Max(1.2f, p.Vel.y - dt * 0.7f);
                if (p.Age >= p.Life || p.Pos.z < NearZ - 10f || p.Pos.z > FarZ + 30f)
                {
                    p.Live = false;
                    p.T.gameObject.SetActive(false);
                    continue;
                }
                float u = p.Age / p.Life;
                p.T.localPosition = p.Pos + B(p.Pos.z);
                p.T.localScale = Vector3.one * p.Size * (0.9f + u * 3.4f);
                p.T.Rotate(0f, 0f, 9f * dt, Space.Self);
            }
        }

        void TickEmbers(float dt, float move)
        {
            float span = SpawnMax - NearZ;
            for (int i = 0; i < EmberCount; i++)
            {
                Vector3 s = emberPos[i];
                s.z -= move;
                float ph = emberPhase[i];
                s.y += emberRise[i] * dt;
                s.x += Mathf.Sin(clock * 0.8f + ph) * 0.6f * dt;
                if (s.z < NearZ) { SpawnEmber(i, s.z + span); s = emberPos[i]; }
                else if (s.z > SpawnMax) { SpawnEmber(i, s.z - span); s = emberPos[i]; }
                else if (s.y > 18f) { s.y = -14f; }
                emberPos[i] = s;
                Vector3 at = s + B(s.z);
                // Flicker.
                float sz = emberSize[i] * (0.7f + 0.3f * Mathf.Sin(clock * 9f + ph * 3f));
                int v = i * 4;
                emberVerts[v] = at + new Vector3(-sz, -sz, 0f);
                emberVerts[v + 1] = at + new Vector3(sz, -sz, 0f);
                emberVerts[v + 2] = at + new Vector3(sz, sz, 0f);
                emberVerts[v + 3] = at + new Vector3(-sz, sz, 0f);
            }
            emberMesh.vertices = emberVerts;
        }
    }
}
