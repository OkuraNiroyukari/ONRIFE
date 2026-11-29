using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace OnRife
{
    internal class FrameInterpPage : PageBase
    {
        private InputBox inPath;
        private Label info;
        private Label srcFpsLabel;
        private Slider fps;
        private Label fpsVal;
        private Label computed;
        private SelectBox model;
        private Toggle uhd;
        private Toggle tta;
        private SelectBox gpu;
        private List<GpuOption> gpuOpts = new List<GpuOption>();
        private InputBox outDir;
        private SelectBox enc;
        private Slider crf;
        private Label crfVal;
        private Toggle audio;
        private Label summary;
        private MediaInfo current;

        public FrameInterpPage()
            : base("视频补帧", "", 660)
        {
            BuildInput();
            BuildSettings();
            BuildOutput();
            BuildGo();
            RefreshSummary();
        }

        private Card NewCard(int x, int y, int w, int h, string title)
        {
            Card c = new Card();
            c.Parent = Canvas;
            c.SetBounds(x, y, w, h);
            AddText(c, title, 20, 16, T.Text, 10f, true);
            return c;
        }

        private void BuildInput()
        {
            Card c = NewCard(0, 0, 620, 148, "源视频");
            inPath = new InputBox(428, "");
            inPath.Parent = c;
            inPath.SetBounds(20, 44, 428, 40);
            inPath.Box.TextChanged += delegate { RefreshSummary(); };

            Btn browse = new Btn();
            browse.Text = "浏览…";
            browse.Parent = c;
            browse.SetBounds(460, 44, 140, 40);
            browse.Click += delegate { BrowseVideo(); };

            info = AddText(c, "选择一个视频文件，ONRIFE 会读取帧率并计算补帧轮数", 20, 98, T.Faint, 8.5f, false);
            info.AutoSize = false;
            info.Size = new Size(580, 40);
        }

        private void BuildSettings()
        {
            Card c = NewCard(0, 164, 620, 416, "补帧设置");

            srcFpsLabel = AddText(c, "源帧率：尚未选择视频", 20, 50, T.Muted, 8.5f, false);

            AddText(c, "目标帧率（最高 240 fps）", 20, 84, T.Muted, 8.5f, false);
            fps = new Slider();
            fps.Parent = c;
            fps.SetBounds(20, 106, 320, 28);
            fps.Min = 24; fps.Max = 240; fps.Value = Math.Min(240, Math.Max(24, Prefs.LastFps));
            fps.ValueChanged += delegate { OnFpsChanged(); };

            fpsVal = AddText(c, fps.Value + " fps", 348, 84, T.Accent, 10f, true);
            fpsVal.AutoSize = false;
            fpsVal.Size = new Size(90, 24);

            string[] presets = new string[] { "60", "120", "240" };
            for (int i = 0; i < presets.Length; i++)
            {
                Btn b = new Btn();
                b.Text = presets[i];
                b.Parent = c;
                b.SetBounds(348 + i * 66, 112, 58, 34);
                int v = int.Parse(presets[i]);
                b.Click += delegate { fps.Value = v; };
            }

            computed = AddText(c, "—", 20, 146, T.Faint, 8f, false);

            AddText(c, "补帧模型", 20, 180, T.Muted, 8.5f, false);
            model = new SelectBox();
            model.Parent = c;
            model.SetBounds(20, 200, 280, 38);
            List<string> models = Engines.I.RifeModelList();
            if (models.Count == 0) models.Add("rife-v4.6");
            int idx = models.IndexOf(Prefs.RifeModel);
            model.SetItems(models, idx < 0 ? 0 : idx);
            model.SelectedIndexChanged += delegate { RefreshSummary(); };

            AddText(c, "渲染 GPU", 20, 250, T.Muted, 8.5f, false);
            gpu = new SelectBox();
            gpu.Parent = c;
            gpu.SetBounds(20, 270, 420, 38);
            gpuOpts = GpuOptions.Build();
            List<string> gt = new List<string>();
            for (int i = 0; i < gpuOpts.Count; i++) gt.Add(gpuOpts[i].Text);
            gpu.SetItems(gt, 0);
            RebuildGpuList();

            uhd = new Toggle();
            uhd.Parent = c;
            uhd.SetBounds(20, 322, 44, 24);
            uhd.Checked = Prefs.RifeUhd;
            AddText(c, "UHD 模式（2K 以上建议开启）", 74, 325, T.Muted, 8.5f, false);

            tta = new Toggle();
            tta.Parent = c;
            tta.SetBounds(20, 358, 44, 24);
            AddText(c, "TTA 空间增强（更慢更稳）", 74, 361, T.Muted, 8.5f, false);

            Label hint = AddText(c, "补帧按 2× 递进：30 → 60 → 120 → 240，每轮都会输出中间帧。", 20, 390, T.Faint, 8f, false);
            hint.AutoSize = false;
            hint.Size = new Size(580, 20);
        }

        private void BuildOutput()
        {
            Card c = NewCard(648, 0, 392, 252, "输出设置");
            AddText(c, "输出目录", 20, 50, T.Muted, 8.5f, false);
            outDir = new InputBox(272, Prefs.OutputDir);
            outDir.Parent = c;
            outDir.SetBounds(20, 70, 272, 40);
            outDir.Text = Prefs.OutputDir;
            Btn b = new Btn();
            b.Text = "浏览";
            b.Parent = c;
            b.SetBounds(300, 70, 72, 40);
            b.Click += delegate
            {
                using (FolderBrowserDialog d = new FolderBrowserDialog())
                {
                    d.SelectedPath = outDir.Text;
                    if (d.ShowDialog(this) == DialogResult.OK) outDir.Text = d.SelectedPath;
                }
            };

            AddText(c, "编码器", 20, 124, T.Muted, 8.5f, false);
            enc = new SelectBox();
            enc.Parent = c;
            enc.SetBounds(20, 144, 180, 38);
            List<string> encs = Engines.I.AvailableEncoders();
            enc.SetItems(encs, Math.Max(0, encs.IndexOf(Prefs.Encoder)));
            enc.SelectedIndexChanged += delegate { RefreshSummary(); };

            AddText(c, "质量 CRF", 216, 124, T.Muted, 8.5f, false);
            crfVal = AddText(c, Prefs.Crf.ToString(), 330, 124, T.Accent, 8.5f, true);
            crfVal.AutoSize = false;
            crfVal.Size = new Size(42, 20);
            crfVal.TextAlign = ContentAlignment.MiddleRight;
            crf = new Slider();
            crf.Parent = c;
            crf.SetBounds(216, 146, 156, 28);
            crf.Min = 14; crf.Max = 30; crf.Value = Prefs.Crf;
            crf.ValueChanged += delegate { crfVal.Text = crf.Value.ToString(); };

            audio = new Toggle();
            audio.Parent = c;
            audio.SetBounds(20, 202, 44, 24);
            audio.Checked = Prefs.KeepAudio;
            AddText(c, "保留原音频", 74, 205, T.Muted, 8.5f, false);
        }

        private void BuildGo()
        {
            Card c = NewCard(648, 268, 392, 252, "开始处理");
            summary = AddText(c, "", 20, 44, T.Muted, 8.2f, false);
            summary.AutoSize = false;
            summary.Size = new Size(352, 96);

            Btn start = new Btn();
            start.Text = "开始补帧";
            start.Primary = true;
            start.Parent = c;
            start.SetBounds(20, 150, 220, 44);
            start.Click += delegate { StartJob(); };

            Btn q = new Btn();
            q.Text = "加入队列";
            q.Parent = c;
            q.SetBounds(252, 150, 120, 44);
            q.Click += delegate { StartJob(); };
        }

        public void LoadVideo(string path)
        {
            inPath.Text = path;
            current = MediaInfo.Probe(path);
            info.Text = current.Summary;
            info.ForeColor = current.Width > 0 ? T.Muted : T.Err;
            if (current.Fps > 0) srcFpsLabel.Text = "源帧率：" + current.Fps.ToString("0.###") + " fps  ·  " + current.Width + "×" + current.Height;
            outDir.Text = Prefs.OutputDir;
            RefreshSummary();
        }

        private void BrowseVideo()
        {
            using (OpenFileDialog d = new OpenFileDialog())
            {
                d.Title = "选择视频";
                d.Filter = "视频文件|*.mp4;*.mkv;*.mov;*.avi;*.webm;*.flv;*.ts;*.m4v|所有文件|*.*";
                if (d.ShowDialog(this) == DialogResult.OK) LoadVideo(d.FileName);
            }
        }

        private void OnFpsChanged()
        {
            fpsVal.Text = fps.Value + " fps";
            RefreshSummary();
        }

        private int PassCount(out double finalFps)
        {
            double src = current != null && current.Fps > 0 ? current.Fps : 30.0;
            double f = src;
            int p = 0;
            while (f < fps.Value - 0.01 && p < 4) { f *= 2; p++; }
            finalFps = f;
            return p;
        }

        private void RefreshSummary()
        {
            if (summary == null) return;
            double srcFps = current != null && current.Fps > 0 ? current.Fps : 0;
            double finalFps;
            int p = PassCount(out finalFps);
            string line1 = srcFps > 0 ? "源：" + current.Width + "×" + current.Height + " · " + srcFps.ToString("0.##") + " fps" : "源：尚未选择视频";
            string line2 = srcFps > 0 ? "输出：" + finalFps.ToString("0.##") + " fps（" + p + " 轮 ×2）" : "输出：—";
            string line3 = "模型：" + (model != null ? model.SelectedText : Prefs.RifeModel) + (uhd != null && uhd.Checked ? " · UHD" : "") + (tta != null && tta.Checked ? " · TTA" : "");
            summary.Text = line1 + "\r\n" + line2 + "\r\n" + line3;
            if (computed != null)
            {
                if (srcFps > 0) computed.Text = p > 0 ? "预计 " + (srcFps * Math.Pow(2, p)).ToString("0.##") + " fps 输出，帧数 ×" + ((int)Math.Pow(2, p)) : "目标帧率需高于源帧率";
                else computed.Text = "—";
                computed.ForeColor = (p == 0 && srcFps > 0) ? T.Warn : T.Faint;
            }
        }

        private void StartJob()
        {
            if (current == null || !File.Exists(inPath.Text)) { SayError("请先选择一个视频文件"); return; }
            if (!Engines.I.HasRife) { SayError("缺少 RIFE 引擎，请到设置页检查"); return; }
            double finalFps;
            int p = PassCount(out finalFps);
            if (p == 0) { SayError("目标帧率必须高于源帧率"); return; }

            JobOptions o = new JobOptions();
            o.InputPath = inPath.Text;
            string dir = outDir.Text;
            if (string.IsNullOrEmpty(dir)) dir = Prefs.OutputDir;
            try { Directory.CreateDirectory(dir); } catch { }
            o.OutputPath = Path.Combine(dir, Path.GetFileNameWithoutExtension(inPath.Text) + "_" + ((int)Math.Round(finalFps)) + "fps_ONRIFE.mp4");
            o.TargetFps = fps.Value;
            o.GpuId = GpuValue();
            o.RifeModel = model.SelectedText;
            o.RifeUhd = uhd.Checked;
            o.RifeTta = tta.Checked;
            o.Encoder = enc.SelectedText;
            o.Crf = crf.Value;
            o.KeepAudio = audio.Checked;
            o.Preset = "medium";

            Prefs.OutputDir = dir;
            Prefs.Encoder = o.Encoder;
            Prefs.Crf = o.Crf;
            Prefs.KeepAudio = o.KeepAudio;
            Prefs.RifeModel = o.RifeModel;
            Prefs.RifeUhd = o.RifeUhd;
            Prefs.LastFps = fps.Value;
            Prefs.Gpu = o.GpuId;
            Prefs.Save();

            Job job = JobManager.Create(JobKind.FrameInterp, o, Path.GetFileName(inPath.Text) + " → " + (int)Math.Round(finalFps) + " fps");
            JobManager.Enqueue(job);
            Say("已加入队列：" + Path.GetFileName(o.OutputPath));
        }

        private void RebuildGpuList()
        {
            if (gpu == null) return;
            string cur = Prefs.Gpu;
            if (gpu.SelectedIndex >= 0 && gpu.SelectedIndex < gpuOpts.Count) cur = gpuOpts[gpu.SelectedIndex].Value;
            gpuOpts = GpuOptions.Build();
            List<string> gt = new List<string>();
            int idx = 0;
            for (int i = 0; i < gpuOpts.Count; i++)
            {
                gt.Add(gpuOpts[i].Text);
                if (gpuOpts[i].Value == cur) idx = i;
            }
            gpu.SetItems(gt, idx);
        }

        private string GpuValue()
        {
            if (gpu != null && gpu.SelectedIndex >= 0 && gpu.SelectedIndex < gpuOpts.Count) return gpuOpts[gpu.SelectedIndex].Value;
            return "auto";
        }

        protected override void OnEnginesChanged()
        {
            RebuildGpuList();
            if (model != null)
            {
                List<string> models = Engines.I.RifeModelList();
                if (models.Count > 0)
                {
                    string cur = model.SelectedText;
                    int idx = models.IndexOf(cur);
                    model.SetItems(models, idx < 0 ? 0 : idx);
                }
            }
            if (enc != null)
            {
                List<string> encs = Engines.I.AvailableEncoders();
                string cur = enc.SelectedText;
                enc.SetItems(encs, Math.Max(0, encs.IndexOf(cur)));
            }
        }
    }
}
