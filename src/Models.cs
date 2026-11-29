using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Threading;

namespace OnRife
{
    internal enum JobKind { ImageSr, VideoSr, FrameInterp, VideoBoth }

    internal enum JobState { Queued, Running, Done, Failed, Cancelled }

    internal enum LogLevel { Info, Ok, Warn, Error, Stage }

    internal class LogEntry
    {
        public DateTime Time = DateTime.Now;
        public string Text = "";
        public LogLevel Level = LogLevel.Info;
    }

    internal class JobOptions
    {

        public string InputPath = "";
        public string OutputPath = "";

        public string ImageEngine = "waifu2x";
        public string ImageModel = "models-cunet";
        public string EsrganModel = "realesrgan-x4plus-anime";
        public int Scale = 4;
        public int TargetLongEdge = 0;
        public int Denoise = 0;
        public string ImageFormat = "png";

        public int TargetWidth = 0;
        public int TargetHeight = 0;
        public int TileSize = 0;
        public string GpuId = "auto";

        public double TargetFps = 60;
        public string RifeModel = "rife-v4.6";
        public bool RifeUhd = false;
        public bool RifeTta = false;

        public string Encoder = "libx264";
        public int Crf = 18;
        public string Preset = "medium";
        public bool KeepAudio = true;

        public JobOptions Clone()
        {
            return (JobOptions)this.MemberwiseClone();
        }
    }

    internal class Job
    {
        public string Id;
        public JobKind Kind;
        public string Title = "";
        public string Input = "";
        public string Output = "";
        public JobOptions Opt = new JobOptions();
        public JobState State = JobState.Queued;
        public int Progress = 0;
        public string Stage = "等待中";
        public string Error = "";
        public DateTime Created = DateTime.Now;
        public DateTime Started = DateTime.MinValue;
        public DateTime Finished = DateTime.MinValue;
        public readonly List<LogEntry> Log = new List<LogEntry>();
        public CancellationTokenSource Cts;

        public string KindText
        {
            get
            {
                switch (Kind)
                {
                    case JobKind.ImageSr: return "图片超分";
                    case JobKind.VideoSr: return "视频超分";
                    case JobKind.FrameInterp: return "视频补帧";
                    default: return "超分 + 补帧";
                }
            }
        }

        public string StateText
        {
            get
            {
                switch (State)
                {
                    case JobState.Queued: return "排队中";
                    case JobState.Running: return "处理中";
                    case JobState.Done: return "已完成";
                    case JobState.Failed: return "失败";
                    default: return "已取消";
                }
            }
        }

        public Color StateColor
        {
            get
            {
                switch (State)
                {
                    case JobState.Queued: return T.Muted;
                    case JobState.Running: return T.Accent;
                    case JobState.Done: return T.Ok;
                    case JobState.Failed: return T.Err;
                    default: return T.Warn;
                }
            }
        }

        public void Say(string text, LogLevel level)
        {
            lock (Log)
            {
                LogEntry e = new LogEntry();
                e.Text = text;
                e.Level = level;
                e.Time = DateTime.Now;
                Log.Add(e);
                if (Log.Count > 4000) Log.RemoveAt(0);
            }
        }

        public void Say(string text) { Say(text, LogLevel.Info); }
    }

    internal static class JobManager
    {
        public static readonly List<Job> Jobs = new List<Job>();
        private static readonly object _sync = new object();
        private static Thread _worker;
        private static int _seq = 0;
        public static event EventHandler Changed;
        public static event EventHandler<JobLogEventArgs> JobLog;

        public static Job Create(JobKind kind, JobOptions opt, string title)
        {
            Job j = new Job();
            _seq++;
            j.Id = DateTime.Now.ToString("HHmmss") + "-" + _seq.ToString("00");
            j.Kind = kind;
            j.Opt = opt;
            j.Title = title;
            j.Input = opt.InputPath;
            j.Output = opt.OutputPath;
            lock (_sync) { Jobs.Add(j); }
            Raise();
            return j;
        }

        public static void SeedDemo()
        {
            string[] kinds = new string[] { "视频超分", "视频补帧", "图片超分" };
            Job a = new Job();
            a.Id = "demo1"; a.Kind = JobKind.VideoSr; a.State = JobState.Running; a.Progress = 42;
            a.Title = "clannad_01.mkv → 3840×2160"; a.Input = @"D:\video\clannad_01.mkv";
            a.Stage = "视频超分  ·  第 1284 / 3060 帧"; a.Started = DateTime.Now.AddMinutes(-6);
            a.Say("源：1920×1080 · 23.976 fps · 含音频", LogLevel.Info);
            a.Say("目标：3840×2160   模型：realesrgan-x4plus-anime", LogLevel.Info);
            a.Say("拆帧完成，共 3060 帧", LogLevel.Ok);
            a.Say("视频超分 …", LogLevel.Stage);

            Job b = new Job();
            b.Id = "demo2"; b.Kind = JobKind.FrameInterp; b.State = JobState.Done; b.Progress = 100;
            b.Title = "op.mp4 → 120 fps"; b.Input = @"D:\video\op.mp4";
            b.Stage = "已完成"; b.Started = DateTime.Now.AddMinutes(-24); b.Finished = DateTime.Now.AddMinutes(-19);
            b.Say("补帧：24 → 120 fps（3 轮 ×2）模型 rife-v4.6", LogLevel.Info);
            b.Say("输出完成 · 1.2 GB", LogLevel.Ok);

            Job c = new Job();
            c.Id = "demo3"; c.Kind = JobKind.ImageSr; c.State = JobState.Queued; c.Progress = 0;
            c.Title = "nana.jpg → 4x"; c.Input = @"D:\pictures\nana.jpg";
            c.Stage = "排队中"; c.Say("等待前面的任务完成", LogLevel.Info);

            lock (_sync)
            {
                Jobs.Add(c);
                Jobs.Add(b);
                Jobs.Add(a);
            }
            Raise();
        }
        public static void Enqueue(Job job)
        {
            job.State = JobState.Queued;
            job.Progress = 0;
            job.Stage = "排队中";
            Raise();
            EnsureWorker();
        }

        private static void EnsureWorker()
        {
            lock (_sync)
            {
                if (_worker != null && _worker.IsAlive) return;
                _worker = new Thread(WorkerLoop);
                _worker.IsBackground = true;
                _worker.Name = "ONRIFE-Worker";
                _worker.Start();
            }
        }

        private static void WorkerLoop()
        {
            while (true)
            {
                Job next = null;
                lock (_sync)
                {
                    for (int i = 0; i < Jobs.Count; i++)
                    {
                        if (Jobs[i].State == JobState.Queued) { next = Jobs[i]; break; }
                    }
                }
                if (next == null) return;

                next.State = JobState.Running;
                next.Started = DateTime.Now;
                next.Stage = "准备中";
                next.Cts = new CancellationTokenSource();
                Raise();

                try
                {
                    Pipeline.Run(next, next.Cts.Token);
                    if (next.State != JobState.Cancelled)
                    {
                        next.State = JobState.Done;
                        next.Progress = 100;
                        next.Stage = "已完成";
                        next.Say("任务完成 → " + next.Output, LogLevel.Ok);
                    }
                }
                catch (OperationCanceledException)
                {
                    next.State = JobState.Cancelled;
                    next.Stage = "已取消";
                    next.Say("任务已取消", LogLevel.Warn);
                }
                catch (Exception ex)
                {
                    next.State = JobState.Failed;
                    next.Stage = "失败";
                    next.Error = ex.Message;
                    next.Say(ex.Message, LogLevel.Error);
                }
                finally
                {
                    next.Finished = DateTime.Now;
                    Raise();
                }
            }
        }

        public static void Cancel(Job job)
        {
            if (job.State != JobState.Running && job.State != JobState.Queued) return;
            job.State = JobState.Cancelled;
            job.Stage = "已取消";
            try { if (job.Cts != null) job.Cts.Cancel(); } catch { }
            Raise();
        }

        public static void Remove(Job job)
        {
            lock (_sync) { Jobs.Remove(job); }
            Raise();
        }

        public static void ClearFinished()
        {
            lock (_sync)
            {
                for (int i = Jobs.Count - 1; i >= 0; i--)
                {
                    JobState s = Jobs[i].State;
                    if (s == JobState.Done || s == JobState.Failed || s == JobState.Cancelled) Jobs.RemoveAt(i);
                }
            }
            Raise();
        }

        public static void Report(Job job, int progress, string stage)
        {
            job.Progress = Math.Max(0, Math.Min(100, progress));
            if (!string.IsNullOrEmpty(stage)) job.Stage = stage;
            Raise();
        }

        public static void Log(Job job, string text, LogLevel level)
        {
            job.Say(text, level);
            if (JobLog != null) JobLog(null, new JobLogEventArgs(job, job.Log.Count > 0 ? job.Log[job.Log.Count - 1] : null));
        }

        private static void Raise()
        {
            if (Changed != null) Changed(null, EventArgs.Empty);
        }
    }

    internal class JobLogEventArgs : EventArgs
    {
        public Job Job;
        public LogEntry Entry;
        public JobLogEventArgs(Job job, LogEntry entry) { Job = job; Entry = entry; }
    }

    internal static class Store
    {
        public static string Dir
        {
            get
            {
                string d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ONRIFE");
                if (!Directory.Exists(d)) Directory.CreateDirectory(d);
                return d;
            }
        }

        public static string FilePath { get { return Path.Combine(Dir, "settings.txt"); } }

        public static Dictionary<string, string> Load()
        {
            Dictionary<string, string> map = new Dictionary<string, string>();
            try
            {
                if (File.Exists(FilePath))
                {
                    string[] lines = File.ReadAllLines(FilePath, Encoding.UTF8);
                    for (int i = 0; i < lines.Length; i++)
                    {
                        string ln = lines[i];
                        int eq = ln.IndexOf('=');
                        if (eq > 0)
                        {
                            map[ln.Substring(0, eq)] = ln.Substring(eq + 1);
                        }
                    }
                }
            }
            catch { }
            return map;
        }

        public static void Save(Dictionary<string, string> map)
        {
            try
            {
                StringBuilder sb = new StringBuilder();
                foreach (KeyValuePair<string, string> kv in map)
                {
                    sb.AppendLine(kv.Key + "=" + kv.Value);
                }
                File.WriteAllText(FilePath, sb.ToString(), Encoding.UTF8);
            }
            catch { }
        }

        public static string Get(Dictionary<string, string> m, string key, string def)
        {
            string v;
            if (m.TryGetValue(key, out v) && v != null) return v;
            return def;
        }

        public static int GetInt(Dictionary<string, string> m, string key, int def)
        {
            string v = Get(m, key, "");
            int r;
            if (int.TryParse(v, out r)) return r;
            return def;
        }

        public static bool GetBool(Dictionary<string, string> m, string key, bool def)
        {
            string v = Get(m, key, "");
            if (v == "1" || v.ToLowerInvariant() == "true") return true;
            if (v == "0" || v.ToLowerInvariant() == "false") return false;
            return def;
        }
    }
}
