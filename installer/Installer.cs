using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace OnRifeSetup
{
    internal static class C
    {
        public static readonly Color Bg = Color.FromArgb(244, 246, 251);
        public static readonly Color Card = Color.White;
        public static readonly Color Border = Color.FromArgb(219, 226, 238);
        public static readonly Color Text = Color.FromArgb(24, 32, 52);
        public static readonly Color Muted = Color.FromArgb(102, 113, 136);
        public static readonly Color Faint = Color.FromArgb(146, 156, 176);
        public static readonly Color Blue = Color.FromArgb(37, 99, 235);
        public static readonly Color Blue2 = Color.FromArgb(59, 130, 246);
        public static readonly Color Field = Color.FromArgb(249, 251, 254);
        public static readonly Color Ok = Color.FromArgb(22, 163, 74);

        public static Font UI(float s) { return new Font("Microsoft YaHei UI", s, FontStyle.Regular, GraphicsUnit.Point); }
        public static Font UIB(float s) { return new Font("Microsoft YaHei UI", s, FontStyle.Bold, GraphicsUnit.Point); }

        public static GraphicsPath Round(Rectangle r, int radius)
        {
            GraphicsPath p = new GraphicsPath();
            if (radius <= 0) { p.AddRectangle(r); return p; }
            int d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static void Fill(Graphics g, Rectangle r, int radius, Color c)
        {
            using (GraphicsPath p = Round(r, radius))
            using (SolidBrush b = new SolidBrush(c)) g.FillPath(b, p);
        }

        public static void Stroke(Graphics g, Rectangle r, int radius, Color c)
        {
            using (GraphicsPath p = Round(r, radius))
            using (Pen pen = new Pen(c)) g.DrawPath(pen, p);
        }

        public static void Grad(Graphics g, Rectangle r, int radius, Color a, Color b)
        {
            using (GraphicsPath p = Round(r, radius))
            using (LinearGradientBrush br = new LinearGradientBrush(new Rectangle(r.X - 1, r.Y - 1, r.Width + 2, r.Height + 2), a, b, 0f))
                g.FillPath(br, p);
        }
    }

    internal class RoundPanel : Panel
    {
        public int Radius = 12;
        public Color FillColor = C.Card;
        public Color BorderColor = C.Border;

        public RoundPanel()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Color.Transparent;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            C.Fill(e.Graphics, r, Radius, FillColor);
            C.Stroke(e.Graphics, r, Radius, BorderColor);
            base.OnPaint(e);
        }
    }

    internal class TitleButton : Control
    {
        public bool Close;
        private bool _hover;

        public TitleButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            Size = new Size(34, 28);
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (_hover)
            {
                C.Fill(g, new Rectangle(0, 0, Width - 1, Height - 1), 6, Close ? Color.FromArgb(222, 70, 84) : Color.FromArgb(232, 237, 246));
            }
            Color fg = _hover && Close ? Color.White : C.Muted;
            using (Pen pen = new Pen(fg, 1.5f))
            {
                if (Close)
                {
                    g.DrawLine(pen, 12, 9, 22, 19);
                    g.DrawLine(pen, 22, 9, 12, 19);
                }
                else
                {
                    g.DrawLine(pen, 11, 15, 23, 15);
                }
            }
        }
    }

    internal class BlueButton : Control
    {
        public bool Primary = true;
        private bool _hover;
        private bool _down;

        public BlueButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            Font = C.UI(9.5f);
            Size = new Size(120, 42);
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { _down = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { _down = false; Invalidate(); base.OnMouseUp(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            if (!Enabled)
            {
                C.Fill(g, r, 8, Color.FromArgb(238, 242, 248));
                TextRenderer.DrawText(g, Text, Font, r, C.Faint, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                return;
            }
            if (Primary)
            {
                Color a = Color.FromArgb(37, 99, 235), b = Color.FromArgb(59, 130, 246);
                if (_hover) { a = Color.FromArgb(29, 78, 216); b = Color.FromArgb(37, 99, 235); }
                if (_down) { a = Color.FromArgb(30, 64, 175); b = Color.FromArgb(29, 78, 216); }
                C.Grad(g, r, 8, a, b);
                TextRenderer.DrawText(g, Text, Font, r, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }
            else
            {
                C.Fill(g, r, 8, _hover ? Color.FromArgb(238, 243, 251) : Color.FromArgb(245, 247, 251));
                C.Stroke(g, r, 8, C.Border);
                TextRenderer.DrawText(g, Text, Font, r, C.Text, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }
        }
    }

    internal class CheckBox2 : Control
    {
        public bool Checked = true;
        private bool _hover;

        public CheckBox2(string text)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            Text = text;
            BackColor = Color.Transparent;
            Font = C.UI(9f);
            Cursor = Cursors.Hand;
            Height = 26;
        }

        protected override void OnClick(EventArgs e)
        {
            Checked = !Checked;
            Invalidate();
            base.OnClick(e);
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle box = new Rectangle(1, (Height - 18) / 2, 18, 18);
            if (Checked)
            {
                C.Fill(g, box, 4, C.Blue);
                using (Pen pen = new Pen(Color.White, 2f))
                {
                    pen.StartCap = LineCap.Round;
                    pen.EndCap = LineCap.Round;
                    g.DrawLines(pen, new Point[] {
                        new Point(box.X + 4, box.Y + 9),
                        new Point(box.X + 7, box.Y + 12),
                        new Point(box.X + 13, box.Y + 5)
                    });
                }
            }
            else
            {
                C.Fill(g, box, 4, Color.White);
                C.Stroke(g, box, 4, _hover ? Color.FromArgb(160, 176, 200) : Color.FromArgb(196, 208, 226));
            }
            TextRenderer.DrawText(g, Text, Font, new Rectangle(30, 0, Width - 32, Height), C.Text,
                TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
    }

    internal class PathField : Control
    {
        public TextBox Box;
        private bool _focus;

        public PathField()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Height = 40;
            Box = new TextBox();
            Box.Parent = this;
            Box.BorderStyle = BorderStyle.None;
            Box.BackColor = C.Field;
            Box.ForeColor = C.Text;
            Box.Font = C.UI(9.5f);
            Box.Location = new Point(12, 11);
            Box.Width = Width - 24;
            Box.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top;
            Box.GotFocus += delegate { _focus = true; Invalidate(); };
            Box.LostFocus += delegate { _focus = false; Invalidate(); };
        }

        public override string Text
        {
            get { return Box.Text; }
            set { Box.Text = value; }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (Box != null) Box.Width = Width - 24;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            C.Fill(e.Graphics, r, 8, C.Field);
            C.Stroke(e.Graphics, r, 8, _focus ? C.Blue : C.Border);
        }
    }

    internal class Bar : Control
    {
        private int _v;
        public int Value
        {
            get { return _v; }
            set { _v = Math.Max(0, Math.Min(100, value)); Invalidate(); }
        }

        public Bar()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Height = 10;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle track = new Rectangle(0, 1, Width, 8);
            C.Fill(g, track, 4, Color.FromArgb(230, 236, 246));
            int w = (int)(Width * (_v / 100.0));
            if (w > 2)
            {
                using (LinearGradientBrush br = new LinearGradientBrush(new Rectangle(0, 0, Math.Max(2, Width), 1), C.Blue, C.Blue2, 0f))
                using (GraphicsPath p = C.Round(new Rectangle(0, 1, w, 8), 4))
                    g.FillPath(br, p);
            }
        }
    }

    internal class Payload
    {
        public const string Magic = "ONRFZIP1";

        public static void GetBounds(out long offset, out long length)
        {
            offset = 0;
            length = 0;
            using (FileStream fs = new FileStream(Application.ExecutablePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            {
                if (fs.Length < 24) throw new Exception("安装包不完整：缺少数据段。");
                fs.Seek(-24, SeekOrigin.End);
                byte[] buf = new byte[24];
                fs.Read(buf, 0, 24);
                string magic = Encoding.ASCII.GetString(buf, 16, 8);
                if (magic != Magic) throw new Exception("安装包损坏：数据段标记错误。");
                offset = BitConverter.ToInt64(buf, 0);
                length = BitConverter.ToInt64(buf, 8);
                if (offset <= 0 || length <= 0 || offset + length > fs.Length) throw new Exception("安装包损坏：数据段长度异常。");
            }
        }

        public static long TotalBytes()
        {
            long o, l;
            GetBounds(out o, out l);
            return l;
        }

        public static ZipArchive Open()
        {
            long o, l;
            GetBounds(out o, out l);
            FileStream fs = new FileStream(Application.ExecutablePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            SubStream sub = new SubStream(fs, o, l);
            return new ZipArchive(sub, ZipArchiveMode.Read, false, Encoding.UTF8);
        }
    }

    internal class SubStream : Stream
    {
        private readonly Stream _base;
        private readonly long _offset;
        private readonly long _length;
        private long _pos;

        public SubStream(Stream b, long off, long len)
        {
            _base = b;
            _offset = off;
            _length = len;
        }

        public override bool CanRead { get { return true; } }
        public override bool CanSeek { get { return true; } }
        public override bool CanWrite { get { return false; } }
        public override long Length { get { return _length; } }
        public override long Position
        {
            get { return _pos; }
            set { _pos = Math.Max(0, Math.Min(_length, value)); }
        }
        public override void Flush() { }
        public override int Read(byte[] buffer, int offset, int count)
        {
            long left = _length - _pos;
            if (left <= 0) return 0;
            if (count > left) count = (int)left;
            _base.Position = _offset + _pos;
            int n = _base.Read(buffer, offset, count);
            _pos += n;
            return n;
        }
        public override long Seek(long offset, SeekOrigin origin)
        {
            long p = _pos;
            if (origin == SeekOrigin.Begin) p = offset;
            else if (origin == SeekOrigin.Current) p += offset;
            else if (origin == SeekOrigin.End) p = _length + offset;
            _pos = Math.Max(0, Math.Min(_length, p));
            return _pos;
        }
        public override void SetLength(long value) { throw new NotSupportedException(); }
        public override void Write(byte[] buffer, int offset, int count) { throw new NotSupportedException(); }
        protected override void Dispose(bool disposing)
        {
            if (disposing) _base.Dispose();
            base.Dispose(disposing);
        }
    }

    internal static class Installer
    {
        public static string DefaultDir
        {
            get
            {
                string p = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
                return Path.Combine(p, "ONRIFE");
            }
        }

        public static void Install(string dir, bool desktop, bool startMenu, Action<int, string> report)
        {
            Directory.CreateDirectory(dir);
            KillRunning();

            using (ZipArchive zip = Payload.Open())
            {
                long total = 0;
                for (int i = 0; i < zip.Entries.Count; i++) total += Math.Max(1, zip.Entries[i].Length);
                long done = 0;
                for (int i = 0; i < zip.Entries.Count; i++)
                {
                    ZipArchiveEntry e = zip.Entries[i];
                    string rel = e.FullName.Replace('/', '\\');
                    if (rel.EndsWith("\\")) continue;
                    string target = Path.Combine(dir, rel);
                    string folder = Path.GetDirectoryName(target);
                    if (!string.IsNullOrEmpty(folder)) Directory.CreateDirectory(folder);
                    using (Stream src = e.Open())
                    using (FileStream dst = new FileStream(target, FileMode.Create, FileAccess.Write, FileShare.None))
                    {
                        byte[] buf = new byte[131072];
                        int n;
                        while ((n = src.Read(buf, 0, buf.Length)) > 0)
                        {
                            dst.Write(buf, 0, n);
                            done += n;
                            if (report != null) report((int)Math.Min(99, done * 100 / Math.Max(1, total)), Path.GetFileName(target));
                        }
                    }
                    if (report != null) report((int)Math.Min(99, done * 100 / Math.Max(1, total)), "");
                }
            }

            string exe = Path.Combine(dir, "ONRIFE.exe");
            if (!File.Exists(exe)) throw new Exception("安装失败：未找到 ONRIFE.exe");

            if (desktop) CreateShortcut(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "ONRIFE.lnk"), exe, dir);
            if (startMenu)
            {
                string sm = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "ONRIFE");
                Directory.CreateDirectory(sm);
                CreateShortcut(Path.Combine(sm, "ONRIFE.lnk"), exe, dir);
                CreateShortcut(Path.Combine(sm, "卸载 ONRIFE.lnk"), Path.Combine(dir, "uninstall.exe"), dir);
            }
            WriteUninstallEntry(dir);
            if (report != null) report(100, "");
        }

        public static void KillRunning()
        {
            try
            {
                Process[] ps = Process.GetProcessesByName("ONRIFE");
                for (int i = 0; i < ps.Length; i++)
                {
                    try { ps[i].Kill(); ps[i].WaitForExit(3000); } catch { }
                }
            }
            catch { }
        }

        public static void CreateShortcut(string lnk, string target, string workDir)
        {
            try
            {
                Type t = Type.GetTypeFromProgID("WScript.Shell");
                object shell = Activator.CreateInstance(t);
                object sc = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { lnk });
                Type st = sc.GetType();
                st.InvokeMember("TargetPath", BindingFlags.SetProperty, null, sc, new object[] { target });
                st.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, sc, new object[] { workDir });
                st.InvokeMember("IconLocation", BindingFlags.SetProperty, null, sc, new object[] { target + ",0" });
                st.InvokeMember("Description", BindingFlags.SetProperty, null, sc, new object[] { "ONRIFE 超分 × 补帧" });
                st.InvokeMember("Save", BindingFlags.InvokeMethod, null, sc, null);
            }
            catch { }
        }

        public static void WriteUninstallEntry(string dir)
        {
            try
            {
                using (RegistryKey k = Registry.LocalMachine.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\ONRIFE"))
                {
                    k.SetValue("DisplayName", "ONRIFE");
                    k.SetValue("DisplayVersion", "1.0");
                    k.SetValue("Publisher", "ONRIFE");
                    k.SetValue("InstallLocation", dir);
                    k.SetValue("DisplayIcon", Path.Combine(dir, "ONRIFE.exe"));
                    k.SetValue("UninstallString", "\"" + Path.Combine(dir, "uninstall.exe") + "\"");
                    k.SetValue("NoModify", 1, RegistryValueKind.DWord);
                    k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                    k.SetValue("EstimatedSize", EstimateKb(dir), RegistryValueKind.DWord);
                }
            }
            catch { }
        }

        public static int EstimateKb(string dir)
        {
            try
            {
                long sum = 0;
                string[] files = Directory.GetFiles(dir, "*", SearchOption.AllDirectories);
                for (int i = 0; i < files.Length; i++) sum += new FileInfo(files[i]).Length;
                return (int)Math.Min(int.MaxValue, sum / 1024);
            }
            catch { return 0; }
        }
    }

    internal class SetupForm : Form
    {
        private RoundPanel card;
        private PathField dirBox;
        private BlueButton browse;
        private CheckBox2 chkDesktop;
        private CheckBox2 chkStart;
        private BlueButton install;
        private BlueButton cancel;
        private Panel welcome;
        private Panel progressPage;
        private Panel donePage;
        private Bar bar;
        private Label status;
        private Label percent;
        private CheckBox2 chkLaunch;
        private BlueButton finish;
        private string installDir = Installer.DefaultDir;
        private Thread worker;
        private volatile bool _done;

        public SetupForm()
        {
            Text = "ONRIFE 安装程序";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(720, 420);
            BackColor = C.Bg;
            DoubleBuffered = true;
            Font = C.UI(9f);
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            BuildChrome();
            BuildWelcome();
            BuildProgress();
            BuildDone();
            ShowPage(welcome);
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

        private void BuildChrome()
        {
            Panel header = new Panel();
            header.BackColor = C.Bg;
            header.SetBounds(0, 0, ClientSize.Width, 92);
            header.MouseDown += Drag;
            Controls.Add(header);
            header.Paint += delegate(object s, PaintEventArgs e)
            {
                Image icon = null;
                try { icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath).ToBitmap(); } catch { }
                if (icon != null) e.Graphics.DrawImage(icon, new Rectangle(36, 30, 40, 40));
                TextRenderer.DrawText(e.Graphics, "欢迎安装 ONRIFE", C.UIB(17f), new Rectangle(90, 24, 470, 48), C.Text,
                    TextFormatFlags.NoPrefix | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            };

            TitleButton close = new TitleButton();
            close.Close = true;
            close.Parent = header;
            close.SetBounds(ClientSize.Width - 46, 10, 34, 28);
            close.Click += delegate { Close(); };
            close.BringToFront();

            TitleButton min = new TitleButton();
            min.Parent = header;
            min.SetBounds(ClientSize.Width - 82, 10, 34, 28);
            min.Click += delegate { WindowState = FormWindowState.Minimized; };
            min.BringToFront();
        }

        private void Drag(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                Native2.ReleaseCapture();
                Native2.SendMessage(Handle, 0xA1, (IntPtr)0x2, IntPtr.Zero);
            }
        }

        private void BuildWelcome()
        {
            welcome = new Panel();
            welcome.BackColor = C.Bg;
            welcome.SetBounds(0, 92, ClientSize.Width, ClientSize.Height - 92);
            Controls.Add(welcome);

            card = new RoundPanel();
            card.Radius = 12;
            card.SetBounds(28, 4, ClientSize.Width - 56, 182);
            card.Parent = welcome;

            Label l1 = MakeLabel("安装目录", 9f, C.Text, true, 24, 20);
            l1.Parent = card;

            dirBox = new PathField();
            dirBox.Parent = card;
            dirBox.SetBounds(24, 46, 500, 40);
            dirBox.Text = installDir;
            dirBox.Box.TextChanged += delegate { installDir = dirBox.Text; };

            browse = new BlueButton();
            browse.Primary = false;
            browse.Text = "浏览…";
            browse.Parent = card;
            browse.SetBounds(532, 46, 96, 40);
            browse.Click += delegate { BrowseDir(); };

            chkDesktop = new CheckBox2("创建桌面快捷方式");
            chkDesktop.Parent = card;
            chkDesktop.SetBounds(24, 100, 300, 26);
            chkDesktop.Checked = true;

            chkStart = new CheckBox2("创建开始菜单快捷方式");
            chkStart.Parent = card;
            chkStart.SetBounds(24, 132, 320, 26);
            chkStart.Checked = true;

            install = new BlueButton();
            install.Text = "立即安装";
            install.Parent = welcome;
            install.SetBounds(ClientSize.Width - 300, 210, 132, 44);
            install.Click += delegate { StartInstall(); };

            cancel = new BlueButton();
            cancel.Primary = false;
            cancel.Text = "取消";
            cancel.Parent = welcome;
            cancel.SetBounds(ClientSize.Width - 156, 210, 112, 44);
            cancel.Click += delegate { Close(); };
        }

        private void BuildProgress()
        {
            progressPage = new Panel();
            progressPage.BackColor = C.Bg;
            progressPage.SetBounds(0, 92, ClientSize.Width, ClientSize.Height - 92);
            Controls.Add(progressPage);
            progressPage.Visible = false;

            status = MakeLabel("正在准备…", 10f, C.Text, true, 36, 60);
            status.Parent = progressPage;
            status.AutoSize = false;
            status.Size = new Size(640, 24);

            bar = new Bar();
            bar.Parent = progressPage;
            bar.SetBounds(36, 110, ClientSize.Width - 72, 10);

            percent = MakeLabel("0%", 9f, C.Muted, false, 36, 130);
            percent.Parent = progressPage;
            percent.AutoSize = false;
            percent.Size = new Size(200, 22);

        }

        private void BuildDone()
        {
            donePage = new Panel();
            donePage.BackColor = C.Bg;
            donePage.SetBounds(0, 92, ClientSize.Width, ClientSize.Height - 92);
            Controls.Add(donePage);
            donePage.Visible = false;

            donePage.Paint += delegate(object s, PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle r = new Rectangle(36, 70, 48, 48);
                C.Fill(e.Graphics, r, 24, Color.FromArgb(220, 252, 231));
                using (Pen pen = new Pen(C.Ok, 3f))
                {
                    pen.StartCap = LineCap.Round;
                    pen.EndCap = LineCap.Round;
                    e.Graphics.DrawLines(pen, new Point[] {
                        new Point(48, 94), new Point(57, 103), new Point(73, 84)
                    });
                }
                TextRenderer.DrawText(e.Graphics, "安装完成", C.UIB(16f), new Rectangle(100, 66, 420, 44), C.Text,
                    TextFormatFlags.NoPrefix | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                TextRenderer.DrawText(e.Graphics, "ONRIFE 已安装到：" + installDir, C.UI(8.5f),
                    new Rectangle(101, 104, Math.Max(200, ClientSize.Width - 150), 46), C.Muted,
                    TextFormatFlags.NoPrefix | TextFormatFlags.WordBreak);
            };

            chkLaunch = new CheckBox2("立即启动 ONRIFE");
            chkLaunch.Parent = donePage;
            chkLaunch.SetBounds(40, 150, 260, 26);
            chkLaunch.Checked = true;

            finish = new BlueButton();
            finish.Text = "完成";
            finish.Parent = donePage;
            finish.SetBounds(ClientSize.Width - 176, 210, 132, 44);
            finish.Click += delegate
            {
                if (chkLaunch.Checked)
                {
                    try { Process.Start(Path.Combine(installDir, "ONRIFE.exe")); } catch { }
                }
                Close();
            };
        }

        private Label MakeLabel(string text, float size, Color color, bool bold, int x, int y)
        {
            Label l = new Label();
            l.Text = text;
            l.AutoSize = true;
            l.BackColor = Color.Transparent;
            l.ForeColor = color;
            l.Font = bold ? C.UIB(size) : C.UI(size);
            l.Location = new Point(x, y);
            return l;
        }

        private void BrowseDir()
        {
            using (FolderBrowserDialog d = new FolderBrowserDialog())
            {
                d.Description = "选择 ONRIFE 安装目录";
                d.SelectedPath = installDir;
                if (d.ShowDialog(this) == DialogResult.OK)
                {
                    installDir = Path.Combine(d.SelectedPath, "ONRIFE");
                    dirBox.Text = installDir;
                }
            }
        }

        private void ShowPage(Panel p)
        {
            welcome.Visible = (p == welcome);
            progressPage.Visible = (p == progressPage);
            donePage.Visible = (p == donePage);
            p.BringToFront();
        }

        private void StartInstall()
        {
            string dir = dirBox.Text.Trim();
            if (dir.Length < 3)
            {
                MessageBox.Show(this, "请选择有效的安装目录。", "ONRIFE", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            try { Directory.CreateDirectory(dir); }
            catch (Exception ex)
            {
                MessageBox.Show(this, "无法写入该目录：\r\n" + ex.Message, "ONRIFE", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            installDir = dir;
            ShowPage(progressPage);
            status.Text = "正在安装 ONRIFE…";
            worker = new Thread(delegate()
            {
                try
                {
                    Installer.Install(dir, chkDesktop.Checked, chkStart.Checked, delegate(int pct, string file)
                    {
                        try
                        {
                            BeginInvoke(new Action(delegate
                            {
                                bar.Value = pct;
                                percent.Text = pct + "%";
                                if (!string.IsNullOrEmpty(file)) status.Text = "正在写入：" + file;
                            }));
                        }
                        catch { }
                    });
                    _done = true;
                    try
                    {
                        BeginInvoke(new Action(delegate
                        {
                            bar.Value = 100;
                            percent.Text = "100%";
                            ShowPage(donePage);
                        }));
                    }
                    catch { }
                }
                catch (Exception ex)
                {
                    try
                    {
                        BeginInvoke(new Action(delegate
                        {
                            MessageBox.Show(this, "安装失败：\r\n" + ex.Message, "ONRIFE", MessageBoxButtons.OK, MessageBoxIcon.Error);
                            ShowPage(welcome);
                        }));
                    }
                    catch { }
                }
            });
            worker.IsBackground = true;
            worker.Start();
        }

        private static string FmtSize(long b)
        {
            if (b > 1024L * 1024L * 1024L) return string.Format("{0:N2} GB", b / 1073741824.0);
            return string.Format("{0:N0} MB", b / 1048576.0);
        }
    }

    internal static class Native2
    {
        [DllImport("user32.dll")]
        public static extern bool ReleaseCapture();
        [DllImport("user32.dll")]
        public static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, IntPtr l);
        [DllImport("user32.dll")]
        public static extern bool SetProcessDPIAware();
    }

    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            try { Native2.SetProcessDPIAware(); } catch { }
            bool silent = false;
            bool noShortcut = false;
            string dir = "";
            for (int i = 0; i < args.Length; i++)
            {
                string a = args[i];
                if (a == "/S" || a == "-s") silent = true;
                else if (a == "/NOSHORTCUT") noShortcut = true;
                else if (a.StartsWith("/D=")) dir = a.Substring(3).Trim('"');
            }
            if (silent)
            {
                if (dir.Length == 0) dir = Installer.DefaultDir;
                try
                {
                    Installer.Install(dir, !noShortcut, !noShortcut, null);
                    Environment.ExitCode = 0;
                }
                catch (Exception ex)
                {
                    try { File.WriteAllText(Path.Combine(Path.GetTempPath(), "onrife_setup_error.txt"), ex.ToString()); } catch { }
                    Environment.ExitCode = 1;
                }
                return;
            }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new SetupForm());
        }
    }
}
