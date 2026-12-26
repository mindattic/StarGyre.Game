using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using Unity.Profiling;
using Unity.Profiling.LowLevel.Unsafe;
using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// Where a frame's time goes (RSG-T292): -profile S logs, after S seconds of play, what cost most over the next 200 frames. A build
    /// made with -Development names every script; a release build only the engine's own totals. -tune name=value,... sets fields of
    /// Tuning for the run, to try the game with something off. -spikes S instead tells, from then on, what every frame over a tenth of a second went on.
    /// </summary>
    public sealed class FrameProfile : MonoBehaviour
    {
        const int Frames = 200;
        float after;
        bool spikes;
        int told, again;
        double clock;
        int frames;
        readonly List<(string name, ProfilerRecorder r)> on = new List<(string, ProfilerRecorder)>();
        double[] sum;

        public static void Install(GameObject root)
        {
            string[] args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i + 1 < args.Length; i++)
            {
                if (args[i] == "-tune") Set(args[i + 1]);
                if (args[i] == "-spikes" && float.TryParse(args[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float at)) { var f = root.AddComponent<FrameProfile>(); f.after = at; f.spikes = true; }
                if (args[i] == "-profile" && float.TryParse(args[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float s)) root.AddComponent<FrameProfile>().after = s;
            }
        }

        static void Set(string all)
        {
            Tuning.D.profile = Quality.Custom;
            foreach (string one in all.Split(','))
            {
                string[] two = one.Split('=');
                FieldInfo f = two.Length == 2 ? typeof(TuningData).GetField(two[0]) : null;
                if (f == null) { Debug.LogWarning("[StarGyre] no tuning called " + one); continue; }
                f.SetValue(Tuning.D, System.Convert.ChangeType(two[1], f.FieldType, System.Globalization.CultureInfo.InvariantCulture));
            }
        }

        void Update()
        {
            if (Time.unscaledTime < after) return;
            if (on.Count == 0)
            {
                var all = new List<ProfilerRecorderHandle>();
                ProfilerRecorderHandle.GetAvailable(all);
                foreach (ProfilerRecorderHandle h in all)
                {
                    ProfilerRecorderDescription d = ProfilerRecorderHandle.GetDescription(h);
                    if (d.UnitType == ProfilerMarkerDataUnit.TimeNanoseconds) on.Add((d.Name, new ProfilerRecorder(h, 1, ProfilerRecorderOptions.StartImmediately | ProfilerRecorderOptions.WrapAroundWhenCapacityReached | ProfilerRecorderOptions.SumAllSamplesInFrame)));
                }
                sum = new double[on.Count];
                return;
            }
            if (spikes)
            {
                // The engine's own count of a frame is ready one frame later than the clock's, so both are told.
                if (Time.unscaledDeltaTime >= 0.1f && told < 12) { told++; again = 6; }
                double now = System.Diagnostics.Stopwatch.GetTimestamp() * 1000.0 / System.Diagnostics.Stopwatch.Frequency, real = now - clock;
                clock = now;
                if (again-- <= 0) return;
                var one = new StringBuilder($"[StarGyre] spike of {Time.unscaledDeltaTime * 1000f:0} ms ({real:0} by the machine's own clock) at {Time.unscaledTime:0.0} s, frame {Time.frameCount}:\n");
                foreach (var x in on.Where(o => o.r.Valid && o.r.LastValue > 3000000 && o.r.LastValue < 20000000000L).OrderByDescending(o => o.r.LastValue).Take(45)) one.Append((x.r.LastValue * 1e-6).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)).Append("  ").Append(x.name).Append('\n');
                Debug.Log(one.ToString());
                return;
            }
            for (int i = 0; i < on.Count; i++) if (on[i].r.Valid) sum[i] += on[i].r.LastValue;
            if (++frames < Frames) return;
            var s = new StringBuilder($"[StarGyre] frame profile, {on.Count} markers, ms a frame:\n");
            foreach (var x in on.Select((o, i) => (o.name, ms: sum[i] / Frames * 1e-6)).OrderByDescending(o => o.ms).Take(70)) s.Append(x.ms.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture)).Append("  ").Append(x.name).Append('\n');
            Debug.Log(s.ToString());
            foreach (var o in on) o.r.Dispose();
            enabled = false;
        }
    }
}
