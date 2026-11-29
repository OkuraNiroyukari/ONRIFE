using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

namespace OnRife
{
    internal class HeroCard : Control
    {
        public HeroCard()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = T.Card;
        }

        public static void Glow(Graphics g, Rectangle r, Color c)
        {
            using (GraphicsPath p = new GraphicsPath())
            {
                p.AddEllipse(r);
                using (PathGradientBrush b = new PathGradientBrush(p))
                {
                    b.CenterColor = Color.FromArgb(110, c);
                    b.SurroundColors = new Color[] { Color.FromArgb(0, c) };
                    g.FillPath(b, p);
                }
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath p = T.RRect(r, 20))
            using (LinearGradientBrush br = new LinearGradientBrush(new Rectangle(0, 0, Width, Height),
                T.HeroA, T.HeroB, 25f))
            {
                g.FillPath(br, p);
            }
            using (GraphicsPath p = T.RRect(r, 20)) g.SetClip(p);
            Glow(g, new Rectangle(Width - 320, -120, 420, 420), T.Accent);
            Glow(g, new Rectangle(Width - 520, 60, 300, 300), T.Accent2);
            g.ResetClip();
            T.StrokeRound(g, r, 20, T.Alpha(T.Accent, 55));

            Image logo = Art.Logo;
            Rectangle lr = new Rectangle(30, 52, 104, 104);
            if (logo != null)
            {
                using (GraphicsPath p = T.RRect(lr, 26)) g.SetClip(p);
                g.DrawImage(logo, lr);
                g.ResetClip();
                T.StrokeRound(g, lr, 26, T.Alpha(T.Tint, 40));
            }
            else
            {
                T.FillGrad(g, lr, 26, T.Accent, T.Accent2, 45f);
            }

            TextRenderer.DrawText(g, "ONRIFE", T.UIB(30f), new Rectangle(154, 42, 420, 52), T.Text,
                TextFormatFlags.NoPrefix | TextFormatFlags.Left);
            TextRenderer.DrawText(g, "超分辨率 × AI 补帧 · 本地 Vulkan 推理工作站", T.UI(10f),
                new Rectangle(157, 94, 460, 26), T.Blend(T.Muted, T.Text, 0.3f), TextFormatFlags.NoPrefix);

            string[] chips = new string[] { "8K UHD", "240 FPS", "离线 Vulkan", "waifu2x 在线" };
            int x = 157;
            int y = 132;
            for (int i = 0; i < chips.Length; i++)
            {
                int w = 18 + chips[i].Length * 8;
                if (i == 3) w = 96;
                Rectangle cr = new Rectangle(x, y, w, 26);
                T.FillRound(g, cr, 13, T.Alpha(i == 3 ? T.Accent2 : T.Accent, 30));
                T.StrokeRound(g, cr, 13, T.Alpha(i == 3 ? T.Accent2 : T.Accent, 90));
                TextRenderer.DrawText(g, chips[i], T.UI(8f), cr, i == 3 ? T.Accent2 : T.Accent,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                x += w + 8;
            }

            TextRenderer.DrawText(g, "引擎：" + EngineLine(), T.UI(7.5f), new Rectangle(157, 172, 420, 20), T.Faint, TextFormatFlags.NoPrefix);
        }

        private static string EngineLine()
        {
            Engines e = Engines.I;
            List<string> parts = new List<string>();
            if (e.HasRife) parts.Add("RIFE 4.6");
            if (e.HasEsrgan) parts.Add("Real-ESRGAN");
            if (e.HasWaifu2x) parts.Add("waifu2x");
            if (e.HasFfmpeg) parts.Add("FFmpeg");
            if (parts.Count == 0) return "未检测到引擎，请到设置页检查";
            return string.Join(" · ", parts.ToArray());
        }
    }

    internal class ActionCard : Control
    {
        public string Glyph = "\uE714";
        public string TitleText = "";
        public string Desc = "";
        public string Meta = "";
        public Color Accent = T.Accent;
        private bool _hover;

        public ActionCard()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = T.Card;
            Cursor = Cursors.Hand;
            Size = new Size(328, 152);
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (_hover) g.TranslateTransform(0, -3);
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 2);
            T.FillRound(g, r, 16, _hover ? T.Blend(T.Card, T.Tint, 0.035f) : T.Card);
            T.StrokeRound(g, r, 16, _hover ? T.Alpha(Accent, 140) : T.Border);
            if (_hover) HeroCard.Glow(g, new Rectangle(Width - 120, -50, 160, 160), Accent);

            Rectangle ic = new Rectangle(20, 20, 42, 42);
            T.FillRound(g, ic, 12, T.Alpha(Accent, 34));
            using (Font gf = new Font("Segoe MDL2 Assets", 13f))
            {
                TextRenderer.DrawText(g, Glyph, gf, ic, Accent, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }
            TextRenderer.DrawText(g, TitleText, T.UIB(11f), new Rectangle(20, 72, Width - 40, 24), T.Text, TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, Desc, T.UI(8f), new Rectangle(20, 96, Width - 30, 20), T.Muted, TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
            TextRenderer.DrawText(g, "打开  \u2192", T.UI(8f), new Rectangle(Width - 80, Height - 30, 62, 20),
                _hover ? Accent : T.Faint, TextFormatFlags.Right);
        }
    }

    internal class RecentCard : Control
    {
        public RecentCard()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = T.Card;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            T.FillRound(g, r, 16, BackColor);
            T.StrokeRound(g, r, 16, T.Border);
            TextRenderer.DrawText(g, "最近任务", T.UIB(10.5f), new Rectangle(20, 14, 160, 24), T.Text, TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, "队列在「任务队列」页实时刷新", T.UI(8f), new Rectangle(Width - 300, 16, 280, 20), T.Faint, TextFormatFlags.Right);

            List<Job> jobs = new List<Job>();
            for (int i = JobManager.Jobs.Count - 1; i >= 0 && jobs.Count < 4; i--)
            {
                jobs.Add(JobManager.Jobs[i]);
            }
            if (jobs.Count == 0)
            {
                TextRenderer.DrawText(g, "最近没有执行过的任务", T.UI(9f),
                    new Rectangle(20, 70, Width - 40, 30), T.Faint, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                return;
            }
            int y = 50;
            for (int i = 0; i < jobs.Count; i++)
            {
                Job j = jobs[i];
                Rectangle row = new Rectangle(14, y, Width - 28, 44);
                T.FillRound(g, row, 10, i % 2 == 0 ? T.Alpha(T.Text, 4) : Color.Transparent);
                Color dot = j.StateColor;
                using (SolidBrush b = new SolidBrush(dot)) g.FillEllipse(b, 26, y + 20, 7, 7);
                TextRenderer.DrawText(g, j.KindText + "  ·  " + Path.GetFileName(j.Input), T.UI(8.8f),
                    new Rectangle(42, y + 6, Width - 260, 18), T.Text, TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
                TextRenderer.DrawText(g, j.Stage + " · " + j.Progress + "%", T.UI(7.5f),
                    new Rectangle(42, y + 24, Width - 260, 16), T.Faint, TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
                TextRenderer.DrawText(g, j.StateText, T.UI(8f), new Rectangle(Width - 130, y + 13, 100, 20), dot, TextFormatFlags.Right);
                y += 48;
            }
        }
    }

    internal class HomePage : PageBase
    {
        public event EventHandler<PageEventArgs> OpenPage;
        public event EventHandler<FilesEventArgs> FilesDropped;

        private RecentCard recent;

        private ActionCard[] cards;
        private EventHandler _changedHandler;

        public HomePage()
            : base("欢迎使用 ONRIFE", "", 700)
        {
            AutoScroll = false;
            Canvas.AllowDrop = true;
            Canvas.DragEnter += delegate(object s, DragEventArgs e)
            {
                if (e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect = DragDropEffects.Copy;
            };
            Canvas.DragDrop += delegate(object s, DragEventArgs e)
            {
                string[] files = e.Data.GetData(DataFormats.FileDrop) as string[];
                if (files != null && files.Length > 0 && FilesDropped != null) FilesDropped(this, new FilesEventArgs(files));
            };

            cards = new ActionCard[3];
            for (int i = 0; i < 3; i++)
            {
                ActionCard c = new ActionCard();
                c.Parent = Canvas;
                c.SetBounds(i * 356, 34, 328, 152);
                cards[i] = c;
                int idx = i;
                c.Click += delegate(object s, EventArgs e)
                {
                    if (OpenPage != null) OpenPage(this, new PageEventArgs(idx + 1));
                };
            }
            cards[0].Glyph = "\uE714";
            cards[0].TitleText = "视频超分";
            cards[0].Desc = "Real-ESRGAN · 最高 8K UHD";
            cards[0].Meta = "帧序列 → 4× 超分 → Lanczos 精准对齐";
            cards[0].Accent = T.Accent;

            cards[1].Glyph = "\uE916";
            cards[1].TitleText = "视频补帧";
            cards[1].Desc = "RIFE v4.6 · 最高 240 FPS";
            cards[1].Meta = "2× 递进补帧，可开 UHD / TTA 模式";
            cards[1].Accent = T.Accent3;

            cards[2].Glyph = "\uEB9F";
            cards[2].TitleText = "图片超分";
            cards[2].Desc = "waifu2x / Real-ESRGAN · 最大 8K";
            cards[2].Meta = "支持在线 unlimited:waifu2x 桥接";
            cards[2].Accent = T.Accent2;

            recent = new RecentCard();
            recent.Parent = Canvas;
            recent.SetBounds(0, 206, 1040, 480);

            Label start = AddText(Canvas, "开始今天的任务吧！", 0, 0, T.Text, 11f, true);

            ApplyLayout(1040);

            _changedHandler = delegate
            {
                try
                {
                    if (IsHandleCreated && !IsDisposed)
                    {
                        BeginInvoke(new Action(delegate { if (recent != null) recent.Invalidate(); }));
                    }
                }
                catch { }
            };
            JobManager.Changed += _changedHandler;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _changedHandler != null) JobManager.Changed -= _changedHandler;
            base.Dispose(disposing);
        }

        protected override void OnContentResize(int width)
        {
            ApplyLayout(width);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (Canvas != null)
            {
                ApplyLayout(Canvas.Width);
            }
        }

        private void ApplyLayout(int w)
        {
            if (w < 320) w = 320;

            if (cards != null)
            {
                int gap = 16;
                int cw = (w - 10 - gap * 2) / 3;
                for (int i = 0; i < cards.Length; i++)
                {
                    if (cards[i] != null) cards[i].SetBounds(i * (cw + gap), 34, cw, 152);
                }
            }
            if (recent != null) recent.Width = w;
        }

        public void RefreshStatus()
        {
            if (recent != null) recent.Invalidate();
        }

        private void Browse()
        {
            using (OpenFileDialog dlg = new OpenFileDialog())
            {
                dlg.Title = "选择视频或图片";
                dlg.Filter = "媒体文件|*.mp4;*.mkv;*.mov;*.avi;*.webm;*.flv;*.png;*.jpg;*.jpeg;*.webp;*.bmp|视频|*.mp4;*.mkv;*.mov;*.avi;*.webm;*.flv|图片|*.png;*.jpg;*.jpeg;*.webp;*.bmp";
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    if (FilesDropped != null) FilesDropped(this, new FilesEventArgs(new string[] { dlg.FileName }));
                }
            }
        }
    }
}
