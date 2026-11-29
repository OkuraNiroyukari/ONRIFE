using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading;

namespace OnRife
{
    internal class GpuDevice
    {
        public int Index;
        public string Name = "";
        public bool Discrete;

        public string KindText { get { return Discrete ? "独立显卡" : "集成显卡"; } }

        public string ShortName
        {
            get
            {
                string n = Name.Trim();
                if (n.Length > 30) n = n.Substring(0, 29) + "…";
                return n;
            }
        }

        public string Display { get { return KindText + " · " + ShortName; } }
    }

    internal class GpuOption
    {
        public string Text = "";
        public string Value = "auto";
        public override string ToString() { return Text; }
    }

    internal static class GpuProbe
    {
        private static readonly object _sync = new object();
        private static bool _running;

        public static void DetectAsync(Action<List<GpuDevice>> done)
        {
            lock (_sync)
            {
                if (_running) return;
                _running = true;
            }
            Thread t = new Thread(delegate()
            {
                List<GpuDevice> list = null;
                try { list = Detect(); }
                catch { }
                lock (_sync) { _running = false; }
                if (list != null) Engines.I.VulkanDevices = list;
                if (done != null) { try { done(list); } catch { } }
            });
            t.IsBackground = true;
            t.Name = "ONRIFE-GpuProbe";
            t.Start();
        }

        public static List<GpuDevice> Detect()
        {
            List<GpuDevice> list = new List<GpuDevice>();
            string exe = "";
            string models = "";
            string extra = "";
            if (Engines.I.HasWaifu2x)
            {
                exe = Engines.I.Waifu2x;
                models = Path.Combine(Engines.I.Waifu2xModels, "models-cunet");
                extra = " -s 1 -m " + Proc.Quote(models);
            }
            else if (Engines.I.HasEsrgan)
            {
                exe = Engines.I.Esrgan;
                models = Engines.I.EsrganModels;
                extra = " -s 4 -m " + Proc.Quote(models) + " -t 64";
            }
            else return list;

            string tmp = Path.Combine(Path.GetTempPath(), "ONRIFE", "gpuprobe");
            Directory.CreateDirectory(tmp);
            string src = Path.Combine(tmp, "probe.png");
            string dst = Path.Combine(tmp, "probe_out.png");
            try
            {
                using (Bitmap b = new Bitmap(8, 8, PixelFormat.Format32bppArgb))
                {
                    using (Graphics g = Graphics.FromImage(b)) { g.Clear(Color.White); }
                    b.Save(src, ImageFormat.Png);
                }
                string args = "-i " + Proc.Quote(src) + " -o " + Proc.Quote(dst) + extra + " -g 0 -f png";
                string output = Proc.Capture(exe, args, 45000);
                Regex rx = new Regex(@"\[(\d+)\s+([^\]]+?)\]\s");
                MatchCollection ms = rx.Matches(output);
                Dictionary<int, GpuDevice> map = new Dictionary<int, GpuDevice>();
                for (int i = 0; i < ms.Count; i++)
                {
                    int idx;
                    if (!int.TryParse(ms[i].Groups[1].Value, out idx)) continue;
                    string name = ms[i].Groups[2].Value.Trim();
                    if (name.Length == 0) continue;
                    if (name.IndexOf("queue", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                    if (map.ContainsKey(idx)) continue;
                    GpuDevice d = new GpuDevice();
                    d.Index = idx;
                    d.Name = name;
                    d.Discrete = LooksDiscrete(name);
                    map[idx] = d;
                }
                foreach (KeyValuePair<int, GpuDevice> kv in map) list.Add(kv.Value);
                list.Sort(delegate(GpuDevice a, GpuDevice b) { return a.Index.CompareTo(b.Index); });
            }
            catch { }
            finally
            {
                try { if (File.Exists(src)) File.Delete(src); } catch { }
                try { if (File.Exists(dst)) File.Delete(dst); } catch { }
            }
            return list;
        }

        public static bool LooksDiscrete(string name)
        {
            string n = name.ToLowerInvariant();
            if (n.Contains("nvidia") || n.Contains("geforce") || n.Contains("rtx") || n.Contains("gtx") ||
                n.Contains("quadro") || n.Contains("radeon rx") || n.Contains("radeon pro") ||
                n.Contains("arc a") || n.Contains("arc b") || n.Contains("intel arc")) return true;
            if (n.Contains("intel") || n.Contains("uhd") || n.Contains("iris") || n.Contains("hd graphics") ||
                n.Contains("vega") || n.Contains("radeon graphics") || n.Contains("microsoft basic") ||
                n.Contains("gameviewer") || n.Contains("virtual")) return false;
            return false;
        }

        public static bool WmiHasDiscrete()
        {
            string[] parts = Engines.I.GpuNames.ToLowerInvariant().Split('/');
            for (int i = 0; i < parts.Length; i++)
            {
                if (LooksDiscrete(parts[i].Trim())) return true;
            }
            return false;
        }

        public static bool VulkanHasDiscrete()
        {
            List<GpuDevice> l = Engines.I.VulkanDevices;
            for (int i = 0; i < l.Count; i++) if (l[i].Discrete) return true;
            return false;
        }
    }

    internal static class GpuOptions
    {
        public static List<GpuOption> Build()
        {
            List<GpuOption> list = new List<GpuOption>();
            GpuOption auto = new GpuOption();
            auto.Text = "自动（推荐）";
            auto.Value = "auto";
            list.Add(auto);
            List<GpuDevice> devs = Engines.I.VulkanDevices;
            for (int i = 0; i < devs.Count; i++)
            {
                GpuOption o = new GpuOption();
                o.Text = devs[i].Display + "  [GPU " + devs[i].Index + "]";
                o.Value = devs[i].Index.ToString();
                list.Add(o);
            }
            GpuOption cpu = new GpuOption();
            cpu.Text = "CPU（很慢，仅兼容用）";
            cpu.Value = "-1";
            list.Add(cpu);
            return list;
        }

        public static string Hint()
        {
            List<GpuDevice> devs = Engines.I.VulkanDevices;
            if (devs.Count == 0) return "尚未检测到 Vulkan 设备（可在设置页重新检测）";
            if (!GpuProbe.VulkanHasDiscrete() && GpuProbe.WmiHasDiscrete())
                return "检测到独显，但 Vulkan 未枚举到；请更新显卡驱动";
            return "";
        }
    }
}
