using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace OnRife
{
    internal class TitleBtn : Control
    {
        public string Glyph = "\uE921";
        public bool Close = false;
        private bool _hover;

        public TitleBtn()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            Size = new Size(44, 32);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (_hover)
            {
                T.FillRound(g, new Rectangle(0, 0, Width - 1, Height - 1), 8, Close ? Color.FromArgb(220, 70, 84) : T.Hover(18));
            }
            using (Font f = new Font("Segoe MDL2 Assets", 9f))
            {
                TextRenderer.DrawText(g, Glyph, f, new Rectangle(0, 0, Width, Height), _hover ? (Close ? Color.White : T.Text) : T.Muted,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }
        }
    }

    internal class MainForm : Form
    {
        private Panel titleBar;
        private Panel sidebar;
        private Panel pageHost;
        private Panel statusBar;
        private Panel navHost;
        private Label statusLeft;
        private Label statusRight;

        private List<NavBtn> navs = new List<NavBtn>();

        private List<Control> pages = new List<Control>();
        private int current = -1;
        private string _autoImage = "";
        private bool _switchTheme;

        public MainForm(int startPage, bool demo, string autoImage, bool switchTheme)
        {
            Text = "ONRIFE";
            FormBorderStyle = FormBorderStyle.None;
            BackColor = T.Bg;
            AutoScaleMode = AutoScaleMode.None;
            MinimumSize = new Size(1024, 680);
            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            int winW = Math.Min(1320, wa.Width - 32);
            int winH = Math.Min(900, wa.Height - 32);
            StartPosition = FormStartPosition.Manual;
            Size = new Size(winW, winH);
            Location = new Point(wa.X + (wa.Width - winW) / 2, wa.Y + (wa.Height - winH) / 2);
            DoubleBuffered = true;
            KeyPreview = true;
            try
            {
                Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            }
            catch { }

            BuildTitle();
            BuildSidebar();
            BuildStatus();
            BuildPages();
            if (demo) JobManager.SeedDemo();
            _autoImage = autoImage;
            _switchTheme = switchTheme;
            ShowPage(startPage >= 0 && startPage < 6 ? startPage : 0);
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ClassStyle |= 0x20000;
                return cp;
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try
            {
                int pref = 2;
                Native.DwmSetWindowAttribute(Handle, 33, ref pref, 4);
            }
            catch { }
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            Engines.Reload();
            RefreshEngineStatus();
            GpuProbe.DetectAsync(delegate(List<GpuDevice> list)
            {
                try
                {
                    if (IsHandleCreated && !IsDisposed)
                    {
                        BeginInvoke(new Action(delegate
                        {
                            PageBase.RefreshAllEngines();
                            if (pages.Count > 5)
                            {
                                SettingsPage sp = pages[5] as SettingsPage;
                                if (sp != null) sp.Reload();
                            }
                        }));
                    }
                }
                catch { }
            });
            if (_switchTheme)
            {
                Timer tt = new Timer();
                tt.Interval = 1200;
                tt.Tick += delegate
                {
                    tt.Stop();
                    tt.Dispose();
                    ApplyTheme(Prefs.Theme == "dark" ? "light" : "dark");
                };
                tt.Start();
            }
            if (!string.IsNullOrEmpty(_autoImage))
            {
                ImageSrPage ip = pages[3] as ImageSrPage;
                if (ip != null)
                {
                    ip.LoadImage(_autoImage);
                    ip.StartJob();
                    ShowPage(4);
                }
            }

        }

        private void BuildTitle()
        {
            titleBar = new Panel();
            titleBar.BackColor = T.Side;
            Controls.Add(titleBar);
            titleBar.MouseDown += TitleDrag;
            titleBar.MouseDoubleClick += delegate(object s, MouseEventArgs e) { ToggleMax(); };
            titleBar.Paint += TitlePaint;

            TitleBtn min = new TitleBtn();
            min.Glyph = "\uE921";
            min.Parent = titleBar;
            min.Click += delegate(object s, EventArgs e) { WindowState = FormWindowState.Minimized; };

            TitleBtn max = new TitleBtn();
            max.Glyph = "\uE922";
            max.Parent = titleBar;
            max.Click += delegate(object s, EventArgs e) { ToggleMax(); };

            TitleBtn close = new TitleBtn();
            close.Glyph = "\uE8BB";
            close.Close = true;
            close.Parent = titleBar;
            close.Click += delegate(object s, EventArgs e) { Close(); };

            titleBar.Resize += delegate(object s, EventArgs e)
            {
                int y = (titleBar.Height - 32) / 2;
                close.Location = new Point(titleBar.Width - 52, y);
                max.Location = new Point(titleBar.Width - 98, y);
                min.Location = new Point(titleBar.Width - 144, y);
            };
        }

        private void TitlePaint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Image logo = Art.Logo;
            if (logo != null)
            {
                g.DrawImage(logo, new Rectangle(20, 11, 30, 30));
            }
            TextRenderer.DrawText(g, "ONRIFE", T.UIB(12.5f), new Rectangle(60, 0, 120, 52), T.Text,
                TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            using (Font f = new Font("Segoe UI", 7f))
            {
                Rectangle badge = new Rectangle(148, 19, 40, 17);
                T.FillRound(g, badge, 8, T.Alpha(T.Accent, 40));
                TextRenderer.DrawText(g, "v1.0", f, badge, T.Accent, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }
            using (Pen p = new Pen(T.Alpha(T.Border, 160)))
            {
                g.DrawLine(p, 0, titleBar.Height - 1, titleBar.Width, titleBar.Height - 1);
            }
        }

        private void TitleDrag(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                Native.ReleaseCapture();
                Native.SendMessage(Handle, 0xA1, (IntPtr)0x2, IntPtr.Zero);
            }
        }

        private void ToggleMax()
        {
            WindowState = WindowState == FormWindowState.Maximized ? FormWindowState.Normal : FormWindowState.Maximized;
        }

        private void BuildSidebar()
        {
            sidebar = new Panel();
            sidebar.BackColor = T.Side;
            Controls.Add(sidebar);
            sidebar.Paint += delegate(object s, PaintEventArgs e)
            {
                using (Pen p = new Pen(T.Alpha(T.Border, 150)))
                {
                    e.Graphics.DrawLine(p, sidebar.Width - 1, 0, sidebar.Width - 1, sidebar.Height);
                }
            };

            navHost = new Panel();
            navHost.BackColor = T.Side;
            navHost.Parent = sidebar;

            string[][] items = new string[][]
            {
                new string[] { "首页", "\uE80F" },
                new string[] { "视频超分", "\uE714" },
                new string[] { "视频补帧", "\uE916" },
                new string[] { "图片超分", "\uEB9F" },
                new string[] { "任务队列", "\uE81C" },
                new string[] { "设置", "\uE713" }
            };
            for (int i = 0; i < items.Length; i++)
            {
                NavBtn b = new NavBtn(items[i][0], items[i][1], 184);
                b.Parent = navHost;
                int idx = i;
                b.Click += delegate(object s, EventArgs e) { ShowPage(idx); };
                navs.Add(b);
            }

            sidebar.Resize += delegate(object s, EventArgs e)
            {
                navHost.SetBounds(14, 22, 184, 6 * 50);
                for (int i = 0; i < navs.Count; i++)
                {
                    navs[i].SetBounds(0, i * 50, 184, 44);
                }
            };
        }

        private void BuildStatus()
        {
            statusBar = new Panel();
            statusBar.BackColor = T.Side;
            Controls.Add(statusBar);
            statusBar.Paint += delegate(object s, PaintEventArgs e)
            {
                using (Pen p = new Pen(T.Alpha(T.Border, 170)))
                {
                    e.Graphics.DrawLine(p, 0, 0, statusBar.Width, 0);
                }
            };

            statusLeft = new Label();
            statusLeft.AutoSize = false;
            statusLeft.BackColor = T.Side;
            statusLeft.ForeColor = T.Muted;
            statusLeft.Font = T.UI(7.5f);
            statusLeft.TextAlign = ContentAlignment.MiddleLeft;
            statusLeft.Parent = statusBar;

            statusRight = new Label();
            statusRight.AutoSize = false;
            statusRight.BackColor = T.Side;
            statusRight.ForeColor = T.Faint;
            statusRight.Font = T.UI(7.5f);
            statusRight.TextAlign = ContentAlignment.MiddleRight;
            statusRight.Parent = statusBar;
        }

        private void BuildPages()
        {
            pageHost = new BufferedPanel();
            pageHost.BackColor = T.Bg;
            Controls.Add(pageHost);

            HomePage home = new HomePage();
            home.OpenPage += delegate(object s, PageEventArgs e) { ShowPage(e.Index); };
            home.FilesDropped += delegate(object s, FilesEventArgs e) { HandleDropped(e.Files); };
            pages.Add(home);

            VideoSrPage vsr = new VideoSrPage();
            vsr.Toast += Toast;
            pages.Add(vsr);

            FrameInterpPage fi = new FrameInterpPage();
            fi.Toast += Toast;
            pages.Add(fi);

            ImageSrPage img = new ImageSrPage();
            img.Toast += Toast;
            pages.Add(img);

            QueuePage queue = new QueuePage();
            pages.Add(queue);

            SettingsPage settings = new SettingsPage();
            settings.EnginesChanged += delegate(object s, EventArgs e) { RefreshEngineStatus(); };
            settings.ThemeChanged += delegate(string th) { ApplyTheme(th); };
            pages.Add(settings);

            for (int i = 0; i < pages.Count; i++)
            {
                Control c = pages[i];
                c.Dock = DockStyle.Fill;
                c.Visible = false;
                pageHost.Controls.Add(c);
            }
        }

        private void HandleDropped(string[] files)
        {
            if (files == null || files.Length == 0) return;
            string f = files[0];
            string ext = Path.GetExtension(f).ToLowerInvariant();
            bool image = ext == ".png" || ext == ".jpg" || ext == ".jpeg" || ext == ".webp" || ext == ".bmp";
            if (image)
            {
                ImageSrPage p = pages[3] as ImageSrPage;
                if (p != null) p.LoadImage(f);
                ShowPage(3);
            }
            else
            {
                VideoSrPage p = pages[1] as VideoSrPage;
                if (p != null) p.LoadVideo(f);
                ShowPage(1);
            }
        }

        public void ApplyTheme(string theme)
        {
            int page = current;
            Prefs.Theme = theme == "dark" ? "dark" : "light";
            Prefs.Save();
            T.Apply(Prefs.Theme != "dark");
            RebuildShell(page);
        }

        private void RebuildShell(int page)
        {
            SuspendLayout();
            Control[] old = new Control[Controls.Count];
            Controls.CopyTo(old, 0);
            Controls.Clear();
            for (int i = 0; i < old.Length; i++)
            {
                try { old[i].Dispose(); } catch { }
            }
            navs.Clear();

            pages.Clear();
            current = -1;
            BuildTitle();
            BuildSidebar();
            BuildStatus();
            BuildPages();
            OnResize(EventArgs.Empty);
            ShowPage(page >= 0 ? page : 0);
            RefreshEngineStatus();
            ResumeLayout(true);
            Invalidate(true);
        }

        public void ShowPage(int index)
        {
            if (index < 0 || index >= pages.Count) return;
            current = index;
            pageHost.SuspendLayout();
            for (int i = 0; i < pages.Count; i++)
            {
                if (i != index)
                {
                    pages[i].Visible = false;
                }
            }
            pages[index].Visible = true;
            pageHost.ResumeLayout();
            pageHost.Invalidate(true);
            pageHost.Update();
            pages[index].Invalidate(true);
            Control p = pages[index];
            p.BringToFront();
            PageBase pb = p as PageBase;
            if (pb != null) pb.PlayEntrance();
            QueuePage qp = p as QueuePage;
            if (qp != null) qp.RefreshNow();
            for (int i = 0; i < navs.Count; i++) navs[i].Active = (i == index);
            for (int i = 0; i < navs.Count; i++) navs[i].Invalidate();
        }

        public void Toast(string message, bool error)
        {
            statusLeft.Text = "  " + message;
            statusLeft.ForeColor = error ? T.Err : T.Muted;
            Timer t = new Timer();
            t.Interval = 6000;
            t.Tick += delegate(object s, EventArgs e)
            {
                t.Stop();
                t.Dispose();
                    statusLeft.ForeColor = T.Muted;
            };
            t.Start();
        }

        private string EngineSummary()
        {
            Engines e = Engines.I;
            int ok = 0;
            if (e.HasFfmpeg) ok++;
            if (e.HasRife) ok++;
            if (e.HasEsrgan) ok++;
            if (e.HasWaifu2x) ok++;
            if (ok == 4) return "  全部引擎就绪  ·  可离线处理 8K / 240fps";
            return "  引擎 " + ok + "/4 就绪  ·  请到「设置」检查";
        }

        private void RefreshEngineStatus()
        {
            Engines e = Engines.I;
            bool[] st = new bool[] { e.HasFfmpeg, e.HasRife, e.HasEsrgan, e.HasWaifu2x };
            string gpu = e.GpuNames;
            if (gpu.Length > 26) gpu = gpu.Substring(0, 25) + "…";
            PageBase.RefreshAllEngines();
            SettingsPage sp = pages[5] as SettingsPage;
            if (sp != null) sp.Reload();
            if (current == 0) { HomePage hp = pages[0] as HomePage; if (hp != null) hp.RefreshStatus(); }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (titleBar == null) return;
            titleBar.SetBounds(0, 0, ClientSize.Width, 52);
            statusBar.SetBounds(0, ClientSize.Height - 34, ClientSize.Width, 34);
            sidebar.SetBounds(0, 52, 212, ClientSize.Height - 86);
            pageHost.SetBounds(212, 52, ClientSize.Width - 212, ClientSize.Height - 86);
            statusLeft.SetBounds(14, 0, ClientSize.Width - 240, 34);
            statusRight.Visible = false;

            if (WindowState == FormWindowState.Maximized)
            {
                Region = null;
            }
            else
            {
                using (GraphicsPath gp = T.RRect(new Rectangle(0, 0, ClientSize.Width, ClientSize.Height), 14))
                {
                    Region = new Region(gp);
                }
            }
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x84)
            {
                base.WndProc(ref m);
                if ((int)m.Result == 1 && WindowState == FormWindowState.Normal)
                {
                    int lp = m.LParam.ToInt32();
                    Point p = PointToClient(new Point((short)(lp & 0xFFFF), (short)((lp >> 16) & 0xFFFF)));
                    int b = 6;
                    bool l = p.X <= b, r = p.X >= Width - b, t = p.Y <= b, bo = p.Y >= Height - b;
                    if (l && t) m.Result = (IntPtr)13;
                    else if (r && t) m.Result = (IntPtr)14;
                    else if (l && bo) m.Result = (IntPtr)16;
                    else if (r && bo) m.Result = (IntPtr)17;
                    else if (l) m.Result = (IntPtr)10;
                    else if (r) m.Result = (IntPtr)11;
                    else if (t) m.Result = (IntPtr)12;
                    else if (bo) m.Result = (IntPtr)15;
                }
                return;
            }
            if (m.Msg == 0x24)
            {
                Rectangle wa = Screen.FromHandle(Handle).WorkingArea;
                MINMAXINFO mmi = (MINMAXINFO)Marshal.PtrToStructure(m.LParam, typeof(MINMAXINFO));
                mmi.ptMaxPosition = new POINT(wa.Left, wa.Top);
                mmi.ptMaxSize = new POINT(wa.Width, wa.Height);
                Marshal.StructureToPtr(mmi, m.LParam, true);
                m.Result = IntPtr.Zero;
                return;
            }
            base.WndProc(ref m);
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT { public int X; public int Y; public POINT(int x, int y) { X = x; Y = y; } }

        [StructLayout(LayoutKind.Sequential)]
        private struct MINMAXINFO
        {
            public POINT ptReserved;
            public POINT ptMaxSize;
            public POINT ptMaxPosition;
            public POINT ptMinTrackSize;
            public POINT ptMaxTrackSize;
        }
    }

    internal class PageEventArgs : EventArgs
    {
        public int Index;
        public PageEventArgs(int index) { Index = index; }
    }

    internal static class Art
    {
        private static Image _logo;
        public static Image Logo
        {
            get
            {
                if (_logo != null) return _logo;
                try
                {
                    string p = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "assets", "icon.png");
                    if (File.Exists(p))
                    {
                        using (FileStream fs = new FileStream(p, FileMode.Open, FileAccess.Read))
                        using (Image raw = Image.FromStream(fs))
                        {
                            _logo = new Bitmap(raw);
                        }
                    }
                }
                catch { }
                return _logo;
            }
        }

        public static Image LoadUnlocked(string path)
        {
            try
            {
                using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read))
                using (Image raw = Image.FromStream(fs))
                {
                    return new Bitmap(raw);
                }
            }
            catch { return null; }
        }

        public static void RoundedRegion(Control c, int radius)
        {
            using (GraphicsPath p = T.RRect(new Rectangle(0, 0, c.Width, c.Height), radius))
            {
                c.Region = new Region(p);
            }
        }
    }
}
