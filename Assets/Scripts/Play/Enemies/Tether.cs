using System.Collections;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The Tether (RSG-T249): two tugs with a live cable between their reels. The reels wind up, the cable shows as a thread and an arc
    /// on the ring marks where it will come through; then it lights and they sweep in past you, one either side. Get outside the arc, or
    /// shoot either tug on the way in and the cable is dead. One left on its own can only spit shots.
    /// </summary>
    public sealed class Tether : PairStyle
    {
        const float Half = 0.9f, Past = -8f, Sweep = 2.3f, Round = 0.42f;    // radians either side of the middle; how fast it turns as it comes
        static readonly Color Current = new Color(0.45f, 0.85f, 1f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Foes.Add<Tether>("Tether", new Foe { Count = 2, Hp = 3, Points = 350, Radius = 1.05f, HoldZ = 22f, Near = 10f, Color = Current });

        Transform boom, reel, spark;
        LiveLine cable, arc;
        float reach, spin, charge;

        protected override void Build(Transform root)
        {
            FoeArt.Ship(root, "ProtonLegacy", 2, Livery.Blue, 3f);
            FoeArt.Jet(root, new Vector3(0f, 0f, -1.5f), 0.45f, 1.2f, Current);
            Transform b = FoeArt.Joint(root, "Boom", new Vector3(0f, -0.35f, 0f));
            Kitbash.Of("Bridge_TurretRotator").Fit(0.6f).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(b);
            Kitbash.Of("ProtonLegacy_Arm").Fit(1.6f).Pivot(0f, 0f, -1f).Paint(Livery.Blue, Color.white, 0f).Put(b);
            Transform r = FoeArt.Joint(b, "Reel", new Vector3(0f, 0f, 1.6f));
            Mesh drum = Foundry.Lathe("tether reel", 14, new Vector2(-0.24f, 0.1f), new Vector2(-0.24f, 0.5f), new Vector2(-0.16f, 0.5f), new Vector2(-0.12f, 0.24f), new Vector2(0.12f, 0.24f), new Vector2(0.16f, 0.5f), new Vector2(0.24f, 0.5f), new Vector2(0.24f, 0.1f));
            MeshKit.Child(r, "Drum", drum, Skins.Of(Surface.Plate, new Color(0.28f, 0.33f, 0.4f), 0.7f), Vector3.zero, Vector3.zero);
            for (int i = 0; i < 6; i++)
            {
                float a = i * Tunnel.TwoPi / 6f;
                MeshKit.Child(r, "Stud", MeshKit.Box(new Vector3(0.1f, 0.1f, 0.62f)), Skins.Of(Surface.Plate, FoeArt.Steel, 0.5f), new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * 0.4f, new Vector3(0f, 0f, i * 60f));
            }
            FoeArt.Weld(r);
            Transform s = FoeArt.Lamp(b, "Spark", new Vector3(0f, 0f, 1.6f), Current, 0.75f);
            FoeArt.Weld(b, r, s);
            FoeArt.Weld(root, b);
        }

        protected override void Rig() { boom = Find("Boom"); reel = Find("Reel"); spark = Find("Spark"); }

        protected override IEnumerator Attack()
        {
            if (Mate == null) { yield return Alone(); yield break; }
            float z0 = 22f;
            yield return Over(1.4f / Haste, k => { Track(Ship.Angle + Side * Half, 0.8f); reach = Mathf.MoveTowards(reach, 0.2f, Dt); });
            yield return Cue();
            if (Mate == null) yield break;
            bool lead = Index == 0;
            if (lead)
            {
                cable = cable ?? Line(Current, 16);
                arc = arc ?? Line(Current, 16);
                cable.Width = 0.28f;
                cable.Crackle = 0.22f;
                AudioHub.I.Play(Sfx.Warning, 0.35f, 0.9f);
            }
            // It comes through the ring at the mark, having turned towards it all the way in.
            float sweep = Sweep / Haste, cross = Crossing(z0) * sweep, first = Mark - Way * Round * cross, a0 = A;
            yield return Over(1.1f / Haste, k =>
            {
                A = a0 + Tunnel.Delta(a0, first + Side * Half) * Tunnel.EaseInOut(k);
                reach = charge = Tunnel.EaseOut(k);
                if (!lead) return;
                if (Mate == null) { Drop(); return; }
                Stretch();
                cable.Warn(0.6f * k);
                Marked(k);
            });
            Busy = true;
            if (lead && Mate != null) AudioHub.I.Play(Sfx.PlayerDie, 0.18f, 2f);
            yield return Over(sweep, k =>
            {
                A = first + Way * Round * k * sweep + Side * Half;
                Z = Mathf.Lerp(z0, Past, k * k * 0.4f + k * 0.6f);
                Throttle = 1.6f;
                if (Mate == null) { charge = 0f; if (lead) Drop(); return; }
                if (!lead) return;
                Stretch();
                cable.Fire();
                if (Z > 0f) Marked(1f); else arc.Off();
            });
            charge = 0f;
            if (lead) { cable?.Off(); arc?.Off(); }
            float a1 = A;
            yield return Over(0.4f, k => { S = Mathf.Lerp(1f, 2.5f, k); Z = Past - 5f * k; });
            yield return Over(1.6f, k =>
            {
                Z = Mathf.Lerp(Past - 5f, z0, Tunnel.EaseOut(k));
                S = Mathf.Lerp(2.5f, 1f, Tunnel.EaseInOut((k - 0.4f) / 0.6f));
                A = a1 + Side * 0.4f * k;
                reach = 1f - k;
                Heading = Vector3.Slerp(Vector3.forward, Vector3.back, (k - 0.7f) / 0.3f);
            });
            Heading = Vector3.zero;
            Busy = false;
        }

        /// <summary>How far through the sweep it reaches the ring, 0 to 1.</summary>
        static float Crossing(float z0)
        {
            float part = z0 / (z0 - Past);       // of the way in depth; solve 0.4 k k + 0.6 k = part
            return (-0.6f + Mathf.Sqrt(0.36f + 1.6f * part)) / 0.8f;
        }

        IEnumerator Alone()
        {
            Drop();
            yield return Over(1.6f / Haste, k => { Track(Ship.Angle, 0.5f); Z = Mathf.MoveTowards(Z, 16f, Dt * 6f); reach = Mathf.MoveTowards(reach, 0.5f, Dt); });
            yield return Turn();
            yield return Over(0.5f, k => charge = k);
            for (int i = 0; i < 2 && Ship.Alive; i++)
            {
                G.Shots.FireEnemy(spark.position, Ship.Angle, ShotSpeed);
                yield return Wait(0.35f);
            }
            charge = 0f;
        }

        /// <summary>The cable, along the ring's curve from one reel to the other.</summary>
        void Stretch()
        {
            var mate = (Tether)Mate;
            float a = Tunnel.AngleOf(E.Pos), b = a + Tunnel.Delta(a, Tunnel.AngleOf(mate.E.Pos));
            cable.Lay(a, b, E.Pos.z);
            cable.At[0] = spark.position;
            cable.At[cable.At.Length - 1] = mate.spark.position;
        }

        void Marked(float k) { arc.Lay(Mark - Half - 0.16f, Mark + Half + 0.16f, 0f); arc.Warn(k); }

        void Drop()
        {
            if (cable != null && cable.Live) { Effects.I.Sparks(cable.At[8], Current, 10); AudioHub.I.Play(Sfx.Zap, 0.7f, 1f); }
            cable?.Off();
            arc?.Off();
        }

        protected override void Pose()
        {
            spin += Dt * (90f + 900f * charge);
            // Held out towards the other one.
            boom.localRotation = Quaternion.Euler(0f, Mathf.Lerp(12f, 78f, reach) * (Index == 0 ? 1f : -1f), 0f);
            reel.localRotation = Quaternion.Euler(0f, 0f, spin);
            spark.localScale = Vector3.one * (0.15f + charge * UnityEngine.Random.Range(0.7f, 1.2f));
        }

        protected override void Ended() { cable = null; arc = null; }
    }
}
