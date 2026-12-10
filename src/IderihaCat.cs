using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

sealed class IderihaCat : Form {
    sealed class Animation : IDisposable {
        public readonly Bitmap[] Frames;
        public readonly int[] Delays;

        public Animation(string name) {
            using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
            using (Image gif = Image.FromStream(stream)) {
                int count = gif.GetFrameCount(FrameDimension.Time);
                byte[] delays = gif.GetPropertyItem(0x5100).Value;
                Frames = new Bitmap[count];
                Delays = new int[count];
                for (int i=0; i<count; i++) {
                    gif.SelectActiveFrame(FrameDimension.Time, i);
                    Frames[i] = new Bitmap(gif.Width, gif.Height);
                    using (Graphics g = Graphics.FromImage(Frames[i]))
                        g.DrawImageUnscaled(gif, 0, 0);
                    Delays[i] = Math.Max(10, BitConverter.ToInt32(delays, i*4)*10);
                }
            }
        }
        public void Dispose() {
            foreach (Bitmap frame in Frames) frame.Dispose();
        }
    }

    const int IdleDelay = 30000;
    readonly Dictionary<string, Animation> motions = new Dictionary<string, Animation>();
    readonly Timer animation = new Timer();
    readonly Timer singleClick = new Timer { Interval = SystemInformation.DoubleClickTime };
    readonly Timer inactivity = new Timer { Interval = IdleDelay };
    readonly Timer pause = new Timer { Interval = 160 };
    readonly Stopwatch clickClock = new Stopwatch();
    readonly Stopwatch playback = new Stopwatch();
    string current;
    int frame;
    long frameEnd;
    bool pressed, dragging, secondClick;
    Point grip, origin, lastClick;
    int anchorX;

    public IderihaCat() {
        Text = "Ideriha Cat";
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterScreen;
        TopMost = true;
        DoubleBuffered = true;
        BackColor = TransparencyKey = Color.Fuchsia;
        ClientSize = new Size(336,368);
        ContextMenuStrip = new ContextMenuStrip();
        AddMotion("idle","待機");
        AddMotion("waving","揮爪");
        AddMotion("waiting","等待");
        AddMotion("review","張望");
        AddMotion("running-left","向左跑");
        AddMotion("running-right","向右跑");
        AddMotion("chasing","追逐");
        AddMotion("failed","沮喪");
        ContextMenuStrip.Items.Add(new ToolStripSeparator());
        ContextMenuStrip.Items.Add("結束", null, delegate { Close(); });
        ContextMenuStrip.Opening += delegate { singleClick.Stop(); inactivity.Stop(); };
        ContextMenuStrip.Closed += delegate { ScheduleWaiting(); };
        animation.Tick += delegate { Advance(playback.ElapsedMilliseconds); };
        singleClick.Tick += delegate { Play("review"); };
        inactivity.Tick += delegate { Play("waiting"); };
        pause.Tick += delegate { Play("idle"); };
        MouseDown += delegate(object sender, MouseEventArgs e) {
            if (e.Button != MouseButtons.Left) return;
            grip = e.Location;
            BeginPress(PointToScreen(grip));
            Capture = true;
        };
        MouseMove += delegate {
            if (!pressed) return;
            if ((Control.MouseButtons & MouseButtons.Left) == 0) {
                Release(false);
                return;
            }
            Point cursor = Cursor.Position;
            MovePress(cursor);
            if (dragging) Location = new Point(cursor.X-grip.X, cursor.Y-grip.Y);
        };
        MouseUp += delegate(object sender, MouseEventArgs e) {
            if (e.Button == MouseButtons.Left) Release(true);
        };
        MouseCaptureChanged += delegate { if (!Capture) Release(false); };
        Deactivate += delegate { Release(false); };
        KeyDown += delegate(object sender, KeyEventArgs e) {
            if (e.KeyCode == Keys.Escape) Close();
        };
        Play("idle");
    }

    void AddMotion(string name, string label) {
        motions.Add(name, new Animation(name));
        ContextMenuStrip.Items.Add(label, null, delegate { Play(name); });
    }

    protected override void OnPaint(PaintEventArgs e) {
        base.OnPaint(e);
        if (current == null) return;
        Bitmap image = motions[current].Frames[frame];
        e.Graphics.DrawImageUnscaled(image, (ClientSize.Width-image.Width)/2,
                                     (ClientSize.Height-image.Height)/2);
    }

    void ScheduleWaiting() {
        inactivity.Stop();
        if (current == "idle" && !pressed && !singleClick.Enabled && !ContextMenuStrip.Visible)
            inactivity.Start();
    }

    void Play(string name, bool keepPendingClick = false) {
        pause.Stop();
        if (!keepPendingClick) singleClick.Stop();
        animation.Stop();
        current = name;
        frame = 0;
        frameEnd = motions[name].Delays[0];
        playback.Restart();
        animation.Interval = (int)frameEnd;
        animation.Start();
        ScheduleWaiting();
        Invalidate();
    }

    void Advance(long now) {
        Animation clip = motions[current];
        while (now >= frameEnd) {
            frame++;
            if (frame == clip.Frames.Length) {
                if (current != "idle" && current != "waiting" && !dragging) {
                    Play("idle", true);
                    return;
                }
                frame = 0;
                // Skip inactive time after the PC wakes from sleep.
                if (now-frameEnd > 5000) frameEnd = now;
            }
            frameEnd += clip.Delays[frame];
        }
        animation.Interval = Math.Max(1,(int)(frameEnd-now));
        Invalidate();
    }

    static bool Within(Point p, Point center, Size bounds) {
        return Math.Abs(p.X-center.X) <= bounds.Width/2 &&
               Math.Abs(p.Y-center.Y) <= bounds.Height/2;
    }

    void BeginPress(Point point) {
        secondClick = singleClick.Enabled &&
            clickClock.ElapsedMilliseconds <= SystemInformation.DoubleClickTime &&
            Within(point, lastClick, SystemInformation.DoubleClickSize);
        singleClick.Stop();
        inactivity.Stop();
        pressed = true;
        dragging = false;
        origin = point;
        anchorX = point.X;
    }

    void MovePress(Point point) {
        if (!dragging) {
            if (Within(point, origin, SystemInformation.DragSize)) return;
            dragging = true;
            Play("idle");
        }
        int delta = point.X - anchorX;
        if (Math.Abs(delta) < 3) return;
        anchorX = point.X;
        string direction = delta < 0 ? "running-left" : "running-right";
        if (current != direction) Play(direction);
        pause.Stop();
        pause.Start();
    }

    void Release(bool completed) {
        if (!pressed) return;
        pressed = false;
        Capture = false;
        if (dragging) {
            dragging = false;
            Play("idle");
        } else if (!completed) {
            ScheduleWaiting();
        } else if (secondClick) {
            Play("chasing");
        } else {
            lastClick = origin;
            clickClock.Restart();
            singleClick.Start();
        }
    }

    protected override void Dispose(bool disposing) {
        if (disposing) {
            pressed = false;
            animation.Dispose();
            singleClick.Dispose();
            inactivity.Dispose();
            pause.Dispose();
            foreach (Animation clip in motions.Values) clip.Dispose();
        }
        base.Dispose(disposing);
    }

    [STAThread] static void Main() {
        Application.EnableVisualStyles();
        Application.Run(new IderihaCat());
    }
}
