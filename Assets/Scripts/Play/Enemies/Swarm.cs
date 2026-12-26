using System.Collections;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The Swarm (RSG-T251): fourteen small drones, one mesh and its paint between them, all flying the same path a moment apart so that they
    /// run as one ribbon. It coils about far off; then a thread shows the way it is coming and a band on the ring shows all of the
    /// ring it will rake, and it pours down the thread, through the band from one end to the other, and round again. Step off the band.
    /// </summary>
    public sealed class Swarm : GroupStyle
    {
        const int Size = 14;
        const float Lag = 0.1f, Rake = 0.85f, Cross = 1.4f, Out = 1.8f, Round = 3.2f;     // seconds from the start: at the ring, behind you, back in place
        static readonly Color Teal = new Color(0.35f, 1f, 0.8f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Foes.Add<Swarm>("Swarm", new Foe { Count = Size, Hp = 1, Points = 60, Radius = 0.55f, HoldZ = 18f, Near = 9f, Color = Teal });

        // Where the ribbon is: kept by the first drone, whether or not it is still there.
        float from, start = -99f, mark, way = 1f;
        LiveLine thread;
        RingBand band;

        Swarm All => (Swarm)Mates[0];

        protected override void Build(Transform root)
        {
            Kitbash.Of("MeteorMantis_Weapon").Fit(1.25f).Paint(Livery.Grey, new Color(0.5f, 0.6f, 0.62f), 0f).Put(root);
            for (int s = -1; s <= 1; s += 2)
                Kitbash.Of("NightAye_WingTip").Fit(0.8f).Pivot(0f, -1f, 0f).Mirror(s < 0).Paint(Livery.Blue, Color.white, 0f).Put(root, new Vector3(s * 0.1f, 0f, -0.2f), new Vector3(0f, 0f, s * -72f));
            // Its flame doesn't move, so that the whole of it is a couple of meshes.
            Transform flame = Blaze.Rush(root, Teal);
            flame.localPosition = new Vector3(0f, 0f, -0.6f);
            flame.localRotation = Quaternion.Euler(0f, 180f, 0f);
            flame.localScale = new Vector3(0.1f, 0.1f, 0.9f);
            FoeArt.Weld(root);
        }

        protected override void Rig() { Agility = 14f; Lean = 26f; }

        protected override void Placed() { if (Index == 0) from = A - 0.3f * Time.time; }

        protected override IEnumerator Attack()
        {
            while (!Head) yield return null;
            Swarm all = All;
            if (Time.time > all.start + Round + Size * Lag)      // or the last head died half way through one
            {
                yield return Wait(2f / Haste);
                yield return Turn(1.6f);
                AudioHub.I.Play(Sfx.Warning, 0.35f, 1.6f);
                all.start = Time.time + 1.2f / Haste;
                all.way = Random.value < 0.5f ? 1f : -1f;
                all.mark = Ship.Angle - all.way * Rake * Random.Range(0.15f, 0.6f);      // you are somewhere in the band
            }
            thread = Line(Teal, 22);
            band = RingBand.Of(G, E);
            float over = all.start + Cross + Size * Lag;
            while (Time.time < over)
            {
                float soon = Mathf.Clamp01(1f - (all.start - Time.time) * Haste / 1.2f), last = Mathf.Clamp01((Time.time - all.start - Cross) / (Size * Lag));
                if (Time.time < all.start + 0.3f)
                {
                    for (int i = 0; i < thread.At.Length; i++) thread.At[i] = Along(all.start + Cross * i / (thread.At.Length - 1f), all.start, 0f);
                    thread.Warn(soon * 0.6f);
                }
                else thread.Off();
                // What is left of the band to rake.
                band.Show(all.mark + all.way * (Rake * last - 0.1f), all.mark + all.way * (Rake + 0.1f), soon);
                yield return null;
            }
            thread.Remove();
            band.Remove();
            yield return Wait(Round - Cross);
        }

        // ---------------------------------------------------------------- the path

        void Coil(float t, out float a, out float z, out float s)
        {
            a = All.from + 0.3f * t + 0.6f * Mathf.Sin(t * 0.9f);
            z = 18f + 3.4f * Mathf.Sin(t * 1.35f);
            s = 1f + 0.09f * Mathf.Sin(t * 2.3f);
        }

        /// <summary>Where one is at a time of its own. t0 is when its run starts, rank how far down the ribbon it is, 0 to 1.</summary>
        void Path(float t, float t0, float rank, out float a, out float z, out float s)
        {
            float u = t - t0;
            if (u <= 0f || u >= Round) { Coil(t, out a, out z, out s); return; }
            Swarm all = All;
            Coil(t0, out float a0, out float z0, out float s0);
            float turn = Tunnel.Delta(a0, all.mark + all.way * Rake * 0.5f) + all.way * Rake * (rank - 0.5f);     // all of them the same way round
            if (u < Cross)
            {
                float k = u / Cross;
                a = a0 + turn * Tunnel.EaseInOut(k * 1.15f) + all.way * 0.55f * Mathf.Sin(k * Mathf.PI) * (1f - k);
                z = z0 * (1f - Mathf.Pow(k, 1.6f));
                s = Mathf.Lerp(s0, 1f, k);
            }
            else if (u < Out)
            {
                float k = (u - Cross) / (Out - Cross);
                a = a0 + turn;
                z = -9f * k;
                s = 1f + 0.5f * k * k;
            }
            else
            {
                float k = (u - Out) / (Round - Out);
                Coil(t0 + Round, out float a1, out float z1, out float s1);
                a = a0 + turn + Tunnel.Delta(a0 + turn, a1) * Tunnel.EaseInOut((k - 0.3f) / 0.7f);
                z = Mathf.Lerp(-9f - 14f * k * (1f - k), z1, Tunnel.EaseInOut(k));
                s = k < 0.35f ? Mathf.Lerp(1.5f, 2.7f, Tunnel.EaseOut(k / 0.35f)) : Mathf.Lerp(2.7f, s1, Tunnel.EaseInOut((k - 0.35f) / 0.65f));
            }
        }

        Vector3 Along(float t, float t0, float rank) { Path(t, t0, rank, out float a, out float z, out float s); return Tunnel.Point(a, z, s); }

        protected override void Joints()
        {
            float t = Time.time - Index * Lag, t0 = All.start, rank = Index / (Size - 1f);
            Path(t, t0, rank, out A, out Z, out S);
            Busy = t > t0 && t < t0 + Round;
            Heading = E.State == Enemy.Phase.Hold ? Along(t + 0.06f, t0, rank) - Along(t, t0, rank) : Vector3.zero;
        }

        protected override void Ended() { thread = null; band = null; }
    }
}
