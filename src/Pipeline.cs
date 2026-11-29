using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Threading;

namespace OnRife
{
    internal static class Pipeline
    {
        public static void Run(Job job, CancellationToken ct)
        {
            if (!Engines.I.HasFfmpeg) throw new Exception("未找到 ffmpeg，请把 ffmpeg.exe 放入 engines 目录后重试。");
            if (!File.Exists(job.Opt.InputPath)) throw new Exception("找不到输入文件：" + job.Opt.InputPath);
            switch (job.Kind)
            {
                case JobKind.ImageSr: RunImage(job, ct); break;
                case JobKind.VideoSr: RunVideoSr(job, ct); break;
                case JobKind.FrameInterp: RunFrameInterp(job, ct); break;
                case JobKind.VideoBoth: RunVideoBoth(job, ct); break;
            }
        }

        private static string TempRoot(string jobId)
        {
            string d = Path.Combine(Path.GetTempPath(), "ONRIFE", jobId);
            Directory.CreateDirectory(d);
            return d;
        }

        private static void Clean(string dir, Job job)
        {
            try
            {
                if (Directory.Exists(dir))
                {
                    Directory.Delete(dir, true);
                    JobManager.Log(job, "临时文件已清理", LogLevel.Info);
                }
            }
            catch
            {
                try
                {
                    Thread.Sleep(400);
                    Directory.Delete(dir, true);
                }
                catch { JobManager.Log(job, "临时目录未能删除：" + dir, LogLevel.Warn); }
            }
        }

        private static int CountFrames(string dir)
        {
            try
            {
                if (!Directory.Exists(dir)) return 0;
                return Directory.GetFiles(dir, "*.png").Length + Directory.GetFiles(dir, "*.jpg").Length;
            }
            catch { return 0; }
        }

        private static void RunFfmpeg(Job job, string args, double totalSec, int basePct, int spanPct, string stage, CancellationToken ct)
        {
            List<string> tail = new List<string>();
            DateTime lastTick = DateTime.MinValue;
            int lastPct = -1;
            Action<string> onLine = delegate(string line)
            {
                if (line.StartsWith("out_time_us=") || line.StartsWith("out_time_ms="))
                {
                    string v = line.Substring(line.IndexOf('=') + 1);
                    long us;
                    if (long.TryParse(v, out us) && totalSec > 0.05)
                    {
                        double sec = us / 1000000.0;
                        int pct = (int)Math.Min(100.0, sec / totalSec * 100.0);
                        int overall = basePct + (int)(spanPct * pct / 100.0);
                        if (overall != lastPct && (DateTime.Now - lastTick).TotalMilliseconds > 160)
                        {
                            lastPct = overall;
                            lastTick = DateTime.Now;
                            JobManager.Report(job, overall, stage);
                        }
                    }
                }
                else if (line.Length > 0)
                {
                    tail.Add(line);
                    if (tail.Count > 12) tail.RemoveAt(0);
                }
            };
            int code = Proc.Run(Engines.I.Ffmpeg, args, null, onLine, ct);
            if (code != 0)
            {
                string detail = string.Join("\n", tail.ToArray());
                JobManager.Log(job, detail, LogLevel.Error);
                throw new Exception("ffmpeg 处理失败 (exit " + code + ")");
            }
        }

        private static void ExtractFrames(Job job, MediaInfo info, string dir, int basePct, int spanPct, CancellationToken ct)
        {
            Directory.CreateDirectory(dir);
            JobManager.Report(job, basePct, "拆帧中");
            JobManager.Log(job, "拆帧 → " + dir, LogLevel.Stage);
            string args = "-hide_banner -nostdin -y -i " + Proc.Quote(info.Path) +
                          " -map 0:v:0 -fps_mode passthrough -start_number 1 " +
                          Proc.Quote(Path.Combine(dir, "%08d.png")) +
                          " -progress pipe:1 -nostats";
            RunFfmpeg(job, args, info.Duration, basePct, spanPct, "拆帧中", ct);
            int n = CountFrames(dir);
            if (n == 0) throw new Exception("拆帧失败，未得到任何帧");
            JobManager.Log(job, "共 " + n + " 帧", LogLevel.Ok);
        }

        private static void Encode(Job job, MediaInfo info, string framesDir, double fps, string outPath, int basePct, int spanPct, CancellationToken ct)
        {
            JobManager.Report(job, basePct, "编码中");
            JobManager.Log(job, "编码 → " + outPath, LogLevel.Stage);
            string dir = Path.GetDirectoryName(outPath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            bool faststart = outPath.ToLowerInvariant().EndsWith(".mp4");
            StringBuilder sb = new StringBuilder();
            sb.Append("-hide_banner -nostdin -y -framerate " + fps.ToString("0.####", System.Globalization.CultureInfo.InvariantCulture));
            sb.Append(" -start_number 1 -i " + Proc.Quote(Path.Combine(framesDir, "%08d.png")));
            bool audio = job.Opt.KeepAudio && info.HasAudio;
            if (audio) sb.Append(" -i " + Proc.Quote(info.Path));
            sb.Append(" -map 0:v:0");
            if (audio) sb.Append(" -map 1:a:0? -c:a copy");
            sb.Append(" " + FfmpegArgs.VideoArgs(job.Opt.Encoder, job.Opt.Crf, job.Opt.Preset, faststart));
            sb.Append(" -pix_fmt yuv420p -vf \"pad=ceil(iw/2)*2:ceil(ih/2)*2\"");
            sb.Append(" -r " + fps.ToString("0.####", System.Globalization.CultureInfo.InvariantCulture));
            if (audio) sb.Append(" -shortest");
            sb.Append(" " + Proc.Quote(outPath));
            sb.Append(" -progress pipe:1 -nostats");
            RunFfmpeg(job, sb.ToString(), info.Duration, basePct, spanPct, "编码中", ct);
            if (!File.Exists(outPath)) throw new Exception("编码失败，输出文件不存在");
            long size = new FileInfo(outPath).Length;
            JobManager.Log(job, "输出完成 · " + T.Bytes(size), LogLevel.Ok);
        }

        private static void NormalizeFrames(string dir, Job job)
        {
            string[] files = Directory.GetFiles(dir);
            Array.Sort(files, StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < files.Length; i++)
            {
                string target = Path.Combine(dir, (i + 1).ToString("00000000") + Path.GetExtension(files[i]).ToLowerInvariant());
                if (!string.Equals(files[i], target, StringComparison.OrdinalIgnoreCase))
                {
                    if (File.Exists(target)) File.Delete(target);
                    File.Move(files[i], target);
                }
            }
            JobManager.Log(job, "帧序列已规范化 (" + files.Length + ")", LogLevel.Info);
        }

        private static string GpuArg(string gpu)
        {
            if (string.IsNullOrEmpty(gpu) || gpu == "auto") return "";
            return " -g " + gpu;
        }

        private static int TileOf(JobOptions o)
        {
            return o.TileSize > 0 ? o.TileSize : 256;
        }

        private static void RunTool(Job job, string exe, string args, string stage, int basePct, int spanPct, CancellationToken ct)
        {
            JobManager.Log(job, stage + " …", LogLevel.Stage);
            DateTime last = DateTime.MinValue;
            int lastPct = -1;
            List<string> tail = new List<string>();
            Action<string> onLine = delegate(string line)
            {
                int p = line.IndexOf('%');
                if (p > 0)
                {
                    int start = p - 1;
                    while (start >= 0 && (char.IsDigit(line[start]) || line[start] == '.')) start--;
                    string num = line.Substring(start + 1, p - start - 1);
                    double v;
                    if (double.TryParse(num, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v))
                    {
                        int overall = basePct + (int)(spanPct * Math.Min(100.0, v) / 100.0);
                        if (overall != lastPct && (DateTime.Now - last).TotalMilliseconds > 200)
                        {
                            lastPct = overall;
                            last = DateTime.Now;
                            JobManager.Report(job, overall, stage);
                        }
                    }
                }
                else if (line.Length > 3 && (line.IndexOf("rror", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                             line.IndexOf("failed", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                             line.IndexOf("invalid", StringComparison.OrdinalIgnoreCase) >= 0))
                {
                    lock (tail) { tail.Add(line); if (tail.Count > 8) tail.RemoveAt(0); }
                }
            };
            int code = Proc.Run(exe, args, Path.GetDirectoryName(exe), onLine, ct);
            if (code != 0)
            {
                lock (tail) { if (tail.Count > 0) JobManager.Log(job, string.Join("\n", tail.ToArray()), LogLevel.Error); }
                throw new Exception(Path.GetFileNameWithoutExtension(exe) + " 执行失败 (exit " + code + ")");
            }
        }

        private static void RunImage(Job job, CancellationToken ct)
        {
            JobOptions o = job.Opt;
            string src = o.InputPath;
            if (!File.Exists(src)) throw new Exception("找不到图片：" + src);
            string temp = TempRoot(job.Id);
            string work = Path.Combine(temp, "img");
            Directory.CreateDirectory(work);
            string cur = src;
            int passes = 0;
            bool useWaifu = o.ImageEngine == "waifu2x";
            if (useWaifu && !Engines.I.HasWaifu2x) throw new Exception("缺少 waifu2x-ncnn-vulkan，请运行 engines 下载脚本。");
            if (!useWaifu && !Engines.I.HasEsrgan) throw new Exception("缺少 realesrgan-ncnn-vulkan，请运行 engines 下载脚本。");

            int scale = o.Scale <= 0 ? 4 : o.Scale;
            JobManager.Report(job, 2, "准备中");
            JobManager.Log(job, "引擎：" + (useWaifu ? "waifu2x-ncnn-vulkan" : "Real-ESRGAN-ncnn-vulkan"), LogLevel.Info);
            JobManager.Log(job, "倍率：" + scale + "×   降噪：" + o.Denoise, LogLevel.Info);

            try
            {
                if (useWaifu)
                {
                    passes = scale >= 8 ? 3 : (scale >= 4 ? 2 : 1);
                    for (int i = 0; i < passes; i++)
                    {
                        ct.ThrowIfCancellationRequested();
                        string outp = Path.Combine(work, "pass" + (i + 1) + ".png");
                        string args = "-i " + Proc.Quote(cur) + " -o " + Proc.Quote(outp) +
                                      " -n " + o.Denoise + " -s 2 -m " + Proc.Quote(Engines.I.Waifu2xModels + "\\" + o.ImageModel) +
                                      GpuArg(o.GpuId) + " -f png";
                        RunTool(job, Engines.I.Waifu2x, args, "waifu2x 超分 " + (i + 1) + "/" + passes, 5 + i * (60 / passes), 60 / passes, ct);
                        cur = outp;
                    }
                }
                else
                {
                    string outp = Path.Combine(work, "pass1.png");
                    int s = scale >= 4 ? 4 : (scale >= 2 ? 2 : 1);
                    string args = "-i " + Proc.Quote(cur) + " -o " + Proc.Quote(outp) +
                                  " -n " + o.EsrganModel + " -s " + s + " -m " + Proc.Quote(Engines.I.EsrganModels) +
                                  GpuArg(o.GpuId) + " -f png -t " + TileOf(o);
                    RunTool(job, Engines.I.Esrgan, args, "Real-ESRGAN 超分", 5, 65, ct);
                    cur = outp;
                }

                if (o.TargetLongEdge > 0)
                {
                    int w, h;
                    using (Image img = Image.FromFile(cur)) { w = img.Width; h = img.Height; }
                    double k = (double)o.TargetLongEdge / Math.Max(w, h);
                    if (Math.Abs(k - 1.0) > 0.01)
                    {
                        int nw = (int)Math.Round(w * k);
                        int nh = (int)Math.Round(h * k);
                        string outp = Path.Combine(work, "final.png");
                        JobManager.Report(job, 72, "尺寸对齐");
                        string args = "-hide_banner -nostdin -y -i " + Proc.Quote(cur) +
                                      " -vf scale=" + nw + ":" + nh + ":flags=lanczos " + Proc.Quote(outp);
                        RunFfmpeg(job, args, 0, 72, 8, "尺寸对齐", ct);
                        cur = outp;
                    }
                }

                string dir = Path.GetDirectoryName(o.OutputPath);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                string ext = "." + o.ImageFormat;
                string final = Path.ChangeExtension(o.OutputPath, ext);
                if (cur.ToLowerInvariant().EndsWith(ext))
                {
                    if (File.Exists(final)) File.Delete(final);
                    File.Copy(cur, final, true);
                }
                else
                {
                    string args = "-hide_banner -nostdin -y -i " + Proc.Quote(cur) + " " + Proc.Quote(final);
                    RunFfmpeg(job, args, 0, 82, 15, "写出图片", ct);
                }
                int fw, fh;
                using (Image img = Image.FromFile(final)) { fw = img.Width; fh = img.Height; }
                job.Output = final;
                JobManager.Log(job, "图片输出 " + fw + "×" + fh + " → " + final, LogLevel.Ok);
                JobManager.Report(job, 98, "收尾");
            }
            finally
            {
                Clean(temp, job);
            }
        }

        private static int Even(int v) { return v % 2 == 0 ? v : v + 1; }

        private static void RunVideoSr(Job job, CancellationToken ct)
        {
            JobOptions o = job.Opt;
            if (!Engines.I.HasEsrgan) throw new Exception("缺少 realesrgan-ncnn-vulkan，请先运行引擎下载。");
            MediaInfo info = MediaInfo.Probe(o.InputPath);
            if (info.Width <= 0) throw new Exception("无法读取视频信息，请确认文件可用。");
            JobManager.Log(job, "源：" + info.Summary, LogLevel.Info);

            int tw = o.TargetWidth > 0 ? Even(o.TargetWidth) : Even(info.Width * 2);
            int th = o.TargetHeight > 0 ? Even(o.TargetHeight) : Even(info.Height * 2);
            if (tw > 7680 || th > 4320)
            {
                JobManager.Log(job, "目标超过 8K，已限制为 7680×4320", LogLevel.Warn);
                double k = Math.Min(7680.0 / tw, 4320.0 / th);
                tw = Even((int)(tw * k));
                th = Even((int)(th * k));
            }
            double need = (double)tw / info.Width;
            int srScale = need > 2.4 ? 4 : 2;
            if (need > 4.2) JobManager.Log(job, "需要 " + need.ToString("0.0") + "× 放大，将使用 4× 模型 + Lanczos 精修到 " + tw + "×" + th, LogLevel.Warn);
            JobManager.Log(job, "目标：" + tw + "×" + th + "   模型：" + o.EsrganModel + "   编码：" + o.Encoder + " CRF " + o.Crf, LogLevel.Info);

            string temp = TempRoot(job.Id);
            string frames = Path.Combine(temp, "frames");
            string sr = Path.Combine(temp, "sr");
            string scaled = Path.Combine(temp, "scaled");
            try
            {
                ExtractFrames(job, info, frames, 2, 13, ct);

                JobManager.Report(job, 16, "超分中");
                Directory.CreateDirectory(sr);
                string args = "-i " + Proc.Quote(frames) + " -o " + Proc.Quote(sr) +
                              " -n " + o.EsrganModel + " -s " + srScale +
                              " -m " + Proc.Quote(Engines.I.EsrganModels) +
                              GpuArg(o.GpuId) + " -f png -t " + TileOf(o) + " -j 1:1:2";
                RunTool(job, Engines.I.Esrgan, args, "视频超分", 16, 57, ct);
                JobManager.Log(job, "超分完成，共 " + CountFrames(sr) + " 帧", LogLevel.Ok);

                string use = sr;
                if (CountFrames(sr) == 0) throw new Exception("超分未产生任何帧");

                if (info.Width * srScale != tw || info.Height * srScale != th)
                {
                    JobManager.Report(job, 74, "尺寸对齐");
                    Directory.CreateDirectory(scaled);
                    string a2 = "-hide_banner -nostdin -y -framerate " + info.Fps.ToString("0.####", System.Globalization.CultureInfo.InvariantCulture) +
                                " -start_number 1 -i " + Proc.Quote(Path.Combine(sr, "%08d.png")) +
                                " -vf scale=" + tw + ":" + th + ":flags=lanczos " +
                                Proc.Quote(Path.Combine(scaled, "%08d.png")) + " -progress pipe:1 -nostats";
                    RunFfmpeg(job, a2, info.Duration, 74, 6, "尺寸对齐", ct);
                    use = scaled;
                }

                Encode(job, info, use, info.Fps, o.OutputPath, 80, 18, ct);
            }
            finally
            {
                Clean(temp, job);
            }
        }

        private static void RunFrameInterp(Job job, CancellationToken ct)
        {
            JobOptions o = job.Opt;
            if (!Engines.I.HasRife) throw new Exception("缺少 rife-ncnn-vulkan，请先运行引擎下载。");
            MediaInfo info = MediaInfo.Probe(o.InputPath);
            if (info.Width <= 0) throw new Exception("无法读取视频信息。");
            double srcFps = info.Fps > 0 ? info.Fps : 30.0;
            double target = Math.Min(240.0, o.TargetFps);
            if (target <= srcFps) throw new Exception("目标帧率必须高于源帧率（源 " + srcFps.ToString("0.##") + " fps）");
            int passes = 0;
            double fps = srcFps;
            while (fps < target - 0.01 && passes < 4) { fps *= 2; passes++; }
            if (passes == 0) throw new Exception("无需补帧");
            JobManager.Log(job, "源：" + info.Summary, LogLevel.Info);
            JobManager.Log(job, "补帧：" + srcFps.ToString("0.##") + " → " + fps.ToString("0.##") + " fps（" + passes + " 轮 ×2）模型 " + o.RifeModel, LogLevel.Info);

            string temp = TempRoot(job.Id);
            string frames = Path.Combine(temp, "frames");
            string cur = frames;
            try
            {
                ExtractFrames(job, info, frames, 2, 10, ct);
                for (int i = 0; i < passes; i++)
                {
                    ct.ThrowIfCancellationRequested();
                    string outp = Path.Combine(temp, "rife" + (i + 1));
                    Directory.CreateDirectory(outp);
                    StringBuilder sb = new StringBuilder();
                    sb.Append("-i " + Proc.Quote(cur) + " -o " + Proc.Quote(outp));
                    sb.Append(" -m " + Proc.Quote(Path.Combine(Engines.I.RifeModels, o.RifeModel)));
                    sb.Append(GpuArg(o.GpuId) + " -j 1:2:2 -f png");
                    if (o.RifeUhd) sb.Append(" -u");
                    if (o.RifeTta) sb.Append(" -x");
                    int span = 62 / passes;
                    RunTool(job, Engines.I.Rife, sb.ToString(), "补帧 " + (i + 1) + "/" + passes, 13 + i * span, span, ct);
                    cur = outp;
                    JobManager.Log(job, "第 " + (i + 1) + " 轮完成 → " + CountFrames(outp) + " 帧", LogLevel.Ok);
                    if (i > 0) { try { Directory.Delete(Path.Combine(temp, "rife" + i), true); } catch { } }
                }
                NormalizeFrames(cur, job);
                Encode(job, info, cur, fps, o.OutputPath, 78, 20, ct);
            }
            finally
            {
                Clean(temp, job);
            }
        }

        private static void RunVideoBoth(Job job, CancellationToken ct)
        {
            JobOptions o = job.Opt;
            if (!Engines.I.HasEsrgan) throw new Exception("缺少 realesrgan-ncnn-vulkan。");
            if (!Engines.I.HasRife) throw new Exception("缺少 rife-ncnn-vulkan。");
            MediaInfo info = MediaInfo.Probe(o.InputPath);
            if (info.Width <= 0) throw new Exception("无法读取视频信息。");
            int tw = o.TargetWidth > 0 ? Even(o.TargetWidth) : Even(info.Width * 2);
            int th = o.TargetHeight > 0 ? Even(o.TargetHeight) : Even(info.Height * 2);
            double srcFps = info.Fps > 0 ? info.Fps : 30.0;
            double target = Math.Min(240.0, o.TargetFps);
            double fps = srcFps;
            int passes = 0;
            while (fps < target - 0.01 && passes < 4) { fps *= 2; passes++; }
            int srScale = ((double)tw / info.Width) > 2.4 ? 4 : 2;
            JobManager.Log(job, "源：" + info.Summary, LogLevel.Info);
            JobManager.Log(job, "目标：" + tw + "×" + th + " @ " + fps.ToString("0.##") + " fps", LogLevel.Info);

            string temp = TempRoot(job.Id);
            string frames = Path.Combine(temp, "frames");
            string sr = Path.Combine(temp, "sr");
            string cur = sr;
            try
            {
                ExtractFrames(job, info, frames, 2, 8, ct);
                Directory.CreateDirectory(sr);
                string args = "-i " + Proc.Quote(frames) + " -o " + Proc.Quote(sr) +
                              " -n " + o.EsrganModel + " -s " + srScale +
                              " -m " + Proc.Quote(Engines.I.EsrganModels) +
                              GpuArg(o.GpuId) + " -f png -t " + TileOf(o) + " -j 1:1:2";
                RunTool(job, Engines.I.Esrgan, args, "视频超分", 11, 40, ct);

                if (info.Width * srScale != tw || info.Height * srScale != th)
                {
                    string scaled = Path.Combine(temp, "scaled");
                    Directory.CreateDirectory(scaled);
                    string a2 = "-hide_banner -nostdin -y -framerate " + srcFps.ToString("0.####", System.Globalization.CultureInfo.InvariantCulture) +
                                " -start_number 1 -i " + Proc.Quote(Path.Combine(sr, "%08d.png")) +
                                " -vf scale=" + tw + ":" + th + ":flags=lanczos " +
                                Proc.Quote(Path.Combine(scaled, "%08d.png")) + " -progress pipe:1 -nostats";
                    RunFfmpeg(job, a2, info.Duration, 52, 4, "尺寸对齐", ct);
                    cur = scaled;
                }

                for (int i = 0; i < passes; i++)
                {
                    ct.ThrowIfCancellationRequested();
                    string outp = Path.Combine(temp, "rife" + (i + 1));
                    Directory.CreateDirectory(outp);
                    StringBuilder sb = new StringBuilder();
                    sb.Append("-i " + Proc.Quote(cur) + " -o " + Proc.Quote(outp));
                    sb.Append(" -m " + Proc.Quote(Path.Combine(Engines.I.RifeModels, o.RifeModel)));
                    sb.Append(GpuArg(o.GpuId) + " -j 1:2:2 -f png");
                    if (o.RifeUhd) sb.Append(" -u");
                    if (o.RifeTta) sb.Append(" -x");
                    RunTool(job, Engines.I.Rife, sb.ToString(), "补帧 " + (i + 1) + "/" + passes, 57 + i * (18 / Math.Max(1, passes)), 18 / Math.Max(1, passes), ct);
                    cur = outp;
                }
                NormalizeFrames(cur, job);
                Encode(job, info, cur, fps, o.OutputPath, 80, 18, ct);
            }
            finally
            {
                Clean(temp, job);
            }
        }
    }
}
