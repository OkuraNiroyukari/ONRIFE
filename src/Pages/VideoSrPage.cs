using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace OnRife
{
    internal class VideoSrPage : PageBase
    {
        private InputBox inPath;
        private Label info;
        private SelectBox target;
        private SelectBox model;
        private SelectBox tile;
        private SelectBox gpu;
        private InputBox customW;
        private InputBox customH;
        private InputBox outDir;
        private SelectBox enc;
        private Slider crf;
        private Label crfVal;
        private Toggle audio;
        private Label summary;
        private Btn start;
        private MediaInfo current;
        private bool loading;
        private List<GpuOption> gpuOpts = new List<GpuOption>();

        private static readonly string[] ModelNames = new string[] { "realesrgan-x4plus-anime", "realesrgan-x4plus", "realesr-animevideov3" };
        private static readonly string[] ModelTexts = new string[] { "Real-ESRGAN x4plus-anime（动漫推荐）", "Real-ESRGAN x4plus（实拍 / 通用）", "realesr-animevideov3（轻量·视频）" };
        private static readonly int[] Heights = new int[] { 0, 1080, 1440, 2160, 4320, -1 };

        public VideoSrPage()
            : base("视频超分", "", 600)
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
            inPath.Box.DragEnter += delegate(object s, DragEventArgs e) { if (e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect = DragDropEffects.Copy; };
            inPath.Box.DragDrop += delegate(object s, DragEventArgs e)
            {
                string[] f = e.Data.GetData(DataFormats.FileDrop) as string[];
                if (f != null && f.Length > 0) LoadVideo(f[0]);
            };

            Btn browse = new Btn();
            browse.Text = "浏览…";
            browse.Parent = c;
            browse.SetBounds(460, 44, 140, 40);
            browse.Click += delegate { BrowseVideo(); };

            info = AddText(c, "选择一个视频文件，ONRIFE 会读取分辨率与帧率", 20, 98, T.Faint, 8.5f, false);
            info.AutoSize = false;
            info.Size = new Size(580, 40);
        }

        private void BuildSettings()
        {
            Card c = NewCard(0, 164, 620, 296, "超分设置");

            AddText(c, "目标分辨率", 20, 52, T.Muted, 8.5f, false);
            target = new SelectBox();
            target.Parent = c;
            target.SetBounds(20, 72, 300, 38);
            target.SetItems(new string[] { "源分辨率 ×2", "1920×1080（FHD）", "2560×1440（2K）", "3840×2160（4K UHD）", "7680×4320（8K UHD）", "自定义宽高…" }, 3);
            target.SelectedIndexChanged += delegate
            {
                bool custom = target.SelectedIndex == 5;
                customW.Visible = custom;
                customH.Visible = custom;
                RefreshSummary();
            };

            customW = new InputBox(120, "宽");
            customW.Parent = c;
            customW.SetBounds(336, 72, 120, 40);
            customW.Visible = false;
            customW.Box.TextChanged += delegate { RefreshSummary(); };
            customH = new InputBox(120, "高");
            customH.Parent = c;
            customH.SetBounds(486, 72, 120, 40);
            customH.Visible = false;
            customH.Box.TextChanged += delegate { RefreshSummary(); };
            Label times = AddText(c, "×", 466, 82, T.Muted, 10f, false);
            times.Visible = false;
            target.SelectedIndexChanged += delegate(object s, EventArgs e) { times.Visible = target.SelectedIndex == 5; };

            AddText(c, "超分模型", 20, 124, T.Muted, 8.5f, false);
            model = new SelectBox();
            model.Parent = c;
            model.SetBounds(20, 144, 400, 38);
            model.SetItems(ModelTexts, ModelIndex(Prefs.VideoModel));
            model.SelectedIndexChanged += delegate { RefreshSummary(); };

            AddText(c, "分块大小", 20, 196, T.Muted, 8.5f, false);
            tile = new SelectBox();
            tile.Parent = c;
            tile.SetBounds(20, 216, 120, 38);
            tile.SetItems(new string[] { "自动", "128", "256", "512" }, 0);

            AddText(c, "渲染 GPU（独立 / 集成）", 160, 196, T.Muted, 8.5f, false);
            gpu = new SelectBox();
            gpu.Parent = c;
            gpu.SetBounds(160, 216, 340, 38);
            gpuOpts = GpuOptions.Build();
            gpu.SetItems(GpuTexts(), 0);
            gpu.SelectedIndexChanged += delegate { RefreshSummary(); };
            RebuildGpuList();

            Label hint = AddText(c, "提示：8K 输出会占用大量内存与磁盘，建议先用 10 秒片段试跑。", 20, 262, T.Faint, 8f, false);
            hint.AutoSize = false;
            hint.Size = new Size(580, 24);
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

            Label cl = AddText(c, "质量 CRF", 216, 124, T.Muted, 8.5f, false);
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
            Card c = NewCard(648, 268, 392, 192, "开始处理");
            summary = AddText(c, "", 20, 44, T.Muted, 8.2f, false);
            summary.AutoSize = false;
            summary.Size = new Size(352, 66);

            start = new Btn();
            start.Text = "开始超分";
            start.Primary = true;
            start.Parent = c;
            start.SetBounds(20, 118, 220, 44);
            start.Click += delegate { StartJob(false); };

            Btn q = new Btn();
            q.Text = "加入队列";
            q.Parent = c;
            q.SetBounds(252, 118, 120, 44);
            q.Click += delegate { StartJob(true); };
        }

        public void LoadVideo(string path)
        {
            inPath.Text = path;
            current = MediaInfo.Probe(path);
            info.Text = current.Summary;
            info.ForeColor = current.Width > 0 ? T.Muted : T.Err;
            string dir = Prefs.OutputDir;
            string name = Path.GetFileNameWithoutExtension(path);
            outDir.Text = dir;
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

        private void RefreshSummary()
        {
            if (summary == null) return;
            string src = current != null && current.Width > 0
                ? current.Width + "×" + current.Height + " · " + current.Fps.ToString("0.##") + " fps"
                : "尚未选择源视频";
            string tgt = TargetText();
            summary.Text = "源：" + src + "\r\n目标：" + tgt + "\r\n模型：" + ModelNames[Math.Max(0, Math.Min(model.SelectedIndex, 2))] + " ＋ Lanczos 对齐";
        }

        private string TargetText()
        {
            if (current == null || current.Width <= 0) return "—";
            int h = Heights[target.SelectedIndex];
            if (h == -1)
            {
                int w2, h2;
                if (int.TryParse(customW.Text, out w2) && int.TryParse(customH.Text, out h2) && w2 > 1 && h2 > 1)
                    return w2 + "×" + h2;
                return "自定义（未填写）";
            }
            if (h == 0) return (current.Width * 2) + "×" + (current.Height * 2);
            int w = (int)Math.Round(h * (double)current.Width / current.Height);
            return w + "×" + h;
        }

        private void StartJob(bool queueOnly)
        {
            if (current == null || !File.Exists(inPath.Text))
            {
                SayError("请先选择一个视频文件");
                return;
            }
            if (!Engines.I.HasEsrgan) { SayError("缺少 Real-ESRGAN 引擎，请到设置页检查"); return; }
            if (!Engines.I.HasFfmpeg) { SayError("缺少 FFmpeg，请到设置页检查"); return; }

            JobOptions o = new JobOptions();
            o.InputPath = inPath.Text;
            string dir = outDir.Text;
            if (string.IsNullOrEmpty(dir)) dir = Prefs.OutputDir;
            try { Directory.CreateDirectory(dir); } catch { }
            o.OutputPath = Path.Combine(dir, Path.GetFileNameWithoutExtension(inPath.Text) + "_" + TargetTag() + "_ONRIFE.mp4");

            int h = Heights[target.SelectedIndex];
            if (h == -1)
            {
                int w2, h2;
                if (!int.TryParse(customW.Text, out w2) || !int.TryParse(customH.Text, out h2) || w2 < 16 || h2 < 16)
                {
                    SayError("请输入有效的自定义宽高");
                    return;
                }
                o.TargetWidth = Even(w2);
                o.TargetHeight = Even(h2);
            }
            else if (h == 0)
            {
                o.TargetWidth = Even(current.Width * 2);
                o.TargetHeight = Even(current.Height * 2);
            }
            else
            {
                o.TargetHeight = h;
                o.TargetWidth = Even((int)Math.Round(h * (double)current.Width / current.Height));
            }

            o.EsrganModel = ModelNames[Math.Max(0, Math.Min(model.SelectedIndex, 2))];
            o.TileSize = tile.SelectedIndex == 0 ? 0 : (tile.SelectedIndex == 1 ? 128 : (tile.SelectedIndex == 2 ? 256 : 512));
            o.GpuId = GpuValue();
            o.Encoder = enc.SelectedText;
            o.Crf = crf.Value;
            o.KeepAudio = audio.Checked;
            o.Preset = "medium";

            Prefs.OutputDir = dir;
            Prefs.Encoder = o.Encoder;
            Prefs.Crf = o.Crf;
            Prefs.KeepAudio = o.KeepAudio;
            Prefs.Gpu = o.GpuId;
            Prefs.Tile = o.TileSize;
            Prefs.VideoModel = o.EsrganModel;
            Prefs.Save();

            Job job = JobManager.Create(JobKind.VideoSr, o, Path.GetFileName(inPath.Text) + " → " + o.TargetWidth + "×" + o.TargetHeight);
            JobManager.Enqueue(job);
            Say("已加入队列：" + Path.GetFileName(o.OutputPath));
            if (!queueOnly) Say("任务开始 · 进度见「任务队列」");
        }

        private string TargetTag()
        {
            int h = Heights[target.SelectedIndex];
            if (h == -1) return "custom";
            if (h == 0) return "2x";
            return (h == 4320 ? "8K" : (h == 2160 ? "4K" : h + "p"));
        }

        private static int Even(int v) { return v % 2 == 0 ? v : v + 1; }

        private List<string> GpuTexts()
        {
            List<string> list = new List<string>();
            for (int i = 0; i < gpuOpts.Count; i++) list.Add(gpuOpts[i].Text);
            return list;
        }

        private void RebuildGpuList()
        {
            if (gpu == null) return;
            string cur = Prefs.Gpu;
            if (gpu.SelectedIndex >= 0 && gpu.SelectedIndex < gpuOpts.Count) cur = gpuOpts[gpu.SelectedIndex].Value;
            gpuOpts = GpuOptions.Build();
            int idx = 0;
            for (int i = 0; i < gpuOpts.Count; i++) if (gpuOpts[i].Value == cur) { idx = i; break; }
            gpu.SetItems(GpuTexts(), idx);
        }

        private string GpuValue()
        {
            if (gpu.SelectedIndex >= 0 && gpu.SelectedIndex < gpuOpts.Count) return gpuOpts[gpu.SelectedIndex].Value;
            return "auto";
        }

        private static int ModelIndex(string name)
        {
            for (int i = 0; i < ModelNames.Length; i++) if (ModelNames[i] == name) return i;
            return 0;
        }

        protected override void OnEnginesChanged()
        {
            RebuildGpuList();
            if (enc != null)
            {
                List<string> encs = Engines.I.AvailableEncoders();
                string cur = enc.SelectedText;
                enc.SetItems(encs, Math.Max(0, encs.IndexOf(cur)));
            }
        }
    }
}
