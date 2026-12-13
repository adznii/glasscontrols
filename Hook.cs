using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace GlassControls
{
    // Temporary diagnostics. Enabled only when %APPDATA%\GlassControls\debug.flag
    // exists. The hook only enqueues; the UI timer drains to disk, so a log line
    // can never stall the low-level keyboard callback past LowLevelHooksTimeout.
    static class DebugLog
    {
        static readonly object Gate = new object();
        static readonly Queue<string> Pending = new Queue<string>(1024);
        static readonly string Dir;
        static readonly bool On;

        static DebugLog()
        {
            string dir = "";
            try { dir = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData); }
            catch { }
            if (string.IsNullOrEmpty(dir)) dir = AppDomain.CurrentDomain.BaseDirectory;
            Dir = Path.Combine(dir, "GlassControls");
            try { On = File.Exists(Path.Combine(Dir, "debug.flag")); }
            catch { On = false; }
        }

        public static bool Enabled { get { return On; } }

        public static string FilePath { get { return Path.Combine(Dir, "debug.log"); } }

        public static void Write(string message)
        {
            if (!On) return;
            try
            {
                lock (Gate)
                {
                    if (Pending.Count < 4096) Pending.Enqueue(message);
                }
            }
            catch { }
        }

        public static void Flush()
        {
            if (!On) return;
            List<string> batch = null;
            try
            {
                lock (Gate)
                {
                    if (Pending.Count == 0) return;
                    batch = new List<string>(Pending);
                    Pending.Clear();
                }
            }
            catch { return; }
            try
            {
                Directory.CreateDirectory(Dir);
                using (StreamWriter w = new StreamWriter(FilePath, true, new UTF8Encoding(false)))
                {
                    for (int i = 0; i < batch.Count; i++)
                        w.WriteLine(DateTime.Now.ToString("HH:mm:ss.fff") + "  " + batch[i]);
                }
            }
            catch { }
        }
    }

    // Low-level keyboard hook. Every decision is made synchronously inside the
    // callback because returning 1 is the only way to keep Windows from
    // delivering the physical key to Roblox as well. The callback stays cheap:
    // no process enumeration, no handle creation, no file I/O.
    static class KeyHook
    {
        static Native.HookProc _proc;
        static IntPtr _handle = IntPtr.Zero;
        static bool _installed;

        public static bool ToggleAllowed = true;
        public static bool CaptureMode = false;

        public static Func<int, bool> KeyDownHandler;
        public static Func<int, bool> KeyUpHandler;
        public static Action ToggleHandler;
        public static event Action<int> CaptureKey;

        public static bool Installed { get { return _installed; } }

        public static bool Install()
        {
            if (_installed) return true;
            try
            {
                _proc = Callback;
                _handle = Native.SetWindowsHookEx(Native.WH_KEYBOARD_LL, _proc, Native.GetModuleHandle(null), 0);
                int err = Marshal.GetLastWin32Error();
                _installed = _handle != IntPtr.Zero;
                DebugLog.Write("hook install=" + _installed + " handle=" + _handle + " err=" + err);
            }
            catch (Exception ex)
            {
                _installed = false;
                DebugLog.Write("hook install threw " + ex.GetType().Name + ": " + ex.Message);
            }
            return _installed;
        }

        public static void Uninstall()
        {
            if (!_installed) return;
            try { Native.UnhookWindowsHookEx(_handle); }
            catch { }
            _handle = IntPtr.Zero;
            _installed = false;
        }

        static IntPtr Callback(int nCode, IntPtr wParam, ref Native.KBDLLHOOKSTRUCT data)
        {
            if (nCode >= 0)
            {
                bool down = wParam == (IntPtr)Native.WM_KEYDOWN || wParam == (IntPtr)Native.WM_SYSKEYDOWN;
                bool up = wParam == (IntPtr)Native.WM_KEYUP || wParam == (IntPtr)Native.WM_SYSKEYUP;
                bool injected = (data.flags & Native.LLKHF_INJECTED) != 0;

                // Capture runs before the injected filter so a synthetic key can
                // drive the picker during testing; the remap path stays filtered.
                if (CaptureMode && down)
                {
                    Action<int> h = CaptureKey;
                    if (h != null)
                    {
                        try { h((int)data.vkCode); }
                        catch { }
                    }
                    return (IntPtr)1;
                }

                if (!injected && (down || up))
                {
                    int vk = (int)data.vkCode;

                    if (vk == 0x78) // F9
                    {
                        if (ToggleAllowed)
                        {
                            if (down)
                            {
                                Action t = ToggleHandler;
                                if (t != null)
                                {
                                    try { t(); }
                                    catch { }
                                }
                            }
                            return (IntPtr)1;
                        }
                        return Native.CallNextHookEx(_handle, nCode, wParam, ref data);
                    }

                    try
                    {
                        if (down && KeyDownHandler != null && KeyDownHandler(vk)) return (IntPtr)1;
                        if (up && KeyUpHandler != null && KeyUpHandler(vk)) return (IntPtr)1;
                    }
                    catch { }
                }
            }
            return Native.CallNextHookEx(_handle, nCode, wParam, ref data);
        }
    }

    // Owns the enabled state and the physical-to-game key translation.
    class RemapEngine
    {
        Profile _profile;
        bool _enabled = true;
        readonly Dictionary<int, List<int>> _held = new Dictionary<int, List<int>>();

        // Pid -> "is a Roblox client". Rebuilt by the UI timer, read by the hook.
        readonly Dictionary<int, bool> _pidCache = new Dictionary<int, bool>();

        bool _robloxRunning;
        bool _robloxForeground;
        int _lastScan;

        public RemapEngine(Profile profile, bool enabled)
        {
            _profile = profile;
            _enabled = enabled;
            _lastScan = unchecked(Environment.TickCount - 5000);
        }

        public Profile Profile
        {
            get { return _profile; }
            set
            {
                if (ReferenceEquals(_profile, value)) return;
                ReleaseAll();
                _profile = value;
            }
        }

        public bool Enabled
        {
            get { return _enabled; }
            set
            {
                if (_enabled == value) return;
                _enabled = value;
                if (!_enabled) ReleaseAll();
            }
        }

        public bool RobloxRunning { get { return _robloxRunning; } }
        public bool RobloxForeground { get { return _robloxForeground; } }

        static bool LooksLikeRoblox(string name)
        {
            return !string.IsNullOrEmpty(name) && name.IndexOf("roblox", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        // UI timer only. This is where process enumeration lives: two seconds
        // between scans, every hit cached as a pid the hook can test for free.
        public void UpdateStatus()
        {
            int now = Environment.TickCount;

            if (unchecked(now - _lastScan) >= 2000)
            {
                _lastScan = now;
                bool running = false;
                List<int> pids = new List<int>();
                try
                {
                    Process[] all = Process.GetProcesses();
                    for (int i = 0; i < all.Length; i++)
                    {
                        try
                        {
                            if (!all[i].HasExited && LooksLikeRoblox(all[i].ProcessName))
                            {
                                running = true;
                                pids.Add(all[i].Id);
                            }
                        }
                        catch { }
                    }
                    for (int i = 0; i < all.Length; i++)
                    {
                        try { all[i].Dispose(); }
                        catch { }
                    }
                }
                catch { }

                _robloxRunning = running;
                _pidCache.Clear();
                for (int i = 0; i < pids.Count; i++) _pidCache[pids[i]] = true;

                if (DebugLog.Enabled)
                {
                    StringBuilder sb = new StringBuilder("scan running=").Append(running).Append(" pids=");
                    for (int i = 0; i < pids.Count; i++)
                    {
                        if (i > 0) sb.Append(',');
                        sb.Append(pids[i]);
                    }
                    DebugLog.Write(sb.ToString());
                }
            }

            _robloxForeground = ForegroundIsRoblox();
            if (!_robloxForeground) ReleaseAll();
        }

        // Hook-safe: one window query, one pid query, one dictionary read. The
        // class-name fallback allocates only on a cache miss, never per event.
        public bool ForegroundIsRoblox()
        {
            IntPtr h = Native.GetForegroundWindow();
            if (h == IntPtr.Zero) return false;

            IntPtr root = Native.GetAncestor(h, Native.GA_ROOT);
            if (root != IntPtr.Zero && root != h) h = root;

            uint pid;
            Native.GetWindowThreadProcessId(h, out pid);
            if (pid == 0) return false;

            bool val;
            if (_pidCache.TryGetValue((int)pid, out val)) return val;

            // A client started between scans is not cached yet; the window
            // class identifies it and the answer is cached for the next event.
            string cls = Native.ClassNameOf(h);
            val = string.Equals(cls, "WINDOWSCLIENT", StringComparison.OrdinalIgnoreCase);
            _pidCache[(int)pid] = val;
            if (DebugLog.Enabled)
                DebugLog.Write("fg miss pid=" + pid + " class=" + cls + " roblox=" + val);
            return val;
        }

        public bool KeyDown(int vk)
        {
            if (!_enabled || _profile == null) return false;
            if (vk == 0x78) return false;

            List<int> held;
            if (_held.TryGetValue(vk, out held)) return true; // auto-repeat

            if (!ForegroundIsRoblox())
            {
                if (DebugLog.Enabled) DebugLog.Write("down " + vk + " ignored: fg not roblox");
                return false;
            }

            List<int> targets = null;
            for (int i = 0; i < Actions.Count; i++)
            {
                if (_profile.Keys[i] != vk) continue;
                if (targets == null) targets = new List<int>(2);
                targets.Add(Actions.Defaults[i]);
            }
            if (targets == null) return false;

            _held[vk] = targets;
            for (int i = 0; i < targets.Count; i++) Native.SendKey(targets[i], true);

            if (DebugLog.Enabled)
            {
                StringBuilder sb = new StringBuilder("map ").Append(vk).Append(" -> ");
                for (int i = 0; i < targets.Count; i++)
                {
                    if (i > 0) sb.Append(',');
                    sb.Append(targets[i]);
                }
                DebugLog.Write(sb.ToString());
            }
            return true;
        }

        public bool KeyUp(int vk)
        {
            List<int> targets;
            if (!_held.TryGetValue(vk, out targets)) return false;
            _held.Remove(vk);
            for (int i = 0; i < targets.Count; i++) Native.SendKey(targets[i], false);
            return true;
        }

        public void ReleaseAll()
        {
            // Snapshot the physical keys first. SendKey can pump messages, and a
            // pumped callback touching _held while an enumerator is live was a
            // real crash in an earlier build.
            if (_held.Count == 0) return;
            List<int> keys = new List<int>(_held.Count);
            foreach (KeyValuePair<int, List<int>> pair in _held) keys.Add(pair.Key);

            for (int k = 0; k < keys.Count; k++)
            {
                List<int> targets;
                if (!_held.TryGetValue(keys[k], out targets)) continue;
                _held.Remove(keys[k]);
                for (int i = 0; i < targets.Count; i++)
                {
                    try { Native.SendKey(targets[i], false); }
                    catch { }
                }
            }
        }
    }
}
