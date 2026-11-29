using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace OnRife
{
    internal class ImageSrPage : PageBase
    {
        private InputBox inPath;
        private PictureBox preview;
        private Label info1;
        private Label info2;
        private SelectBox engine;
        private SelectBox model;
        private SelectBox scale;
        private SelectBox format;
        private Slider denoise;
        private Label denoiseVal;
        private Label summary;
        private InputBox outDir;
        private string loaded = "";
        private string previewPath = "";
        private SelectBox gpu;
        private List<GpuOption> gpuOpts = new List<GpuOption>();

        private static readonly string[] WaifuModels = new string[] { "models-cunet", "models-upconv_7_anime_style_art_rgb", "models-upconv_7_photo" };
        private static readonly string[] WaifuModelTexts = new string[] { "cunet（高质量·通用）", "upconv_7 anime（动漫线稿）", "upconv_7 photo（照片）" };
        private static readonly string[] EsrganModels = new string[] { "realesrgan-x4plus-anime", "realesrgan-x4plus", "realesr-animevideov3" };
        private static readonly string[] EsrganModelTexts = new string[] { "x4plus-anime（动漫）", "x4plus（实拍）", "animevideov3（轻量）" };

        public ImageSrPage()
            : base("图片超分", "", 640)
        {
            BuildInput();
            BuildSettings();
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
            Card c = NewCard(0, 0, 620, 308, "源图片");
            inPath = new InputBox(428, "");
            inPath.Parent = c;
            inPath.SetBounds(20, 44, 428, 40);
            inPath.Box.TextChanged += delegate { RefreshSummary(); };

            Btn browse = new Btn();
            browse.Text = "浏览…";
            browse.Parent = c;
            browse.SetBounds(460, 44, 140, 40);
            browse.Click += delegate { BrowseImage(); };

            preview = new PictureBox();
            preview.Parent = c;
            preview.SetBounds(20, 100, 240, 184);
            preview.BackColor = T.CardHi;
            preview.SizeMode = PictureBoxSizeMode.Zoom;
            preview.SizeChanged += delegate { if (preview.Width > 8 && preview.Height > 8) Art.RoundedRegion(preview, 12); };
            preview.Paint += delegate(object s, PaintEventArgs e)
            {
                if (preview.Image == null)
                {
                    TextRenderer.DrawText(e.Graphics, "预览", T.UI(9f), preview.ClientRectangle, T.Faint,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                }
            };

            info1 = AddText(c, "尚未选择图片", 284, 104, T.Muted, 8.5f, false);
            info1.AutoSize = false;
            info1.Size = new Size(320, 60);
            info2 = AddText(c, "", 284, 176, T.Faint, 8f, false);
            info2.AutoSize = false;
            info2.Size = new Size(320, 80);
        }

        private void BuildSettings()
        {
            Card c = NewCard(648, 0, 392, 392, "超分设置");

            AddText(c, "引擎", 20, 50, T.Muted, 8.5f, false);
            engine = new SelectBox();
            engine.Parent = c;
            engine.SetBounds(20, 70, 352, 38);
            engine.SetItems(new string[] { "waifu2x（本地 · 动漫）", "Real-ESRGAN（本地 · 通用）" }, 0);
            engine.SelectedIndexChanged += delegate { RebuildModels(); };

            AddText(c, "模型", 20, 120, T.Muted, 8.5f, false);
            model = new SelectBox();
            model.Parent = c;
            model.SetBounds(20, 140, 352, 38);
            RebuildModels();

            AddText(c, "放大", 20, 190, T.Muted, 8.5f, false);
            scale = new SelectBox();
            scale.Parent = c;
            scale.SetBounds(20, 210, 190, 38);
            scale.SetItems(new string[] { "2×", "4×", "8×", "长边 → 4K", "长边 → 8K" }, 1);
            scale.SelectedIndexChanged += delegate { RefreshSummary(); };

            AddText(c, "格式", 226, 190, T.Muted, 8.5f, false);
            format = new SelectBox();
            format.Parent = c;
            format.SetBounds(226, 210, 100, 38);
            format.SetItems(new string[] { "png", "jpg", "webp" }, 0);

            AddText(c, "降噪", 20, 254, T.Muted, 8.5f, false);
            denoise = new Slider();
            denoise.Parent = c;
            denoise.SetBounds(80, 250, 210, 28);
            denoise.Min = 0; denoise.Max = 3; denoise.Value = 1;
            denoise.ValueChanged += delegate { denoiseVal.Text = "T" + denoise.Value; RefreshSummary(); };
            denoiseVal = AddText(c, "T1", 300, 254, T.Accent, 8.5f, true);

            AddText(c, "渲染 GPU（独立 / 集成）", 20, 292, T.Muted, 8.5f, false);
            gpu = new SelectBox();
            gpu.Parent = c;
            gpu.SetBounds(20, 312, 352, 38);
            gpuOpts = GpuOptions.Build();
            List<string> gt = new List<string>();
            for (int i = 0; i < gpuOpts.Count; i++) gt.Add(gpuOpts[i].Text);
            gpu.SetItems(gt, 0);
            RebuildGpuList();
        }

        private void BuildGo()
        {
            Card c = NewCard(648, 408, 392, 190, "开始处理");
            AddText(c, "输出目录", 20, 44, T.Muted, 8.5f, false);
            outDir = new InputBox(272, Prefs.ImageOutputDir);
            outDir.Parent = c;
            outDir.SetBounds(20, 62, 272, 40);
            outDir.Text = Prefs.ImageOutputDir;
            Btn b = new Btn();
            b.Text = "浏览";
            b.Parent = c;
            b.SetBounds(300, 62, 72, 40);
            b.Click += delegate
            {
                using (FolderBrowserDialog d = new FolderBrowserDialog())
                {
                    d.SelectedPath = outDir.Text;
                    if (d.ShowDialog(this) == DialogResult.OK) outDir.Text = d.SelectedPath;
                }
            };

            summary = AddText(c, "", 20, 106, T.Faint, 8f, false);
            summary.AutoSize = false;
            summary.Size = new Size(352, 20);

            Btn start = new Btn();
            start.Text = "开始超分";
            start.Primary = true;
            start.Parent = c;
            start.SetBounds(20, 138, 220, 44);
            start.Click += delegate { StartJob(); };

            Btn q = new Btn();
            q.Text = "打开目录";
            q.Parent = c;
            q.SetBounds(252, 138, 120, 44);
            q.Click += delegate
            {
                try { Process.Start("explorer.exe", outDir.Text); } catch { }
            };
        }

        private void RebuildModels()
        {
            if (model == null) return;
            if (engine.SelectedIndex == 1)
            {
                int idx = Array.IndexOf(EsrganModels, Prefs.VideoModel);
                model.SetItems(EsrganModelTexts, idx < 0 ? 0 : idx);
            }
            else
            {
                model.SetItems(WaifuModelTexts, 0);
            }
            if (denoise != null) denoise.Enabled = engine.SelectedIndex == 0;
            RefreshSummary();
        }

        public void LoadImage(string path)
        {
            loaded = path;
            inPath.Text = path;
            try
            {
                FileInfo fi = new FileInfo(path);
                using (Image img = Art.LoadUnlocked(path))
                {
                    if (img != null)
                    {
                        info1.Text = img.Width + " × " + img.Height + " 像素";
                        info2.Text = fi.Extension.ToUpperInvariant().TrimStart('.') + "  ·  " + T.Bytes(fi.Length) + "\r\n" +
                                     "超分 4× 后：" + (img.Width * 4) + " × " + (img.Height * 4);
                        if (preview.Image != null) preview.Image.Dispose();
                        preview.Image = Art.LoadUnlocked(path);
                    }
                }
            }
            catch { }
            RefreshSummary();
        }

        private void BrowseImage()
        {
            using (OpenFileDialog d = new OpenFileDialog())
            {
                d.Title = "选择图片";
                d.Filter = "图片|*.png;*.jpg;*.jpeg;*.webp;*.bmp|所有文件|*.*";
                if (d.ShowDialog(this) == DialogResult.OK) LoadImage(d.FileName);
            }
        }

        private void RefreshSummary()
        {
            if (summary == null || scale == null) return;
            string s = "";
            {
                s = scale.SelectedText + (scale.SelectedIndex >= 3 ? "  ·  自动对齐长边" : "") + "  ·  " + (format != null ? format.SelectedText : "png");
            }
            summary.Text = s;
        }

        internal void StartJob()
        {
            if (string.IsNullOrEmpty(loaded) || !File.Exists(loaded)) { SayError("请先选择图片"); return; }

            bool waifu = engine.SelectedIndex == 0;
            if (waifu && !Engines.I.HasWaifu2x) { SayError("缺少 waifu2x 引擎"); return; }
            if (!waifu && !Engines.I.HasEsrgan) { SayError("缺少 Real-ESRGAN 引擎"); return; }
            if (!Engines.I.HasFfmpeg) { SayError("缺少 FFmpeg"); return; }

            JobOptions o = new JobOptions();
            o.InputPath = loaded;
            o.OutputPath = Path.Combine(outDir.Text, Path.GetFileNameWithoutExtension(loaded) + "_ONRIFE_" + ScaleTag() + "." + format.SelectedText);
            o.ImageEngine = waifu ? "waifu2x" : "realesrgan";
            o.ImageFormat = format.SelectedText;
            o.Denoise = denoise.Value < 0 ? 0 : denoise.Value;

            if (waifu) o.ImageModel = WaifuModels[Math.Max(0, Math.Min(model.SelectedIndex, 2))];
            else o.EsrganModel = EsrganModels[Math.Max(0, Math.Min(model.SelectedIndex, 2))];

            int sc = 4;
            int tle = 0;
            switch (scale.SelectedIndex)
            {
                case 0: sc = 2; break;
                case 1: sc = 4; break;
                case 2: sc = 8; break;
                case 3: sc = 4; tle = 3840; break;
                case 4: sc = 8; tle = 7680; break;
            }
            o.Scale = sc;
            o.TargetLongEdge = tle;
            o.GpuId = GpuValue();

            Prefs.ImageOutputDir = outDir.Text;
            Prefs.Gpu = o.GpuId;
            Prefs.Save();

            Job job = JobManager.Create(JobKind.ImageSr, o, Path.GetFileName(loaded) + " → " + ScaleTag());
            JobManager.Enqueue(job);
            Say("已加入队列：" + Path.GetFileName(o.OutputPath));
        }

        private string ScaleTag()
        {
            switch (scale.SelectedIndex)
            {
                case 0: return "2x";
                case 1: return "4x";
                case 2: return "8x";
                case 3: return "4K";
                default: return "8K";
            }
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
            if (engine != null && model != null && engine.SelectedIndex != 2)
            {
                RebuildModels();
            }
        }
    }
}
