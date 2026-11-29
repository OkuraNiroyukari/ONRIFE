using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace OnRife
{
    internal static class Native
    {
        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        public static extern int SetWindowTheme(IntPtr hWnd, string pszSubAppName, string pszSubIdList);

        [DllImport("user32.dll")]
        public static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        public static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        public static extern bool SetProcessDPIAware();

        [DllImport("dwmapi.dll")]
        public static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);

        public const int EM_SETCUEBANNER = 0x1501;
    }

    internal class BufferedPanel : Panel
    {
        public BufferedPanel()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        }
    }

    internal class Card : Panel
    {
        public int Radius = 16;
        public bool Highlight = false;

        public Card()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = T.Card;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            T.FillRound(g, r, Radius, BackColor);
            T.StrokeRound(g, r, Radius, Highlight ? T.Alpha(T.Accent, 120) : T.Border);
            base.OnPaint(e);
        }
    }

    internal class Btn : Control
    {
        public bool Primary = false;
        public bool Ghost = false;
        public bool Danger = false;
        public int Radius = 10;
        private bool _hover;
        private bool _down;

        public Btn()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            Size = new Size(124, 40);
            Cursor = Cursors.Hand;
            BackColor = Color.Transparent;
            Font = T.UI(9.5f);
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { _down = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { _down = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            Color fg = T.Text;
            if (!Enabled)
            {
                T.FillRound(g, r, Radius, T.CardHi);
                fg = T.Faint;
            }
            else if (Primary)
            {
                float k = _down ? -0.12f : (_hover ? 0.10f : 0f);
                Color a = k >= 0 ? T.Blend(T.Accent, T.Tint, k) : T.Blend(T.Accent, T.IsLight ? Color.White : Color.Black, -k);
                Color b = k >= 0 ? T.Blend(T.Accent2, T.Tint, k) : T.Blend(T.Accent2, T.IsLight ? Color.White : Color.Black, -k);
                T.FillGrad(g, r, Radius, a, b, 0f);
                fg = T.OnAccent;
            }
            else if (Danger)
            {
                T.FillRound(g, r, Radius, _hover ? T.Blend(T.Err, T.Tint, 0.12f) : T.Alpha(T.Err, 40));
                T.StrokeRound(g, r, Radius, T.Alpha(T.Err, 140));
                fg = T.Err;
            }
            else if (Ghost)
            {
                if (_hover) T.FillRound(g, r, Radius, T.Hover(14));
                T.StrokeRound(g, r, Radius, T.Border);
                fg = _hover ? T.Text : T.Muted;
            }
            else
            {
                T.FillRound(g, r, Radius, _hover ? T.Blend(T.CardHi, T.Tint, 0.06f) : T.CardHi);
                T.StrokeRound(g, r, Radius, _hover ? T.BorderHi : T.Border);
                fg = T.Text;
            }
            TextRenderer.DrawText(g, Text, Font, r, fg, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        }
    }

    internal class NavBtn : Control
    {
        public string Glyph = "";
        public bool Active = false;
        private bool _hover;

        public NavBtn(string text, string glyph, int width)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            Text = text;
            Glyph = glyph;
            Size = new Size(width, 44);
            Cursor = Cursors.Hand;
            BackColor = Color.Transparent;
            Font = T.UI(10f);
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnClick(EventArgs e) { base.OnClick(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            if (Active)
            {
                T.FillRound(g, r, 11, T.Alpha(T.Accent, 26));
                using (GraphicsPath p = T.RRect(new Rectangle(0, 10, 3, Height - 20), 2))
                using (LinearGradientBrush br = new LinearGradientBrush(new Rectangle(0, 0, 4, Height), T.Accent, T.Accent2, 90f))
                {
                    g.FillPath(br, p);
                }
            }
            else if (_hover)
            {
                T.FillRound(g, r, 11, T.Hover(14));
            }

            Color fg = Active ? T.Text : (_hover ? T.Text : T.Muted);
            using (Font gf = new Font("Segoe MDL2 Assets", 11f, FontStyle.Regular, GraphicsUnit.Point))
            {
                TextRenderer.DrawText(g, Glyph, gf, new Rectangle(16, 0, 24, Height), Active ? T.Accent : fg, TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }
            TextRenderer.DrawText(g, Text, Font, new Rectangle(50, 0, Width - 58, Height), fg, TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        }
    }

    internal class Chip : Control
    {
        public Color Dot = T.Ok;
        public bool ShowDot = false;
        public int Radius = 9;
        public bool Filled = false;

        public Chip(string text)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            Text = text;
            Font = T.UI(8f);
            BackColor = Color.Transparent;
            Size = new Size(64, 22);
            Enabled = false;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            Color basec = Filled ? T.Alpha(Dot, 34) : T.Hover(10);
            T.FillRound(g, r, Radius, basec);
            T.StrokeRound(g, r, Radius, T.Alpha(Dot, 70));
            int left = 10;
            if (ShowDot)
            {
                using (SolidBrush b = new SolidBrush(Dot))
                {
                    g.FillEllipse(b, 10, Height / 2 - 3, 6, 6);
                }
                left = 22;
            }
            TextRenderer.DrawText(g, Text, Font, new Rectangle(left, 0, Width - left - 8, Height), Dot, TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        }
    }

    internal class Toggle : Control
    {
        public bool Checked = false;
        private float _pos = 0f;
        private Timer _anim;
        public event EventHandler CheckedChanged;

        public Toggle()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            Size = new Size(44, 24);
            Cursor = Cursors.Hand;
            BackColor = Color.Transparent;
            _anim = new Timer();
            _anim.Interval = 15;
            _anim.Tick += AnimTick;
        }

        private void AnimTick(object sender, EventArgs e)
        {
            float target = Checked ? 1f : 0f;
            if (Math.Abs(_pos - target) < 0.08f) { _pos = target; _anim.Stop(); }
            else _pos += (target - _pos) * 0.35f;
            Invalidate();
        }

        protected override void OnClick(EventArgs e)
        {
            Checked = !Checked;
            _anim.Start();
            if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty);
            base.OnClick(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (!_anim.Enabled) _pos = Checked ? 1f : 0f;
            Rectangle r = new Rectangle(0, 1, Width - 1, Height - 3);
            Color off = T.CardHi;
            Color on = T.Accent;
            T.FillRound(g, r, Height / 2, T.Blend(off, on, _pos));
            int d = Height - 8;
            int x = 4 + (int)((Width - 8 - d) * _pos);
            using (SolidBrush b = new SolidBrush(Color.White))
            {
                g.FillEllipse(b, x, 4, d, d);
            }
        }
    }

    internal class Slider : Control
    {
        public int Min = 0;
        public int Max = 100;
        private int _value = 0;
        private bool _drag;
        public event EventHandler ValueChanged;

        public Slider()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            Size = new Size(240, 28);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
        }

        public int Value
        {
            get { return _value; }
            set
            {
                int v = value;
                if (v < Min) v = Min;
                if (v > Max) v = Max;
                if (v != _value)
                {
                    _value = v;
                    Invalidate();
                    if (ValueChanged != null) ValueChanged(this, EventArgs.Empty);
                }
            }
        }

        private int ThumbX
        {
            get
            {
                int pad = 8;
                int w = Width - pad * 2;
                double t = (double)(_value - Min) / Math.Max(1, Max - Min);
                return pad + (int)(w * t);
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            _drag = true;
            SetFromMouse(e.X);
            base.OnMouseDown(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (_drag) SetFromMouse(e.X);
            base.OnMouseMove(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            _drag = false;
            base.OnMouseUp(e);
        }

        private void SetFromMouse(int x)
        {
            int pad = 8;
            int w = Math.Max(1, Width - pad * 2);
            double t = (double)(x - pad) / w;
            if (t < 0) t = 0;
            if (t > 1) t = 1;
            Value = Min + (int)Math.Round(t * (Max - Min));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int cy = Height / 2;
            Rectangle track = new Rectangle(8, cy - 3, Width - 16, 6);
            T.FillRound(g, track, 3, T.CardHi);
            int tx = ThumbX;
            Rectangle fill = new Rectangle(8, cy - 3, Math.Max(0, tx - 8), 6);
            if (fill.Width > 1)
            {
                using (LinearGradientBrush br = new LinearGradientBrush(new Rectangle(8, 0, Math.Max(1, Width - 16), 1), T.Accent, T.Accent2, 0f))
                {
                    using (GraphicsPath p = T.RRect(fill, 3)) g.FillPath(br, p);
                }
            }
            using (SolidBrush b = new SolidBrush(Color.FromArgb(245, 242, 252)))
            {
                g.FillEllipse(b, tx - 8, cy - 8, 16, 16);
            }
            using (Pen pen = new Pen(T.Accent, 2f))
            {
                g.DrawEllipse(pen, tx - 7, cy - 7, 14, 14);
            }
        }
    }

    internal class SelectBox : Control
    {
        public List<string> Items = new List<string>();
        private int _index = 0;
        private bool _hover;
        private bool _open;
        public event EventHandler SelectedIndexChanged;

        public SelectBox()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            Size = new Size(200, 38);
            Cursor = Cursors.Hand;
            BackColor = Color.Transparent;
            Font = T.UI(9.5f);
        }

        public int SelectedIndex
        {
            get { return _index; }
            set
            {
                if (value < 0) value = 0;
                if (value >= Items.Count) value = Math.Max(0, Items.Count - 1);
                if (_index != value)
                {
                    _index = value;
                    Invalidate();
                    if (SelectedIndexChanged != null) SelectedIndexChanged(this, EventArgs.Empty);
                }
            }
        }

        public string SelectedText
        {
            get { return (_index >= 0 && _index < Items.Count) ? Items[_index] : ""; }
        }

        public void SetItems(IEnumerable<string> items, int index)
        {
            Items = new List<string>(items);
            _index = Math.Max(0, Math.Min(index, Items.Count - 1));
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            OpenList();
        }

        private void OpenList()
        {
            if (_open || Items.Count == 0) return;
            _open = true;
            using (DropList dlg = new DropList(Items, _index, Width))
            {
                Point p = PointToScreen(new Point(0, Height + 4));
                dlg.Location = p;
                if (dlg.ShowDialog(this.FindForm()) == DialogResult.OK)
                {
                    SelectedIndex = dlg.Chosen;
                    if (SelectedIndexChanged != null) SelectedIndexChanged(this, EventArgs.Empty);
                }
            }
            _open = false;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            T.FillRound(g, r, 10, T.CardHi);
            T.StrokeRound(g, r, 10, _hover ? T.BorderHi : T.Border);
            TextRenderer.DrawText(g, SelectedText, Font, new Rectangle(12, 0, Width - 40, Height), T.Text, TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
            using (Pen pen = new Pen(T.Muted, 1.6f))
            {
                int cx = Width - 18;
                int cy = Height / 2 - 1;
                g.DrawLines(pen, new Point[] { new Point(cx - 4, cy - 2), new Point(cx, cy + 2), new Point(cx + 4, cy - 2) });
            }
        }
    }

    internal class DropList : Form
    {
        private ListBox _lb;
        public int Chosen = 0;

        public DropList(List<string> items, int index, int width)
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            BackColor = T.Border;
            Padding = new Padding(1);
            Width = width;
            int rowH = 32;
            int h = Math.Min(items.Count * rowH + 8, 300);
            Height = h;

            _lb = new ListBox();
            _lb.Parent = this;
            _lb.Dock = DockStyle.Fill;
            _lb.BorderStyle = BorderStyle.None;
            _lb.BackColor = T.Card;
            _lb.ForeColor = T.Text;
            _lb.Font = T.UI(9.5f);
            _lb.DrawMode = DrawMode.OwnerDrawFixed;
            _lb.ItemHeight = rowH;
            _lb.IntegralHeight = false;
            foreach (string s in items) _lb.Items.Add(s);
            _lb.SelectedIndex = index;
            _lb.DrawItem += LbDraw;
            _lb.Click += LbClick;
            _lb.KeyDown += LbKey;
            Shown += ShownHook;
        }

        private void ShownHook(object sender, EventArgs e)
        {
            Native.SetWindowTheme(_lb.Handle, "DarkMode_Explorer", null);
            _lb.Focus();
        }

        private void LbKey(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape) { DialogResult = DialogResult.Cancel; Close(); }
            if (e.KeyCode == Keys.Enter && _lb.SelectedIndex >= 0) { Chosen = _lb.SelectedIndex; DialogResult = DialogResult.OK; Close(); }
        }

        private void LbClick(object sender, EventArgs e)
        {
            Point pt = _lb.PointToClient(Cursor.Position);
            int idx = _lb.IndexFromPoint(pt);
            if (idx < 0) return;
            Chosen = idx;
            DialogResult = DialogResult.OK;
            Close();
        }

        private void LbDraw(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0) return;
            bool sel = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            using (SolidBrush b = new SolidBrush(sel ? T.Alpha(T.Accent, 46) : T.Card))
            {
                e.Graphics.FillRectangle(b, e.Bounds);
            }
            Color fg = sel ? T.Text : T.Blend(T.Text, T.Muted, 0.35f);
            TextRenderer.DrawText(e.Graphics, _lb.Items[e.Index].ToString(), _lb.Font,
                new Rectangle(e.Bounds.X + 10, e.Bounds.Y, e.Bounds.Width - 14, e.Bounds.Height), fg,
                TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        }

        protected override void OnDeactivate(EventArgs e)
        {
            if (DialogResult == DialogResult.None) DialogResult = DialogResult.Cancel;
            base.OnDeactivate(e);
            Close();
        }
    }

    internal class InputBox : Control
    {
        public TextBox Box;
        private string _placeholder = "";
        private bool _focus;

        public InputBox(int width, string placeholder)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            Size = new Size(width, 40);
            BackColor = Color.Transparent;
            _placeholder = placeholder;

            Box = new TextBox();
            Box.Parent = this;
            Box.BorderStyle = BorderStyle.None;
            Box.BackColor = T.CardHi;
            Box.ForeColor = T.Text;
            Box.Font = T.UI(9.5f);
            Box.Location = new Point(12, 11);
            Box.Width = Width - 24;
            Box.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top;
            Box.GotFocus += FocusIn;
            Box.LostFocus += FocusOut;
            Box.HandleCreated += BoxHandle;
        }

        private void BoxHandle(object sender, EventArgs e)
        {
            Native.SendMessage(Box.Handle, Native.EM_SETCUEBANNER, (IntPtr)1, _placeholder);
        }

        private void FocusIn(object sender, EventArgs e) { _focus = true; Invalidate(); }
        private void FocusOut(object sender, EventArgs e) { _focus = false; Invalidate(); }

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
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            T.FillRound(g, r, 10, T.CardHi);
            T.StrokeRound(g, r, 10, _focus ? T.Alpha(T.Accent, 180) : T.Border);
        }
    }

    internal class DropZone : Control
    {
        public string Hint = "拖入视频或图片，或点击选择";
        public string Sub = "支持 mp4 / mkv / mov / png / jpg / webp";
        private bool _over;
        public event EventHandler BrowseClicked;
        public event EventHandler<FilesEventArgs> FilesDropped;

        public DropZone()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            AllowDrop = true;
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
        }

        protected override void OnDragEnter(DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop)) { _over = true; e.Effect = DragDropEffects.Copy; Invalidate(); }
            base.OnDragEnter(e);
        }

        protected override void OnDragLeave(EventArgs e) { _over = false; Invalidate(); base.OnDragLeave(e); }

        protected override void OnDragDrop(DragEventArgs e)
        {
            _over = false;
            Invalidate();
            string[] files = e.Data.GetData(DataFormats.FileDrop) as string[];
            if (files != null && files.Length > 0 && FilesDropped != null) FilesDropped(this, new FilesEventArgs(files));
            base.OnDragDrop(e);
        }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            if (BrowseClicked != null) BrowseClicked(this, EventArgs.Empty);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            T.FillRound(g, r, 14, _over ? T.Alpha(T.Accent, 26) : (T.IsLight ? Color.FromArgb(248, 250, 255) : T.Alpha(Color.White, 6)));
            using (GraphicsPath p = T.RRect(r, 14))
            using (Pen pen = new Pen(_over ? T.Accent : T.Alpha(T.BorderHi, 160), 1.4f))
            {
                pen.DashStyle = DashStyle.Dash;
                pen.DashPattern = new float[] { 4f, 3f };
                g.DrawPath(pen, p);
            }
            using (Font gf = new Font("Segoe MDL2 Assets", 20f))
            {
                TextRenderer.DrawText(g, "\uE896", gf, new Rectangle(0, Height / 2 - 42, Width, 40), _over ? T.Accent : T.Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }
            TextRenderer.DrawText(g, Hint, T.UI(9.5f), new Rectangle(0, Height / 2, Width, 24), T.Text, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            TextRenderer.DrawText(g, Sub, T.UI(8f), new Rectangle(0, Height / 2 + 24, Width, 20), T.Faint, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }

    internal class FilesEventArgs : EventArgs
    {
        public string[] Files;
        public FilesEventArgs(string[] files) { Files = files; }
    }

    internal class LogView : ListBox
    {
        private List<Color> _colors = new List<Color>();

        public LogView()
        {
            DrawMode = DrawMode.OwnerDrawFixed;
            BorderStyle = BorderStyle.None;
            BackColor = T.LogBg;
            ForeColor = T.Muted;
            Font = T.Mono(8.5f);
            ItemHeight = 19;
            IntegralHeight = false;
            SelectionMode = SelectionMode.None;
            SetStyle(ControlStyles.OptimizedDoubleBuffer, true);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Native.SetWindowTheme(Handle, "DarkMode_Explorer", null);
        }

        public void Add(string text, Color color)
        {
            if (string.IsNullOrEmpty(text)) return;
            Items.Add(text);
            _colors.Add(color);
            if (Items.Count > 2000) { Items.RemoveAt(0); _colors.RemoveAt(0); }
            TopIndex = Math.Max(0, Items.Count - (Height / Math.Max(1, ItemHeight)) + 1);
        }

        public void Add(string text) { Add(text, T.Muted); }

        public void ClearAll()
        {
            Items.Clear();
            _colors.Clear();
        }

        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= Items.Count) return;
            using (SolidBrush b = new SolidBrush(BackColor)) e.Graphics.FillRectangle(b, e.Bounds);
            Color c = (e.Index < _colors.Count) ? _colors[e.Index] : T.Muted;
            TextRenderer.DrawText(e.Graphics, Items[e.Index].ToString(), Font,
                new Rectangle(e.Bounds.X + 4, e.Bounds.Y, e.Bounds.Width - 8, e.Bounds.Height), c,
                TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        }
    }

    internal class ProgressStrip : Control
    {
        private int _value;
        public Color A = T.Accent;
        public Color B = T.Accent2;

        public ProgressStrip()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }

        public int Value
        {
            get { return _value; }
            set { _value = Math.Max(0, Math.Min(100, value)); Invalidate(); }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle track = new Rectangle(0, Height / 2 - 3, Width, 6);
            T.FillRound(g, track, 3, T.Track);
            int w = (int)(Width * (_value / 100.0));
            if (w > 2)
            {
                Rectangle fill = new Rectangle(0, Height / 2 - 3, w, 6);
                using (LinearGradientBrush br = new LinearGradientBrush(new Rectangle(0, 0, Math.Max(2, Width), 1), A, B, 0f))
                using (GraphicsPath p = T.RRect(fill, 3))
                {
                    g.FillPath(br, p);
                }
            }
        }
    }

    internal static class Ui
    {
        public static Label L(string text, float size, Color color, bool bold)
        {
            Label l = new Label();
            l.Text = text;
            l.AutoSize = true;
            l.BackColor = Color.Transparent;
            l.ForeColor = color;
            l.Font = bold ? T.UIB(size) : T.UI(size);
            return l;
        }

        public static Label L(string text, float size, Color color)
        {
            return L(text, size, color, false);
        }

        public static Label Caption(string text)
        {
            Label l = L(text, 8.5f, T.Muted, false);
            return l;
        }

        public static void Place(Control parent, Control child, int x, int y)
        {
            child.Parent = parent;
            child.Location = new Point(x, y);
        }
    }
}
