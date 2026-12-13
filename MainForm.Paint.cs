using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace GlassControls
{
    // All main-window drawing. Coordinates are logical; OnPaint applies the
    // DPI scale once, so every number here can be treated as a design pixel.
    partial class MainForm
    {
        static readonly Color[] GroupTints = new Color[] { Pal.Accent, Pal.Cyan, Pal.Rose };
        static readonly string[] GroupIcons = new string[] { "move", "roblox", "camera" };

        bool _paintReady;

        // ------------------------------------------------------------ helpers

        static RectangleF Box(float x, float y, float w, float h)
        {
            return new RectangleF(x, y, w, h);
        }

        static RectangleF Inflate(RectangleF r, float d)
        {
            return new RectangleF(r.X - d, r.Y - d, r.Width + d * 2f, r.Height + d * 2f);
        }

        static RectangleF ScaleAt(RectangleF r, float s)
        {
            float w = r.Width * s;
            float h = r.Height * s;
            return new RectangleF(r.X + (r.Width - w) * 0.5f, r.Y + (r.Height - h) * 0.5f, w, h);
        }

        // ------------------------------------------------------------- paint

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TextRenderingHint = TextRenderingHint.AntiAlias;
            g.Clear(Pal.Bg0);
            g.ScaleTransform(Ui.Scale, Ui.Scale);

            if (!_paintReady)
            {
                _aurora.Init(L.W, L.H);
                _paintReady = true;
            }

            float mx = _mouse.X < -500f ? 0f : Anim.Clamp((_mouse.X / L.W - 0.5f) * 2f, -1f, 1f);
            float my = _mouse.Y < -500f ? 0f : Anim.Clamp((_mouse.Y / L.H - 0.5f) * 2f, -1f, 1f);
            _aurora.Draw(g, _time, mx, my, 0.56f + 0.10f * _toggle + 0.06f * _intro);

            PaintSidebarBase(g);

            GraphicsState st = g.Save();
            g.TranslateTransform(0f, (1f - Anim.OutCubic(_intro)) * 12f);
            PaintSidebar(g);
            PaintHeader(g);
            PaintGroups(g);
            PaintFooter(g);
            PaintChrome(g);
            g.Restore(st);

            PaintSpotlight(g);
            PaintToast(g);
            PaintMenu(g);
        }

        // Soft cursor glow. Very low alpha so it reads as depth, not a lamp.
        void PaintSpotlight(Graphics g)
        {
            if (_mouse.X < -500f) return;
            float r = 280f;
            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddEllipse(_mouse.X - r, _mouse.Y - r, r * 2f, r * 2f);
                using (PathGradientBrush b = new PathGradientBrush(path))
                {
                    b.CenterColor = Color.FromArgb(11, 255, 255, 255);
                    b.SurroundColors = new Color[] { Color.FromArgb(0, 255, 255, 255) };
                    b.CenterPoint = _mouse;
                    g.FillPath(b, path);
                }
            }
        }

        // ----------------------------------------------------------- sidebar

        void PaintSidebarBase(Graphics g)
        {
            RectangleF panel = Box(0f, 0f, L.SidebarW, L.H);
            using (LinearGradientBrush b = new LinearGradientBrush(
                new RectangleF(0f, 0f, L.SidebarW, Math.Max(L.H, 2f)),
                Color.FromArgb(148, 4, 6, 11), Color.FromArgb(56, 6, 8, 13), 0f))
            {
                g.FillRectangle(b, panel);
            }
            using (Pen p = new Pen(Color.FromArgb(18, 255, 255, 255), 1f))
                g.DrawLine(p, L.SidebarW, 0f, L.SidebarW, L.H);
            using (LinearGradientBrush b = new LinearGradientBrush(
                new RectangleF(L.SidebarW, 0f, 60f, Math.Max(L.H, 2f)),
                Color.FromArgb(30, 0, 0, 0), Color.FromArgb(0, 0, 0, 0), 0f))
            {
                g.FillRectangle(b, L.SidebarW, 0f, 60f, L.H);
            }
        }

        void PaintSidebar(Graphics g)
        {
            PaintBrand(g);
            PaintProfileList(g);
            PaintNewButton(g);
            PaintInfoCard(g);
            PaintToggleCard(g);
        }

        void PaintBrand(Graphics g)
        {
            RectangleF tile = Box(20f, 24f, 40f, 40f);
            Ui.Shadow(g, tile, 12f, 1f);
            using (LinearGradientBrush b = new LinearGradientBrush(
                new RectangleF(tile.X, tile.Y, tile.Width, Math.Max(tile.Height, 2f)),
                Pal.Accent, Pal.Cyan, 52f))
            using (GraphicsPath p = Ui.Round(tile, 12f))
                g.FillPath(b, p);
            Ui.FillRound(g, Box(tile.X, tile.Y, tile.Width, 1.4f), 0.7f, Color.FromArgb(70, 255, 255, 255));

            // A slow sheen swipe, once every few seconds.
            float phase = _time % 5.2f;
            if (phase < 1.15f && _intro > 0.4f)
            {
                float t = phase / 1.15f;
                float sx = tile.X - 16f + (tile.Width + 36f) * t;
                GraphicsState shine = g.Save();
                using (GraphicsPath clip = Ui.Round(tile, 12f)) g.SetClip(clip);
                using (SolidBrush sb = new SolidBrush(Color.FromArgb(56, 255, 255, 255)))
                    g.FillPolygon(sb, new PointF[]
                    {
                        new PointF(sx, tile.Y), new PointF(sx + 7f, tile.Y),
                        new PointF(sx - 5f, tile.Bottom), new PointF(sx - 12f, tile.Bottom)
                    });
                g.Restore(shine);
            }

            Icons.Draw(g, "roblox", Box(tile.X + 11f, tile.Y + 11f, 18f, 18f), Color.White, 0.97f);

            Ui.Text(g, "Glass Controls", Ui.Semi(15.5f), Pal.Text, 74f, 29f, 1f);
            Ui.TextSpaced(g, "ROBLOX · TECLADO", Ui.Semi(7.2f), Pal.Muted, 75f, 51f, 1.35f, 1f);
        }

        void PaintProfileList(Graphics g)
        {
            Ui.TextSpaced(g, "PERFILES", Ui.Semi(8f), Pal.Muted, L.ProfilesX + 2f, 95f, 1.6f, 0.95f);
            Ui.TextRight(g, _state.Profiles.Count + " / 12", Ui.Semi(8.2f), Pal.Muted,
                L.ProfilesX + L.ProfileW - 2f, 95f, 0.9f);

            RectangleF list = ProfileListRect();
            GraphicsState st = g.Save();
            g.SetClip(list, CombineMode.Intersect);

            for (int i = 0; i < _state.Profiles.Count && i < 12; i++)
            {
                float y = L.ProfilesY + i * L.ProfilePitch - _scroll;
                if (y + L.ProfileH < L.ProfilesY - 6f || y > L.ProfilesY + L.ListH + 6f) continue;
                PaintProfileCard(g, i, Box(L.ProfilesX, y, L.ProfileW, L.ProfileH));
            }

            g.Restore(st);

            if (ScrollMax > 0.5f)
            {
                float content = _state.Profiles.Count * L.ProfilePitch - 8f;
                float trackH = L.ListH - 8f;
                float th = Math.Max(30f, trackH * L.ListH / content);
                float ty = L.ProfilesY + 4f + (_scroll / ScrollMax) * (trackH - th);
                Ui.FillRound(g, Box(L.ProfilesX + L.ProfileW + 6f, L.ProfilesY + 4f, 3f, trackH), 1.5f,
                    Color.FromArgb(18, 255, 255, 255));
                Ui.FillRound(g, Box(L.ProfilesX + L.ProfileW + 6f, ty, 3f, th), 1.5f,
                    Color.FromArgb(56, 255, 255, 255));
            }
        }

        void PaintProfileCard(Graphics g, int index, RectangleF r)
        {
            Profile p = _state.Profiles[index];
            bool sel = index == _state.Selected;
            float hv = _profileHover[index];
            Color tint = Pal.ProfileTints[index % Pal.ProfileTints.Length];
            r.Y -= hv * 1.5f;

            if (sel)
                Ui.FillRound(g, Inflate(r, 2f), 14f, Color.FromArgb(20, tint));

            Ui.FillRound(g, r, 12f, Color.FromArgb(sel ? 56 : 30, 9, 12, 19));
            Ui.FillRound(g, r, 12f, Color.FromArgb((int)((sel ? 30f : 8f + 22f * hv)), tint));
            Ui.FillRound(g, Box(r.X, r.Y, r.Width, 1.2f), 0.6f,
                Color.FromArgb(sel ? 34 : 14, 255, 255, 255));
            Ui.StrokeRound(g, new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1f, r.Height - 1f), 12f,
                Color.FromArgb((int)((sel ? 96f : 24f + 46f * hv)), tint), 1f);

            RectangleF av = Box(r.X + 12f, r.Y + 14f, 30f, 30f);
            Ui.FillRound(g, av, 9f, Color.FromArgb((int)((sel ? 54f : 26f) + 26f * hv), tint));
            Ui.StrokeRound(g, av, 9f, Color.FromArgb((int)((sel ? 120f : 44f) + 56f * hv), tint), 1f);
            Ui.TextCenter(g, (index + 1).ToString(), Ui.Semi(9f),
                sel ? Color.FromArgb(250, 252, 255) : Anim.Lerp(Pal.Sub, Pal.Text, hv), av, 0.95f);

            Font nameFont = Ui.Semi(11.5f);
            Ui.Text(g, Ui.Ellipsize(g, Loc.Raw(p.Name), nameFont, 152f), nameFont,
                Anim.Lerp(Pal.Sub, Pal.Text, sel ? 1f : 0.25f + 0.5f * hv),
                r.X + 52f, r.Y + 12f, 1f);

            Ui.Text(g, sel ? "En uso · 12 teclas" : Loc.F("Perfil {0}", index + 1), Ui.Reg(8.6f),
                sel ? Anim.Alpha(tint, 0.95f) : Pal.Muted, r.X + 52f, r.Y + 32f, 1f);

            Icons.Draw(g, sel ? "check" : "arrowRight",
                Box(r.Right - 32f, r.Y + 22f, 15f, 15f), tint,
                sel ? 0.95f : 0.22f + 0.55f * hv);
        }

        void PaintNewButton(Graphics g)
        {
            float hv = _newHover;
            float press = _newPress;
            RectangleF r = NewRect();
            r.Y += 1.5f * press;

            Ui.FillRound(g, r, 12f, Color.FromArgb(30, 9, 12, 19));
            Ui.FillRound(g, r, 12f, Color.FromArgb((int)((10f + 26f * hv) * (1f - 0.3f * press)), Pal.Accent));
            Ui.StrokeRound(g, new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1f, r.Height - 1f), 12f,
                Color.FromArgb((int)((26f + 60f * hv) * (1f - 0.3f * press)), Pal.Accent), 1f);

            RectangleF tile = Box(r.X + 14f, r.Y + 10f, 24f, 24f);
            Ui.FillRound(g, tile, 8f, Color.FromArgb((int)(40f + 30f * hv), Pal.Accent));
            Ui.StrokeRound(g, tile, 8f, Color.FromArgb((int)(90f + 50f * hv), Pal.AccentHi), 1f);
            Icons.Draw(g, "plus", Box(tile.X + 6f, tile.Y + 6f, 12f, 12f), Color.White, 0.95f);

            Ui.Text(g, "Nuevo perfil", Ui.Semi(10.8f), Pal.Text, r.X + 48f, r.Y + 13f, 0.96f);
            Ui.TextRight(g, "máx. 12", Ui.Reg(7.6f), Pal.Muted, r.Right - 14f, r.Y + 16f, 0.8f);
        }

        void PaintInfoCard(Graphics g)
        {
            RectangleF r = Box(L.InfoX, L.InfoY, L.InfoW, L.InfoH);
            Ui.Glass(g, r, 14f, 1f);

            Icons.Draw(g, "info", Box(r.X + 14f, r.Y + 13f, 15f, 15f), Pal.Sub, 0.9f);
            Ui.Text(g, "Cómo funciona", Ui.Semi(10f), Pal.Text, r.X + 36f, r.Y + 12f, 0.95f);

            string[] lines = new string[]
            {
                "Solo actúa con Roblox al frente.",
                "Pulsa F9 para activar o pausar.",
                "Clic en una tecla para cambiarla."
            };
            Font body = Ui.Reg(8.6f);
            for (int i = 0; i < lines.Length; i++)
            {
                float y = r.Y + 38f + i * 22f;
                Ui.Dot(g, r.X + 18f, y + 6f, 2.1f, Pal.AccentHi, 0.75f);
                Ui.Text(g, lines[i], body, Pal.Sub, r.X + 26f, y, 0.92f);
            }
        }

        void PaintToggleCard(Graphics g)
        {
            float hv = _toggleHover;
            float press = _togglePress;
            RectangleF r = ToggleRect();
            r.Y += 1f * press;

            Ui.Glass(g, r, 14f, 1f);
            if (hv > 0.01f)
                Ui.StrokeRound(g, new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1f, r.Height - 1f), 14f,
                    Color.FromArgb((int)(34f * hv), Pal.ProfileTints[2]), 1f);

            bool on = _state.Enabled;
            Color dot = on ? Pal.Green : Pal.Amber;
            if (on)
                Ui.GlowDot(g, r.X + 24f, r.Y + 25f, 3f, dot, 1f, 0.55f + 0.45f * Anim.Wave(_time, 2.6f, 0f));
            else
                Ui.Dot(g, r.X + 24f, r.Y + 25f, 3f, dot, 0.9f);

            Ui.Text(g, on ? "Remapeo activo" : "Remapeo en pausa", Ui.Semi(11.8f), Pal.Text,
                r.X + 35f, r.Y + 17f, 0.96f);
            Ui.Text(g, on ? "Atajo global: F9" : "F9 para reanudar", Ui.Reg(8.4f), Pal.Muted,
                r.X + 35f, r.Y + 39f, 0.9f);

            RectangleF track = Box(r.Right - 16f - 56f, r.Y + 33f, 56f, 30f);
            float t = _toggle;
            Color tc = Anim.Lerp(Color.FromArgb(120, 132, 152), Pal.Green, t);

            if (_togglePulse > 0.01f && t > 0.01f)
                Ui.FillRound(g, Inflate(track, 4f + 5f * _togglePulse), 18f,
                    Color.FromArgb((int)(26f * _togglePulse * t), Pal.Green));

            Ui.FillRound(g, track, 15f, Color.FromArgb((int)(26f + 28f * t), tc));
            Ui.StrokeRound(g, new RectangleF(track.X + 0.5f, track.Y + 0.5f, track.Width - 1f, track.Height - 1f), 15f,
                Color.FromArgb((int)(42f + 70f * t), tc), 1f);

            float kd = 24f;
            float kx = track.X + 3f + (track.Width - 6f - kd) * t;
            float ky = track.Y + 3f;
            RectangleF knob = Box(kx, ky, kd, kd);
            Ui.FillRound(g, new RectangleF(knob.X + 0.5f, knob.Y + 2f, knob.Width, knob.Height), kd * 0.5f,
                Color.FromArgb(70, 0, 0, 0));
            using (LinearGradientBrush b = new LinearGradientBrush(
                new RectangleF(knob.X, knob.Y, Math.Max(knob.Width, 2f), Math.Max(knob.Height, 2f)),
                Color.FromArgb(252, 252, 255), Color.FromArgb(210, 216, 228), 90f))
            using (GraphicsPath p = Ui.Round(knob, kd * 0.5f))
                g.FillPath(b, p);
            Ui.Dot(g, kx + kd * 0.5f, ky + kd * 0.5f, 2.4f,
                Anim.Lerp(Color.FromArgb(150, 158, 176), Pal.Green, t), 0.9f);
        }

        // ------------------------------------------------------------ header

        void PaintHeader(Graphics g)
        {
            string title = Loc.F("Perfil «{0}»", Loc.Raw(ActiveProfile.Name));
            Ui.Text(g, Ui.Ellipsize(g, title, Ui.Semi(20f), 372f), Ui.Semi(20f), Pal.Text, L.ContentX, 22f, 1f);
            Ui.Text(g, "Clic en una tecla para cambiarla · F9 activa o pausa", Ui.Reg(9.4f), Pal.Sub,
                L.ContentX, 55f, 0.92f);

            RectangleF lang = Box(L.LangX, L.LangY, L.LangW, L.LangH);
            float lh = _langHover;
            Ui.FillRound(g, lang, 12f, Color.FromArgb((int)(8f + 24f * lh), 255, 255, 255));
            Ui.StrokeRound(g, new RectangleF(lang.X + 0.5f, lang.Y + 0.5f, lang.Width - 1f, lang.Height - 1f),
                12f, Color.FromArgb((int)(22f + 60f * lh), 255, 255, 255), 1f);
            Icons.Draw(g, "globe", Box(lang.X + 8f, lang.Y + 11f, 16f, 16f),
                Anim.Lerp(Pal.Sub, Pal.Text, lh), 0.92f);
            Ui.Text(g, Loc.Codes[Loc.Index].ToUpperInvariant(), Ui.Semi(8f),
                Anim.Lerp(Pal.Muted, Pal.Text, lh), lang.X + 27f, lang.Y + 15f, 0.95f);

            RectangleF pill = Box(L.StatusX, L.StatusY, L.StatusW, L.StatusH);
            Ui.Glass(g, pill, 19f, 1f);

            bool on = _state.Enabled;
            bool running = _engine.RobloxRunning;
            bool fg = _engine.RobloxForeground;
            Color dot;
            string label;
            float pulse = 0.5f + 0.5f * Anim.Wave(_time, 2.2f, 0f);

            if (!on) { dot = Pal.Amber; label = "Remapeo en pausa"; pulse = 1f; }
            else if (fg) { dot = Pal.Green; label = "Remapeo en vivo"; }
            else if (running) { dot = Pal.Amber; label = "Roblox en segundo plano"; }
            else { dot = Pal.Rose; label = "Roblox no está abierto"; pulse = 1f; }

            if (fg && on)
                Ui.GlowDot(g, pill.X + 22f, pill.Y + 19f, 3.4f, dot, 1f, pulse);
            else
                Ui.Dot(g, pill.X + 22f, pill.Y + 19f, 3.4f, dot, 0.95f);

            Ui.Text(g, label, Ui.Semi(9.4f), Anim.Lerp(Pal.Sub, Pal.Text, 0.55f), pill.X + 34f, pill.Y + 10f, 1f);

            RectangleF chip = Box(pill.Right - 46f, pill.Y + 9f, 32f, 20f);
            Ui.FillRound(g, chip, 6f, Color.FromArgb(24, 255, 255, 255));
            Ui.StrokeRound(g, chip, 6f, Color.FromArgb(36, 255, 255, 255), 1f);
            Ui.TextCenter(g, "F9", Ui.Semi(8.2f), Pal.Sub, chip, 0.95f);
        }

        // ------------------------------------------------------------ groups

        void PaintGroups(Graphics g)
        {
            for (int gi = 0; gi < 3; gi++)
                PaintGroupCard(g, gi);
        }

        void PaintGroupCard(Graphics g, int gi)
        {
            float x = L.CardX[gi];
            RectangleF card = Box(x, L.CardY, L.CardW, L.CardH);
            Color tint = GroupTints[gi];

            Ui.Glass(g, card, 16f, 1f);
            Ui.FillRound(g, Box(card.X + 16f, card.Y + 1f, card.Width - 32f, 1.6f), 0.8f,
                Color.FromArgb(70, tint));

            RectangleF iconTile = Box(card.X + 16f, card.Y + 16f, 34f, 34f);
            Ui.FillRound(g, iconTile, 10f, Color.FromArgb(30, tint));
            Ui.StrokeRound(g, iconTile, 10f, Color.FromArgb(64, tint), 1f);
            Icons.Draw(g, GroupIcons[gi], Box(iconTile.X + 8f, iconTile.Y + 8f, 18f, 18f), tint, 0.95f);

            Ui.Text(g, Actions.Groups[gi], Ui.Semi(13f), Pal.Text, card.X + 60f, card.Y + 15f, 1f);
            Ui.Text(g, Actions.GroupHints[gi] + " · 4 teclas", Ui.Reg(8.6f), Pal.Muted, card.X + 60f, card.Y + 35f, 0.9f);
            Ui.TextRight(g, "0" + (gi + 1), Ui.Semi(8.6f), tint, card.Right - 16f, card.Y + 20f, 0.45f);

            using (Pen p = new Pen(Color.FromArgb(14, 255, 255, 255), 1f))
                g.DrawLine(p, card.X + 16f, card.Y + 66f, card.Right - 16f, card.Y + 66f);

            for (int ri = 0; ri < 4; ri++)
                PaintRow(g, gi, ri, gi * 4 + ri);
        }

        void PaintRow(Graphics g, int gi, int ri, int action)
        {
            Color tint = GroupTints[gi];
            float hv = _rowHover[action];
            float press = _rowPress[action];
            float flash = _rowFlash[action];

            float reveal = 1f;
            float sinceSwitch = _time - _profileSwitchAt;
            if (sinceSwitch >= 0f && sinceSwitch < 0.9f)
            {
                float step = sinceSwitch - (gi * 4 + ri) * 0.035f;
                reveal = Anim.OutCubic(Anim.Clamp01(step / 0.32f));
            }
            if (reveal <= 0.01f) return;

            RectangleF r = Box(L.CardX[gi] + L.RowInset,
                L.CardY + L.RowY + ri * L.RowPitch + (1f - reveal) * 12f + press * 2f - hv * 1.5f,
                L.RowW, L.RowH);

            float a = reveal;

            Ui.FillRound(g, r, 12f, Color.FromArgb((int)(24f * a), 9, 12, 19));
            Ui.FillRound(g, r, 12f, Color.FromArgb((int)((10f + 18f * hv) * a), 255, 255, 255));
            if (flash > 0.01f)
                Ui.FillRound(g, r, 12f, Color.FromArgb((int)(26f * flash * a), tint));
            Ui.StrokeRound(g, new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1f, r.Height - 1f), 12f,
                Color.FromArgb((int)((16f + 52f * hv + 50f * flash) * a), tint), 1f);

            if (hv > 0.01f)
                Ui.FillRound(g, Box(r.X + 0.6f, r.Y + 22f, 2.2f, r.Height - 44f), 1.1f,
                    Color.FromArgb((int)(150f * hv * a), tint));

            Profile p = ActiveProfile;
            bool custom = p.Keys[action] != Actions.Defaults[action];
            Font nameFont = Ui.Semi(11.2f);

            // Keycap first so the name can be ellipsized against it.
            string key = KeyText.Of(p.Keys[action]);
            Font keyFont = key.Length > 6 ? Ui.Semi(7.6f) : (key.Length > 3 ? Ui.Semi(8.6f) : Ui.Semi(9.6f));
            float kw = Math.Max(36f, Ui.Width(g, key, keyFont) + 16f);
            if (kw > 108f) kw = 108f;
            float ks = 1f + 0.10f * flash;
            RectangleF kr = ScaleAt(Box(r.Right - 12f - kw, r.Y + 10f, kw, 26f), ks);
            PaintKeycap(g, kr, Ui.Ellipsize(g, key, keyFont, kw - 12f), custom ? tint : Color.FromArgb(160, 170, 190),
                a, 0.35f + 0.5f * hv + 0.4f * flash);

            float nameMax = Math.Max(40f, kr.X - (r.X + 34f) - 8f);
            Icons.Draw(g, "key", Box(r.X + 12f, r.Y + 13f, 16f, 16f), tint, (0.72f + 0.28f * hv) * a);
            Ui.Text(g, Ui.Ellipsize(g, Actions.Names[action], nameFont, nameMax), nameFont,
                Anim.Lerp(Pal.Sub, Pal.Text, 0.55f + 0.45f * hv), r.X + 34f, r.Y + 9f, a);
            Ui.Text(g, Ui.Ellipsize(g, Actions.Hints[action], Ui.Reg(8.2f), nameMax), Ui.Reg(8.2f),
                Pal.Muted, r.X + 34f, r.Y + 29f, 0.9f * a);

            using (Pen pen = new Pen(Color.FromArgb((int)(13f * a), 255, 255, 255), 1f))
                g.DrawLine(pen, r.X + 12f, r.Y + 56f, r.Right - 12f, r.Y + 56f);

            Ui.Dot(g, r.X + 14f, r.Y + 70f, 2f, custom ? tint : Pal.Muted, 0.9f * a);
            Ui.Text(g, custom ? "Personalizada" : "Predeterminada", Ui.Reg(8.2f),
                custom ? Anim.Alpha(tint, 0.95f) : Pal.Muted, r.X + 22f, r.Y + 63f, 0.92f * a);

            Icons.Draw(g, "pencil", Box(r.Right - 26f, r.Y + 64f, 12f, 12f), tint,
                (0.14f + 0.6f * hv) * a);
        }

        void PaintKeycap(Graphics g, RectangleF r, string text, Color tint, float alpha, float emphasis)
        {
            if (alpha <= 0.01f) return;
            float rad = Math.Min(8f, r.Height * 0.3f);

            Ui.FillRound(g, new RectangleF(r.X + 0.5f, r.Y + 2f, r.Width, r.Height), rad,
                Color.FromArgb((int)(50f * alpha), 0, 0, 0));
            using (LinearGradientBrush face = new LinearGradientBrush(
                new RectangleF(r.X, r.Y, Math.Max(r.Width, 2f), Math.Max(r.Height, 2f)),
                Color.FromArgb((int)(42f * alpha), 255, 255, 255),
                Color.FromArgb((int)(13f * alpha), 255, 255, 255), 90f))
            using (GraphicsPath p = Ui.Round(r, rad))
                g.FillPath(face, p);

            Ui.FillRound(g, new RectangleF(r.X, r.Y, r.Width, 1.2f), 0.6f,
                Color.FromArgb((int)(38f * alpha), 255, 255, 255));
            Ui.StrokeRound(g, new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1f, r.Height - 1f), rad,
                Color.FromArgb((int)((36f + 62f * emphasis) * alpha), tint), 1f);

            Font font = text.Length > 6 ? Ui.Semi(7.6f) : (text.Length > 3 ? Ui.Semi(8.6f) : Ui.Semi(9.6f));
            Ui.TextCenter(g, text, font, Color.FromArgb(248, 250, 255), r, alpha);
        }

        // ------------------------------------------------------------ footer

        void PaintFooter(Graphics g)
        {
            RectangleF r = Box(L.FooterX, L.FooterY, L.FooterW, L.FooterH);
            Ui.Glass(g, r, 14f, 1f);

            bool on = _state.Enabled;
            bool running = _engine.RobloxRunning;
            bool fg = _engine.RobloxForeground;
            Color dot;
            string text;

            if (!on) { dot = Pal.Amber; text = "Remapeo en pausa · Pulsa F9 para reanudar."; }
            else if (fg) { dot = Pal.Green; text = Loc.F("Perfil «{0}» activo · Roblox al frente.", Loc.Raw(ActiveProfile.Name)); }
            else if (running) { dot = Pal.Amber; text = "Roblox está abierto. Vuelve al juego para que el perfil actúe."; }
            else { dot = Pal.Rose; text = "Abre Roblox para que el perfil actúe."; }

            Icons.Draw(g, "roblox", Box(r.X + 16f, r.Y + 14f, 18f, 18f), dot, 0.95f);
            Ui.Text(g, Ui.Ellipsize(g, text, Ui.Reg(8.9f), 660f), Ui.Reg(8.9f), Pal.Sub, r.X + 40f, r.Y + 15f, 0.94f);

            RectangleF chip = Box(r.Right - 16f - 30f, r.Y + 12f, 30f, 22f);
            Ui.FillRound(g, chip, 7f, Color.FromArgb(24, 255, 255, 255));
            Ui.StrokeRound(g, chip, 7f, Color.FromArgb(38, 255, 255, 255), 1f);
            Ui.TextCenter(g, "F9", Ui.Semi(8.4f), Pal.Sub, chip, 0.95f);
            Ui.TextRight(g, "Activar / pausar", Ui.Reg(8.4f), Pal.Muted, chip.X - 8f, r.Y + 16f, 0.88f);
        }

        // ------------------------------------------------------------ chrome

        void PaintChrome(Graphics g)
        {
            PaintChromeButton(g, CloseRect(), _closeHover, _pressClose, true);
            PaintChromeButton(g, MinRect(), _minHover, _pressMin, false);
        }

        void PaintChromeButton(Graphics g, RectangleF r, float hover, float press, bool close)
        {
            RectangleF rr = ScaleAt(r, 1f - 0.06f * press);
            if (hover > 0.01f)
                Ui.FillRound(g, Inflate(rr, -0.5f), 15f,
                    Color.FromArgb((int)((close ? 30f : 20f) * hover), close ? Pal.Danger : Color.White));
            Color ic = Anim.Lerp(Pal.Sub, close ? Color.FromArgb(255, 214, 220) : Pal.Text, hover);
            Icons.Draw(g, close ? "close" : "minus", Box(rr.X + 9f, rr.Y + 9f, 12f, 12f), ic, 0.92f);
        }

        // ------------------------------------------------------------- toast

        void PaintToast(Graphics g)
        {
            float a = _toastIn;
            if (a <= 0.01f) return;

            float x = L.ToastX + (1f - a) * 20f;
            float y = L.ToastY + (1f - a) * 7f;
            RectangleF r = Box(x, y, L.ToastW, L.ToastH);

            Ui.Glass(g, r, 14f, a);
            Ui.StrokeRound(g, new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1f, r.Height - 1f), 14f,
                Color.FromArgb((int)(38f * a), 255, 255, 255), 1f);

            Color ic;
            switch (_toastIcon)
            {
                case "key": ic = Pal.AccentHi; break;
                case "check": ic = Pal.Green; break;
                case "plus": ic = Pal.AccentHi; break;
                case "pencil": ic = Pal.Cyan; break;
                case "copy": ic = Pal.Cyan; break;
                case "trash": ic = Pal.Danger; break;
                case "minus": ic = Pal.Amber; break;
                default: ic = Pal.Cyan; break;
            }

            RectangleF tile = Box(r.X + 12f, r.Y + 12f, 26f, 26f);
            Ui.FillRound(g, tile, 9f, Color.FromArgb((int)(34f * a), ic));
            Ui.StrokeRound(g, tile, 9f, Color.FromArgb((int)(70f * a), ic), 1f);
            Icons.Draw(g, _toastIcon, Box(tile.X + 7f, tile.Y + 7f, 12f, 12f), ic, a);

            Ui.Text(g, Ui.Ellipsize(g, _toastText, Ui.Semi(9.6f), L.ToastW - 64f), Ui.Semi(9.6f),
                Pal.Text, r.X + 48f, r.Y + 16f, a);

            float age = _time - _toastAt;
            if (age >= 0f && age < _toastLife)
            {
                float remain = 1f - age / _toastLife;
                Ui.FillRound(g, Box(r.X + 1.5f, r.Bottom - 4f, (r.Width - 3f) * remain, 2f), 1f,
                    Color.FromArgb((int)(110f * a), ic));
            }
        }

        // -------------------------------------------------------------- menu

        void PaintMenu(Graphics g)
        {
            float m = _menuT;
            if (m <= 0.01f) return;

            float s = 0.96f + 0.04f * Anim.OutCubic(m);
            RectangleF rect = MenuBounds();

            GraphicsState st = g.Save();
            g.TranslateTransform(rect.X, rect.Y);
            g.ScaleTransform(s, s);
            g.TranslateTransform(-rect.X, -rect.Y);

            Ui.Shadow(g, rect, 14f, m);
            Ui.FillRound(g, rect, 14f, Color.FromArgb((int)(242f * m), 15, 19, 28));
            Ui.FillRound(g, rect, 14f, Color.FromArgb((int)(20f * m), 255, 255, 255));
            Ui.StrokeRound(g, new RectangleF(rect.X + 0.5f, rect.Y + 0.5f, rect.Width - 1f, rect.Height - 1f), 14f,
                Color.FromArgb((int)(54f * m), 255, 255, 255), 1f);

            bool canCopy = _state.Profiles.Count < ProfileStore.Capacity;
            bool canDelete = _state.Profiles.Count > 1;

            PaintMenuItem(g, 0, "Renombrar", "pencil", m, true);
            PaintMenuItem(g, 1, "Duplicar", "copy", m, canCopy);

            float sepY = _menuY + 6f + L.MenuItemH * 2f + 4.5f;
            using (Pen p = new Pen(Color.FromArgb((int)(18f * m), 255, 255, 255), 1f))
                g.DrawLine(p, _menuX + 12f, sepY, _menuX + L.MenuW - 12f, sepY);

            PaintMenuItem(g, 2, "Eliminar", "trash", m, canDelete);
            g.Restore(st);
        }

        void PaintMenuItem(Graphics g, int index, string label, string icon, float m, bool enabled)
        {
            RectangleF r = MenuItemRect(index);
            bool hover = enabled && _menuHover == index;
            float a = m * (enabled ? 1f : 0.35f);
            Color tint = index == 2 ? Pal.Danger : Pal.AccentHi;

            if (hover)
            {
                Ui.FillRound(g, r, 8f, Color.FromArgb((int)((index == 2 ? 26f : 18f) * m), tint));
                Ui.StrokeRound(g, new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1f, r.Height - 1f), 8f,
                    Color.FromArgb((int)(36f * m), tint), 1f);
            }

            Icons.Draw(g, icon, Box(r.X + 12f, r.Y + 11f, 15f, 15f), index == 2 ? Pal.Danger : Pal.Sub, a);
            Ui.Text(g, label, Ui.Semi(9.6f), index == 2 ? Color.FromArgb(248, 206, 212) : Pal.Text,
                r.X + 38f, r.Y + 10f, a);
        }
    }
}
