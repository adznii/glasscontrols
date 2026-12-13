using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace GlassControls
{
    // Shared framed window for every modal. Paints its own glass, owns the
    // button strip, the drag strip and the fade-in, so the three dialogs only
    // describe their content.
    abstract class GlassDialog : Form
    {
        protected class DlgButton
        {
            public RectangleF Rect;
            public string Label = "";
            public int Kind; // 0 primary, 1 secondary, 2 danger, 3 ghost
            public Action Click;
            public float Hover;
        }

        readonly List<DlgButton> _buttons = new List<DlgButton>();
        readonly Timer _timer;
        readonly System.Diagnostics.Stopwatch _clock = System.Diagnostics.Stopwatch.StartNew();
        readonly float _w;
        readonly float _h;
        float _time;
        float _last;
        float _enter;
        float _closeHover;
        float _mouseX = -1000f;
        float _mouseY = -1000f;

        protected string TitleText;
        protected string SubText;
        protected bool EnterCommits = true;
        protected bool ShowCloseButton = true;

        protected float Time { get { return _time; } }
        protected float W { get { return _w; } }
        protected float H { get { return _h; } }

        public GlassDialog(string title, string sub, float logicalWidth, float logicalHeight)
        {
            TitleText = title;
            SubText = sub;
            _w = logicalWidth;
            _h = logicalHeight;

            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Pal.Bg1;
            DoubleBuffered = true;
            KeyPreview = true;
            AutoScaleMode = AutoScaleMode.None;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);

            ClientSize = new Size((int)Math.Round(_w * Ui.Scale), (int)Math.Round(_h * Ui.Scale));
            Opacity = 0;

            _timer = new Timer();
            _timer.Interval = 33;
            _timer.Tick += delegate { Tick(); };
            _timer.Start();
        }

        protected void AddButton(float x, float y, float w, float h, string label, int kind, Action click)
        {
            DlgButton b = new DlgButton();
            b.Rect = new RectangleF(x, y, w, h);
            b.Label = label;
            b.Kind = kind;
            b.Click = click;
            _buttons.Add(b);
        }

        protected RectangleF CloseRect
        {
            get { return new RectangleF(_w - 40f, 12f, 28f, 28f); }
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            ApplyRegion();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (IsHandleCreated) ApplyRegion();
        }

        void ApplyRegion()
        {
            try
            {
                Region old = Region;
                Region = new Region(Ui.Round(new RectangleF(0, 0, ClientSize.Width, ClientSize.Height), 16f * Ui.Scale));
                if (old != null) old.Dispose();
            }
            catch { }
        }

        void Tick()
        {
            if (!Visible || IsDisposed)
            {
                _last = (float)_clock.Elapsed.TotalSeconds;
                return;
            }

            float now = (float)_clock.Elapsed.TotalSeconds;
            float dt = now - _last;
            _last = now;
            _time = now;
            if (dt < 0.001f) dt = 0.001f;
            if (dt > 0.05f) dt = 0.05f;

            _enter = Anim.Smooth(_enter, 1f, 0.075f, dt);
            Opacity = Anim.Clamp01(_enter);
            if (_enter > 0.998f) Opacity = 1;

            float targetClose = ShowCloseButton && CloseRect.Contains(_mouseX, _mouseY) ? 1f : 0f;
            _closeHover = Anim.Smooth(_closeHover, targetClose, 0.07f, dt);

            for (int i = 0; i < _buttons.Count; i++)
            {
                DlgButton b = _buttons[i];
                float t = b.Rect.Contains(_mouseX, _mouseY) ? 1f : 0f;
                b.Hover = Anim.Smooth(b.Hover, t, 0.06f, dt);
            }

            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            g.ScaleTransform(Ui.Scale, Ui.Scale);
            g.TranslateTransform(0f, (1f - _enter) * 10f);

            float a = Math.Max(0.001f, _enter);
            DrawBackdrop(g, a);

            Ui.Text(g, TitleText, Ui.Semi(15f), Pal.Text, 28f, 20f, a);
            Ui.Text(g, SubText, Ui.Reg(10.5f), Pal.Sub, 28f, 43f, a);

            if (ShowCloseButton) DrawClose(g, a);

            g.SetClip(new RectangleF(24f, 64f, _w - 48f, _h - 64f - 70f));
            OnPaintContent(g, a);
            g.ResetClip();

            for (int i = 0; i < _buttons.Count; i++)
                DrawButton(g, _buttons[i], a);

            Ui.StrokeRound(g, new RectangleF(0.5f, 0.5f, _w - 1f, _h - 1f), 16f,
                Color.FromArgb((int)(46f * a), 255, 255, 255), 1f);
        }

        void DrawBackdrop(Graphics g, float a)
        {
            using (LinearGradientBrush bg = new LinearGradientBrush(
                new RectangleF(-2, -2, _w + 4, _h + 4),
                Color.FromArgb(23, 29, 41), Color.FromArgb(8, 10, 16), 90f))
            {
                g.FillRectangle(bg, -2, -2, _w + 4, _h + 4);
            }

            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddEllipse(new RectangleF(-120f, -150f, 360f, 340f));
                using (PathGradientBrush glow = new PathGradientBrush(path))
                {
                    glow.CenterColor = Color.FromArgb((int)(62f * a), Pal.Accent.R, Pal.Accent.G, Pal.Accent.B);
                    glow.SurroundColors = new Color[] { Color.FromArgb(0, Pal.Accent.R, Pal.Accent.G, Pal.Accent.B) };
                    glow.FocusScales = new PointF(0.1f, 0.1f);
                    g.FillPath(glow, path);
                }
            }

            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddEllipse(new RectangleF(_w - 260f, _h - 220f, 340f, 300f));
                using (PathGradientBrush glow = new PathGradientBrush(path))
                {
                    glow.CenterColor = Color.FromArgb((int)(30f * a), Pal.Cyan.R, Pal.Cyan.G, Pal.Cyan.B);
                    glow.SurroundColors = new Color[] { Color.FromArgb(0, Pal.Cyan.R, Pal.Cyan.G, Pal.Cyan.B) };
                    glow.FocusScales = new PointF(0.12f, 0.12f);
                    g.FillPath(glow, path);
                }
            }

            using (LinearGradientBrush shade = new LinearGradientBrush(
                new RectangleF(0, _h - 120f, _w, 120f), Color.FromArgb(0, 0, 0, 0), Color.FromArgb(90, 0, 0, 0), 90f))
            {
                g.FillRectangle(shade, 0, _h - 120f, _w, 120f);
            }
        }

        void DrawClose(Graphics g, float a)
        {
            RectangleF r = CloseRect;
            float h = _closeHover;
            Ui.FillRound(g, r, 8f, Color.FromArgb((int)((10f + 22f * h) * a), 255, 255, 255));
            Icons.Draw(g, "close", new RectangleF(r.X + 7f, r.Y + 7f, r.Width - 14f, r.Height - 14f),
                Pal.Text, (0.55f + 0.4f * h) * a);
        }

        void DrawButton(Graphics g, DlgButton b, float a)
        {
            float hv = b.Hover;
            RectangleF r = b.Rect;
            float radius = 10f;

            if (b.Kind == 0)
            {
                if (hv > 0.01f)
                    Ui.FillRound(g, new RectangleF(r.X - 2f, r.Y - 2f, r.Width + 4f, r.Height + 4f), radius + 2f,
                        Color.FromArgb((int)(20f * hv * a), Pal.Accent.R, Pal.Accent.G, Pal.Accent.B));

                using (LinearGradientBrush brush = new LinearGradientBrush(r,
                    Anim.Lerp(Pal.AccentHi, Color.White, 0.10f * hv),
                    Anim.Lerp(Pal.Accent, Color.White, 0.05f * hv), 90f))
                using (GraphicsPath p = Ui.Round(r, radius))
                    g.FillPath(brush, p);
                Ui.TextCenter(g, b.Label, Ui.Semi(11.5f), Pal.Text, r, a);
            }
            else if (b.Kind == 1)
            {
                Ui.FillRound(g, r, radius, Color.FromArgb((int)((12f + 16f * hv) * a), 255, 255, 255));
                Ui.StrokeRound(g, new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1f, r.Height - 1f), radius,
                    Color.FromArgb((int)((28f + 34f * hv) * a), 255, 255, 255), 1f);
                Ui.TextCenter(g, b.Label, Ui.Semi(11f), Anim.Lerp(Pal.Sub, Pal.Text, 0.35f + 0.65f * hv), r, a);
            }
            else if (b.Kind == 2)
            {
                if (hv > 0.01f)
                    Ui.FillRound(g, new RectangleF(r.X - 2f, r.Y - 2f, r.Width + 4f, r.Height + 4f), radius + 2f,
                        Color.FromArgb((int)(22f * hv * a), Pal.Danger.R, Pal.Danger.G, Pal.Danger.B));

                using (LinearGradientBrush brush = new LinearGradientBrush(r,
                    Anim.Lerp(Color.FromArgb(236, 93, 112), Color.FromArgb(255, 126, 142), hv),
                    Anim.Lerp(Color.FromArgb(204, 64, 88), Color.FromArgb(232, 82, 110), hv), 90f))
                using (GraphicsPath p = Ui.Round(r, radius))
                    g.FillPath(brush, p);
                Ui.TextCenter(g, b.Label, Ui.Semi(11.5f), Color.White, r, a);
            }
            else
            {
                Ui.TextCenter(g, b.Label, Ui.Reg(10.5f), Anim.Lerp(Pal.Muted, Pal.Text, hv), r, a);
            }
        }

        protected abstract void OnPaintContent(Graphics g, float a);

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            _mouseX = e.X / Ui.Scale;
            _mouseY = e.Y / Ui.Scale;
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _mouseX = -1000f;
            _mouseY = -1000f;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;

            float x = e.X / Ui.Scale;
            float y = e.Y / Ui.Scale;

            if (ShowCloseButton && CloseRect.Contains(x, y))
            {
                Close();
                return;
            }

            if (y < 54f)
            {
                Native.ReleaseCapture();
                Native.SendMessage(Handle, 0x00A1, (IntPtr)Native.HTCAPTION, IntPtr.Zero);
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left) return;

            float x = e.X / Ui.Scale;
            float y = e.Y / Ui.Scale;

            for (int i = 0; i < _buttons.Count; i++)
            {
                if (!_buttons[i].Rect.Contains(x, y)) continue;
                Action click = _buttons[i].Click;
                if (click != null) click();
                return;
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape)
            {
                e.Handled = true;
                Close();
                return;
            }
            if (EnterCommits && (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Return))
            {
                e.Handled = true;
                Accept();
            }
        }

        protected virtual void Accept()
        {
            for (int i = 0; i < _buttons.Count; i++)
            {
                if (_buttons[i].Kind != 0) continue;
                Action click = _buttons[i].Click;
                if (click != null) click();
                return;
            }
            Close();
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _timer.Stop();
            _timer.Dispose();
            base.OnFormClosed(e);
        }
    }

    // Keycap chrome shared by the dialogs and the main surface.
    static class Caps
    {
        public static void Draw(Graphics g, RectangleF r, string text, Color tint, float emphasis)
        {
            float radius = Math.Min(8f, r.Height * 0.28f);
            Ui.FillRound(g, new RectangleF(r.X + 0.5f, r.Y + 2f, r.Width, r.Height), radius, Color.FromArgb(48, 0, 0, 0));
            using (LinearGradientBrush face = new LinearGradientBrush(
                new RectangleF(r.X, r.Y, r.Width, Math.Max(r.Height, 2f)),
                Color.FromArgb(36, 255, 255, 255), Color.FromArgb(12, 255, 255, 255), 90f))
            using (GraphicsPath p = Ui.Round(r, radius))
                g.FillPath(face, p);

            Ui.FillRound(g, new RectangleF(r.X, r.Y, r.Width, 1.4f), 0.7f, Color.FromArgb(34, 255, 255, 255));
            Ui.StrokeRound(g, new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1f, r.Height - 1f), radius,
                Color.FromArgb((int)(32f + 46f * emphasis), tint.R, tint.G, tint.B), 1f);

            Font font = text.Length > 6 ? Ui.Semi(8.6f) : (text.Length > 3 ? Ui.Semi(10f) : Ui.Semi(11.5f));
            Ui.TextCenter(g, text, font, Color.FromArgb(248, 250, 255), r, 1f);
        }
    }

    // -------------------------------------------------------------- capture form
    class CaptureForm : GlassDialog
    {
        readonly int _action;
        readonly int _current;
        readonly int _defaultVk;

        public bool Accepted;
        public int ResultVk;

        float _warnAt = -100f;
        bool _closing;

        public CaptureForm(int action, int currentVk, int defaultVk)
            : base("Asignar tecla", "Elige el atajo que ejecutará esta acción.", 460f, 326f)
        {
            _action = action;
            _current = currentVk;
            _defaultVk = defaultVk;
            EnterCommits = false;

            AddButton(30f, 262f, 96f, 40f, "Cancelar", 3, delegate { Close(); });
            AddButton(292f, 262f, 136f, 40f, "Restablecer", 1, delegate
            {
                Accepted = true;
                ResultVk = _defaultVk;
                Close();
            });
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            KeyHook.CaptureKey += OnCaptureKey;
            Activate();
            Focus();
        }

        void OnCaptureKey(int vk)
        {
            if (_closing) return;

            if (vk == 0x1B) // Esc
            {
                _closing = true;
                BeginInvoke(new Action(Close));
                return;
            }

            if (vk == 0x78) // F9
            {
                _warnAt = Time;
                Invalidate();
                return;
            }

            _closing = true;
            Accepted = true;
            ResultVk = vk;
            try { BeginInvoke(new Action(Close)); }
            catch { Close(); }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            KeyHook.CaptureKey -= OnCaptureKey;
            base.OnFormClosed(e);
        }

        protected override void OnPaintContent(Graphics g, float a)
        {
            Ui.Text(g, Actions.Names[_action], Ui.Semi(20f), Pal.Text, 30f, 80f, a);
            Ui.Text(g, Actions.Hints[_action], Ui.Reg(10.5f), Pal.Sub, 30f, 110f, a);

            RectangleF box = new RectangleF(30f, 136f, 400f, 84f);
            float pulse = Anim.Wave(Time, 1.8f, 0f);
            bool warn = Time - _warnAt < 2.4f;

            Ui.FillRound(g, box, 14f, Color.FromArgb((int)((16f + 4f * pulse) * a), 255, 255, 255));
            Ui.StrokeRound(g, new RectangleF(box.X + 0.5f, box.Y + 0.5f, box.Width - 1f, box.Height - 1f), 14f,
                warn
                    ? Color.FromArgb((int)((70f + 60f * pulse) * a), Pal.Danger.R, Pal.Danger.G, Pal.Danger.B)
                    : Color.FromArgb((int)((44f + 32f * pulse) * a), Pal.Accent.R, Pal.Accent.G, Pal.Accent.B), 1.2f);

            Caps.Draw(g, new RectangleF(196f, 148f, 68f, 40f), KeyText.Of(_current), Pal.Accent, 0.5f + 0.5f * pulse);
            Ui.TextCenter(g, warn ? "Tecla reservada" : "Pulsa una tecla", Ui.Reg(9f),
                warn ? Pal.Danger : Pal.Muted, new RectangleF(30f, 192f, 400f, 20f), a);

            if (warn)
            {
                Icons.Draw(g, "info", new RectangleF(32f, 230f, 14f, 14f), Pal.Danger, a);
                Ui.Text(g, "F9 activa o pausa el remapeo y no se puede asignar.", Ui.Reg(9.5f), Pal.Danger, 54f, 230f, a);
            }
            else
            {
                Ui.Text(g, Loc.F("Predeterminada: {0}", Loc.Tr(KeyText.Of(_defaultVk))), Ui.Reg(9.5f), Pal.Muted, 32f, 231f, a);
                Ui.TextRight(g, "Esc cancela", Ui.Reg(9.5f), Pal.Muted, 428f, 231f, a);
            }
        }
    }

    // ------------------------------------------------------------ text input form
    class TextInputForm : GlassDialog
    {
        readonly string _initial;
        string _text;
        int _caret;
        string _error = "";
        readonly StringFormat _leftCenter = new StringFormat();

        public string ResultName;

        public TextInputForm(string title, string sub, string initial)
            : base(title, sub, 440f, 262f)
        {
            _initial = initial ?? "";
            _text = _initial;
            _caret = _text.Length;
            EnterCommits = true;

            _leftCenter.LineAlignment = StringAlignment.Center;

            AddButton(32f, 198f, 110f, 40f, "Cancelar", 1, delegate { Close(); });
            AddButton(292f, 198f, 116f, 40f, "Guardar", 0, Accept);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            Activate();
            Focus();
        }

        protected override void OnPaintContent(Graphics g, float a)
        {
            Ui.TextSpaced(g, "NOMBRE", Ui.Semi(8.5f), Pal.Muted, 32f, 78f, 1.6f, a);

            RectangleF field = new RectangleF(32f, 96f, 376f, 50f);
            Ui.FillRound(g, field, 12f, Color.FromArgb((int)(14f * a), 255, 255, 255));
            Ui.StrokeRound(g, new RectangleF(field.X + 0.5f, field.Y + 0.5f, field.Width - 1f, field.Height - 1f), 12f,
                Color.FromArgb((int)((70f + 20f * Anim.Wave(Time, 2.6f, 0f)) * a), Pal.Accent.R, Pal.Accent.G, Pal.Accent.B), 1.2f);

            Font font = Ui.Reg(13f);
            float maxW = field.Width - 32f;
            float tw = Ui.Width(g, _text, font);
            float shift = Math.Max(0f, tw - maxW);
            float baseY = field.Y + (field.Height - Ui.Height(g, _text, font)) * 0.5f;

            RectangleF clip = new RectangleF(field.X + 16f, field.Y + 4f, field.Width - 32f, field.Height - 8f);
            Region old = g.Clip;
            g.SetClip(clip, CombineMode.Intersect);
            if (_text.Length == 0)
            {
                Ui.Text(g, "Nombre del perfil", font, Pal.Muted, field.X + 16f, baseY, a * 0.8f);
            }
            else
            {
                using (SolidBrush b = new SolidBrush(Anim.Alpha(Pal.Text, a)))
                    g.DrawString(_text, font, b, field.X + 16f - shift, baseY);
            }
            g.Clip = old;

            if (((int)(Time * 2.0f)) % 2 == 0 && _text.Length > 0 || (_text.Length == 0 && ((int)(Time * 2.0f)) % 2 == 0))
            {
                float caretX = field.X + 16f + tw - shift + 1f;
                using (Pen pen = new Pen(Color.FromArgb((int)(220f * a), Pal.AccentHi.R, Pal.AccentHi.G, Pal.AccentHi.B), 1.4f))
                    g.DrawLine(pen, caretX, field.Y + 14f, caretX, field.Bottom - 14f);
            }

            if (_error.Length > 0)
            {
                Icons.Draw(g, "info", new RectangleF(32f, 154f, 13f, 13f), Pal.Danger, a);
                Ui.Text(g, _error, Ui.Reg(9.5f), Pal.Danger, 52f, 153f, a);
            }
            else
            {
                Ui.Text(g, "Máximo 22 caracteres. Se guarda al instante.", Ui.Reg(9.5f), Pal.Muted, 32f, 153f, a);
            }
        }

        protected override void Accept()
        {
            string clean = Profile.CleanName(_text);
            if (clean.Length == 0)
            {
                _error = "Escribe un nombre para el perfil.";
                Invalidate();
                return;
            }
            ResultName = clean;
            DialogResult = DialogResult.OK;
            Close();
        }

        void Insert(string s)
        {
            if (string.IsNullOrEmpty(s)) return;
            string clean = "";
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (char.IsControl(c)) clean += ' ';
                else clean += c;
            }
            if (clean.Length == 0) return;

            int room = 22 - _text.Length;
            if (room <= 0) return;
            if (clean.Length > room) clean = clean.Substring(0, room);

            _text = _text.Substring(0, _caret) + clean + _text.Substring(_caret);
            _caret += clean.Length;
            _error = "";
        }

        protected override void OnKeyPress(KeyPressEventArgs e)
        {
            base.OnKeyPress(e);
            if (e.KeyChar == '\r' || e.KeyChar == '\n') return;
            if (char.IsControl(e.KeyChar) && e.KeyChar != '\b') return;
            if (e.KeyChar == '\b')
            {
                e.Handled = true;
                if (_caret > 0)
                {
                    _text = _text.Remove(_caret - 1, 1);
                    _caret--;
                    _error = "";
                }
                return;
            }
            e.Handled = true;
            Insert(e.KeyChar.ToString());
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.Control && e.KeyCode == Keys.V)
            {
                e.Handled = true;
                e.SuppressKeyPress = true;
                try
                {
                    if (Clipboard.ContainsText()) Insert(Clipboard.GetText());
                }
                catch { }
                return;
            }
            if (e.KeyCode == Keys.Left)
            {
                e.Handled = true;
                if (_caret > 0) _caret--;
                return;
            }
            if (e.KeyCode == Keys.Right)
            {
                e.Handled = true;
                if (_caret < _text.Length) _caret++;
                return;
            }
            if (e.KeyCode == Keys.Home) { e.Handled = true; _caret = 0; return; }
            if (e.KeyCode == Keys.End) { e.Handled = true; _caret = _text.Length; return; }
            if (e.KeyCode == Keys.Delete)
            {
                e.Handled = true;
                if (_caret < _text.Length)
                {
                    _text = _text.Remove(_caret, 1);
                    _error = "";
                }
                return;
            }
            if (e.KeyCode == Keys.Back)
            {
                e.Handled = true;
                return; // handled in KeyPress
            }
            base.OnKeyDown(e);
        }
    }

    // --------------------------------------------------------------- confirm form
    class ConfirmForm : GlassDialog
    {
        readonly string _profileName;
        public bool Confirmed;

        public ConfirmForm(string profileName)
            : base("Eliminar perfil", "La acción no se puede deshacer.", 440f, 252f)
        {
            _profileName = profileName;
            EnterCommits = false;

            AddButton(32f, 188f, 116f, 40f, "Cancelar", 1, delegate { Close(); });
            AddButton(272f, 188f, 136f, 40f, "Eliminar", 2, delegate
            {
                Confirmed = true;
                Close();
            });
        }

        protected override void OnPaintContent(Graphics g, float a)
        {
            float x = 30f;
            float y = 76f;
            float maxW = 380f;

            Ui.Text(g, Loc.F("¿Eliminar «{0}»?", Loc.Raw(_profileName)), Ui.Semi(14f), Pal.Text, x, y, a);
            y += 28f;

            string body = "Se perderán todos sus atajos personalizados. Los demás perfiles no se tocan.";
            Font font = Ui.Reg(10.5f);
            string[] words = body.Split(' ');
            string line = "";
            for (int i = 0; i < words.Length; i++)
            {
                string candidate = line.Length == 0 ? words[i] : line + " " + words[i];
                if (Ui.Width(g, candidate, font) > maxW && line.Length > 0)
                {
                    Ui.Text(g, line, font, Pal.Sub, x, y, a);
                    y += 17f;
                    line = words[i];
                }
                else line = candidate;
            }
            if (line.Length > 0) Ui.Text(g, line, font, Pal.Sub, x, y, a);

            RectangleF badge = new RectangleF(30f, 146f, 380f, 26f);
            Ui.FillRound(g, badge, 8f, Color.FromArgb((int)(12f * a), Pal.Danger.R, Pal.Danger.G, Pal.Danger.B));
            Icons.Draw(g, "info", new RectangleF(40f, 152f, 13f, 13f), Pal.Danger, a);
            Ui.Text(g, "Esta acción elimina el perfil de este equipo.", Ui.Reg(9.2f), Pal.Danger, 60f, 151f, a);
        }
    }
}
