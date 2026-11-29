using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text;
using System.Threading;

namespace OnRife
{
    internal class Engines
    {
        public string Root = "";
        public string Ffmpeg = "";
        public string Ffprobe = "";
        public string Rife = "";
        public string RifeModels = "";
        public string Esrgan = "";
        public string EsrganModels = "";
        public string Waifu2x = "";
        public string Waifu2xModels = "";
        public string FfmpegVersion = "";
        public List<string> Encoders = new List<string>();
        public List<GpuDevice> VulkanDevices = new List<GpuDevice>();
        public string GpuNames = "";
        public string CpuName = "";
        public double RamGb = 0;

        public static Engines I = new Engines();

        public bool HasFfmpeg { get { return Ffmpeg.Length > 0 && File.Exists(Ffmpeg); } }
        public bool HasRife { get { return Rife.Length > 0 && File.Exists(Rife); } }
        public bool HasEsrgan { get { return Esrgan.Length > 0 && File.Exists(Esrgan); } }
        public bool HasWaifu2x { get { return Waifu2x.Length > 0 && File.Exists(Waifu2x); } }

        public List<string> AvailableEncoders()
        {
            List<string> list = new List<string>();
            string[] prefer = new string[] { "libx265", "libx264", "hevc_nvenc", "h264_nvenc", "av1_nvenc", "libsvtav1" };
            for (int i = 0; i < prefer.Length; i++)
            {
                if (Encoders.Contains(prefer[i])) list.Add(prefer[i]);
            }
            if (list.Count == 0)
            {
                list.Add("libx264");
                list.Add("libx265");
            }
            return list;
        }

        public List<string> RifeModelList()
        {
            List<string> list = new List<string>();
            try
            {
                if (Directory.Exists(RifeModels))
                {
                    string[] dirs = Directory.GetDirectories(RifeModels);
                    Array.Sort(dirs);
                    for (int i = 0; i < dirs.Length; i++)
                    {
                        if (File.Exists(Path.Combine(dirs[i], "flownet.param"))) list.Add(Path.GetFileName(dirs[i]));
                    }
                }
            }
            catch { }
            return list;
        }

        public static void Reload()
        {
            Engines e = new Engines();
            e.VulkanDevices = I.VulkanDevices;
            e.Root = AppDomain.CurrentDomain.BaseDirectory;
            e.Ffmpeg = FindExe(e.Root, "ffmpeg.exe");
            e.Ffprobe = FindExe(e.Root, "ffprobe.exe");
            e.Rife = FindExe(e.Root, "rife-ncnn-vulkan.exe");
            e.Esrgan = FindExe(e.Root, "realesrgan-ncnn-vulkan.exe");
            e.Waifu2x = FindExe(e.Root, "waifu2x-ncnn-vulkan.exe");

            if (e.Rife.Length > 0) e.RifeModels = FindDir(Path.GetDirectoryName(e.Rife), "models") + "";
            if (e.Esrgan.Length > 0) e.EsrganModels = FindDir(Path.GetDirectoryName(e.Esrgan), "models") + "";
            if (e.Rife.Length > 0 && e.RifeModels.Length == 0) e.RifeModels = Path.GetDirectoryName(e.Rife);
            if (e.Esrgan.Length > 0 && e.EsrganModels.Length == 0) e.EsrganModels = Path.GetDirectoryName(e.Esrgan);
            if (e.Waifu2x.Length > 0) e.Waifu2xModels = Path.GetDirectoryName(e.Waifu2x);

            if (e.HasFfmpeg)
            {
                try
                {
                    string outp = Proc.Capture(e.Ffmpeg, "-hide_banner -version", 8000);
                    string[] lines = outp.Split('\n');
                    if (lines.Length > 0) e.FfmpegVersion = lines[0].Trim();
                    int idx = e.FfmpegVersion.IndexOf("Copyright");
                    if (idx > 0) e.FfmpegVersion = e.FfmpegVersion.Substring(0, idx).Trim();

                    string encOut = Proc.Capture(e.Ffmpeg, "-hide_banner -encoders", 20000);
                    string[] prefer = new string[] { "libx265", "libx264", "hevc_nvenc", "h264_nvenc", "av1_nvenc", "libsvtav1" };
                    for (int i = 0; i < prefer.Length; i++)
                    {
                        if (encOut.IndexOf(" " + prefer[i] + " ", StringComparison.Ordinal) >= 0) e.Encoders.Add(prefer[i]);
                    }
                    if (e.Encoders.Count == 0) e.Encoders.Add("libx264");
                }
                catch { }
            }

            Hardware.Probe(e);
            I = e;
        }

        private static string FindExe(string root, string name)
        {
            try
            {
                string direct = Path.Combine(root, name);
                if (File.Exists(direct)) return direct;
                string engines = Path.Combine(root, "engines");
                if (Directory.Exists(engines))
                {
                    string[] found = Directory.GetFiles(engines, name, SearchOption.AllDirectories);
                    if (found.Length > 0)
                    {
                        Array.Sort(found, delegate(string a, string b) { return a.Length.CompareTo(b.Length); });
                        return found[0];
                    }
                }
            }
            catch { }
            return "";
        }

        private static string FindDir(string start, string name)
        {
            try
            {
                string direct = Path.Combine(start, name);
                if (Directory.Exists(direct)) return direct;
                if (Directory.Exists(start))
                {
                    string[] found = Directory.GetDirectories(start, name, SearchOption.AllDirectories);
                    if (found.Length > 0)
                    {
                        Array.Sort(found, delegate(string a, string b) { return a.Length.CompareTo(b.Length); });
                        return found[0];
                    }
                }
            }
            catch { }
            return "";
        }
    }

    internal static class Hardware
    {
        public static void Probe(Engines e)
        {
            try
            {
                List<string> gpus = new List<string>();
                using (System.Management.ManagementObjectSearcher s = new System.Management.ManagementObjectSearcher("SELECT Name FROM Win32_VideoController"))
                {
                    foreach (System.Management.ManagementObject o in s.Get())
                    {
                        string n = Convert.ToString(o["Name"]);
                        if (!string.IsNullOrEmpty(n)) gpus.Add(n.Trim());
                    }
                }
                e.GpuNames = string.Join(" / ", gpus.ToArray());
                using (System.Management.ManagementObjectSearcher s2 = new System.Management.ManagementObjectSearcher("SELECT Name FROM Win32_Processor"))
                {
                    foreach (System.Management.ManagementObject o in s2.Get())
                    {
                        e.CpuName = Convert.ToString(o["Name"]).Trim();
                    }
                }
                using (System.Management.ManagementObjectSearcher s3 = new System.Management.ManagementObjectSearcher("SELECT TotalPhysicalMemory FROM Win32_ComputerSystem"))
                {
                    foreach (System.Management.ManagementObject o in s3.Get())
                    {
                        e.RamGb = Convert.ToDouble(o["TotalPhysicalMemory"]) / 1073741824.0;
                    }
                }
            }
            catch { }
        }
    }

    internal class MediaInfo
    {
        public int Width;
        public int Height;
        public double Fps;
        public double Duration;
        public long Frames;
        public string Codec = "";
        public string PixFmt = "";
        public bool HasAudio;
        public long Size;
        public string Path = "";

        public string Summary
        {
            get
            {
                if (Width <= 0) return "无法读取媒体信息";
                StringBuilder sb = new StringBuilder();
                sb.Append(Width + "×" + Height);
                sb.Append("  ·  " + Fps.ToString("0.###") + " fps");
                if (Duration > 0) sb.Append("  ·  " + TimeSpan.FromSeconds(Duration).ToString(@"hh\:mm\:ss"));
                if (Codec.Length > 0) sb.Append("  ·  " + Codec);
                sb.Append(HasAudio ? "  ·  含音频" : "  ·  无音频");
                return sb.ToString();
            }
        }

        public static MediaInfo Probe(string path)
        {
            MediaInfo m = new MediaInfo();
            m.Path = path;
            try { m.Size = new FileInfo(path).Length; } catch { }
            if (!Engines.I.HasFfmpeg) return m;
            string args = "-hide_banner -v error -select_streams v:0 -show_entries stream=width,height,avg_frame_rate,r_frame_rate,codec_name,pix_fmt,nb_frames,duration -of default=noprint_wrappers=1 \"" + path + "\"";
            string outp;
            try { outp = Proc.Capture(Engines.I.Ffprobe, args, 20000); }
            catch { return m; }
            string[] lines = outp.Replace("\r", "").Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string ln = lines[i].Trim();
                int eq = ln.IndexOf('=');
                if (eq <= 0) continue;
                string k = ln.Substring(0, eq);
                string v = ln.Substring(eq + 1);
                if (k == "width") { int w; if (int.TryParse(v, out w)) m.Width = w; }
                else if (k == "height") { int h; if (int.TryParse(v, out h)) m.Height = h; }
                else if (k == "codec_name") m.Codec = v;
                else if (k == "pix_fmt") m.PixFmt = v;
                else if (k == "avg_frame_rate") m.Fps = ParseFps(v);
                else if (k == "r_frame_rate" && m.Fps <= 0) m.Fps = ParseFps(v);
                else if (k == "duration") { double d; if (double.TryParse(v, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out d)) m.Duration = d; }
                else if (k == "nb_frames") { long f; if (long.TryParse(v, out f)) m.Frames = f; }
            }
            try
            {
                string a = Proc.Capture(Engines.I.Ffprobe, "-hide_banner -v error -select_streams a:0 -show_entries stream=codec_name -of default=noprint_wrappers=1 \"" + path + "\"", 12000);
                m.HasAudio = a.IndexOf("codec_name", StringComparison.OrdinalIgnoreCase) >= 0;
            }
            catch { }
            if (m.Frames <= 0 && m.Duration > 0 && m.Fps > 0) m.Frames = (long)Math.Round(m.Duration * m.Fps);
            if (m.Duration <= 0 && m.Frames > 0 && m.Fps > 0) m.Duration = m.Frames / m.Fps;
            return m;
        }

        private static double ParseFps(string s)
        {
            double r = 0;
            if (s.Contains("/"))
            {
                string[] parts = s.Split('/');
                double a, b;
                if (double.TryParse(parts[0], out a) && double.TryParse(parts[1], out b) && b > 0) r = a / b;
            }
            else double.TryParse(s, out r);
            return r;
        }
    }

    internal static class Proc
    {
        public static string Quote(string s)
        {
            return "\"" + s + "\"";
        }

        public static string Capture(string exe, string args, int timeoutMs)
        {
            ProcessStartInfo psi = new ProcessStartInfo(exe, args);
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;
            psi.StandardOutputEncoding = Encoding.UTF8;
            psi.StandardErrorEncoding = Encoding.UTF8;
            using (Process p = Process.Start(psi))
            {
                StringBuilder sb = new StringBuilder();
                Thread t = new Thread(delegate()
                {
                    try { sb.Append(p.StandardError.ReadToEnd()); } catch { }
                });
                t.IsBackground = true;
                t.Start();
                string so = "";
                try { so = p.StandardOutput.ReadToEnd(); } catch { }
                if (!p.WaitForExit(timeoutMs)) { try { p.Kill(); } catch { } }
                t.Join(2000);
                return so + "\n" + sb.ToString();
            }
        }

        public static int Run(string exe, string args, string workDir, Action<string> onLine, CancellationToken ct)
        {
            ProcessStartInfo psi = new ProcessStartInfo(exe, args);
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;
            psi.StandardOutputEncoding = Encoding.UTF8;
            psi.StandardErrorEncoding = Encoding.UTF8;
            if (!string.IsNullOrEmpty(workDir)) psi.WorkingDirectory = workDir;

            using (Process p = new Process())
            {
                p.StartInfo = psi;
                p.Start();
                CancellationTokenRegistration reg = default(CancellationTokenRegistration);
                if (ct.CanBeCanceled)
                {
                    reg = ct.Register(delegate()
                    {
                        try { if (!p.HasExited) p.Kill(); } catch { }
                    });
                }
                Thread t1 = ReaderThread(p.StandardOutput, onLine);
                Thread t2 = ReaderThread(p.StandardError, onLine);
                p.WaitForExit();
                try { t1.Join(1500); } catch { }
                try { t2.Join(1500); } catch { }
                reg.Dispose();
                if (ct.IsCancellationRequested) throw new OperationCanceledException();
                return p.ExitCode;
            }
        }

        private static Thread ReaderThread(StreamReader reader, Action<string> onLine)
        {
            Thread t = new Thread(delegate()
            {
                try
                {
                    char[] buf = new char[1];
                    StringBuilder line = new StringBuilder();
                    while (true)
                    {
                        int n = reader.Read(buf, 0, 1);
                        if (n <= 0) break;
                        char c = buf[0];
                        if (c == '\r' || c == '\n')
                        {
                            if (line.Length > 0 && onLine != null) onLine(line.ToString());
                            line.Length = 0;
                        }
                        else
                        {
                            line.Append(c);
                            if (line.Length > 4000)
                            {
                                if (onLine != null) onLine(line.ToString());
                                line.Length = 0;
                            }
                        }
                    }
                    if (line.Length > 0 && onLine != null) onLine(line.ToString());
                }
                catch { }
            });
            t.IsBackground = true;
            t.Start();
            return t;
        }
    }

    internal static class FfmpegArgs
    {
        public static string VideoArgs(string encoder, int crf, string preset, bool fastStart)
        {
            StringBuilder sb = new StringBuilder();
            if (encoder == "libx265")
            {
                sb.Append("-c:v libx265 -crf " + crf + " -preset " + preset);
                sb.Append(" -x265-params log-level=error:repeat-headers=1");
            }
            else if (encoder == "libx264")
            {
                sb.Append("-c:v libx264 -crf " + crf + " -preset " + preset);
            }
            else if (encoder == "hevc_nvenc")
            {
                sb.Append("-c:v hevc_nvenc -preset p5 -tune hq -rc vbr -cq " + crf + " -b:v 0");
            }
            else if (encoder == "h264_nvenc")
            {
                sb.Append("-c:v h264_nvenc -preset p5 -tune hq -rc vbr -cq " + crf + " -b:v 0");
            }
            else if (encoder == "av1_nvenc")
            {
                sb.Append("-c:v av1_nvenc -preset p5 -rc vbr -cq " + crf + " -b:v 0");
            }
            else if (encoder == "libsvtav1")
            {
                sb.Append("-c:v libsvtav1 -crf " + crf + " -preset 8");
            }
            else
            {
                sb.Append("-c:v libx264 -crf " + crf + " -preset " + preset);
            }
            if (fastStart) sb.Append(" -movflags +faststart");
            return sb.ToString();
        }
    }
}
