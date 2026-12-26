using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The Repair Tender (RSG-T251): a yard ship that stands off behind the others and swings a long torch arm at one of them after
    /// another. While its green beam is on a ship it is welding; when it stops, that ship is whole again and has armour bolted on that takes
    /// two more shots. Shoot the tender and the beam dies and every plate it put on falls off. With nobody to mend it turns the
    /// torches on you.
    /// </summary>
    public sealed class RepairTender : AttackStyle
    {
        const int Extra = 2, Most = 4;
        static readonly Color Torch = new Color(0.35f, 1f, 0.55f);

        sealed class Ward { public Enemy E; public int Full; public Transform Patch; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Foes.Add<RepairTender>("RepairTender", new Foe { Hp = 5, Points = 800, Radius = 1.3f, HoldZ = 22f, Near = 13f, Big = true, Color = Torch });

        Transform armL, armR, torchL, torchR;
        Transform beam;
        readonly List<Ward> wards = new List<Ward>();
        Enemy ward;
        float heat, countIn, spark;
        bool left, over;

        protected override void Build(Transform root)
        {
            FoeArt.Ship(root, "SpaceSphinx", 1, Livery.Grey, 4.4f);
            for (int s = -1; s <= 1; s += 2) FoeArt.Jet(root, new Vector3(s * 0.6f, 0f, -2.1f), 0.4f, 1.2f, Torch);
            Kitbash.Of("Storage_Cap").Fill(1.5f, 0.5f, 1.8f).Paint(Livery.Grey, new Color(0.3f, 0.48f, 0.36f), 0f).Put(root, new Vector3(0f, 0.55f, -0.5f));
            var arms = new Transform[2];
            for (int s = 0; s < 2; s++)
            {
                bool l = s == 0;
                Transform a = arms[s] = FoeArt.Joint(root, l ? "ArmL" : "ArmR", new Vector3(l ? -1f : 1f, 0.2f, 0.3f));
                Kitbash.Of("Bridge_TurretRotator").Fit(0.8f).Paint(Livery.Grey, FoeArt.Steel, 0f).Put(a);
                Kitbash.Of("Storage_Arm").Fit(2.6f).Pivot(0f, 0f, -1f).Mirror(l).Paint(Livery.Grey, new Color(0.45f, 0.7f, 0.52f), 0f).Put(a);
                Kitbash.Of("Bridge_TurretNeck").Fit(0.6f).Paint(Livery.Grey, FoeArt.Gunmetal, 0f).Put(a, new Vector3(0f, 0f, 2.5f));
                Transform t = FoeArt.Lamp(a, l ? "TorchL" : "TorchR", new Vector3(0f, 0f, 2.9f), Torch, 0.6f);
                FoeArt.Weld(a, t);
            }
            FoeArt.Weld(root, arms);
        }

        protected override void Rig()
        {
            armL = Find("ArmL"); armR = Find("ArmR"); torchL = Find("TorchL"); torchR = Find("TorchR");
            Tilt = 10f; Agility = 3f;
            beam = Blaze.Beam(E.transform, "Beam", Torch);
            beam.gameObject.SetActive(false);
        }

        protected override IEnumerator Attack()
        {
            yield return Over(0.7f / Haste, k => A += 0.12f * Dt);
            Enemy next = Pick();
            if (next == null)
            {
                if (Company()) yield break;
                yield return Cut();
                yield break;
            }
            left = !left;
            ward = next;
            yield return Wait(0.45f);     // the arm swings round to it
            float strike = 1.7f / Haste;
            for (float t = 0f; t < strike && Good(ward); t += Dt) { heat = Mathf.Min(1f, heat + Dt * 4f); yield return null; }
            if (Good(ward)) Mended(ward);
            ward = null;
            yield return Over(0.3f, k => heat = 0f);
        }

        static bool Good(Enemy e) => e != null && !e.Dead && (e.State == Enemy.Phase.Hold || e.State == Enemy.Phase.Enter);

        /// <summary>Is there still anyone it looks after, mended already or away on a dive?</summary>
        bool Company() { foreach (Ward w in wards) if (w.E != null && !w.E.Dead && w.E.State != Enemy.Phase.Leave) return true; return false; }

        /// <summary>One that has been hurt if there is one, or else the nearest that has no armour yet.</summary>
        Enemy Pick()
        {
            int patched = 0;
            foreach (Ward w in wards) if (w.Patch != null) patched++;
            Enemy best = null;
            float least = float.MaxValue;
            foreach (Ward w in wards)
            {
                if (!Good(w.E) || w.E.State != Enemy.Phase.Hold || w.E.transform.Find("Patch") != null) continue;
                bool hurt = w.E.Hp < w.Full;
                if (!hurt && patched >= Most) continue;
                float d = Vector3.Distance(w.E.Pos, E.Pos) - (hurt ? 100f : 0f);
                if (d < least) { least = d; best = w.E; }
            }
            return best;
        }

        void Mended(Enemy e)
        {
            Ward w = wards.Find(x => x.E == e);
            if (w == null) return;
            e.Mend(w.Full + Extra);
            // Between it and you, upright on the ring.
            w.Patch = Foes.Copy("tender patch", e.transform, Armour);
            w.Patch.name = "Patch";
            w.Patch.localScale = Vector3.one * Mathf.Clamp(e.Radius, 0.6f, 2f);
            AudioHub.I.Play(Sfx.Ping, 0.3f, 0.6f);
            Effects.I.Sparks(e.Pos, Torch, 10);
        }

        static void Armour(Transform root)
        {
            for (int i = 0; i < 3; i++)
            {
                float a = (90f + i * 120f) * Mathf.Deg2Rad;
                Kitbash.Of("SpaceSphinx_ShieldPlate").Fit(1.15f).Paint(Livery.Grey, new Color(0.45f, 0.62f, 0.5f), 0f).Put(root, new Vector3(Mathf.Cos(a) * 0.62f, Mathf.Sin(a) * 0.62f, -0.75f), new Vector3(0f, 0f, i * 120f));
                MeshKit.Child(root, "Seam", MeshKit.Box(new Vector3(0.62f, 0.05f, 0.05f)), Look.Glow(Torch, 1.6f), new Vector3(-Mathf.Cos(a) * 0.32f, -Mathf.Sin(a) * 0.32f, -0.95f), new Vector3(0f, 0f, 90f + i * 120f));
            }
            FoeArt.Weld(root);
        }

        static void Drop(Ward w)
        {
            if (w.Patch == null) return;
            Breakup.I.Wreck(w.Patch, w.Patch.position, Vector3.back * 2f, 0.8f, 0.7f, 0f, 3);
            w.Patch.name = "Gone";
            Object.Destroy(w.Patch.gameObject);
            w.Patch = null;
        }

        /// <summary>Nobody left to mend: both torches come round and spit at you in turn.</summary>
        IEnumerator Cut()
        {
            yield return Turn();
            AudioHub.I.Play(Sfx.Warning, 0.25f, 1.3f);
            yield return Over(0.8f / Haste, k => { heat = 0.8f * k; Track(Ship.Angle, 0.7f); });
            for (int i = 0; i < 4 && Ship.Alive; i++)
            {
                Vector3 from = (i % 2 == 0 ? torchL : torchR).position;
                G.Shots.FireEnemy(from, Ship.Angle, ShotSpeed);
                Effects.I.Muzzle(from, Torch, 0.7f);
                yield return Wait(0.32f / Haste);
            }
            yield return Over(0.5f, k => heat = 0.8f * (1f - k));
        }

        protected override void Pose()
        {
            if (over) return;
            countIn -= Dt;
            if (countIn <= 0f) { countIn = 0.2f; Count(); }
            for (int i = wards.Count - 1; i >= 0; i--)
            {
                Ward w = wards[i];
                if (w.E == null || w.E.Dead) { wards.RemoveAt(i); continue; }
                if (w.Patch == null) continue;
                w.Patch.localRotation = Tunnel.FaceCentre(Tunnel.AngleOf(w.E.Pos));
                if (w.E.Hp <= w.Full) Drop(w);
            }
            bool on = Good(ward);
            Swing(armL, left && on, -1f);
            Swing(armR, !left && on, 1f);
            bool welding = on && heat > 0f;
            beam.gameObject.SetActive(welding);
            torchL.localScale = Vector3.one * (on && !left ? 0.15f : 0.15f + heat * Random.Range(0.7f, 1.3f));
            torchR.localScale = Vector3.one * (on && left ? 0.15f : 0.15f + heat * Random.Range(0.7f, 1.3f));
            if (!welding) return;
            Vector3 from = (left ? torchL : torchR).position, to = ward.Pos;
            float wide = heat * Random.Range(0.1f, 0.15f), size = Mathf.Max(0.01f, E.transform.lossyScale.x);
            beam.position = from;
            if ((to - from).sqrMagnitude > 0.001f) beam.rotation = Quaternion.LookRotation(to - from);
            beam.localScale = new Vector3(wide, wide, Vector3.Distance(from, to)) / size;
            spark -= Dt;
            if (spark > 0f) return;
            spark = 0.09f;
            Effects.I.Sparks(to + Random.insideUnitSphere * ward.Radius * 0.6f, Torch, 2);
        }

        /// <summary>Learn how strong each of the others is before anyone has shot at it. What is thrown, or one of many, isn't worth mending.</summary>
        void Count()
        {
            foreach (Enemy e in G.EnemiesView)
                if (e != null && !e.Dead && e != E && e.Kind != EnemyKind.Gold && !(e.Style is RepairTender) && !(e.Style is DecoyShell) && !(e.Style is Skiff) && !(e.Style is Swarm) && !(e.Style is Spinner)
                    && wards.Find(w => w.E == e) == null)
                {
                    // Under another tender's plates it is stronger than it was made.
                    wards.Add(new Ward { E = e, Full = Mathf.Max(1, e.Hp - (e.transform.Find("Patch") != null ? Extra : 0)) });
                }
        }

        void Swing(Transform arm, bool at, float side)
        {
            Quaternion rest = Quaternion.Euler(-8f, side * 14f, 0f);
            if (at) rest = Quaternion.Inverse(arm.parent.rotation) * Quaternion.LookRotation(ward.Pos - arm.position, arm.parent.up);
            arm.localRotation = Quaternion.Slerp(arm.localRotation, rest, 1f - Mathf.Exp(-Dt * 7f));
        }

        protected override void Ended()
        {
            over = true;
            ward = null;
            beam.gameObject.SetActive(false);
            foreach (Ward w in wards)
            {
                if (w.E == null || w.E.Dead || w.Patch == null) continue;
                w.E.Mend(Mathf.Min(w.E.Hp, w.Full));
                Drop(w);
            }
            wards.Clear();
        }
    }
}
