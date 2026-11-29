using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace OnRife
{
    internal class SettingsPage : PageBase
    {
        public event EventHandler EnginesChanged;
        public event Action<string> ThemeChanged;

        private Panel content;
        private List<Label> menu = new List<Label>();
        private int current = 0;

        private string[] sections = new string[] { "设备配置", "图形与推理后端", "硬件编码能力", "原生库自检", "外观", "关于" };

        private List<Label> names = new List<Label>();
        private List<Label> paths = new List<Label>();
        private List<Chip> states = new List<Chip>();
        private Label hwCpu;
        private Label hwGpu;
        private Label hwRam;
        private Label hwFfmpeg;
        private Label vulkanText;
        private Label gpuHint;
        private InputBox outDir;
        private SelectBox theme;

        public static int InitialSection = 0;

        public SettingsPage()
            : base("设置", "", 700)
        {
            BuildMenu();
            content = new Panel();
            content.BackColor = T.Bg;
            content.Parent = Canvas;
            content.SetBounds(210, 0, 820, 700);
            Show(InitialSection >= 0 && InitialSection < sections.Length ? InitialSection : 0);
            Reload();
        }

        private void BuildMenu()
        {
            for (int i = 0; i < sections.Length; i++)
            {
                Label l = Ui.L(sections[i], 10f, T.Muted);
                l.AutoSize = false;
                l.Size = new Size(190, 34);
                l.Location = new Point(0, 6 + i * 44);
                l.TextAlign = ContentAlignment.MiddleLeft;
                l.Parent = Canvas;
                int idx = i;
                l.Click += delegate { Show(idx); };
                l.Cursor = Cursors.Hand;
                menu.Add(l);
            }
        }

        private void Show(int idx)
        {
            current = idx;
            for (int i = 0; i < menu.Count; i++)
            {
                menu[i].ForeColor = i == idx ? T.Accent : T.Muted;
                menu[i].Font = i == idx ? T.UIB(10f) : T.UI(10f);
            }
            content.Controls.Clear();
            names.Clear(); paths.Clear(); states.Clear();
            hwCpu = hwGpu = hwRam = hwFfmpeg = vulkanText = gpuHint = null;
            outDir = null; theme = null;

            if (idx == 0) BuildDevice();
            else if (idx == 1) BuildGraphics();
            else if (idx == 2) BuildEncoding();
            else if (idx == 3) BuildSelfTest();
            else if (idx == 4) BuildAppearance();
            else BuildAbout();
            Reload();
        }

        private Card NewCard(int x, int y, int w, int h, string title)
        {
            Card c = new Card();
            c.Parent = content;
            c.SetBounds(x, y, w, h);
            AddText(c, title, 20, 16, T.Text, 10f, true);
            return c;
        }

        private void BuildDevice()
        {
            Card c = NewCard(0, 0, 800, 272, "设备配置");
            AddText(c, "CPU", 20, 54, T.Muted, 8f, false);
            hwCpu = AddText(c, "—", 20, 72, T.Text, 8.4f, false);
            hwCpu.AutoSize = false; hwCpu.Size = new Size(790, 22);

            AddText(c, "GPU", 20, 100, T.Muted, 8f, false);
            hwGpu = AddText(c, "—", 20, 118, T.Text, 8.4f, false);
            hwGpu.AutoSize = false; hwGpu.Size = new Size(790, 22);

            AddText(c, "内存", 20, 146, T.Muted, 8f, false);
            hwRam = AddText(c, "—", 20, 164, T.Text, 8.4f, false);

            AddText(c, "视频输出目录", 20, 196, T.Muted, 8f, false);
            outDir = new InputBox(520, Prefs.OutputDir);
            outDir.Parent = c;
            outDir.SetBounds(20, 214, 520, 40);
            outDir.Text = Prefs.OutputDir;

            Btn browse = new Btn();
            browse.Text = "浏览";
            browse.Parent = c;
            browse.SetBounds(552, 214, 72, 40);
            browse.Click += delegate
            {
                using (FolderBrowserDialog d = new FolderBrowserDialog())
                {
                    d.SelectedPath = outDir.Text;
                    if (d.ShowDialog(this) == DialogResult.OK) outDir.Text = d.SelectedPath;
                }
            };

            Btn save = new Btn();
            save.Text = "保存";
            save.Primary = true;
            save.Parent = c;
            save.SetBounds(636, 214, 72, 40);
            save.Click += delegate
            {
                Prefs.OutputDir = outDir.Text;
                Prefs.Save();
                Say("输出路径已保存");
            };
        }

        private void BuildGraphics()
        {
            Card c = NewCard(0, 0, 800, 300, "图形与推理后端");
            AddText(c, "Vulkan 渲染设备（ncnn 枚举）", 20, 54, T.Muted, 8f, false);
            vulkanText = AddText(c, "未检测", 20, 74, T.Text, 7.8f, false);
            vulkanText.AutoSize = false;
            vulkanText.Size = new Size(790, 90);

            Btn gpu = new Btn();
            gpu.Text = "重新检测显卡";
            gpu.Parent = c;
            gpu.SetBounds(20, 176, 150, 40);
            gpu.Click += delegate
            {
                Say("正在检测 Vulkan 设备…");
                GpuProbe.DetectAsync(delegate(List<GpuDevice> list)
                {
                    try
                    {
                        if (IsHandleCreated && !IsDisposed)
                        {
                            BeginInvoke(new Action(delegate
                            {
                                Reload();
                                if (EnginesChanged != null) EnginesChanged(this, EventArgs.Empty);
                                Say("显卡检测完成：" + (list != null ? list.Count : 0) + " 个设备");
                            }));
                        }
                    }
                    catch { }
                });
            };

            gpuHint = AddText(c, "", 20, 232, T.Warn, 7.6f, false);
            gpuHint.AutoSize = false;
            gpuHint.Size = new Size(790, 40);
        }

        private void BuildEncoding()
        {
            Card c = NewCard(0, 0, 800, 260, "硬件编码能力");
            AddText(c, "FFmpeg", 20, 54, T.Muted, 8f, false);
            hwFfmpeg = AddText(c, "—", 20, 72, T.Text, 8f, false);
            hwFfmpeg.AutoSize = false;
            hwFfmpeg.Size = new Size(790, 40);

            AddText(c, "编码由 FFmpeg 调用硬件编码器完成，输出 H.264 / H.265。", 20, 118, T.Faint, 7.6f, false);

            Btn openEng = new Btn();
            openEng.Text = "打开引擎目录";
            openEng.Parent = c;
            openEng.SetBounds(20, 150, 160, 40);
            openEng.Click += delegate { OpenFolder(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "engines")); };

            Btn openOut = new Btn();
            openOut.Text = "打开输出目录";
            openOut.Parent = c;
            openOut.SetBounds(196, 150, 160, 40);
            openOut.Click += delegate { OpenFolder(Prefs.OutputDir); };
        }

        private void BuildSelfTest()
        {
            Card c = NewCard(0, 0, 800, 420, "原生库自检");
            string[] nm = new string[] { "FFmpeg / FFprobe", "RIFE 补帧（rife-ncnn-vulkan）", "超分（realesrgan-ncnn-vulkan）", "waifu2x-ncnn-vulkan" };
            for (int i = 0; i < 4; i++)
            {
                int y = 56 + i * 66;
                Label dot = AddText(c, "\u25CF", 20, y + 4, T.Faint, 9f, false);
                names.Add(dot);
                Label n = AddText(c, nm[i], 40, y, T.Text, 8.8f, true);
                n.AutoSize = false;
                n.Size = new Size(600, 18);
                Label p = AddText(c, "", 40, y + 22, T.Faint, 7.6f, false);
                p.AutoSize = false;
                p.Size = new Size(640, 24);
                Chip chip = new Chip("");
                chip.Parent = c;
                chip.SetBounds(686, y + 2, 84, 24);
                chip.BringToFront();
                paths.Add(p);
                states.Add(chip);
            }

            Btn reload = new Btn();
            reload.Text = "重新检测引擎";
            reload.Parent = c;
            reload.SetBounds(20, 336, 150, 40);
            reload.Click += delegate { DoReload(); };
        }

        private void BuildAppearance()
        {
            Card c = NewCard(0, 0, 800, 200, "外观");
            AddText(c, "主题色", 20, 54, T.Muted, 8.5f, false);
            theme = new SelectBox();
            theme.Parent = c;
            theme.SetBounds(20, 74, 320, 40);
            theme.SetItems(new string[] { "浅色（白色 + 蓝色）", "深色（夜间）" }, Prefs.Theme == "dark" ? 1 : 0);
            theme.SelectedIndexChanged += delegate
            {
                string th = theme.SelectedIndex == 1 ? "dark" : "light";
                if (th == Prefs.Theme) return;
                Prefs.Theme = th;
                Prefs.Save();
                if (ThemeChanged != null) ThemeChanged(th);
            };
            AddText(c, "切换主题后界面会重建一次；正在运行的任务不受影响。", 20, 130, T.Faint, 7.6f, false);
        }

        private void BuildAbout()
        {
            Card c = NewCard(0, 0, 800, 300, "关于");
            Image logo = Art.Logo;
            if (logo != null)
            {
                PictureBox pb = new PictureBox();
                pb.Image = logo;
                pb.SizeMode = PictureBoxSizeMode.Zoom;
                pb.BackColor = Color.Transparent;
                pb.Parent = c;
                pb.SetBounds(20, 54, 96, 96);
            }
            AddText(c, "ONRIFE", 136, 58, T.Text, 16f, true);
            AddText(c, "版本 1.0    by 北原李依", 138, 94, T.Muted, 8.6f, false);
            AddText(c, "ONRIFE 是一款非商业的图片超分 / 视频超分 & 补帧软件，", 138, 124, T.Text, 9f, false);
            AddText(c, "使用 C# + WinForms 开发。", 138, 148, T.Text, 9f, false);
            AddText(c, "作者 QQ：1437933815", 20, 190, T.Text, 9f, false);
            AddText(c, "官网 Beiyuannet.top", 20, 218, T.Text, 9f, false);
        }

        protected override void OnContentResize(int width)
        {
            if (content != null) content.Width = Math.Max(320, width - 210);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (Canvas != null && content != null) content.Width = Math.Max(320, Canvas.Width - 210);
        }

        private void OpenFolder(string path)
        {
            try
            {
                if (!Directory.Exists(path)) Directory.CreateDirectory(path);
                Process.Start("explorer.exe", path);
            }
            catch (Exception ex) { SayError(ex.Message); }
        }

        private void DoReload()
        {
            Engines.Reload();
            Reload();
            if (EnginesChanged != null) EnginesChanged(this, EventArgs.Empty);
            Say("引擎检测完成");
        }

        public void Reload()
        {
            Engines e = Engines.I;
            if (names.Count >= 4)
            {
                string[] exe = new string[] { e.Ffmpeg, e.Rife, e.Esrgan, e.Waifu2x };
                for (int i = 0; i < 4; i++)
                {
                    bool ok = exe[i].Length > 0 && File.Exists(exe[i]);
                    names[i].ForeColor = ok ? T.Ok : T.Faint;
                    paths[i].Text = ok ? exe[i] : "未找到 · 请把引擎放入 engines 目录";
                    paths[i].ForeColor = ok ? T.Faint : T.Warn;
                    states[i].Text = ok ? "就绪" : "缺失";
                    states[i].Dot = ok ? T.Ok : T.Warn;
                    states[i].Filled = ok;
                    states[i].Invalidate();
                }
            }
            if (hwCpu != null) hwCpu.Text = e.CpuName.Length > 0 ? e.CpuName : "—";
            if (hwGpu != null) hwGpu.Text = e.GpuNames.Length > 0 ? e.GpuNames : "未检测到";
            if (hwRam != null) hwRam.Text = e.RamGb > 0 ? e.RamGb.ToString("0.0") + " GB" : "—";
            if (hwFfmpeg != null) hwFfmpeg.Text = e.FfmpegVersion.Length > 0 ? e.FfmpegVersion : "未检测到 FFmpeg";

            if (vulkanText != null)
            {
                List<GpuDevice> devs = e.VulkanDevices;
                if (devs.Count == 0)
                {
                    vulkanText.Text = "尚未检测（点「重新检测显卡」）";
                    vulkanText.ForeColor = T.Faint;
                }
                else
                {
                    string s = "";
                    for (int i = 0; i < devs.Count; i++)
                    {
                        s += "GPU " + devs[i].Index + "  " + devs[i].KindText + " · " + devs[i].ShortName + "\r\n";
                    }
                    vulkanText.Text = s.TrimEnd();
                    vulkanText.ForeColor = T.Text;
                }
            }
            if (gpuHint != null)
            {
                string hint = GpuOptions.Hint();
                gpuHint.Text = hint;
                gpuHint.Visible = hint.Length > 0;
            }
            if (outDir != null && !outDir.Box.Focused) outDir.Text = Prefs.OutputDir;
            if (theme != null) theme.SelectedIndex = Prefs.Theme == "dark" ? 1 : 0;
        }

        protected override void OnEnginesChanged()
        {
            Reload();
        }
    }
}
