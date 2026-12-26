using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The Crossing (RSG-T295): the flight from one stage's world into the next, and the only place where one is taken down and the other
    /// built. The old world ends at a torn edge that rides in with the rail, its pieces lifting off as they go by; between the worlds it is
    /// dark, with threads drawn off ahead and pieces of both adrift; then pieces of the new one come out of the dark, more and more of
    /// them, and settle until it stands. The new place is made meanwhile, a few milliseconds a frame, and the dark goes on for as long as
    /// that takes. Railscape ticks it round the scenery it is showing. Half of one, the arrival alone, starts a stage from the menu.
    /// </summary>
    public sealed partial class Crossing : MonoBehaviour
    {
        public static Crossing I { get; private set; }

        const float Share = 5f;                                 // milliseconds of building in a frame
        const float Edge = 205f, SoonEdge = 190f;               // past where the veil is whole
        const float Behind = Tunnel.CameraZ - 34f;
        const float Late = 0.025f;
        static readonly Color Thread = new Color(0.72f, 0.66f, 1f);
        static readonly Color Dim = new Color(0.013f, 0.011f, 0.028f);

        Railscape rail;
        Transform nursery, attic, adrift;
        Scenic leaving, coming;
        Theme from, to;
        bool half, swapped, swapping, busy;
        float age, clock, ends, begins, pace, cruise, opened, heldFor;
        Color ambient;

        /// <summary>From the first of the old world's going to the last of the new one's coming.</summary>
        internal bool Busy => busy;
        internal bool Swapping => swapping;
        internal bool Swapped => swapped;
        /// <summary>Both worlds are to be seen, the one ending where the dark begins.</summary>
        internal bool Both => !half;
        internal float Ends => ends;
        internal float Begins => begins;
        /// <summary>The dark goes on, and nothing drifts in it, while the ship lies at the rendezvous (RSG-T193).</summary>
        internal bool Waiting { get; set; }
        /// <summary>0 to 1: how far the old world has begun to give way.</summary>
        internal float Loose => half ? 0f : Mathf.SmoothStep(0f, 1f, (Edge - ends) / 70f);
        /// <summary>The dark between the worlds is whole, or has been.</summary>
        internal bool Dark => !busy || swapped || Rising >= 0.98f;
        /// <summary>The new world stands round the ship: its stage may begin.</summary>
        internal bool Arrived => !busy || (swapped && begins < 4f);
        internal bool Keeps(Scenic s) => swapping && !half && s == leaving;
        /// <summary>How much of what shows is the dark between.</summary>
        internal float Depth => !busy ? 0f : swapped ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(14f, 145f, begins)) : Rising;
        float Rising => Mathf.SmoothStep(0f, 1f, half ? age / 0.6f : (age - 0.2f) / 2.6f);

        internal void Init(Railscape on)
        {
            I = this;
            rail = on;
            nursery = new GameObject("World to come").transform;            // out of sight, and not under the rail, where everything counts as standing
            nursery.position = new Vector3(0f, 1000f, 0f);
            attic = new GameObject("World gone").transform;
            attic.gameObject.SetActive(false);
            adrift = new GameObject("Adrift").transform;
            adrift.SetParent(transform, false);
            // Cards that many things hold on to: they must not belong to whichever place asks first.
            for (int i = 0; i < 16; i++) Look.CloudCard(i);
            _ = Look.HaloCard;
        }

        // ---------------------------------------------------------------- called by the game

        /// <summary>Fly from the world that is showing to another. arrival: only the second half of it.</summary>
        internal void Begin(Theme next, int stage, bool arrival)
        {
            if (busy) Drop();
            busy = true;
            half = arrival;
            swapped = false;
            from = rail.CurrentTheme;
            to = next;
            leaving = rail.View;
            coming = null;
            age = opened = heldFor = 0f;
            ends = Edge;
            begins = SoonEdge;
            pace = rail.Pace;
            cruise = Mathf.Clamp(Mathf.Max(pace, next.RailSpeed) * 1.25f, 42f, 58f);
            ambient = RenderSettings.ambientLight;
            sinceBig = sinceNear = 0f;
            sown = 0;
            old.Clear(); fresh.Clear();
            restless.Clear(); hidden.Clear(); airs.Clear();
            Tally(stage);
            Prepare(next, stage, true);
        }

        /// <summary>Make a stage's place ready while something else is being flown, for a stage that follows with no crossing.</summary>
        internal void Prepare(Theme next, int stage, bool toCross)
        {
            Abandon();
            makingFor = next;
            making = Making(next, stage, toCross);
        }
        /// <summary>Whether what Prepare was asked for is done.</summary>
        internal bool Prepared => making == null;

        /// <summary>The run was ended, or the world changed by hand: put everything back as if there had been no crossing.</summary>
        internal void Drop()
        {
            if (!busy) { Abandon(); return; }
            foreach (MeshRenderer r in hidden) if (r != null) r.forceRenderingOff = false;
            if (leaving != null) { leaving.Mend(); if (leaving != rail.View) Discard(leaving); }
            if (coming != null) coming.Mend();
            Abandon();
            leaving = null;
            Finish();
        }

        void Abandon()
        {
            Slices.Forget();
            if (made != null && made.transform.parent == nursery) Discard(made);
            made = null;
            making = null;
            makingFor = null;
        }

        void Finish()
        {
            busy = swapped = Waiting = false;
            Settle();
            foreach (MeshRenderer r in hidden) if (r != null) r.forceRenderingOff = false;
            foreach (MeshRenderer r in airs) if (r != null) r.forceRenderingOff = false;
            hidden.Clear(); airs.Clear();
            old.Clear(); fresh.Clear();
            coming = null;
            from = to = null;
            rail.OverrideWeight = 0f;
            rail.SpeedScale = 1f;
            RenderSettings.ambientLight = ambient;
            if (AudioHub.I != null) AudioHub.I.Fade = 1f;
        }

        /// <summary>Turn back what was held turned, before its own scenery turns it.</summary>
        void Settle()
        {
            foreach (Scenic.Bulk b in restless) if (b.Turned) { if (b.It.T != null) b.It.T.localRotation = b.Was; b.Turned = false; }
            restless.Clear();
        }

        // ---------------------------------------------------------------- the frame's share of making and unmaking

        IEnumerator making;
        Theme makingFor;
        Scenic made;            // built, or being built
        string doing = "";

        void Update()
        {
            Watch();
            Slices.Share(Share);
            // Something is always done, however late the frame is; and what can't be cut any smaller has a frame to itself.
            while (making != null)
            {
                if (!Timed(making)) { making = null; makingFor = null; }
                if (Slices.Spent) break;
            }
            // One lot of unmaking a frame, and never in one that built something: what is destroyed is paid for later.
            if (making == null && trash.Count > 0 && !Slices.Spent && !Timed(trash[0])) trash.RemoveAt(0);
            if (busy && !swapped && !Waiting && making == null && Rising >= 1f && (half || ends < 78f)) Swap();
        }

        bool Timed(IEnumerator work)
        {
            long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
            bool more = work.MoveNext();
            float ms = 1000f * (System.Diagnostics.Stopwatch.GetTimestamp() - t0) / System.Diagnostics.Stopwatch.Frequency;
            slices++;
            spent += ms;
            if (ms > longest) { longest = ms; longestAt = doing; }
            return more;
        }

        IEnumerator Making(Theme t, int stage, bool shows)
        {
            doing = "images";
            Stones.For(stage);
            StarGyre.Finish.Ahead();
            AudioHub.I.Ready(Songbook.ForStage(stage), t.Music);
            foreach (Surface s in Enum.GetValues(typeof(Surface))) while (!Skins.Ahead(s)) { Slices.Share(0f); yield return null; }

            Scenic place = rail.Built(t);
            if (place == null || place == leaving)
            {
                doing = "code";
                place = made = rail.Bring(t, nursery);
                if (place != null)
                {
                    IEnumerator<bool> code = Slices.Compiled(place.GetType(), typeof(Winding));
                    while (code.MoveNext()) yield return null;
                    place.MadeFor = stage;
                    place.Begin(rail);
                    doing = place.At;
                    yield return null;
                    while (place.Unbuilt) { place.Work(); doing = place.At; yield return null; }
                    place.Rehearse(t);
                    doing = place.At;
                    yield return null;
                    while (place.Unbuilt) { place.Work(); doing = place.At; yield return null; }
                }
            }
            made = place;
            if (place != null)
            {
                // Only what comes round after the edge is ever seen, so all of it starts put away.
                doing = "its pieces";
                foreach (Scenic.Item it in place.Streamed)
                {
                    if (it.T == null) continue;
                    FarShapes.Learn(it);
                    if (shows)
                    {
                        Scenic.Bulk b = Scenic.Measure(it);
                        if (b != null) fresh.Add(b);
                        if (it.T.gameObject.activeSelf) { it.T.gameObject.SetActive(false); it.Away = it.Home == null; }
                    }
                    yield return null;
                }
                var meshes = new HashSet<Mesh>();
                doing = "its surfaces";
                foreach (MeshRenderer r in place.GetComponentsInChildren<MeshRenderer>(true))
                    if (r.TryGetComponent(out MeshFilter f) && f.sharedMesh != null && Solid.IsSolid(r.sharedMaterial) && meshes.Add(f.sharedMesh)) { Solid.Learn(f.sharedMesh); yield return null; }
                // The card makes a pipeline for each kind of surface the first time it draws one, and stops everything while it does.
                // So each kind is drawn once now, too small to see, one in a frame.
                doing = "its first drawing";
                var kinds = new HashSet<string>();
                Camera eye = Camera.main;
                if (eye != null)
                    foreach (MeshRenderer r in place.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        if (r == null || !r.TryGetComponent(out MeshFilter f) || f.sharedMesh == null) continue;
                        bool drew = false;
                        foreach (Material m in r.sharedMaterials)
                        {
                            if (m == null || !kinds.Add(m.shader.name + m.renderQueue + "/" + f.sharedMesh.vertexAttributeCount + "/" + f.sharedMesh.GetVertexBufferStride(0) + "/" + r.shadowCastingMode + string.Join(",", m.shaderKeywords))) continue;
                            Graphics.DrawMesh(f.sharedMesh, Matrix4x4.TRS(eye.transform.position + eye.transform.forward * 12f, Quaternion.identity, Vector3.one * 0.00001f), m, r.gameObject.layer, eye, 0, null, r.shadowCastingMode, r.receiveShadows);
                            drew = true;
                        }
                        if (drew) { Slices.Share(0f); yield return null; }
                    }
                Debug.Log($"[StarGyre] first drawing: {kinds.Count} kinds of surface");
            }
            doing = "the land";
            rail.ReadyLand(t);
            yield return null;
            doing = "the boss's code";
            Type boss = BossCatalog.ClassOf(stage);
            if (boss != null) { IEnumerator<bool> code = Slices.Compiled(boss, typeof(MonoBehaviour)); while (code.MoveNext()) yield return null; }
            doing = "the music";
            while (!AudioHub.I.Has(Songbook.ForStage(stage), t.Music)) { Slices.Share(0f); yield return null; }
            if (!shows && place != null && place.transform.parent == nursery) { rail.Adopt(t, place); made = null; }      // it waits there, put away
            doing = "";
        }

        /// <summary>The dark is whole and the new place is built: it takes over, beginning far off.</summary>
        void Swap()
        {
            doing = "the change";
            swapping = true;
            coming = made;
            made = null;
            if (coming != null)
            {
                float a0 = Time.realtimeSinceStartup;
                rail.Adopt(to, coming);
                if (Time.realtimeSinceStartup - a0 > 0.008f) Debug.Log($"[StarGyre] slow: adopted in {(Time.realtimeSinceStartup - a0) * 1000f:0} ms");
                coming.WorldBegins = begins;
                coming.Reaching = 0f;
            }
            float t0 = Time.realtimeSinceStartup;
            Game.I.TakeTheme(to);
            if (Time.realtimeSinceStartup - t0 > 0.008f) Debug.Log($"[StarGyre] slow: theme taken in {(Time.realtimeSinceStartup - t0) * 1000f:0} ms");
            swapping = false;
            swapped = true;
            rail.SpeedScale = pace / Own;           // SetTheme put it back to 1
            if (coming != null) coming.Loose(airs);
            if (half && leaving != null)
            {
                if (leaving != coming) Discard(leaving);
                old.Clear();
                leaving = null;
            }
            heldFor = Mathf.Max(0f, age - (half ? 0.6f : 2.8f));
        }
    }
}
