using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace GlassControls
{
    // First-run language chooser, also reachable from the header chip. One
    // click commits and closes; the caller only reads Chosen.
    sealed class LanguageForm : GlassDialog
    {
        const float TileW = 190f;
        const float TileH = 58f;
        const float GapX = 12f;
        const float PitchY = 68f;
        const float GridX = 33f;
        const float GridY = 76f;

        readonly bool _allowClose;
        readonly float[] _hover = new float[12];
        readonly Stopwatch _clock = Stopwatch.StartNew();
        readonly Timer _smooth;
        float _last;
        int _hoverIndex = -1;
        bool _chosen;

        public LanguageForm(bool allowClose)
            : base("Idioma · Language", "Elige tu idioma · Choose your language", 660f, 506f)
        {
            _allowClose = allowClose;
            ShowCloseButton = allowClose;
            EnterCommits = false;
            StartPosition = FormStartPosition.CenterScreen;

            _smooth = new Timer();
            _smooth.Interval = 33;
            _smooth.Tick += delegate { HoverTick(); };
            _smooth.Start();
        }

        public bool Chosen { get { return _chosen; } }

        static RectangleF TileRect(int i)
        {
            int col = i % 3;
            int row = i / 3;
            return new RectangleF(GridX + col * (TileW + GapX), GridY + row * PitchY, TileW, TileH);
        }

        static int HitTile(float x, float y)
        {
            for (int i = 0; i < Loc.Codes.Length; i++)
                if (TileRect(i).Contains(x, y)) return i;
            return -1;
        }

        void HoverTick()
        {
            if (!Visible || IsDisposed) return;
            float now = (float)_clock.Elapsed.TotalSeconds;
            float dt = now - _last;
            _last = now;
            if (dt < 0.001f) dt = 0.001f;
            if (dt > 0.05f) dt = 0.05f;

            for (int i = 0; i < _hover.Length; i++)
                _hover[i] = Anim.Smooth(_hover[i], i == _hoverIndex ? 1f : 0f, 0.05f, dt);

            Invalidate();
        }

        void Pick(int i)
        {
            Loc.Save(i);
            _chosen = true;
            Close();
        }

        protected override void OnPaintContent(Graphics g, float a)
        {
            for (int i = 0; i < Loc.Codes.Length; i++)
            {
                float t = Anim.OutCubic(Anim.Clamp01((Time - 0.10f - i * 0.03f) / 0.32f));
                float al = a * t;
                if (al <= 0.002f) continue;

                RectangleF r = TileRect(i);
                r.Y += (1f - t) * 12f;

                float hv = _hover[i];
                bool current = i == Loc.Index;

                if (hv > 0.01f)
                    Ui.FillRound(g, new RectangleF(r.X - 2f, r.Y - 2f, r.Width + 4f, r.Height + 4f), 18f,
                        Color.FromArgb((int)(18f * hv * al), Pal.Accent.R, Pal.Accent.G, Pal.Accent.B));

                int fill = (int)((9f + 17f * hv + (current ? 8f : 0f)) * al);
                Ui.FillRound(g, r, 16f, Color.FromArgb(fill, 255, 255, 255));

                if (current)
                    Ui.FillRound(g, r, 16f,
                        Color.FromArgb((int)(12f * al), Pal.Accent.R, Pal.Accent.G, Pal.Accent.B));

                Color stroke = current
                    ? Color.FromArgb((int)((66f + 44f * hv) * al), Pal.Accent.R, Pal.Accent.G, Pal.Accent.B)
                    : Color.FromArgb((int)((26f + 44f * hv) * al), 255, 255, 255);
                Ui.StrokeRound(g, new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1f, r.Height - 1f),
                    16f, stroke, 1f);

                RectangleF badge = new RectangleF(r.X + 12f, r.Y + (r.Height - 20f) / 2f, 34f, 20f);
                Ui.FillRound(g, badge, 7f,
                    Color.FromArgb((int)((10f + 10f * hv) * al), 255, 255, 255));
                Ui.TextCenter(g, Loc.Codes[i].ToUpperInvariant(), Ui.Semi(8.5f),
                    Anim.Lerp(Pal.Muted, Pal.Text, hv), badge, al);

                string name = Loc.Raw(Loc.Native[i]);
                Ui.TextCenter(g, name, Ui.Semi(15f),
                    Anim.Lerp(Pal.Sub, Pal.Text, 0.25f + 0.75f * hv),
                    new RectangleF(r.X + 50f, r.Y, r.Width - 60f, r.Height), al);

                if (current)
                    Ui.Dot(g, r.Right - 14f, r.Y + 14f, 3f, Pal.Accent, al);
            }

            Ui.TextCenter(g, "Puedes cambiarlo después · You can change it later", Ui.Reg(9f),
                Pal.Muted, new RectangleF(GridX, 348f, TileW * 3f + GapX * 2f, 14f), a * 0.85f);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            _hoverIndex = HitTile(e.X / Ui.Scale, e.Y / Ui.Scale);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hoverIndex = -1;
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left) return;
            int i = HitTile(e.X / Ui.Scale, e.Y / Ui.Scale);
            if (i >= 0) Pick(i);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape && !_allowClose)
            {
                e.Handled = true;
                return;
            }
            base.OnKeyDown(e);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _smooth.Stop();
            _smooth.Dispose();
            base.OnFormClosed(e);
        }
    }
}
