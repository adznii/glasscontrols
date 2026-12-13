using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace GlassControls
{
    // Fixed logical canvas. Every rectangle in this file and in the paint
    // partial is expressed in these coordinates; one transform applies DPI.
    static class L
    {
        public const float W = 1180f;
        public const float H = 720f;

        public const float SidebarW = 296f;

        public const float ProfilesX = 20f;
        public const float ProfilesY = 122f;
        public const float ProfileW = 256f;
        public const float ProfileH = 58f;
        public const float ProfilePitch = 66f;
        public const float ListH = 256f;

        public const float NewX = 20f;
        public const float NewY = 390f;
        public const float NewW = 256f;
        public const float NewH = 44f;

        public const float InfoX = 20f;
        public const float InfoY = 446f;
        public const float InfoW = 256f;
        public const float InfoH = 118f;

        public const float ToggleX = 20f;
        public const float ToggleY = 604f;
        public const float ToggleW = 256f;
        public const float ToggleH = 92f;

        public const float ContentX = 324f;
        public const float CardY = 120f;
        public const float CardW = 264f;
        public const float CardH = 516f;
        public static readonly float[] CardX = new float[] { 324f, 606f, 888f };

        public const float RowInset = 12f;
        public const float RowY = 78f;
        public const float RowW = 240f;
        public const float RowH = 94f;
        public const float RowPitch = 104f;
        public const float RowStride = 104f;

        public const float FooterX = 324f;
        public const float FooterY = 650f;
        public const float FooterW = 828f;
        public const float FooterH = 46f;

        public const float StatusX = 770f;
        public const float StatusY = 22f;
        public const float StatusW = 296f;
        public const float StatusH = 38f;

        public const float LangX = 718f;
        public const float LangY = 22f;
        public const float LangW = 42f;
        public const float LangH = 38f;

        public const float CloseX = 1142f;
        public const float CloseY = 20f;
        public const float MinX = 1104f;
        public const float ChromeSize = 30f;

        public const float ToastW = 360f;
        public const float ToastH = 50f;
        public const float ToastX = 796f;
        public const float ToastY = 586f;

        public const float MenuW = 208f;
        public const float MenuH = 134f;
        public const float MenuItemH = 38f;
    }

    partial class MainForm : Form
    {
        readonly AppState _state;
        readonly RemapEngine _engine;
        readonly Timer _timer;
        readonly Stopwatch _clock = Stopwatch.StartNew();
        readonly Aurora _aurora = new Aurora();

        float _time;
        float _lastTick;
        float _intro;

        PointF _mouse = new PointF(-1000f, -1000f);
        bool _cursorHand;

        int _hoverProfile = -1;
        int _hoverRow = -1;
        int _hoverNew;
        int _hoverToggle;
        int _pressProfile = -1;
        int _pressRow = -1;
        int _pressChrome;
        int _pressNew;
        int _pressToggle;

        float _newHover;
        float _newPress;
        float _toggleHover;
        float _togglePress;
        float _closeHover;
        float _minHover;
        float _langHover;
        float _pressClose;
        float _pressMin;
        int _pressLang;

        readonly float[] _profileHover = new float[12];
        readonly float[] _rowHover = new float[12];
        readonly float[] _rowPress = new float[12];
        readonly float[] _rowFlash = new float[12];

        float _toggle;
        float _toggleTarget;
        float _togglePulse;
        float _profileSwitchAt = -100f;

        float _scroll;
        float _scrollTarget;

        float _toastAt = -100f;
        float _toastLife = 2.8f;
        float _toastIn;
        string _toastText = "";
        string _toastIcon = "check";

        bool _menuOpen;
        int _menuProfile = -1;
        int _menuHover = -1;
        bool _menuPressed;
        float _menuT;
        float _menuX = 300f;
        float _menuY = 200f;

        public MainForm(AppState state)
        {
            _state = state;
            if (_state.Profiles == null || _state.Profiles.Count == 0)
            {
                _state = new AppState();
                _state.Profiles.Add(new Profile("Clásico", null));
            }
            if (_state.Selected < 0 || _state.Selected >= _state.Profiles.Count) _state.Selected = 0;

            _engine = new RemapEngine(_state.Profiles[_state.Selected], _state.Enabled);
            _toggle = _toggleTarget = _state.Enabled ? 1f : 0f;

            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            BackColor = Pal.Bg0;
            DoubleBuffered = true;
            KeyPreview = true;
            AutoScaleMode = AutoScaleMode.None;
            Text = "Glass Controls";
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);

            ClientSize = new Size((int)Math.Round(L.W * Ui.Scale), (int)Math.Round(L.H * Ui.Scale));
            MinimumSize = new Size((int)Math.Round(L.W * 0.5f), (int)Math.Round(L.H * 0.5f));
            MaximumSize = new Size((int)Math.Round(L.W * 1.6f), (int)Math.Round(L.H * 1.6f));
            Opacity = 0.01;

            CenterWindow();

            KeyHook.KeyDownHandler = _engine.KeyDown;
            KeyHook.KeyUpHandler = _engine.KeyUp;
            KeyHook.ToggleHandler = OnHotkey;
            KeyHook.Install();
            if (DebugLog.Enabled)
                DebugLog.Write("start profile=" + ActiveProfile.Name + " selected=" + _state.Selected +
                    " enabled=" + _state.Enabled + " hook=" + KeyHook.Installed);

            _lastTick = (float)_clock.Elapsed.TotalSeconds;
            _timer = new Timer();
            _timer.Interval = 33;
            _timer.Tick += delegate { OnTick(); };
            _timer.Start();
        }

        void CenterWindow()
        {
            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            Location = new Point(wa.Left + (wa.Width - Width) / 2, wa.Top + (wa.Height - Height) / 2);
        }

        Profile ActiveProfile
        {
            get
            {
                if (_state.Selected < 0 || _state.Selected >= _state.Profiles.Count) return _state.Profiles[0];
                return _state.Profiles[_state.Selected];
            }
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            _aurora.Init(L.W, L.H);
            ApplyRegion();
            EnsureSelectedVisible();
            _scroll = _scrollTarget;
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (!IsHandleCreated) return;
            if (ClientSize.Width <= 0 || ClientSize.Height <= 0) return;
            // The frame is locked to the canvas ratio, so width alone drives
            // the design scale. Recompute before the region uses 16*Scale.
            Ui.Scale = ClientSize.Width / L.W;
            ApplyRegion();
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

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ClassStyle |= 0x00020000; // CS_DROPSHADOW
                return cp;
            }
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == Native.WM_SIZING)
            {
                // Force the 1180:720 ratio on every drag edge. The rect is in
                // screen pixels and the frame is borderless, so NC is 0.
                Native.RECT r = (Native.RECT)Marshal.PtrToStructure(m.LParam, typeof(Native.RECT));
                int ncW = Width - ClientSize.Width;
                int ncH = Height - ClientSize.Height;
                int cw = r.Right - r.Left - ncW;
                int minW = (int)Math.Round(L.W * 0.5f);
                int maxW = (int)Math.Round(L.W * 1.6f);
                if (cw < minW) cw = minW;
                if (cw > maxW) cw = maxW;
                int ch = (int)Math.Round(cw * (L.H / L.W));
                int edge = m.WParam.ToInt32();
                bool fromLeft = edge == 1 || edge == 4 || edge == 7;
                bool fromTop = edge == 3 || edge == 4 || edge == 5;
                if (fromLeft) r.Left = r.Right - (cw + ncW);
                else r.Right = r.Left + (cw + ncW);
                if (fromTop) r.Top = r.Bottom - (ch + ncH);
                else r.Bottom = r.Top + (ch + ncH);
                Marshal.StructureToPtr(r, m.LParam, false);
                m.Result = (IntPtr)1;
                return;
            }

            if (m.Msg == Native.WM_NCHITTEST)
            {
                base.WndProc(ref m);
                if ((int)m.Result == Native.HTCLIENT)
                {
                    int lp = (int)m.LParam;
                    int sx = (short)(lp & 0xFFFF);
                    int sy = (short)((lp >> 16) & 0xFFFF);
                    Point p = PointToClient(new Point(sx, sy));
                    int w = ClientSize.Width;
                    int h = ClientSize.Height;
                    int band = Math.Max(4, (int)Math.Round(5f * Ui.Scale));
                    bool left = p.X < band;
                    bool right = p.X >= w - band;
                    bool top = p.Y < band;
                    bool bottom = p.Y >= h - band;

                    if (top && left) { m.Result = (IntPtr)Native.HTTOPLEFT; return; }
                    if (top && right) { m.Result = (IntPtr)Native.HTTOPRIGHT; return; }
                    if (bottom && left) { m.Result = (IntPtr)Native.HTBOTTOMLEFT; return; }
                    if (bottom && right) { m.Result = (IntPtr)Native.HTBOTTOMRIGHT; return; }
                    if (left) { m.Result = (IntPtr)Native.HTLEFT; return; }
                    if (right) { m.Result = (IntPtr)Native.HTRIGHT; return; }
                    if (top) { m.Result = (IntPtr)Native.HTTOP; return; }
                    if (bottom) { m.Result = (IntPtr)Native.HTBOTTOM; return; }

                    float lx = p.X / Ui.Scale;
                    float ly = p.Y / Ui.Scale;
                    if (ly < 100f && !ChromeHit(lx, ly))
                    {
                        m.Result = (IntPtr)Native.HTCAPTION;
                        return;
                    }
                }
                return;
            }
            base.WndProc(ref m);
        }

        bool ChromeHit(float x, float y)
        {
            RectangleF close = new RectangleF(L.CloseX, L.CloseY, L.ChromeSize, L.ChromeSize);
            RectangleF min = new RectangleF(L.MinX, L.CloseY, L.ChromeSize, L.ChromeSize);
            return close.Contains(x, y) || min.Contains(x, y) || LangRect().Contains(x, y);
        }

        // ------------------------------------------------------------ tick

        void OnTick()
        {
            if (!IsHandleCreated || IsDisposed) return;

            float now = (float)_clock.Elapsed.TotalSeconds;
            float dt = now - _lastTick;
            _lastTick = now;
            _time = now;
            if (dt <= 0f) dt = 0.001f;
            if (dt > 0.06f) dt = 0.06f;

            _intro = Anim.Smooth(_intro, 1f, 0.11f, dt);
            if (_intro > 0.995f)
            {
                _intro = 1f;
                if (Opacity < 1) Opacity = 1;
            }
            else
            {
                Opacity = Math.Max(0.02f, _intro);
            }

            UpdateHover(dt);

            _engine.UpdateStatus();
            DebugLog.Flush();

            _toggle = Anim.Smooth(_toggle, _toggleTarget, 0.075f, dt);
            if (Math.Abs(_toggle - _toggleTarget) < 0.002f) _toggle = _toggleTarget;
            if (_togglePulse > 0f) _togglePulse = Math.Max(0f, _togglePulse - dt * 2.4f);

            _scroll = Anim.Smooth(_scroll, _scrollTarget, 0.08f, dt);
            if (Math.Abs(_scroll - _scrollTarget) < 0.05f) _scroll = _scrollTarget;

            _newPress = Math.Max(0f, _newPress - dt * 5f);
            _togglePress = Math.Max(0f, _togglePress - dt * 5f);
            _pressClose = Math.Max(0f, _pressClose - dt * 6f);
            _pressMin = Math.Max(0f, _pressMin - dt * 6f);

            for (int i = 0; i < Actions.Count; i++)
            {
                _rowPress[i] = Math.Max(0f, _rowPress[i] - dt * 4f);
                _rowFlash[i] = Math.Max(0f, _rowFlash[i] - dt * 2.2f);
            }

            _menuT = Anim.Smooth(_menuT, _menuOpen ? 1f : 0f, 0.055f, dt);

            float age = _time - _toastAt;
            bool toastVisible = age >= 0f && age < _toastLife + 0.22f;
            _toastIn = Anim.Smooth(_toastIn, toastVisible ? 1f : 0f, 0.06f, dt);
            if (_toastIn < 0.002f) _toastIn = 0f;

            bool hand = _hoverRow >= 0 || _hoverProfile >= 0 || _hoverNew == 1 || _hoverToggle == 1 ||
                _closeHover > 0.5f || _minHover > 0.5f || _langHover > 0.5f ||
                _menuHover >= 0 || _menuOpen;
            if (hand != _cursorHand)
            {
                _cursorHand = hand;
                Cursor = hand ? Cursors.Hand : Cursors.Default;
            }

            Invalidate();
        }

        void UpdateHover(float dt)
        {
            _hoverProfile = ProfileAt(_mouse);
            _hoverRow = RowAt(_mouse);
            _hoverNew = NewRect().Contains(_mouse) ? 1 : 0;
            _hoverToggle = ToggleRect().Contains(_mouse) ? 1 : 0;
            _closeHover = Anim.Smooth(_closeHover, CloseRect().Contains(_mouse) ? 1f : 0f, 0.06f, dt);
            _minHover = Anim.Smooth(_minHover, MinRect().Contains(_mouse) ? 1f : 0f, 0.06f, dt);
            _langHover = Anim.Smooth(_langHover, LangRect().Contains(_mouse) ? 1f : 0f, 0.06f, dt);
            _menuHover = _menuOpen ? MenuIndexAt(_mouse) : -1;
            if (_menuOpen) _cursorHand = true;

            for (int i = 0; i < _state.Profiles.Count && i < 12; i++)
            {
                float target = i == _hoverProfile ? 1f : 0f;
                _profileHover[i] = Anim.Smooth(_profileHover[i], target, 0.07f, dt);
            }

            for (int i = 0; i < Actions.Count; i++)
            {
                float target = i == _hoverRow ? 1f : 0f;
                _rowHover[i] = Anim.Smooth(_rowHover[i], target, 0.06f, dt);
            }

            _newHover = Anim.Smooth(_newHover, _hoverNew, 0.07f, dt);
            _toggleHover = Anim.Smooth(_toggleHover, _hoverToggle, 0.07f, dt);
        }

        // -------------------------------------------------------- hit testing

        RectangleF ProfileListRect()
        {
            return new RectangleF(L.ProfilesX, L.ProfilesY, L.ProfileW, L.ListH);
        }

        RectangleF NewRect()
        {
            return new RectangleF(L.NewX, L.NewY, L.NewW, L.NewH);
        }

        RectangleF ToggleRect()
        {
            return new RectangleF(L.ToggleX, L.ToggleY, L.ToggleW, L.ToggleH);
        }

        RectangleF CloseRect()
        {
            return new RectangleF(L.CloseX, L.CloseY, L.ChromeSize, L.ChromeSize);
        }

        RectangleF MinRect()
        {
            return new RectangleF(L.MinX, L.CloseY, L.ChromeSize, L.ChromeSize);
        }

        RectangleF LangRect()
        {
            return new RectangleF(L.LangX, L.LangY, L.LangW, L.LangH);
        }

        int ProfileAt(PointF p)
        {
            if (!ProfileListRect().Contains(p)) return -1;
            int idx = (int)Math.Floor((p.Y - L.ProfilesY + _scroll) / L.ProfilePitch);
            if (idx < 0 || idx >= _state.Profiles.Count) return -1;
            float y = L.ProfilesY + idx * L.ProfilePitch - _scroll;
            if (p.Y < y || p.Y > y + L.ProfileH) return -1;
            return idx;
        }

        int RowAt(PointF p)
        {
            for (int g = 0; g < 3; g++)
            {
                float cx = L.CardX[g];
                if (p.X < cx + L.RowInset || p.X > cx + L.RowInset + L.RowW) continue;
                for (int ri = 0; ri < 4; ri++)
                {
                    float y = L.CardY + L.RowY + ri * L.RowPitch;
                    if (p.Y >= y && p.Y <= y + L.RowH) return g * 4 + ri;
                }
            }
            return -1;
        }

        float ScrollMax
        {
            get
            {
                float content = _state.Profiles.Count * L.ProfilePitch - 8f;
                return Math.Max(0f, content - L.ListH);
            }
        }

        RectangleF MenuBounds()
        {
            return new RectangleF(_menuX, _menuY, L.MenuW, L.MenuH);
        }

        RectangleF MenuItemRect(int index)
        {
            float y = _menuY + 6f;
            if (index == 0) return new RectangleF(_menuX + 6f, y, L.MenuW - 12f, L.MenuItemH);
            if (index == 1) return new RectangleF(_menuX + 6f, y + L.MenuItemH, L.MenuW - 12f, L.MenuItemH);
            return new RectangleF(_menuX + 6f, y + L.MenuItemH * 2f + 9f, L.MenuW - 12f, L.MenuItemH);
        }

        int MenuIndexAt(PointF p)
        {
            if (!_menuOpen || !MenuBounds().Contains(p)) return -1;
            for (int i = 0; i < 3; i++)
                if (MenuItemRect(i).Contains(p)) return i;
            return -1;
        }

        // ------------------------------------------------------------ input

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            _mouse = new PointF(e.X / Ui.Scale, e.Y / Ui.Scale);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _mouse = new PointF(-1000f, -1000f);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            PointF p = new PointF(e.X / Ui.Scale, e.Y / Ui.Scale);
            _mouse = p;

            if (e.Button == MouseButtons.Right)
            {
                int card = ProfileAt(p);
                if (card >= 0)
                {
                    SelectProfile(card);
                    OpenMenu(card, p);
                }
                else
                {
                    CloseMenu();
                }
                return;
            }

            if (e.Button != MouseButtons.Left) return;

            if (_menuOpen)
            {
                if (MenuIndexAt(p) >= 0) _menuPressed = true;
                else CloseMenu();
                return;
            }

            if (CloseRect().Contains(p)) { _pressChrome = 2; return; }
            if (MinRect().Contains(p)) { _pressChrome = 1; return; }
            if (LangRect().Contains(p)) { _pressLang = 1; return; }

            int profile = ProfileAt(p);
            if (profile >= 0)
            {
                _pressProfile = profile;
                SelectProfile(profile);
                return;
            }

            int row = RowAt(p);
            if (row >= 0)
            {
                _pressRow = row;
                _rowPress[row] = 1f;
                return;
            }

            if (NewRect().Contains(p)) { _pressNew = 1; _newPress = 1f; return; }
            if (ToggleRect().Contains(p)) { _pressToggle = 1; _togglePress = 1f; return; }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left) return;

            PointF p = new PointF(e.X / Ui.Scale, e.Y / Ui.Scale);
            _mouse = p;

            if (_menuOpen)
            {
                int item = MenuIndexAt(p);
                bool wasPressed = _menuPressed;
                _menuPressed = false;
                if (wasPressed && item >= 0)
                {
                    CloseMenu();
                    RunMenuItem(item);
                }
                return;
            }

            if (_pressChrome != 0)
            {
                int which = _pressChrome;
                _pressChrome = 0;
                if (which == 2 && CloseRect().Contains(p)) { Close(); return; }
                if (which == 1 && MinRect().Contains(p)) { WindowState = FormWindowState.Minimized; return; }
                return;
            }

            if (_pressLang == 1)
            {
                _pressLang = 0;
                if (LangRect().Contains(p)) { OpenLanguageDialog(); return; }
            }

            if (_pressRow >= 0)
            {
                int row = _pressRow;
                _pressRow = -1;
                if (RowAt(p) == row)
                {
                    OpenCapture(row);
                    return;
                }
            }

            if (_pressNew == 1)
            {
                _pressNew = 0;
                if (NewRect().Contains(p)) { CreateProfile(); return; }
            }

            if (_pressToggle == 1)
            {
                _pressToggle = 0;
                if (ToggleRect().Contains(p)) { ToggleEnabled(); return; }
            }
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            base.OnMouseDoubleClick(e);
            if (e.Button != MouseButtons.Left) return;
            PointF p = new PointF(e.X / Ui.Scale, e.Y / Ui.Scale);
            int card = ProfileAt(p);
            if (card >= 0) RenameProfile(card);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            PointF p = new PointF(e.X / Ui.Scale, e.Y / Ui.Scale);
            if (!ProfileListRect().Contains(p)) return;
            if (ScrollMax <= 0f) return;
            float delta = e.Delta > 0 ? -L.ProfilePitch : L.ProfilePitch;
            _scrollTarget = Anim.Clamp(_scrollTarget + delta, 0f, ScrollMax);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape && _menuOpen)
            {
                CloseMenu();
                e.Handled = true;
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            try { ProfileStore.Save(_state); }
            catch { }
            KeyHook.Uninstall();
            _timer.Stop();
            _engine.ReleaseAll();
            base.OnFormClosing(e);
        }

        // ------------------------------------------------------------ menu

        void OpenLanguageDialog()
        {
            using (LanguageForm picker = new LanguageForm(true))
                picker.ShowDialog(this);
            Invalidate();
        }

        void OpenMenu(int profileIndex, PointF at)
        {
            _menuProfile = profileIndex;
            _menuOpen = true;
            _menuPressed = false;
            _menuHover = -1;
            float x = at.X + 8f;
            float y = at.Y + 4f;
            if (x + L.MenuW > L.W - 12f) x = L.W - 12f - L.MenuW;
            if (y + L.MenuH > L.H - 12f) y = L.H - 12f - L.MenuH;
            if (x < 12f) x = 12f;
            if (y < 12f) y = 12f;
            _menuX = x;
            _menuY = y;
            Invalidate();
        }

        void CloseMenu()
        {
            _menuOpen = false;
            _menuPressed = false;
            _menuHover = -1;
        }

        void RunMenuItem(int item)
        {
            int idx = _menuProfile;
            if (idx < 0 || idx >= _state.Profiles.Count) return;
            if (item == 0) RenameProfile(idx);
            else if (item == 1) DuplicateProfile(idx);
            else if (item == 2) DeleteProfile(idx);
        }

        // --------------------------------------------------------- profiles

        void SelectProfile(int index)
        {
            if (index < 0 || index >= _state.Profiles.Count) return;
            if (index == _state.Selected)
            {
                EnsureSelectedVisible();
                return;
            }
            _state.Selected = index;
            _engine.Profile = _state.Profiles[index];
            _profileSwitchAt = _time;
            EnsureSelectedVisible();
            SaveState();
        }

        void EnsureSelectedVisible()
        {
            float top = _state.Selected * L.ProfilePitch;
            float bottom = top + L.ProfileH;
            if (top < _scrollTarget) _scrollTarget = top;
            else if (bottom > _scrollTarget + L.ListH) _scrollTarget = bottom - L.ListH;
            _scrollTarget = Anim.Clamp(_scrollTarget, 0f, ScrollMax);
        }

        void CreateProfile()
        {
            if (_state.Profiles.Count >= ProfileStore.Capacity)
            {
                ShowToast("Límite de 12 perfiles alcanzado", "info");
                return;
            }

            string name = UniqueName("Perfil " + (_state.Profiles.Count + 1));
            Profile p = new Profile(name, null);
            _state.Profiles.Add(p);
            _state.Selected = _state.Profiles.Count - 1;
            _engine.Profile = p;
            _profileSwitchAt = _time;
            EnsureSelectedVisible();
            SaveState();
            ShowToast(Loc.F("Perfil «{0}» creado", name), "plus");
        }

        string UniqueName(string baseName)
        {
            string name = Profile.CleanName(baseName);
            int n = 2;
            while (NameTaken(name))
            {
                name = Profile.CleanName(baseName + " " + n);
                n++;
                if (n > 40) break;
            }
            return name;
        }

        bool NameTaken(string name)
        {
            for (int i = 0; i < _state.Profiles.Count; i++)
                if (string.Equals(_state.Profiles[i].Name, name, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        void RenameProfile(int index)
        {
            if (index < 0 || index >= _state.Profiles.Count) return;
            Profile p = _state.Profiles[index];
            KeyHook.ToggleAllowed = false;
            try
            {
                using (TextInputForm f = new TextInputForm("Renombrar perfil", "El nombre se guarda en cuanto confirmas.", p.Name))
                {
                    f.ShowDialog(this);
                    if (f.ResultName != null && f.ResultName.Length > 0 &&
                        !string.Equals(f.ResultName, p.Name, StringComparison.Ordinal))
                    {
                        p.Name = f.ResultName;
                        SaveState();
                        ShowToast("Perfil renombrado", "pencil");
                    }
                }
            }
            finally { KeyHook.ToggleAllowed = true; }
        }

        void DuplicateProfile(int index)
        {
            if (_state.Profiles.Count >= ProfileStore.Capacity)
            {
                ShowToast("Límite de 12 perfiles alcanzado", "info");
                return;
            }
            Profile source = _state.Profiles[index];
            Profile copy = source.Clone();
            copy.Name = UniqueName(source.Name + " copia");
            _state.Profiles.Add(copy);
            _state.Selected = _state.Profiles.Count - 1;
            _engine.Profile = copy;
            _profileSwitchAt = _time;
            EnsureSelectedVisible();
            SaveState();
            ShowToast("Perfil duplicado", "copy");
        }

        void DeleteProfile(int index)
        {
            if (index < 0 || index >= _state.Profiles.Count) return;
            if (_state.Profiles.Count <= 1)
            {
                ShowToast("Debe quedar al menos un perfil", "info");
                return;
            }

            Profile p = _state.Profiles[index];
            KeyHook.ToggleAllowed = false;
            bool confirmed = false;
            try
            {
                using (ConfirmForm f = new ConfirmForm(p.Name))
                {
                    f.ShowDialog(this);
                    confirmed = f.Confirmed;
                }
            }
            finally { KeyHook.ToggleAllowed = true; }

            if (!confirmed) return;

            _state.Profiles.RemoveAt(index);
            if (_state.Selected >= _state.Profiles.Count) _state.Selected = _state.Profiles.Count - 1;
            _engine.Profile = ActiveProfile;
            _profileSwitchAt = _time;
            EnsureSelectedVisible();
            SaveState();
            ShowToast("Perfil eliminado", "trash");
        }

        // ------------------------------------------------------------ keys

        void OpenCapture(int action)
        {
            if (action < 0 || action >= Actions.Count) return;
            Profile p = ActiveProfile;

            KeyHook.ToggleAllowed = false;
            KeyHook.CaptureMode = true;
            try
            {
                using (CaptureForm f = new CaptureForm(action, p.Keys[action], Actions.Defaults[action]))
                {
                    f.ShowDialog(this);
                    if (f.Accepted && f.ResultVk > 0) ApplyKey(action, f.ResultVk);
                }
            }
            finally
            {
                KeyHook.CaptureMode = false;
                KeyHook.ToggleAllowed = true;
            }
        }

        void ApplyKey(int action, int vk)
        {
            if (vk == 0x78)
            {
                ShowToast("F9 está reservada", "info");
                return;
            }

            Profile p = ActiveProfile;
            int old = p.Keys[action];
            if (vk == old)
            {
                ShowToast("Esa tecla ya está asignada", "check");
                return;
            }

            for (int i = 0; i < Actions.Count; i++)
            {
                if (i == action || p.Keys[i] != vk) continue;
                p.Keys[i] = old;
                _rowFlash[i] = 1f;
            }

            p.Keys[action] = vk;
            _rowFlash[action] = 1f;
            SaveState();
            ShowToast(Loc.F("{0}  →  {1}", Loc.Tr(Actions.Names[action]), Loc.Tr(KeyText.Of(vk))), "key");
        }

        // ---------------------------------------------------------- toggle

        void OnHotkey()
        {
            if (!IsHandleCreated) return;
            if (InvokeRequired)
            {
                try { BeginInvoke(new Action(ToggleEnabled)); }
                catch { }
                return;
            }
            ToggleEnabled();
        }

        void ToggleEnabled()
        {
            _state.Enabled = !_state.Enabled;
            _engine.Enabled = _state.Enabled;
            _toggleTarget = _state.Enabled ? 1f : 0f;
            _togglePulse = 1f;
            SaveState();
            ShowToast(_state.Enabled ? "Remapeo activo" : "Remapeo en pausa",
                _state.Enabled ? "check" : "minus");
        }

        // ----------------------------------------------------------- toast

        void ShowToast(string text, string icon)
        {
            _toastText = text ?? "";
            _toastIcon = icon ?? "check";
            _toastAt = _time;
            _toastIn = Math.Max(_toastIn, 0.001f);
        }

        void SaveState()
        {
            if (!ProfileStore.Save(_state)) ShowToast("No se pudo guardar el perfil", "info");
        }
    }
}
