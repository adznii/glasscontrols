using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace GlassControls
{
    // ------------------------------------------------------------------ palette
    static class Pal
    {
        public static readonly Color Bg0 = Color.FromArgb(6, 8, 13);
        public static readonly Color Bg1 = Color.FromArgb(12, 16, 23);
        public static readonly Color Bg2 = Color.FromArgb(18, 24, 34);
        public static readonly Color Text = Color.FromArgb(241, 245, 251);
        public static readonly Color Sub = Color.FromArgb(156, 167, 186);
        public static readonly Color Muted = Color.FromArgb(103, 113, 136);
        public static readonly Color Accent = Color.FromArgb(139, 111, 255);
        public static readonly Color AccentHi = Color.FromArgb(172, 148, 255);
        public static readonly Color Cyan = Color.FromArgb(58, 214, 238);
        public static readonly Color Green = Color.FromArgb(64, 219, 157);
        public static readonly Color Amber = Color.FromArgb(245, 184, 92);
        public static readonly Color Rose = Color.FromArgb(244, 118, 184);
        public static readonly Color Danger = Color.FromArgb(245, 96, 111);
        public static readonly Color Ink = Color.FromArgb(10, 13, 19);

        public static readonly Color[] ProfileTints = new Color[]
        {
            Accent, Cyan, Green, Amber, Rose, Color.FromArgb(119, 160, 255), Color.FromArgb(198, 140, 255)
        };
    }

    // ------------------------------------------------------------------- actions
    static class Actions
    {
        public static readonly int Count = 12;

        public static readonly string[] Names = new string[]
        {
            "Adelante", "Atrás", "Izquierda", "Derecha",
            "Saltar", "Agacharse", "Correr", "Interactuar",
            "Cámara arriba", "Cámara abajo", "Cámara izquierda", "Cámara derecha"
        };

        public static readonly string[] Hints = new string[]
        {
            "Avanzar hacia delante", "Retroceder", "Desplazarse a la izquierda", "Desplazarse a la derecha",
            "Salto", "Ponerse a cubierto", "Esprintar", "Usar o recoger",
            "Inclinar la vista", "Inclinar la vista", "Girar la vista", "Girar la vista"
        };

        // Keys the game listens for; custom bindings are translated into these.
        public static readonly int[] Defaults = new int[]
        {
            0x57, 0x53, 0x41, 0x44,        // W S A D
            0x20, 0xA2, 0xA0, 0x45,        // Space Ctrl Shift E
            0x26, 0x28, 0x25, 0x27         // arrows
        };

        public static readonly string[] Groups = new string[] { "Movimiento", "Acciones", "Cámara" };
        public static readonly string[] GroupHints = new string[] { "Desplazamiento", "Interacción", "Vista" };
        public static readonly int[] GroupSize = new int[] { 4, 4, 4 };

        public static int GroupOf(int action)
        {
            if (action < 4) return 0;
            if (action < 8) return 1;
            return 2;
        }
    }

    // ------------------------------------------------------------------- profile
    class Profile
    {
        public string Name;
        public int[] Keys;

        public Profile()
        {
            Name = "Perfil";
            Keys = new int[Actions.Count];
            Array.Copy(Actions.Defaults, Keys, Actions.Count);
        }

        public Profile(string name, int[] keys)
        {
            Name = name;
            Keys = new int[Actions.Count];
            if (keys != null)
            {
                int n = Math.Min(keys.Length, Actions.Count);
                for (int i = 0; i < n; i++) Keys[i] = keys[i];
            }
            for (int i = 0; i < Actions.Count; i++)
                if (Keys[i] == 0) Keys[i] = Actions.Defaults[i];
        }

        public Profile Clone()
        {
            return new Profile(Name, Keys);
        }

        public static string CleanName(string raw)
        {
            if (raw == null) return "";
            string s = raw.Replace("\r", " ").Replace("\n", " ").Replace("\t", " ").Trim();
            while (s.IndexOf("  ") >= 0) s = s.Replace("  ", " ");
            if (s.Length > 22) s = s.Substring(0, 22).TrimEnd();
            return s;
        }
    }

    class AppState
    {
        public List<Profile> Profiles = new List<Profile>();
        public int Selected;
        public bool Enabled = true;
    }

    // -------------------------------------------------------------- profile store
    static class ProfileStore
    {
        const int MaxProfiles = 12;

        public static int Capacity { get { return MaxProfiles; } }

        public static string FilePath
        {
            get
            {
                string dir = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
                if (string.IsNullOrEmpty(dir)) dir = AppDomain.CurrentDomain.BaseDirectory;
                return Path.Combine(Path.Combine(dir, "GlassControls"), "profiles.dat");
            }
        }

        public static AppState Load()
        {
            try
            {
                if (File.Exists(FilePath)) return Parse(File.ReadAllText(FilePath, Encoding.UTF8));
            }
            catch { }
            return Seeds();
        }

        static AppState Seeds()
        {
            AppState s = new AppState();
            s.Profiles.Add(new Profile("Clásico", new int[]
            {
                0x57, 0x53, 0x41, 0x44, 0x20, 0xA2, 0xA0, 0x45, 0x26, 0x28, 0x25, 0x27
            }));
            s.Profiles.Add(new Profile("Zurdo", new int[]
            {
                0x49, 0x4B, 0x4A, 0x4C, 0x20, 0xA2, 0xA0, 0x45, 0x26, 0x28, 0x25, 0x27
            }));
            s.Profiles.Add(new Profile("Flechas", new int[]
            {
                0x45, 0x28, 0x25, 0x26, 0x20, 0xA0, 0xA2, 0x26, 0x4A, 0x4C, 0x49, 0x4B
            }));
            s.Selected = 0;
            s.Enabled = true;
            return s;
        }

        // Reads both the v1 file and the v2 file. v1 is text with base64 names,
        // so existing user profiles survive the rebuild untouched.
        static AppState Parse(string text)
        {
            AppState s = new AppState();
            List<Profile> list = new List<Profile>();
            int selected = 0;

            string[] lines = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.Length == 0 || line[0] == '#') continue;
                int sp = line.IndexOf(' ');
                string key = sp < 0 ? line : line.Substring(0, sp);
                string val = sp < 0 ? "" : line.Substring(sp + 1).Trim();

                if (key == "ACTIVE")
                {
                    int n;
                    if (int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out n))
                        selected = n - 1;
                }
                else if (key == "ENABLED")
                {
                    s.Enabled = val != "0";
                }
                else if (key == "PROFILE")
                {
                    string name = Decode(val);
                    if (name.Length == 0) name = "Perfil " + (list.Count + 1);
                    list.Add(new Profile(name, null));
                }
                else if (key == "KEYS" && list.Count > 0)
                {
                    string[] parts = val.Split(',');
                    for (int k = 0; k < parts.Length && k < Actions.Count; k++)
                    {
                        int vk;
                        if (int.TryParse(parts[k].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out vk))
                            if (vk > 0 && vk < 256) list[list.Count - 1].Keys[k] = vk;
                    }
                }
            }

            if (list.Count == 0) return Seeds();
            if (list.Count > MaxProfiles) list.RemoveRange(MaxProfiles, list.Count - MaxProfiles);
            s.Profiles = list;
            s.Selected = Math.Max(0, Math.Min(list.Count - 1, selected));
            return s;
        }

        static string Decode(string b64)
        {
            try { return Encoding.UTF8.GetString(Convert.FromBase64String(b64)); }
            catch { return b64; }
        }

        static string Encode(string name)
        {
            return Convert.ToBase64String(Encoding.UTF8.GetBytes(name));
        }

        public static bool Save(AppState state)
        {
            try
            {
                string path = FilePath;
                string dir = Path.GetDirectoryName(path);
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);

                StringBuilder sb = new StringBuilder();
                sb.Append("# Glass Controls · perfiles locales\r\n");
                sb.Append("VERSION 2\r\n");
                sb.Append("ACTIVE ").Append(state.Selected + 1).Append("\r\n");
                sb.Append("ENABLED ").Append(state.Enabled ? "1" : "0").Append("\r\n");
                for (int i = 0; i < state.Profiles.Count; i++)
                {
                    Profile p = state.Profiles[i];
                    sb.Append("PROFILE ").Append(Encode(p.Name)).Append("\r\n");
                    sb.Append("KEYS ");
                    for (int k = 0; k < Actions.Count; k++)
                    {
                        if (k > 0) sb.Append(',');
                        sb.Append(p.Keys[k]);
                    }
                    sb.Append("\r\n");
                }

                string tmp = path + ".tmp";
                File.WriteAllText(tmp, sb.ToString(), new UTF8Encoding(false));
                if (File.Exists(path)) File.Delete(path);
                File.Move(tmp, path);
                return true;
            }
            catch { return false; }
        }
    }

    // -------------------------------------------------------------------- key text
    static class KeyText
    {
        static readonly Dictionary<int, string> Names = Build();

        static Dictionary<int, string> Build()
        {
            Dictionary<int, string> d = new Dictionary<int, string>();
            d[0x20] = "Espacio";
            d[0x0D] = "Enter";
            d[0x1B] = "Esc";
            d[0x09] = "Tab";
            d[0x08] = "Retroceso";
            d[0x14] = "Bloq Mayús";
            d[0xA0] = "Shift izq.";
            d[0xA1] = "Shift der.";
            d[0xA2] = "Ctrl izq.";
            d[0xA3] = "Ctrl der.";
            d[0xA4] = "Alt izq.";
            d[0xA5] = "Alt der.";
            d[0x5B] = "Win izq.";
            d[0x5C] = "Win der.";
            d[0x25] = "←";
            d[0x26] = "↑";
            d[0x27] = "→";
            d[0x28] = "↓";
            d[0x2D] = "Insert";
            d[0x2E] = "Supr";
            d[0x24] = "Inicio";
            d[0x23] = "Fin";
            d[0x21] = "Re Pág";
            d[0x22] = "Av Pág";
            d[0x2C] = "Impr Pant";
            d[0x90] = "Bloq Num";
            d[0x6A] = "Num *";
            d[0x6B] = "Num +";
            d[0x6D] = "Num -";
            d[0x6E] = "Num .";
            d[0x6F] = "Num /";
            d[0xBA] = "Ñ";
            d[0xBB] = "+";
            d[0xBC] = ",";
            d[0xBD] = "-";
            d[0xBE] = ".";
            d[0xBF] = "¿";
            d[0xC0] = "`";
            d[0xDB] = "¨";
            d[0xDC] = "\\";
            d[0xDD] = "´";
            d[0xDE] = "Ç";
            for (int i = 0; i < 10; i++) d[0x60 + i] = "Num " + i;
            return d;
        }

        public static string Of(int vk)
        {
            string s;
            if (Names.TryGetValue(vk, out s)) return s;
            if (vk >= 0x30 && vk <= 0x39) return ((char)vk).ToString();
            if (vk >= 0x41 && vk <= 0x5A) return ((char)vk).ToString();
            if (vk >= 0x70 && vk <= 0x87) return "F" + (vk - 0x6F);
            Keys k = (Keys)vk;
            string n = k.ToString();
            if (n.Length == 1) return n;
            if (n.StartsWith("Oem", StringComparison.Ordinal)) return "Tecla";
            return n;
        }
    }

    // -------------------------------------------------------------------- native
    static class Native
    {
        public const int WH_KEYBOARD_LL = 13;
        public const int WM_KEYDOWN = 0x0100;
        public const int WM_KEYUP = 0x0101;
        public const int WM_SYSKEYDOWN = 0x0104;
        public const int WM_SYSKEYUP = 0x0105;
        public const uint LLKHF_INJECTED = 0x10;
        public const int WM_NCHITTEST = 0x0084;
        public const int WM_SIZING = 0x0214;
        public const int HTCLIENT = 1;
        public const int HTCAPTION = 2;
        public const int HTLEFT = 10;
        public const int HTRIGHT = 11;
        public const int HTTOP = 12;
        public const int HTTOPLEFT = 13;
        public const int HTTOPRIGHT = 14;
        public const int HTBOTTOM = 15;
        public const int HTBOTTOMLEFT = 16;
        public const int HTBOTTOMRIGHT = 17;

        public const uint KEYEVENTF_EXTENDEDKEY = 0x0001;
        public const uint KEYEVENTF_KEYUP = 0x0002;
        public const uint KEYEVENTF_SCANCODE = 0x0008;
        public const int INPUT_KEYBOARD = 1;
        public const uint GA_ROOT = 2;

        [StructLayout(LayoutKind.Sequential)]
        public struct KBDLLHOOKSTRUCT
        {
            public uint vkCode;
            public uint scanCode;
            public uint flags;
            public uint time;
            public UIntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct MOUSEINPUT
        {
            public int dx;
            public int dy;
            public uint mouseData;
            public uint dwFlags;
            public uint time;
            public UIntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct KEYBDINPUT
        {
            public ushort wVk;
            public ushort wScan;
            public uint dwFlags;
            public uint time;
            public UIntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct HARDWAREINPUT
        {
            public uint uMsg;
            public ushort wParamL;
            public ushort wParamH;
        }

        [StructLayout(LayoutKind.Explicit)]
        public struct InputUnion
        {
            [FieldOffset(0)] public MOUSEINPUT mi;
            [FieldOffset(0)] public KEYBDINPUT ki;
            [FieldOffset(0)] public HARDWAREINPUT hi;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct INPUT
        {
            public int type;
            public InputUnion u;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        public delegate IntPtr HookProc(int nCode, IntPtr wParam, ref KBDLLHOOKSTRUCT data);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern IntPtr SetWindowsHookEx(int idHook, HookProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll")]
        public static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, ref KBDLLHOOKSTRUCT data);

        [DllImport("kernel32.dll", CharSet = CharSet.Auto)]
        public static extern IntPtr GetModuleHandle(string lpModuleName);

        [DllImport("user32.dll")]
        public static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

        [DllImport("user32.dll")]
        public static extern uint MapVirtualKey(uint uCode, uint uMapType);

        [DllImport("user32.dll")]
        public static extern IntPtr GetAncestor(IntPtr hWnd, uint gaFlags);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

        [DllImport("user32.dll")]
        public static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        public static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        public static extern bool SetProcessDPIAware();

        public static bool IsExtended(int vk)
        {
            switch (vk)
            {
                case 0x21: case 0x22: case 0x23: case 0x24:
                case 0x25: case 0x26: case 0x27: case 0x28:
                case 0x2C: case 0x2D: case 0x2E:
                case 0x5B: case 0x5C: case 0x5D:
                case 0x6F:
                case 0xA3: case 0xA5:
                    return true;
                default:
                    return false;
            }
        }

        public static string ClassNameOf(IntPtr hWnd)
        {
            try
            {
                StringBuilder sb = new StringBuilder(128);
                if (GetClassName(hWnd, sb, sb.Capacity) > 0) return sb.ToString();
            }
            catch { }
            return "";
        }

        // Roblox's player window is class WINDOWSCLIENT and its owning process
        // is RobloxPlayerBeta. The event is sent with the hardware scan code so
        // the game sees exactly what a physical keystroke produces: no extra
        // info tag, no zero scan, no KEYEVENTF_UNICODE.
        public static void SendKey(int vk, bool down)
        {
            int scan = (int)MapVirtualKey((uint)vk, 0);
            INPUT[] inputs = new INPUT[1];
            inputs[0].type = INPUT_KEYBOARD;
            inputs[0].u.ki.wVk = (ushort)vk;
            inputs[0].u.ki.wScan = (ushort)(scan & 0xFFFF);
            uint flags = scan != 0 ? KEYEVENTF_SCANCODE : 0;
            if (IsExtended(vk)) flags |= KEYEVENTF_EXTENDEDKEY;
            if (!down) flags |= KEYEVENTF_KEYUP;
            inputs[0].u.ki.dwFlags = flags;
            inputs[0].u.ki.time = 0;
            inputs[0].u.ki.dwExtraInfo = UIntPtr.Zero;
            SendInput(1, inputs, Marshal.SizeOf(typeof(INPUT)));
        }
    }
}
