using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;

// KoboldKare Kontinues: a performance log that runs while /testmode is on (on the host). Once a second it writes a
// line to a CSV file in the game's save folder (Application.persistentDataPath/perf, e.g.
// C:\Users\<you>\AppData\LocalLow\Naelstrof\KoboldKare\perf\perf-20261230-153000.csv), so it can be read afterwards
// or while playing. Columns:
//   time            seconds since the log started
//   fps, avg_ms     frames in that second and their average length
//   worst_ms        the longest frame (a stutter shows here), slow_frames: frames over 33 ms (below 30 fps)
//   kobolds         kobolds in the scene, in_sex: kobolds with a dick inside someone
//   streams         cum/milk streams alive / pool size, streams_dropped: streams not shown because all were out
//   orgasms         orgasms in that second
//   keywords_ms, belly_ms, throb_ms, geneview_ms: time our own systems took in that second (all kobolds together)
//   mono_mb         managed memory, gc: garbage collections in that second
// Our systems measure themselves with `using var _ = PerfLog.Measure(PerfLog.Section.X);` at the top of the
// method; while the log is off that costs next to nothing.
public class PerfLog : MonoBehaviour {
    public enum Section { Keywords, Belly, Throb, GeneView }
    private static readonly int sectionCount = Enum.GetValues(typeof(Section)).Length;

    private const float slowFrameSeconds = 1f / 30f;

    private static PerfLog instance;
    private static readonly long[] sectionTicks = new long[sectionCount];
    private static int orgasms;

    private StreamWriter writer;
    private float started;
    private float windowStart;
    private int frames;
    private float frameTimeSum;
    private float worstFrame;
    private int slowFrames;
    private int lastGcCount;
    private int lastMisses;

    public static string FilePath { get; private set; }
    public static bool Running => instance != null;

    // ---------- Turned on and off by /testmode ----------

    public static void SetRunning(bool run) {
        if (run && instance == null) {
            var host = new GameObject("PerfLog");
            DontDestroyOnLoad(host);
            instance = host.AddComponent<PerfLog>();
        } else if (!run && instance != null) {
            Destroy(instance.gameObject);
            instance = null;
        }
    }

    // ---------- Called by the game ----------

    public readonly struct Timer : IDisposable {
        private readonly int section;
        private readonly long start;

        public Timer(int section, long start) {
            this.section = section;
            this.start = start;
        }

        public void Dispose() {
            if (section >= 0) {
                sectionTicks[section] += Stopwatch.GetTimestamp() - start;
            }
        }
    }

    public static Timer Measure(Section section) {
        return instance != null ? new Timer((int)section, Stopwatch.GetTimestamp()) : new Timer(-1, 0);
    }

    public static void CountOrgasm() {
        if (instance != null) {
            orgasms++;
        }
    }

    // ---------- Logging ----------

    private void Awake() {
        string folder = Path.Combine(Application.persistentDataPath, "perf");
        Directory.CreateDirectory(folder);
        FilePath = Path.Combine(folder, $"perf-{DateTime.Now:yyyyMMdd-HHmmss}.csv");
        writer = new StreamWriter(FilePath, false, new UTF8Encoding(false)) { AutoFlush = true };
        writer.WriteLine($"# KoboldKare Kontinues performance log, {DateTime.Now:yyyy-MM-dd HH:mm:ss}, scene {SceneManager.GetActiveScene().name}, " +
                         $"{Screen.width}x{Screen.height}, quality {QualitySettings.names[QualitySettings.GetQualityLevel()]}, " +
                         $"{SystemInfo.graphicsDeviceName}, {SystemInfo.processorType}, editor {Application.isEditor}");
        writer.WriteLine("time,fps,avg_ms,worst_ms,slow_frames,kobolds,in_sex,streams,streams_dropped,orgasms," +
                         "keywords_ms,belly_ms,throb_ms,geneview_ms,mono_mb,gc");
        started = windowStart = Time.unscaledTime;
        lastGcCount = GC.CollectionCount(0);
        lastMisses = MozzarellaPool.instance != null ? MozzarellaPool.instance.Misses : 0;
        Array.Clear(sectionTicks, 0, sectionCount);
        orgasms = 0;
    }

    private void Update() {
        float dt = Time.unscaledDeltaTime;
        frames++;
        frameTimeSum += dt;
        worstFrame = Mathf.Max(worstFrame, dt);
        if (dt > slowFrameSeconds) {
            slowFrames++;
        }
        if (Time.unscaledTime - windowStart >= 1f) {
            WriteLine();
        }
    }

    private void WriteLine() {
        int kobolds = 0, inSex = 0;
        foreach (Kobold k in KoboldContacts.All) {
            if (k == null) {
                continue;
            }
            kobolds++;
            foreach (var dick in k.activeDicks) {
                if (dick.inside) {
                    inSex++;
                    break;
                }
            }
        }
        MozzarellaPool pool = MozzarellaPool.instance;
        string streams = pool != null ? $"{pool.InUse}/{pool.Capacity}" : "-";
        int misses = pool != null ? pool.Misses : 0;
        int gcCount = GC.CollectionCount(0);

        var line = new StringBuilder();
        line.Append((Time.unscaledTime - started).ToString("0")).Append(',');
        line.Append(frames).Append(',');
        line.Append(Ms(frameTimeSum / Mathf.Max(frames, 1))).Append(',');
        line.Append(Ms(worstFrame)).Append(',');
        line.Append(slowFrames).Append(',');
        line.Append(kobolds).Append(',');
        line.Append(inSex).Append(',');
        line.Append(streams).Append(',');
        line.Append(misses - lastMisses).Append(',');
        line.Append(orgasms).Append(',');
        for (int i = 0; i < sectionCount; i++) {
            line.Append((sectionTicks[i] * 1000.0 / Stopwatch.Frequency).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)).Append(',');
        }
        line.Append((Profiler.GetMonoUsedSizeLong() / (1024f * 1024f)).ToString("0", System.Globalization.CultureInfo.InvariantCulture)).Append(',');
        line.Append(gcCount - lastGcCount);
        writer.WriteLine(line.ToString());

        windowStart = Time.unscaledTime;
        frames = 0;
        frameTimeSum = 0f;
        worstFrame = 0f;
        slowFrames = 0;
        orgasms = 0;
        lastGcCount = gcCount;
        lastMisses = misses;
        Array.Clear(sectionTicks, 0, sectionCount);
    }

    private static string Ms(float seconds) {
        return (seconds * 1000f).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
    }

    private void OnDestroy() {
        writer?.Dispose();
        writer = null;
        if (instance == this) {
            instance = null;
        }
    }
}
