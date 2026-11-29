using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

namespace OnRife
{
    internal class JobRow : Control
    {
        public Job Job;
        public bool Selected;
        private bool _hover;
        private Rectangle _cancelRect;
        public event EventHandler RowSelected;
        public event EventHandler CancelClicked;

        public JobRow()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = T.Card;
            Height = 76;
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (_cancelRect.Contains(e.Location) && (Job.State == JobState.Running || Job.State == JobState.Queued))
            {
                if (CancelClicked != null) CancelClicked(this, EventArgs.Empty);
                return;
            }
            if (RowSelected != null) RowSelected(this, EventArgs.Empty);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            Color bg = Selected ? T.Blend(T.Card, T.Accent, 0.10f) : (_hover ? T.Blend(T.Card, T.Tint, 0.03f) : T.Card);
            T.FillRound(g, r, 12, bg);
            T.StrokeRound(g, r, 12, Selected ? T.Alpha(T.Accent, 130) : T.Border);

            if (Job == null) return;
            Color sc = Job.StateColor;
            using (SolidBrush b = new SolidBrush(sc))
            {
                g.FillEllipse(b, 18, Height / 2 - 4, 8, 8);
            }

            string title = Job.KindText + "  ·  " + Path.GetFileName(Job.Input);
            TextRenderer.DrawText(g, title, T.UIB(9.2f), new Rectangle(38, 10, Width - 260, 20), T.Text,
                TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
            TextRenderer.DrawText(g, Job.Stage, T.UI(8f), new Rectangle(38, 32, Width - 320, 18), T.Muted,
                TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);

            Rectangle pr = new Rectangle(38, 54, Width - 260, 6);
            if (pr.Width > 10)
            {
                T.FillRound(g, pr, 3, T.Track);
                int w = (int)(pr.Width * (Job.Progress / 100.0));
                if (w > 2)
                {
                    using (LinearGradientBrush br = new LinearGradientBrush(new Rectangle(0, 0, Math.Max(2, Width), 1), T.Accent, T.Accent2, 0f))
                    using (GraphicsPath p = T.RRect(new Rectangle(pr.X, pr.Y, w, 6), 3))
                    {
                        g.FillPath(br, p);
                    }
                }
            }

            TextRenderer.DrawText(g, Job.Progress + "%", T.UIB(9f), new Rectangle(Width - 210, 24, 48, 22), sc, TextFormatFlags.Right);
            TextRenderer.DrawText(g, Job.StateText, T.UI(8f), new Rectangle(Width - 156, 25, 56, 20), sc, TextFormatFlags.Right);

            _cancelRect = new Rectangle(Width - 42, 24, 26, 26);
            if (Job.State == JobState.Running || Job.State == JobState.Queued)
            {
                if (_hover)
                {
                    T.FillRound(g, _cancelRect, 8, T.Alpha(T.Err, 40));
                }
                using (Pen p = new Pen(T.Alpha(T.Err, 200), 1.4f))
                {
                    int cx = _cancelRect.X + 8, cy = _cancelRect.Y + 8;
                    g.DrawLine(p, cx, cy, cx + 10, cy + 10);
                    g.DrawLine(p, cx + 10, cy, cx, cy + 10);
                }
            }
        }
    }

    internal class QueuePage : PageBase
    {
        private Panel listHost;
        private LogView log;
        private Label empty;
        private Label logTitle;
        private Label logEmpty;
        private List<JobRow> rows = new List<JobRow>();
        private Job selected;
        private int lastLogCount = -1;
        private EventHandler _changedHandler;
        private EventHandler<JobLogEventArgs> _logHandler;

        public QueuePage()
            : base("任务队列", "", 706)
        {
            AutoScroll = false;
            Card listCard = new Card();
            listCard.Parent = Canvas;
            listCard.SetBounds(0, 0, 1040, 444);
            AddText(listCard, "任务列表", 20, 16, T.Text, 10f, true);

            Btn clear = new Btn();
            clear.Text = "清除已完成";
            clear.Parent = listCard;
            clear.SetBounds(724, 12, 128, 34);
            clear.Click += delegate { JobManager.ClearFinished(); };

            Btn cancelAll = new Btn();
            cancelAll.Text = "全部取消";
            cancelAll.Parent = listCard;
            cancelAll.SetBounds(864, 12, 108, 34);
            cancelAll.Ghost = true;
            cancelAll.Click += delegate
            {
                for (int i = 0; i < JobManager.Jobs.Count; i++) JobManager.Cancel(JobManager.Jobs[i]);
            };

            listHost = new Panel();
            listHost.Parent = listCard;
            listHost.SetBounds(16, 56, 1008, 374);
            listHost.AutoScroll = true;
            listHost.BackColor = T.Card;

            empty = new Label();
            empty.AutoSize = false;
            empty.TextAlign = ContentAlignment.MiddleCenter;
            empty.ForeColor = T.Faint;
            empty.Font = T.UI(9f);
            empty.BackColor = T.Card;
            empty.Text = "队列为空\r\n去「视频超分」「视频补帧」或「图片超分」创建任务";
            empty.Parent = listCard;
            empty.SetBounds(16, 186, 1008, 80);
            empty.BringToFront();

            Card logCard = new Card();
            logCard.Parent = Canvas;
            logCard.SetBounds(0, 460, 1040, 250);
            logTitle = AddText(logCard, "运行日志", 20, 16, T.Text, 10f, true);

            log = new LogView();
            log.Parent = logCard;
            log.SetBounds(20, 48, 1000, 184);

            logEmpty = new Label();
            logEmpty.AutoSize = false;
            logEmpty.TextAlign = ContentAlignment.MiddleCenter;
            logEmpty.ForeColor = T.Faint;
            logEmpty.Font = T.UI(8.5f);
            logEmpty.BackColor = T.Bg;
            logEmpty.Text = "选择一个任务查看实时日志";
            logEmpty.Parent = logCard;
            logEmpty.SetBounds(20, 48, 1000, 184);
            logEmpty.BringToFront();

            _changedHandler = delegate { SafeRefresh(); };
            JobManager.Changed += _changedHandler;
            _logHandler = delegate(object s, JobLogEventArgs e)
            {
                try
                {
                    if (IsHandleCreated && !IsDisposed)
                    {
                        BeginInvoke(new Action(delegate { AppendLog(e.Job); }));
                    }
                }
                catch { }
            };
            JobManager.JobLog += _logHandler;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try { BeginInvoke(new Action(Sync)); } catch { }
        }

        public void RefreshNow()
        {
            Sync();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_changedHandler != null) JobManager.Changed -= _changedHandler;
                if (_logHandler != null) JobManager.JobLog -= _logHandler;
            }
            base.Dispose(disposing);
        }

        private void SafeRefresh()
        {
            try
            {
                if (IsHandleCreated && !IsDisposed)
                {
                    BeginInvoke(new Action(Sync));
                }
            }
            catch { }
        }

        private void Sync()
        {
            List<Job> jobs = new List<Job>(JobManager.Jobs);
            if (logEmpty != null) logEmpty.Visible = (selected == null);
            empty.Visible = jobs.Count == 0;
            listHost.Visible = jobs.Count > 0;
            if (jobs.Count == 0) empty.BringToFront();
            bool needRebuild = rows.Count != jobs.Count;
            if (needRebuild)
            {
                listHost.Controls.Clear();
                rows.Clear();
                int y = 0;
                for (int i = 0; i < jobs.Count; i++)
                {
                    JobRow row = new JobRow();
                    row.Parent = listHost;
                    row.SetBounds(0, y, 986, 76);
                    row.Job = jobs[i];
                    Job jr = jobs[i];
                    row.RowSelected += delegate { SelectJob(jr); };
                    row.CancelClicked += delegate { JobManager.Cancel(jr); };
                    rows.Add(row);
                    y += 82;
                }
                listHost.AutoScrollMinSize = new Size(0, y);
            }
            for (int i = 0; i < rows.Count && i < jobs.Count; i++)
            {
                rows[i].Job = jobs[i];
                rows[i].Selected = (selected == jobs[i]);
                rows[i].Width = 986;
                rows[i].Invalidate();
            }
            if (selected == null && jobs.Count > 0)
            {
                Job run = null;
                for (int i = 0; i < jobs.Count; i++) if (jobs[i].State == JobState.Running) { run = jobs[i]; break; }
                SelectJob(run != null ? run : jobs[jobs.Count - 1]);
            }
            else if (selected != null)
            {
                RenderLog(selected);
            }
        }

        private void SelectJob(Job j)
        {
            selected = j;
            lastLogCount = -1;
            for (int i = 0; i < rows.Count; i++)
            {
                rows[i].Selected = (rows[i].Job == j);
                rows[i].Invalidate();
            }
            RenderLog(j);
        }

        private void RenderLog(Job j)
        {
            if (j == null) return;
            logTitle.Text = "运行日志  ·  " + j.KindText + "  ·  " + Path.GetFileName(j.Input);
            if (logEmpty != null) logEmpty.Visible = false;
            log.ClearAll();
            List<LogEntry> entries;
            lock (j.Log) entries = new List<LogEntry>(j.Log);
            for (int i = 0; i < entries.Count; i++) AddEntry(entries[i]);
            lastLogCount = entries.Count;
        }

        private void AppendLog(Job j)
        {
            if (j != selected) return;
            List<LogEntry> entries;
            lock (j.Log) entries = new List<LogEntry>(j.Log);
            if (entries.Count <= lastLogCount) return;
            for (int i = Math.Max(0, lastLogCount); i < entries.Count; i++) AddEntry(entries[i]);
            lastLogCount = entries.Count;
        }

        private void AddEntry(LogEntry e)
        {
            Color c = T.Muted;
            switch (e.Level)
            {
                case LogLevel.Ok: c = T.Ok; break;
                case LogLevel.Warn: c = T.Warn; break;
                case LogLevel.Error: c = T.Err; break;
                case LogLevel.Stage: c = T.Accent; break;
            }
            log.Add(e.Time.ToString("HH:mm:ss") + "  " + e.Text, c);
        }
    }
}
