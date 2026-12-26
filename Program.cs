using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using Microsoft.Win32;
using Drawing = System.Drawing;
using Drawing2D = System.Drawing.Drawing2D;
using DrawingImaging = System.Drawing.Imaging;
using Forms = System.Windows.Forms;

[assembly: AssemblyTitle("Key HUD")]
[assembly: AssemblyDescription("Standalone transparent soundboard + keybind HUD + pop-out mini keyboard")]
[assembly: AssemblyProduct("Key HUD")]
[assembly: AssemblyVersion("1.1.0.0")]

namespace KeyHUD
{
    public class ThemePalette
    {
        public string Id;
        public string Name;
        public string SwatchHex;
        public string SwatchHex2;
        public bool IsSecret;
        public bool IsDoubleSecret;
        public Color FrameRgb;
        public Color KbRgb;
        public string FrameBorder;
        public string KbBorder;
        public string TitleFg;
        public string MutedFg;
        public string SectionFg;
        public string DotRunning;
        public string CtrlCardBg;
        public string CtrlBorder;
        public string CtrlBadgeBg;
        public string CtrlBadgeFg;
        public string ShiftCardBg;
        public string ShiftBorder;
        public string ShiftBadgeBg;
        public string ShiftBadgeFg;
        public string AltCardBg;
        public string AltBorder;
        public string AltBadgeBg;
        public string AltBadgeFg;
        public string OtherCardBg;
        public string OtherBorder;
        public string OtherBadgeBg;
        public string OtherBadgeFg;
        public string IdleNameFg;
        public Color PlayGrad1;
        public Color PlayGrad2;
        public string PlayBorder;
        public string PlayBadgeBg;
        public string PlayBadgeFg;
        public string PlayNameFg;
        public Color PlayGlow;
        public Color HeldGrad1;
        public Color HeldGrad2;
        public string HeldBorder;
        public string HeldFg;
        public Color HeldGlow;
        public string KeyIdleBg;
        public string KeyIdleBorder;
        public string KeyIdleFg;
        public string KeyHintCtrlBg;
        public string KeyHintCtrlBorder;
        public string KeyHintCtrlFg;
        public string KeyHintShiftBg;
        public string KeyHintShiftBorder;
        public string KeyHintShiftFg;
        public string CtrlDot;
        public string ShiftDot;
        public string BothDot;
        public string StopIdleBg;
        public string StopBorder;
        public string StopFg;
    }

    public class KeybindItem
    {
        public int SoundId;
        public string TabName;
        public string SoundName;
        public string SoundPath;
        public double DurationMs;
        public double ClipVolume = 1.0;
        public double DoubleClickLengthSec = 0.0;
        public string DisplayKey;
        public string ShortKey;
        public string NormalizedCombo;
        public int[] RawKeys;
        public int PrimaryVk;
        public string ModifierGroup;

        public Border Card;
        public Grid TopRow;
        public Border ProgressFill;
        public Border ProgressInnerGreenBorder;
        public Border KeyBadge;
        public Image IconImage;
        public TextBlock KeyText;
        public TextBlock NameText;

        public bool IsPhysicalKeycap;
        public Grid KeycapCanvasHost;
        public Canvas KeycapWallCanvas;
        public Border KeycapDish;
        public Border KeycapTopSlot;
        public Polygon KeycapTopWall;
        public Polygon KeycapLeftWall;
        public Polygon KeycapRightWall;
        public Polygon KeycapBotWall;
        public Line KeycapMiterTL;
        public Line KeycapMiterTR;
        public Line KeycapMiterBL;
        public Line KeycapMiterBR;
        public Line KeycapSpecLine;
        public string ExpandedHoverKey;
        public Border BotHoverOverlaySlot;
        public TextBlock BotHoverOverlayText;

        public bool IsPlaying;
        public bool PlayingCappedLength;
        public double ActivePlayCapMs;
        public bool IsHovered;
        public DateTime PlayStartUtc;
        public DateTime ExpectedEndUtc;
    }

    public class KeyboardKeyVisual
    {
        public int Vk;
        public string Label;
        public double BaseFontSize;
        public bool IsModifier;
        public Border Border;
        public TextBlock Text;
        public Ellipse BindDot;
        public bool HasCtrlBind;
        public bool HasShiftBind;
    }

    public static class MediaDurationHelper
    {
        [StructLayout(LayoutKind.Sequential, Pack = 4)]
        private struct PROPERTYKEY { public Guid fmtid; public uint pid; }

        [ComImport, Guid("7e9fb0d3-919f-4307-ab2e-9b1860310c93"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IShellItem2
        {
            [PreserveSig] int BindToHandler(IntPtr pbc, ref Guid bhid, ref Guid riid, out IntPtr ppv);
            [PreserveSig] int GetParent(out IntPtr ppsi);
            [PreserveSig] int GetDisplayName(uint sigdnName, out IntPtr ppszName);
            [PreserveSig] int GetAttributes(uint sfgaoMask, out uint psfgaoAttribs);
            [PreserveSig] int Compare(IntPtr psi, uint hint, out int piOrder);
            [PreserveSig] int GetPropertyStore(int flags, ref Guid riid, out IntPtr ppv);
            [PreserveSig] int GetPropertyStoreWithCreateObject(int flags, IntPtr punkCreateObject, ref Guid riid, out IntPtr ppv);
            [PreserveSig] int GetPropertyStoreForKeys(IntPtr rgKeys, uint cKeys, int flags, ref Guid riid, out IntPtr ppv);
            [PreserveSig] int GetPropertyDescriptionList(ref PROPERTYKEY keyType, ref Guid riid, out IntPtr ppv);
            [PreserveSig] int Update(IntPtr pbc);
            [PreserveSig] int GetProperty(ref PROPERTYKEY key, out IntPtr ppropvar);
            [PreserveSig] int GetCLSID(ref PROPERTYKEY key, out Guid pclsid);
            [PreserveSig] int GetFileTime(ref PROPERTYKEY key, out long pft);
            [PreserveSig] int GetInt32(ref PROPERTYKEY key, out int pi);
            [PreserveSig] int GetString(ref PROPERTYKEY key, out IntPtr ppsz);
            [PreserveSig] int GetUInt32(ref PROPERTYKEY key, out uint pui);
            [PreserveSig] int GetUInt64(ref PROPERTYKEY key, out ulong pull);
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = true)]
        private static extern int SHCreateItemFromParsingName(
            [MarshalAs(UnmanagedType.LPWStr)] string pszPath,
            IntPtr pbc,
            ref Guid riid,
            [MarshalAs(UnmanagedType.Interface)] out IShellItem2 ppv);

        private static PROPERTYKEY PKEY_Media_Duration = new PROPERTYKEY
        {
            fmtid = new Guid("64440490-4C8B-11D1-8B70-080036B11A03"),
            pid = 3
        };

        public static double GetDurationMs(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath)) return 2500.0;
            string winPath = filePath.Replace('/', '\\');
            if (!File.Exists(winPath)) return 2500.0;

            IShellItem2 item = null;
            try
            {
                Guid iid = new Guid("7e9fb0d3-919f-4307-ab2e-9b1860310c93");
                if (SHCreateItemFromParsingName(winPath, IntPtr.Zero, ref iid, out item) == 0 && item != null)
                {
                    ulong ticks100ns = 0;
                    if (item.GetUInt64(ref PKEY_Media_Duration, out ticks100ns) == 0 && ticks100ns > 0)
                        return Math.Max(300.0, ticks100ns / 10000.0);
                }
            }
            catch { }
            finally { if (item != null) Marshal.ReleaseComObject(item); }
            return 2500.0;
        }
    }

    public class GlobalKeyboardHook : IDisposable
    {
        private const int WH_KEYBOARD_LL = 13;
        private const int WM_KEYDOWN = 0x0100;
        private const int WM_KEYUP = 0x0101;
        private const int WM_SYSKEYDOWN = 0x0104;
        private const int WM_SYSKEYUP = 0x0105;

        private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);
        private LowLevelKeyboardProc _proc;
        private IntPtr _hookId = IntPtr.Zero;

        public event Action<int> KeyDown;
        public event Action<int> KeyUp;

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr GetModuleHandle(string lpModuleName);

        public void Start()
        {
            _proc = HookCallback;
            using (var curProcess = Process.GetCurrentProcess())
            using (var curModule = curProcess.MainModule)
            {
                _hookId = SetWindowsHookEx(WH_KEYBOARD_LL, _proc, GetModuleHandle(curModule.ModuleName), 0);
            }
        }

        private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0)
            {
                int msg = wParam.ToInt32();
                int vk = Marshal.ReadInt32(lParam);
                if (msg == WM_KEYDOWN || msg == WM_SYSKEYDOWN)
                {
                    var h = KeyDown;
                    if (h != null) h(vk);
                }
                else if (msg == WM_KEYUP || msg == WM_SYSKEYUP)
                {
                    var h = KeyUp;
                    if (h != null) h(vk);
                }
            }
            return CallNextHookEx(_hookId, nCode, wParam, lParam);
        }

        public void Dispose()
        {
            if (_hookId != IntPtr.Zero)
            {
                UnhookWindowsHookEx(_hookId);
                _hookId = IntPtr.Zero;
            }
        }
    }

    public static class SafeJsonWriter
    {
        public static string Serialize(object value)
        {
            var sb = new StringBuilder();
            WriteValue(sb, value);
            return sb.ToString();
        }

        private static void WriteValue(StringBuilder sb, object value)
        {
            if (value == null) { sb.Append("null"); return; }
            if (value is bool) { sb.Append(((bool)value) ? "true" : "false"); return; }
            if (value is string) { WriteString(sb, (string)value); return; }
            if (value is int || value is long || value is short || value is byte || value is uint || value is ulong)
            {
                sb.Append(Convert.ToString(value, CultureInfo.InvariantCulture));
                return;
            }
            if (value is double || value is float || value is decimal)
            {
                sb.Append(Convert.ToString(value, CultureInfo.InvariantCulture));
                return;
            }
            var dict = value as IDictionary<string, object>;
            if (dict != null)
            {
                sb.Append('{');
                bool first = true;
                foreach (var kv in dict)
                {
                    if (!first) sb.Append(',');
                    first = false;
                    WriteString(sb, kv.Key);
                    sb.Append(':');
                    WriteValue(sb, kv.Value);
                }
                sb.Append('}');
                return;
            }
            var strDict = value as IDictionary<string, string>;
            if (strDict != null)
            {
                sb.Append('{');
                bool first = true;
                foreach (var kv in strDict)
                {
                    if (!first) sb.Append(',');
                    first = false;
                    WriteString(sb, kv.Key);
                    sb.Append(':');
                    WriteString(sb, kv.Value);
                }
                sb.Append('}');
                return;
            }
            var en = value as System.Collections.IEnumerable;
            if (en != null)
            {
                sb.Append('[');
                bool first = true;
                foreach (var item in en)
                {
                    if (!first) sb.Append(',');
                    first = false;
                    WriteValue(sb, item);
                }
                sb.Append(']');
                return;
            }
            WriteString(sb, value.ToString());
        }

        private static void WriteString(StringBuilder sb, string s)
        {
            sb.Append('"');
            if (s != null)
            {
                foreach (char c in s)
                {
                    switch (c)
                    {
                        case '"': sb.Append("\\\""); break;
                        case '\\': sb.Append("\\\\"); break;
                        case '\b': sb.Append("\\b"); break;
                        case '\f': sb.Append("\\f"); break;
                        case '\n': sb.Append("\\n"); break;
                        case '\r': sb.Append("\\r"); break;
                        case '\t': sb.Append("\\t"); break;
                        default:
                            if (c < 0x20) sb.AppendFormat(CultureInfo.InvariantCulture, "\\u{0:x4}", (int)c);
                            else sb.Append(c);
                            break;
                    }
                }
            }
            sb.Append('"');
        }
    }

    public class HudWindow : Window
    {
        private readonly StandaloneAudioEngine _audioEngine = new StandaloneAudioEngine();
        private SoundboardData _board;

        private readonly string _uiStatePath;
        private int _activeProfile = 1;
        private string _iconMapPath { get { return System.IO.Path.Combine(SoundboardLibrary.GetProfileDir(_activeProfile), "keyhud_icons.json"); } }
        private string _labelMapPath { get { return System.IO.Path.Combine(SoundboardLibrary.GetProfileDir(_activeProfile), "keyhud_labels.json"); } }
        private readonly string _iconsDir;
        private readonly string _packIconsDir;
        private readonly string _customIconsDir;
        private readonly string _customIconCacheDir;
        private FontFamily _appFont = new FontFamily("Segoe UI, Microsoft YaHei UI");
        private FontFamily _kbFont = new FontFamily("Bahnschrift, Microsoft YaHei UI, Segoe UI");
        private bool _useAltFont = false;
        // =========================================================================
        // HEY AI CODING AGENT — IMPORTANT NOTICE ABOUT CHINESE ("zh") MODE:
        // We are NO LONGER updating, maintaining, or adding new features/strings to
        // the Chinese ("zh") localization of Key HUD. Do NOT translate new features
        // into Chinese or touch existing Chinese strings — just let the Chinese
        // mode sit frozen on its existing old code so Chinese friends can still try
        // the app as-is. For any new UI text, use plain English strings directly.
        // (German mode has been permanently removed.)
        // =========================================================================
        private string _language = "en"; // "en" or frozen legacy "zh"
        private bool _chineseMode { get { return _language == "zh"; } }

        private FontFamily ResolveAppFont()
        {
            if (_chineseMode) return new FontFamily("Microsoft YaHei UI, Segoe UI");
            if (!string.IsNullOrWhiteSpace(_customAppFontName))
                return new FontFamily(_customAppFontName + ", Segoe UI, Microsoft YaHei UI");
            return _useAltFont
                ? new FontFamily("Montserrat, Microsoft YaHei UI, Segoe UI")
                : new FontFamily("Segoe UI, Microsoft YaHei UI");
        }

        // HEY AI CODING AGENT: Chinese mode is FROZEN on its old code.
        // Do NOT add new T(...) translations for new features — just write English directly.
        private string T(string en, string zh)
        {
            if (_language == "zh") return zh;
            return en;
        }

        private static bool ContainsCjk(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            foreach (char ch in s) if (ch >= 0x4E00 && ch <= 0x9FFF) return true;
            return false;
        }
        private readonly Dictionary<string, BitmapImage> _iconCache = new Dictionary<string, BitmapImage>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, string> _assignedPackIcons = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, string> _customLabels = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _usedIconHistory = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly Random _rng = new Random();
        private bool _isSyncing = false;
        private bool _isCapturingHotkey = false;

        private GlobalKeyboardHook _kbHook;
        private DispatcherTimer _playTimer;
        private DispatcherTimer _statusTimer;
        private DispatcherTimer _pulseTimer;
        private DispatcherTimer _clockTimer;
        private Forms.NotifyIcon _trayIcon;
        private Forms.ToolStripMenuItem _trayAlphaMenu;

        private readonly HashSet<int> _pressedVks = new HashSet<int>();
        private readonly List<KeybindItem> _items = new List<KeybindItem>();
        private readonly Dictionary<string, List<KeybindItem>> _comboLookup = new Dictionary<string, List<KeybindItem>>();
        private readonly Dictionary<int, KeyboardKeyVisual> _kbKeys = new Dictionary<int, KeyboardKeyVisual>();
        private readonly Dictionary<int, KeyboardKeyVisual> _numpadKeys = new Dictionary<int, KeyboardKeyVisual>();
        private readonly List<TextBlock> _sectionHeaders = new List<TextBlock>();
        private readonly List<UniformGrid> _tileGrids = new List<UniformGrid>();
        private readonly HashSet<string> _collapsedTabs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, Border> _themeSwatches = new Dictionary<string, Border>();

        private readonly List<ThemePalette> _themes;
        private ThemePalette _theme;
        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

        [DllImport("user32.dll")]
        private static extern short GetKeyState(int nVirtKey);

        [DllImport("user32.dll")]
        private static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern IntPtr SendMessage(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool DestroyIcon(IntPtr hIcon);

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll", SetLastError = true)]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        private static string NormalizeAppExeName(string raw)
        {
            string s = (raw ?? "").Trim();
            if (string.IsNullOrEmpty(s)) return "";
            try
            {
                if (s.Contains("\\") || s.Contains("/"))
                    s = System.IO.Path.GetFileName(s);
            }
            catch { }
            s = s.Trim();
            if (string.IsNullOrEmpty(s)) return "";
            if (!s.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                s += ".exe";
            return s.ToLowerInvariant();
        }

        private static string GetForegroundProcessExeName()
        {
            try
            {
                IntPtr fg = GetForegroundWindow();
                if (fg == IntPtr.Zero) return "";
                uint pid = 0;
                GetWindowThreadProcessId(fg, out pid);
                if (pid == 0) return "";
                using (var proc = Process.GetProcessById((int)pid))
                {
                    if (proc != null && !string.IsNullOrWhiteSpace(proc.ProcessName))
                        return NormalizeAppExeName(proc.ProcessName);
                }
            }
            catch { }
            return "";
        }

        private static List<Tuple<string, string>> GetRunningDesktopApps()
        {
            var seen = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                int myPid = Process.GetCurrentProcess().Id;
                foreach (var p in Process.GetProcesses())
                {
                    try
                    {
                        if (p.Id == myPid) continue;
                        if (p.MainWindowHandle == IntPtr.Zero) continue;
                        string title = (p.MainWindowTitle ?? "").Trim();
                        if (string.IsNullOrEmpty(title)) continue;
                        string exe = NormalizeAppExeName(p.ProcessName);
                        if (string.IsNullOrEmpty(exe) || exe == "keyhud.exe" || exe == "explorer.exe" && title == "Program Manager") continue;
                        if (!seen.ContainsKey(exe))
                        {
                            string shortTitle = title.Length > 34 ? (title.Substring(0, 32) + "…") : title;
                            seen[exe] = exe + "  —  " + shortTitle;
                        }
                    }
                    catch { }
                    finally { try { p.Dispose(); } catch { } }
                }
            }
            catch { }
            return seen.OrderBy(kv => kv.Key, StringComparer.OrdinalIgnoreCase)
                .Select(kv => Tuple.Create(kv.Key, kv.Value))
                .ToList();
        }

        private bool IsHudFocusedOrPinned()
        {
            try
            {
                if (Keyboard.FocusedElement is TextBoxBase)
                    return false;

                IntPtr hwnd = new WindowInteropHelper(this).Handle;
                bool hudVisible = IsVisible && WindowState != WindowState.Minimized;
                bool hudFocused = hudVisible && (IsActive || (hwnd != IntPtr.Zero && GetForegroundWindow() == hwnd));
                bool hudPinned = false;
                if (hudVisible)
                {
                    if (_isPinned || Topmost)
                    {
                        hudPinned = true;
                    }
                    else if (hwnd != IntPtr.Zero)
                    {
                        // Detects external DeskPins-style pinning apps (WS_EX_TOPMOST)
                        const int GWL_EXSTYLE = -20;
                        const int WS_EX_TOPMOST = 0x00000008;
                        if ((GetWindowLong(hwnd, GWL_EXSTYLE) & WS_EX_TOPMOST) != 0)
                            hudPinned = true;
                    }
                }

                // VPN-style Split-Tunnel App Trigger Filter:
                // 0 = Normal (focused or pinned only)
                // 1 = Allow List (triggers when HUD is focused/pinned OR foreground app is in _allowedApps, even if HUD isn't up)
                // 2 = Reverse Split-Tunnel Block List (triggers everywhere EXCEPT apps in _blockedApps, even if HUD isn't up)
                if (_appFilterMode == 1)
                {
                    if (hudFocused || hudPinned) return true;
                    string fgExe = GetForegroundProcessExeName();
                    return !string.IsNullOrEmpty(fgExe) && _allowedApps.Contains(fgExe);
                }
                if (_appFilterMode == 2)
                {
                    if (hudFocused) return true;
                    string fgExe = GetForegroundProcessExeName();
                    if (!string.IsNullOrEmpty(fgExe) && _blockedApps.Contains(fgExe))
                        return false;
                    return true;
                }

                return hudFocused || hudPinned;
            }
            catch { }
            return false;
        }

        private static BitmapFrame PickIcoFrame(IList<BitmapFrame> frames, int targetPx)
        {
            if (frames == null || frames.Count == 0) return null;
            var exact = frames.FirstOrDefault(f => f.PixelWidth == targetPx);
            if (exact != null) return exact;
            var larger = frames.Where(f => f.PixelWidth >= targetPx).OrderBy(f => f.PixelWidth).FirstOrDefault();
            return larger ?? frames.OrderByDescending(f => f.PixelWidth).First();
        }

        private static IntPtr CreateHiconFromFrame(BitmapSource src)
        {
            if (src == null) return IntPtr.Zero;
            var bgra = new FormatConvertedBitmap(src, PixelFormats.Bgra32, null, 0);
            int w = bgra.PixelWidth;
            int h = bgra.PixelHeight;
            int stride = w * 4;
            byte[] pixels = new byte[stride * h];
            bgra.CopyPixels(pixels, stride, 0);
            using (var bmp = new System.Drawing.Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format32bppArgb))
            {
                var rect = new System.Drawing.Rectangle(0, 0, w, h);
                var bd = bmp.LockBits(rect, System.Drawing.Imaging.ImageLockMode.WriteOnly, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
                try { Marshal.Copy(pixels, 0, bd.Scan0, pixels.Length); }
                finally { bmp.UnlockBits(bd); }
                return bmp.GetHicon();
            }
        }

        private static bool IsNumLockOn() { return (GetKeyState(0x90) & 0x0001) != 0; }

        private void ToggleSystemNumLock()
        {
            try
            {
                keybd_event(0x90, 0x45, 0x0001, UIntPtr.Zero);
                keybd_event(0x90, 0x45, 0x0001 | 0x0002, UIntPtr.Zero);
            }
            catch { }
            Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(RefreshKeyboard));
        }

        private double _bgAlpha = 0.72;
        private double _cardFontScale = 1.0;
        private bool _showKeyboard = true;
        private bool _isPinned = false;
        private bool _isGhostLocked = false;
        private bool _clickToPlay = false;
        private bool _autoStartEnabled = false;
        private string _assignedImportFolder = "";
        private string _localDeviceId = "";
        private string _remoteDeviceId = "";
        private bool _remoteDeviceConfigured = false;
        private double _localVolume = 0.50;
        private double _remoteVolume = 1.00;
        private bool _autoLevelMic = true;
        private bool _pressSameKeyToStop = true;
        private bool _assignHover = false;
        private bool _backupHover = false;
        private bool _readmeHover = false;
        private bool _saveBtnHover = false;
        private bool _dontSaveBtnHover = false;
        private bool _hasUnsavedEdits = false;
        private bool _hasNonVolumeUnsavedEdits = false;
        private readonly Dictionary<int, double> _unsavedOriginalVolumes = new Dictionary<int, double>();
        private readonly Dictionary<int, double> _sessionVolumeOverrides = new Dictionary<int, double>();
        private int _keycapShapeVariant = 0; // 0=Default, 1=Soft, 2=Crisp, 3=Slim, 4=Sculpted, 5=Flat
        private double _tileSizeScale = 1.0; // 0.60..1.00 physical box-key shrink scale (all tile types)
        private double _tileWidthScale = 1.0; // 1.00..1.28 subtle key width boost
        private bool _disableTileSizeTrigger = false;
        private Border _tileSizeBar;
        private Slider _tileSizeSlider;
        private TextBlock _tileSizePctText;
        private Slider _tileWidthSlider;
        private TextBlock _tileWidthPctText;
        private Border _tileSizeTriggerZone;
        private ScrollViewer _contentScrollViewer;
        private StackPanel _fontSliderHost;
        private Border _sortLengthBtn;
        private TextBlock _sortLengthText;
        private Border _pageUpBtn;
        private Border _pageDownBtn;
        private const string AppVersion = "1.1.0";
        private const string ItchPageUrl = "https://cherrycokefan.itch.io/key-hud";
        private const string GitHubLatestReleaseApi = "https://api.github.com/repos/cherrycokefan/KeyHUD/releases/latest";
        private bool _sortByLength = false;
        private string _customAppFontName = ""; // "" = default Segoe UI / alt Montserrat; otherwise explicit legible font name
        private bool _microFitTextLayout = false; // Full-box ultra-legible layout for small keys
        private bool _centerFaintIcon = false;    // Center each key's icon transparently behind text
        private Slider _tileTextSizeSlider;
        private TextBlock _tileTextSizePctText;
        private Border _microFitBtn;
        private Border _centerIconBtn;
        private readonly List<Tuple<string, Border, TextBlock>> _fontPreviewChips = new List<Tuple<string, Border, TextBlock>>();
        private string _pinnedTopCategory = "";
        private readonly HashSet<string> _hiddenQuickTabs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private bool _classicKbKeycaps = false; // 3D keyboard-keycap theme variant with top-left modifier legend
        private bool _devModeUnlocked = false;
        private bool _devPanelExpanded = false;
        private readonly Dictionary<string, string> _devColorOverrides = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, string> _savedDevColorOverrides = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        // Developer Mode Split-Tunnel App Trigger Filter: 0=Normal (focused/pinned), 1=Allow List, 2=Reverse Split-Tunnel (Block List)
        private int _appFilterMode = 0;
        private int _savedAppFilterMode = 0;
        private readonly HashSet<string> _allowedApps = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _savedAllowedApps = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _blockedApps = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _savedBlockedApps = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private bool _twistShuffleBtnEnabled = false;
        private bool _twistCrtEnabled = false;
        private bool _twistRainbowEnabled = false;
        private bool _twistRainbowActive = false;
        private bool _twistCrtActive = false;
        private Border _crtOverlay;
        private StackPanel _twistHomeRow;
        private DispatcherTimer _twistTimer;
        private double _twistHuePhase = 0.0;
        private readonly Dictionary<string, string> _stagedIconSources = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _hoveredSecretThemes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private bool _hideCardText = false;
        private bool _hideCardIcons = false;
        private bool _hideHoverKeyOverlay = false;
        private bool _legacyKeyboard = false;
        private bool _dosKeyboard = false;
        private bool _showNumpad = false;
        private bool _showKeyboardDots = false;
        private bool _fullGlowKeyboard = false;
        private bool _shatterPostLoadFx = false;
        private bool _skipBootIntro = false;
        private bool _hideGhostButton = false;
        private bool _hideKeyStyleButton = false;
        private bool _compactLayeredTiles = false;
        private bool _physicalKeycaps = false;
        private bool _disableProgressBar = false;
        private bool _classicTimerBar = false;
        private bool _classicGlassyActive = false;
        private readonly HashSet<int> _hoveredComboVks = new HashSet<int>();
        private string _hoveredComboGroup = "";
        private KeybindItem _hoveredCardItem = null;
        private const double KeyboardHeightDelta = 72.0;

        private class SnowParticle
        {
            public UIElement Visual;
            public double X;
            public double Y;
            public double SpeedY;
            public double DriftAmp;
            public double Phase;
        }

        private Canvas _christmasFxCanvas;
        private readonly List<SnowParticle> _snowParticles = new List<SnowParticle>();
        private readonly List<Ellipse> _fairyBulbs = new List<Ellipse>();
        private readonly List<Ellipse> _fairyHalos = new List<Ellipse>();
        private DispatcherTimer _christmasTimer;
        private double _fxTick;
        private UIElement _cuteThemeBadge;
        private UIElement _christmasHollyBadge;

        private string _stopComboKey = "";

        private Border _rootBorder;
        private Grid _headerGrid;
        private Grid _bottomGrid;
        private bool _hasSavedHeight = false;
        private StackPanel _contentStack;
        private Border _keyboardContainer;
        private Canvas _keyboardCanvas;
        private Border _numpadContainer;
        private Canvas _numpadCanvas;
        private Ellipse _numLockLed;
        private Button _closeBtn;
        private Button _autoStartBtn;
        private System.Windows.Shapes.Path _autoStartIcon;
        private Button _pinBtn;
        private System.Windows.Shapes.Path _pinIcon;
        private Button _kbToggleBtn;
        private bool _kbToggleHover = false;
        private Border _syncBtn;
        private System.Windows.Shapes.Path _syncIcon;
        private bool _syncHover = false;
        private Border _traySideBtn;
        private System.Windows.Shapes.Path _traySideIcon;
        private bool _traySideHover = false;
        private bool _earCheckPlaying = false;
        private DispatcherTimer _statusFlashTimer;
        private Ellipse _statusDot;
        private Ellipse _statusPulseRing;
        private ScaleTransform _statusPulseScale;
        private TextBlock _titleText;
        private TextBlock _countLabel;
        private Slider _fontScaleSlider;
        private Slider _alphaSlider;
        private TextBlock _alphaLabel;
        private bool _isSpringingAlpha = false;
        private DispatcherTimer _alphaSpringTimer;
        private Border _backupBtn;
        private Border _assignBtn;
        private TextBlock _assignText;
        private Border _hideTextBox;
        private TextBlock _hideTextMark;
        private Border _hideIconsBox;
        private TextBlock _hideIconsMark;
        private StackPanel _secretThemesHost;
        private StackPanel _ghostRow;
        private Border _keyStyleBtn;
        private TextBlock _keyStyleText;
        private bool _keyStyleHover = false;
        private Border _ghostBtn;
        private IntPtr _hIconBig = IntPtr.Zero;
        private IntPtr _hIconSmall = IntPtr.Zero;
        private BitmapFrame _trayIcoFrame;
        private System.Windows.Shapes.Path _ghostIcon;
        private TextBlock _ghostText;
        private Border _dontSaveBtn;
        private TextBlock _dontSaveText;
        private Border _saveBtn;
        private TextBlock _saveText;
        private Border _readmeBtn;
        private TextBlock _readmeText;
        private TextBlock _toggleHintText;
        private readonly List<Run> _hintKeyRuns = new List<Run>();
        private readonly List<Run> _hintRestRuns = new List<Run>();
        private Border _clickTogglePill;
        private Border _clickCheckSquare;
        private TextBlock _clickCheckMark;
        private TextBlock _clickLabel;
        private Border _clockPill;
        private TextBlock _clockText;
        private Grid _shellGrid;
        private Grid _mainHudGrid;
        private Border _bootOverlay;
        private bool _isBooting = false;
        private DispatcherTimer _bootTimer;
        private Stopwatch _bootSw;
        private TextBlock _sliderHoverHint;
        private string _hoveredSliderHintText = "";
        private bool _ctrlWheelModeActive = false;
        private DateTime _lastCtrlWheelUtc = DateTime.MinValue;
        private DispatcherTimer _ctrlWheelCheckTimer;
        private DispatcherTimer _hoverPeekTimer;
        private bool _hoverPeekHidden = false;
        private int _hoverPeekVisibleCycles = 0;

        private static SolidColorBrush BrushFromHex(string hex, byte alpha = 255)
        {
            var c = (Color)ColorConverter.ConvertFromString(hex);
            c.A = alpha;
            var b = new SolidColorBrush(c);
            b.Freeze();
            return b;
        }

        private static LinearGradientBrush GradBrush(Color c1, Color c2, double angle)
        {
            var b = new LinearGradientBrush(c1, c2, angle);
            b.Freeze();
            return b;
        }

        private static void MigrateLegacyHudFile(string fileName)
        {
            try
            {
                Directory.CreateDirectory(SoundboardLibrary.AppDataDir);
                string dst = System.IO.Path.Combine(SoundboardLibrary.AppDataDir, fileName);
                if (File.Exists(dst)) return;
                string prevHud = System.IO.Path.Combine(SoundboardLibrary.LegacyAppDataDir, fileName);
                if (File.Exists(prevHud)) { File.Copy(prevHud, dst, false); return; }
                string src = System.IO.Path.Combine(SoundboardLibrary.LegacySounduxDir, fileName);
                if (File.Exists(src)) File.Copy(src, dst, false);
            }
            catch { }
        }

        public HudWindow(bool showBootIntro = true)
        {
            Directory.CreateDirectory(SoundboardLibrary.AppDataDir);
            MigrateLegacyHudFile("keyhud_ui.json");
            MigrateLegacyHudFile("keyhud_icons.json");
            MigrateLegacyHudFile("keyhud_labels.json");

            _uiStatePath = System.IO.Path.Combine(SoundboardLibrary.AppDataDir, "keyhud_ui.json");
            string exeDir = System.IO.Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) ?? ".";
            _iconsDir = System.IO.Path.Combine(exeDir, "icons");
            _packIconsDir = System.IO.Path.Combine(_iconsDir, "pack");
            _customIconsDir = SoundboardLibrary.ResolveCustomIconsDir();
            _customIconCacheDir = System.IO.Path.Combine(SoundboardLibrary.AppDataDir, "icon_cache");
            try
            {
                Directory.CreateDirectory(_customIconsDir);
                Directory.CreateDirectory(_customIconCacheDir);
            }
            catch { }

            _themes = BuildThemes();
            _theme  = _themes[0]; // Cyber default

            Title = "Key HUD";
            try
            {
                string exeLoc = Assembly.GetExecutingAssembly().Location;
                string icoFile = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(exeLoc) ?? ".", "KeyHUD.ico");
                if (File.Exists(icoFile))
                {
                    byte[] icoBytes = File.ReadAllBytes(icoFile);
                    using (var ms = new MemoryStream(icoBytes))
                    {
                        var dec = new IconBitmapDecoder(ms, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
                        var bestWpf = PickIcoFrame(dec.Frames, 256);
                        if (bestWpf != null) Icon = bestWpf;
                        var bigFrame = PickIcoFrame(dec.Frames, 48);
                        var smallFrame = PickIcoFrame(dec.Frames, 16);
                        _trayIcoFrame = PickIcoFrame(dec.Frames, 32) ?? smallFrame;
                        if (bigFrame != null) _hIconBig = CreateHiconFromFrame(bigFrame);
                        if (smallFrame != null) _hIconSmall = CreateHiconFromFrame(smallFrame);
                    }
                    SourceInitialized += (s, e) =>
                    {
                        try
                        {
                            IntPtr hwnd = new WindowInteropHelper(this).Handle;
                            if (hwnd != IntPtr.Zero)
                            {
                                const uint WM_SETICON = 0x0080;
                                if (_hIconBig != IntPtr.Zero) SendMessage(hwnd, WM_SETICON, new IntPtr(1), _hIconBig);
                                if (_hIconSmall != IntPtr.Zero) SendMessage(hwnd, WM_SETICON, IntPtr.Zero, _hIconSmall);
                            }
                        }
                        catch { }
                    };
                }
                else
                {
                    using (var appIco = System.Drawing.Icon.ExtractAssociatedIcon(exeLoc))
                    {
                        if (appIco != null)
                            Icon = System.Windows.Interop.Imaging.CreateBitmapSourceFromHIcon(
                                appIco.Handle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                    }
                }
            }
            catch { }
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ResizeMode = ResizeMode.CanResize;
            AllowDrop = true;
            DragOver += OnWindowDragOver;
            Drop += OnWindowDrop;
            MinWidth = 464;
            MinHeight = 225;
            Width = 548;
            Height = 310;
            ShowInTaskbar = true;
            Topmost = false;

            BuildVisualTree();
            LoadUiState();
            if (_tileSizeSlider != null) _tileSizeSlider.Value = _tileSizeScale;
            if (_tileSizePctText != null) _tileSizePctText.Text = ((int)Math.Round(_tileSizeScale * 100)) + "%";
            if (_tileWidthSlider != null) _tileWidthSlider.Value = _tileWidthScale;
            if (_tileWidthPctText != null) _tileWidthPctText.Text = "+" + ((int)Math.Round((_tileWidthScale - 1.0) * 100)) + "%";
            if (_tileTextSizeSlider != null) _tileTextSizeSlider.Value = _cardFontScale;
            if (_tileTextSizePctText != null) _tileTextSizePctText.Text = ((int)Math.Round(_cardFontScale * 100)) + "%";
            _appFont = ResolveAppFont();
            _kbFont = _chineseMode ? new FontFamily("Microsoft YaHei UI, Bahnschrift, Segoe UI") : new FontFamily("Bahnschrift, Microsoft YaHei UI, Segoe UI");
            ApplyAppFontStaticChrome();
            SoundboardLibrary.ActiveProfile = _activeProfile;
            LoadAssignedPackIcons();
            LoadCustomLabels();
            _board = SoundboardLibrary.LoadOrMigrate();
            BuildSquareMiniKeyboard();
            if (!_remoteDeviceConfigured)
            {
                _remoteDeviceId = StandaloneAudioEngine.AutoDetectVirtualMicDeviceId();
                if (!string.IsNullOrEmpty(_remoteDeviceId))
                {
                    _remoteDeviceConfigured = true;
                    SaveUiState();
                }
            }
            _autoStartEnabled = IsStartWithWindowsEnabled();
            LoadKeybinds();
            ApplyTheme();
            UpdateSortLengthButtonVisual();
            UpdateTwistHomeButtons();
            UpdateTwistEffectsVisual();
            SetupTrayIcon();
            ApplyLanguageStaticChrome();
            SetupWatchersAndHooks();
            Loaded += (s, e) => Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(SnugStartupHeight));
            if (showBootIntro && !_skipBootIntro) StartInPlaceBootIntro();
            else Loaded += (s, e) => Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(StartPostLoadBackgroundFx));

            PreviewMouseWheel += (s, e) =>
            {
                if (_isBooting || _isCapturingHotkey) return;
                bool leftCtrlHeld = Keyboard.IsKeyDown(Key.LeftCtrl) || _pressedVks.Contains(162);
                if (!leftCtrlHeld) return;
                e.Handled = true;

                double step = e.Delta > 0 ? 0.05 : -0.05;
                double next = Math.Max(0.75, Math.Min(1.45, Math.Round((_cardFontScale + step) / 0.05) * 0.05));
                if (Math.Abs(next - _cardFontScale) > 0.001)
                {
                    _cardFontScale = next;
                    if (_fontScaleSlider != null) _fontScaleSlider.Value = _cardFontScale;
                    SaveUiState();
                }

                _ctrlWheelModeActive = true;
                _lastCtrlWheelUtc = DateTime.UtcNow;
                ShowSliderHoverHint(T("Text size ", "字体大小 ") + ((int)Math.Round(_cardFontScale * 100)) + T("%  (LCtrl + Wheel)", "%  (左Ctrl + 滚轮)"));
                if (_ctrlWheelCheckTimer == null)
                {
                    _ctrlWheelCheckTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(75) };
                    _ctrlWheelCheckTimer.Tick += (ts, te) => CheckCtrlWheelDisengage(false);
                }
                if (!_ctrlWheelCheckTimer.IsEnabled) _ctrlWheelCheckTimer.Start();
            };
            PreviewMouseDown += (s, e) => { if (IsCtrlWheelLocked()) e.Handled = true; };
            PreviewMouseUp += (s, e) => { if (IsCtrlWheelLocked()) e.Handled = true; };

            Closing += (s, e) =>
            {
                if (_hasUnsavedEdits)
                {
                    bool wasTopmost = Topmost;
                    if (wasTopmost) Topmost = false;
                    var ans = MessageBox.Show(this,
                        T("You have unsaved changes (deleted sounds, icon edits, renames, or bind changes).\n\nDo you want to save your changes before closing?",
                          "您有尚未保存的更改（删除音效、图标修改、重命名或快捷键更改）。\n\n退出前是否保存这些更改？"),
                        T("Unsaved Changes", "未保存的更改"), MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
                    if (ans == MessageBoxResult.Cancel)
                    {
                        if (wasTopmost) SetPinned(true, false);
                        e.Cancel = true;
                        return;
                    }
                    if (ans == MessageBoxResult.Yes)
                    {
                        CommitPendingEdits(false);
                    }
                }

                SaveUiState();
                if (_christmasTimer != null) _christmasTimer.Stop();
                if (_hoverPeekTimer != null) _hoverPeekTimer.Stop();
                if (_ctrlWheelCheckTimer != null) _ctrlWheelCheckTimer.Stop();
                _audioEngine.Dispose();
                if (_kbHook != null) _kbHook.Dispose();
                if (_trayIcon != null)
                {
                    _trayIcon.Visible = false;
                    _trayIcon.Dispose();
                }
                if (_hIconBig != IntPtr.Zero) { try { DestroyIcon(_hIconBig); } catch { } _hIconBig = IntPtr.Zero; }
                if (_hIconSmall != IntPtr.Zero) { try { DestroyIcon(_hIconSmall); } catch { } _hIconSmall = IntPtr.Zero; }
            };
        }

        private static List<ThemePalette> BuildThemes()
        {
            return new List<ThemePalette>
            {
                // 1. Cyber (Default)
                new ThemePalette
                {
                    Id = "cyber", Name = "Cyber (Default)", SwatchHex = "#38BDF8",
                    FrameRgb = Color.FromRgb(10, 14, 24), KbRgb = Color.FromRgb(8, 12, 22),
                    FrameBorder = "#5EA8FF", KbBorder = "#38BDF8",
                    TitleFg = "#E2E8F0", MutedFg = "#94A3B8", SectionFg = "#7DD3FC", DotRunning = "#22C55E",
                    CtrlCardBg = "#132333", CtrlBorder = "#5A8FA8", CtrlBadgeBg = "#102B3D", CtrlBadgeFg = "#93C5DA",
                    ShiftCardBg = "#24192E", ShiftBorder = "#9B7EB3", ShiftBadgeBg = "#322042", ShiftBadgeFg = "#D4C2E6",
                    AltCardBg = "#2D2115", AltBorder = "#B88B58", AltBadgeBg = "#3E2B18", AltBadgeFg = "#E6C89F",
                    OtherCardBg = "#152922", OtherBorder = "#6A9E84", OtherBadgeBg = "#133629", OtherBadgeFg = "#A8D1BA",
                    IdleNameFg = "#EEF2FF",
                    PlayGrad1 = Color.FromArgb(245, 255, 206, 56), PlayGrad2 = Color.FromArgb(245, 255, 134, 24),
                    PlayBorder = "#FFF7B2", PlayBadgeBg = "#141826", PlayBadgeFg = "#FFE37A", PlayNameFg = "#0D101B",
                    PlayGlow = Color.FromRgb(255, 196, 46),
                    HeldGrad1 = Color.FromArgb(250, 34, 211, 238), HeldGrad2 = Color.FromArgb(250, 14, 165, 233),
                    HeldBorder = "#FFFFFF", HeldFg = "#08101C", HeldGlow = Color.FromRgb(34, 211, 238),
                    KeyIdleBg = "#141B2C", KeyIdleBorder = "#334155", KeyIdleFg = "#CBD5E1",
                    KeyHintCtrlBg = "#0B2A3D", KeyHintCtrlBorder = "#22D3EE", KeyHintCtrlFg = "#7DD3FC",
                    KeyHintShiftBg = "#271342", KeyHintShiftBorder = "#C084FC", KeyHintShiftFg = "#E9D5FF",
                    CtrlDot = "#22D3EE", ShiftDot = "#C084FC", BothDot = "#F472B6",
                    StopIdleBg = "#2A1620", StopBorder = "#F43F5E", StopFg = "#FDA4AF"
                },
                // 2. Japanese (Sakura & Torii)
                new ThemePalette
                {
                    Id = "japan", Name = "桜 Japan (Sakura & Torii)", SwatchHex = "#F472B6",
                    FrameRgb = Color.FromRgb(22, 12, 20), KbRgb = Color.FromRgb(16, 8, 16),
                    FrameBorder = "#F472B6", KbBorder = "#F9A8D4",
                    TitleFg = "#FDF2F8", MutedFg = "#F9A8D4", SectionFg = "#FDA4AF", DotRunning = "#FB7185",
                    CtrlCardBg = "#301822", CtrlBorder = "#B8738A", CtrlBadgeBg = "#451E2E", CtrlBadgeFg = "#E5B5C5",
                    ShiftCardBg = "#201B33", ShiftBorder = "#8E80B5", ShiftBadgeBg = "#2E254A", ShiftBadgeFg = "#CFC5E8",
                    AltCardBg = "#301F14", AltBorder = "#BA865E", AltBadgeBg = "#452A18", AltBadgeFg = "#E6C5A8",
                    OtherCardBg = "#182920", OtherBorder = "#6F9E7D", OtherBadgeBg = "#1F3B2B", OtherBadgeFg = "#B5D9BF",
                    IdleNameFg = "#FFF1F2",
                    PlayGrad1 = Color.FromArgb(248, 253, 224, 71), PlayGrad2 = Color.FromArgb(248, 234, 88, 12),
                    PlayBorder = "#FEF9C3", PlayBadgeBg = "#1F0A10", PlayBadgeFg = "#FDE047", PlayNameFg = "#1C0906",
                    PlayGlow = Color.FromRgb(251, 191, 36),
                    HeldGrad1 = Color.FromArgb(250, 244, 114, 182), HeldGrad2 = Color.FromArgb(250, 225, 29, 72),
                    HeldBorder = "#FFFFFF", HeldFg = "#FFF1F2", HeldGlow = Color.FromRgb(244, 114, 182),
                    KeyIdleBg = "#23121E", KeyIdleBorder = "#831843", KeyIdleFg = "#FCE7F3",
                    KeyHintCtrlBg = "#4A122C", KeyHintCtrlBorder = "#F472B6", KeyHintCtrlFg = "#FBCFE8",
                    KeyHintShiftBg = "#2E1552", KeyHintShiftBorder = "#A78BFA", KeyHintShiftFg = "#EDE9FE",
                    CtrlDot = "#F9A8D4", ShiftDot = "#A78BFA", BothDot = "#FDE047",
                    StopIdleBg = "#3B0D18", StopBorder = "#FB7185", StopFg = "#FFE4E6"
                },
                // 3. Emerald Terminal
                new ThemePalette
                {
                    Id = "emerald", Name = "Emerald Terminal", SwatchHex = "#22C55E",
                    FrameRgb = Color.FromRgb(8, 18, 14), KbRgb = Color.FromRgb(6, 14, 10),
                    FrameBorder = "#22C55E", KbBorder = "#34D399",
                    TitleFg = "#ECFDF5", MutedFg = "#6EE7B7", SectionFg = "#34D399", DotRunning = "#4ADE80",
                    CtrlCardBg = "#12291E", CtrlBorder = "#629E7C", CtrlBadgeBg = "#133827", CtrlBadgeFg = "#A3D4B8",
                    ShiftCardBg = "#142330", ShiftBorder = "#618FA8", ShiftBadgeBg = "#163245", ShiftBadgeFg = "#A3C8DC",
                    AltCardBg = "#2B2414", AltBorder = "#B09458", AltBadgeBg = "#3D3219", AltBadgeFg = "#E3CFA0",
                    OtherCardBg = "#261A2C", OtherBorder = "#9679A8", OtherBadgeBg = "#362240", OtherBadgeFg = "#D1BFE0",
                    IdleNameFg = "#ECFDF5",
                    PlayGrad1 = Color.FromArgb(248, 163, 230, 53), PlayGrad2 = Color.FromArgb(248, 22, 163, 74),
                    PlayBorder = "#ECFCCB", PlayBadgeBg = "#071710", PlayBadgeFg = "#BEF264", PlayNameFg = "#05140C",
                    PlayGlow = Color.FromRgb(74, 222, 128),
                    HeldGrad1 = Color.FromArgb(250, 45, 212, 191), HeldGrad2 = Color.FromArgb(250, 5, 150, 105),
                    HeldBorder = "#FFFFFF", HeldFg = "#041612", HeldGlow = Color.FromRgb(45, 212, 191),
                    KeyIdleBg = "#0E2119", KeyIdleBorder = "#14532D", KeyIdleFg = "#D1FAE5",
                    KeyHintCtrlBg = "#0B3524", KeyHintCtrlBorder = "#34D399", KeyHintCtrlFg = "#A7F3D0",
                    KeyHintShiftBg = "#0D2B45", KeyHintShiftBorder = "#38BDF8", KeyHintShiftFg = "#BAE6FD",
                    CtrlDot = "#34D399", ShiftDot = "#38BDF8", BothDot = "#FDE047",
                    StopIdleBg = "#2D1217", StopBorder = "#F43F5E", StopFg = "#FDA4AF"
                },
                // 4. Amber Synth
                new ThemePalette
                {
                    Id = "amber", Name = "Amber Synth", SwatchHex = "#F59E0B",
                    FrameRgb = Color.FromRgb(20, 15, 10), KbRgb = Color.FromRgb(15, 11, 7),
                    FrameBorder = "#F59E0B", KbBorder = "#FBBF24",
                    TitleFg = "#FFFBEB", MutedFg = "#FCD34D", SectionFg = "#FBBF24", DotRunning = "#22C55E",
                    CtrlCardBg = "#2E2212", CtrlBorder = "#B89056", CtrlBadgeBg = "#422F16", CtrlBadgeFg = "#E6CBA0",
                    ShiftCardBg = "#30191D", ShiftBorder = "#B3747D", ShiftBadgeBg = "#452128", ShiftBadgeFg = "#E5B8BF",
                    AltCardBg = "#142829", AltBorder = "#5E9999", AltBadgeBg = "#18383A", AltBadgeFg = "#A3D1D1",
                    OtherCardBg = "#231A2E", OtherBorder = "#8F7AA8", OtherBadgeBg = "#322442", OtherBadgeFg = "#CFC0E0",
                    IdleNameFg = "#FEF3C7",
                    PlayGrad1 = Color.FromArgb(248, 56, 189, 248), PlayGrad2 = Color.FromArgb(248, 37, 99, 235),
                    PlayBorder = "#E0F2FE", PlayBadgeBg = "#0C1424", PlayBadgeFg = "#7DD3FC", PlayNameFg = "#051020",
                    PlayGlow = Color.FromRgb(56, 189, 248),
                    HeldGrad1 = Color.FromArgb(250, 251, 191, 36), HeldGrad2 = Color.FromArgb(250, 217, 119, 6),
                    HeldBorder = "#FFFFFF", HeldFg = "#1A0E04", HeldGlow = Color.FromRgb(251, 191, 36),
                    KeyIdleBg = "#24190E", KeyIdleBorder = "#78350F", KeyIdleFg = "#FDE68A",
                    KeyHintCtrlBg = "#3E260A", KeyHintCtrlBorder = "#FBBF24", KeyHintCtrlFg = "#FEF08A",
                    KeyHintShiftBg = "#451324", KeyHintShiftBorder = "#FB7185", KeyHintShiftFg = "#FFE4E6",
                    CtrlDot = "#FBBF24", ShiftDot = "#FB7185", BothDot = "#2DD4BF",
                    StopIdleBg = "#331217", StopBorder = "#F43F5E", StopFg = "#FDA4AF"
                },
                // 5. Secret: Cute (Pastel Strawberry Milk + Ribbon Red + Snowy White)
                new ThemePalette
                {
                    Id = "cute", Name = "Cute", SwatchHex = "#FFF5F8", SwatchHex2 = "#FF2E63", IsSecret = true,
                    FrameRgb = Color.FromRgb(42, 16, 28), KbRgb = Color.FromRgb(32, 11, 22),
                    FrameBorder = "#FF9EC7", KbBorder = "#FF6B9E",
                    TitleFg = "#FFF5F8", MutedFg = "#FFC2DA", SectionFg = "#FF85B3", DotRunning = "#FF2E63",
                    CtrlCardBg = "#451E31", CtrlBorder = "#CC85A2", CtrlBadgeBg = "#FCEBF2", CtrlBadgeFg = "#9E3B61",
                    ShiftCardBg = "#2D1F45", ShiftBorder = "#A392C7", ShiftBadgeBg = "#EFEBF8", ShiftBadgeFg = "#5C4785",
                    AltCardBg = "#3D2C18", AltBorder = "#C9A66B", AltBadgeBg = "#FAF2E1", AltBadgeFg = "#7A5926",
                    OtherCardBg = "#193634", OtherBorder = "#73ADA6", OtherBadgeBg = "#E6F5F3", OtherBadgeFg = "#2C6B64",
                    IdleNameFg = "#FFF5F8",
                    PlayGrad1 = Color.FromArgb(248, 254, 240, 138), PlayGrad2 = Color.FromArgb(248, 255, 133, 179),
                    PlayBorder = "#FFFFFF", PlayBadgeBg = "#FF2E63", PlayBadgeFg = "#FFFFFF", PlayNameFg = "#2B0816",
                    PlayGlow = Color.FromRgb(255, 133, 179),
                    HeldGrad1 = Color.FromArgb(250, 255, 182, 213), HeldGrad2 = Color.FromArgb(250, 255, 46, 99),
                    HeldBorder = "#FFFFFF", HeldFg = "#FFFFFF", HeldGlow = Color.FromRgb(255, 133, 179),
                    KeyIdleBg = "#3B1628", KeyIdleBorder = "#F472B6", KeyIdleFg = "#FFF1F5",
                    KeyHintCtrlBg = "#5E1E3D", KeyHintCtrlBorder = "#FF9EC7", KeyHintCtrlFg = "#FFF1F5",
                    KeyHintShiftBg = "#3D1F66", KeyHintShiftBorder = "#C4B5FD", KeyHintShiftFg = "#F5F3FF",
                    CtrlDot = "#FF85B3", ShiftDot = "#C4B5FD", BothDot = "#FDE047",
                    StopIdleBg = "#4C0519", StopBorder = "#FF2E63", StopFg = "#FFE4EC"
                },
                // 6. Secret: Christmas (Evergreen Pine + Holly Crimson + Snow White + Star Gold)
                new ThemePalette
                {
                    Id = "christmas", Name = "Christmas", SwatchHex = "#DC2626", SwatchHex2 = "#16A34A", IsSecret = true,
                    FrameRgb = Color.FromRgb(9, 24, 16), KbRgb = Color.FromRgb(7, 18, 12),
                    FrameBorder = "#EF4444", KbBorder = "#22C55E",
                    TitleFg = "#F8FAFC", MutedFg = "#BBF7D0", SectionFg = "#FCA5A5", DotRunning = "#22C55E",
                    CtrlCardBg = "#3A1619", CtrlBorder = "#BA656B", CtrlBadgeBg = "#5C1F24", CtrlBadgeFg = "#EBC0C3",
                    ShiftCardBg = "#132E1F", ShiftBorder = "#5D9E78", ShiftBadgeBg = "#19422B", ShiftBadgeFg = "#B3DEC4",
                    AltCardBg = "#362812", AltBorder = "#BFA156", AltBadgeBg = "#4F3A18", AltBadgeFg = "#EBE0B0",
                    OtherCardBg = "#152636", OtherBorder = "#6A92B0", OtherBadgeBg = "#1C364D", OtherBadgeFg = "#B8D4E8",
                    IdleNameFg = "#F8FAFC",
                    PlayGrad1 = Color.FromArgb(248, 253, 224, 71), PlayGrad2 = Color.FromArgb(248, 234, 88, 12),
                    PlayBorder = "#FEF9C3", PlayBadgeBg = "#14532D", PlayBadgeFg = "#FEF08A", PlayNameFg = "#1C0D04",
                    PlayGlow = Color.FromRgb(250, 204, 21),
                    HeldGrad1 = Color.FromArgb(250, 239, 68, 68), HeldGrad2 = Color.FromArgb(250, 22, 163, 74),
                    HeldBorder = "#FFFFFF", HeldFg = "#FFFFFF", HeldGlow = Color.FromRgb(239, 68, 68),
                    KeyIdleBg = "#11281B", KeyIdleBorder = "#166534", KeyIdleFg = "#F0FDF4",
                    KeyHintCtrlBg = "#451316", KeyHintCtrlBorder = "#EF4444", KeyHintCtrlFg = "#FECACA",
                    KeyHintShiftBg = "#113B24", KeyHintShiftBorder = "#22C55E", KeyHintShiftFg = "#BBF7D0",
                    CtrlDot = "#EF4444", ShiftDot = "#22C55E", BothDot = "#FACC15",
                    StopIdleBg = "#450A0A", StopBorder = "#EF4444", StopFg = "#FECACA"
                },
                // 7. Double-Secret: Slick Black (Stealth OLED Obsidian + Brushed Platinum Chrome)
                new ThemePalette
                {
                    Id = "slickblack", Name = "Slick Black", SwatchHex = "#09090B", SwatchHex2 = "#27272A", IsSecret = true, IsDoubleSecret = true,
                    FrameRgb = Color.FromRgb(4, 4, 6), KbRgb = Color.FromRgb(2, 2, 4),
                    FrameBorder = "#52525B", KbBorder = "#3F3F46",
                    TitleFg = "#FAFAFA", MutedFg = "#A1A1AA", SectionFg = "#D4D4D8", DotRunning = "#10B981",
                    CtrlCardBg = "#0E1520", CtrlBorder = "#546B85", CtrlBadgeBg = "#172233", CtrlBadgeFg = "#CBD5E1",
                    ShiftCardBg = "#1A1324", ShiftBorder = "#796594", ShiftBadgeBg = "#271D36", ShiftBadgeFg = "#DDD6FE",
                    AltCardBg = "#1F1810", AltBorder = "#8C7554", AltBadgeBg = "#302618", AltBadgeFg = "#FDE68A",
                    OtherCardBg = "#0F1D1B", OtherBorder = "#537D76", OtherBadgeBg = "#172E2B", OtherBadgeFg = "#CCFBF1",
                    IdleNameFg = "#E4E4E7",
                    PlayGrad1 = Color.FromArgb(248, 244, 244, 245), PlayGrad2 = Color.FromArgb(248, 161, 161, 170),
                    PlayBorder = "#FFFFFF", PlayBadgeBg = "#09090B", PlayBadgeFg = "#FFFFFF", PlayNameFg = "#09090B",
                    PlayGlow = Color.FromRgb(244, 244, 245),
                    HeldGrad1 = Color.FromArgb(250, 228, 228, 231), HeldGrad2 = Color.FromArgb(250, 113, 113, 122),
                    HeldBorder = "#FFFFFF", HeldFg = "#09090B", HeldGlow = Color.FromRgb(228, 228, 231),
                    KeyIdleBg = "#0B0B0E", KeyIdleBorder = "#27272A", KeyIdleFg = "#D4D4D8",
                    KeyHintCtrlBg = "#151D2B", KeyHintCtrlBorder = "#5B708F", KeyHintCtrlFg = "#F1F5F9",
                    KeyHintShiftBg = "#221830", KeyHintShiftBorder = "#7E689E", KeyHintShiftFg = "#EDE9FE",
                    CtrlDot = "#93C5FD", ShiftDot = "#C4B5FD", BothDot = "#FDE68A",
                    StopIdleBg = "#1C1014", StopBorder = "#71717A", StopFg = "#E4E4E7"
                }
            };
        }

        private void BuildVisualTree()
        {
            _rootBorder = new Border
            {
                CornerRadius = new CornerRadius(10),
                BorderThickness = new Thickness(1.2),
                Padding = new Thickness(8, 6, 8, 6),
                SnapsToDevicePixels = true
            };
            _rootBorder.MouseLeftButtonDown += (s, e) =>
            {
                if (e.ButtonState == MouseButtonState.Pressed && !e.Handled)
                {
                    try { DragMove(); SaveUiState(); } catch { }
                }
            };

            var rootGrid = new Grid();
            rootGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); // Col 0: Main tiles
            rootGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });                       // Col 1: Dedicated right column for purple download button
            rootGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Row 0: Single Slim Header
            rootGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // Row 1: Boxy Keybind Tiles
            rootGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Row 2: Bottom Strip (Keyboard left, Clock right)

            // === ROW 0: SINGLE ULTRA-SLIM HEADER (WITH DEDICATED SPACE UNDER SLIDERS FOR HOVER TEXT) ===
            var header = new Grid { Margin = new Thickness(0, 0, 0, 10), Background = Brushes.Transparent };
            _headerGrid = header;
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            header.MouseLeftButtonDown += (s, e) =>
            {
                if (e.ButtonState == MouseButtonState.Pressed && !e.Handled) { try { DragMove(); SaveUiState(); } catch { } }
            };

            var titleLeft = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            var dotHost = new Grid { Width = 12, Height = 12, Margin = new Thickness(0, 0, 4, 0), VerticalAlignment = VerticalAlignment.Center, Background = Brushes.Transparent };
            dotHost.MouseLeftButtonDown += (s, e) => { e.Handled = true; ShowAudioSettingsPopup(); };
            _statusPulseScale = new ScaleTransform(1.0, 1.0);
            _statusPulseRing = new Ellipse
            {
                Width = 10, Height = 10,
                StrokeThickness = 1.4,
                Fill = Brushes.Transparent,
                Opacity = 0,
                RenderTransformOrigin = new Point(0.5, 0.5),
                RenderTransform = _statusPulseScale,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            _statusDot = new Ellipse
            {
                Width = 7, Height = 7,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            dotHost.Children.Add(_statusPulseRing);
            dotHost.Children.Add(_statusDot);
            _titleText = new TextBlock
            {
                Text = "KEY HUD",
                FontFamily = _appFont,
                FontSize = 10.5,
                FontWeight = FontWeights.Bold,
                VerticalAlignment = VerticalAlignment.Center
            };
            _countLabel = new TextBlock
            {
                Text = "",
                FontFamily = _appFont,
                FontSize = 9,
                Margin = new Thickness(5, 0, 9, 0),
                VerticalAlignment = VerticalAlignment.Center
            };

            titleLeft.Children.Add(dotHost);
            titleLeft.Children.Add(_titleText);
            titleLeft.Children.Add(_countLabel);

            // Flat tiny colored Theme Squares right inside the single header bar (+ hidden secret hover zone to the right)
            Func<ThemePalette, Brush> makeSwatchBrush = tp =>
            {
                if (!string.IsNullOrEmpty(tp.SwatchHex2))
                {
                    var lg = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 1) };
                    lg.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString(tp.SwatchHex), 0.0));
                    lg.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString(tp.SwatchHex), 0.49));
                    lg.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString(tp.SwatchHex2), 0.51));
                    lg.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString(tp.SwatchHex2), 1.0));
                    lg.Freeze();
                    return lg;
                }
                return BrushFromHex(tp.SwatchHex);
            };

            foreach (var tp in _themes.Where(t => !t.IsSecret))
            {
                var themeCap = tp;
                var sq = new Border
                {
                    Width = 11,
                    Height = 11,
                    CornerRadius = new CornerRadius(2),
                    Background = makeSwatchBrush(themeCap),
                    BorderThickness = new Thickness(1.4),
                    BorderBrush = Brushes.Transparent,
                    Margin = new Thickness(0, 0, 3.5, 0),
                    VerticalAlignment = VerticalAlignment.Center,
                    Cursor = Cursors.Hand
                };
                sq.MouseLeftButtonDown += (s, e) =>
                {
                    e.Handled = true;
                    SelectTheme(themeCap.Id);
                };
                _themeSwatches[themeCap.Id] = sq;
                titleLeft.Children.Add(sq);
            }

            _secretThemesHost = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Background = Brushes.Transparent,
                Height = 16,
                Margin = new Thickness(1, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center
            };

            foreach (var tp in _themes.Where(t => t.IsSecret))
            {
                var themeCap = tp;
                var sq = new Border
                {
                    Width = 11,
                    Height = 11,
                    CornerRadius = new CornerRadius(2),
                    Background = makeSwatchBrush(themeCap),
                    BorderThickness = new Thickness(1.4),
                    BorderBrush = Brushes.Transparent,
                    VerticalAlignment = VerticalAlignment.Center,
                    Opacity = 0.0,
                    Cursor = Cursors.Arrow
                };
                var hitBox = new Border
                {
                    Background = Brushes.Transparent,
                    Padding = new Thickness(1, 2, 2.5, 2),
                    VerticalAlignment = VerticalAlignment.Center,
                    Child = sq
                };
                hitBox.MouseEnter += (s, e) => { _hoveredSecretThemes.Add(themeCap.Id); UpdateSecretThemeSwatches(); };
                hitBox.MouseLeave += (s, e) => { _hoveredSecretThemes.Remove(themeCap.Id); UpdateSecretThemeSwatches(); };
                hitBox.MouseLeftButtonDown += (s, e) =>
                {
                    if (themeCap.IsDoubleSecret && (_theme == null || !_theme.IsSecret))
                        return; // Only unlockable while a hidden theme is already selected
                    e.Handled = true;
                    SelectTheme(themeCap.Id);
                };
                _themeSwatches[themeCap.Id] = sq;
                _secretThemesHost.Children.Add(hitBox);
            }
            titleLeft.Children.Add(_secretThemesHost);

            Grid.SetColumn(titleLeft, 0);
            header.Children.Add(titleLeft);

            // Right: Unnamed Incremental Font Size Slider (14 snapped increments + tiny dots) + Transparency Slider + buttons
            var rightControls = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            _fontScaleSlider = new Slider
            {
                Minimum = 0.60,
                Maximum = 1.85,
                TickFrequency = 0.05,
                IsSnapToTickEnabled = true,
                SmallChange = 0.05,
                LargeChange = 0.10,
                Value = Math.Round(_cardFontScale / 0.05) * 0.05,
                Width = 62,
                VerticalAlignment = VerticalAlignment.Center,
                IsMoveToPointEnabled = true
            };
            _fontScaleSlider.ValueChanged += (s, e) =>
            {
                _cardFontScale = Math.Round(_fontScaleSlider.Value / 0.05) * 0.05;
                if (_tileTextSizeSlider != null && Math.Abs(_tileTextSizeSlider.Value - _cardFontScale) > 0.01)
                    _tileTextSizeSlider.Value = _cardFontScale;
                if (_tileTextSizePctText != null)
                    _tileTextSizePctText.Text = ((int)Math.Round(_cardFontScale * 100)) + "%";
                ApplyCardFontScale();
            };
            _fontScaleSlider.PreviewMouseUp += (s, e) => SaveUiState();

            // 15 tiny barely-visible dark snap dots directly underneath the font slider (14 increments)
            var dotsRow = new UniformGrid
            {
                Columns = 15,
                Width = 54,
                Height = 3,
                Margin = new Thickness(4, -2.5, 4, 0),
                HorizontalAlignment = HorizontalAlignment.Center,
                IsHitTestVisible = false
            };
            for (int d = 0; d < 15; d++)
            {
                dotsRow.Children.Add(new Ellipse
                {
                    Width = 1.8,
                    Height = 1.8,
                    Fill = BrushFromHex("#000000", 220),
                    Stroke = BrushFromHex("#FFFFFF", 30),
                    StrokeThickness = 0.35,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                });
            }
            var fontSliderHost = new StackPanel
            {
                Orientation = Orientation.Vertical,
                VerticalAlignment = VerticalAlignment.Center,
                Background = Brushes.Transparent,
                Margin = new Thickness(0, 1.5, 8, 0)
            };
            _fontSliderHost = fontSliderHost;
            fontSliderHost.MouseEnter += (s, e) =>
            {
                _hoveredSliderHintText = T("Text size (LCtrl + Wheel)", "字体大小 (左Ctrl + 滚轮)");
                ShowSliderHoverHint(_hoveredSliderHintText, _fontScaleSlider);
            };
            fontSliderHost.MouseLeave += (s, e) =>
            {
                _hoveredSliderHintText = "";
                if (!IsCtrlWheelLocked()) HideSliderHoverHint();
            };
            fontSliderHost.Children.Add(_fontScaleSlider);
            fontSliderHost.Children.Add(dotsRow);

            // Physical outline-free blue Music Length-Sort button + left/right blue triangle Page buttons (left of Text Size slider)
            _sortLengthText = new TextBlock
            {
                Text = "♪",
                FontFamily = _appFont,
                FontSize = 11.5,
                FontWeight = FontWeights.Bold,
                Foreground = BrushFromHex("#38BDF8"),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, -1.0, 0, 0),
                Effect = new DropShadowEffect { Color = Color.FromRgb(10, 30, 80), BlurRadius = 3, ShadowDepth = 1, Direction = 270, Opacity = 0.75 }
            };
            _sortLengthBtn = new Border
            {
                Width = 15,
                Height = 16,
                BorderThickness = new Thickness(0),
                Background = Brushes.Transparent,
                Margin = new Thickness(0, 0, 2.5, 0),
                VerticalAlignment = VerticalAlignment.Center,
                Cursor = Cursors.Hand,
                ToolTip = "Organize sounds by clip length (longest clips grouped together)",
                Child = _sortLengthText
            };
            _sortLengthBtn.MouseEnter += (s, e) => _sortLengthText.Foreground = BrushFromHex("#BAE6FD");
            _sortLengthBtn.MouseLeave += (s, e) => UpdateSortLengthButtonVisual();
            _sortLengthBtn.MouseLeftButtonDown += (s, e) =>
            {
                e.Handled = true;
                _sortByLength = !_sortByLength;
                UpdateSortLengthButtonVisual();
                LoadKeybinds();
                ApplyTheme();
                SaveUiState();
                ShowHeaderStatus(_sortByLength ? "Sorted by length ♪" : "Default key order", "#38BDF8", 1800);
            };

            Func<bool, Border> makeGameTriBtn = (isLeft) =>
            {
                var idleBlue = MakeKeycapGrad(Color.FromRgb(96, 165, 250), Color.FromRgb(37, 99, 235), true);
                var hoverBlue = MakeKeycapGrad(Color.FromRgb(147, 197, 253), Color.FromRgb(59, 130, 246), true);
                var tri = new Polygon
                {
                    Points = isLeft
                        ? new PointCollection(new[] { new Point(0.5, 4.5), new Point(7.8, 0.4), new Point(7.8, 8.6) })
                        : new PointCollection(new[] { new Point(7.8, 4.5), new Point(0.5, 0.4), new Point(0.5, 8.6) }),
                    Fill = idleBlue,
                    Stroke = null,
                    StrokeThickness = 0,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    Effect = new DropShadowEffect { Color = Color.FromRgb(10, 28, 72), BlurRadius = 3, ShadowDepth = 1.2, Direction = 270, Opacity = 0.8 }
                };
                var btn = new Border
                {
                    Width = 12.5,
                    Height = 16,
                    BorderThickness = new Thickness(0),
                    Background = Brushes.Transparent,
                    Margin = new Thickness(0, 0, isLeft ? 2.0 : 5.0, 0),
                    VerticalAlignment = VerticalAlignment.Center,
                    Cursor = Cursors.Hand,
                    ToolTip = isLeft ? "Page back through sound effects" : "Page forward through sound effects",
                    Child = tri
                };
                btn.MouseEnter += (s, e) => { tri.Fill = hoverBlue; };
                btn.MouseLeave += (s, e) => { tri.Fill = idleBlue; };
                btn.MouseLeftButtonDown += (s, e) =>
                {
                    e.Handled = true;
                    if (_contentScrollViewer != null)
                    {
                        double step = Math.Max(64.0, _contentScrollViewer.ViewportHeight * 0.82);
                        double target = isLeft
                            ? Math.Max(0.0, _contentScrollViewer.VerticalOffset - step)
                            : Math.Min(_contentScrollViewer.ScrollableHeight, _contentScrollViewer.VerticalOffset + step);
                        _contentScrollViewer.ScrollToVerticalOffset(target);
                    }
                };
                return btn;
            };
            _pageUpBtn = makeGameTriBtn(true);
            _pageDownBtn = makeGameTriBtn(false);

            _alphaLabel = new TextBlock
            {
                Text = "72%",
                FontFamily = _appFont,
                FontWeight = FontWeights.SemiBold,
                FontSize = 8.8,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 3, 0)
            };
            _alphaSlider = new Slider
            {
                Minimum = 0.25,
                Maximum = 0.98,
                Value = _bgAlpha,
                Width = 60,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 5, 0),
                IsMoveToPointEnabled = true
            };
            Action onAlphaEnter = () =>
            {
                _hoveredSliderHintText = IsOpaqueTheme()
                    ? T("Transparency locked (Slick Black)", "透明度已锁定 (极黑主题)")
                    : T("HUD transparency", "HUD 透明度");
                ShowSliderHoverHint(_hoveredSliderHintText, _alphaSlider);
            };
            Action onAlphaLeave = () =>
            {
                _hoveredSliderHintText = "";
                if (!IsCtrlWheelLocked()) HideSliderHoverHint();
            };
            _alphaSlider.MouseEnter += (s, e) => onAlphaEnter();
            _alphaSlider.MouseLeave += (s, e) => onAlphaLeave();
            _alphaLabel.MouseEnter += (s, e) => onAlphaEnter();
            _alphaLabel.MouseLeave += (s, e) => onAlphaLeave();
            _alphaSlider.PreviewMouseDown += (s, e) =>
            {
                if (_alphaSpringTimer != null && _alphaSpringTimer.IsEnabled)
                {
                    _alphaSpringTimer.Stop();
                    _isSpringingAlpha = false;
                }
            };
            _alphaSlider.ValueChanged += (s, e) =>
            {
                if (IsOpaqueTheme())
                {
                    if (!_isSpringingAlpha && Mouse.LeftButton != MouseButtonState.Pressed)
                        StartAlphaSpringBack();
                    return;
                }
                _bgAlpha = _alphaSlider.Value;
                _alphaLabel.Text = ((int)Math.Round(_bgAlpha * 100)) + "%";
                ApplyBackgroundAlphaOnly();
            };
            _alphaSlider.PreviewMouseUp += (s, e) =>
            {
                if (IsOpaqueTheme()) { StartAlphaSpringBack(); return; }
                SaveUiState();
            };
            _alphaSlider.AddHandler(Thumb.DragCompletedEvent, new DragCompletedEventHandler((s, e) =>
            {
                if (IsOpaqueTheme()) { StartAlphaSpringBack(); return; }
                SaveUiState();
            }));

            rightControls.Children.Add(_sortLengthBtn);
            rightControls.Children.Add(_pageUpBtn);
            rightControls.Children.Add(_pageDownBtn);
            rightControls.Children.Add(fontSliderHost);
            rightControls.Children.Add(_alphaLabel);
            rightControls.Children.Add(_alphaSlider);

            _autoStartIcon = new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse("M6.8,0.8 L2.4,6.4 L5.8,6.4 L4.8,11.2 L9.6,5.2 L6.1,5.2 Z"),
                Width = 10,
                Height = 11,
                Stretch = Stretch.Uniform,
                Fill = BrushFromHex("#CBD5E1"),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            _autoStartBtn = MakeHeaderButton("", "Start with Windows", () => SetAutoStart(!_autoStartEnabled));
            _autoStartBtn.Content = _autoStartIcon;
            rightControls.Children.Add(_autoStartBtn);

            _pinIcon = new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse("M7,1 L11,5 L9.5,6.5 L9.5,8.5 L8,10 L5.5,7.5 L2,11 L1,10 L4.5,6.5 L2,4 L3.5,2.5 L5.5,2.5 Z"),
                Width = 11,
                Height = 11,
                Stretch = Stretch.Uniform,
                Fill = BrushFromHex("#CBD5E1"),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            _pinBtn = MakeHeaderButton("", "Pin window above all others", () => SetPinned(!_isPinned, true));
            _pinBtn.Content = _pinIcon;
            rightControls.Children.Add(_pinBtn);

            _kbToggleBtn = MakeHeaderButton("⌨", "Hide mini keyboard", () => SetKeyboardVisible(!_showKeyboard, true));
            _kbToggleBtn.MouseEnter += (s, e) => { _kbToggleHover = true; UpdateKbToggleVisual(); };
            _kbToggleBtn.MouseLeave += (s, e) => { _kbToggleHover = false; UpdateKbToggleVisual(); };
            rightControls.Children.Add(_kbToggleBtn);
            rightControls.Children.Add(MakeHeaderButton("↻", "Reload soundboard", () =>
            {
                _board = SoundboardLibrary.LoadOrMigrate();
                _stagedIconSources.Clear();
                LoadAssignedPackIcons();
                LoadCustomLabels();
                _hasUnsavedEdits = false;
                _hasNonVolumeUnsavedEdits = false;
                _unsavedOriginalVolumes.Clear();
                _sessionVolumeOverrides.Clear();
                UpdateSaveButtonVisual();
                LoadKeybinds();
                ApplyTheme();
            }));
            _closeBtn = MakeHeaderButton("", T("Close", "关闭"), () => Close());
            ToolTipService.SetShowDuration(_closeBtn, 6000);
            var closeXHost = new Grid { Width = 8, Height = 8, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            var closeXGeom = Geometry.Parse("M 1.0,1.0 L 7.0,7.0 M 7.0,1.0 L 1.0,7.0");
            var closeXVis = new System.Windows.Shapes.Path
            {
                Data = closeXGeom,
                Stroke = BrushFromHex("#CBD5E1"),
                StrokeThickness = 1.4,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                IsHitTestVisible = false
            };
            var closeXHit = new Border
            {
                Width = 3.2,
                Height = 3.2,
                Background = Brushes.Transparent,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            closeXHit.MouseEnter += (s, e) => closeXVis.Stroke = BrushFromHex("#EF4444");
            closeXHit.MouseLeave += (s, e) => closeXVis.Stroke = BrushFromHex("#CBD5E1");
            closeXHost.Children.Add(closeXVis);
            closeXHost.Children.Add(closeXHit);
            _closeBtn.Content = closeXHost;
            rightControls.Children.Add(_closeBtn);

            Grid.SetColumn(rightControls, 1);
            header.Children.Add(rightControls);
            Grid.SetRow(header, 0);
            Grid.SetColumn(header, 0);
            Grid.SetColumnSpan(header, 2);
            rootGrid.Children.Add(header);

            // === ROW 1: COMPACT BOXY KEYBIND TILES ===
            var scroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Hidden,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Background = Brushes.Transparent
            };
            scroll.MouseLeftButtonDown += (s, e) =>
            {
                if (e.ButtonState == MouseButtonState.Pressed && e.OriginalSource is ScrollViewer)
                {
                    try { DragMove(); } catch { }
                }
            };
            _contentScrollViewer = scroll;
            _contentStack = new StackPanel { Orientation = Orientation.Vertical };
            scroll.Content = _contentStack;
            Grid.SetRow(scroll, 1);
            Grid.SetColumn(scroll, 0);
            rootGrid.Children.Add(scroll);

            // Dedicated zero-margin Canvas in Row 0 so slider hover hints center pixel-perfectly beneath each slider!
            var sliderHintCanvas = new Canvas
            {
                IsHitTestVisible = false,
                ClipToBounds = false
            };
            _sliderHoverHint = new TextBlock
            {
                FontFamily = _appFont,
                FontSize = 6.9,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0),
                IsHitTestVisible = false,
                Opacity = 0.0
            };
            TextOptions.SetTextFormattingMode(_sliderHoverHint, TextFormattingMode.Display);
            Canvas.SetBottom(_sliderHoverHint, 0.0);
            Canvas.SetLeft(_sliderHoverHint, 0.0);
            sliderHintCanvas.Children.Add(_sliderHoverHint);
            Panel.SetZIndex(sliderHintCanvas, 50);
            Grid.SetRow(sliderHintCanvas, 0);
            Grid.SetColumn(sliderHintCanvas, 0);
            Grid.SetColumnSpan(sliderHintCanvas, 2);
            rootGrid.Children.Add(sliderHintCanvas);

            // === ROW 2: BOTTOM STRIP (MINI KEYBOARD LEFT | TINY LIVE CLOCK BOTTOM-RIGHT) ===
            var bottomGrid = new Grid { Margin = new Thickness(0, 2, 0, 0), Background = Brushes.Transparent };
            _bottomGrid = bottomGrid;
            bottomGrid.MouseLeftButtonDown += (s, e) =>
            {
                if (e.ButtonState == MouseButtonState.Pressed && !e.Handled)
                {
                    try { DragMove(); SaveUiState(); } catch { }
                }
            };
            bottomGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            bottomGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // Compact square-ish Motorola-style blocky keyboard (+ optional separate cut side Numpad) on the LEFT side
            var kbRowHost = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Bottom
            };
            _keyboardContainer = new Border
            {
                CornerRadius = new CornerRadius(6),
                BorderThickness = new Thickness(1.3),
                Padding = new Thickness(5, 4.5, 5, 4.5),
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Bottom
            };
            var vb = new Viewbox { Stretch = Stretch.Uniform, Width = 198, Height = 114 };
            _keyboardCanvas = new Canvas { Width = 260, Height = 152 };
            vb.Child = _keyboardCanvas;
            _keyboardContainer.Child = vb;

            _numpadContainer = new Border
            {
                CornerRadius = new CornerRadius(6),
                BorderThickness = new Thickness(1.3),
                Padding = new Thickness(4.5, 4.5, 4.5, 4.5),
                Margin = new Thickness(4.5, 0, 0, 0),
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Bottom,
                Visibility = Visibility.Collapsed
            };
            var numVb = new Viewbox { Stretch = Stretch.Uniform, Height = 114 };
            _numpadCanvas = new Canvas { Width = 76, Height = 152 };
            numVb.Child = _numpadCanvas;
            _numpadContainer.Child = numVb;

            kbRowHost.Children.Add(_keyboardContainer);
            kbRowHost.Children.Add(_numpadContainer);
            Grid.SetColumn(kbRowHost, 0);
            bottomGrid.Children.Add(kbRowHost);

            // Bottom-Right area: stacked controls right (with Ctrl+Alt+H hint anchored inside clockRow left of ReadMe.MD)
            var bottomRightArea = new Grid();

            // Bottom-Right Stack: [hide text/icons] ABOVE [backup] [assign] ABOVE [Ghost Lock] ABOVE [hint] [ReadMe.MD] [Click] [Clock]
            var bottomRightStack = new StackPanel
            {
                Orientation = Orientation.Vertical,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(0, 0, 10, 1)
            };

            // Micro-row directly above [backup] [assign]: two tiny plain checkboxes (hide text, hide icons)
            var stealthToggleRow = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 0, 0, 3)
            };

            _hideTextMark = new TextBlock
            {
                Text = "✓",
                FontFamily = _appFont,
                FontSize = 7.5,
                FontWeight = FontWeights.Bold,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Visibility = Visibility.Collapsed
            };
            _hideTextBox = new Border
            {
                Width = 9.5,
                Height = 9.5,
                CornerRadius = new CornerRadius(2),
                BorderThickness = new Thickness(1),
                Margin = new Thickness(0, 0, 4, 0),
                VerticalAlignment = VerticalAlignment.Center,
                Child = _hideTextMark
            };
            _hideTextBox.MouseLeftButtonDown += (s, e) =>
            {
                e.Handled = true;
                _hideCardText = !_hideCardText;
                ApplyCardContentVisibility();
                UpdateStealthToggleVisuals();
                SaveUiState();
            };
            stealthToggleRow.Children.Add(_hideTextBox);

            _hideIconsMark = new TextBlock
            {
                Text = "✓",
                FontFamily = _appFont,
                FontSize = 7.5,
                FontWeight = FontWeights.Bold,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Visibility = Visibility.Collapsed
            };
            _hideIconsBox = new Border
            {
                Width = 9.5,
                Height = 9.5,
                CornerRadius = new CornerRadius(2),
                BorderThickness = new Thickness(1),
                VerticalAlignment = VerticalAlignment.Center,
                Child = _hideIconsMark
            };
            _hideIconsBox.MouseLeftButtonDown += (s, e) =>
            {
                e.Handled = true;
                _hideCardIcons = !_hideCardIcons;
                ApplyCardContentVisibility();
                UpdateStealthToggleVisuals();
                SaveUiState();
            };
            stealthToggleRow.Children.Add(_hideIconsBox);

            bottomRightStack.Children.Add(stealthToggleRow);

            // Developer Twist Menu home buttons row (only visible when Developer Mode + at least one Twist Effect is enabled)
            _twistHomeRow = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 0, 0, 2.5),
                Visibility = Visibility.Collapsed
            };
            bottomRightStack.Children.Add(_twistHomeRow);

            // Top micro-row directly above Ghost Lock: tiny blank Backup square + tiny "assign"
            var microTopRow = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 0, 0, 2.5)
            };

            _backupBtn = new Border
            {
                Width = 18,
                Height = 12,
                CornerRadius = new CornerRadius(3.5),
                BorderThickness = new Thickness(0.75),
                Margin = new Thickness(0, 0, 3, 0),
                VerticalAlignment = VerticalAlignment.Center,
                Cursor = Cursors.Hand,
                ToolTip = "Backup sounds, bindings, custom icons & HUD settings to .zip"
            };
            _backupBtn.MouseEnter += (s, e) => { _backupHover = true; UpdateBackupButtonVisual(); };
            _backupBtn.MouseLeave += (s, e) => { _backupHover = false; UpdateBackupButtonVisual(); };
            _backupBtn.MouseLeftButtonDown += (s, e) => { e.Handled = true; RunProfileBackup(); };
            microTopRow.Children.Add(_backupBtn);

            // Very tiny, barely-visible "assign" button directly above Ghost Lock (picks extra import folder)
            _assignText = new TextBlock
            {
                Text = "assign",
                FontFamily = _appFont,
                FontSize = 6.2,
                FontWeight = FontWeights.SemiBold,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center
            };
            _assignBtn = new Border
            {
                CornerRadius = new CornerRadius(3.5),
                BorderThickness = new Thickness(0.75),
                Padding = new Thickness(4.5, 0.8, 4.5, 0.8),
                VerticalAlignment = VerticalAlignment.Center,
                Cursor = Cursors.Hand,
                ToolTip = "Assign an extra folder to pull .mp3 / .wav files from",
                Child = _assignText
            };
            _assignBtn.MouseEnter += (s, e) => { _assignHover = true; UpdateAssignButtonVisual(); };
            _assignBtn.MouseLeave += (s, e) => { _assignHover = false; UpdateAssignButtonVisual(); };
            _assignBtn.MouseLeftButtonDown += (s, e) => { e.Handled = true; PickExtraImportFolder(); };
            microTopRow.Children.Add(_assignBtn);

            bottomRightStack.Children.Add(microTopRow);

            // Row directly above clockRow: conditional [Save] button (appears only when edits are unsaved) + [Ghost Lock]
            _ghostRow = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 3)
            };

            _dontSaveText = new TextBlock
            {
                Text = "Don't Save",
                FontFamily = _appFont,
                FontSize = 7.4,
                FontWeight = FontWeights.SemiBold,
                VerticalAlignment = VerticalAlignment.Center
            };
            _dontSaveBtn = new Border
            {
                CornerRadius = new CornerRadius(4),
                BorderThickness = new Thickness(0.9),
                Padding = new Thickness(5.5, 1.5, 5.5, 1.5),
                Margin = new Thickness(0, 0, 4, 0),
                VerticalAlignment = VerticalAlignment.Center,
                Cursor = Cursors.Hand,
                ToolTip = "Keep this volume adjustment for the current session only (do not save to disk) and hide Save",
                Visibility = Visibility.Collapsed,
                Child = _dontSaveText
            };
            _dontSaveBtn.MouseEnter += (s, e) => { _dontSaveBtnHover = true; UpdateSaveButtonVisual(); };
            _dontSaveBtn.MouseLeave += (s, e) => { _dontSaveBtnHover = false; UpdateSaveButtonVisual(); };
            _dontSaveBtn.MouseLeftButtonDown += (s, e) => { e.Handled = true; DismissVolumeUnsavedEdits(); };
            _ghostRow.Children.Add(_dontSaveBtn);

            _saveText = new TextBlock
            {
                Text = "Save",
                FontFamily = _appFont,
                FontSize = 7.6,
                FontWeight = FontWeights.Bold,
                VerticalAlignment = VerticalAlignment.Center
            };
            _saveBtn = new Border
            {
                CornerRadius = new CornerRadius(4),
                BorderThickness = new Thickness(0.9),
                Padding = new Thickness(6.0, 1.5, 6.0, 1.5),
                Margin = new Thickness(0, 0, 4, 0),
                VerticalAlignment = VerticalAlignment.Center,
                Cursor = Cursors.Hand,
                ToolTip = "Save pending changes (deletes, icon swaps, custom icons, renames)",
                Visibility = Visibility.Collapsed,
                Child = _saveText
            };
            _saveBtn.MouseEnter += (s, e) => { _saveBtnHover = true; UpdateSaveButtonVisual(); };
            _saveBtn.MouseLeave += (s, e) => { _saveBtnHover = false; UpdateSaveButtonVisual(); };
            _saveBtn.MouseLeftButtonDown += (s, e) => { e.Handled = true; CommitPendingEdits(true); };
            _ghostRow.Children.Add(_saveBtn);

            // Corner quick-swap pill to toggle sound keys between 3D Physical Keycaps and 2D Flat Panels (can be hidden via ReadMe.MD)
            _keyStyleText = new TextBlock
            {
                Text = "⇄ 3D / 2D",
                FontFamily = _appFont,
                FontSize = 7.5,
                FontWeight = FontWeights.SemiBold,
                VerticalAlignment = VerticalAlignment.Center
            };
            _keyStyleBtn = new Border
            {
                CornerRadius = new CornerRadius(4),
                BorderThickness = new Thickness(0.9),
                Padding = new Thickness(5.0, 1.5, 5.5, 1.5),
                Margin = new Thickness(0, 0, 4, 0),
                VerticalAlignment = VerticalAlignment.Center,
                Cursor = Cursors.Hand,
                Child = _keyStyleText
            };
            _keyStyleBtn.MouseEnter += (s, e) => { _keyStyleHover = true; UpdateKeyStyleButtonVisual(); };
            _keyStyleBtn.MouseLeave += (s, e) => { _keyStyleHover = false; UpdateKeyStyleButtonVisual(); };
            _keyStyleBtn.MouseLeftButtonDown += (s, e) => { e.Handled = true; ToggleKeycapStyle(); };
            _ghostRow.Children.Add(_keyStyleBtn);

            // Ghost / Game Lock toggle directly above the system clock
            _ghostIcon = new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse("M3,5 L3,3.2 A2.3,2.3 0 0 1 7.6,3.2 L7.6,4.2 M2,5 L8.6,5 L8.6,10 L2,10 Z"),
                Width = 9,
                Height = 9,
                Stretch = Stretch.Uniform,
                StrokeThickness = 1.15,
                Fill = Brushes.Transparent,
                Margin = new Thickness(0, 0, 3.5, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            _ghostText = new TextBlock
            {
                Text = "Ghost Lock",
                FontFamily = _appFont,
                FontSize = 7.6,
                FontWeight = FontWeights.Bold,
                VerticalAlignment = VerticalAlignment.Center
            };
            var ghostInner = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            ghostInner.Children.Add(_ghostIcon);
            ghostInner.Children.Add(_ghostText);
            _ghostBtn = new Border
            {
                CornerRadius = new CornerRadius(4),
                BorderThickness = new Thickness(0.9),
                Padding = new Thickness(5.0, 1.5, 5.5, 1.5),
                VerticalAlignment = VerticalAlignment.Center,
                Cursor = Cursors.Hand,
                ToolTip = "Ghost / Game Lock: clicks pass through HUD to games. Press Ctrl+Alt+L or use System Tray to unlock.",
                Child = ghostInner
            };
            _ghostBtn.MouseLeftButtonDown += (s, e) => { e.Handled = true; SetGhostLocked(!_isGhostLocked); };
            _ghostRow.Children.Add(_ghostBtn);
            bottomRightStack.Children.Add(_ghostRow);

            // Bottom-right row: [Ctrl+Alt+H hint] + [ReadMe.MD] + [Click] checkbox + [Tiny Live Clock]
            var clockRow = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center
            };

            _toggleHintText = new TextBlock
            {
                FontFamily = _appFont,
                FontSize = 6.4,
                FontWeight = FontWeights.SemiBold,
                VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(0, 0, 12, 2),
                IsHitTestVisible = false
            };
            _hintKeyRuns.Clear();
            _hintRestRuns.Clear();
            Action<string, bool> addHintPart = (txt, isKey) =>
            {
                var r = new Run(txt);
                if (isKey) _hintKeyRuns.Add(r); else _hintRestRuns.Add(r);
                _toggleHintText.Inlines.Add(r);
            };
            addHintPart("Ctrl", true);
            addHintPart(" + ", false);
            addHintPart("Alt", true);
            addHintPart(" + ", false);
            addHintPart("H", true);
            addHintPart(" to show/hide.", false);
            clockRow.Children.Add(_toggleHintText);

            _readmeText = new TextBlock
            {
                Text = "ReadMe.MD",
                FontFamily = _appFont,
                FontSize = 7.4,
                FontWeight = FontWeights.SemiBold,
                VerticalAlignment = VerticalAlignment.Center
            };
            _readmeBtn = new Border
            {
                CornerRadius = new CornerRadius(4),
                BorderThickness = new Thickness(0.8),
                Padding = new Thickness(4.5, 1.5, 5.0, 1.5),
                Margin = new Thickness(0, 0, 4, 0),
                Cursor = Cursors.Hand,
                ToolTip = "Open quick guide explaining how everything in Key HUD works",
                Child = _readmeText
            };
            _readmeBtn.MouseEnter += (s, e) => { _readmeHover = true; UpdateReadmeButtonVisual(); };
            _readmeBtn.MouseLeave += (s, e) => { _readmeHover = false; UpdateReadmeButtonVisual(); };
            _readmeBtn.MouseLeftButtonDown += (s, e) => { e.Handled = true; ShowReadMePopup(); };
            clockRow.Children.Add(_readmeBtn);

            _clickCheckMark = new TextBlock
            {
                Text = "✓",
                FontFamily = _appFont,
                FontSize = 7.5,
                FontWeight = FontWeights.Bold,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Visibility = Visibility.Collapsed
            };
            _clickCheckSquare = new Border
            {
                Width = 9.5,
                Height = 9.5,
                CornerRadius = new CornerRadius(2),
                BorderThickness = new Thickness(1),
                Margin = new Thickness(0, 0, 3.5, 0),
                VerticalAlignment = VerticalAlignment.Center,
                Child = _clickCheckMark
            };
            _clickLabel = new TextBlock
            {
                Text = "Click",
                FontFamily = _appFont,
                FontSize = 7.9,
                FontWeight = FontWeights.SemiBold,
                VerticalAlignment = VerticalAlignment.Center
            };
            var clickInner = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            clickInner.Children.Add(_clickCheckSquare);
            clickInner.Children.Add(_clickLabel);
            _clickTogglePill = new Border
            {
                CornerRadius = new CornerRadius(4),
                BorderThickness = new Thickness(0.8),
                Padding = new Thickness(4.5, 1.5, 5.5, 1.5),
                Margin = new Thickness(0, 0, 4, 0),
                Cursor = Cursors.Hand,
                ToolTip = "Enable double-clicking sound tiles to trigger them live",
                Child = clickInner
            };
            _clickTogglePill.MouseLeftButtonDown += (s, e) =>
            {
                e.Handled = true;
                SetClickToPlay(!_clickToPlay, true);
            };
            clockRow.Children.Add(_clickTogglePill);

            _clockText = new TextBlock
            {
                Text = DateTime.Now.ToString("h:mm:ss tt"),
                FontFamily = _appFont,
                FontSize = 8.0,
                FontWeight = FontWeights.SemiBold,
                HorizontalAlignment = HorizontalAlignment.Center,
                TextAlignment = TextAlignment.Center
            };
            double maxClockW = 0;
            string amStr = DateTime.Today.ToString("tt");
            string pmStr = DateTime.Today.AddHours(12).ToString("tt");
            var clockSamples = new[]
            {
                "10:44:44 " + amStr, "10:44:44 " + pmStr,
                "10:00:00 " + amStr, "10:00:00 " + pmStr,
                "12:88:88 " + amStr, "12:88:88 " + pmStr
            };
            var measureTb = new TextBlock
            {
                FontFamily = _appFont,
                FontSize = 8.0,
                FontWeight = FontWeights.SemiBold
            };
            foreach (string sample in clockSamples)
            {
                measureTb.Text = sample;
                measureTb.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                if (measureTb.DesiredSize.Width > maxClockW) maxClockW = measureTb.DesiredSize.Width;
            }
            _clockPill = new Border
            {
                CornerRadius = new CornerRadius(4),
                BorderThickness = new Thickness(0.8),
                Padding = new Thickness(5.5, 1.5, 5.5, 1.5),
                MinWidth = Math.Ceiling(maxClockW) + 14.0,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center,
                Child = _clockText
            };
            clockRow.Children.Add(_clockPill);

            bottomRightStack.Children.Add(clockRow);
            bottomRightArea.Children.Add(bottomRightStack);

            // Secret theme lower-right corner buddies (non-blocking overlays)
            _cuteThemeBadge = BuildCuteBadgeVisual();
            bottomRightArea.Children.Add(_cuteThemeBadge);

            _christmasHollyBadge = BuildChristmasHollyVisual();
            bottomRightArea.Children.Add(_christmasHollyBadge);

            Grid.SetColumn(bottomRightArea, 1);
            bottomGrid.Children.Add(bottomRightArea);

            Grid.SetRow(bottomGrid, 2);
            Grid.SetColumn(bottomGrid, 0);
            Grid.SetColumnSpan(bottomGrid, 2);
            rootGrid.Children.Add(bottomGrid);

            // Dedicated far-right column INSIDE the box:
            // Top: bright purple Download/Import button | Directly below: darker subtle purple System Tray / Restore button
            var rightColStack = new StackPanel
            {
                Orientation = Orientation.Vertical,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(5, 0, 0, 0)
            };

            _syncIcon = new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse("M5.0,1 L7.0,1 L7.0,5.8 L9.6,5.8 L6.0,9.5 L2.4,5.8 L5.0,5.8 Z M1.5,10.2 L10.5,10.2 L10.5,11.6 L1.5,11.6 Z"),
                Width = 11,
                Height = 11,
                Stretch = Stretch.Uniform,
                Fill = BrushFromHex("#D8B4FE"),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            _syncBtn = new Border
            {
                Width = 19,
                Height = 19,
                CornerRadius = new CornerRadius(4.5),
                BorderThickness = new Thickness(1.2),
                BorderBrush = BrushFromHex("#A855F7", 230),
                Cursor = Cursors.Hand,
                ToolTip = "Import new audio (.mp3/.wav/.m4a/.flac) from Downloads & Sounds + auto-bind",
                Child = _syncIcon
            };
            _syncBtn.MouseEnter += (s, e) => { _syncHover = true; ApplySyncButtonVisual(); };
            _syncBtn.MouseLeave += (s, e) => { _syncHover = false; ApplySyncButtonVisual(); };
            _syncBtn.MouseLeftButtonDown += (s, e) => { e.Handled = true; TriggerSelfSync(); };
            rightColStack.Children.Add(_syncBtn);

            _traySideIcon = new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse("M1.5,2.5 L10.5,2.5 L10.5,4.1 L1.5,4.1 Z M1.5,5.7 L10.5,5.7 L10.5,7.3 L1.5,7.3 Z M1.5,8.9 L10.5,8.9 L10.5,10.5 L1.5,10.5 Z"),
                Width = 9.5,
                Height = 9.5,
                Stretch = Stretch.Uniform,
                Fill = BrushFromHex("#7E22CE"),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            _traySideBtn = new Border
            {
                Width = 19,
                Height = 19,
                CornerRadius = new CornerRadius(4.5),
                BorderThickness = new Thickness(1.0),
                Margin = new Thickness(0, 4, 0, 0),
                Cursor = Cursors.Hand,
                ToolTip = "Audio Settings, Soundux Import, Backup/Restore & Tray Menu",
                Child = _traySideIcon
            };
            _traySideBtn.MouseEnter += (s, e) => { _traySideHover = true; ApplySyncButtonVisual(); };
            _traySideBtn.MouseLeave += (s, e) => { _traySideHover = false; ApplySyncButtonVisual(); };
            _traySideBtn.MouseLeftButtonDown += (s, e) => { e.Handled = true; OpenSideTrayMenu(); };
            rightColStack.Children.Add(_traySideBtn);

            Grid.SetColumn(rightColStack, 1);
            Grid.SetRow(rightColStack, 0);
            Grid.SetRowSpan(rightColStack, 3);
            rootGrid.Children.Add(rightColStack);

            // Sleek custom bottom-right resize grip (tiny diagonal lines, no clunky gray Thumb box)
            var grip = new Thumb
            {
                Width = 12,
                Height = 12,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(0, 0, -4, -3),
                Cursor = Cursors.SizeNWSE,
                ToolTip = "Drag to resize"
            };
            var gripTpl = new ControlTemplate(typeof(Thumb));
            var gripGrid = new FrameworkElementFactory(typeof(Grid));
            gripGrid.SetValue(Panel.BackgroundProperty, Brushes.Transparent);
            var gripPath = new FrameworkElementFactory(typeof(System.Windows.Shapes.Path));
            gripPath.SetValue(System.Windows.Shapes.Path.DataProperty, Geometry.Parse("M4,10 L10,4 M7.5,10 L10,7.5"));
            gripPath.SetValue(Shape.StrokeProperty, BrushFromHex("#94A3B8", 130));
            gripPath.SetValue(Shape.StrokeThicknessProperty, 1.1);
            gripGrid.AppendChild(gripPath);
            gripTpl.VisualTree = gripGrid;
            grip.Template = gripTpl;
            grip.DragDelta += (s, e) =>
            {
                Width = Math.Max(MinWidth, Width + e.HorizontalChange);
                Height = Math.Max(MinHeight, Height + e.VerticalChange);
            };
            grip.DragCompleted += (s, e) => SaveUiState();
            Grid.SetRow(grip, 2);
            Grid.SetColumn(grip, 1);
            rootGrid.Children.Add(grip);

            // Non-blocking Christmas snow + twinkling fairy lights overlay across frame
            _christmasFxCanvas = new Canvas
            {
                IsHitTestVisible = false,
                ClipToBounds = true,
                Visibility = Visibility.Collapsed,
                Margin = new Thickness(-8, -6, -8, -6)
            };
            Grid.SetRow(_christmasFxCanvas, 0);
            Grid.SetRowSpan(_christmasFxCanvas, 3);
            Grid.SetColumn(_christmasFxCanvas, 0);
            Grid.SetColumnSpan(_christmasFxCanvas, 2);
            rootGrid.Children.Add(_christmasFxCanvas);
            SizeChanged += (s, e) => { if (_theme != null && _theme.Id == "christmas") RebuildChristmasLights(); };

            // Developer Twist Effect: subtle non-blocking Retro CRT scanline overlay
            var crtGroup = new DrawingGroup();
            crtGroup.Children.Add(new GeometryDrawing(Brushes.Transparent, null, new RectangleGeometry(new Rect(0, 0, 4, 3))));
            crtGroup.Children.Add(new GeometryDrawing(new SolidColorBrush(Color.FromArgb(46, 0, 0, 0)), null, new RectangleGeometry(new Rect(0, 2, 4, 1))));
            var crtBrush = new DrawingBrush(crtGroup)
            {
                TileMode = TileMode.Tile,
                Viewport = new Rect(0, 0, 4, 3),
                ViewportUnits = BrushMappingMode.Absolute
            };
            crtBrush.Freeze();
            _crtOverlay = new Border
            {
                Background = crtBrush,
                CornerRadius = new CornerRadius(9),
                Margin = new Thickness(-8, -6, -8, -6),
                IsHitTestVisible = false,
                Visibility = Visibility.Collapsed
            };
            Panel.SetZIndex(_crtOverlay, 45);
            Grid.SetRow(_crtOverlay, 0);
            Grid.SetRowSpan(_crtOverlay, 3);
            Grid.SetColumn(_crtOverlay, 0);
            Grid.SetColumnSpan(_crtOverlay, 2);
            rootGrid.Children.Add(_crtOverlay);

            // Hidden bottom-center double-click trigger for Box-Key Size Shrink Slider (all tile types)
            _tileSizeTriggerZone = new Border
            {
                Width = 92,
                Height = 12,
                Background = Brushes.Transparent,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(0, 0, 0, -5),
                Cursor = Cursors.Arrow
            };
            _tileSizeTriggerZone.MouseLeftButtonDown += (s, e) =>
            {
                if (_disableTileSizeTrigger) return;
                if (e.ClickCount >= 2)
                {
                    e.Handled = true;
                    if (_tileSizeBar != null)
                    {
                        bool showNow = (_tileSizeBar.Visibility != Visibility.Visible);
                        if (showNow)
                        {
                            _tileSizeBar.Background = new SolidColorBrush(Color.FromArgb(244, _theme.FrameRgb.R, _theme.FrameRgb.G, _theme.FrameRgb.B));
                            _tileSizeBar.BorderBrush = BrushFromHex(_theme.FrameBorder, 165);
                            if (_tileSizeSlider != null) _tileSizeSlider.Value = _tileSizeScale;
                            if (_tileSizePctText != null) _tileSizePctText.Text = ((int)Math.Round(_tileSizeScale * 100)) + "%";
                            if (_tileWidthSlider != null) _tileWidthSlider.Value = _tileWidthScale;
                            if (_tileWidthPctText != null) _tileWidthPctText.Text = "+" + ((int)Math.Round((_tileWidthScale - 1.0) * 100)) + "%";
                            if (_tileTextSizeSlider != null) _tileTextSizeSlider.Value = _cardFontScale;
                            if (_tileTextSizePctText != null) _tileTextSizePctText.Text = ((int)Math.Round(_cardFontScale * 100)) + "%";
                            RefreshTileSizeToolkitVisuals();
                        }
                        _tileSizeBar.Visibility = showNow ? Visibility.Visible : Visibility.Collapsed;
                    }
                }
            };
            Grid.SetRow(_tileSizeTriggerZone, 2);
            Grid.SetColumn(_tileSizeTriggerZone, 0);
            Grid.SetColumnSpan(_tileSizeTriggerZone, 2);
            rootGrid.Children.Add(_tileSizeTriggerZone);

            // Floating compact toolkit hovering right over bottom-center:
            // Row 1: Key Size (60%-100%) + Reset + ×
            // Row 2: Larger Text Size slider (60%-185%)
            // Row 3: Font Picker with 2-letter live previews ("Aa")
            // Row 4: Micro-Fit Text layout + Center Watermark Icon toggles
            var tsRootStack = new StackPanel { Orientation = Orientation.Vertical };

            // Row 1: Key Size
            var tsRow1 = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            var tsLbl = new TextBlock
            {
                Text = "Key Size",
                FontFamily = _appFont,
                FontSize = 8.1,
                FontWeight = FontWeights.SemiBold,
                Foreground = BrushFromHex("#CBD5E1"),
                Width = 48,
                VerticalAlignment = VerticalAlignment.Center
            };
            _tileSizeSlider = new Slider
            {
                Minimum = 0.60,
                Maximum = 1.00,
                Value = 1.00,
                Width = 136,
                SmallChange = 0.02,
                LargeChange = 0.05,
                TickFrequency = 0.02,
                IsSnapToTickEnabled = false,
                IsMoveToPointEnabled = true,
                VerticalAlignment = VerticalAlignment.Center,
                Cursor = Cursors.Hand
            };
            _tileSizePctText = new TextBlock
            {
                Text = "100%",
                FontFamily = _appFont,
                FontSize = 8.1,
                FontWeight = FontWeights.Bold,
                Foreground = BrushFromHex("#E2E8F0"),
                Width = 32,
                TextAlignment = TextAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(5, 0, 6, 0)
            };
            _tileSizeSlider.ValueChanged += (s, e) =>
            {
                _tileSizeScale = Math.Max(0.60, Math.Min(1.00, Math.Round(_tileSizeSlider.Value, 2)));
                if (_tileSizePctText != null) _tileSizePctText.Text = ((int)Math.Round(_tileSizeScale * 100)) + "%";
                ApplyTileSizeScaleLive();
            };
            _tileSizeSlider.PreviewMouseUp += (s, e) => SaveUiState();

            var tsResetTxt = new TextBlock
            {
                Text = "Reset",
                FontFamily = _appFont,
                FontSize = 7.4,
                FontWeight = FontWeights.SemiBold,
                Foreground = BrushFromHex("#94A3B8"),
                VerticalAlignment = VerticalAlignment.Center
            };
            var tsResetBtn = new Border
            {
                CornerRadius = new CornerRadius(3.5),
                BorderThickness = new Thickness(0.8),
                BorderBrush = BrushFromHex("#64748B", 115),
                Background = BrushFromHex("#1E293B", 160),
                Padding = new Thickness(5, 1.3, 5, 1.3),
                Margin = new Thickness(0, 0, 4, 0),
                Cursor = Cursors.Hand,
                Child = tsResetTxt
            };
            tsResetBtn.MouseLeftButtonDown += (s, e) =>
            {
                e.Handled = true;
                _tileSizeScale = 1.0;
                _tileSizeSlider.Value = 1.0;
                _tileWidthScale = 1.0;
                if (_tileWidthSlider != null) _tileWidthSlider.Value = 1.0;
                _cardFontScale = 1.0;
                if (_tileTextSizeSlider != null) _tileTextSizeSlider.Value = 1.0;
                if (_fontScaleSlider != null) _fontScaleSlider.Value = 1.0;
                _customAppFontName = "";
                _microFitTextLayout = false;
                _centerFaintIcon = false;
                _appFont = ResolveAppFont();
                ApplyAppFontStaticChrome();
                LoadKeybinds();
                ApplyTheme();
                RefreshTileSizeToolkitVisuals();
                SaveUiState();
            };

            var tsCloseBtn = new TextBlock
            {
                Text = "×",
                FontFamily = _appFont,
                FontSize = 11.0,
                FontWeight = FontWeights.Bold,
                Foreground = BrushFromHex("#94A3B8"),
                VerticalAlignment = VerticalAlignment.Center,
                Padding = new Thickness(3, 0, 1, 1),
                Cursor = Cursors.Hand,
                ToolTip = "Hide Key Size toolkit"
            };
            tsCloseBtn.MouseLeftButtonDown += (s, e) =>
            {
                e.Handled = true;
                if (_tileSizeBar != null) _tileSizeBar.Visibility = Visibility.Collapsed;
            };

            tsRow1.Children.Add(tsLbl);
            tsRow1.Children.Add(_tileSizeSlider);
            tsRow1.Children.Add(_tileSizePctText);
            tsRow1.Children.Add(tsResetBtn);
            tsRow1.Children.Add(tsCloseBtn);
            tsRootStack.Children.Add(tsRow1);

            // Row 1b: Subtle Key Width boost slider (normal length, small gentle increments 0%..+28%)
            var tsRowWidth = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 4, 0, 0) };
            tsRowWidth.Children.Add(new TextBlock
            {
                Text = "Key Width",
                FontFamily = _appFont,
                FontSize = 8.1,
                FontWeight = FontWeights.SemiBold,
                Foreground = BrushFromHex("#CBD5E1"),
                Width = 48,
                VerticalAlignment = VerticalAlignment.Center
            });
            _tileWidthSlider = new Slider
            {
                Minimum = 1.00,
                Maximum = 1.28,
                Value = 1.00,
                Width = 136,
                SmallChange = 0.02,
                LargeChange = 0.04,
                TickFrequency = 0.02,
                IsSnapToTickEnabled = true,
                IsMoveToPointEnabled = true,
                VerticalAlignment = VerticalAlignment.Center,
                Cursor = Cursors.Hand,
                ToolTip = "Slightly widen keys in small increments (+0% to +28%)"
            };
            _tileWidthPctText = new TextBlock
            {
                Text = "+0%",
                FontFamily = _appFont,
                FontSize = 8.1,
                FontWeight = FontWeights.Bold,
                Foreground = BrushFromHex("#E2E8F0"),
                Width = 34,
                TextAlignment = TextAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(5, 0, 0, 0)
            };
            _tileWidthSlider.ValueChanged += (s, e) =>
            {
                _tileWidthScale = Math.Max(1.00, Math.Min(1.28, Math.Round(_tileWidthSlider.Value, 2)));
                if (_tileWidthPctText != null) _tileWidthPctText.Text = "+" + ((int)Math.Round((_tileWidthScale - 1.0) * 100)) + "%";
                ApplyTileSizeScaleLive();
            };
            _tileWidthSlider.PreviewMouseUp += (s, e) => SaveUiState();
            tsRowWidth.Children.Add(_tileWidthSlider);
            tsRowWidth.Children.Add(_tileWidthPctText);
            tsRootStack.Children.Add(tsRowWidth);

            // Row 2: Larger Text Size slider (60%-185%)
            var tsRow2 = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 4, 0, 0) };
            var tsTxtLbl = new TextBlock
            {
                Text = "Text Size",
                FontFamily = _appFont,
                FontSize = 8.1,
                FontWeight = FontWeights.SemiBold,
                Foreground = BrushFromHex("#CBD5E1"),
                Width = 48,
                VerticalAlignment = VerticalAlignment.Center
            };
            _tileTextSizeSlider = new Slider
            {
                Minimum = 0.60,
                Maximum = 1.85,
                Value = 1.00,
                Width = 172,
                SmallChange = 0.05,
                LargeChange = 0.10,
                TickFrequency = 0.05,
                IsSnapToTickEnabled = true,
                IsMoveToPointEnabled = true,
                VerticalAlignment = VerticalAlignment.Center,
                Cursor = Cursors.Hand
            };
            _tileTextSizePctText = new TextBlock
            {
                Text = "100%",
                FontFamily = _appFont,
                FontSize = 8.1,
                FontWeight = FontWeights.Bold,
                Foreground = BrushFromHex("#E2E8F0"),
                Width = 34,
                TextAlignment = TextAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(5, 0, 0, 0)
            };
            _tileTextSizeSlider.ValueChanged += (s, e) =>
            {
                double v = Math.Round(_tileTextSizeSlider.Value / 0.05) * 0.05;
                _cardFontScale = v;
                if (_tileTextSizePctText != null) _tileTextSizePctText.Text = ((int)Math.Round(v * 100)) + "%";
                if (_fontScaleSlider != null && Math.Abs(_fontScaleSlider.Value - v) > 0.01)
                    _fontScaleSlider.Value = v;
                ApplyCardFontScale();
            };
            _tileTextSizeSlider.PreviewMouseUp += (s, e) => SaveUiState();
            tsRow2.Children.Add(tsTxtLbl);
            tsRow2.Children.Add(_tileTextSizeSlider);
            tsRow2.Children.Add(_tileTextSizePctText);
            tsRootStack.Children.Add(tsRow2);

            // Row 3: Legible Font Picker with 2-letter live previews ("Aa")
            var tsRow3 = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 5, 0, 0) };
            tsRow3.Children.Add(new TextBlock
            {
                Text = "Font",
                FontFamily = _appFont,
                FontSize = 8.0,
                FontWeight = FontWeights.SemiBold,
                Foreground = BrushFromHex("#CBD5E1"),
                Width = 48,
                VerticalAlignment = VerticalAlignment.Center
            });
            var fontDefs = new Tuple<string, string>[]
            {
                Tuple.Create("", "Segoe UI (Default)"),
                Tuple.Create("Bahnschrift", "Bahnschrift (Condensed Crisp)"),
                Tuple.Create("Consolas", "Consolas (Monospace Legible)"),
                Tuple.Create("Arial Narrow", "Arial Narrow (Tight Small-Key)"),
                Tuple.Create("Verdana", "Verdana (Wide Clear)"),
                Tuple.Create("Calibri", "Calibri (Clean Sans)"),
                Tuple.Create("Montserrat", "Montserrat (Bold Geometric)")
            };
            foreach (var fd in fontDefs)
            {
                string fKey = fd.Item1;
                string fTip = fd.Item2;
                var fPreview = new TextBlock
                {
                    Text = "Aa",
                    FontFamily = new FontFamily(string.IsNullOrEmpty(fKey) ? "Segoe UI" : fKey),
                    FontSize = 9.5,
                    FontWeight = FontWeights.Bold,
                    Foreground = BrushFromHex("#E2E8F0"),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };
                var fChip = new Border
                {
                    Width = 24,
                    Height = 18,
                    CornerRadius = new CornerRadius(3.5),
                    BorderThickness = new Thickness(0.9),
                    Margin = new Thickness(0, 0, 3.5, 0),
                    Cursor = Cursors.Hand,
                    ToolTip = fTip,
                    Child = fPreview
                };
                fChip.MouseLeftButtonDown += (s, e) =>
                {
                    e.Handled = true;
                    _customAppFontName = fKey;
                    _appFont = ResolveAppFont();
                    ApplyAppFontStaticChrome();
                    LoadKeybinds();
                    ApplyTheme();
                    RefreshTileSizeToolkitVisuals();
                    SaveUiState();
                };
                _fontPreviewChips.Add(Tuple.Create(fKey, fChip, fPreview));
                tsRow3.Children.Add(fChip);
            }
            tsRootStack.Children.Add(tsRow3);

            // Row 4: Micro-Fit Text layout + Center Watermark Icon buttons
            var tsRow4 = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 5, 0, 0) };
            _microFitBtn = new Border
            {
                CornerRadius = new CornerRadius(4),
                BorderThickness = new Thickness(0.9),
                Padding = new Thickness(7, 2.2, 7, 2.2),
                Margin = new Thickness(0, 0, 5, 0),
                Cursor = Cursors.Hand,
                ToolTip = "Spread macro + name across the full box with tight legible wrapping for small keys",
                Child = new TextBlock
                {
                    Text = "Micro-Fit Text",
                    FontFamily = _appFont,
                    FontSize = 7.7,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = BrushFromHex("#E2E8F0")
                }
            };
            _microFitBtn.MouseLeftButtonDown += (s, e) =>
            {
                e.Handled = true;
                _microFitTextLayout = !_microFitTextLayout;
                LoadKeybinds();
                ApplyTheme();
                RefreshTileSizeToolkitVisuals();
                SaveUiState();
            };

            _centerIconBtn = new Border
            {
                CornerRadius = new CornerRadius(4),
                BorderThickness = new Thickness(0.9),
                Padding = new Thickness(7, 2.2, 7, 2.2),
                Cursor = Cursors.Hand,
                ToolTip = "Center each key's icon right in the middle of the key as a soft transparent watermark",
                Child = new TextBlock
                {
                    Text = "Center Watermark Icon",
                    FontFamily = _appFont,
                    FontSize = 7.7,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = BrushFromHex("#E2E8F0")
                }
            };
            _centerIconBtn.MouseLeftButtonDown += (s, e) =>
            {
                e.Handled = true;
                _centerFaintIcon = !_centerFaintIcon;
                LoadKeybinds();
                ApplyTheme();
                RefreshTileSizeToolkitVisuals();
                SaveUiState();
            };
            tsRow4.Children.Add(_microFitBtn);
            tsRow4.Children.Add(_centerIconBtn);
            tsRootStack.Children.Add(tsRow4);

            _tileSizeBar = new Border
            {
                CornerRadius = new CornerRadius(8),
                BorderThickness = new Thickness(1.0),
                Background = BrushFromHex("#0F172A", 244),
                BorderBrush = BrushFromHex("#5EA8FF", 165),
                Padding = new Thickness(10, 6, 9, 7),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(0, 0, 0, 8),
                Visibility = Visibility.Collapsed,
                Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 12, ShadowDepth = 2, Opacity = 0.6 },
                Child = tsRootStack
            };
            Grid.SetRow(_tileSizeBar, 0);
            Grid.SetRowSpan(_tileSizeBar, 3);
            Grid.SetColumn(_tileSizeBar, 0);
            Grid.SetColumnSpan(_tileSizeBar, 2);
            rootGrid.Children.Add(_tileSizeBar);

            // Click outside floating Key Size pill bar to dismiss it cleanly
            PreviewMouseDown += (s, e) =>
            {
                if (_tileSizeBar != null && _tileSizeBar.Visibility == Visibility.Visible)
                {
                    var dep = e.OriginalSource as DependencyObject;
                    bool inside = false;
                    while (dep != null)
                    {
                        if (dep == _tileSizeBar || dep == _tileSizeTriggerZone) { inside = true; break; }
                        dep = VisualTreeHelper.GetParent(dep);
                    }
                    if (!inside) _tileSizeBar.Visibility = Visibility.Collapsed;
                }
            };

            _mainHudGrid = rootGrid;
            _shellGrid = new Grid();
            _shellGrid.Children.Add(_mainHudGrid);
            _rootBorder.Child = _shellGrid;
            Content = _rootBorder;
        }

        private ImageSource LoadBestAppIconSource()
        {
            try
            {
                string exeLoc = Assembly.GetExecutingAssembly().Location;
                string icoPath = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(exeLoc) ?? ".", "KeyHUD.ico");
                if (File.Exists(icoPath))
                {
                    using (var fs = File.OpenRead(icoPath))
                    {
                        var dec = new IconBitmapDecoder(fs, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
                        var best = dec.Frames.OrderByDescending(f => f.PixelWidth).FirstOrDefault();
                        if (best != null) { best.Freeze(); return best; }
                    }
                }
                using (var ic = System.Drawing.Icon.ExtractAssociatedIcon(exeLoc))
                {
                    if (ic != null)
                    {
                        var src = System.Windows.Interop.Imaging.CreateBitmapSourceFromHIcon(
                            ic.Handle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                        src.Freeze();
                        return src;
                    }
                }
            }
            catch { }
            return null;
        }

        private static LinearGradientBrush MakeVertGrad(string topHex, string botHex, byte a = 255)
        {
            var c1 = (Color)ColorConverter.ConvertFromString(topHex); c1.A = a;
            var c2 = (Color)ColorConverter.ConvertFromString(botHex); c2.A = a;
            var g = new LinearGradientBrush(c1, c2, new Point(0, 0), new Point(0, 1));
            g.Freeze();
            return g;
        }

        private void StartInPlaceBootIntro()
        {
            _isBooting = true;
            _mainHudGrid.Opacity = 0.0;
            _mainHudGrid.IsHitTestVisible = false;
            Opacity = 0.0;

            const double fillStartSec = 0.18;
            const double fillEndSec = 3.15;
            const double holdCompleteUntilSec = 3.55;
            const double crossfadeDurSec = 0.35; // Total ~3.90s (< 4.5s max)

            var cons = new FontFamily(_chineseMode ? "Microsoft YaHei UI, Consolas" : "Consolas");

            // All-Blue Option A layout + Option D segmented 90s DOS installer bar
            var bgGrad = new LinearGradientBrush(
                Color.FromArgb(252, 7, 16, 34),
                Color.FromArgb(252, 11, 25, 52),
                new Point(0, 0), new Point(1, 1));
            bgGrad.Freeze();

            _bootOverlay = new Border
            {
                Margin = new Thickness(-8, -6, -8, -6),
                CornerRadius = new CornerRadius(9),
                Background = bgGrad,
                BorderBrush = BrushFromHex("#38BDF8", 165),
                BorderThickness = new Thickness(1.0),
                ClipToBounds = true
            };
            _bootOverlay.MouseLeftButtonDown += (s, e) =>
            {
                if (e.ButtonState == MouseButtonState.Pressed) { try { DragMove(); SaveUiState(); } catch { } }
            };

            var stage = new StackPanel
            {
                Orientation = Orientation.Vertical,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center,
                Width = 360
            };

            // Row 1 (Option A): Blue dot + KEY HUD   |   v1.0.0
            var topRow = new Grid { Margin = new Thickness(0, 0, 0, 14) };
            topRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            topRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var titleStack = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            var blueDot = new Ellipse
            {
                Width = 8,
                Height = 8,
                Fill = BrushFromHex("#38BDF8"),
                Margin = new Thickness(0, 0, 7, 0),
                VerticalAlignment = VerticalAlignment.Center,
                Effect = new DropShadowEffect { Color = Color.FromRgb(56, 189, 248), BlurRadius = 8, ShadowDepth = 0, Opacity = 0.9 }
            };
            var titleLbl = new TextBlock
            {
                Text = "KEY HUD",
                FontFamily = cons,
                FontSize = 13.5,
                FontWeight = FontWeights.Bold,
                Foreground = BrushFromHex("#E0F2FE"),
                VerticalAlignment = VerticalAlignment.Center
            };
            titleStack.Children.Add(blueDot);
            titleStack.Children.Add(titleLbl);

            var verLbl = new TextBlock
            {
                Text = "v" + AppVersion,
                FontFamily = cons,
                FontSize = 10.5,
                Foreground = BrushFromHex("#7DD3FC", 200),
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(titleStack, 0);
            Grid.SetColumn(verLbl, 1);
            topRow.Children.Add(titleStack);
            topRow.Children.Add(verLbl);
            stage.Children.Add(topRow);

            // Row 2 (Option A prompt): C:\KEYHUD> LOAD ...    100%
            var promptRow = new Grid { Margin = new Thickness(0, 0, 0, 6) };
            promptRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            promptRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var promptText = new TextBlock
            {
                Text = @"C:\KEYHUD> LOAD AUDIO.DRV",
                FontFamily = cons,
                FontSize = 11.0,
                Foreground = BrushFromHex("#93C5FD"),
                VerticalAlignment = VerticalAlignment.Center
            };
            var pctText = new TextBlock
            {
                Text = "  0%",
                FontFamily = cons,
                FontSize = 11.0,
                FontWeight = FontWeights.Bold,
                Foreground = BrushFromHex("#38BDF8"),
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(promptText, 0);
            Grid.SetColumn(pctText, 1);
            promptRow.Children.Add(promptText);
            promptRow.Children.Add(pctText);
            stage.Children.Add(promptRow);

            // Row 3 (Option D bar, all blue): Boxed crisp 90s DOS repeating-segment blue progress bar
            const int segCount = 26;
            var segGrid = new UniformGrid
            {
                Columns = segCount,
                Rows = 1,
                Height = 14
            };
            var segRects = new Rectangle[segCount];
            var bSegOff = BrushFromHex("#0A162B");
            var bSegBlue = MakeVertGrad("#60A5FA", "#2563EB");
            var bSegBright = MakeVertGrad("#BAE6FD", "#38BDF8");
            for (int i = 0; i < segCount; i++)
            {
                var r = new Rectangle
                {
                    Fill = bSegOff,
                    Margin = new Thickness(1.0, 0, 1.0, 0),
                    RadiusX = 0.8,
                    RadiusY = 0.8
                };
                segRects[i] = r;
                segGrid.Children.Add(r);
            }
            var barFrame = new Border
            {
                BorderBrush = BrushFromHex("#38BDF8", 215),
                BorderThickness = new Thickness(1.2),
                Background = BrushFromHex("#060E1F"),
                Padding = new Thickness(2.5),
                CornerRadius = new CornerRadius(1.5),
                Margin = new Thickness(0, 0, 0, 12),
                Child = segGrid
            };
            stage.Children.Add(barFrame);

            // Row 4 (Option A footer): INITIALIZING...   _
            var footRow = new Grid();
            footRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            footRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var footStatus = new TextBlock
            {
                Text = "INITIALIZING...",
                FontFamily = cons,
                FontSize = 10.0,
                Foreground = BrushFromHex("#60A5FA", 195),
                VerticalAlignment = VerticalAlignment.Center
            };
            var footCursor = new TextBlock
            {
                Text = "_",
                FontFamily = cons,
                FontSize = 11.5,
                FontWeight = FontWeights.Bold,
                Foreground = BrushFromHex("#38BDF8"),
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(footStatus, 0);
            Grid.SetColumn(footCursor, 1);
            footRow.Children.Add(footStatus);
            footRow.Children.Add(footCursor);
            stage.Children.Add(footRow);

            var stageVb = new Viewbox
            {
                Stretch = Stretch.Uniform,
                StretchDirection = StretchDirection.DownOnly,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(20, 14, 20, 14),
                MaxWidth = 380,
                Child = stage
            };
            _bootOverlay.Child = stageVb;
            _shellGrid.Children.Add(_bootOverlay);

            _bootSw = new Stopwatch();
            bool postFxStarted = false;
            _bootTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
            _bootTimer.Tick += (s, e) =>
            {
                double t = _bootSw.Elapsed.TotalSeconds;
                if (Opacity < 1.0) Opacity = Math.Min(1.0, t / 0.22);

                double rawP = Math.Max(0.0, Math.Min(1.0, (t - fillStartSec) / (fillEndSec - fillStartSec)));
                bool isComplete = (t >= fillEndSec);
                // Authentic 90s DOS stepped fill feel
                double steppedP = isComplete ? 1.0 : (Math.Floor(rawP * segCount) / (double)segCount);
                int filledCount = isComplete ? segCount : (int)Math.Floor(rawP * segCount);
                int pctInt = isComplete ? 100 : Math.Min(99, (int)Math.Round(steppedP * 100.0));

                if (isComplete)
                {
                    promptText.Text = @"C:\KEYHUD> LOAD READY.";
                    promptText.Foreground = BrushFromHex("#BAE6FD");
                    pctText.Text = "100%";
                    pctText.Foreground = BrushFromHex("#7DD3FC");
                    footStatus.Text = "LAUNCHING HUD...";
                    footStatus.Foreground = BrushFromHex("#93C5FD");
                }
                else
                {
                    string stepFile = pctInt < 36 ? "AUDIO.DRV" : (pctInt < 72 ? "KEYMAP.BIN" : "SOUNDBOARD.DAT");
                    promptText.Text = @"C:\KEYHUD> LOAD " + stepFile;
                    pctText.Text = string.Format("{0,3}%", pctInt);
                }

                for (int i = 0; i < segCount; i++)
                {
                    if (i < filledCount)
                        segRects[i].Fill = (isComplete || i == filledCount - 1) ? bSegBright : bSegBlue;
                    else
                        segRects[i].Fill = bSegOff;
                }

                footCursor.Opacity = (((int)(t * 3.6) % 2) == 0) ? 1.0 : 0.0;

                if (t >= holdCompleteUntilSec)
                {
                    if (!postFxStarted)
                    {
                        postFxStarted = true;
                        StartPostLoadBackgroundFx();
                    }
                    double xf = Math.Min(1.0, (t - holdCompleteUntilSec) / crossfadeDurSec);
                    double ease = xf * xf * (3.0 - 2.0 * xf);
                    if (_bootOverlay != null) _bootOverlay.Opacity = Math.Max(0.0, 1.0 - ease);
                    _mainHudGrid.Opacity = ease;

                    if (xf >= 1.0)
                    {
                        _bootTimer.Stop();
                        if (_bootOverlay != null)
                        {
                            _shellGrid.Children.Remove(_bootOverlay);
                            _bootOverlay = null;
                        }
                        _mainHudGrid.Opacity = 1.0;
                        _mainHudGrid.IsHitTestVisible = true;
                        _isBooting = false;
                    }
                }
            };

            Loaded += (s, e) =>
            {
                if (_isBooting && _bootSw != null && !_bootSw.IsRunning)
                {
                    _bootSw.Restart();
                    _bootTimer.Start();
                }
            };
        }

        private class ScatterShard
        {
            public Shape Visual;
            public TranslateTransform Move;
            public RotateTransform Spin;
            public double X, Y, Vx, Vy, Angle, VRot, BaseAlpha, FlickerFreq, FlickerPhase;
        }

        private void StartPostLoadBackgroundFx()
        {
            if (_shellGrid == null) return;
            if (_shatterPostLoadFx)
            {
                StartShatterPostLoadBackgroundFx();
                return;
            }

            double hostW = ActualWidth > 100 ? ActualWidth : Width;
            double hostH = ActualHeight > 100 ? ActualHeight : Height;

            var fxHost = new Border
            {
                Margin = new Thickness(-8, -6, -8, -6),
                CornerRadius = new CornerRadius(9),
                ClipToBounds = true,
                IsHitTestVisible = false
            };
            var fxCanvas = new Canvas
            {
                Width = hostW,
                Height = hostH,
                IsHitTestVisible = false,
                Clip = new RectangleGeometry(new Rect(0, 0, hostW, hostH), 9, 9)
            };

            // 1995 Ghost in the Shell retro-leaning optical CRT reflective sweep (Blue edition):
            // Wide, substantial royal-blue / cyber-sky sheen with animated shimmer bands,
            // cobalt echo trail, subtle CRT scanlines, and glowing ice-blue leading beam.
            double barW = Math.Max(195.0, hostW * 0.44);
            double overscanH = hostH + 44.0;

            var shimmerGrad = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0.35),
                EndPoint = new Point(1, 0.65)
            };
            var gs0 = new GradientStop(Color.FromArgb(0, 29, 78, 216), 0.00);    // transparent deep cobalt tail
            var gs1 = new GradientStop(Color.FromArgb(52, 37, 99, 235), 0.28);   // retro royal blue
            var gs2 = new GradientStop(Color.FromArgb(98, 59, 130, 246), 0.56);  // mid shimmer sapphire band
            var gs3 = new GradientStop(Color.FromArgb(138, 56, 189, 248), 0.78); // luminous sky-blue optical core
            var gs4 = new GradientStop(Color.FromArgb(182, 224, 242, 254), 0.93);// bright pale ice-blue specular glint
            var gs5 = new GradientStop(Color.FromArgb(0, 224, 242, 254), 1.00);
            shimmerGrad.GradientStops.Add(gs0);
            shimmerGrad.GradientStops.Add(gs1);
            shimmerGrad.GradientStops.Add(gs2);
            shimmerGrad.GradientStops.Add(gs3);
            shimmerGrad.GradientStops.Add(gs4);
            shimmerGrad.GradientStops.Add(gs5);

            var echoGrad = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0.5),
                EndPoint = new Point(1, 0.5)
            };
            echoGrad.GradientStops.Add(new GradientStop(Color.FromArgb(0, 30, 64, 175), 0.0));
            echoGrad.GradientStops.Add(new GradientStop(Color.FromArgb(58, 59, 130, 246), 0.65));
            echoGrad.GradientStops.Add(new GradientStop(Color.FromArgb(0, 56, 189, 248), 1.0));
            echoGrad.Freeze();

            var leadGrad = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0.5),
                EndPoint = new Point(1, 0.5)
            };
            leadGrad.GradientStops.Add(new GradientStop(Color.FromArgb(24, 56, 189, 248), 0.0));
            leadGrad.GradientStops.Add(new GradientStop(Color.FromArgb(225, 186, 230, 253), 0.55));
            leadGrad.GradientStops.Add(new GradientStop(Color.FromArgb(245, 240, 249, 255), 0.85));
            leadGrad.GradientStops.Add(new GradientStop(Color.FromArgb(0, 240, 249, 255), 1.0));
            leadGrad.Freeze();

            // Subtle retro CRT horizontal phosphor scanlines across the sweep
            var scanGroup = new DrawingGroup();
            scanGroup.Children.Add(new GeometryDrawing(Brushes.Transparent, null, new RectangleGeometry(new Rect(0, 0, 4, 3))));
            scanGroup.Children.Add(new GeometryDrawing(new SolidColorBrush(Color.FromArgb(62, 4, 10, 26)), null, new RectangleGeometry(new Rect(0, 2, 4, 1))));
            var scanBrush = new DrawingBrush(scanGroup)
            {
                TileMode = TileMode.Tile,
                Viewport = new Rect(0, 0, 4, 3),
                ViewportUnits = BrushMappingMode.Absolute
            };
            scanBrush.Freeze();

            var skinnyGrad = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0.5),
                EndPoint = new Point(1, 0.5)
            };
            skinnyGrad.GradientStops.Add(new GradientStop(Color.FromArgb(0, 37, 99, 235), 0.0));
            skinnyGrad.GradientStops.Add(new GradientStop(Color.FromArgb(115, 56, 189, 248), 0.45));
            skinnyGrad.GradientStops.Add(new GradientStop(Color.FromArgb(180, 186, 230, 253), 0.78));
            skinnyGrad.GradientStops.Add(new GradientStop(Color.FromArgb(0, 224, 242, 254), 1.0));
            skinnyGrad.Freeze();

            const double skinnyW = 15.0;
            const double mainOffsetX = 94.0;
            var sweepGroup = new Canvas
            {
                Width = mainOffsetX + barW + 14.0,
                Height = overscanH,
                IsHitTestVisible = false
            };

            // Additional skinny optical satellite band further out to the left
            var skinnyBand = new Rectangle
            {
                Width = skinnyW,
                Height = overscanH,
                Fill = skinnyGrad,
                Effect = new DropShadowEffect { Color = Color.FromRgb(56, 189, 248), BlurRadius = 9, ShadowDepth = 0, Opacity = 0.75 }
            };
            Canvas.SetLeft(skinnyBand, 0);
            var skinnyScan = new Rectangle
            {
                Width = skinnyW,
                Height = overscanH,
                Fill = scanBrush
            };
            Canvas.SetLeft(skinnyScan, 0);

            // Trailing phosphor echo bar (gives classic 90s CRT persistence depth)
            var echoBar = new Rectangle
            {
                Width = barW * 0.42,
                Height = overscanH,
                Fill = echoGrad
            };
            Canvas.SetLeft(echoBar, mainOffsetX - 32.0);

            // Main wide reflective sweep body
            var slideBar = new Rectangle
            {
                Width = barW,
                Height = overscanH,
                Fill = shimmerGrad
            };
            Canvas.SetLeft(slideBar, mainOffsetX);

            // Fine CRT scanlines baked onto the sweep body
            var scanBar = new Rectangle
            {
                Width = barW,
                Height = overscanH,
                Fill = scanBrush
            };
            Canvas.SetLeft(scanBar, mainOffsetX);

            // Crisp luminous optical leading edge beam
            var leadStrip = new Rectangle
            {
                Width = 9.0,
                Height = overscanH,
                Fill = leadGrad,
                Effect = new DropShadowEffect { Color = Color.FromRgb(56, 189, 248), BlurRadius = 15, ShadowDepth = 0, Opacity = 0.90 }
            };
            Canvas.SetLeft(leadStrip, mainOffsetX + barW - 11.0);

            sweepGroup.Children.Add(skinnyBand);
            sweepGroup.Children.Add(skinnyScan);
            sweepGroup.Children.Add(echoBar);
            sweepGroup.Children.Add(slideBar);
            sweepGroup.Children.Add(scanBar);
            sweepGroup.Children.Add(leadStrip);

            double totalBandW = mainOffsetX + barW + 20.0;
            double startX = -(mainOffsetX + barW * 0.82);
            double endX = hostW + 75.0;
            var slideX = new TranslateTransform(startX, -22.0);
            var slant = new SkewTransform(-10.0, 0.0);
            var xfGroup = new TransformGroup();
            xfGroup.Children.Add(slant);
            xfGroup.Children.Add(slideX);
            sweepGroup.RenderTransform = xfGroup;

            fxCanvas.Children.Add(sweepGroup);
            fxHost.Child = fxCanvas;

            // Insert strictly BEHIND _mainHudGrid so the retro optical sweep shimmers cleanly behind the HUD
            _shellGrid.Children.Insert(0, fxHost);

            const double totalDurSec = 2.55;

            var fxSw = Stopwatch.StartNew();
            var fxTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
            fxTimer.Tick += (s, e) =>
            {
                double t = fxSw.Elapsed.TotalSeconds;
                if (t >= totalDurSec)
                {
                    fxTimer.Stop();
                    _shellGrid.Children.Remove(fxHost);
                    return;
                }

                double p = t / totalDurSec;
                double ease = p < 0.5
                    ? 2.0 * p * p
                    : 1.0 - Math.Pow(-2.0 * p + 2.0, 2.0) / 2.0;
                slideX.X = startX + (endX - startX) * ease;

                // Live animated optical shimmer ripple across the bar's internal blue light bands
                double pulse1 = 0.5 + 0.5 * Math.Sin(t * 11.5);
                double pulse2 = 0.5 + 0.5 * Math.Sin(t * 7.8 + 1.4);
                gs2.Offset = 0.50 + 0.09 * pulse1;
                gs3.Offset = 0.74 + 0.06 * pulse2;
                gs2.Color = Color.FromArgb((byte)(82 + (int)(40 * pulse1)), 59, 130, 246);
                gs4.Color = Color.FromArgb((byte)(158 + (int)(68 * pulse2)), 224, 242, 254);
                leadStrip.Opacity = 0.78 + 0.22 * pulse1;
                skinnyBand.Opacity = 0.72 + 0.28 * pulse2;

                double alpha = 1.0;
                if (p < 0.08) alpha = p / 0.08;
                else if (p > 0.80) alpha = Math.Max(0.0, (1.0 - p) / 0.20);
                fxHost.Opacity = alpha;
            };
            fxTimer.Start();
        }

        private void StartShatterPostLoadBackgroundFx()
        {
            if (_shellGrid == null) return;
            double hostW = ActualWidth > 100 ? ActualWidth : Width;
            double hostH = ActualHeight > 100 ? ActualHeight : Height;

            var fxHost = new Border
            {
                Margin = new Thickness(-8, -6, -8, -6),
                CornerRadius = new CornerRadius(9),
                ClipToBounds = true,
                IsHitTestVisible = false
            };
            var fxCanvas = new Canvas
            {
                Width = hostW,
                Height = hostH,
                IsHitTestVisible = false,
                Clip = new RectangleGeometry(new Rect(0, 0, hostW, hostH), 9, 9)
            };
            fxHost.Child = fxCanvas;
            _shellGrid.Children.Insert(0, fxHost);

            double slantRatio = 0.50;
            Func<double, double, Color, Color, Color, Polygon> makeSlantBar = (barW, barH, topC, botC, strokeC) =>
            {
                double dx = barH * slantRatio;
                var pts = new PointCollection
                {
                    new Point(dx, 0),
                    new Point(dx + barW, 0),
                    new Point(barW, barH),
                    new Point(0, barH)
                };
                var fill = new LinearGradientBrush(topC, botC, new Point(0.5, 0), new Point(0.5, 1));
                fill.Freeze();
                var stroke = new SolidColorBrush(strokeC);
                stroke.Freeze();
                return new Polygon
                {
                    Points = pts,
                    Fill = fill,
                    Stroke = stroke,
                    StrokeThickness = 1.4,
                    StrokeLineJoin = PenLineJoin.Round,
                    IsHitTestVisible = false
                };
            };

            double h1 = hostH * 1.06, h2 = hostH * 0.74, h3 = hostH * 0.34;
            double w1 = 56.0, w2 = 40.0, w3 = 34.0;

            var bar1 = makeSlantBar(w1, h1, Color.FromArgb(92, 56, 189, 248), Color.FromArgb(30, 37, 99, 235), Color.FromArgb(195, 125, 211, 252));
            var bar2 = makeSlantBar(w2, h2, Color.FromArgb(88, 129, 140, 248), Color.FromArgb(28, 168, 85, 247), Color.FromArgb(185, 196, 181, 253));
            var bar3 = makeSlantBar(w3, h3, Color.FromArgb(95, 45, 212, 191), Color.FromArgb(30, 14, 165, 233), Color.FromArgb(190, 153, 246, 228));

            var glowFx = new DropShadowEffect { Color = (Color)ColorConverter.ConvertFromString("#38BDF8"), BlurRadius = 16, ShadowDepth = 0, Opacity = 0.55 };
            glowFx.Freeze();
            bar1.Effect = glowFx; bar2.Effect = glowFx; bar3.Effect = glowFx;

            var trioCanvas = new Canvas { Width = hostW, Height = hostH, IsHitTestVisible = false };
            double baseStartX = hostW * 0.08, gap = 11.0;
            double b1X = baseStartX, b1Y = hostH - h1 + 8;
            double b2X = b1X + w1 + gap, b2Y = hostH - h2 + 8;
            double b3X = b2X + w2 + gap, b3Y = hostH - h3 + 8;

            var t1 = new TranslateTransform(0, 0);
            var t2 = new TranslateTransform(0, 0);
            var t3 = new TranslateTransform(0, 0);
            bar1.RenderTransform = t1; bar2.RenderTransform = t2; bar3.RenderTransform = t3;

            Canvas.SetLeft(bar1, b1X); Canvas.SetTop(bar1, b1Y);
            Canvas.SetLeft(bar2, b2X); Canvas.SetTop(bar2, b2Y);
            Canvas.SetLeft(bar3, b3X); Canvas.SetTop(bar3, b3Y);
            trioCanvas.Children.Add(bar1); trioCanvas.Children.Add(bar2); trioCanvas.Children.Add(bar3);
            fxCanvas.Children.Add(trioCanvas);

            var altFill1 = new LinearGradientBrush(Color.FromArgb(105, 45, 212, 191), Color.FromArgb(35, 56, 189, 248), new Point(0.5, 0), new Point(0.5, 1)); altFill1.Freeze();
            var altFill2 = new LinearGradientBrush(Color.FromArgb(105, 56, 189, 248), Color.FromArgb(35, 99, 102, 241), new Point(0.5, 0), new Point(0.5, 1)); altFill2.Freeze();
            var altFill3 = new LinearGradientBrush(Color.FromArgb(105, 168, 85, 247), Color.FromArgb(35, 56, 189, 248), new Point(0.5, 0), new Point(0.5, 1)); altFill3.Freeze();
            Brush origFill1 = bar1.Fill, origFill2 = bar2.Fill, origFill3 = bar3.Fill;

            var shards = new List<ScatterShard>();
            bool scattered = false;
            var rng = new Random();
            var coolPalette = new[] { "#38BDF8", "#60A5FA", "#818CF8", "#A855F7", "#2DD4BF", "#7DD3FC" };

            double sweepDist = hostW * 0.44;
            const double scatterStartSec = 1.92;
            const double totalDurSec = 3.05;

            var fxSw = Stopwatch.StartNew();
            var fxTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
            fxTimer.Tick += (s, e) =>
            {
                double t = fxSw.Elapsed.TotalSeconds;
                if (t >= totalDurSec)
                {
                    fxTimer.Stop();
                    _shellGrid.Children.Remove(fxHost);
                    return;
                }

                if (t < scatterStartSec + 0.22)
                {
                    double p = Math.Min(1.0, t / scatterStartSec);
                    double easeOut = 1.0 - Math.Pow(1.0 - p, 2.2);
                    double shift = easeOut * sweepDist;
                    t1.X = shift; t2.X = shift * 1.04; t3.X = shift * 1.09;

                    double alpha;
                    if (t < 0.10) alpha = t / 0.10;
                    else if (t < 0.17) alpha = 0.28;
                    else if (t < 0.25) alpha = 0.96;
                    else if (t < 0.31) alpha = 0.46;
                    else if (t < scatterStartSec) alpha = 0.78 + 0.22 * Math.Sin(t * 17.0);
                    else alpha = Math.Max(0.0, 1.0 - (t - scatterStartSec) / 0.18);
                    trioCanvas.Opacity = alpha;

                    bar1.Fill = (((int)(t * 9.0) % 5) == 2) ? altFill1 : origFill1;
                    bar2.Fill = (((int)(t * 11.0) % 6) == 3) ? altFill2 : origFill2;
                    bar3.Fill = (((int)(t * 8.0) % 4) == 1) ? altFill3 : origFill3;
                }
                else
                {
                    trioCanvas.Opacity = 0.0;
                }

                if (!scattered && t >= scatterStartSec)
                {
                    scattered = true;
                    double curShift = sweepDist;
                    var barSpecs = new[]
                    {
                        Tuple.Create(b1X + curShift, b1Y, w1, h1, 10),
                        Tuple.Create(b2X + curShift * 1.04, b2Y, w2, h2, 7),
                        Tuple.Create(b3X + curShift * 1.09, b3Y, w3, h3, 5)
                    };
                    foreach (var bs in barSpecs)
                    {
                        for (int k = 0; k < bs.Item5; k++)
                        {
                            double frac = (k + 0.5) / bs.Item5;
                            double sy = bs.Item2 + frac * bs.Item4;
                            double sx = bs.Item1 + (1.0 - frac) * (bs.Item4 * slantRatio) + rng.NextDouble() * bs.Item3;
                            string hex = coolPalette[rng.Next(coolPalette.Length)];
                            var colFill = (Color)ColorConverter.ConvertFromString(hex);
                            var shFill = new SolidColorBrush(Color.FromArgb(145, colFill.R, colFill.G, colFill.B)); shFill.Freeze();
                            var shStroke = new SolidColorBrush(Color.FromArgb(220, colFill.R, colFill.G, colFill.B)); shStroke.Freeze();

                            var poly = new Polygon { Fill = shFill, Stroke = shStroke, StrokeThickness = 1.0, IsHitTestVisible = false };
                            if (k % 2 == 0)
                            {
                                double sz = 11 + rng.NextDouble() * 18;
                                poly.Points = new PointCollection { new Point(sz * 0.55, 0), new Point(sz, sz * 0.9), new Point(0, sz * 0.72) };
                            }
                            else
                            {
                                double sw = 7 + rng.NextDouble() * 11, sh = 24 + rng.NextDouble() * 34, ldx = sh * 0.45;
                                poly.Points = new PointCollection { new Point(ldx, 0), new Point(ldx + sw, 0), new Point(sw, sh), new Point(0, sh) };
                            }
                            var mv = new TranslateTransform(sx, sy);
                            var sp = new RotateTransform(0, 10, 12);
                            var tg = new TransformGroup(); tg.Children.Add(sp); tg.Children.Add(mv);
                            poly.RenderTransform = tg;
                            fxCanvas.Children.Add(poly);

                            double ang = -0.95 + (rng.NextDouble() - 0.35) * 2.4;
                            double spd = 110.0 + rng.NextDouble() * 210.0;
                            shards.Add(new ScatterShard
                            {
                                Visual = poly, Move = mv, Spin = sp, X = sx, Y = sy,
                                Vx = Math.Cos(ang) * spd, Vy = Math.Sin(ang) * spd - 25.0,
                                Angle = 0, VRot = (rng.NextDouble() - 0.5) * 190.0,
                                BaseAlpha = 0.72 + rng.NextDouble() * 0.25,
                                FlickerFreq = 16.0 + rng.NextDouble() * 18.0,
                                FlickerPhase = rng.NextDouble() * 6.28
                            });
                        }
                    }
                }

                if (scattered)
                {
                    double st = t - scatterStartSec;
                    double sp = Math.Min(1.0, st / (totalDurSec - scatterStartSec));
                    double dt = 0.016, drag = 0.95;
                    foreach (var sh in shards)
                    {
                        sh.X += sh.Vx * dt; sh.Y += sh.Vy * dt;
                        sh.Vx *= drag; sh.Vy *= drag;
                        sh.Angle += sh.VRot * dt;
                        sh.Move.X = sh.X; sh.Move.Y = sh.Y; sh.Spin.Angle = sh.Angle;
                        double flicker = 0.65 + 0.35 * Math.Sin(st * sh.FlickerFreq + sh.FlickerPhase);
                        sh.Visual.Opacity = Math.Max(0.0, sh.BaseAlpha * flicker * Math.Pow(1.0 - sp, 1.35));
                    }
                }
            };
            fxTimer.Start();
        }

        private UIElement BuildCuteBadgeVisual()
        {
            var c = new Canvas { Width = 54, Height = 44 };

            // Soft rosy glow behind cute cat badge
            var halo = new Ellipse
            {
                Width = 44, Height = 36,
                Fill = BrushFromHex("#FF85B3", 38),
                Effect = new BlurEffect { Radius = 8 }
            };
            Canvas.SetLeft(halo, 5); Canvas.SetTop(halo, 5);
            c.Children.Add(halo);

            // Soft seamless cute cat head + pointed ears
            var head = new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse("M 20,11 Q 27,9.5 34,11 Q 39,3.5 42,5.5 Q 45,8.2 44,16 C 48.2,20.2 48,31.2 40.5,35.6 C 34,39.4 20,39.4 13.5,35.6 C 6,31.2 5.8,20.2 10,16 Q 9,8.2 12,5.5 Q 15,3.5 20,11 Z"),
                Fill = BrushFromHex("#FFFDFD"),
                Stroke = BrushFromHex("#4A182D"),
                StrokeThickness = 1.45,
                StrokeLineJoin = PenLineJoin.Round
            };
            c.Children.Add(head);

            // Left & right soft rosy blush ovals
            var blushL = new Ellipse { Width = 5.4, Height = 3.0, Fill = BrushFromHex("#FF8FB8", 165) };
            Canvas.SetLeft(blushL, 11.8); Canvas.SetTop(blushL, 28.0);
            c.Children.Add(blushL);
            var blushR = new Ellipse { Width = 5.4, Height = 3.0, Fill = BrushFromHex("#FF8FB8", 165) };
            Canvas.SetLeft(blushR, 36.8); Canvas.SetTop(blushR, 28.0);
            c.Children.Add(blushR);

            // Classic dark vertical oval eyes + tiny white shines
            var eyeL = new Ellipse { Width = 3.1, Height = 4.2, Fill = BrushFromHex("#240E18") };
            Canvas.SetLeft(eyeL, 17.2); Canvas.SetTop(eyeL, 23.0);
            c.Children.Add(eyeL);
            var eyeR = new Ellipse { Width = 3.1, Height = 4.2, Fill = BrushFromHex("#240E18") };
            Canvas.SetLeft(eyeR, 33.7); Canvas.SetTop(eyeR, 23.0);
            c.Children.Add(eyeR);

            var shineL = new Ellipse { Width = 1.0, Height = 1.0, Fill = Brushes.White };
            Canvas.SetLeft(shineL, 18.0); Canvas.SetTop(shineL, 23.8);
            c.Children.Add(shineL);
            var shineR = new Ellipse { Width = 1.0, Height = 1.0, Fill = Brushes.White };
            Canvas.SetLeft(shineR, 34.5); Canvas.SetTop(shineR, 23.8);
            c.Children.Add(shineR);

            // Iconic sunny yellow oval nose
            var nose = new Ellipse
            {
                Width = 4.8, Height = 3.3,
                Fill = BrushFromHex("#FACC15"),
                Stroke = BrushFromHex("#854D0E"),
                StrokeThickness = 0.65
            };
            Canvas.SetLeft(nose, 24.6); Canvas.SetTop(nose, 26.8);
            c.Children.Add(nose);

            // 3 crisp whiskers on each cheek
            Action<double, double, double, double> addWhisker = (x1, y1, x2, y2) =>
            {
                c.Children.Add(new Line
                {
                    X1 = x1, Y1 = y1, X2 = x2, Y2 = y2,
                    Stroke = BrushFromHex("#4A182D"),
                    StrokeThickness = 1.15,
                    StrokeStartLineCap = PenLineCap.Round,
                    StrokeEndLineCap = PenLineCap.Round
                });
            };
            addWhisker(2.5, 22.8, 10.2, 24.2);
            addWhisker(1.8, 27.0, 9.6, 27.2);
            addWhisker(3.2, 31.2, 10.6, 30.0);
            addWhisker(43.8, 24.2, 51.5, 22.8);
            addWhisker(44.4, 27.2, 52.2, 27.0);
            addWhisker(43.4, 30.0, 50.8, 31.2);

            // Bright cherry-red ribbon bow perched tilted on right ear
            var bowGroup = new Canvas { Width = 20, Height = 13 };
            var wingL = new Ellipse { Width = 9.5, Height = 8.4, Fill = BrushFromHex("#FF2357"), Stroke = BrushFromHex("#5C0F24"), StrokeThickness = 1.0 };
            Canvas.SetLeft(wingL, 0.5); Canvas.SetTop(wingL, 2.2);
            bowGroup.Children.Add(wingL);
            var wingR = new Ellipse { Width = 9.5, Height = 8.4, Fill = BrushFromHex("#FF2357"), Stroke = BrushFromHex("#5C0F24"), StrokeThickness = 1.0 };
            Canvas.SetLeft(wingR, 10.0); Canvas.SetTop(wingR, 2.2);
            bowGroup.Children.Add(wingR);
            var foldL = new Ellipse { Width = 3.2, Height = 2.6, Fill = BrushFromHex("#C8103E") };
            Canvas.SetLeft(foldL, 5.4); Canvas.SetTop(foldL, 5.1);
            bowGroup.Children.Add(foldL);
            var foldR = new Ellipse { Width = 3.2, Height = 2.6, Fill = BrushFromHex("#C8103E") };
            Canvas.SetLeft(foldR, 11.4); Canvas.SetTop(foldR, 5.1);
            bowGroup.Children.Add(foldR);
            var knot = new Ellipse { Width = 5.6, Height = 5.6, Fill = BrushFromHex("#FF4070"), Stroke = BrushFromHex("#5C0F24"), StrokeThickness = 1.0 };
            Canvas.SetLeft(knot, 7.2); Canvas.SetTop(knot, 3.6);
            bowGroup.Children.Add(knot);
            bowGroup.RenderTransformOrigin = new Point(0.5, 0.5);
            bowGroup.RenderTransform = new RotateTransform(22);
            Canvas.SetLeft(bowGroup, 29.5); Canvas.SetTop(bowGroup, 4.2);
            c.Children.Add(bowGroup);

            // Cute little white peeking paws resting along the bottom
            var pawL = new Ellipse { Width = 7.4, Height = 4.8, Fill = BrushFromHex("#FFFDFD"), Stroke = BrushFromHex("#4A182D"), StrokeThickness = 1.2 };
            Canvas.SetLeft(pawL, 14.5); Canvas.SetTop(pawL, 36.4);
            c.Children.Add(pawL);
            var pawR = new Ellipse { Width = 7.4, Height = 4.8, Fill = BrushFromHex("#FFFDFD"), Stroke = BrushFromHex("#4A182D"), StrokeThickness = 1.2 };
            Canvas.SetLeft(pawR, 32.1); Canvas.SetTop(pawR, 36.4);
            c.Children.Add(pawR);

            // Tiny decorative pastel heart & sparkle beside cat badge
            var heart = new TextBlock { Text = "♥", FontSize = 7.5, Foreground = BrushFromHex("#FF6FA5", 220) };
            Canvas.SetLeft(heart, 3.0); Canvas.SetTop(heart, 6.0);
            c.Children.Add(heart);
            var spark = new TextBlock { Text = "✦", FontSize = 6.5, Foreground = BrushFromHex("#FDE047", 220) };
            Canvas.SetLeft(spark, 46.0); Canvas.SetTop(spark, 3.0);
            c.Children.Add(spark);

            return new Viewbox
            {
                Width = 46,
                Height = 38,
                Stretch = Stretch.Uniform,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(0, 0, 134, 19),
                IsHitTestVisible = false,
                Visibility = Visibility.Collapsed,
                Child = c
            };
        }

        private UIElement BuildChristmasHollyVisual()
        {
            var c = new Canvas { Width = 44, Height = 30 };

            // Left & right serrated holly leaves
            var leafL = new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse("M 21,16 Q 13,11 5,13 Q 9,17 4,21 Q 11,22 14,25 Q 18,21 21,16 Z"),
                Fill = BrushFromHex("#15803D"),
                Stroke = BrushFromHex("#052E16"),
                StrokeThickness = 1.0
            };
            var leafR = new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse("M 23,16 Q 31,11 39,13 Q 35,17 40,21 Q 33,22 30,25 Q 26,21 23,16 Z"),
                Fill = BrushFromHex("#16A34A"),
                Stroke = BrushFromHex("#052E16"),
                StrokeThickness = 1.0
            };
            c.Children.Add(leafL);
            c.Children.Add(leafR);

            // Three glossy crimson berries with tiny white shines
            Action<double, double> addBerry = (bx, by) =>
            {
                var b = new Ellipse { Width = 6.2, Height = 6.2, Fill = BrushFromHex("#EF4444"), Stroke = BrushFromHex("#7F1D1D"), StrokeThickness = 0.85 };
                Canvas.SetLeft(b, bx); Canvas.SetTop(b, by);
                c.Children.Add(b);
                var sh = new Ellipse { Width = 1.7, Height = 1.7, Fill = BrushFromHex("#FFFFFF", 220) };
                Canvas.SetLeft(sh, bx + 1.3); Canvas.SetTop(sh, by + 1.2);
                c.Children.Add(sh);
            };
            addBerry(16.5, 13.8);
            addBerry(21.4, 13.8);
            addBerry(19.0, 9.8);

            // Tiny golden star twinkle above holly
            var star = new TextBlock { Text = "✦", FontSize = 7.5, Foreground = BrushFromHex("#FDE047", 230) };
            Canvas.SetLeft(star, 28.5); Canvas.SetTop(star, 2.0);
            c.Children.Add(star);

            return new Viewbox
            {
                Width = 36,
                Height = 25,
                Stretch = Stretch.Uniform,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(0, 0, 138, 21),
                IsHitTestVisible = false,
                Visibility = Visibility.Collapsed,
                Child = c
            };
        }

        private void RebuildChristmasLights()
        {
            if (_christmasFxCanvas == null) return;
            foreach (var b in _fairyBulbs) _christmasFxCanvas.Children.Remove(b);
            foreach (var h in _fairyHalos) _christmasFxCanvas.Children.Remove(h);
            _fairyBulbs.Clear();
            _fairyHalos.Clear();
            for (int i = _christmasFxCanvas.Children.Count - 1; i >= 0; i--)
            {
                if (_christmasFxCanvas.Children[i] is Polyline)
                    _christmasFxCanvas.Children.RemoveAt(i);
            }

            double w = ActualWidth > 80 ? ActualWidth : Width;
            if (w <= 40) return;

            var wire = new Polyline
            {
                Stroke = BrushFromHex("#14532D", 155),
                StrokeThickness = 0.9
            };
            int steps = 40;
            for (int i = 0; i <= steps; i++)
            {
                double x = 10 + (w - 20) * (i / (double)steps);
                double sag = Math.Abs(Math.Sin(i * Math.PI / 5.0)) * 3.0;
                wire.Points.Add(new Point(x, 1.5 + sag));
            }
            _christmasFxCanvas.Children.Add(wire);

            string[] colors = { "#EF4444", "#22C55E", "#FACC15", "#38BDF8" };
            int idx = 0;
            for (double x = 18; x < w - 18; x += 34)
            {
                string hex = colors[idx % colors.Length];
                double y = 3.2 + Math.Abs(Math.Sin((x / w) * Math.PI * 8.0)) * 2.4;

                var halo = new Ellipse
                {
                    Width = 10, Height = 10,
                    Fill = BrushFromHex(hex, 85),
                    Effect = new BlurEffect { Radius = 4 }
                };
                Canvas.SetLeft(halo, x - 5);
                Canvas.SetTop(halo, y - 3.5);
                _christmasFxCanvas.Children.Add(halo);
                _fairyHalos.Add(halo);

                var bulb = new Ellipse
                {
                    Width = 4.0, Height = 5.0,
                    Fill = BrushFromHex(hex, 235)
                };
                Canvas.SetLeft(bulb, x - 2.0);
                Canvas.SetTop(bulb, y - 1.0);
                _christmasFxCanvas.Children.Add(bulb);
                _fairyBulbs.Add(bulb);
                idx++;
            }
        }

        private void EnsureChristmasSnowInitialized()
        {
            if (_snowParticles.Count > 0 || _christmasFxCanvas == null) return;
            double w = ActualWidth > 80 ? ActualWidth : Width;
            double h = ActualHeight > 80 ? ActualHeight : Height;

            for (int i = 0; i < 24; i++)
            {
                UIElement vis;
                if (i % 4 == 0)
                {
                    vis = new TextBlock
                    {
                        Text = (i % 8 == 0) ? "❄" : "✦",
                        FontSize = 6.5 + _rng.NextDouble() * 2.5,
                        Foreground = BrushFromHex("#F0FDF4", (byte)(95 + _rng.Next(85))),
                        IsHitTestVisible = false
                    };
                }
                else
                {
                    double sz = 1.8 + _rng.NextDouble() * 2.0;
                    vis = new Ellipse
                    {
                        Width = sz,
                        Height = sz,
                        Fill = BrushFromHex("#FFFFFF", (byte)(85 + _rng.Next(105))),
                        IsHitTestVisible = false
                    };
                }
                double sx = _rng.NextDouble() * w;
                double sy = _rng.NextDouble() * h;
                Canvas.SetLeft(vis, sx);
                Canvas.SetTop(vis, sy);
                _christmasFxCanvas.Children.Add(vis);

                _snowParticles.Add(new SnowParticle
                {
                    Visual = vis,
                    X = sx,
                    Y = sy,
                    SpeedY = 0.38 + _rng.NextDouble() * 0.65,
                    DriftAmp = 0.22 + _rng.NextDouble() * 0.45,
                    Phase = _rng.NextDouble() * Math.PI * 2.0
                });
            }
        }

        private void UpdateSpecialThemeEffects()
        {
            bool isCute = _theme != null && string.Equals(_theme.Id, "cute", StringComparison.OrdinalIgnoreCase);
            bool isXmas = _theme != null && string.Equals(_theme.Id, "christmas", StringComparison.OrdinalIgnoreCase);

            if (_cuteThemeBadge != null)
                _cuteThemeBadge.Visibility = isCute ? Visibility.Visible : Visibility.Collapsed;
            if (_christmasHollyBadge != null)
                _christmasHollyBadge.Visibility = isXmas ? Visibility.Visible : Visibility.Collapsed;

            if (_christmasFxCanvas != null)
                _christmasFxCanvas.Visibility = isXmas ? Visibility.Visible : Visibility.Collapsed;

            if (isXmas)
            {
                EnsureChristmasSnowInitialized();
                RebuildChristmasLights();
                if (_christmasTimer == null)
                {
                    _christmasTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(50) };
                    _christmasTimer.Tick += (s, e) => TickChristmasEffects();
                }
                if (!_christmasTimer.IsEnabled) _christmasTimer.Start();
            }
            else if (_christmasTimer != null && _christmasTimer.IsEnabled)
            {
                _christmasTimer.Stop();
            }
        }

        private void TickChristmasEffects()
        {
            if (_christmasFxCanvas == null || _christmasFxCanvas.Visibility != Visibility.Visible) return;
            _fxTick += 0.08;
            double w = ActualWidth > 80 ? ActualWidth : Width;
            double h = ActualHeight > 80 ? ActualHeight : Height;

            foreach (var p in _snowParticles)
            {
                p.Y += p.SpeedY;
                p.X += Math.Sin(_fxTick * 0.7 + p.Phase) * p.DriftAmp;
                if (p.Y > h + 6)
                {
                    p.Y = -6;
                    p.X = _rng.NextDouble() * w;
                }
                if (p.X < -6) p.X = w + 4;
                else if (p.X > w + 6) p.X = -4;
                Canvas.SetLeft(p.Visual, p.X);
                Canvas.SetTop(p.Visual, p.Y);
            }

            // Gentle alternating holiday bulb twinkle
            for (int i = 0; i < _fairyBulbs.Count; i++)
            {
                double wave = 0.5 + 0.5 * Math.Sin(_fxTick * 1.15 + i * 1.45);
                _fairyBulbs[i].Opacity = 0.45 + wave * 0.55;
                if (i < _fairyHalos.Count) _fairyHalos[i].Opacity = 0.18 + wave * 0.75;
            }
        }

        private void ApplySyncButtonVisual()
        {
            if (_syncBtn != null && _syncIcon != null)
            {
                byte a = (byte)Math.Min(245, Math.Round((_bgAlpha + (_syncHover ? 0.36 : 0.22)) * 255));
                _syncBtn.Background = new SolidColorBrush(Color.FromArgb(a, 59, 7, 100));
                _syncBtn.BorderBrush = _syncHover ? BrushFromHex("#E9D5FF", 250) : BrushFromHex("#A855F7", 230);
                _syncIcon.Fill = _syncHover ? BrushFromHex("#F3E8FF") : BrushFromHex("#D8B4FE");
            }
            if (_traySideBtn != null && _traySideIcon != null)
            {
                byte a2 = (byte)Math.Min(230, Math.Round((_bgAlpha + (_traySideHover ? 0.28 : 0.14)) * 255));
                _traySideBtn.Background = new SolidColorBrush(Color.FromArgb(a2, 32, 6, 56));
                _traySideBtn.BorderBrush = _traySideHover ? BrushFromHex("#9333EA", 215) : BrushFromHex("#581C87", 140);
                _traySideIcon.Fill = _traySideHover ? BrushFromHex("#C084FC") : BrushFromHex("#7E22CE", 195);
                _traySideBtn.Opacity = _traySideHover ? 0.95 : 0.56;
            }
        }

        private void OpenSideTrayMenu()
        {
            var cm = new ContextMenu { PlacementTarget = _traySideBtn, Placement = PlacementMode.Left };

            Action<string, Action> addItem = (hdr, act) =>
            {
                var mi = new MenuItem { Header = hdr };
                mi.Click += (s, e) => act();
                cm.Items.Add(mi);
            };

            addItem(T("Audio Settings (Headphones & Virtual Mic)...", "音频与虚拟麦克风设置..."), ShowAudioSettingsPopup);
            addItem(T("Import from Soundux", "从 Soundux 导入"), () => RunExternalImport(() => SoundboardLibrary.ImportFromSounduxAuto(_board), true));
            cm.Items.Add(new Separator());
            addItem(T("Restore from Backup (.zip)...", "从备份恢复 (.zip)..."), RestoreProfileFromBackup);
            addItem(T("Backup Profile (.zip)...", "备份所有配置 (.zip)..."), RunProfileBackup);
            cm.Items.Add(new Separator());
            addItem(T("Reset Position (Center Screen)", "重置窗口位置（居中）"), CenterWindowOnScreen);
            addItem(T("Open Custom Icons Folder", "打开自定义图标文件夹"), () => { try { Directory.CreateDirectory(_customIconsDir); Process.Start("explorer.exe", "\"" + _customIconsDir + "\""); } catch { } });
            addItem(T("Assign Extra Import Folder...", "指定额外导入文件夹..."), PickExtraImportFolder);
            addItem(_autoStartEnabled ? T("Start with Windows: ON", "开机自启动：已开启") : T("Start with Windows: OFF", "开机自启动：已关闭"), () => SetAutoStart(!_autoStartEnabled));
            addItem(_isGhostLocked ? T("Unlock Ghost Mode (Ctrl+Alt+L)", "解除幽灵锁定 (Ctrl+Alt+L)") : T("Enable Ghost Lock (Ctrl+Alt+L)", "开启幽灵穿透锁定 (Ctrl+Alt+L)"), () => SetGhostLocked(!_isGhostLocked));
            cm.Items.Add(new Separator());
            addItem(T("Show / Hide HUD (Ctrl+Alt+H)", "显示 / 隐藏 HUD (Ctrl+Alt+H)"), ToggleVisibility);
            addItem(T("ReadMe.MD Guide", "使用说明 (说明.MD)"), ShowReadMePopup);
            addItem(T("Exit", "退出 Key HUD"), () => Close());

            cm.IsOpen = true;
        }

        private void CenterWindowOnScreen()
        {
            var wa = SystemParameters.WorkArea;
            Left = wa.Left + Math.Max(0, (wa.Width - Width) / 2.0);
            Top = wa.Top + Math.Max(0, (wa.Height - Height) / 2.0);
            Show();
            WindowState = WindowState.Normal;
            Activate();
            SaveUiState();
            ShowHeaderStatus(T("Centered", "已居中"), "#38BDF8", 2000);
        }

        private Button MakeHeaderButton(string glyph, string tooltip, Action onClick)
        {
            var btn = new Button
            {
                Content = glyph,
                ToolTip = tooltip,
                Width = 19,
                Height = 18,
                Margin = new Thickness(2, 0, 0, 0),
                Padding = new Thickness(0),
                Background = BrushFromHex("#1E293B", 155),
                Foreground = BrushFromHex("#CBD5E1"),
                BorderBrush = BrushFromHex("#475569", 100),
                BorderThickness = new Thickness(1),
                FontSize = 10,
                Cursor = Cursors.Hand
            };
            btn.Click += (s, e) => onClick();
            return btn;
        }

        // Motorola-inspired chunky, blocky, high-legibility full compact keypad (+ secret Motorola Talkabout T900 pager legacy mode)
        private void BuildSquareMiniKeyboard()
        {
            _keyboardCanvas.Children.Clear();
            _kbKeys.Clear();

            bool retroSkin = _legacyKeyboard || _dosKeyboard;
            double u = 18.0;
            double gap = _legacyKeyboard ? 1.9 : (_dosKeyboard ? 1.7 : 1.5);
            double rowGap = _legacyKeyboard ? 2.1 : (_dosKeyboard ? 2.0 : 1.85);
            double[] rowH = new double[] { 20.8, 24.3, 24.3, 24.3, 24.3, 24.3 };
            var legacyModVks = new HashSet<int>(new[] {
                27, 9, 20, 160, 161, 162, 163, 91, 164, 165, -1, 8, 13,
                44, 45, 46, 33, 34, 36, 35, 37, 38, 39, 40
            });
            FontFamily activeKbFont = retroSkin
                ? (_chineseMode ? new FontFamily("Microsoft YaHei UI, Consolas") : new FontFamily("Consolas"))
                : _kbFont;

            var rows = new Tuple<int, string, double>[][]
            {
                new[] {
                    Tuple.Create(27,T("ESC","退出"),0.90625), Tuple.Create(112,"F1",0.90625), Tuple.Create(113,"F2",0.90625), Tuple.Create(114,"F3",0.90625),
                    Tuple.Create(115,"F4",0.90625), Tuple.Create(116,"F5",0.90625), Tuple.Create(117,"F6",0.90625), Tuple.Create(118,"F7",0.90625),
                    Tuple.Create(119,"F8",0.90625), Tuple.Create(120,"F9",0.90625), Tuple.Create(121,"F10",0.90625), Tuple.Create(122,"F11",0.90625),
                    Tuple.Create(123,"F12",0.90625), Tuple.Create(44,T("PRT","截屏"),0.90625), Tuple.Create(45,T("INS","插入"),0.90625), Tuple.Create(46,T("DEL","删除"),0.90625)
                },
                new[] {
                    Tuple.Create(192,"~",0.92), Tuple.Create(49,"1",0.92), Tuple.Create(50,"2",0.92), Tuple.Create(51,"3",0.92),
                    Tuple.Create(52,"4",0.92),  Tuple.Create(53,"5",0.92), Tuple.Create(54,"6",0.92), Tuple.Create(55,"7",0.92),
                    Tuple.Create(56,"8",0.92),  Tuple.Create(57,"9",0.92), Tuple.Create(48,"0",0.92), Tuple.Create(189,"-",0.92),
                    Tuple.Create(187,"=",0.92), Tuple.Create(8,T("⌫","退格"),1.54),  Tuple.Create(33,T("PU","上页"),1.00)
                },
                new[] {
                    Tuple.Create(9,T("TAB","制表"),1.25), Tuple.Create(81,"Q",0.95), Tuple.Create(87,"W",0.95), Tuple.Create(69,"E",0.95),
                    Tuple.Create(82,"R",0.95),  Tuple.Create(84,"T",0.95), Tuple.Create(89,"Y",0.95), Tuple.Create(85,"U",0.95),
                    Tuple.Create(73,"I",0.95),  Tuple.Create(79,"O",0.95), Tuple.Create(80,"P",0.95), Tuple.Create(219,"[",0.95),
                    Tuple.Create(221,"]",0.95), Tuple.Create(220,"\\",0.90), Tuple.Create(34,T("PD","下页"),0.95)
                },
                new[] {
                    Tuple.Create(20,T("CAP","大写"),1.45), Tuple.Create(65,"A",0.97), Tuple.Create(83,"S",0.97), Tuple.Create(68,"D",0.97),
                    Tuple.Create(70,"F",0.97),   Tuple.Create(71,"G",0.97), Tuple.Create(72,"H",0.97), Tuple.Create(74,"J",0.97),
                    Tuple.Create(75,"K",0.97),   Tuple.Create(76,"L",0.97), Tuple.Create(186,";",0.97), Tuple.Create(222,"'",0.97),
                    Tuple.Create(13,T("↵","回车"),1.43),   Tuple.Create(36,T("HM","行首"),0.95)
                },
                new[] {
                    Tuple.Create(160,T("SHF","换挡"),1.75), Tuple.Create(90,"Z",0.97), Tuple.Create(88,"X",0.97), Tuple.Create(67,"C",0.97),
                    Tuple.Create(86,"V",0.97),    Tuple.Create(66,"B",0.97), Tuple.Create(78,"N",0.97), Tuple.Create(77,"M",0.97),
                    Tuple.Create(188,",",0.97),   Tuple.Create(190,".",0.97), Tuple.Create(191,"/",0.97), Tuple.Create(161,"SHF",1.15),
                    Tuple.Create(38,"↑",0.95),    Tuple.Create(35,T("EN","行尾"),0.95)
                },
                new[] {
                    Tuple.Create(162,T("CTL","CTL"),1.15), Tuple.Create(91,"WIN",1.05), Tuple.Create(164,"ALT",1.05), Tuple.Create(32,T("SPACE","空格"),5.45),
                    Tuple.Create(165,"ALT",0.95), Tuple.Create(-1,"FN",0.95),  Tuple.Create(163,T("CTL","CTL"),1.05),
                    Tuple.Create(37,"←",0.95),    Tuple.Create(40,"↓",0.95),   Tuple.Create(39,"→",0.95)
                }
            };

            double y = 0;
            if (_legacyKeyboard || _dosKeyboard)
            {
                // Classic header strip: Motorola Talkabout T900 olive LCD OR 90s IBM-PC / DOS recessed badge bar!
                var hdrBar = new Border
                {
                    Width = 14.5 * u - gap,
                    Height = 7.4,
                    Background = _dosKeyboard ? BrushFromHex("#24221F", 248) : BrushFromHex("#84A36E", 240),
                    BorderBrush = _dosKeyboard ? BrushFromHex("#7A7366", 190) : BrushFromHex("#58704B", 160),
                    BorderThickness = new Thickness(0, 0, 0, 0.7),
                    CornerRadius = new CornerRadius(_dosKeyboard ? 1.2 : 2.0)
                };
                var hdrGrid = new Grid();
                hdrGrid.Children.Add(new TextBlock
                {
                    Text = _dosKeyboard ? "IBM-PC / DOS 94" : "MOTO T900",
                    FontFamily = activeKbFont,
                    FontSize = 5.1,
                    FontWeight = FontWeights.Bold,
                    Foreground = _dosKeyboard ? BrushFromHex("#F59E0B", 245) : BrushFromHex("#131D11", 245),
                    VerticalAlignment = VerticalAlignment.Center,
                    HorizontalAlignment = HorizontalAlignment.Left,
                    Margin = new Thickness(3, 0, 0, 0)
                });
                hdrGrid.Children.Add(new TextBlock
                {
                    Text = _dosKeyboard ? T("101-KEY", "中文 DOS") : T("2-WAY", "中文双向"),
                    FontFamily = activeKbFont,
                    FontSize = 4.9,
                    FontWeight = FontWeights.Bold,
                    Foreground = _dosKeyboard ? BrushFromHex("#4ADE80", 220) : BrushFromHex("#131D11", 185),
                    VerticalAlignment = VerticalAlignment.Center,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    Margin = new Thickness(0, 0, 3, 0)
                });
                hdrBar.Child = hdrGrid;
                Canvas.SetLeft(hdrBar, 0);
                Canvas.SetTop(hdrBar, 0);
                _keyboardCanvas.Children.Add(hdrBar);

                y = 9.0;
            }

            for (int r = 0; r < rows.Length; r++)
            {
                double x = 0;
                double h = retroSkin ? (rowH[r] * 0.935) : rowH[r];
                foreach (var k in rows[r])
                {
                    int vk = k.Item1;
                    string lbl = k.Item2;
                    double wUnits = k.Item3;
                    double w = wUnits * u - gap;

                    double baseFz;
                    if (ContainsCjk(lbl))
                        baseFz = Math.Min(9.2, Math.Max(5.6, (w - 2.4) / Math.Max(1, lbl.Length)));
                    else
                    {
                        double rawFz = (lbl.Length >= 4 ? 8.2 : (lbl.Length == 3 ? 7.1 : (lbl.Length == 2 ? 8.8 : 12.6))) * (retroSkin ? 0.97 : 1.04);
                        baseFz = lbl.Length >= 4 ? Math.Min(rawFz, Math.Max(5.1, (w - 2.2) / (lbl.Length * 0.62))) : rawFz;
                    }
                    var tb = new TextBlock
                    {
                        Text = lbl,
                        FontFamily = activeKbFont,
                        FontWeight = FontWeights.Bold,
                        FontSize = baseFz,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center
                    };
                    var dot = new Ellipse
                    {
                        Width = 3.0,
                        Height = 3.0,
                        Fill = Brushes.Transparent,
                        HorizontalAlignment = HorizontalAlignment.Right,
                        VerticalAlignment = VerticalAlignment.Top,
                        Margin = new Thickness(0, 1.2, 1.2, 0)
                    };
                    var g = new Grid();
                    g.Children.Add(tb);
                    g.Children.Add(dot);

                    var border = new Border
                    {
                        Width = w,
                        Height = h,
                        CornerRadius = new CornerRadius(_legacyKeyboard ? 3.8 : (_dosKeyboard ? 1.8 : 1.6)),
                        BorderThickness = new Thickness(1),
                        Child = g
                    };

                    Canvas.SetLeft(border, x);
                    Canvas.SetTop(border, y);
                    _keyboardCanvas.Children.Add(border);

                    if (!_kbKeys.ContainsKey(vk))
                    {
                        _kbKeys[vk] = new KeyboardKeyVisual
                        {
                            Vk = vk,
                            Label = lbl,
                            BaseFontSize = baseFz,
                            IsModifier = legacyModVks.Contains(vk),
                            Border = border,
                            Text = tb,
                            BindDot = dot
                        };
                    }
                    x += wUnits * u;
                }
                y += h + rowGap;
            }

            _keyboardCanvas.Width = 14.5 * u - gap;
            _keyboardCanvas.Height = y - rowGap;
            BuildSeparateNumpad();
        }

        private void BuildSeparateNumpad()
        {
            if (_numpadCanvas == null) return;
            _numpadCanvas.Children.Clear();
            _numpadKeys.Clear();
            _numLockLed = null;

            bool retroSkin = _legacyKeyboard || _dosKeyboard;
            double totalH = (_keyboardCanvas != null && _keyboardCanvas.Height > 10.0) ? _keyboardCanvas.Height : 151.55;
            double gap = _legacyKeyboard ? 1.9 : (_dosKeyboard ? 1.7 : 1.5);
            double rowGap = _legacyKeyboard ? 2.1 : (_dosKeyboard ? 2.0 : 1.85);
            double colW = 19.2;
            double totalW = 4.0 * colW - gap;
            var modVks = new HashSet<int>(new[] { 144, 111, 106, 109, 107, 13 });

            FontFamily activeKbFont = retroSkin
                ? (_chineseMode ? new FontFamily("Microsoft YaHei UI, Consolas") : new FontFamily("Consolas"))
                : _kbFont;

            double startY = 0.0;
            if (retroSkin)
            {
                var hdrBar = new Border
                {
                    Width = totalW,
                    Height = 7.4,
                    Background = _dosKeyboard ? BrushFromHex("#24221F", 248) : BrushFromHex("#84A36E", 240),
                    BorderBrush = _dosKeyboard ? BrushFromHex("#7A7366", 190) : BrushFromHex("#58704B", 160),
                    BorderThickness = new Thickness(0, 0, 0, 0.7),
                    CornerRadius = new CornerRadius(_dosKeyboard ? 1.2 : 2.0)
                };
                hdrBar.Child = new TextBlock
                {
                    Text = _dosKeyboard ? "NUM-LOCK" : "NUM",
                    FontFamily = activeKbFont,
                    FontSize = 4.9,
                    FontWeight = FontWeights.Bold,
                    Foreground = _dosKeyboard ? BrushFromHex("#4ADE80", 230) : BrushFromHex("#131D11", 230),
                    VerticalAlignment = VerticalAlignment.Center,
                    HorizontalAlignment = HorizontalAlignment.Center
                };
                Canvas.SetLeft(hdrBar, 0);
                Canvas.SetTop(hdrBar, 0);
                _numpadCanvas.Children.Add(hdrBar);
                startY = 9.0;
            }

            double rowH = (totalH - startY - 4.0 * rowGap) / 5.0;

            // (vk, label, col, row, colSpan, rowSpan)
            var keys = new Tuple<int, string, int, int, int, int>[]
            {
                Tuple.Create(144, "NUM", 0, 0, 1, 1),
                Tuple.Create(111, "/",   1, 0, 1, 1),
                Tuple.Create(106, "*",   2, 0, 1, 1),
                Tuple.Create(109, "-",   3, 0, 1, 1),

                Tuple.Create(103, "7",   0, 1, 1, 1),
                Tuple.Create(104, "8",   1, 1, 1, 1),
                Tuple.Create(105, "9",   2, 1, 1, 1),
                Tuple.Create(107, "+",   3, 1, 1, 2),

                Tuple.Create(100, "4",   0, 2, 1, 1),
                Tuple.Create(101, "5",   1, 2, 1, 1),
                Tuple.Create(102, "6",   2, 2, 1, 1),

                Tuple.Create(97,  "1",   0, 3, 1, 1),
                Tuple.Create(98,  "2",   1, 3, 1, 1),
                Tuple.Create(99,  "3",   2, 3, 1, 1),
                Tuple.Create(13,  "↵",   3, 3, 1, 2),

                Tuple.Create(96,  "0",   0, 4, 2, 1),
                Tuple.Create(110, ".", 2, 4, 1, 1)
            };

            foreach (var k in keys)
            {
                int vk = k.Item1;
                string lbl = k.Item2;
                int c = k.Item3;
                int r = k.Item4;
                int cs = k.Item5;
                int rs = k.Item6;

                double x = c * colW;
                double y = startY + r * (rowH + rowGap);
                double w = cs * colW - gap;
                double h = rs * rowH + (rs - 1) * rowGap;

                double baseFz = (lbl.Length >= 3 ? 6.6 : 12.0) * (retroSkin ? 0.96 : 1.02);
                var tb = new TextBlock
                {
                    Text = lbl,
                    FontFamily = activeKbFont,
                    FontWeight = FontWeights.Bold,
                    FontSize = baseFz,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };
                var dot = new Ellipse
                {
                    Width = 3.0,
                    Height = 3.0,
                    Fill = Brushes.Transparent,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    VerticalAlignment = VerticalAlignment.Top,
                    Margin = new Thickness(0, 1.4, 1.4, 0)
                };

                var g = new Grid();
                g.Children.Add(tb);
                g.Children.Add(dot);

                if (vk == 144)
                {
                    _numLockLed = new Ellipse
                    {
                        Width = 3.6,
                        Height = 3.6,
                        Fill = Brushes.Transparent,
                        HorizontalAlignment = HorizontalAlignment.Right,
                        VerticalAlignment = VerticalAlignment.Top,
                        Margin = new Thickness(0, 1.8, 1.8, 0)
                    };
                    g.Children.Add(_numLockLed);
                    tb.Margin = new Thickness(0, 2.0, 0, 0);
                }

                var border = new Border
                {
                    Width = w,
                    Height = h,
                    CornerRadius = new CornerRadius(_legacyKeyboard ? 3.8 : (_dosKeyboard ? 1.8 : 1.6)),
                    BorderThickness = new Thickness(1),
                    Child = g
                };

                if (vk == 144)
                {
                    border.Cursor = Cursors.Hand;
                    border.ToolTip = T("Click to toggle Num Lock", "点击切换 Num Lock");
                    border.MouseLeftButtonDown += (s, e) =>
                    {
                        e.Handled = true;
                        ToggleSystemNumLock();
                    };
                }

                Canvas.SetLeft(border, x);
                Canvas.SetTop(border, y);
                _numpadCanvas.Children.Add(border);

                if (!_numpadKeys.ContainsKey(vk))
                {
                    _numpadKeys[vk] = new KeyboardKeyVisual
                    {
                        Vk = vk,
                        Label = lbl,
                        BaseFontSize = baseFz,
                        IsModifier = modVks.Contains(vk),
                        Border = border,
                        Text = tb,
                        BindDot = dot
                    };
                }
            }

            _numpadCanvas.Width = totalW;
            _numpadCanvas.Height = totalH;
            if (_numpadContainer != null)
                _numpadContainer.Visibility = (_showKeyboard && _showNumpad) ? Visibility.Visible : Visibility.Collapsed;
        }

        private void SelectTheme(string themeId)
        {
            var found = _themes.FirstOrDefault(t => t.Id == themeId);
            if (found == null) return;
            _theme = found;
            ApplyTheme();
            SaveUiState();
        }

        private bool IsOpaqueTheme()
        {
            return _theme != null && string.Equals(_theme.Id, "slickblack", StringComparison.OrdinalIgnoreCase);
        }

        private void StartAlphaSpringBack()
        {
            if (_alphaSlider == null) return;
            if (Math.Abs(_alphaSlider.Value - _bgAlpha) < 0.002)
            {
                _isSpringingAlpha = false;
                return;
            }
            if (_alphaSpringTimer == null)
            {
                _alphaSpringTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(15) };
                _alphaSpringTimer.Tick += (s, e) =>
                {
                    if (!IsOpaqueTheme() || Mouse.LeftButton == MouseButtonState.Pressed)
                    {
                        _alphaSpringTimer.Stop();
                        _isSpringingAlpha = false;
                        return;
                    }
                    double cur = _alphaSlider.Value;
                    double diff = _bgAlpha - cur;
                    if (Math.Abs(diff) < 0.005)
                    {
                        _isSpringingAlpha = true;
                        _alphaSlider.Value = _bgAlpha;
                        _isSpringingAlpha = false;
                        _alphaSpringTimer.Stop();
                    }
                    else
                    {
                        _isSpringingAlpha = true;
                        _alphaSlider.Value = cur + diff * 0.30;
                        _isSpringingAlpha = false;
                    }
                };
            }
            _alphaSpringTimer.Start();
        }

        private void ApplyBackgroundAlphaOnly()
        {
            bool opaque = IsOpaqueTheme();
            byte frameA = opaque ? (byte)255 : (byte)Math.Round(_bgAlpha * 255);
            byte kbA = opaque ? (byte)255 : (byte)Math.Min(245, Math.Round((_bgAlpha + 0.14) * 255));
            Color effFrameRgb = GetEffectiveFrameRgb();
            _rootBorder.Background = new SolidColorBrush(Color.FromArgb(frameA, effFrameRgb.R, effFrameRgb.G, effFrameRgb.B));
            if (_legacyKeyboard)
            {
                byte legA = opaque ? (byte)255 : (byte)Math.Min(248, Math.Round((_bgAlpha + 0.30) * 255));
                _keyboardContainer.Background = new SolidColorBrush(Color.FromArgb(legA, 28, 34, 27));
                _keyboardContainer.CornerRadius = new CornerRadius(7.5);
                _keyboardContainer.BorderThickness = new Thickness(1.5);
                if (_numpadContainer != null)
                {
                    _numpadContainer.Background = new SolidColorBrush(Color.FromArgb(legA, 28, 34, 27));
                    _numpadContainer.CornerRadius = new CornerRadius(7.5);
                    _numpadContainer.BorderThickness = new Thickness(1.5);
                }
            }
            else if (_dosKeyboard)
            {
                byte dosA = opaque ? (byte)255 : (byte)Math.Min(250, Math.Round((_bgAlpha + 0.32) * 255));
                var dosBg = new SolidColorBrush(Color.FromArgb(dosA, 206, 199, 184));
                dosBg.Freeze();
                _keyboardContainer.Background = dosBg;
                _keyboardContainer.CornerRadius = new CornerRadius(3.2);
                _keyboardContainer.BorderThickness = new Thickness(1.6);
                if (_numpadContainer != null)
                {
                    _numpadContainer.Background = dosBg;
                    _numpadContainer.CornerRadius = new CornerRadius(3.2);
                    _numpadContainer.BorderThickness = new Thickness(1.6);
                }
            }
            else
            {
                _keyboardContainer.Background = new SolidColorBrush(Color.FromArgb(kbA, _theme.KbRgb.R, _theme.KbRgb.G, _theme.KbRgb.B));
                _keyboardContainer.CornerRadius = new CornerRadius(6.0);
                _keyboardContainer.BorderThickness = new Thickness(1.3);
                if (_numpadContainer != null)
                {
                    _numpadContainer.Background = new SolidColorBrush(Color.FromArgb(kbA, _theme.KbRgb.R, _theme.KbRgb.G, _theme.KbRgb.B));
                    _numpadContainer.CornerRadius = new CornerRadius(6.0);
                    _numpadContainer.BorderThickness = new Thickness(1.3);
                }
            }
            byte pillA = opaque ? (byte)255 : (byte)Math.Min(235, frameA + 25);
            _clockPill.Background = new SolidColorBrush(Color.FromArgb(pillA, _theme.KbRgb.R, _theme.KbRgb.G, _theme.KbRgb.B));
            if (_clickTogglePill != null) _clickTogglePill.Background = new SolidColorBrush(Color.FromArgb(pillA, _theme.KbRgb.R, _theme.KbRgb.G, _theme.KbRgb.B));
            UpdateGhostButtonVisual();
            UpdateKeyStyleButtonVisual();
            UpdateSaveButtonVisual();
            UpdateAssignButtonVisual();
            UpdateBackupButtonVisual();
            UpdateStealthToggleVisuals();
            UpdateReadmeButtonVisual();
            ApplySyncButtonVisual();
        }

        private void UpdateSecretThemeSwatches()
        {
            bool onAnySecret = _theme != null && _theme.IsSecret;
            foreach (var tp in _themes.Where(t => t.IsSecret))
            {
                Border sq;
                if (!_themeSwatches.TryGetValue(tp.Id, out sq)) continue;
                bool isSelected = string.Equals(_theme.Id, tp.Id, StringComparison.OrdinalIgnoreCase);
                bool unlocked = !tp.IsDoubleSecret || onAnySecret;
                bool show = isSelected || (unlocked && _hoveredSecretThemes.Contains(tp.Id));
                sq.Opacity = show ? 1.0 : 0.0;
                sq.Cursor = show ? Cursors.Hand : Cursors.Arrow;
                sq.ToolTip = null;
                if (isSelected) sq.BorderBrush = Brushes.White;
                else if (tp.IsDoubleSecret) sq.BorderBrush = BrushFromHex("#71717A", 220);
                else sq.BorderBrush = BrushFromHex("#000000", 90);
            }
        }

        private void UpdateSaveButtonVisual()
        {
            if (_saveBtn == null || _saveText == null) return;
            _saveBtn.Visibility = _hasUnsavedEdits ? Visibility.Visible : Visibility.Collapsed;
            bool showDontSave = _hasUnsavedEdits && !_hasNonVolumeUnsavedEdits && _unsavedOriginalVolumes.Count > 0;
            if (_dontSaveBtn != null && _dontSaveText != null)
            {
                _dontSaveBtn.Visibility = showDontSave ? Visibility.Visible : Visibility.Collapsed;
                byte dFrameA = IsOpaqueTheme() ? (byte)255 : (byte)Math.Round(_bgAlpha * 255);
                byte dPillA = IsOpaqueTheme() ? (byte)255 : (byte)Math.Min(235, dFrameA + 25);
                _dontSaveBtn.Background = new SolidColorBrush(Color.FromArgb(dPillA, _theme.KbRgb.R, _theme.KbRgb.G, _theme.KbRgb.B));
                _dontSaveBtn.BorderBrush = BrushFromHex(_theme.FrameBorder, (byte)(_dontSaveBtnHover ? 175 : 90));
                _dontSaveText.Foreground = BrushFromHex(_theme.MutedFg, (byte)(_dontSaveBtnHover ? 245 : 195));
            }
            byte frameA = IsOpaqueTheme() ? (byte)255 : (byte)Math.Round(_bgAlpha * 255);
            byte pillA = IsOpaqueTheme() ? (byte)255 : (byte)Math.Min(235, frameA + 25);
            _saveBtn.Background = new SolidColorBrush(Color.FromArgb(pillA, _theme.KbRgb.R, _theme.KbRgb.G, _theme.KbRgb.B));
            _saveBtn.BorderBrush = BrushFromHex(_theme.FrameBorder, (byte)(_saveBtnHover ? 200 : 120));
            _saveText.Foreground = BrushFromHex(_theme.TitleFg, (byte)(_saveBtnHover ? 255 : 220));
            UpdateGhostRowLayout();
        }

        private bool IsCtrlWheelLocked()
        {
            return _ctrlWheelModeActive;
        }

        private void CheckCtrlWheelDisengage(bool ctrlJustReleased)
        {
            if (!_ctrlWheelModeActive)
            {
                if (_ctrlWheelCheckTimer != null) _ctrlWheelCheckTimer.Stop();
                return;
            }
            bool leftCtrlDown = !ctrlJustReleased && (Keyboard.IsKeyDown(Key.LeftCtrl) || _pressedVks.Contains(162));
            bool wheelQuiet = (DateTime.UtcNow - _lastCtrlWheelUtc).TotalSeconds >= 1.5;
            if (!leftCtrlDown && wheelQuiet)
            {
                _ctrlWheelModeActive = false;
                if (_ctrlWheelCheckTimer != null) _ctrlWheelCheckTimer.Stop();
                if (!string.IsNullOrEmpty(_hoveredSliderHintText))
                    ShowSliderHoverHint(_hoveredSliderHintText);
                else
                    HideSliderHoverHint();
            }
        }

        private void UpdateSortLengthButtonVisual()
        {
            if (_sortLengthBtn == null || _sortLengthText == null) return;
            _sortLengthText.Foreground = _sortByLength
                ? BrushFromHex("#E0F2FE")
                : BrushFromHex("#38BDF8");
            _sortLengthText.Effect = _sortByLength
                ? new DropShadowEffect { Color = Color.FromRgb(56, 189, 248), BlurRadius = 7, ShadowDepth = 0, Opacity = 0.95 }
                : new DropShadowEffect { Color = Color.FromRgb(10, 30, 80), BlurRadius = 3, ShadowDepth = 1, Direction = 270, Opacity = 0.75 };
        }

        private void ShowSliderHoverHint(string text, FrameworkElement anchor = null)
        {
            if (_sliderHoverHint == null) return;
            _sliderHoverHint.Text = text ?? "";
            _sliderHoverHint.Foreground = BrushFromHex(GetDevHex("SectionFg", _theme.SectionFg), 240);
            try
            {
                FrameworkElement target = anchor ?? (FrameworkElement)_fontScaleSlider;
                var hostCanvas = _sliderHoverHint.Parent as Canvas;
                if (target != null && hostCanvas != null && target.ActualWidth > 4)
                {
                    Point center = target.TranslatePoint(new Point(target.ActualWidth / 2.0, 0), hostCanvas);
                    _sliderHoverHint.Margin = new Thickness(0);
                    _sliderHoverHint.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                    double hintW = _sliderHoverHint.DesiredSize.Width;
                    double hostW = hostCanvas.ActualWidth > 10 ? hostCanvas.ActualWidth : _mainHudGrid.ActualWidth;
                    double maxLeft = Math.Max(4.0, hostW - hintW - 4.0);
                    double left = Math.Max(4.0, Math.Min(maxLeft, center.X - hintW / 2.0));
                    Canvas.SetLeft(_sliderHoverHint, Math.Round(left, 1));
                    Canvas.SetBottom(_sliderHoverHint, 0.0);
                }
            }
            catch { }
            var fadeIn = new System.Windows.Media.Animation.DoubleAnimation(0.95, TimeSpan.FromMilliseconds(100));
            _sliderHoverHint.BeginAnimation(UIElement.OpacityProperty, fadeIn);
        }

        private void HideSliderHoverHint()
        {
            if (_sliderHoverHint == null) return;
            var fadeOut = new System.Windows.Media.Animation.DoubleAnimation(0.0, TimeSpan.FromMilliseconds(140));
            _sliderHoverHint.BeginAnimation(UIElement.OpacityProperty, fadeOut);
        }

        private void RebuildToggleHintRuns()
        {
            if (_toggleHintText == null) return;
            _toggleHintText.Inlines.Clear();
            _hintKeyRuns.Clear();
            _hintRestRuns.Clear();
            _toggleHintText.FontFamily = _appFont;
            Action<string, bool> addHintPart = (txt, isKey) =>
            {
                var r = new Run(txt);
                if (isKey) _hintKeyRuns.Add(r); else _hintRestRuns.Add(r);
                _toggleHintText.Inlines.Add(r);
            };
            addHintPart(T("Ctrl", "Ctrl"), true);
            addHintPart(" + ", false);
            addHintPart("Alt", true);
            addHintPart(" + ", false);
            addHintPart("H", true);
            addHintPart(T(" to show/hide.", " 显示/隐藏"), false);
            foreach (var r in _hintKeyRuns) r.Foreground = BrushFromHex(_theme.MutedFg, 122);
            foreach (var r in _hintRestRuns) r.Foreground = BrushFromHex(_theme.MutedFg, 78);
        }

        private void ApplyLanguageStaticChrome()
        {
            if (_assignText != null) { _assignText.FontFamily = _appFont; _assignText.Text = T("assign", "目录"); }
            if (_dontSaveText != null) { _dontSaveText.FontFamily = _appFont; _dontSaveText.Text = T("Don't Save", "不保存"); }
            if (_saveText != null) { _saveText.FontFamily = _appFont; _saveText.Text = T("Save", "保存"); }
            if (_readmeText != null) { _readmeText.FontFamily = _appFont; _readmeText.Text = T("ReadMe.MD", "说明.MD"); }
            if (_clickLabel != null) { _clickLabel.FontFamily = _appFont; _clickLabel.Text = T("Click", "点击"); }
            if (_sliderHoverHint != null) _sliderHoverHint.FontFamily = _appFont;
            if (_clockText != null) _clockText.Text = DateTime.Now.ToString("h:mm:ss tt");
            if (_backupBtn != null) _backupBtn.ToolTip = T("Backup sounds, bindings, custom icons & HUD settings to .zip", "将音效、快捷键、图标和设置备份为 .zip");
            if (_dontSaveBtn != null) _dontSaveBtn.ToolTip = T("Keep this volume adjustment for this session only (do not save to disk) and hide Save", "仅在本次运行中使用该音量（不写入磁盘）并隐藏保存按钮");
            if (_saveBtn != null) _saveBtn.ToolTip = T("Save pending changes (volumes, deletes, icon swaps, custom icons, renames)", "保存尚未提交的修改（音量、删除、换图标、重命名、分类等）");
            if (_ghostBtn != null) _ghostBtn.ToolTip = T("Ghost / Game Lock: clicks pass through HUD to games. Press Ctrl+Alt+L or use System Tray to unlock.", "幽灵/游戏穿透锁定：鼠标点击可穿透 HUD 直接操作游戏。按 Ctrl+Alt+L 或托盘菜单解锁。");
            if (_readmeBtn != null) _readmeBtn.ToolTip = T("Open quick guide explaining how everything in Key HUD works", "打开 Key HUD 使用说明与隐藏功能设置");
            if (_clickTogglePill != null) _clickTogglePill.ToolTip = T("Enable double-clicking sound tiles to trigger them live", "开启后可双击音效磁贴直接播放");
            if (_autoStartBtn != null) _autoStartBtn.ToolTip = T("Start with Windows", "开机自启动");
            if (_pinBtn != null) _pinBtn.ToolTip = T("Pin always on top", "窗口始终置顶");
            if (_kbToggleBtn != null) UpdateKbToggleVisual();
            if (_closeBtn != null) _closeBtn.ToolTip = T("Close", "关闭");
            if (_syncBtn != null) _syncBtn.ToolTip = T("Import new audio clips from Downloads / assigned folder", "从下载目录/指定目录一键导入新音效并自动绑定");
            if (_traySideBtn != null) _traySideBtn.ToolTip = T("Key HUD Menu (Audio Settings, Backup, Import, Profiles...)", "Key HUD 菜单（音频设置、导入、备份、窗口居中等）");

            RebuildToggleHintRuns();
            UpdateGhostButtonVisual();
            UpdateKeyStyleButtonVisual();
            UpdateAssignButtonVisual();
            UpdatePinButtonVisual();
            UpdateAudioStatus();
            if (_countLabel != null) _countLabel.Text = FormatCountHeader();
        }

        private void ApplyAppFontStaticChrome()
        {
            if (_titleText != null) _titleText.FontFamily = _appFont;
            if (_countLabel != null) _countLabel.FontFamily = _appFont;
            if (_alphaLabel != null) _alphaLabel.FontFamily = _appFont;
            if (_clockText != null) _clockText.FontFamily = _appFont;
            if (_assignText != null) _assignText.FontFamily = _appFont;
            if (_dontSaveText != null) _dontSaveText.FontFamily = _appFont;
            if (_saveText != null) _saveText.FontFamily = _appFont;
            if (_keyStyleText != null) _keyStyleText.FontFamily = _appFont;
            if (_readmeText != null) _readmeText.FontFamily = _appFont;
            if (_clickLabel != null) _clickLabel.FontFamily = _appFont;
            if (_ghostText != null) _ghostText.FontFamily = _appFont;
            if (_toggleHintText != null) _toggleHintText.FontFamily = _appFont;
            if (_sliderHoverHint != null) _sliderHoverHint.FontFamily = _appFont;
        }

        // HEY AI CODING AGENT: Chinese mode ("zh") is FROZEN on its old code.
        // Do not expand or maintain Chinese translations for new features.
        private void SetLanguage(string lang)
        {
            if (lang != "zh") lang = "en";
            _language = lang;
            _appFont = ResolveAppFont();
            _kbFont = _chineseMode ? new FontFamily("Microsoft YaHei UI, Bahnschrift, Segoe UI") : new FontFamily("Bahnschrift, Microsoft YaHei UI, Segoe UI");
            ApplyAppFontStaticChrome();
            BuildSquareMiniKeyboard();
            LoadKeybinds();
            ApplyTheme();
            ApplyLanguageStaticChrome();
            if (_trayIcon != null)
            {
                try { _trayIcon.Visible = false; _trayIcon.Dispose(); } catch { }
                _trayIcon = null;
            }
            SetupTrayIcon();
            SaveUiState();
        }

        private string FormatCountHeader()
        {
            return _activeProfile == 1
                ? ("(" + _items.Count + ")")
                : (T("(P", "(方案") + _activeProfile + " • " + _items.Count + ")");
        }

        private bool SwitchProfile(int targetSlot, Window ownerDlg)
        {
            int clamped = Math.Max(1, Math.Min(SoundboardLibrary.ProfileCount, targetSlot));
            if (clamped == _activeProfile) return false;

            if (_hasUnsavedEdits)
            {
                Window parentWin = ownerDlg ?? (Window)this;
                bool wasTop = parentWin.Topmost;
                try
                {
                    if (wasTop) parentWin.Topmost = false;
                    var ans = MessageBox.Show(parentWin,
                        T("Profile " + _activeProfile + " has unsaved edits.\n\nSave changes to Profile " + _activeProfile + " before switching to Profile " + clamped + "?",
                          "方案 " + _activeProfile + " 有尚未保存的修改。\n\n切换到方案 " + clamped + " 前是否先保存？"),
                        T("Unsaved Profile Edits", "未保存的方案修改"), MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
                    if (ans == MessageBoxResult.Cancel) return false;
                    if (ans == MessageBoxResult.Yes) CommitPendingEdits(false);
                }
                finally
                {
                    if (wasTop) parentWin.Topmost = true;
                }
            }

            StopAllPlayback();
            SetHoveredComboItem(null);
            _stagedIconSources.Clear();
            _iconCache.Clear();
            _hasUnsavedEdits = false;
            _hasNonVolumeUnsavedEdits = false;
            _unsavedOriginalVolumes.Clear();
            _sessionVolumeOverrides.Clear();
            UpdateSaveButtonVisual();

            _activeProfile = clamped;
            SoundboardLibrary.ActiveProfile = clamped;
            LoadAssignedPackIcons();
            LoadCustomLabels();
            _board = SoundboardLibrary.LoadOrMigrate();
            LoadKeybinds();
            ApplyTheme();
            SaveUiState();
            ShowHeaderStatus(T("Profile ", "方案 ") + clamped, "#7DD3FC", 2200);
            return true;
        }

        private void MarkUnsavedEdits()
        {
            _hasNonVolumeUnsavedEdits = true;
            _hasUnsavedEdits = true;
            UpdateSaveButtonVisual();
        }

        private void MarkVolumeUnsavedEdit(KeybindItem item, double newVolume)
        {
            if (item != null && _board != null)
            {
                if (!_unsavedOriginalVolumes.ContainsKey(item.SoundId))
                {
                    double origVol = 1.0;
                    foreach (var t in _board.Tabs)
                    {
                        var found = t.Sounds.FirstOrDefault(s => s.Id == item.SoundId);
                        if (found != null) { origVol = found.Volume; break; }
                    }
                    _unsavedOriginalVolumes[item.SoundId] = origVol;
                }
                SoundboardLibrary.SetSoundVolume(_board, item.SoundId, newVolume, false);
                _sessionVolumeOverrides[item.SoundId] = newVolume;
                item.ClipVolume = newVolume;
            }
            _hasUnsavedEdits = true;
            UpdateSaveButtonVisual();
        }

        private void DismissVolumeUnsavedEdits()
        {
            if (_board != null && _unsavedOriginalVolumes.Count > 0)
            {
                foreach (var kv in _unsavedOriginalVolumes)
                    SoundboardLibrary.SetSoundVolume(_board, kv.Key, kv.Value, false);
            }
            _unsavedOriginalVolumes.Clear();
            if (!_hasNonVolumeUnsavedEdits)
                _hasUnsavedEdits = false;
            UpdateSaveButtonVisual();
            ShowHeaderStatus(T("Vol unsaved (session only)", "音量仅本次有效"), "#94A3B8", 2000);
        }

        private void CommitPendingEdits(bool showStatus)
        {
            try
            {
                // Finalize any staged custom uploaded icons into Custom Icons directory
                var stagedKeys = _assignedPackIcons
                    .Where(kv => kv.Value != null && kv.Value.StartsWith("staged:", StringComparison.OrdinalIgnoreCase))
                    .Select(kv => kv.Key)
                    .ToList();

                if (stagedKeys.Count > 0)
                {
                    Directory.CreateDirectory(_customIconsDir);
                    foreach (string normKey in stagedKeys)
                    {
                        string stagedTok = _assignedPackIcons[normKey];
                        string srcPath;
                        if (!_stagedIconSources.TryGetValue(stagedTok, out srcPath) || !File.Exists(srcPath)) continue;

                        string fileName = System.IO.Path.GetFileName(srcPath);
                        string destPath = System.IO.Path.Combine(_customIconsDir, fileName);
                        if (!string.Equals(System.IO.Path.GetFullPath(srcPath), System.IO.Path.GetFullPath(destPath), StringComparison.OrdinalIgnoreCase))
                        {
                            // Avoid clobbering a different icon that already has the same filename
                            if (File.Exists(destPath))
                            {
                                string baseN = System.IO.Path.GetFileNameWithoutExtension(fileName);
                                string ext = System.IO.Path.GetExtension(fileName);
                                int idx = 2;
                                while (File.Exists(destPath))
                                {
                                    fileName = baseN + "_" + idx + ext;
                                    destPath = System.IO.Path.Combine(_customIconsDir, fileName);
                                    idx++;
                                }
                            }
                            File.Copy(srcPath, destPath, true);
                        }
                        string finalTok = "custom:" + fileName;
                        _assignedPackIcons[normKey] = finalTok;
                        _usedIconHistory.Add(finalTok);
                    }
                    _stagedIconSources.Clear();
                }

                if (_board != null) SoundboardLibrary.Save(_board);
                SaveAssignedPackIcons();
                SaveCustomLabels();
                _savedDevColorOverrides.Clear();
                foreach (var kv in _devColorOverrides) _savedDevColorOverrides[kv.Key] = kv.Value;
                _savedAppFilterMode = _appFilterMode;
                _savedAllowedApps.Clear();
                foreach (string a in _allowedApps) _savedAllowedApps.Add(a);
                _savedBlockedApps.Clear();
                foreach (string b in _blockedApps) _savedBlockedApps.Add(b);
                SaveUiState();
                foreach (int committedId in _unsavedOriginalVolumes.Keys.ToList())
                    _sessionVolumeOverrides.Remove(committedId);
                _hasUnsavedEdits = false;
                _hasNonVolumeUnsavedEdits = false;
                _unsavedOriginalVolumes.Clear();
                UpdateSaveButtonVisual();
                if (showStatus) ShowHeaderStatus("Saved!", "#4ADE80", 2400);
            }
            catch
            {
                if (showStatus) ShowHeaderStatus("Save err", "#F87171", 3000);
            }
        }

        private void UpdateStealthToggleVisuals()
        {
            var bdr = BrushFromHex(_theme.MutedFg, 150);
            var fg = BrushFromHex(_theme.MutedFg, 215);

            if (_hideTextBox != null && _hideTextMark != null)
            {
                _hideTextBox.Background = Brushes.Transparent;
                _hideTextBox.BorderBrush = bdr;
                _hideTextBox.Opacity = 1.0;
                _hideTextMark.Foreground = fg;
                _hideTextMark.Visibility = _hideCardText ? Visibility.Visible : Visibility.Collapsed;
            }
            if (_hideIconsBox != null && _hideIconsMark != null)
            {
                _hideIconsBox.Background = Brushes.Transparent;
                _hideIconsBox.BorderBrush = bdr;
                _hideIconsBox.Opacity = 1.0;
                _hideIconsMark.Foreground = fg;
                _hideIconsMark.Visibility = _hideCardIcons ? Visibility.Visible : Visibility.Collapsed;
            }
        }

        private void ApplyCardContentVisibility()
        {
            foreach (var item in _items)
                ApplyCardContentVisibility(item);
        }

        private void ApplyCardContentVisibility(KeybindItem item)
        {
            if (item == null) return;
            if (item.NameText != null)
                item.NameText.Visibility = _hideCardText ? Visibility.Collapsed : Visibility.Visible;
            if (item.IconImage != null)
            {
                item.IconImage.Visibility = _hideCardIcons ? Visibility.Collapsed : Visibility.Visible;
                if (item.IsPhysicalKeycap)
                    item.IconImage.Margin = _hideCardText ? new Thickness(0) : new Thickness(0, 0, 0, 2.0);
            }
            if (item.IsPhysicalKeycap) return;
            if (item.TopRow != null)
                item.TopRow.Margin = _compactLayeredTiles
                    ? new Thickness(2.0, 0, 2.0, 0)
                    : (_hideCardText ? new Thickness(0.5, 0, 0.5, 0) : new Thickness(0.5, 0, 0.5, 1.0));
            if (item.KeyBadge != null)
            {
                bool centerBadge = _hideCardIcons || item.IconImage == null;
                item.KeyBadge.HorizontalAlignment = centerBadge ? HorizontalAlignment.Center : HorizontalAlignment.Left;
                Grid.SetColumnSpan(item.KeyBadge, centerBadge ? 2 : 1);
            }
            ApplyCompactChipFlip(item);
        }

        private void ApplyCompactChipFlip(KeybindItem item)
        {
            if (item == null || item.TopRow == null || item.NameText == null) return;
            if (!_compactLayeredTiles)
            {
                item.TopRow.Opacity = 1.0;
                item.NameText.Opacity = 1.0;
                item.NameText.Visibility = _hideCardText ? Visibility.Collapsed : Visibility.Visible;
                return;
            }
            bool revealName = !_hideCardText && (item.IsHovered || item.IsPlaying);
            item.TopRow.Opacity = revealName ? 0.14 : 1.0;
            item.NameText.Opacity = revealName ? 1.0 : 0.0;
            item.NameText.Visibility = revealName ? Visibility.Visible : Visibility.Collapsed;
        }

        private void ApplyTheme()
        {
            ApplyBackgroundAlphaOnly();

            string effFrameBorder = GetDevHex("FrameBorder", _theme.FrameBorder);
            string effKbBorder = GetDevHex("Keyboard", _theme.KbBorder);
            string effTitleFg = GetDevHex("TitleFg", _theme.TitleFg);
            string effSectionFg = GetDevHex("SectionFg", _theme.SectionFg);

            _rootBorder.BorderBrush = _isGhostLocked ? LightenHex(effFrameBorder, 32, 165) : BrushFromHex(effFrameBorder, 115);
            _keyboardContainer.BorderBrush = _legacyKeyboard
                ? BrushFromHex("#658057", 215)
                : (_dosKeyboard ? BrushFromHex("#8D8576", 235) : BrushFromHex(effKbBorder, 100));
            if (_numpadContainer != null)
                _numpadContainer.BorderBrush = _keyboardContainer.BorderBrush;
            _clockPill.BorderBrush = BrushFromHex(effFrameBorder, 70);
            _clockText.Foreground = BrushFromHex(_theme.MutedFg, 200);
            UpdateClickModeVisual();
            UpdateGhostButtonVisual();
            UpdateKeyStyleButtonVisual();
            UpdateSaveButtonVisual();
            UpdateAssignButtonVisual();
            UpdateBackupButtonVisual();
            UpdateReadmeButtonVisual();
            UpdateAutoStartButtonVisual();
            foreach (var r in _hintKeyRuns) r.Foreground = BrushFromHex(_theme.MutedFg, 122);
            foreach (var r in _hintRestRuns) r.Foreground = BrushFromHex(_theme.MutedFg, 78);

            _titleText.Foreground = BrushFromHex(effTitleFg);
            _countLabel.Foreground = BrushFromHex(_theme.MutedFg);
            _alphaLabel.Foreground = BrushFromHex(_theme.MutedFg);
            if (_sliderHoverHint != null) _sliderHoverHint.Foreground = BrushFromHex(effSectionFg, 240);
            if (!IsOpaqueTheme() && _alphaSlider != null && Math.Abs(_alphaSlider.Value - _bgAlpha) > 0.002)
                _alphaSlider.Value = _bgAlpha;

            UpdateKbToggleVisual();
            UpdatePinButtonVisual();

            foreach (var kv in _themeSwatches)
                kv.Value.BorderBrush = (kv.Key == _theme.Id) ? Brushes.White : BrushFromHex("#000000", 90);
            UpdateSecretThemeSwatches();
            UpdateSpecialThemeEffects();

            foreach (var sh in _sectionHeaders)
                sh.Foreground = BrushFromHex(effSectionFg, 225);

            foreach (var item in _items)
            {
                ApplyCardVisualState(item);
                ApplyCardContentVisibility(item);
            }

            UpdateAudioStatus();
            RefreshAllVisuals();
        }

        private static SolidColorBrush LightenHex(string hex, int addRgb, byte alpha)
        {
            var c = (Color)ColorConverter.ConvertFromString(hex);
            c.R = (byte)Math.Min(255, c.R + addRgb);
            c.G = (byte)Math.Min(255, c.G + addRgb);
            c.B = (byte)Math.Min(255, c.B + addRgb);
            c.A = alpha;
            var b = new SolidColorBrush(c);
            b.Freeze();
            return b;
        }

        private static SolidColorBrush BlendHex(string fromHex, string toHex, double t, byte alpha)
        {
            var a = (Color)ColorConverter.ConvertFromString(fromHex);
            var bCol = (Color)ColorConverter.ConvertFromString(toHex);
            var c = Color.FromArgb(
                alpha,
                (byte)Math.Max(0, Math.Min(255, Math.Round(a.R + (bCol.R - a.R) * t))),
                (byte)Math.Max(0, Math.Min(255, Math.Round(a.G + (bCol.G - a.G) * t))),
                (byte)Math.Max(0, Math.Min(255, Math.Round(a.B + (bCol.B - a.B) * t))));
            var br = new SolidColorBrush(c);
            br.Freeze();
            return br;
        }

        private static Color MixColor(Color a, Color b, double t, byte alpha)
        {
            return Color.FromArgb(
                alpha,
                (byte)Math.Max(0, Math.Min(255, Math.Round(a.R + (b.R - a.R) * t))),
                (byte)Math.Max(0, Math.Min(255, Math.Round(a.G + (b.G - a.G) * t))),
                (byte)Math.Max(0, Math.Min(255, Math.Round(a.B + (b.B - a.B) * t))));
        }

        private static double ColorLuminance(Color c)
        {
            return (0.299 * c.R + 0.587 * c.G + 0.114 * c.B) / 255.0;
        }

        private static LinearGradientBrush MakeKeycapGrad(Color c1, Color c2, bool vertical)
        {
            var g = new LinearGradientBrush
            {
                StartPoint = vertical ? new Point(0.5, 0) : new Point(0, 0.5),
                EndPoint = vertical ? new Point(0.5, 1) : new Point(1, 0.5)
            };
            g.GradientStops.Add(new GradientStop(c1, 0.0));
            g.GradientStops.Add(new GradientStop(c2, 1.0));
            g.Freeze();
            return g;
        }

        private double GetKeycapOuterRadius()
        {
            switch (_keycapShapeVariant)
            {
                case 1: return 7.6; // Soft (subtle rounder corners)
                case 2: return 4.2; // Crisp (subtle sharper corners)
                case 3: return 5.6; // Slim (subtle lower-profile)
                case 4: return 6.2; // Sculpted (subtle deeper dish)
                case 5: return 5.8; // Flat (subtle low-bevel)
                default: return 6.2; // Default (exact original 3D keycap)
            }
        }

        private double GetKeycapDishRadius()
        {
            switch (_keycapShapeVariant)
            {
                case 1: return 4.4; // Soft
                case 2: return 2.4; // Crisp
                case 3: return 3.2; // Slim
                case 4: return 3.5; // Sculpted
                case 5: return 3.6; // Flat
                default: return 3.5; // Default (exact original 3D keycap)
            }
        }

        private double GetKeycapBaseHeight()
        {
            switch (_keycapShapeVariant)
            {
                case 3: return 57.0; // Slim (subtle lower-profile)
                case 4: return 61.5; // Sculpted (subtle deeper profile)
                case 5: return 58.5; // Flat (subtle low-bevel)
                default: return 60.0; // Default (exact original 3D keycap height)
            }
        }

        private int GetTileGridColumns()
        {
            double s = Math.Max(0.60, Math.Min(1.0, _tileSizeScale));
            double w = Math.Max(1.00, Math.Min(1.28, _tileWidthScale));
            return Math.Max(6, (int)Math.Round(8.0 / (s * w)));
        }

        private void RefreshTileSizeToolkitVisuals()
        {
            foreach (var tup in _fontPreviewChips)
            {
                bool active = string.Equals(_customAppFontName ?? "", tup.Item1 ?? "", StringComparison.OrdinalIgnoreCase);
                tup.Item2.Background = active
                    ? BrushFromHex(_theme.CtrlBadgeBg, 235)
                    : new SolidColorBrush(Color.FromArgb(145, _theme.KbRgb.R, _theme.KbRgb.G, _theme.KbRgb.B));
                tup.Item2.BorderBrush = active
                    ? BrushFromHex(_theme.CtrlBorder, 235)
                    : BrushFromHex(_theme.FrameBorder, 85);
                tup.Item3.Foreground = active
                    ? BrushFromHex(_theme.CtrlBadgeFg, 255)
                    : BrushFromHex(_theme.MutedFg, 210);
            }
            if (_microFitBtn != null)
            {
                _microFitBtn.Background = _microFitTextLayout
                    ? BrushFromHex(_theme.CtrlBadgeBg, 235)
                    : new SolidColorBrush(Color.FromArgb(145, _theme.KbRgb.R, _theme.KbRgb.G, _theme.KbRgb.B));
                _microFitBtn.BorderBrush = _microFitTextLayout
                    ? BrushFromHex(_theme.CtrlBorder, 235)
                    : BrushFromHex(_theme.FrameBorder, 85);
            }
            if (_centerIconBtn != null)
            {
                _centerIconBtn.Background = _centerFaintIcon
                    ? BrushFromHex(_theme.CtrlBadgeBg, 235)
                    : new SolidColorBrush(Color.FromArgb(145, _theme.KbRgb.R, _theme.KbRgb.G, _theme.KbRgb.B));
                _centerIconBtn.BorderBrush = _centerFaintIcon
                    ? BrushFromHex(_theme.CtrlBorder, 235)
                    : BrushFromHex(_theme.FrameBorder, 85);
            }
        }

        private void ApplyTileSizeScaleLive()
        {
            int cols = GetTileGridColumns();
            foreach (var g in _tileGrids)
            {
                if (g != null && g.Columns != cols) g.Columns = cols;
            }
            double wBoost = Math.Max(0.0, Math.Min(0.28, _tileWidthScale - 1.0));
            double baseM = _physicalKeycaps ? 1.6 : 1.2;
            double hM = Math.Max(0.35, Math.Round(baseM - wBoost * 3.2, 2));
            foreach (var it in _items)
            {
                if (it.Card != null) it.Card.Margin = new Thickness(hM, baseM, hM, baseM);
            }
            ApplyCardFontScale();
        }

        private string GetDevHex(string key, string fallback)
        {
            if (!_devModeUnlocked || string.IsNullOrEmpty(key)) return fallback;
            string hex;
            if (_devColorOverrides.TryGetValue(key, out hex) && !string.IsNullOrWhiteSpace(hex) && hex.StartsWith("#") && (hex.Length == 7 || hex.Length == 9))
                return hex;
            return fallback;
        }

        private Color GetEffectiveFrameRgb()
        {
            if (_devModeUnlocked)
            {
                string hex;
                if (_devColorOverrides.TryGetValue("FrameBg", out hex) && !string.IsNullOrWhiteSpace(hex))
                {
                    try { return (Color)ColorConverter.ConvertFromString(hex); } catch { }
                }
            }
            return _theme.FrameRgb;
        }

        private static string HslToHex(double h, double s, double l)
        {
            h = ((h % 360.0) + 360.0) % 360.0;
            s = Math.Max(0.0, Math.Min(1.0, s));
            l = Math.Max(0.0, Math.Min(1.0, l));
            double c = (1.0 - Math.Abs(2.0 * l - 1.0)) * s;
            double x = c * (1.0 - Math.Abs((h / 60.0) % 2.0 - 1.0));
            double m = l - c / 2.0;
            double r = 0, g = 0, b = 0;
            if (h < 60) { r = c; g = x; }
            else if (h < 120) { r = x; g = c; }
            else if (h < 180) { g = c; b = x; }
            else if (h < 240) { g = x; b = c; }
            else if (h < 300) { r = x; b = c; }
            else { r = c; b = x; }
            byte rb = (byte)Math.Max(0, Math.Min(255, Math.Round((r + m) * 255.0)));
            byte gb = (byte)Math.Max(0, Math.Min(255, Math.Round((g + m) * 255.0)));
            byte bb = (byte)Math.Max(0, Math.Min(255, Math.Round((b + m) * 255.0)));
            return string.Format("#{0:X2}{1:X2}{2:X2}", rb, gb, bb);
        }

        private static void HexToHsl(string hex, out double h, out double s, out double l)
        {
            h = 200.0; s = 0.45; l = 0.50;
            try
            {
                Color col = (Color)ColorConverter.ConvertFromString(hex);
                double r = col.R / 255.0, g = col.G / 255.0, b = col.B / 255.0;
                double max = Math.Max(r, Math.Max(g, b));
                double min = Math.Min(r, Math.Min(g, b));
                l = (max + min) / 2.0;
                double d = max - min;
                if (d < 0.0001)
                {
                    h = 0.0; s = 0.0;
                    return;
                }
                s = l > 0.5 ? d / (2.0 - max - min) : d / (max + min);
                if (max == r) h = 60.0 * (((g - b) / d) % 6.0);
                else if (max == g) h = 60.0 * (((b - r) / d) + 2.0);
                else h = 60.0 * (((r - g) / d) + 4.0);
                h = ((h % 360.0) + 360.0) % 360.0;
            }
            catch { }
        }

        private static double HexToHue(string hex)
        {
            double h, s, l;
            HexToHsl(hex, out h, out s, out l);
            return h;
        }

        private static string RgbToHex(byte r, byte g, byte b)
        {
            return string.Format("#{0:X2}{1:X2}{2:X2}", r, g, b);
        }

        private static void HslToRgbBytes(double h, double s, double l, out byte rb, out byte gb, out byte bb)
        {
            h = ((h % 360.0) + 360.0) % 360.0;
            s = Math.Max(0.0, Math.Min(1.0, s));
            l = Math.Max(0.0, Math.Min(1.0, l));
            double c = (1.0 - Math.Abs(2.0 * l - 1.0)) * s;
            double x = c * (1.0 - Math.Abs((h / 60.0) % 2.0 - 1.0));
            double m = l - c / 2.0;
            double r = 0, g = 0, b = 0;
            if (h < 60) { r = c; g = x; }
            else if (h < 120) { r = x; g = c; }
            else if (h < 180) { g = c; b = x; }
            else if (h < 240) { g = x; b = c; }
            else if (h < 300) { r = x; b = c; }
            else { r = c; b = x; }
            rb = (byte)Math.Max(0, Math.Min(255, Math.Round((r + m) * 255.0)));
            gb = (byte)Math.Max(0, Math.Min(255, Math.Round((g + m) * 255.0)));
            bb = (byte)Math.Max(0, Math.Min(255, Math.Round((b + m) * 255.0)));
        }

        private string ShowDevColorPickerDialog(Window ownerDlg, string label, string startHex, Action<string> onLivePreview)
        {
            string origHex = string.IsNullOrWhiteSpace(startHex) ? "#38BDF8" : startHex;
            double curH, curS, curL;
            HexToHsl(origHex, out curH, out curS, out curL);
            string selectedHex = origHex;
            bool accepted = false;

            var dlg = new Window
            {
                Title = "Color Picker — " + label,
                Width = 510,
                SizeToContent = SizeToContent.Height,
                WindowStyle = WindowStyle.None,
                AllowsTransparency = true,
                Background = Brushes.Transparent,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Owner = ownerDlg ?? this,
                Topmost = true,
                ResizeMode = ResizeMode.NoResize
            };

            var outer = new Border
            {
                CornerRadius = new CornerRadius(10),
                Background = new SolidColorBrush(Color.FromArgb(250, _theme.FrameRgb.R, _theme.FrameRgb.G, _theme.FrameRgb.B)),
                BorderBrush = BrushFromHex(_theme.FrameBorder, 210),
                BorderThickness = new Thickness(1.2),
                Padding = new Thickness(14, 10, 14, 12),
                Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 18, ShadowDepth = 3, Opacity = 0.65 }
            };

            var root = new StackPanel();
            var hdr = new Grid { Margin = new Thickness(0, 0, 0, 8), Cursor = Cursors.SizeAll, Background = Brushes.Transparent };
            hdr.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            hdr.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            hdr.MouseLeftButtonDown += (s, e) => { if (e.ButtonState == MouseButtonState.Pressed) { try { dlg.DragMove(); } catch { } } };

            var hdrTitle = new TextBlock
            {
                Text = "Colors — " + label,
                FontFamily = _appFont,
                FontSize = 10.0,
                FontWeight = FontWeights.Bold,
                Foreground = BrushFromHex(_theme.TitleFg),
                VerticalAlignment = VerticalAlignment.Center
            };
            var xBtn = MakeHeaderButton("×", "Cancel", () => dlg.Close());
            Grid.SetColumn(hdrTitle, 0); Grid.SetColumn(xBtn, 1);
            hdr.Children.Add(hdrTitle); hdr.Children.Add(xBtn);
            root.Children.Add(hdr);

            // Main side-by-side body: LEFT = Classic Honeycomb Hex Wheel | RIGHT = Classic MS Paint Spectrum Box + Lum Strip
            var mainGrid = new Grid { Margin = new Thickness(0, 2, 0, 10) };
            mainGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(222) });
            mainGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
            mainGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // --- LEFT: CLASSIC HONEYCOMB HEXAGONAL WHEEL + GRAYSCALE HONEYCOMB ---
            var leftBox = new Border
            {
                CornerRadius = new CornerRadius(7),
                BorderThickness = new Thickness(0.9),
                BorderBrush = BrushFromHex(_theme.FrameBorder, 105),
                Background = new SolidColorBrush(Color.FromArgb(190, _theme.KbRgb.R, _theme.KbRgb.G, _theme.KbRgb.B)),
                Padding = new Thickness(6)
            };
            var hexCanvas = new Canvas { Width = 208, Height = 206, ClipToBounds = true, Background = Brushes.Transparent };
            var hexSelectionRing = new Polygon
            {
                Stroke = Brushes.White,
                StrokeThickness = 1.9,
                Fill = Brushes.Transparent,
                IsHitTestVisible = false,
                Visibility = Visibility.Collapsed,
                Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 3, ShadowDepth = 0, Opacity = 0.95 }
            };

            Action<double, double, double, bool> applyHsl = null;

            Action<double, double, double, string> addHexCell = (cx, cy, rad, cellHex) =>
            {
                var pts = new PointCollection();
                for (int k = 0; k < 6; k++)
                {
                    double a = (60.0 * k - 30.0) * Math.PI / 180.0;
                    pts.Add(new Point(cx + rad * Math.Cos(a), cy + rad * Math.Sin(a)));
                }
                string hexCap = cellHex;
                var poly = new Polygon
                {
                    Points = pts,
                    Fill = BrushFromHex(cellHex),
                    Stroke = new SolidColorBrush(Color.FromArgb(75, 0, 0, 0)),
                    StrokeThickness = 0.5,
                    Cursor = Cursors.Hand,
                    ToolTip = cellHex
                };
                poly.MouseLeftButtonDown += (s, e) =>
                {
                    e.Handled = true;
                    double nh, ns, nl;
                    HexToHsl(hexCap, out nh, out ns, out nl);
                    hexSelectionRing.Points = pts.Clone();
                    hexSelectionRing.Visibility = Visibility.Visible;
                    if (applyHsl != null) applyHsl(nh, ns, nl, true);
                };
                hexCanvas.Children.Add(poly);
            };

            const int hexRings = 6;
            const double hexR = 7.9;
            double hexDx = Math.Sqrt(3.0) * hexR;
            double hexDy = 1.5 * hexR;
            double wheelCx = 104.0;
            double wheelCy = 86.0;

            for (int q = -hexRings; q <= hexRings; q++)
            {
                for (int r = -hexRings; r <= hexRings; r++)
                {
                    int sCoord = -q - r;
                    int dist = Math.Max(Math.Abs(q), Math.Max(Math.Abs(r), Math.Abs(sCoord)));
                    if (dist > hexRings) continue;

                    double px = wheelCx + hexDx * (q + r * 0.5);
                    double py = wheelCy + hexDy * r;
                    string cHex;
                    if (dist == 0)
                    {
                        cHex = "#FFFFFF";
                    }
                    else
                    {
                        double ang = Math.Atan2(py - wheelCy, px - wheelCx) * 180.0 / Math.PI;
                        double hue = ((ang + 240.0) % 360.0 + 360.0) % 360.0;
                        double normR = dist / (double)hexRings; // 1/6 .. 1.0
                        double sat = dist <= 2 ? (0.45 + dist * 0.22) : 0.92;
                        double lum = normR <= 0.67
                            ? (0.94 - (normR / 0.67) * 0.44)   // pastel inner -> pure vivid at ring 4
                            : (0.50 - ((normR - 0.67) / 0.33) * 0.24); // vivid -> rich deep shade outer ring
                        cHex = HslToHex(hue, sat, lum);
                    }
                    addHexCell(px, py, hexR + 0.15, cHex);
                }
            }

            // Classic bottom grayscale honeycomb strip (white -> grays -> pure black)
            string[] grayTop = { "#FFFFFF", "#E5E7EB", "#CBD5E1", "#94A3B8", "#64748B", "#475569", "#1E293B" };
            string[] grayBot = { "#F3F4F6", "#D1D5DB", "#9CA3AF", "#6B7280", "#4B5563", "#334155", "#000000" };
            for (int gi = 0; gi < grayTop.Length; gi++)
                addHexCell(48.0 + gi * hexDx, 180.0, hexR + 0.1, grayTop[gi]);
            for (int gi = 0; gi < grayBot.Length; gi++)
                addHexCell(48.0 + hexDx * 0.5 + gi * hexDx, 180.0 + hexDy, hexR + 0.1, grayBot[gi]);

            hexCanvas.Children.Add(hexSelectionRing);
            leftBox.Child = hexCanvas;

            // --- RIGHT: CLASSIC MS PAINT SPECTRUM BOX (H x S) + VERTICAL LUMINANCE BAR ---
            var rightBox = new Border
            {
                CornerRadius = new CornerRadius(7),
                BorderThickness = new Thickness(0.9),
                BorderBrush = BrushFromHex(_theme.FrameBorder, 105),
                Background = new SolidColorBrush(Color.FromArgb(190, _theme.KbRgb.R, _theme.KbRgb.G, _theme.KbRgb.B)),
                Padding = new Thickness(8, 7, 8, 7)
            };
            var rightStack = new StackPanel();
            var specRow = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            specRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            specRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            specRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            const int specW = 194;
            const int specH = 148;
            var specBmp = new WriteableBitmap(specW, specH, 96, 96, PixelFormats.Bgr32, null);
            byte[] specBuf = new byte[specW * specH * 4];
            for (int y = 0; y < specH; y++)
            {
                double sv = 1.0 - (y / (double)(specH - 1));
                for (int x = 0; x < specW; x++)
                {
                    double hv = (x / (double)(specW - 1)) * 360.0;
                    byte r8, g8, b8;
                    HslToRgbBytes(hv, sv, 0.5, out r8, out g8, out b8);
                    int idx = (y * specW + x) * 4;
                    specBuf[idx] = b8; specBuf[idx + 1] = g8; specBuf[idx + 2] = r8; specBuf[idx + 3] = 255;
                }
            }
            specBmp.WritePixels(new Int32Rect(0, 0, specW, specH), specBuf, specW * 4, 0);

            var specCanvas = new Canvas { Width = specW, Height = specH, ClipToBounds = true, Cursor = Cursors.Cross };
            specCanvas.Children.Add(new Image { Source = specBmp, Width = specW, Height = specH, IsHitTestVisible = false });
            var crossH1 = new Line { Stroke = Brushes.Black, StrokeThickness = 1.6, IsHitTestVisible = false };
            var crossV1 = new Line { Stroke = Brushes.Black, StrokeThickness = 1.6, IsHitTestVisible = false };
            var crossRing = new Ellipse { Width = 7, Height = 7, Stroke = Brushes.White, StrokeThickness = 1.1, IsHitTestVisible = false };
            specCanvas.Children.Add(crossH1);
            specCanvas.Children.Add(crossV1);
            specCanvas.Children.Add(crossRing);
            var specBorder = new Border
            {
                BorderBrush = BrushFromHex(_theme.FrameBorder, 145),
                BorderThickness = new Thickness(1),
                Child = specCanvas
            };

            const int lumW = 18;
            const int lumH = specH;
            var lumBmp = new WriteableBitmap(lumW, lumH, 96, 96, PixelFormats.Bgr32, null);
            var lumCanvas = new Canvas { Width = lumW + 9, Height = lumH, Background = Brushes.Transparent, Cursor = Cursors.SizeNS };
            var lumImg = new Image { Source = lumBmp, Width = lumW, Height = lumH, IsHitTestVisible = false };
            var lumFrame = new Border
            {
                Width = lumW + 2,
                Height = lumH + 2,
                BorderBrush = BrushFromHex(_theme.FrameBorder, 145),
                BorderThickness = new Thickness(1),
                Child = lumImg,
                IsHitTestVisible = false
            };
            Canvas.SetLeft(lumFrame, 0);
            Canvas.SetTop(lumFrame, -1);
            var lumArrow = new Polygon
            {
                Points = new PointCollection(new[] { new Point(0, 4), new Point(7, 0), new Point(7, 8) }),
                Fill = BrushFromHex(_theme.TitleFg),
                IsHitTestVisible = false
            };
            Canvas.SetLeft(lumArrow, lumW + 2.5);
            lumCanvas.Children.Add(lumFrame);
            lumCanvas.Children.Add(lumArrow);

            Grid.SetColumn(specBorder, 0);
            Grid.SetColumn(lumCanvas, 2);
            specRow.Children.Add(specBorder);
            specRow.Children.Add(lumCanvas);
            rightStack.Children.Add(specRow);

            // Bottom readout row inside right panel: New/Current comparison + Hex + HSL/RGB
            var infoGrid = new Grid();
            infoGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            infoGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
            infoGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var cmpStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            cmpStack.Children.Add(new TextBlock { Text = "New", FontFamily = _appFont, FontSize = 7.0, Foreground = BrushFromHex(_theme.MutedFg), HorizontalAlignment = HorizontalAlignment.Center });
            var newSwatch = new Border { Width = 44, Height = 19, Background = BrushFromHex(origHex), BorderBrush = BrushFromHex(_theme.FrameBorder, 145), BorderThickness = new Thickness(1, 1, 1, 0), CornerRadius = new CornerRadius(3, 3, 0, 0) };
            var oldSwatch = new Border { Width = 44, Height = 19, Background = BrushFromHex(origHex), BorderBrush = BrushFromHex(_theme.FrameBorder, 145), BorderThickness = new Thickness(1, 0, 1, 1), CornerRadius = new CornerRadius(0, 0, 3, 3), Cursor = Cursors.Hand, ToolTip = "Click to restore Current color" };
            oldSwatch.MouseLeftButtonDown += (s, e) =>
            {
                e.Handled = true;
                double oh, os, ol;
                HexToHsl(origHex, out oh, out os, out ol);
                if (applyHsl != null) applyHsl(oh, os, ol, true);
            };
            cmpStack.Children.Add(newSwatch);
            cmpStack.Children.Add(oldSwatch);
            cmpStack.Children.Add(new TextBlock { Text = "Current", FontFamily = _appFont, FontSize = 7.0, Foreground = BrushFromHex(_theme.MutedFg), HorizontalAlignment = HorizontalAlignment.Center });

            var numStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            var hexRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 4) };
            hexRow.Children.Add(new TextBlock { Text = "Hex:", FontFamily = _appFont, FontSize = 7.7, Foreground = BrushFromHex(_theme.MutedFg), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 5, 0) });
            var hexBox = new TextBox
            {
                Width = 68,
                Height = 18,
                FontFamily = new FontFamily("Consolas"),
                FontSize = 8.4,
                Padding = new Thickness(3, 1, 3, 1),
                Background = new SolidColorBrush(Color.FromArgb(230, _theme.FrameRgb.R, _theme.FrameRgb.G, _theme.FrameRgb.B)),
                Foreground = BrushFromHex(_theme.TitleFg),
                CaretBrush = BrushFromHex(_theme.TitleFg),
                BorderBrush = BrushFromHex(_theme.FrameBorder, 140),
                BorderThickness = new Thickness(0.9),
                Text = origHex
            };
            hexRow.Children.Add(hexBox);
            numStack.Children.Add(hexRow);

            var hslReadout = new TextBlock { FontFamily = new FontFamily("Consolas"), FontSize = 7.6, Foreground = BrushFromHex(_theme.MutedFg, 220), Margin = new Thickness(0, 1, 0, 1) };
            var rgbReadout = new TextBlock { FontFamily = new FontFamily("Consolas"), FontSize = 7.6, Foreground = BrushFromHex(_theme.MutedFg, 220) };
            numStack.Children.Add(hslReadout);
            numStack.Children.Add(rgbReadout);

            Grid.SetColumn(cmpStack, 0);
            Grid.SetColumn(numStack, 2);
            infoGrid.Children.Add(cmpStack);
            infoGrid.Children.Add(numStack);
            rightStack.Children.Add(infoGrid);
            rightBox.Child = rightStack;

            Grid.SetColumn(leftBox, 0);
            Grid.SetColumn(rightBox, 2);
            mainGrid.Children.Add(leftBox);
            mainGrid.Children.Add(rightBox);
            root.Children.Add(mainGrid);

            bool suppressHexBox = false;
            Action redrawLumStrip = () =>
            {
                byte[] lBuf = new byte[lumW * lumH * 4];
                for (int y = 0; y < lumH; y++)
                {
                    double lv = 1.0 - (y / (double)(lumH - 1));
                    byte r8, g8, b8;
                    HslToRgbBytes(curH, curS, lv, out r8, out g8, out b8);
                    for (int x = 0; x < lumW; x++)
                    {
                        int idx = (y * lumW + x) * 4;
                        lBuf[idx] = b8; lBuf[idx + 1] = g8; lBuf[idx + 2] = r8; lBuf[idx + 3] = 255;
                    }
                }
                lumBmp.WritePixels(new Int32Rect(0, 0, lumW, lumH), lBuf, lumW * 4, 0);
            };

            applyHsl = (h, s, l, notify) =>
            {
                curH = ((h % 360.0) + 360.0) % 360.0;
                curS = Math.Max(0.0, Math.Min(1.0, s));
                curL = Math.Max(0.0, Math.Min(1.0, l));
                byte r8, g8, b8;
                HslToRgbBytes(curH, curS, curL, out r8, out g8, out b8);
                selectedHex = RgbToHex(r8, g8, b8);

                double sx = (curH / 360.0) * (specW - 1);
                double sy = (1.0 - curS) * (specH - 1);
                crossH1.X1 = sx - 6; crossH1.X2 = sx + 6; crossH1.Y1 = sy; crossH1.Y2 = sy;
                crossV1.X1 = sx; crossV1.X2 = sx; crossV1.Y1 = sy - 6; crossV1.Y2 = sy + 6;
                Canvas.SetLeft(crossRing, sx - 3.5);
                Canvas.SetTop(crossRing, sy - 3.5);

                double ly = (1.0 - curL) * (lumH - 1);
                Canvas.SetTop(lumArrow, ly - 4.0);
                redrawLumStrip();

                newSwatch.Background = BrushFromHex(selectedHex);
                suppressHexBox = true;
                hexBox.Text = selectedHex;
                suppressHexBox = false;
                hslReadout.Text = string.Format("H:{0,3}  S:{1,3}%  L:{2,3}%", (int)Math.Round(curH), (int)Math.Round(curS * 100), (int)Math.Round(curL * 100));
                rgbReadout.Text = string.Format("R:{0,3}  G:{1,3}  B:{2,3}", r8, g8, b8);
                if (notify && onLivePreview != null) onLivePreview(selectedHex);
            };

            bool dragSpec = false;
            Action<Point> pickSpec = (pt) =>
            {
                double x = Math.Max(0, Math.Min(specW - 1, pt.X));
                double y = Math.Max(0, Math.Min(specH - 1, pt.Y));
                hexSelectionRing.Visibility = Visibility.Collapsed;
                applyHsl((x / (specW - 1)) * 360.0, 1.0 - (y / (specH - 1)), curL, true);
            };
            specCanvas.MouseLeftButtonDown += (s, e) => { e.Handled = true; dragSpec = true; specCanvas.CaptureMouse(); pickSpec(e.GetPosition(specCanvas)); };
            specCanvas.MouseMove += (s, e) => { if (dragSpec) pickSpec(e.GetPosition(specCanvas)); };
            specCanvas.MouseLeftButtonUp += (s, e) => { if (dragSpec) { dragSpec = false; specCanvas.ReleaseMouseCapture(); } };

            bool dragLum = false;
            Action<Point> pickLum = (pt) =>
            {
                double y = Math.Max(0, Math.Min(lumH - 1, pt.Y));
                applyHsl(curH, curS, 1.0 - (y / (lumH - 1)), true);
            };
            lumCanvas.MouseLeftButtonDown += (s, e) => { e.Handled = true; dragLum = true; lumCanvas.CaptureMouse(); pickLum(e.GetPosition(lumCanvas)); };
            lumCanvas.MouseMove += (s, e) => { if (dragLum) pickLum(e.GetPosition(lumCanvas)); };
            lumCanvas.MouseLeftButtonUp += (s, e) => { if (dragLum) { dragLum = false; lumCanvas.ReleaseMouseCapture(); } };

            hexBox.TextChanged += (s, e) =>
            {
                if (suppressHexBox) return;
                string raw = (hexBox.Text ?? "").Trim();
                if (!raw.StartsWith("#")) raw = "#" + raw;
                if (Regex.IsMatch(raw, "^#[0-9A-Fa-f]{6}$"))
                {
                    double nh, ns, nl;
                    HexToHsl(raw, out nh, out ns, out nl);
                    applyHsl(nh, ns, nl, true);
                }
            };

            // Footer buttons: OK / Cancel
            var foot = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            var cancelBtn = new Button
            {
                Content = "Cancel",
                FontFamily = _appFont,
                FontSize = 8.2,
                Padding = new Thickness(12, 3, 12, 3),
                Margin = new Thickness(0, 0, 6, 0),
                Background = new SolidColorBrush(Color.FromArgb(185, _theme.KbRgb.R, _theme.KbRgb.G, _theme.KbRgb.B)),
                Foreground = BrushFromHex(_theme.MutedFg, 225),
                BorderBrush = BrushFromHex(_theme.FrameBorder, 115),
                BorderThickness = new Thickness(0.9),
                Cursor = Cursors.Hand
            };
            var okBtn = new Button
            {
                Content = "OK",
                FontFamily = _appFont,
                FontSize = 8.2,
                FontWeight = FontWeights.Bold,
                Padding = new Thickness(16, 3, 16, 3),
                Background = BrushFromHex(_theme.CtrlBadgeBg, 235),
                Foreground = BrushFromHex(_theme.CtrlBadgeFg),
                BorderBrush = BrushFromHex(_theme.CtrlBorder, 200),
                BorderThickness = new Thickness(1.0),
                Cursor = Cursors.Hand
            };
            cancelBtn.Click += (s, e) => { accepted = false; dlg.Close(); };
            okBtn.Click += (s, e) => { accepted = true; dlg.Close(); };
            foot.Children.Add(cancelBtn);
            foot.Children.Add(okBtn);
            root.Children.Add(foot);

            applyHsl(curH, curS, curL, false);
            outer.Child = root;
            dlg.Content = outer;
            dlg.KeyDown += (s, e) => { if (e.Key == Key.Escape) { accepted = false; dlg.Close(); } else if (e.Key == Key.Enter) { accepted = true; dlg.Close(); } };
            dlg.ShowDialog();

            if (!accepted)
            {
                if (onLivePreview != null) onLivePreview(origHex);
                return null;
            }
            return selectedHex;
        }

        private void UpdateTwistHomeButtons()
        {
            if (_twistHomeRow == null) return;
            _twistHomeRow.Children.Clear();
            if (!_devModeUnlocked)
            {
                _twistHomeRow.Visibility = Visibility.Collapsed;
                return;
            }
            Func<string, string, bool, Action, Border> mkTwistBtn = (label, tip, isActive, onClick) =>
            {
                var tb = new TextBlock
                {
                    Text = label,
                    FontFamily = _appFont,
                    FontSize = 7.4,
                    FontWeight = FontWeights.Bold,
                    Foreground = isActive ? BrushFromHex("#FEF08A") : BrushFromHex(_theme.MutedFg, 220),
                    VerticalAlignment = VerticalAlignment.Center
                };
                var bd = new Border
                {
                    CornerRadius = new CornerRadius(3.5),
                    BorderThickness = new Thickness(0.85),
                    BorderBrush = isActive ? BrushFromHex("#FACC15", 205) : BrushFromHex(_theme.FrameBorder, 105),
                    Background = new SolidColorBrush(Color.FromArgb(isActive ? (byte)230 : (byte)175, _theme.KbRgb.R, _theme.KbRgb.G, _theme.KbRgb.B)),
                    Padding = new Thickness(5, 1.4, 5, 1.4),
                    Margin = new Thickness(3, 0, 0, 0),
                    Cursor = Cursors.Hand,
                    ToolTip = tip,
                    Child = tb
                };
                bd.MouseLeftButtonDown += (s, e) => { e.Handled = true; onClick(); };
                return bd;
            };

            if (_twistShuffleBtnEnabled)
            {
                _twistHomeRow.Children.Add(mkTwistBtn("🎲", "Mystery Shuffle: play a random sound from your board!", false, () =>
                {
                    if (_items == null || _items.Count == 0) return;
                    var rng = new Random();
                    var pick = _items[rng.Next(_items.Count)];
                    PlayKeybindItem(pick);
                    ShowHeaderStatus("🎲 " + GetDisplayLabel(pick), "#FDE047", 2000);
                }));
            }
            if (_twistCrtEnabled)
            {
                _twistHomeRow.Children.Add(mkTwistBtn("CRT", "Toggle Retro CRT Scanlines overlay", _twistCrtActive, () =>
                {
                    _twistCrtActive = !_twistCrtActive;
                    UpdateTwistEffectsVisual();
                    UpdateTwistHomeButtons();
                    SaveUiState();
                }));
            }
            if (_twistRainbowEnabled)
            {
                _twistHomeRow.Children.Add(mkTwistBtn("✦", "Toggle Prism Iridescent Border Shimmer", _twistRainbowActive, () =>
                {
                    _twistRainbowActive = !_twistRainbowActive;
                    UpdateTwistEffectsVisual();
                    UpdateTwistHomeButtons();
                    SaveUiState();
                }));
            }
            _twistHomeRow.Visibility = _twistHomeRow.Children.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        private void UpdateTwistEffectsVisual()
        {
            bool showCrt = _devModeUnlocked && _twistCrtEnabled && _twistCrtActive;
            if (_crtOverlay != null)
                _crtOverlay.Visibility = showCrt ? Visibility.Visible : Visibility.Collapsed;

            bool runRainbow = _devModeUnlocked && _twistRainbowEnabled && _twistRainbowActive;
            if (runRainbow)
            {
                if (_twistTimer == null)
                {
                    _twistTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(90) };
                    _twistTimer.Tick += (s, e) =>
                    {
                        if (!(_devModeUnlocked && _twistRainbowEnabled && _twistRainbowActive))
                        {
                            _twistTimer.Stop();
                            return;
                        }
                        _twistHuePhase = (_twistHuePhase + 3.5) % 360.0;
                        string shimmerHex = HslToHex(_twistHuePhase, 0.52, 0.64);
                        if (_rootBorder != null) _rootBorder.BorderBrush = BrushFromHex(shimmerHex, 175);
                        if (_titleText != null) _titleText.Foreground = BrushFromHex(HslToHex((_twistHuePhase + 25.0) % 360.0, 0.35, 0.86));
                    };
                }
                if (!_twistTimer.IsEnabled) _twistTimer.Start();
            }
            else
            {
                if (_twistTimer != null && _twistTimer.IsEnabled) _twistTimer.Stop();
                if (_rootBorder != null && _theme != null)
                {
                    string effFrameBorder = GetDevHex("FrameBorder", _theme.FrameBorder);
                    _rootBorder.BorderBrush = _isGhostLocked ? LightenHex(effFrameBorder, 32, 165) : BrushFromHex(effFrameBorder, 115);
                }
                if (_titleText != null && _theme != null)
                    _titleText.Foreground = BrushFromHex(GetDevHex("TitleFg", _theme.TitleFg));
            }
        }

        private void GetItemModifierColors(KeybindItem item, out string bgHex, out string bdHex, out string badgeBgHex, out string badgeFgHex)
        {
            string devKey = null;
            if (item != null && item.ModifierGroup == "CTRL")
            {
                devKey = "Ctrl";
                bgHex = _theme.CtrlCardBg; bdHex = _theme.CtrlBorder;
                badgeBgHex = _theme.CtrlBadgeBg; badgeFgHex = _theme.CtrlBadgeFg;
            }
            else if (item != null && item.ModifierGroup == "SHIFT")
            {
                devKey = "Shift";
                bgHex = _theme.ShiftCardBg; bdHex = _theme.ShiftBorder;
                badgeBgHex = _theme.ShiftBadgeBg; badgeFgHex = _theme.ShiftBadgeFg;
            }
            else if (item != null && item.ModifierGroup == "ALT")
            {
                devKey = "Alt";
                bgHex = _theme.AltCardBg ?? _theme.OtherCardBg;
                bdHex = _theme.AltBorder ?? _theme.OtherBorder;
                badgeBgHex = _theme.AltBadgeBg ?? _theme.OtherBadgeBg;
                badgeFgHex = _theme.AltBadgeFg ?? _theme.OtherBadgeFg;
            }
            else
            {
                devKey = "Other";
                bgHex = _theme.OtherCardBg; bdHex = _theme.OtherBorder;
                badgeBgHex = _theme.OtherBadgeBg; badgeFgHex = _theme.OtherBadgeFg;
            }
            string customHex = GetDevHex(devKey, null);
            if (!string.IsNullOrEmpty(customHex))
            {
                double h, s, l;
                HexToHsl(customHex, out h, out s, out l);
                bgHex = HslToHex(h, Math.Min(0.88, s * 0.80), Math.Max(0.05, Math.Min(0.34, l * 0.30)));
                bdHex = customHex;
                badgeBgHex = HslToHex(h, Math.Min(0.92, s * 0.86), Math.Max(0.08, Math.Min(0.42, l * 0.44)));
                badgeFgHex = HslToHex(h, Math.Min(0.88, s * 0.90), Math.Max(0.68, Math.Min(0.95, l + 0.30)));
            }
        }

        private void LayoutPhysicalKeycapGeometry(KeybindItem item)
        {
            if (item == null || !item.IsPhysicalKeycap || item.KeycapCanvasHost == null || item.KeycapWallCanvas == null) return;
            double iw = item.KeycapCanvasHost.ActualWidth;
            double ih = item.KeycapCanvasHost.ActualHeight;
            if (iw < 18 || ih < 18) return;

            double ts = Math.Max(0.60, Math.Min(1.0, _tileSizeScale));
            double sideFactor = 0.090;
            double botFactor = 0.135;
            double topBase = 12.0;
            switch (_keycapShapeVariant)
            {
                case 1: sideFactor = 0.092; botFactor = 0.138; topBase = 12.0; break; // Soft
                case 2: sideFactor = 0.078; botFactor = 0.122; topBase = 11.8; break; // Crisp
                case 3: sideFactor = 0.074; botFactor = 0.112; topBase = 11.4; break; // Slim
                case 4: sideFactor = 0.104; botFactor = 0.154; topBase = 12.4; break; // Sculpted
                case 5: sideFactor = 0.068; botFactor = 0.105; topBase = 11.6; break; // Flat
            }

            if (_classicKbKeycaps)
            {
                topBase = 5.5;
                botFactor = Math.Max(botFactor, 0.155);
            }

            double fontClamp = Math.Max(0.92, Math.Min(1.22, _cardFontScale));
            double baseTopH = _classicKbKeycaps
                ? Math.Max(4.0, Math.Round(topBase * fontClamp * ts, 1))
                : Math.Max(7.0, Math.Round(topBase * fontClamp * ts, 1));
            double sideW = Math.Max(2.2, Math.Min(8.5, Math.Round(iw * sideFactor, 1)));
            double baseBotH = Math.Max(2.8, Math.Min(12.2, Math.Round(ih * botFactor, 1)));

            double pressDy = item.IsPlaying ? (_classicKbKeycaps ? 2.8 : 2.0) : 0.0;
            bool peekHidden = _hoverPeekHidden && item == _hoveredCardItem;
            bool showBotKey = !_hideHoverKeyOverlay && !item.IsPlaying && item.IsHovered && !peekHidden && !string.IsNullOrEmpty(item.ExpandedHoverKey);
            double curTop = baseTopH + pressDy * 0.5;
            double curBot = item.IsPlaying ? Math.Max(2.6, baseBotH - pressDy) : (showBotKey ? Math.Max(baseBotH, 11.2) : baseBotH);

            double ix0 = sideW;
            double iy0 = curTop;
            double ix1 = Math.Max(ix0 + 4.0, iw - sideW);
            double iy1 = Math.Max(iy0 + 4.0, ih - curBot);

            double outerR = GetKeycapOuterRadius();
            double dishR = GetKeycapDishRadius();
            double clipR = Math.Max(1.2, outerR - 1.3);
            if (item.Card != null) item.Card.CornerRadius = new CornerRadius(outerR);
            if (item.KeycapDish != null) item.KeycapDish.CornerRadius = new CornerRadius(dishR);

            item.KeycapWallCanvas.Width = iw;
            item.KeycapWallCanvas.Height = ih;
            item.KeycapCanvasHost.Clip = new RectangleGeometry(new Rect(0, 0, iw, ih), clipR, clipR);

            item.KeycapTopWall.Points = new PointCollection { new Point(0, 0), new Point(iw, 0), new Point(ix1, iy0), new Point(ix0, iy0) };
            item.KeycapLeftWall.Points = new PointCollection { new Point(0, 0), new Point(ix0, iy0), new Point(ix0, iy1), new Point(0, ih) };
            item.KeycapRightWall.Points = new PointCollection { new Point(iw, 0), new Point(iw, ih), new Point(ix1, iy1), new Point(ix1, iy0) };
            item.KeycapBotWall.Points = new PointCollection { new Point(0, ih), new Point(ix0, iy1), new Point(ix1, iy1), new Point(iw, ih) };

            item.KeycapMiterTL.X1 = 0; item.KeycapMiterTL.Y1 = 0; item.KeycapMiterTL.X2 = ix0; item.KeycapMiterTL.Y2 = iy0;
            item.KeycapMiterTR.X1 = iw; item.KeycapMiterTR.Y1 = 0; item.KeycapMiterTR.X2 = ix1; item.KeycapMiterTR.Y2 = iy0;
            item.KeycapMiterBL.X1 = 0; item.KeycapMiterBL.Y1 = ih; item.KeycapMiterBL.X2 = ix0; item.KeycapMiterBL.Y2 = iy1;
            item.KeycapMiterBR.X1 = iw; item.KeycapMiterBR.Y1 = ih; item.KeycapMiterBR.X2 = ix1; item.KeycapMiterBR.Y2 = iy1;

            item.KeycapSpecLine.X1 = Math.Max(2.0, clipR * 0.65); item.KeycapSpecLine.Y1 = 0.7;
            item.KeycapSpecLine.X2 = Math.Max(4.0, iw - Math.Max(2.0, clipR * 0.65)); item.KeycapSpecLine.Y2 = 0.7;

            item.KeycapTopSlot.Height = curTop;
            double topPadX = Math.Max(1.5, sideW - 3.0);
            item.KeycapTopSlot.Padding = new Thickness(topPadX, 0, topPadX, 0);
            item.KeycapDish.Margin = new Thickness(ix0, iy0, sideW, curBot);
            var dishGrid = item.KeycapDish.Child as UIElement;
            if (dishGrid != null)
            {
                double dw = Math.Max(1.0, (ix1 - ix0) - 1.7);
                double dh = Math.Max(1.0, (iy1 - iy0) - 1.7);
                double innerDishClipR = Math.Max(0.8, dishR - 0.7);
                dishGrid.Clip = new RectangleGeometry(new Rect(0, 0, dw, dh), innerDishClipR, innerDishClipR);
            }
            if (item.BotHoverOverlaySlot != null)
                item.BotHoverOverlaySlot.Height = curBot;
        }

        private void ApplyPhysicalKeycapVisualState(KeybindItem item)
        {
            bool opaque = IsOpaqueTheme();
            byte wallA = opaque ? (byte)255 : (byte)242;
            Color darkVoid = Color.FromRgb(4, 7, 14);
            Color lightHi = Color.FromRgb(226, 232, 240);

            string cardBgHex;
            string accentBorderHex;
            string dummyBadgeBg;
            string badgeFgHex;
            GetItemModifierColors(item, out cardBgHex, out accentBorderHex, out dummyBadgeBg, out badgeFgHex);

            Color baseCol = (Color)ColorConverter.ConvertFromString(cardBgHex);
            Color accCol = (Color)ColorConverter.ConvertFromString(accentBorderHex);
            Color badgeFgCol = (Color)ColorConverter.ConvertFromString(badgeFgHex);
            Color macroIdleCol = ColorLuminance(badgeFgCol) >= ColorLuminance(accCol) ? badgeFgCol : accCol;
            if (ColorLuminance(macroIdleCol) < 0.35) macroIdleCol = lightHi;

            if (item.IsPlaying)
            {
                bool useBlueBar = !_disableProgressBar && !_classicTimerBar;
                if (!_classicGlassyActive)
                {
                    bool lightBase = ColorLuminance(baseCol) > 0.62;
                    Color flatDish = useBlueBar
                        ? (lightBase ? MixColor(baseCol, accCol, 0.14, 255) : MixColor(baseCol, darkVoid, 0.28, 255))
                        : MixColor(baseCol, accCol, 0.44, 255);
                    Color flatWallTop = useBlueBar
                        ? MixColor(baseCol, Color.FromRgb(56, 189, 248), 0.22, 255)
                        : MixColor(baseCol, accCol, 0.28, 255);
                    Color flatWallBot = MixColor(baseCol, darkVoid, 0.56, 255);
                    var dishBrush = new SolidColorBrush(flatDish); dishBrush.Freeze();
                    var wallTopBrush = new SolidColorBrush(flatWallTop); wallTopBrush.Freeze();
                    var wallBotBrush = new SolidColorBrush(flatWallBot); wallBotBrush.Freeze();
                    string rimHex = useBlueBar ? "#38BDF8" : accentBorderHex;

                    item.Card.Background = BrushFromHex("#04070E", 255);
                    item.Card.BorderBrush = BrushFromHex(rimHex, 255);
                    item.Card.BorderThickness = new Thickness(1.4);
                    item.Card.Opacity = 1.0;
                    item.Card.Effect = null;

                    item.KeycapTopWall.Fill = wallTopBrush;
                    item.KeycapLeftWall.Fill = wallTopBrush;
                    item.KeycapRightWall.Fill = wallBotBrush;
                    item.KeycapBotWall.Fill = wallBotBrush;

                    item.KeycapDish.Background = dishBrush;
                    item.KeycapDish.BorderBrush = BrushFromHex(rimHex, 235);

                    Color rimCol = (Color)ColorConverter.ConvertFromString(rimHex);
                    var mHi = new SolidColorBrush(Color.FromArgb(120, rimCol.R, rimCol.G, rimCol.B)); mHi.Freeze();
                    var mDk = new SolidColorBrush(Color.FromArgb(140, 4, 7, 14)); mDk.Freeze();
                    item.KeycapMiterTL.Stroke = mHi;
                    item.KeycapMiterTR.Stroke = mDk;
                    item.KeycapMiterBL.Stroke = mDk;
                    item.KeycapMiterBR.Stroke = mDk;
                    item.KeycapSpecLine.Stroke = new SolidColorBrush(Color.FromArgb(140, 255, 255, 255));

                    item.KeyText.Foreground = lightBase ? BrushFromHex("#0F172A") : Brushes.White;
                    item.NameText.Foreground = lightBase ? BrushFromHex("#0F172A") : Brushes.White;
                    item.NameText.FontWeight = FontWeights.Bold;
                }
                else
                {
                    Color p1 = _theme.PlayGrad1;
                    Color p2 = _theme.PlayGrad2;
                    Color playRim = (Color)ColorConverter.ConvertFromString(_theme.PlayBorder);

                    item.Card.Background = BrushFromHex("#04070E", 255);
                    item.Card.BorderBrush = BrushFromHex(_theme.PlayBorder, 255);
                    item.Card.BorderThickness = new Thickness(1.4);
                    item.Card.Opacity = 1.0;
                    item.Card.Effect = new DropShadowEffect { Color = _theme.PlayGlow, BlurRadius = 11, ShadowDepth = 0, Opacity = 0.9 };

                    Color topWall1 = MixColor(p1, darkVoid, 0.24, 255);
                    Color topWall2 = MixColor(p2, darkVoid, 0.42, 255);
                    item.KeycapTopWall.Fill = MakeKeycapGrad(topWall1, topWall2, true);
                    item.KeycapLeftWall.Fill = MakeKeycapGrad(MixColor(p1, darkVoid, 0.34, 255), MixColor(p2, darkVoid, 0.50, 255), false);
                    item.KeycapRightWall.Fill = MakeKeycapGrad(MixColor(p2, darkVoid, 0.54, 255), MixColor(p2, darkVoid, 0.74, 255), false);
                    item.KeycapBotWall.Fill = MakeKeycapGrad(MixColor(p2, darkVoid, 0.56, 255), MixColor(p2, darkVoid, 0.80, 255), true);

                    item.KeycapDish.Background = MakeKeycapGrad(MixColor(p1, p2, 0.15, 255), MixColor(p2, p1, 0.10, 255), true);
                    item.KeycapDish.BorderBrush = BrushFromHex(_theme.PlayBorder, 225);

                    var mHi = new SolidColorBrush(Color.FromArgb(145, playRim.R, playRim.G, playRim.B)); mHi.Freeze();
                    var mDk = new SolidColorBrush(Color.FromArgb(120, 4, 7, 14)); mDk.Freeze();
                    item.KeycapMiterTL.Stroke = mHi;
                    item.KeycapMiterTR.Stroke = mDk;
                    item.KeycapMiterBL.Stroke = mDk;
                    item.KeycapMiterBR.Stroke = mDk;
                    item.KeycapSpecLine.Stroke = new SolidColorBrush(Color.FromArgb(205, 255, 255, 255));

                    item.KeyText.Foreground = ColorLuminance(topWall1) > 0.55 ? BrushFromHex(_theme.PlayNameFg) : Brushes.White;
                    item.NameText.Foreground = BrushFromHex(_theme.PlayNameFg);
                    item.NameText.FontWeight = FontWeights.Bold;
                }

                if (_disableProgressBar)
                {
                    item.ProgressFill.Visibility = Visibility.Collapsed;
                    item.ProgressFill.Width = 0;
                }
                else if (_classicTimerBar)
                {
                    item.ProgressFill.VerticalAlignment = VerticalAlignment.Bottom;
                    item.ProgressFill.Height = 2.4;
                    item.ProgressFill.Margin = new Thickness(0);
                    item.ProgressFill.CornerRadius = new CornerRadius(1.0);
                    item.ProgressFill.BorderThickness = new Thickness(0);
                    item.ProgressFill.BorderBrush = null;
                    item.ProgressFill.Background = _classicGlassyActive
                        ? BrushFromHex(_theme.PlayBorder, 250)
                        : BrushFromHex(accentBorderHex, 250);
                    item.ProgressFill.Visibility = Visibility.Visible;
                }
                else
                {
                    // Clean flat light-blue sliding fill bar across the entire pressed keycap face
                    item.ProgressFill.VerticalAlignment = VerticalAlignment.Stretch;
                    item.ProgressFill.Height = double.NaN;
                    item.ProgressFill.Margin = new Thickness(0);
                    item.ProgressFill.CornerRadius = new CornerRadius(2.4, 0, 0, 2.4);
                    item.ProgressFill.Background = BrushFromHex(GetDevHex("PlayBar", "#38BDF8"), 168);
                    item.ProgressFill.BorderBrush = BrushFromHex(GetDevHex("PlayBar", "#7DD3FC"), 245);
                    item.ProgressFill.BorderThickness = new Thickness(0, 0, 2.0, 0);
                    item.ProgressFill.Visibility = Visibility.Visible;
                    if (item.ProgressInnerGreenBorder != null)
                        item.ProgressInnerGreenBorder.Visibility = item.PlayingCappedLength ? Visibility.Visible : Visibility.Collapsed;
                }
                if (item.BotHoverOverlaySlot != null) item.BotHoverOverlaySlot.Visibility = Visibility.Collapsed;
            }
            else
            {
                bool hovered = _clickToPlay && item.IsHovered;
                bool peekHidden = _hoverPeekHidden && item == _hoveredCardItem;
                bool showBotOverlay = !_hideHoverKeyOverlay && item.IsHovered && !peekHidden && !string.IsNullOrEmpty(item.ExpandedHoverKey);
                Color tintedBase = MixColor(baseCol, accCol, 0.16, wallA);

                // Ultra-subtle whisper hover outer border (~15% tint so the keycap face does the talking)
                Color hoverRimCol = MixColor(Color.FromRgb(10, 14, 22), accCol, 0.16, opaque ? (byte)195 : (byte)120);
                var hoverRimBr = new SolidColorBrush(hoverRimCol); hoverRimBr.Freeze();
                item.Card.Background = BrushFromHex("#04070E", opaque ? (byte)255 : (byte)230);
                item.Card.BorderBrush = hovered
                    ? hoverRimBr
                    : new SolidColorBrush(Color.FromArgb(opaque ? (byte)255 : (byte)225, 4, 8, 16));
                item.Card.BorderThickness = new Thickness(1.0);
                item.Card.Effect = null;

                Color top1 = hovered ? MixColor(tintedBase, accCol, 0.10, wallA) : MixColor(tintedBase, lightHi, 0.08, wallA);
                Color top2 = MixColor(tintedBase, darkVoid, hovered ? 0.16 : 0.22, wallA);
                Color left1 = MixColor(tintedBase, lightHi, 0.11, wallA);
                Color left2 = MixColor(tintedBase, darkVoid, 0.10, wallA);
                Color right1 = MixColor(tintedBase, darkVoid, 0.30, wallA);
                Color right2 = MixColor(tintedBase, darkVoid, 0.56, wallA);
                Color bot1 = MixColor(tintedBase, darkVoid, 0.42, wallA);
                Color bot2 = MixColor(tintedBase, darkVoid, 0.72, wallA);
                Color dish1 = MixColor(tintedBase, darkVoid, 0.08, wallA);
                Color dish2 = MixColor(tintedBase, lightHi, 0.07, wallA);

                item.KeycapTopWall.Fill = MakeKeycapGrad(top1, top2, true);
                item.KeycapLeftWall.Fill = MakeKeycapGrad(left1, left2, false);
                item.KeycapRightWall.Fill = MakeKeycapGrad(right1, right2, false);
                item.KeycapBotWall.Fill = MakeKeycapGrad(bot1, bot2, true);

                if (hovered)
                {
                    var flatHoverDish = new SolidColorBrush(MixColor(tintedBase, accCol, 0.11, wallA));
                    flatHoverDish.Freeze();
                    item.KeycapDish.Background = flatHoverDish;
                    item.KeycapDish.BorderBrush = new SolidColorBrush(Color.FromArgb(128, accCol.R, accCol.G, accCol.B));
                }
                else
                {
                    item.KeycapDish.Background = MakeKeycapGrad(dish1, dish2, true);
                    item.KeycapDish.BorderBrush = new SolidColorBrush(Color.FromArgb(115, accCol.R, accCol.G, accCol.B));
                }

                var mHi = new SolidColorBrush(Color.FromArgb(85, lightHi.R, lightHi.G, lightHi.B)); mHi.Freeze();
                var mDk = new SolidColorBrush(Color.FromArgb(165, 2, 6, 23)); mDk.Freeze();
                item.KeycapMiterTL.Stroke = mHi;
                item.KeycapMiterTR.Stroke = mDk;
                item.KeycapMiterBL.Stroke = mDk;
                item.KeycapMiterBR.Stroke = mDk;
                item.KeycapSpecLine.Stroke = hovered
                    ? new SolidColorBrush(Color.FromArgb(100, lightHi.R, lightHi.G, lightHi.B))
                    : new SolidColorBrush(Color.FromArgb(95, lightHi.R, lightHi.G, lightHi.B));

                Color crispMacroCol = MixColor(macroIdleCol, Colors.White, 0.48, 255);
                var mBr = new SolidColorBrush(crispMacroCol); mBr.Freeze();
                item.KeyText.Foreground = mBr;
                item.NameText.Foreground = BrushFromHex(_theme.IdleNameFg, 240);
                item.NameText.FontWeight = FontWeights.Bold;
                item.ProgressFill.Visibility = Visibility.Collapsed;
                item.ProgressFill.Width = 0;
                if (item.ProgressInnerGreenBorder != null)
                    item.ProgressInnerGreenBorder.Visibility = Visibility.Collapsed;
                if (item.BotHoverOverlaySlot != null && item.BotHoverOverlayText != null)
                {
                    item.BotHoverOverlayText.Foreground = mBr;
                    item.BotHoverOverlaySlot.Background = new SolidColorBrush(Color.FromArgb(opaque ? (byte)155 : (byte)128, _theme.KbRgb.R, _theme.KbRgb.G, _theme.KbRgb.B));
                    item.BotHoverOverlaySlot.Opacity = 0.86;
                    item.BotHoverOverlaySlot.Visibility = showBotOverlay ? Visibility.Visible : Visibility.Collapsed;
                }
            }
            LayoutPhysicalKeycapGeometry(item);
        }

        private void ApplyCardVisualState(KeybindItem item)
        {
            if (item.IsPhysicalKeycap)
            {
                ApplyPhysicalKeycapVisualState(item);
                return;
            }
            if (item.IsPlaying)
            {
                bool useBlueBar = !_disableProgressBar && !_classicTimerBar;
                if (!_classicGlassyActive)
                {
                    bool opaque = IsOpaqueTheme();
                    string bgHex, bdHex, badgeBgHex, badgeFgHex;
                    GetItemModifierColors(item, out bgHex, out bdHex, out badgeBgHex, out badgeFgHex);
                    Color baseC = (Color)ColorConverter.ConvertFromString(bgHex);
                    Color accC = (Color)ColorConverter.ConvertFromString(bdHex);
                    bool lightBase = ColorLuminance(baseC) > 0.62;
                    Color darkPressed = Color.FromRgb(6, 11, 22);
                    Color fillC = useBlueBar
                        ? (lightBase ? MixColor(baseC, accC, 0.14, 255) : MixColor(baseC, darkPressed, 0.24, opaque ? (byte)255 : (byte)235))
                        : MixColor(baseC, accC, 0.46, opaque ? (byte)255 : (byte)235);
                    var flatFill = new SolidColorBrush(fillC);
                    flatFill.Freeze();

                    item.Card.Background = flatFill;
                    item.Card.BorderBrush = BrushFromHex(useBlueBar ? "#38BDF8" : bdHex, 255);
                    item.Card.Opacity = 1.0;
                    item.Card.Effect = null;
                    item.KeyBadge.Background = BrushFromHex(badgeBgHex, 240);
                    item.KeyText.Foreground = BrushFromHex(badgeFgHex);
                    item.NameText.Foreground = lightBase ? BrushFromHex("#0F172A") : Brushes.White;
                    item.NameText.FontWeight = FontWeights.Bold;
                }
                else
                {
                    item.Card.Background = GradBrush(_theme.PlayGrad1, _theme.PlayGrad2, 35.0);
                    item.Card.BorderBrush = BrushFromHex(_theme.PlayBorder);
                    item.Card.Opacity = 1.0;
                    item.Card.Effect = new DropShadowEffect { Color = _theme.PlayGlow, BlurRadius = 11, ShadowDepth = 0, Opacity = 0.9 };
                    item.KeyBadge.Background = BrushFromHex(_theme.PlayBadgeBg, 235);
                    item.KeyText.Foreground = BrushFromHex(_theme.PlayBadgeFg);
                    item.NameText.Foreground = BrushFromHex(_theme.PlayNameFg);
                    item.NameText.FontWeight = FontWeights.Bold;
                }

                if (_disableProgressBar)
                {
                    item.ProgressFill.Visibility = Visibility.Collapsed;
                    item.ProgressFill.Width = 0;
                }
                else if (_classicTimerBar)
                {
                    item.ProgressFill.VerticalAlignment = VerticalAlignment.Bottom;
                    item.ProgressFill.Height = 2.0;
                    item.ProgressFill.Margin = new Thickness(0);
                    item.ProgressFill.CornerRadius = new CornerRadius(1.0);
                    item.ProgressFill.BorderThickness = new Thickness(0);
                    item.ProgressFill.BorderBrush = null;
                    item.ProgressFill.Background = BrushFromHex("#FFFFFF", 205);
                    item.ProgressFill.Visibility = Visibility.Visible;
                }
                else
                {
                    // Clean flat light-blue sliding fill bar across the entire playing tile
                    item.ProgressFill.VerticalAlignment = VerticalAlignment.Stretch;
                    item.ProgressFill.Height = double.NaN;
                    item.ProgressFill.Margin = new Thickness(0);
                    item.ProgressFill.CornerRadius = new CornerRadius(4.0, 0, 0, 4.0);
                    item.ProgressFill.Background = BrushFromHex(GetDevHex("PlayBar", "#38BDF8"), 160);
                    item.ProgressFill.BorderBrush = BrushFromHex(GetDevHex("PlayBar", "#7DD3FC"), 245);
                    item.ProgressFill.BorderThickness = new Thickness(0, 0, 2.0, 0);
                    item.ProgressFill.Visibility = Visibility.Visible;
                    if (item.ProgressInnerGreenBorder != null)
                        item.ProgressInnerGreenBorder.Visibility = item.PlayingCappedLength ? Visibility.Visible : Visibility.Collapsed;
                }
                if (item.BotHoverOverlaySlot != null) item.BotHoverOverlaySlot.Visibility = Visibility.Collapsed;
            }
            else
            {
                bool opaque = IsOpaqueTheme();
                byte badgeA = opaque ? (byte)255 : (byte)225;
                string cardBgHex;
                string cardBorderHex;
                string badgeBgHex;
                string badgeFgHex;
                GetItemModifierColors(item, out cardBgHex, out cardBorderHex, out badgeBgHex, out badgeFgHex);
                item.KeyBadge.Background = BrushFromHex(badgeBgHex, badgeA);
                item.KeyText.Foreground = BrushFromHex(badgeFgHex);

                if (_clickToPlay && item.IsHovered)
                {
                    Color bdCol = (Color)ColorConverter.ConvertFromString(cardBorderHex);
                    var softKeyRim = new SolidColorBrush(MixColor(bdCol, Colors.White, 0.04, opaque ? (byte)225 : (byte)124));
                    softKeyRim.Freeze();
                    item.Card.Background = LightenHex(cardBgHex, 14, opaque ? (byte)255 : (byte)184);
                    item.Card.BorderBrush = softKeyRim;
                }
                else
                {
                    item.Card.Background = BrushFromHex(cardBgHex, opaque ? (byte)255 : (byte)172);
                    item.Card.BorderBrush = BrushFromHex(cardBorderHex, opaque ? (byte)215 : (byte)108);
                }
                item.Card.Effect = null;
                item.NameText.Foreground = BrushFromHex(_theme.IdleNameFg);
                item.NameText.FontWeight = FontWeights.SemiBold;
                item.ProgressFill.Visibility = Visibility.Collapsed;
                item.ProgressFill.Width = 0;
                if (item.ProgressInnerGreenBorder != null)
                    item.ProgressInnerGreenBorder.Visibility = Visibility.Collapsed;

                if (item.BotHoverOverlaySlot != null && item.BotHoverOverlayText != null)
                {
                    bool peekHidden = _hoverPeekHidden && item == _hoveredCardItem;
                    bool showBot = !_hideHoverKeyOverlay && !_compactLayeredTiles && item.IsHovered && !peekHidden && !string.IsNullOrEmpty(item.ExpandedHoverKey);
                    if (showBot)
                    {
                        Color accC = (Color)ColorConverter.ConvertFromString(cardBorderHex);
                        Color fgC = (Color)ColorConverter.ConvertFromString(badgeFgHex);
                        Color useC = ColorLuminance(fgC) >= ColorLuminance(accC) ? fgC : accC;
                        useC = MixColor(useC, Colors.White, 0.42, 255);
                        item.BotHoverOverlayText.Foreground = new SolidColorBrush(useC);
                        item.BotHoverOverlaySlot.Background = new SolidColorBrush(Color.FromArgb(opaque ? (byte)165 : (byte)138, _theme.KbRgb.R, _theme.KbRgb.G, _theme.KbRgb.B));
                        item.BotHoverOverlaySlot.Opacity = 0.88;
                        item.BotHoverOverlaySlot.Visibility = Visibility.Visible;
                    }
                    else
                    {
                        item.BotHoverOverlaySlot.Visibility = Visibility.Collapsed;
                    }
                }
            }
            ApplyCompactChipFlip(item);
        }

        private void SetupTrayIcon()
        {
            try
            {
                _trayIcon = new Forms.NotifyIcon();
                string exePath = Assembly.GetExecutingAssembly().Location;
                if (_trayIcoFrame != null)
                {
                    IntPtr hTray = CreateHiconFromFrame(_trayIcoFrame);
                    if (hTray != IntPtr.Zero)
                    {
                        try
                        {
                            using (var tmpIco = System.Drawing.Icon.FromHandle(hTray))
                                _trayIcon.Icon = (System.Drawing.Icon)tmpIco.Clone();
                        }
                        finally { DestroyIcon(hTray); }
                    }
                }
                if (_trayIcon.Icon == null)
                    _trayIcon.Icon = System.Drawing.Icon.ExtractAssociatedIcon(exePath);
                _trayIcon.Text = "Key HUD";
                _trayIcon.Visible = true;

                var menu = new Forms.ContextMenuStrip();
                menu.Items.Add(T("Audio Settings (Headphones & Virtual Mic)...", "音频与虚拟麦克风设置..."), null, (s, e) => Dispatcher.BeginInvoke(new Action(ShowAudioSettingsPopup)));
                menu.Items.Add(T("Import from Soundux", "从 Soundux 导入"), null, (s, e) => Dispatcher.BeginInvoke(new Action(() => RunExternalImport(() => SoundboardLibrary.ImportFromSounduxAuto(_board), true))));
                menu.Items.Add(new Forms.ToolStripSeparator());
                menu.Items.Add(T("Show / Hide HUD", "显示 / 隐藏 HUD"), null, (s, e) => Dispatcher.BeginInvoke(new Action(ToggleVisibility)));
                menu.Items.Add(T("Pin / Unpin Always on Top", "切换窗口置顶"), null, (s, e) => Dispatcher.BeginInvoke(new Action(() => SetPinned(!_isPinned, true))));
                menu.Items.Add(T("Ghost / Game Lock (Ctrl+Alt+L)", "幽灵 / 游戏穿透锁定 (Ctrl+Alt+L)"), null, (s, e) => Dispatcher.BeginInvoke(new Action(() => SetGhostLocked(!_isGhostLocked))));
                menu.Items.Add(T("Start with Windows", "开机自启动"), null, (s, e) => Dispatcher.BeginInvoke(new Action(() => SetAutoStart(!_autoStartEnabled))));
                menu.Items.Add(T("Assign Extra Import Folder...", "指定额外导入文件夹..."), null, (s, e) => Dispatcher.BeginInvoke(new Action(PickExtraImportFolder)));
                menu.Items.Add(T("Toggle Mini Keyboard", "显示 / 隐藏迷你键盘"), null, (s, e) => Dispatcher.BeginInvoke(new Action(() => SetKeyboardVisible(!_showKeyboard, true))));

                var themeMenu = new Forms.ToolStripMenuItem(T("Theme", "主题"));
                foreach (var tp in _themes.Where(t => !t.IsSecret))
                {
                    var id = tp.Id;
                    themeMenu.DropDownItems.Add(tp.Name, null, (s, e) => Dispatcher.BeginInvoke(new Action(() => SelectTheme(id))));
                }
                menu.Items.Add(themeMenu);

                _trayAlphaMenu = new Forms.ToolStripMenuItem(T("Transparency", "透明度"));
                foreach (int pct in new[] { 35, 55, 72, 85, 95 })
                {
                    int pVal = pct;
                    _trayAlphaMenu.DropDownItems.Add(pVal + "%", null, (s, e) => Dispatcher.BeginInvoke(new Action(() =>
                    {
                        if (!IsOpaqueTheme()) { _alphaSlider.Value = pVal / 100.0; SaveUiState(); }
                    })));
                }
                menu.Items.Add(_trayAlphaMenu);

                menu.Items.Add(new Forms.ToolStripSeparator());
                menu.Items.Add(T("Import New Audio (Downloads / Folder)", "导入新音频（下载 / 目录）"), null, (s, e) => Dispatcher.BeginInvoke(new Action(TriggerSelfSync)));
                menu.Items.Add(T("Open Custom Icons Folder", "打开自定义图标文件夹"), null, (s, e) =>
                {
                    try { Directory.CreateDirectory(_customIconsDir); Process.Start("explorer.exe", "\"" + _customIconsDir + "\""); } catch { }
                });
                menu.Items.Add(T("Backup Profile (.zip)...", "备份配置 (.zip)..."), null, (s, e) => Dispatcher.BeginInvoke(new Action(RunProfileBackup)));
                menu.Items.Add(T("Restore from Backup (.zip)...", "恢复备份 (.zip)..."), null, (s, e) => Dispatcher.BeginInvoke(new Action(RestoreProfileFromBackup)));
                menu.Items.Add(T("Reset Position (Center Screen)", "重置窗口位置（居中）"), null, (s, e) => Dispatcher.BeginInvoke(new Action(CenterWindowOnScreen)));
                menu.Items.Add(T("ReadMe.MD Guide", "使用说明 (说明.MD)"), null, (s, e) => Dispatcher.BeginInvoke(new Action(ShowReadMePopup)));
                menu.Items.Add(T("Reload Soundboard", "重新加载音效板"), null, (s, e) => Dispatcher.BeginInvoke(new Action(() =>
                {
                    _board = SoundboardLibrary.LoadOrMigrate();
                    _stagedIconSources.Clear();
                    LoadAssignedPackIcons();
                    LoadCustomLabels();
                    _hasUnsavedEdits = false;
                    _hasNonVolumeUnsavedEdits = false;
                    _unsavedOriginalVolumes.Clear();
                    _sessionVolumeOverrides.Clear();
                    UpdateSaveButtonVisual();
                    LoadKeybinds();
                    ApplyTheme();
                })));
                menu.Items.Add(T("Exit", "退出"), null, (s, e) => Dispatcher.BeginInvoke(new Action(() => Close())));

                _trayIcon.ContextMenuStrip = menu;
                _trayIcon.MouseClick += (s, e) =>
                {
                    if (e.Button == Forms.MouseButtons.Left)
                        Dispatcher.BeginInvoke(new Action(ToggleVisibility));
                };
            }
            catch { }
        }

        private void ToggleVisibility()
        {
            if (IsVisible && WindowState != WindowState.Minimized) Hide();
            else { Show(); WindowState = WindowState.Normal; Activate(); }
        }

        private static string NormalizeCombo(IEnumerable<int> keys)
        {
            if (keys == null) return "";
            var set = new HashSet<string>();
            foreach (int k in keys)
            {
                if (k == 16 || k == 160 || k == 161) set.Add("SHIFT");
                else if (k == 17 || k == 162 || k == 163) set.Add("CTRL");
                else if (k == 18 || k == 164 || k == 165) set.Add("ALT");
                else set.Add(k.ToString());
            }
            var list = set.ToList();
            list.Sort(StringComparer.Ordinal);
            return string.Join("+", list);
        }

        private static string FormatCompactKey(string rawSeq, int[] keys)
        {
            if (!string.IsNullOrWhiteSpace(rawSeq))
            {
                return rawSeq
                    .Replace("Shift + ", "S+")
                    .Replace("Ctrl + ", "C+")
                    .Replace("Alt + ", "A+")
                    .Replace("Backspace", "Bksp")
                    .Replace("Page Up", "PgUp")
                    .Replace("Page Down", "PgDn")
                    .Replace("Print Screen", "PRNT")
                    .Replace("Sys Req", "PRNT")
                    .Replace("Snapshot", "PRNT")
                    .Replace("Scroll Lock", "PRNT");
            }
            if (keys == null || keys.Length == 0) return "?";
            return string.Join("+", keys.Select(k => k.ToString()));
        }

        private static string DetectModifierGroup(int[] keys, string seq)
        {
            bool hasCtrl = false, hasShift = false, hasAlt = false;
            if (keys != null)
            {
                hasCtrl = keys.Any(k => k == 17 || k == 162 || k == 163);
                hasShift = keys.Any(k => k == 16 || k == 160 || k == 161);
                hasAlt = keys.Any(k => k == 18 || k == 164 || k == 165);
            }
            if (!hasCtrl && !hasShift && !hasAlt && !string.IsNullOrEmpty(seq))
            {
                hasCtrl = seq.IndexOf("Ctrl", StringComparison.OrdinalIgnoreCase) >= 0;
                hasShift = seq.IndexOf("Shift", StringComparison.OrdinalIgnoreCase) >= 0;
                hasAlt = seq.IndexOf("Alt", StringComparison.OrdinalIgnoreCase) >= 0;
            }
            if (hasCtrl && hasShift) return "OTHER";
            if (hasCtrl) return "CTRL";
            if (hasShift) return "SHIFT";
            if (hasAlt) return "ALT";
            return "OTHER";
        }

        private static int ExtractPrimaryVk(int[] keys)
        {
            if (keys == null) return 0;
            foreach (int k in keys)
            {
                if (k != 16 && k != 160 && k != 161 && k != 17 && k != 162 && k != 163 && k != 18 && k != 164 && k != 165)
                    return k;
            }
            return keys.Length > 0 ? keys[0] : 0;
        }

        private static string FriendlyKeyName(int vk)
        {
            if (vk == 160 || vk == 161 || vk == 16) return "SHIFT";
            if (vk == 162 || vk == 163 || vk == 17) return "CTRL";
            if (vk == 164 || vk == 165 || vk == 18) return "ALT";
            if (vk == 32) return "SPACE";
            if (vk == 8) return "BKSP";
            if (vk == 13) return "ENTER";
            if (vk == 27) return "ESC";
            if (vk == 9) return "TAB";
            if (vk == 20) return "CAPS";
            if (vk == 44) return "PRNT";
            if (vk == 45) return "Insert";
            if (vk == 46) return "DEL";
            if (vk == 33) return "PgUp";
            if (vk == 34) return "PgDn";
            if (vk == 36) return "HOME";
            if (vk == 35) return "END";
            if (vk == 145) return "PRNT";
            if (vk == 38) return "↑";
            if (vk == 40) return "↓";
            if (vk == 37) return "←";
            if (vk == 39) return "→";
            if (vk >= 48 && vk <= 57) return ((char)vk).ToString();
            if (vk >= 65 && vk <= 90) return ((char)vk).ToString();
            if (vk >= 112 && vk <= 123) return "F" + (vk - 111);
            if (vk == 192) return "`";
            if (vk == 189) return "-";
            if (vk == 187) return "=";
            if (vk == 219) return "[";
            if (vk == 221) return "]";
            if (vk == 220) return "\\";
            if (vk == 186) return ";";
            if (vk == 222) return "'";
            if (vk == 188) return ",";
            if (vk == 190) return ".";
            if (vk == 191) return "/";
            return "K" + vk;
        }

        private void LoadKeybinds()
        {
            _items.Clear();
            _comboLookup.Clear();
            _contentStack.Children.Clear();
            _sectionHeaders.Clear();
            _tileGrids.Clear();
            _hoveredCardItem = null;
            _hoveredComboVks.Clear();
            _hoveredComboGroup = "";
            foreach (var kv in _kbKeys.Values) { kv.HasCtrlBind = false; kv.HasShiftBind = false; }
            foreach (var kv in _numpadKeys.Values) { kv.HasCtrlBind = false; kv.HasShiftBind = false; }

            if (_board == null) _board = SoundboardLibrary.LoadOrMigrate();

            try
            {
                _stopComboKey = (_board.StopHotkey != null && _board.StopHotkey.Length > 0)
                    ? NormalizeCombo(_board.StopHotkey)
                    : "8+SHIFT";

                var orderedTabs = _board.Tabs
                    .OrderByDescending(t => string.IsNullOrWhiteSpace(t.Name))
                    .ThenByDescending(t => !string.IsNullOrWhiteSpace(_pinnedTopCategory) && string.Equals((t.Name ?? "").Trim(), _pinnedTopCategory, StringComparison.OrdinalIgnoreCase))
                    .ThenByDescending(t => string.Equals(t.Name, "My Sounds", StringComparison.OrdinalIgnoreCase))
                    .ToList();

                // Keep the top-row quick tab pills in a FIXED stable order so clicking a tab lights it up
                // and unlights the other WITHOUT swapping their physical positions!
                var allNamedTabs = _board.Tabs
                    .Where(t => !string.IsNullOrWhiteSpace(t.Name) && t.Sounds != null && t.Sounds.Any(s => s.Hotkeys != null && s.Hotkeys.Length > 0))
                    .OrderByDescending(t => string.Equals(t.Name, "My Sounds", StringComparison.OrdinalIgnoreCase))
                    .Select(t => t.Name.Trim())
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();
                bool firstNamedHeaderBuilt = false;

                foreach (var tab in orderedTabs)
                {
                    bool isUncategorized = string.IsNullOrWhiteSpace(tab.Name);
                    string tabName = isUncategorized ? "" : tab.Name.Trim();
                    var tabItems = new List<KeybindItem>();

                    foreach (var s in tab.Sounds)
                    {
                        if (s.Hotkeys == null || s.Hotkeys.Length == 0) continue;

                        int[] rawKeys = (int[])s.Hotkeys.Clone();
                        string seq = !string.IsNullOrWhiteSpace(s.HotkeySequence)
                            ? s.HotkeySequence
                            : SoundboardLibrary.FormatKeySequence(rawKeys);
                        string name = string.IsNullOrWhiteSpace(s.Name) ? "Sound" : s.Name;
                        string path = s.Path ?? "";

                        double effectiveVol = s.Volume >= 0.045 ? s.Volume : 1.0;
                        double sessVol;
                        if (_sessionVolumeOverrides.TryGetValue(s.Id, out sessVol))
                            effectiveVol = sessVol;

                        var item = new KeybindItem
                        {
                            SoundId = s.Id,
                            TabName = tabName,
                            SoundName = name,
                            SoundPath = path,
                            DurationMs = MediaDurationHelper.GetDurationMs(path),
                            ClipVolume = effectiveVol,
                            DoubleClickLengthSec = s.DoubleClickLengthSec,
                            DisplayKey = seq,
                            ShortKey = FormatCompactKey(seq, rawKeys),
                            NormalizedCombo = NormalizeCombo(rawKeys),
                            RawKeys = rawKeys,
                            PrimaryVk = ExtractPrimaryVk(rawKeys),
                            ModifierGroup = DetectModifierGroup(rawKeys, seq)
                        };
                        tabItems.Add(item);

                        KeyboardKeyVisual kvis;
                        if (_kbKeys.TryGetValue(item.PrimaryVk, out kvis))
                        {
                            if (item.ModifierGroup == "CTRL") kvis.HasCtrlBind = true;
                            else if (item.ModifierGroup == "SHIFT") kvis.HasShiftBind = true;
                        }
                        if (_numpadKeys.TryGetValue(item.PrimaryVk, out kvis))
                        {
                            if (item.ModifierGroup == "CTRL") kvis.HasCtrlBind = true;
                            else if (item.ModifierGroup == "SHIFT") kvis.HasShiftBind = true;
                        }
                    }

                    if (tabItems.Count == 0) continue;
                    tabItems = _sortByLength
                        ? tabItems.OrderByDescending(i => i.DurationMs).ThenBy(i => SortKeyOrder(i.DisplayKey)).ToList()
                        : tabItems.OrderBy(i => SortKeyOrder(i.DisplayKey)).ToList();

                    bool isCollapsed = !isUncategorized && _collapsedTabs.Contains(tabName);
                    var grid = new UniformGrid
                    {
                        Columns = GetTileGridColumns(),
                        Margin = new Thickness(0, 0, 0, isUncategorized ? 2 : 1),
                        Visibility = isCollapsed ? Visibility.Collapsed : Visibility.Visible
                    };
                    _tileGrids.Add(grid);

                    if (!isUncategorized)
                    {
                        string secCapTab = tabName;
                        int secCapCount = tabItems.Count;
                        bool isFirstNamed = !firstNamedHeaderBuilt;
                        firstNamedHeaderBuilt = true;

                        var secHeader = new TextBlock
                        {
                            Text = (isCollapsed ? "▸ " : "▾ ") + tabName.ToUpperInvariant() + " (" + tabItems.Count + ")",
                            FontFamily = _appFont,
                            FontSize = 7.8,
                            FontWeight = FontWeights.Bold,
                            Margin = new Thickness(2, _contentStack.Children.Count == 0 ? 0 : 2.5, 4, 1.0),
                            VerticalAlignment = VerticalAlignment.Center,
                            Cursor = Cursors.Hand,
                            ToolTip = "Click to collapse/expand • Right-click to show/hide in top tab bar"
                        };
                        _sectionHeaders.Add(secHeader);

                        // Right-click on any category header lets you hide or restore it in the top tab switcher
                        var secCm = new ContextMenu();
                        secCm.Opened += (cs, ce) =>
                        {
                            secCm.Items.Clear();
                            bool isHiddenFromTop = _hiddenQuickTabs.Contains(secCapTab);
                            var mToggleTop = new MenuItem
                            {
                                Header = isHiddenFromTop
                                    ? ("Show \"" + secCapTab + "\" in top tab bar")
                                    : ("Hide \"" + secCapTab + "\" from top tab bar")
                            };
                            mToggleTop.Click += (ts, te) =>
                            {
                                if (isHiddenFromTop) _hiddenQuickTabs.Remove(secCapTab);
                                else _hiddenQuickTabs.Add(secCapTab);
                                LoadKeybinds();
                                ApplyTheme();
                                SaveUiState();
                            };
                            secCm.Items.Add(mToggleTop);
                        };
                        secHeader.ContextMenu = secCm;

                        if (isFirstNamed && allNamedTabs.Count > 1)
                        {
                            var topCatRow = new WrapPanel
                            {
                                Orientation = Orientation.Horizontal,
                                Margin = new Thickness(0, 0, 0, 1.0)
                            };
                            topCatRow.Children.Add(secHeader);

                            var visibleQuickTabs = allNamedTabs
                                .Where(tn => !_hiddenQuickTabs.Contains(tn))
                                .Take(10)
                                .ToList();

                            foreach (string qTab in visibleQuickTabs)
                            {
                                string qCap = qTab;
                                bool isCurrentTop = string.Equals(qCap, tabName, StringComparison.OrdinalIgnoreCase);
                                var qTxt = new TextBlock
                                {
                                    Text = qCap.ToUpperInvariant(),
                                    FontFamily = _appFont,
                                    FontSize = 6.9,
                                    FontWeight = isCurrentTop ? FontWeights.Bold : FontWeights.SemiBold,
                                    Foreground = isCurrentTop
                                        ? BrushFromHex(_theme.CtrlBadgeFg, 255)
                                        : BrushFromHex(_theme.MutedFg, 195),
                                    VerticalAlignment = VerticalAlignment.Center
                                };
                                var qPill = new Border
                                {
                                    CornerRadius = new CornerRadius(3.0),
                                    BorderThickness = new Thickness(0.8),
                                    BorderBrush = isCurrentTop
                                        ? BrushFromHex(GetDevHex("SectionFg", _theme.SectionFg), 220)
                                        : BrushFromHex(_theme.FrameBorder, 75),
                                    Background = isCurrentTop
                                        ? BrushFromHex(_theme.CtrlBadgeBg, 225)
                                        : new SolidColorBrush(Color.FromArgb(120, _theme.KbRgb.R, _theme.KbRgb.G, _theme.KbRgb.B)),
                                    Padding = new Thickness(4.5, 0.8, 4.5, 0.8),
                                    Margin = new Thickness(2.5, 0, 0, 1.0),
                                    VerticalAlignment = VerticalAlignment.Center,
                                    Cursor = Cursors.Hand,
                                    ToolTip = "Click to bring \"" + qCap + "\" to top • Right-click to hide from top bar",
                                    Child = qTxt
                                };
                                qPill.MouseLeftButtonDown += (ts, te) =>
                                {
                                    te.Handled = true;
                                    _pinnedTopCategory = qCap;
                                    _collapsedTabs.Remove(qCap);
                                    LoadKeybinds();
                                    ApplyTheme();
                                    if (_contentScrollViewer != null) _contentScrollViewer.ScrollToVerticalOffset(0);
                                    SaveUiState();
                                };
                                var qCm = new ContextMenu();
                                var mHideQ = new MenuItem { Header = "Hide \"" + qCap + "\" from top bar" };
                                mHideQ.Click += (ts, te) =>
                                {
                                    _hiddenQuickTabs.Add(qCap);
                                    LoadKeybinds();
                                    ApplyTheme();
                                    SaveUiState();
                                };
                                qCm.Items.Add(mHideQ);
                                qPill.ContextMenu = qCm;
                                topCatRow.Children.Add(qPill);
                            }
                            _contentStack.Children.Add(topCatRow);
                        }
                        else
                        {
                            _contentStack.Children.Add(secHeader);
                        }

                        secHeader.MouseLeftButtonDown += (s, e) =>
                        {
                            e.Handled = true;
                            bool nowCollapsed = (grid.Visibility == Visibility.Visible);
                            grid.Visibility = nowCollapsed ? Visibility.Collapsed : Visibility.Visible;
                            if (nowCollapsed) _collapsedTabs.Add(secCapTab);
                            else _collapsedTabs.Remove(secCapTab);
                            secHeader.Text = (nowCollapsed ? "▸ " : "▾ ") + secCapTab.ToUpperInvariant() + " (" + secCapCount + ")";
                            SaveUiState();
                        };
                    }
                    foreach (var item in tabItems)
                    {
                        BuildCard(item);
                        grid.Children.Add(item.Card);
                        _items.Add(item);

                        List<KeybindItem> bucket;
                        if (!_comboLookup.TryGetValue(item.NormalizedCombo, out bucket))
                        {
                            bucket = new List<KeybindItem>();
                            _comboLookup[item.NormalizedCombo] = bucket;
                        }
                        bucket.Add(item);
                    }
                    _contentStack.Children.Add(grid);
                }

                if (_items.Count == 0)
                {
                    var emptyHint = new TextBlock
                    {
                        Text = _activeProfile == 1
                            ? T("Drop .mp3 / .wav / .m4a / .flac files here — or click purple ⬇ to import!", "拖入 .mp3 / .wav / .m4a / .flac 音频文件 — 或点击右侧紫色 ⬇ 自动导入！")
                            : T("Profile " + _activeProfile + " is empty — drop audio files here, click purple ⬇ to import, or switch back to Profile 1 in ReadMe.MD!",
                                "方案 " + _activeProfile + " 目前为空 — 拖入音频文件、点击紫色 ⬇ 导入，或在「说明.MD」中切回方案 1！"),
                        FontFamily = _appFont,
                        FontSize = 9.0,
                        Foreground = BrushFromHex(_theme.MutedFg, 200),
                        HorizontalAlignment = HorizontalAlignment.Center,
                        TextAlignment = TextAlignment.Center,
                        Margin = new Thickness(8, 24, 8, 24),
                        TextWrapping = TextWrapping.Wrap
                    };
                    _contentStack.Children.Add(emptyHint);
                }

                _countLabel.Text = FormatCountHeader();
            }
            catch (Exception ex)
            {
                _countLabel.Text = "Err: " + ex.Message;
            }
        }

        private static string SortKeyOrder(string seq)
        {
            if (string.IsNullOrEmpty(seq)) return "9";
            if (seq.StartsWith("Ctrl + ", StringComparison.OrdinalIgnoreCase))
            {
                string rest = seq.Substring(7);
                if (rest.Length == 1 && char.IsDigit(rest[0])) return "0_" + (rest == "0" ? "99" : rest);
                return "1_" + rest;
            }
            if (seq.StartsWith("Shift + ", StringComparison.OrdinalIgnoreCase))
            {
                string rest = seq.Substring(8);
                if (rest.StartsWith("F")) return "2_" + rest.PadLeft(3, '0');
                return "3_" + rest;
            }
            return "4_" + seq;
        }

        private static bool IsSupportedIconImage(string path)
        {
            string ext = System.IO.Path.GetExtension(path);
            return string.Equals(ext, ".png", StringComparison.OrdinalIgnoreCase)
                || string.Equals(ext, ".jpg", StringComparison.OrdinalIgnoreCase)
                || string.Equals(ext, ".jpeg", StringComparison.OrdinalIgnoreCase)
                || string.Equals(ext, ".bmp", StringComparison.OrdinalIgnoreCase)
                || string.Equals(ext, ".gif", StringComparison.OrdinalIgnoreCase)
                || string.Equals(ext, ".ico", StringComparison.OrdinalIgnoreCase);
        }

        private void LoadAssignedPackIcons()
        {
            _assignedPackIcons.Clear();
            _usedIconHistory.Clear();
            try
            {
                if (!File.Exists(_iconMapPath)) return;
                var ser = new JavaScriptSerializer();
                var d = ser.DeserializeObject(File.ReadAllText(_iconMapPath, new UTF8Encoding(false))) as Dictionary<string, object>;
                if (d == null) return;
                foreach (var kv in d)
                {
                    if (kv.Key == "__usedHistory" && kv.Value is object[])
                    {
                        foreach (var h in (object[])kv.Value)
                        {
                            string hs = Convert.ToString(h);
                            if (!string.IsNullOrEmpty(hs)) _usedIconHistory.Add(hs);
                        }
                        continue;
                    }
                    string val = Convert.ToString(kv.Value);
                    if (string.IsNullOrEmpty(val)) continue;
                    // Migrate legacy plain filenames ("rand_002.png") to "pack:rand_002.png"
                    if (!val.StartsWith("custom:", StringComparison.OrdinalIgnoreCase) && !val.StartsWith("pack:", StringComparison.OrdinalIgnoreCase))
                        val = "pack:" + val;
                    _assignedPackIcons[kv.Key] = val;
                    _usedIconHistory.Add(val);
                }
            }
            catch { }
        }

        private void SaveAssignedPackIcons()
        {
            try
            {
                Directory.CreateDirectory(SoundboardLibrary.GetProfileDir(_activeProfile));
                var outObj = new Dictionary<string, object>();
                foreach (var kv in _assignedPackIcons) outObj[kv.Key] = kv.Value;
                outObj["__usedHistory"] = _usedIconHistory.OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToArray();
                File.WriteAllText(_iconMapPath, SafeJsonWriter.Serialize(outObj), new UTF8Encoding(false));
            }
            catch { }
        }

        private BitmapImage LoadOrPixelateCustomIcon(string srcPath)
        {
            if (string.IsNullOrEmpty(srcPath) || !File.Exists(srcPath)) return null;
            try
            {
                var fi = new FileInfo(srcPath);
                string safeBase = Regex.Replace(fi.Name, @"[^A-Za-z0-9._-]", "_");
                string cacheName = string.Format("{0}_{1}_{2}.png", safeBase, fi.Length, fi.LastWriteTimeUtc.Ticks);
                string cachePath = System.IO.Path.Combine(_customIconCacheDir, cacheName);

                if (File.Exists(cachePath))
                    return LoadIconBitmapByPath(cachePath);

                Directory.CreateDirectory(_customIconCacheDir);

                Drawing.Bitmap srcBmp = null;
                try
                {
                    if (string.Equals(fi.Extension, ".ico", StringComparison.OrdinalIgnoreCase))
                    {
                        using (var ic = new Drawing.Icon(srcPath))
                            srcBmp = ic.ToBitmap();
                    }
                    else
                    {
                        using (var img = Drawing.Image.FromFile(srcPath))
                            srcBmp = new Drawing.Bitmap(img);
                    }

                    const int targetSize = 14;
                    using (var dst = new Drawing.Bitmap(targetSize, targetSize, DrawingImaging.PixelFormat.Format32bppArgb))
                    using (var g = Drawing.Graphics.FromImage(dst))
                    {
                        g.Clear(Drawing.Color.Transparent);
                        g.PixelOffsetMode = Drawing2D.PixelOffsetMode.HighQuality;
                        g.CompositingQuality = Drawing2D.CompositingQuality.HighQuality;

                        if (srcBmp.Width <= targetSize && srcBmp.Height <= targetSize)
                        {
                            // Already <= 14x14: bit-exact pixel copy centered in 14x14 transparent frame (zero GDI+ subpixel blur)
                            int dx = (targetSize - srcBmp.Width) / 2;
                            int dy = (targetSize - srcBmp.Height) / 2;
                            for (int py = 0; py < srcBmp.Height; py++)
                                for (int px = 0; px < srcBmp.Width; px++)
                                    dst.SetPixel(dx + px, dy + py, srcBmp.GetPixel(px, py));
                        }
                        else
                        {
                            // Check if corners are transparent (sprite/cutout) vs opaque (photo/meme)
                            bool hasAlphaCorners = false;
                            int sw = srcBmp.Width, sh = srcBmp.Height;
                            if (srcBmp.GetPixel(0, 0).A < 220 || srcBmp.GetPixel(sw - 1, 0).A < 220
                                || srcBmp.GetPixel(0, sh - 1).A < 220 || srcBmp.GetPixel(sw - 1, sh - 1).A < 220)
                                hasAlphaCorners = true;

                            g.InterpolationMode = Drawing2D.InterpolationMode.HighQualityBicubic;
                            g.SmoothingMode = Drawing2D.SmoothingMode.HighQuality;

                            if (hasAlphaCorners)
                            {
                                // Transparent image: scale proportionally into 14x14 pixel grid
                                float scale = Math.Min((float)targetSize / sw, (float)targetSize / sh);
                                float dw = sw * scale;
                                float dh = sh * scale;
                                float dx = (targetSize - dw) / 2.0f;
                                float dy = (targetSize - dh) / 2.0f;
                                g.DrawImage(srcBmp, new Drawing.RectangleF(dx, dy, dw, dh), new Drawing.RectangleF(0, 0, sw, sh), Drawing.GraphicsUnit.Pixel);
                            }
                            else
                            {
                                // Opaque photo/meme: center-crop square & pixelate cleanly into 14x14
                                int side = Math.Min(sw, sh);
                                int cx = (sw - side) / 2;
                                int cy = (sh - side) / 2;
                                g.DrawImage(srcBmp, new Drawing.Rectangle(0, 0, targetSize, targetSize), new Drawing.Rectangle(cx, cy, side, side), Drawing.GraphicsUnit.Pixel);

                                // Softly trim the 4 extreme single corner pixels so it sits cleanly like a mini badge
                                dst.SetPixel(0, 0, Drawing.Color.Transparent);
                                dst.SetPixel(targetSize - 1, 0, Drawing.Color.Transparent);
                                dst.SetPixel(0, targetSize - 1, Drawing.Color.Transparent);
                                dst.SetPixel(targetSize - 1, targetSize - 1, Drawing.Color.Transparent);
                            }
                        }

                        dst.Save(cachePath, DrawingImaging.ImageFormat.Png);
                    }
                }
                finally
                {
                    if (srcBmp != null) srcBmp.Dispose();
                }

                return LoadIconBitmapByPath(cachePath);
            }
            catch { return null; }
        }

        private BitmapImage LoadIconBitmapByPath(string fullPath)
        {
            if (string.IsNullOrEmpty(fullPath)) return null;
            BitmapImage cached;
            if (_iconCache.TryGetValue(fullPath, out cached)) return cached;
            if (!File.Exists(fullPath)) return null;
            try
            {
                var bi = new BitmapImage();
                bi.BeginInit();
                bi.CacheOption = BitmapCacheOption.OnLoad;
                bi.UriSource = new Uri(fullPath, UriKind.Absolute);
                bi.EndInit();
                bi.Freeze();
                _iconCache[fullPath] = bi;
                return bi;
            }
            catch { return null; }
        }

        private BitmapImage ResolveAssignedToken(string token)
        {
            if (string.IsNullOrEmpty(token)) return null;
            if (token.StartsWith("staged:", StringComparison.OrdinalIgnoreCase))
            {
                string stagedSrc;
                if (_stagedIconSources.TryGetValue(token, out stagedSrc))
                    return LoadOrPixelateCustomIcon(stagedSrc);
                return null;
            }
            if (token.StartsWith("custom:", StringComparison.OrdinalIgnoreCase))
            {
                string fileName = token.Substring(7);
                return LoadOrPixelateCustomIcon(System.IO.Path.Combine(_customIconsDir, fileName));
            }
            if (token.StartsWith("pack:", StringComparison.OrdinalIgnoreCase))
            {
                string fileName = token.Substring(5);
                return LoadIconBitmapByPath(System.IO.Path.Combine(_packIconsDir, fileName));
            }
            return LoadIconBitmapByPath(System.IO.Path.Combine(_packIconsDir, token));
        }

        private void LoadCustomLabels()
        {
            _customLabels.Clear();
            try
            {
                if (!File.Exists(_labelMapPath)) return;
                var ser = new JavaScriptSerializer();
                var d = ser.DeserializeObject(File.ReadAllText(_labelMapPath, new UTF8Encoding(false))) as Dictionary<string, object>;
                if (d == null) return;
                foreach (var kv in d)
                {
                    string v = Convert.ToString(kv.Value);
                    if (!string.IsNullOrWhiteSpace(v)) _customLabels[kv.Key] = v;
                }
            }
            catch { }
        }

        private void SaveCustomLabels()
        {
            try
            {
                Directory.CreateDirectory(SoundboardLibrary.GetProfileDir(_activeProfile));
                File.WriteAllText(_labelMapPath, SafeJsonWriter.Serialize(_customLabels), new UTF8Encoding(false));
            }
            catch { }
        }

        private string GetDisplayLabel(KeybindItem item)
        {
            string norm = (item.SoundName ?? "").Trim().ToLowerInvariant();
            string custom;
            if (_customLabels.TryGetValue(norm, out custom) && !string.IsNullOrWhiteSpace(custom))
                return custom;
            return item.SoundName;
        }

        private BitmapImage ResolveIconForSound(string soundName, string tabName, out bool isNativePixelIcon)
        {
            isNativePixelIcon = false;
            string norm = (soundName ?? "").Trim().ToLowerInvariant();

            // 1. Reuse explicit/assigned icon override FIRST (allows re-rolling or dropping custom icons on ANY tile!)
            string existingToken;
            if (_assignedPackIcons.TryGetValue(norm, out existingToken))
            {
                var bmp = ResolveAssignedToken(existingToken);
                if (bmp != null)
                {
                    isNativePixelIcon = existingToken.StartsWith("custom:", StringComparison.OrdinalIgnoreCase)
                        || existingToken.StartsWith("staged:", StringComparison.OrdinalIgnoreCase);
                    return bmp;
                }
            }

            // 2. Hand-crafted specific icon for the original 38 clips
            string specific = ResolveSpecificIconKey(soundName);
            if (!string.IsNullOrEmpty(specific))
            {
                var bmp = LoadIconBitmapByPath(System.IO.Path.Combine(_iconsDir, specific + ".png"));
                if (bmp != null) return bmp;
            }

            // 3. Pick a random NEVER-BEFORE-USED image from C:\sounds\Custom Icons
            string picked = PickUnusedRandomIconToken();
            if (!string.IsNullOrEmpty(picked))
            {
                var bmp = ResolveAssignedToken(picked);
                if (bmp != null)
                {
                    _assignedPackIcons[norm] = picked;
                    _usedIconHistory.Add(picked);
                    if (!_hasUnsavedEdits) SaveAssignedPackIcons();
                    isNativePixelIcon = picked.StartsWith("custom:", StringComparison.OrdinalIgnoreCase);
                    return bmp;
                }
            }

            // 4. Final fallback if every single custom & pack icon has already been used
            string s = (soundName ?? "").ToLowerInvariant();
            string fb = (s.Contains("music") || s.Contains("song") || s.Contains("theme")) ? "fallback_music" : "fallback_sfx";
            return LoadIconBitmapByPath(System.IO.Path.Combine(_iconsDir, fb + ".png"));
        }

        private string PickUnusedRandomIconToken()
        {
            if (Directory.Exists(_customIconsDir))
            {
                try
                {
                    var customUnused = Directory.GetFiles(_customIconsDir)
                        .Where(IsSupportedIconImage)
                        .Select(p => "custom:" + System.IO.Path.GetFileName(p))
                        .Where(tok => !_usedIconHistory.Contains(tok))
                        .ToList();
                    if (customUnused.Count > 0) return customUnused[_rng.Next(customUnused.Count)];
                }
                catch { }
            }
            if (Directory.Exists(_packIconsDir))
            {
                try
                {
                    var packUnused = Directory.GetFiles(_packIconsDir, "*.png")
                        .Select(p => "pack:" + System.IO.Path.GetFileName(p))
                        .Where(tok => !_usedIconHistory.Contains(tok))
                        .ToList();
                    if (packUnused.Count > 0) return packUnused[_rng.Next(packUnused.Count)];
                }
                catch { }
            }
            return null;
        }

        private static string ResolveSpecificIconKey(string soundName)
        {
            string s = (soundName ?? "").ToLowerInvariant();

            if (s.Contains("evolving")) return "pokemon_evolving";
            if (s.Contains("pokemon-out") || s.Contains("pokemon_out")) return "pokemon_out";
            if (s.Contains("pokemon-battle") || (s.Contains("battle") && !s.Contains("droid"))) return "pokemon_battle";
            if (s.Contains("ichooseyou") || s.Contains("choose you")) return "pokemon_ball";
            if (s.Contains("homer")) return "homer_donut";
            if (s.Contains("nelson")) return "nelson_laugh";
            if (s.Contains("whos-that") || s.Contains("who's that")) return "whos_that_pokemon";
            if (s.Contains("pokemon-theme") || s.Contains("pokemon theme")) return "pokemon_theme";
            if (s.Contains("koffing")) return "koffing";
            if (s.Contains("its-time-to-duel") || s.Contains("time to duel")) return "duel_amulet";
            if (s.Contains("anti-drug") || s.Contains("yu-gi-oh") || s.Contains("yugioh")) return "no_drugs_leaf";
            if (s.Contains("point-drop") || s.Contains("point drop")) return "point_drop";
            if (s.Contains("battle-droid") || s.Contains("star-wars") || s.Contains("roger-roger")) return "battle_droid";
            if (s.Contains("smash-bros") || s.Contains("choose-your-character")) return "smash_orb";
            if (s.Contains("letitgo") || s.Contains("let it go")) return "let_it_go_snowflake";

            if (s.Contains("optic laser") || s.Contains("optic")) return "optic_laser";
            if (s.Contains("round 1") || s.Contains("round1")) return "arcade_round1";
            if (s.Contains("arcade - fight")) return "arcade_fight";

            if (s.Contains("wrong answer buzzer")) return "wrong_buzzer";
            if (s.Contains("cha-ching") || s.Contains("cash register")) return "cash_register";
            if (s.Contains("tv censor") || s.Contains("censor bleep")) return "tv_censor";
            if (s.Contains("thunderclap")) return "thunderclap";
            if (s.Contains("falling off cliff")) return "cliff_fall";
            if (s.Contains("genie magic poof")) return "genie_poof";
            if (s.Contains("cartoon bomb whistle")) return "cartoon_bomb";
            if (s.Contains("red alert klaxon")) return "red_alert";
            if (s.Contains("alley cat screech")) return "alley_cat";
            if (s.Contains("retro ray gun")) return "ray_gun";
            if (s.Contains("foghorn blast")) return "foghorn";
            if (s.Contains("classic monster roar")) return "monster_roar";
            if (s.Contains("classic doorbell")) return "doorbell";
            if (s.Contains("cartoon car crash")) return "car_crash";
            if (s.Contains("crowd applause")) return "applause";
            if (s.Contains("police siren whoop")) return "police_siren";
            if (s.Contains("comedy ricochet")) return "ricochet";
            if (s.Contains("party horn kazoo")) return "party_horn";
            if (s.Contains("wolf whistle")) return "wolf_whistle";
            if (s.Contains("spooky ghost eerie")) return "spooky_ghost";

            return null;
        }

        private void TriggerSelfSync()
        {
            if (_isSyncing) return;
            _isSyncing = true;
            if (_syncBtn != null) _syncBtn.Opacity = 0.45;
            ShowHeaderStatus("Syncing...", "#FDE047", 0);

            string extraFolderSnapshot = _assignedImportFolder;
            ThreadPool.QueueUserWorkItem(_ =>
            {
                var res = SoundboardLibrary.ImportNewAudio(_board, extraFolderSnapshot);
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    _isSyncing = false;
                    if (_syncBtn != null) _syncBtn.Opacity = 1.0;

                    if (!string.IsNullOrEmpty(res.Error))
                    {
                        ShowHeaderStatus("Sync err", "#F87171", 4000);
                        return;
                    }

                    if (res.AddedCount > 0 || res.FixedConflicts > 0)
                    {
                        LoadKeybinds();
                        ApplyTheme();
                        string msg = res.AddedCount > 0
                            ? ("+" + res.AddedCount + " added!")
                            : ("Fixed " + res.FixedConflicts);
                        ShowHeaderStatus(msg, "#4ADE80", 3500);
                    }
                    else
                    {
                        ShowHeaderStatus("Up to date", "#4ADE80", 2500);
                    }
                }));
            });
        }

        private void RunExternalImport(Func<ImportSummary> importer, bool silentIfNotFound)
        {
            if (_isSyncing || importer == null) return;
            _isSyncing = true;
            ThreadPool.QueueUserWorkItem(_ =>
            {
                ImportSummary res = null;
                try { res = importer(); } catch (Exception ex) { res = new ImportSummary { SourceFound = true, Error = ex.Message }; }
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    _isSyncing = false;
                    if (res == null || (!res.SourceFound && silentIfNotFound))
                    {
                        // Requested behavior: if the target soundboard app isn't found on this PC, quietly do nothing
                        return;
                    }
                    if (!string.IsNullOrEmpty(res.Error))
                    {
                        ShowHeaderStatus("Import err", "#F87171", 3200);
                        return;
                    }
                    if (res.AddedCount > 0)
                    {
                        LoadKeybinds();
                        ApplyTheme();
                        ShowHeaderStatus("+" + res.AddedCount + " imported!", "#4ADE80", 3500);
                    }
                    else if (!silentIfNotFound)
                    {
                        ShowHeaderStatus("Already imported", "#4ADE80", 2400);
                    }
                }));
            });
        }

        private void ShowHeaderStatus(string text, string hexColor, int revertMs)
        {
            if (_statusFlashTimer != null) _statusFlashTimer.Stop();
            _countLabel.Text = "(" + text + ")";
            _countLabel.Foreground = BrushFromHex(hexColor);
            if (revertMs > 0)
            {
                if (_statusFlashTimer == null)
                {
                    _statusFlashTimer = new DispatcherTimer();
                    _statusFlashTimer.Tick += (s, e) =>
                    {
                        _statusFlashTimer.Stop();
                        _countLabel.Text = FormatCountHeader();
                        _countLabel.Foreground = BrushFromHex(_theme.MutedFg);
                    };
                }
                _statusFlashTimer.Interval = TimeSpan.FromMilliseconds(revertMs);
                _statusFlashTimer.Start();
            }
        }

        private static string FormatClipDurationMmSs(double durationMs)
        {
            int totalSec = Math.Max(0, (int)Math.Round(durationMs / 1000.0));
            int mins = totalSec / 60;
            int secs = totalSec % 60;
            return mins + ":" + secs.ToString("00", CultureInfo.InvariantCulture);
        }

        private Border CreateDurationOverlayBadge(string mmss)
        {
            var tb = new TextBlock
            {
                Text = mmss,
                FontFamily = _appFont,
                FontSize = 5.9,
                FontWeight = FontWeights.ExtraBold,
                Foreground = BrushFromHex("#F8FAFC"),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            TextOptions.SetTextFormattingMode(tb, TextFormattingMode.Display);
            return new Border
            {
                CornerRadius = new CornerRadius(2.4),
                Background = new SolidColorBrush(Color.FromArgb(215, 6, 10, 18)),
                BorderBrush = BrushFromHex("#38BDF8", 145),
                BorderThickness = new Thickness(0.6),
                Padding = new Thickness(2.2, 0.2, 2.2, 0.2),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                IsHitTestVisible = false,
                Child = tb
            };
        }

        private static bool IsNewerVersion(string candidate, string current)
        {
            try
            {
                string c1 = Regex.Replace((candidate ?? "").TrimStart('v', 'V'), @"[^0-9\.]", "");
                string c2 = Regex.Replace((current ?? "").TrimStart('v', 'V'), @"[^0-9\.]", "");
                Version v1, v2;
                if (Version.TryParse(c1, out v1) && Version.TryParse(c2, out v2))
                    return v1 > v2;
            }
            catch { }
            return false;
        }

        private void BuildCard(KeybindItem item)
        {
            int keyLen = item.ShortKey != null ? item.ShortKey.Length : 0;
            bool extraWide = keyLen >= 8;
            bool wideBadge = keyLen >= 6;
            string dispLabel = GetDisplayLabel(item) ?? "";
            string fullExpanded = FormatFullKeyCombo(item);
            bool hasLongerKey = !string.IsNullOrWhiteSpace(fullExpanded)
                && !string.Equals(fullExpanded.Replace(" ", ""), (item.ShortKey ?? "").Replace(" ", ""), StringComparison.OrdinalIgnoreCase);
            item.ExpandedHoverKey = hasLongerKey ? (_physicalKeycaps ? fullExpanded.ToUpperInvariant() : fullExpanded) : "";

            if (hasLongerKey)
            {
                item.BotHoverOverlayText = new TextBlock
                {
                    Text = item.ExpandedHoverKey,
                    FontFamily = _appFont,
                    FontWeight = FontWeights.ExtraBold,
                    FontSize = _physicalKeycaps ? 5.9 : 5.8,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };
                TextOptions.SetTextFormattingMode(item.BotHoverOverlayText, TextFormattingMode.Display);
                TextOptions.SetTextRenderingMode(item.BotHoverOverlayText, TextRenderingMode.ClearType);

                var botVb = new Viewbox
                {
                    Stretch = Stretch.Uniform,
                    StretchDirection = StretchDirection.DownOnly,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    Child = item.BotHoverOverlayText
                };
                item.BotHoverOverlaySlot = new Border
                {
                    Height = _physicalKeycaps ? 11.2 : 10.2,
                    VerticalAlignment = VerticalAlignment.Bottom,
                    Padding = new Thickness(3.0, 0, 3.0, _physicalKeycaps ? 0.6 : 0.4),
                    IsHitTestVisible = false,
                    Visibility = Visibility.Collapsed,
                    Child = botVb
                };
            }

            bool isPixelIcon;
            var iconBmp = ResolveIconForSound(item.SoundName, item.TabName, out isPixelIcon);

            item.ProgressInnerGreenBorder = new Border
            {
                BorderBrush = BrushFromHex("#4ADE80", 215),
                BorderThickness = new Thickness(1.0),
                CornerRadius = new CornerRadius(_physicalKeycaps ? 1.6 : 3.0, 0, 0, _physicalKeycaps ? 1.6 : 3.0),
                Margin = new Thickness(0.5, 1.0, 1.0, 1.0),
                Background = Brushes.Transparent,
                IsHitTestVisible = false,
                Visibility = Visibility.Collapsed
            };
            item.ProgressFill = new Border
            {
                Height = _classicTimerBar ? (_physicalKeycaps ? 2.4 : 2.0) : double.NaN,
                Width = 0,
                CornerRadius = new CornerRadius(_classicTimerBar ? 1.0 : (_physicalKeycaps ? 2.4 : 4.0), 0, 0, _classicTimerBar ? 1.0 : (_physicalKeycaps ? 2.4 : 4.0)),
                Background = _classicTimerBar ? BrushFromHex("#FFFFFF", 205) : BrushFromHex("#38BDF8", 162),
                BorderBrush = _classicTimerBar ? null : BrushFromHex("#7DD3FC", 245),
                BorderThickness = _classicTimerBar ? new Thickness(0) : new Thickness(0, 0, 2.0, 0),
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = _classicTimerBar ? VerticalAlignment.Bottom : VerticalAlignment.Stretch,
                Margin = new Thickness(0),
                IsHitTestVisible = false,
                Visibility = Visibility.Collapsed,
                Child = item.ProgressInnerGreenBorder
            };

            Grid innerGrid;
            if (_physicalKeycaps || _classicKbKeycaps)
            {
                item.IsPhysicalKeycap = true;
                string legendTxt = _classicKbKeycaps
                    ? (item.ShortKey ?? "").ToUpperInvariant()
                        .Replace("C+", "CTRL+")
                        .Replace("S+", "SHF+")
                        .Replace("A+", "ALT+")
                    : (item.ShortKey ?? "").ToUpperInvariant();
                item.KeyText = new TextBlock
                {
                    Text = legendTxt,
                    FontFamily = _appFont,
                    FontWeight = FontWeights.ExtraBold,
                    FontSize = _classicKbKeycaps
                        ? (extraWide ? 5.2 : (wideBadge ? 5.7 : 6.2))
                        : (extraWide ? 6.3 : (wideBadge ? 7.0 : 7.8)),
                    HorizontalAlignment = _classicKbKeycaps ? HorizontalAlignment.Left : HorizontalAlignment.Center,
                    VerticalAlignment = _classicKbKeycaps ? VerticalAlignment.Top : VerticalAlignment.Center,
                    Margin = _classicKbKeycaps ? new Thickness(3.0, 1.5, 2.0, 0) : new Thickness(0),
                    TextTrimming = TextTrimming.CharacterEllipsis
                };
                TextOptions.SetTextFormattingMode(item.KeyText, TextFormattingMode.Display);
                TextOptions.SetTextRenderingMode(item.KeyText, TextRenderingMode.ClearType);

                item.NameText = new TextBlock
                {
                    Text = dispLabel.ToUpperInvariant(),
                    FontFamily = _appFont,
                    FontWeight = FontWeights.Bold,
                    FontSize = 6.3,
                    TextAlignment = TextAlignment.Center,
                    TextWrapping = TextWrapping.Wrap,
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    LineStackingStrategy = LineStackingStrategy.BlockLineHeight,
                    LineHeight = 7.6,
                    MaxHeight = 15.8,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };
                TextOptions.SetTextFormattingMode(item.NameText, TextFormattingMode.Display);

                var wallCanvas = new Canvas { IsHitTestVisible = false };
                item.KeycapWallCanvas = wallCanvas;
                item.KeycapTopWall = new Polygon { IsHitTestVisible = false };
                item.KeycapLeftWall = new Polygon { IsHitTestVisible = false };
                item.KeycapRightWall = new Polygon { IsHitTestVisible = false };
                item.KeycapBotWall = new Polygon { IsHitTestVisible = false };
                item.KeycapMiterTL = new Line { StrokeThickness = 0.85, IsHitTestVisible = false };
                item.KeycapMiterTR = new Line { StrokeThickness = 0.85, IsHitTestVisible = false };
                item.KeycapMiterBL = new Line { StrokeThickness = 0.85, IsHitTestVisible = false };
                item.KeycapMiterBR = new Line { StrokeThickness = 0.85, IsHitTestVisible = false };
                item.KeycapSpecLine = new Line { StrokeThickness = 1.0, IsHitTestVisible = false };

                wallCanvas.Children.Add(item.KeycapTopWall);
                wallCanvas.Children.Add(item.KeycapLeftWall);
                wallCanvas.Children.Add(item.KeycapRightWall);
                wallCanvas.Children.Add(item.KeycapBotWall);
                wallCanvas.Children.Add(item.KeycapMiterTL);
                wallCanvas.Children.Add(item.KeycapMiterTR);
                wallCanvas.Children.Add(item.KeycapMiterBL);
                wallCanvas.Children.Add(item.KeycapMiterBR);
                wallCanvas.Children.Add(item.KeycapSpecLine);

                item.KeycapTopSlot = new Border
                {
                    Height = _classicKbKeycaps ? 5.0 : 12.0,
                    VerticalAlignment = VerticalAlignment.Top,
                    Child = _classicKbKeycaps ? null : (UIElement)item.KeyText
                };

                var dishSp = new StackPanel
                {
                    Orientation = Orientation.Vertical,
                    VerticalAlignment = _classicKbKeycaps ? VerticalAlignment.Bottom : VerticalAlignment.Center,
                    HorizontalAlignment = HorizontalAlignment.Center
                };
                Image centeredWatermark3d = null;
                UIElement iconHost3d = null;
                bool showLenBadge = _sortByLength && item.DurationMs > 50000.0;
                string lenBadgeText = showLenBadge ? FormatClipDurationMmSs(item.DurationMs) : "";
                if (iconBmp != null)
                {
                    var iconImg = new Image
                    {
                        Source = iconBmp,
                        Width = _centerFaintIcon ? 30 : 14,
                        Height = _centerFaintIcon ? 30 : 14,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center,
                        Margin = _centerFaintIcon ? new Thickness(0) : new Thickness(0, 0, 0, _classicKbKeycaps ? 1.2 : 2.0),
                        Opacity = _centerFaintIcon ? 0.56 : 1.0,
                        IsHitTestVisible = false,
                        SnapsToDevicePixels = true
                    };
                    RenderOptions.SetBitmapScalingMode(iconImg, isPixelIcon ? BitmapScalingMode.NearestNeighbor : BitmapScalingMode.HighQuality);
                    item.IconImage = iconImg;
                    if (_centerFaintIcon)
                    {
                        if (showLenBadge)
                        {
                            var wmGrid = new Grid { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, IsHitTestVisible = false };
                            wmGrid.Children.Add(iconImg);
                            wmGrid.Children.Add(CreateDurationOverlayBadge(lenBadgeText));
                            iconHost3d = wmGrid;
                        }
                        else centeredWatermark3d = iconImg;
                    }
                    else if (showLenBadge)
                    {
                        iconImg.Margin = new Thickness(0);
                        var icGrid = new Grid
                        {
                            HorizontalAlignment = HorizontalAlignment.Center,
                            VerticalAlignment = VerticalAlignment.Center,
                            Margin = new Thickness(0, 0, 0, _classicKbKeycaps ? 1.2 : 2.0),
                            IsHitTestVisible = false
                        };
                        icGrid.Children.Add(iconImg);
                        icGrid.Children.Add(CreateDurationOverlayBadge(lenBadgeText));
                        dishSp.Children.Add(icGrid);
                    }
                    else dishSp.Children.Add(iconImg);
                }
                else if (showLenBadge)
                {
                    dishSp.Children.Add(CreateDurationOverlayBadge(lenBadgeText));
                }
                dishSp.Children.Add(item.NameText);

                dishSp.Margin = _microFitTextLayout
                    ? new Thickness(0.5, _classicKbKeycaps ? 7.5 : 0.5, 0.5, 0.5)
                    : (_classicKbKeycaps ? new Thickness(2.0, 9.5, 2.0, 2.0) : new Thickness(2.0, 1.5, 2.0, 1.5));
                var dishGrid = new Grid { ClipToBounds = true };
                dishGrid.Children.Add(item.ProgressFill);
                if (centeredWatermark3d != null) dishGrid.Children.Add(centeredWatermark3d);
                if (iconHost3d != null) dishGrid.Children.Add(iconHost3d);
                dishGrid.Children.Add(dishSp);
                if (_classicKbKeycaps) dishGrid.Children.Add(item.KeyText);

                item.KeycapDish = new Border
                {
                    CornerRadius = new CornerRadius(GetKeycapDishRadius()),
                    BorderThickness = new Thickness(0.85),
                    Padding = new Thickness(0),
                    ClipToBounds = true,
                    Child = dishGrid
                };

                innerGrid = new Grid();
                item.KeycapCanvasHost = innerGrid;
                innerGrid.Children.Add(wallCanvas);
                innerGrid.Children.Add(item.KeycapTopSlot);
                innerGrid.Children.Add(item.KeycapDish);
                if (item.BotHoverOverlaySlot != null) innerGrid.Children.Add(item.BotHoverOverlaySlot);

                var capForLayout = item;
                innerGrid.SizeChanged += (s, e) => LayoutPhysicalKeycapGeometry(capForLayout);
            }
            else
            {
                item.KeyText = new TextBlock
                {
                    Text = item.ShortKey,
                    FontFamily = _appFont,
                    FontWeight = FontWeights.Bold,
                    FontSize = extraWide ? 6.2 : (wideBadge ? 7.1 : 8.0),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };

                item.KeyBadge = new Border
                {
                    CornerRadius = new CornerRadius(3),
                    Padding = extraWide ? new Thickness(1.5, 0.3, 1.5, 0.3) : (wideBadge ? new Thickness(2.0, 0.3, 2.0, 0.3) : new Thickness(3.0, 0.3, 3.0, 0.3)),
                    HorizontalAlignment = HorizontalAlignment.Left,
                    VerticalAlignment = VerticalAlignment.Center,
                    Child = item.KeyText
                };

                // Top row: Key badge (e.g. C+1) + crisp 14x14 AI icon directly in the top-right beside it!
                var topRow = new Grid { Margin = new Thickness(0.5, 0, 0.5, 1.0), Height = 14 };
                item.TopRow = topRow;
                topRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                topRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                Grid.SetColumn(item.KeyBadge, 0);
                topRow.Children.Add(item.KeyBadge);

                Image centeredWatermark2d = null;
                UIElement iconHost2d = null;
                bool showLenBadge2d = _sortByLength && item.DurationMs > 50000.0;
                string lenBadgeText2d = showLenBadge2d ? FormatClipDurationMmSs(item.DurationMs) : "";
                if (iconBmp != null)
                {
                    var iconImg = new Image
                    {
                        Source = iconBmp,
                        Width = _centerFaintIcon ? 30 : 14,
                        Height = _centerFaintIcon ? 30 : 14,
                        HorizontalAlignment = _centerFaintIcon ? HorizontalAlignment.Center : HorizontalAlignment.Right,
                        VerticalAlignment = VerticalAlignment.Center,
                        Margin = _centerFaintIcon ? new Thickness(0) : new Thickness(1.5, 0, 0, 0),
                        Opacity = _centerFaintIcon ? 0.56 : 1.0,
                        IsHitTestVisible = false,
                        SnapsToDevicePixels = true
                    };
                    RenderOptions.SetBitmapScalingMode(iconImg, isPixelIcon ? BitmapScalingMode.NearestNeighbor : BitmapScalingMode.HighQuality);
                    item.IconImage = iconImg;
                    if (_centerFaintIcon)
                    {
                        if (showLenBadge2d)
                        {
                            var wm2d = new Grid { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, IsHitTestVisible = false };
                            wm2d.Children.Add(iconImg);
                            wm2d.Children.Add(CreateDurationOverlayBadge(lenBadgeText2d));
                            iconHost2d = wm2d;
                        }
                        else centeredWatermark2d = iconImg;
                    }
                    else if (showLenBadge2d)
                    {
                        iconImg.Margin = new Thickness(0);
                        var ic2d = new Grid
                        {
                            HorizontalAlignment = HorizontalAlignment.Right,
                            VerticalAlignment = VerticalAlignment.Center,
                            Margin = new Thickness(1.5, 0, 0, 0),
                            IsHitTestVisible = false
                        };
                        ic2d.Children.Add(iconImg);
                        ic2d.Children.Add(CreateDurationOverlayBadge(lenBadgeText2d));
                        Grid.SetColumn(ic2d, 1);
                        topRow.Children.Add(ic2d);
                    }
                    else
                    {
                        Grid.SetColumn(iconImg, 1);
                        topRow.Children.Add(iconImg);
                    }
                }
                else if (showLenBadge2d)
                {
                    var b2d = CreateDurationOverlayBadge(lenBadgeText2d);
                    b2d.HorizontalAlignment = HorizontalAlignment.Right;
                    Grid.SetColumn(b2d, 1);
                    topRow.Children.Add(b2d);
                }

                item.NameText = new TextBlock
                {
                    Text = dispLabel,
                    FontFamily = _appFont,
                    FontWeight = FontWeights.SemiBold,
                    FontSize = 7.2,
                    TextAlignment = TextAlignment.Center,
                    TextWrapping = TextWrapping.Wrap,
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    LineStackingStrategy = LineStackingStrategy.BlockLineHeight,
                    LineHeight = 8.0,
                    MaxHeight = 16.5,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };

                innerGrid = new Grid { ClipToBounds = true };
                innerGrid.Children.Add(item.ProgressFill);
                if (centeredWatermark2d != null) innerGrid.Children.Add(centeredWatermark2d);
                if (iconHost2d != null) innerGrid.Children.Add(iconHost2d);
                var innerClipRef = innerGrid;
                innerGrid.SizeChanged += (s, e) =>
                {
                    if (innerClipRef.ActualWidth > 2 && innerClipRef.ActualHeight > 2)
                        innerClipRef.Clip = new RectangleGeometry(new Rect(0, 0, innerClipRef.ActualWidth, innerClipRef.ActualHeight), 4.2, 4.2);
                };
                if (_compactLayeredTiles)
                {
                    // Compact hover-flip chip: clean [key + icon] at rest; flips smoothly to crisp sound name on hover or playback!
                    topRow.VerticalAlignment = VerticalAlignment.Center;
                    topRow.Margin = new Thickness(2.0, 0, 2.0, 0);
                    item.NameText.Margin = new Thickness(2.5, 0.5, 2.5, 0.5);
                    item.NameText.IsHitTestVisible = false;
                    innerGrid.Children.Add(topRow);
                    innerGrid.Children.Add(item.NameText);
                }
                else
                {
                    var stack = new StackPanel
                    {
                        Orientation = Orientation.Vertical,
                        VerticalAlignment = VerticalAlignment.Center,
                        HorizontalAlignment = HorizontalAlignment.Stretch,
                        Margin = _microFitTextLayout ? new Thickness(0.6, 0.5, 0.6, 0.6) : new Thickness(1.5, 1.2, 1.5, 2.0)
                    };
                    if (_centerFaintIcon || _microFitTextLayout)
                    {
                        item.KeyBadge.HorizontalAlignment = HorizontalAlignment.Center;
                        Grid.SetColumnSpan(item.KeyBadge, 2);
                    }
                    stack.Children.Add(topRow);
                    stack.Children.Add(item.NameText);
                    innerGrid.Children.Add(stack);
                }
                if (item.BotHoverOverlaySlot != null && !_compactLayeredTiles)
                    innerGrid.Children.Add(item.BotHoverOverlaySlot);
            }

            item.Card = new Border
            {
                CornerRadius = new CornerRadius(_physicalKeycaps ? 6.2 : 5.0),
                BorderThickness = new Thickness(1),
                Height = _physicalKeycaps ? 60.0 : 37.5,
                Margin = new Thickness(_physicalKeycaps ? 1.6 : 1.2),
                ClipToBounds = true,
                AllowDrop = true,
                Cursor = _clickToPlay ? Cursors.Hand : Cursors.Arrow,
                Child = innerGrid
            };
            var capturedItem = item;
            item.Card.ContextMenu = BuildCardContextMenu(capturedItem);
            item.Card.DragOver += (s, e) =>
            {
                if (e.Data.GetDataPresent(DataFormats.FileDrop))
                {
                    string[] files = e.Data.GetData(DataFormats.FileDrop) as string[];
                    if (files != null && files.Any(IsSupportedIconImage))
                    {
                        e.Effects = DragDropEffects.Copy;
                        e.Handled = true;
                    }
                }
            };
            item.Card.Drop += (s, e) =>
            {
                if (e.Data.GetDataPresent(DataFormats.FileDrop))
                {
                    string[] files = e.Data.GetData(DataFormats.FileDrop) as string[];
                    string imgFile = files != null ? files.FirstOrDefault(IsSupportedIconImage) : null;
                    if (!string.IsNullOrEmpty(imgFile))
                    {
                        e.Handled = true;
                        AssignCustomImageFileToItem(capturedItem, imgFile);
                    }
                }
            };
            item.Card.MouseEnter += (s, e) =>
            {
                capturedItem.IsHovered = true;
                SetHoveredComboItem(capturedItem);
                ApplyCardVisualState(capturedItem);
            };
            item.Card.MouseLeave += (s, e) =>
            {
                capturedItem.IsHovered = false;
                ApplyCardVisualState(capturedItem);
                if (_hoveredCardItem == capturedItem) SetHoveredComboItem(null);
            };
            item.Card.MouseLeftButtonDown += (s, e) =>
            {
                if (!_clickToPlay) return;
                // Additional click after double-click (or triple-click) unlocks full-length playback!
                if (capturedItem.IsPlaying && capturedItem.PlayingCappedLength)
                {
                    e.Handled = true;
                    capturedItem.PlayingCappedLength = false;
                    capturedItem.ActivePlayCapMs = 0.0;
                    capturedItem.ExpectedEndUtc = capturedItem.PlayStartUtc.AddMilliseconds(capturedItem.DurationMs + 350.0);
                    ApplyCardVisualState(capturedItem);
                    ShowHeaderStatus("Full length unlocked", "#4ADE80", 1600);
                    return;
                }
                if (e.ClickCount == 2)
                {
                    e.Handled = true;
                    bool useCap = capturedItem.DoubleClickLengthSec > 0.05
                        && (capturedItem.DoubleClickLengthSec * 1000.0) < Math.Max(100.0, capturedItem.DurationMs - 60.0);
                    PlayKeybindItem(capturedItem, useCap ? capturedItem.DoubleClickLengthSec * 1000.0 : 0.0);
                }
            };
            ApplyCardFontScale(item);
            ApplyCardContentVisibility(item);
        }

        private ContextMenu BuildCardContextMenu(KeybindItem item)
        {
            var cm = new ContextMenu();
            var mPreview = new MenuItem { Header = T("Local Ear-Check (Headphones Only)", "本地试听（仅耳机播放）") };
            mPreview.Click += (s, e) => PlayLocalEarCheck(item);
            var mStopPreview = new MenuItem { Header = T("Stop Ear-Check", "停止试听") };
            mStopPreview.Click += (s, e) => { StopLocalEarCheck(); ShowHeaderStatus(T("Ear-check stopped", "已停止试听"), "#94A3B8", 1600); };

            var mRebind = new MenuItem { Header = T("Change Keybind...", "修改快捷键...") };
            mRebind.Click += (s, e) => PromptRebindTile(item);

            var mAudioTiming = new MenuItem { Header = "Clip Audio & Timing..." };
            mAudioTiming.Click += (s, e) => ShowClipAudioTimingDialog(item);

            var mVol = new MenuItem { Header = T("Clip Volume (", "单曲音量 (") + ((int)Math.Round(item.ClipVolume * 100)) + "%)" };
            foreach (int pct in new[] { 25, 50, 75, 100, 125, 150 })
            {
                double v = pct / 100.0;
                int pctCap = pct;
                var sub = new MenuItem
                {
                    Header = pct + "%",
                    IsCheckable = true,
                    IsChecked = Math.Abs(item.ClipVolume - v) < 0.03
                };
                sub.Click += (s, e) =>
                {
                    MarkVolumeUnsavedEdit(item, v);
                    mVol.Header = T("Clip Volume (", "单曲音量 (") + pctCap + "%)";
                    foreach (MenuItem mi in mVol.Items.OfType<MenuItem>())
                        mi.IsChecked = string.Equals(Convert.ToString(mi.Header), pctCap + "%", StringComparison.Ordinal);
                    ShowHeaderStatus(T("Vol ", "音量 ") + pctCap + "% *", "#38BDF8", 1800);
                };
                mVol.Items.Add(sub);
            }
            mVol.Items.Add(new Separator());
            var mKnob = new MenuItem { Header = "Custom Volume Slider (0%–300%)..." };
            mKnob.Click += (s, e) => ShowClipAudioTimingDialog(item);
            mVol.Items.Add(mKnob);

            var mCategory = new MenuItem { Header = T("Category", "分类") };

            var mRename = new MenuItem { Header = T("Rename Label...", "重命名标签...") };
            mRename.Click += (s, e) => PromptRenameTile(item);
            var mReroll = new MenuItem { Header = T("Re-roll Random Icon", "随机更换图标") };
            mReroll.Click += (s, e) => RerollItemIcon(item);
            var mPick = new MenuItem { Header = T("Upload / Pick Custom Icon (≤14×14 or auto-fit)...", "上传 / 选择自定义图标 (≤14×14 自动适配)...") };
            mPick.Click += (s, e) => PickCustomIconForItem(item);
            var mRemove = new MenuItem { Header = T("Remove / Unbind Sound", "移除音效绑定") };
            mRemove.Click += (s, e) => RemoveSoundItem(item);

            cm.Items.Add(mPreview);
            cm.Items.Add(mStopPreview);
            cm.Items.Add(new Separator());
            cm.Items.Add(mRebind);
            cm.Items.Add(mAudioTiming);
            cm.Items.Add(mVol);
            cm.Items.Add(mCategory);
            cm.Items.Add(new Separator());
            cm.Items.Add(mRename);
            cm.Items.Add(mReroll);
            cm.Items.Add(mPick);
            cm.Items.Add(new Separator());
            cm.Items.Add(mRemove);
            cm.Opened += (s, e) =>
            {
                int curVolPct = (int)Math.Round(item.ClipVolume * 100);
                string capTag = item.DoubleClickLengthSec > 0.05
                    ? (" • " + item.DoubleClickLengthSec.ToString("0.0", CultureInfo.InvariantCulture) + "s")
                    : "";
                mAudioTiming.Header = "Clip Audio & Timing (" + curVolPct + "%" + capTag + ")...";
                mVol.Header = T("Clip Volume (", "单曲音量 (") + curVolPct + "%)";
                foreach (MenuItem mi in mVol.Items.OfType<MenuItem>())
                    mi.IsChecked = string.Equals(Convert.ToString(mi.Header), curVolPct + "%", StringComparison.Ordinal);
                mStopPreview.Visibility = _earCheckPlaying ? Visibility.Visible : Visibility.Collapsed;
                mCategory.Items.Clear();

                bool isUncat = string.IsNullOrWhiteSpace(item.TabName);
                var mNone = new MenuItem
                {
                    Header = T("No Category (Top List)", "无分类（置顶列表）"),
                    IsCheckable = true,
                    IsChecked = isUncat
                };
                mNone.Click += (cs, ce) => MoveItemToCategory(item, "");
                mCategory.Items.Add(mNone);

                var existingCats = (_board != null && _board.Tabs != null)
                    ? _board.Tabs
                        .Where(t => !string.IsNullOrWhiteSpace(t.Name))
                        .Select(t => t.Name.Trim())
                        .Distinct(StringComparer.OrdinalIgnoreCase)
                        .OrderByDescending(n => string.Equals(n, "My Sounds", StringComparison.OrdinalIgnoreCase))
                        .ToList()
                    : new List<string>();

                if (existingCats.Count > 0)
                {
                    mCategory.Items.Add(new Separator());
                    foreach (string catName in existingCats)
                    {
                        string catCap = catName;
                        var mCat = new MenuItem
                        {
                            Header = catCap,
                            IsCheckable = true,
                            IsChecked = !isUncat && string.Equals(item.TabName, catCap, StringComparison.OrdinalIgnoreCase)
                        };
                        mCat.Click += (cs, ce) => MoveItemToCategory(item, catCap);
                        mCategory.Items.Add(mCat);
                    }
                }

                mCategory.Items.Add(new Separator());
                var mNewCat = new MenuItem { Header = T("+ New Category...", "+ 新建分类...") };
                mNewCat.Click += (cs, ce) => PromptNewCategoryForItem(item);
                mCategory.Items.Add(mNewCat);
            };
            return cm;
        }

        private double GetSavedDiskVolume(int soundId)
        {
            double orig;
            if (_unsavedOriginalVolumes.TryGetValue(soundId, out orig)) return orig;
            if (_board != null && _board.Tabs != null)
            {
                foreach (var t in _board.Tabs)
                {
                    var found = t.Sounds.FirstOrDefault(s => s.Id == soundId);
                    if (found != null) return found.Volume;
                }
            }
            return 1.0;
        }

        private static Geometry BuildKnobArcGeometry(double cx, double cy, double r, double startDeg, double sweepDeg)
        {
            if (sweepDeg <= 0.5) return Geometry.Empty;
            double rad1 = startDeg * Math.PI / 180.0;
            double rad2 = (startDeg + sweepDeg) * Math.PI / 180.0;
            Point p1 = new Point(cx + r * Math.Cos(rad1), cy + r * Math.Sin(rad1));
            Point p2 = new Point(cx + r * Math.Cos(rad2), cy + r * Math.Sin(rad2));
            bool isLarge = sweepDeg > 180.0;
            var fig = new PathFigure { StartPoint = p1, IsClosed = false, IsFilled = false };
            fig.Segments.Add(new ArcSegment(p2, new Size(r, r), 0, isLarge, SweepDirection.Clockwise, true));
            var geo = new PathGeometry();
            geo.Figures.Add(fig);
            return geo;
        }

        private void ShowClipAudioTimingDialog(KeybindItem item)
        {
            if (item == null) return;
            bool wasTopmost = Topmost;
            try
            {
                if (wasTopmost) Topmost = false;
                double clipSec = Math.Max(0.4, Math.Round(item.DurationMs / 1000.0, 2));

                var dlg = new Window
                {
                    Title = "Clip Audio & Timing",
                    Width = 336,
                    SizeToContent = SizeToContent.Height,
                    WindowStyle = WindowStyle.None,
                    AllowsTransparency = true,
                    Background = Brushes.Transparent,
                    WindowStartupLocation = WindowStartupLocation.CenterOwner,
                    Owner = this,
                    Topmost = true,
                    ResizeMode = ResizeMode.NoResize
                };

                var box = new Border
                {
                    CornerRadius = new CornerRadius(10),
                    Background = new SolidColorBrush(Color.FromArgb(248, _theme.FrameRgb.R, _theme.FrameRgb.G, _theme.FrameRgb.B)),
                    BorderBrush = BrushFromHex(_theme.FrameBorder, 195),
                    BorderThickness = new Thickness(1.2),
                    Padding = new Thickness(14, 11, 14, 12),
                    Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 16, ShadowDepth = 3, Opacity = 0.6 }
                };

                var root = new StackPanel();
                var hdr = new Grid { Margin = new Thickness(0, 0, 0, 8), Cursor = Cursors.SizeAll, Background = Brushes.Transparent };
                hdr.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                hdr.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                hdr.MouseLeftButtonDown += (s, e) => { if (e.ButtonState == MouseButtonState.Pressed) { try { dlg.DragMove(); } catch { } } };

                var titleTb = new TextBlock
                {
                    Text = "Clip Audio & Timing — " + GetDisplayLabel(item),
                    FontFamily = _appFont,
                    FontSize = 9.5,
                    FontWeight = FontWeights.Bold,
                    Foreground = BrushFromHex(_theme.TitleFg),
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    VerticalAlignment = VerticalAlignment.Center
                };
                var xBtn = MakeHeaderButton("×", "Close", () => dlg.Close());
                Grid.SetColumn(titleTb, 0); Grid.SetColumn(xBtn, 1);
                hdr.Children.Add(titleTb); hdr.Children.Add(xBtn);
                root.Children.Add(hdr);

                // --- SECTION 1: CUSTOM VOLUME SLIDER (0% - 300%) WITH DRAGGABLE LITTLE KNOB + PRESETS UP TO 150% ---
                var volTopRow = new Grid { Margin = new Thickness(0, 0, 0, 4) };
                volTopRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                volTopRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                var volSecHdr = new TextBlock
                {
                    Text = "CUSTOM VOLUME (0% – 300%)",
                    FontFamily = _appFont,
                    FontSize = 7.8,
                    FontWeight = FontWeights.Bold,
                    Foreground = BrushFromHex(_theme.SectionFg),
                    VerticalAlignment = VerticalAlignment.Center
                };
                var volBigText = new TextBlock
                {
                    FontFamily = _appFont,
                    FontSize = 15.0,
                    FontWeight = FontWeights.Bold,
                    Foreground = BrushFromHex(_theme.TitleFg),
                    VerticalAlignment = VerticalAlignment.Center
                };
                Grid.SetColumn(volSecHdr, 0);
                Grid.SetColumn(volBigText, 1);
                volTopRow.Children.Add(volSecHdr);
                volTopRow.Children.Add(volBigText);
                root.Children.Add(volTopRow);

                var volStateText = new TextBlock
                {
                    FontFamily = _appFont,
                    FontSize = 7.6,
                    Foreground = BrushFromHex(_theme.MutedFg, 205),
                    Margin = new Thickness(0, 0, 0, 6)
                };
                root.Children.Add(volStateText);

                // Tactile horizontal 0%-300% slider with a draggable little knob + mouse wheel support
                var volSlider = new Slider
                {
                    Minimum = 0,
                    Maximum = 300,
                    Value = Math.Max(0, Math.Min(300, Math.Round(item.ClipVolume * 100))),
                    SmallChange = 1,
                    LargeChange = 10,
                    TickFrequency = 1,
                    IsSnapToTickEnabled = true,
                    IsMoveToPointEnabled = true,
                    Cursor = Cursors.Hand,
                    Margin = new Thickness(0, 2, 0, 7),
                    ToolTip = "Drag knob or scroll mouse wheel for exact 0%–300% clip volume"
                };
                root.Children.Add(volSlider);

                var presetAndTestRow = new Grid { Margin = new Thickness(0, 0, 0, 4) };
                presetAndTestRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                presetAndTestRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                var presetWrap = new WrapPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };

                bool suppressVolSlider = false;
                Action updateKnobUi = () =>
                {
                    int pct = Math.Max(0, Math.Min(300, (int)Math.Round(item.ClipVolume * 100)));
                    volBigText.Text = pct + "%";
                    volBigText.Foreground = pct <= 105
                        ? BrushFromHex(_theme.TitleFg)
                        : (pct <= 175 ? BrushFromHex("#FCD34D") : BrushFromHex("#FCA5A5"));

                    int savedPct = (int)Math.Round(GetSavedDiskVolume(item.SoundId) * 100);
                    if (_unsavedOriginalVolumes.ContainsKey(item.SoundId))
                        volStateText.Text = "Pending Save  •  Saved: " + savedPct + "%";
                    else if (_sessionVolumeOverrides.ContainsKey(item.SoundId) && Math.Abs(item.ClipVolume - GetSavedDiskVolume(item.SoundId)) > 0.005)
                        volStateText.Text = "Normal (session only)  •  Saved: " + savedPct + "%";
                    else
                        volStateText.Text = "Saved volume: " + savedPct + "%";

                    suppressVolSlider = true;
                    volSlider.Value = pct;
                    suppressVolSlider = false;
                };

                Action<int> setClipPct = (newPct) =>
                {
                    int clamped = Math.Max(0, Math.Min(300, newPct));
                    double newV = Math.Round(clamped / 100.0, 2);
                    if (Math.Abs(item.ClipVolume - newV) >= 0.005)
                    {
                        MarkVolumeUnsavedEdit(item, newV);
                    }
                    updateKnobUi();
                };

                volSlider.ValueChanged += (s, e) =>
                {
                    if (suppressVolSlider) return;
                    setClipPct((int)Math.Round(volSlider.Value));
                };
                volSlider.PreviewMouseWheel += (s, e) =>
                {
                    e.Handled = true;
                    int step = (Keyboard.Modifiers & ModifierKeys.Shift) != 0 ? 1 : 5;
                    int cur = (int)Math.Round(volSlider.Value);
                    setClipPct(cur + (e.Delta > 0 ? step : -step));
                };

                // Presets go up to 150% only (custom slider covers 0%-300%!)
                foreach (int pVal in new[] { 25, 50, 75, 100, 125, 150 })
                {
                    int pCap = pVal;
                    var pTxt = new TextBlock
                    {
                        Text = pVal + "%",
                        FontFamily = _appFont,
                        FontSize = 7.4,
                        FontWeight = FontWeights.SemiBold,
                        Foreground = BrushFromHex(_theme.MutedFg, 225)
                    };
                    var pBtn = new Border
                    {
                        CornerRadius = new CornerRadius(3.5),
                        BorderThickness = new Thickness(0.8),
                        BorderBrush = BrushFromHex(_theme.FrameBorder, 95),
                        Background = new SolidColorBrush(Color.FromArgb(165, _theme.KbRgb.R, _theme.KbRgb.G, _theme.KbRgb.B)),
                        Padding = new Thickness(5, 1.8, 5, 1.8),
                        Margin = new Thickness(0, 0, 3.5, 3),
                        Cursor = Cursors.Hand,
                        Child = pTxt
                    };
                    pBtn.MouseLeftButtonDown += (s, e) => { e.Handled = true; setClipPct(pCap); };
                    presetWrap.Children.Add(pBtn);
                }

                var earBtn = new Button
                {
                    Content = "▶ Test",
                    FontFamily = _appFont,
                    FontSize = 7.8,
                    FontWeight = FontWeights.SemiBold,
                    Padding = new Thickness(8, 2.5, 8, 2.5),
                    VerticalAlignment = VerticalAlignment.Center,
                    Background = BrushFromHex(_theme.CtrlBadgeBg, 225),
                    Foreground = BrushFromHex(_theme.CtrlBadgeFg),
                    BorderBrush = BrushFromHex(_theme.CtrlBorder, 185),
                    BorderThickness = new Thickness(0.9),
                    Cursor = Cursors.Hand
                };
                earBtn.Click += (s, e) => PlayLocalEarCheck(item);

                Grid.SetColumn(presetWrap, 0);
                Grid.SetColumn(earBtn, 1);
                presetAndTestRow.Children.Add(presetWrap);
                presetAndTestRow.Children.Add(earBtn);
                root.Children.Add(presetAndTestRow);
                updateKnobUi();

                // Divider
                root.Children.Add(new Border
                {
                    Height = 1,
                    Background = BrushFromHex(_theme.FrameBorder, 65),
                    Margin = new Thickness(0, 4, 0, 9)
                });

                // --- SECTION 2: SAVED DOUBLE-CLICK LENGTH SLIDER ---
                var lenHdrRow = new Grid { Margin = new Thickness(0, 0, 0, 4) };
                lenHdrRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                lenHdrRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                var lenSecHdr = new TextBlock
                {
                    Text = "SAVED DOUBLE-CLICK LENGTH",
                    FontFamily = _appFont,
                    FontSize = 7.8,
                    FontWeight = FontWeights.Bold,
                    Foreground = BrushFromHex(_theme.SectionFg),
                    VerticalAlignment = VerticalAlignment.Center
                };
                var lenValText = new TextBlock
                {
                    FontFamily = _appFont,
                    FontSize = 8.4,
                    FontWeight = FontWeights.Bold,
                    Foreground = BrushFromHex("#4ADE80"),
                    VerticalAlignment = VerticalAlignment.Center
                };
                Grid.SetColumn(lenSecHdr, 0);
                Grid.SetColumn(lenValText, 1);
                lenHdrRow.Children.Add(lenSecHdr);
                lenHdrRow.Children.Add(lenValText);
                root.Children.Add(lenHdrRow);

                var lenSliderRow = new Grid { Margin = new Thickness(0, 2, 0, 5) };
                lenSliderRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                lenSliderRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                double initLen = item.DoubleClickLengthSec > 0.05 ? Math.Min(clipSec, item.DoubleClickLengthSec) : 0.0;
                var lenSlider = new Slider
                {
                    Minimum = 0.0,
                    Maximum = clipSec,
                    Value = initLen,
                    SmallChange = 0.1,
                    LargeChange = 0.5,
                    TickFrequency = 0.1,
                    VerticalAlignment = VerticalAlignment.Center,
                    Cursor = Cursors.Hand
                };
                var fullBtn = new Button
                {
                    Content = "Full",
                    FontFamily = _appFont,
                    FontSize = 7.6,
                    FontWeight = FontWeights.SemiBold,
                    Padding = new Thickness(7, 2, 7, 2),
                    Margin = new Thickness(7, 0, 0, 0),
                    Background = new SolidColorBrush(Color.FromArgb(170, _theme.KbRgb.R, _theme.KbRgb.G, _theme.KbRgb.B)),
                    Foreground = BrushFromHex(_theme.MutedFg, 225),
                    BorderBrush = BrushFromHex(_theme.FrameBorder, 105),
                    BorderThickness = new Thickness(0.8),
                    Cursor = Cursors.Hand
                };

                Action refreshLenLabel = () =>
                {
                    double v = lenSlider.Value;
                    if (v <= 0.08 || v >= clipSec - 0.05)
                    {
                        lenValText.Text = "Full (" + clipSec.ToString("0.0", CultureInfo.InvariantCulture) + "s)";
                        lenValText.Foreground = BrushFromHex(_theme.MutedFg, 215);
                    }
                    else
                    {
                        lenValText.Text = v.ToString("0.0", CultureInfo.InvariantCulture) + "s / " + clipSec.ToString("0.0", CultureInfo.InvariantCulture) + "s";
                        lenValText.Foreground = BrushFromHex("#4ADE80");
                    }
                };
                refreshLenLabel();

                Action commitLen = () =>
                {
                    double v = lenSlider.Value;
                    double saveSec = (v <= 0.08 || v >= clipSec - 0.05) ? 0.0 : Math.Round(v, 2);
                    item.DoubleClickLengthSec = saveSec;
                    if (_board != null)
                        SoundboardLibrary.SetSoundDoubleClickLength(_board, item.SoundId, saveSec, true);
                    refreshLenLabel();
                };

                lenSlider.ValueChanged += (s, e) => refreshLenLabel();
                lenSlider.PreviewMouseUp += (s, e) => commitLen();
                fullBtn.Click += (s, e) =>
                {
                    lenSlider.Value = 0.0;
                    commitLen();
                };

                Grid.SetColumn(lenSlider, 0);
                Grid.SetColumn(fullBtn, 1);
                lenSliderRow.Children.Add(lenSlider);
                lenSliderRow.Children.Add(fullBtn);
                root.Children.Add(lenSliderRow);

                root.Children.Add(new TextBlock
                {
                    Text = "Double-click plays up to this saved length (hinted by a 1px green inner border). Click again while playing — or triple-click — to play full length.",
                    FontFamily = _appFont,
                    FontSize = 7.4,
                    Foreground = BrushFromHex(_theme.MutedFg, 185),
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 0, 0, 8)
                });

                var closeFooter = new Button
                {
                    Content = "Done",
                    FontFamily = _appFont,
                    FontSize = 8.4,
                    FontWeight = FontWeights.SemiBold,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    Padding = new Thickness(14, 3.5, 14, 3.5),
                    Background = BrushFromHex(_theme.CtrlBadgeBg, 235),
                    Foreground = BrushFromHex(_theme.CtrlBadgeFg),
                    BorderBrush = BrushFromHex(_theme.CtrlBorder, 200),
                    BorderThickness = new Thickness(1),
                    Cursor = Cursors.Hand
                };
                closeFooter.Click += (s, e) => dlg.Close();
                root.Children.Add(closeFooter);

                box.Child = root;
                dlg.Content = box;
                dlg.KeyDown += (s, e) => { if (e.Key == Key.Escape) dlg.Close(); };
                dlg.ShowDialog();
            }
            finally
            {
                if (wasTopmost) SetPinned(true, false);
                Activate();
            }
        }

        private void MoveItemToCategory(KeybindItem item, string targetCategory)
        {
            if (item == null || _board == null) return;
            string cleanTarget = (targetCategory ?? "").Trim();
            if (SoundboardLibrary.MoveSoundToCategory(_board, item.SoundId, cleanTarget, false))
            {
                MarkUnsavedEdits();
                LoadKeybinds();
                ApplyTheme();
                string msg = cleanTarget.Length == 0 ? T("Moved to top *", "已移至顶部 *") : ("→ " + cleanTarget + " *");
                ShowHeaderStatus(msg, "#38BDF8", 2200);
            }
        }

        private void PromptNewCategoryForItem(KeybindItem item)
        {
            if (item == null) return;
            bool wasTopmost = Topmost;
            try
            {
                if (wasTopmost) Topmost = false;
                var dlg = new Window
                {
                    Title = T("New Category", "新建分类"),
                    Width = 290,
                    Height = 112,
                    WindowStyle = WindowStyle.None,
                    AllowsTransparency = true,
                    Background = Brushes.Transparent,
                    WindowStartupLocation = WindowStartupLocation.CenterOwner,
                    Owner = this,
                    Topmost = true
                };
                var box = new Border
                {
                    CornerRadius = new CornerRadius(8),
                    Background = BrushFromHex("#0F172A", 245),
                    BorderBrush = BrushFromHex(_theme.FrameBorder, 200),
                    BorderThickness = new Thickness(1.2),
                    Padding = new Thickness(10)
                };
                var sp = new StackPanel();
                sp.Children.Add(new TextBlock
                {
                    Text = T("Category for \"" + GetDisplayLabel(item) + "\" (blank = top list):", "为「" + GetDisplayLabel(item) + "」设置分类（留空 = 置顶）："),
                    FontFamily = _appFont,
                    FontSize = 8.5,
                    Foreground = BrushFromHex("#E2E8F0"),
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    Margin = new Thickness(0, 0, 0, 6)
                });
                var tb = new TextBox
                {
                    Text = "",
                    FontFamily = _appFont,
                    FontSize = 10,
                    Padding = new Thickness(4, 3, 4, 3),
                    Background = BrushFromHex("#1E293B"),
                    Foreground = Brushes.White,
                    BorderBrush = BrushFromHex(_theme.FrameBorder, 160),
                    CaretBrush = Brushes.White
                };
                sp.Children.Add(tb);

                var btnRow = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 8, 0, 0) };
                var okBtn = new Button { Content = T("Move", "移动"), Width = 58, Height = 22, Margin = new Thickness(0, 0, 5, 0), IsDefault = true, FontFamily = _appFont, FontSize = 9 };
                var cancelBtn = new Button { Content = T("Cancel", "取消"), Width = 64, Height = 22, IsCancel = true, FontFamily = _appFont, FontSize = 9 };
                okBtn.Click += (s, e) => { dlg.DialogResult = true; dlg.Close(); };
                btnRow.Children.Add(okBtn);
                btnRow.Children.Add(cancelBtn);
                sp.Children.Add(btnRow);
                box.Child = sp;
                dlg.Content = box;
                dlg.Loaded += (s, e) => tb.Focus();

                if (dlg.ShowDialog() == true)
                {
                    MoveItemToCategory(item, (tb.Text ?? "").Trim());
                }
            }
            catch { }
            finally
            {
                if (wasTopmost) SetPinned(true, false);
                Activate();
            }
        }

        private void PlayLocalEarCheck(KeybindItem item)
        {
            if (item == null || string.IsNullOrWhiteSpace(item.SoundPath)) return;
            string winPath = item.SoundPath.Replace('/', '\\');
            if (!File.Exists(winPath)) { ShowHeaderStatus("File missing", "#F87171", 2500); return; }
            try
            {
                StopAllPlayback();
                _earCheckPlaying = true;
                ShowHeaderStatus("Ear-check ▶", "#38BDF8", 0);
                float gain = (float)Math.Max(0.05, Math.Min(3.0, _localVolume * item.ClipVolume));
                _audioEngine.PlayLocalOnly(item.SoundPath, _localDeviceId, gain, () =>
                {
                    Dispatcher.BeginInvoke(new Action(() =>
                    {
                        if (_earCheckPlaying)
                        {
                            _earCheckPlaying = false;
                            _countLabel.Text = FormatCountHeader();
                            _countLabel.Foreground = BrushFromHex(_theme.MutedFg);
                        }
                    }));
                });
            }
            catch
            {
                StopLocalEarCheck();
                ShowHeaderStatus("Preview err", "#F87171", 2500);
            }
        }

        private void StopLocalEarCheck()
        {
            _earCheckPlaying = false;
            _audioEngine.StopAll();
        }

        private void RestoreProfileFromBackup()
        {
            bool wasTopmost = Topmost;
            string zipPath = null;
            string backupsDir = SoundboardLibrary.ResolveBackupsDir();
            try
            {
                if (wasTopmost) Topmost = false;
                using (var dlg = new Forms.OpenFileDialog())
                {
                    dlg.Title = "Select a Key HUD Backup (.zip) to Restore";
                    dlg.Filter = "ZIP Backup (*.zip)|*.zip";
                    if (Directory.Exists(backupsDir)) dlg.InitialDirectory = backupsDir;
                    if (dlg.ShowDialog() == Forms.DialogResult.OK && File.Exists(dlg.FileName))
                        zipPath = dlg.FileName;
                }
                if (string.IsNullOrEmpty(zipPath)) return;
                var ans = MessageBox.Show(this,
                    "Restore sounds, bindings, custom icons, and HUD settings from:\n" + System.IO.Path.GetFileName(zipPath) + "?",
                    "Restore Profile Backup", MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (ans != MessageBoxResult.Yes) return;
            }
            finally
            {
                if (wasTopmost) SetPinned(true, false);
                Activate();
            }

            StopAllPlayback();
            ShowHeaderStatus("Restoring...", "#FDE047", 0);
            string appDataHud = SoundboardLibrary.AppDataDir;
            string soundsDir = SoundboardLibrary.ResolveDefaultSoundsDir();
            string iconsDirSnap = _iconsDir;
            string customDirSnap = _customIconsDir;

            ThreadPool.QueueUserWorkItem(_ =>
            {
                string err = null;
                bool extractedSoundboard = false;
                string extractedLegacyCfg = null;
                try
                {
                    Directory.CreateDirectory(appDataHud);
                    Directory.CreateDirectory(soundsDir);
                    Directory.CreateDirectory(customDirSnap);
                    Directory.CreateDirectory(iconsDirSnap);

                    using (var zip = ZipFile.OpenRead(zipPath))
                    {
                        foreach (var entry in zip.Entries)
                        {
                            if (string.IsNullOrEmpty(entry.Name)) continue;
                            string full = entry.FullName.Replace('\\', '/');
                            string dest = null;
                            if (full.StartsWith("Config/", StringComparison.OrdinalIgnoreCase))
                            {
                                string rel = full.Substring(7).Replace('/', '\\');
                                if (string.Equals(rel, "soundboard.json", StringComparison.OrdinalIgnoreCase))
                                    extractedSoundboard = true;
                                dest = System.IO.Path.Combine(appDataHud, rel);
                                if (string.Equals(rel, "config.json", StringComparison.OrdinalIgnoreCase))
                                    extractedLegacyCfg = dest;
                            }
                            else if (full.StartsWith("Sounds/", StringComparison.OrdinalIgnoreCase))
                                dest = System.IO.Path.Combine(soundsDir, full.Substring(7).Replace('/', '\\'));
                            else if (full.StartsWith("CustomIcons/", StringComparison.OrdinalIgnoreCase))
                                dest = System.IO.Path.Combine(customDirSnap, full.Substring(12).Replace('/', '\\'));
                            else if (full.StartsWith("BuiltInIcons/", StringComparison.OrdinalIgnoreCase))
                                dest = System.IO.Path.Combine(iconsDirSnap, full.Substring(13).Replace('/', '\\'));

                            if (dest != null)
                            {
                                Directory.CreateDirectory(System.IO.Path.GetDirectoryName(dest));
                                entry.ExtractToFile(dest, true);
                            }
                        }
                    }

                    // Backward compatibility: restoring an older Soundux backup without soundboard.json
                    if (!extractedSoundboard && !string.IsNullOrEmpty(extractedLegacyCfg) && File.Exists(extractedLegacyCfg))
                    {
                        var fresh = new SoundboardData();
                        SoundboardLibrary.ImportFromSounduxFile(fresh, extractedLegacyCfg);
                        SoundboardLibrary.Save(fresh);
                    }
                }
                catch (Exception ex) { err = ex.Message; }

                Dispatcher.BeginInvoke(new Action(() =>
                {
                    if (!string.IsNullOrEmpty(err)) { ShowHeaderStatus("Restore err", "#F87171", 3500); return; }
                    _iconCache.Clear();
                    LoadUiState();
                    SoundboardLibrary.ActiveProfile = _activeProfile;
                    LoadAssignedPackIcons();
                    LoadCustomLabels();
                    _board = SoundboardLibrary.LoadOrMigrate();
                    LoadKeybinds();
                    ApplyTheme();
                    ShowHeaderStatus("Restored!", "#4ADE80", 3500);
                }));
            });
        }

        private void PromptRenameTile(KeybindItem item)
        {
            bool wasTopmost = Topmost;
            try
            {
                if (wasTopmost) Topmost = false;
                string current = GetDisplayLabel(item);
                var dlg = new Window
                {
                    Title = "Rename Tile",
                    Width = 290,
                    Height = 112,
                    WindowStyle = WindowStyle.None,
                    AllowsTransparency = true,
                    Background = Brushes.Transparent,
                    WindowStartupLocation = WindowStartupLocation.CenterOwner,
                    Owner = this,
                    Topmost = true
                };
                var box = new Border
                {
                    CornerRadius = new CornerRadius(8),
                    Background = BrushFromHex("#0F172A", 245),
                    BorderBrush = BrushFromHex(_theme.FrameBorder, 200),
                    BorderThickness = new Thickness(1.2),
                    Padding = new Thickness(10)
                };
                var sp = new StackPanel();
                sp.Children.Add(new TextBlock
                {
                    Text = T("Rename \"" + item.SoundName + "\" (leave blank to reset):", "重命名「" + item.SoundName + "」（留空恢复原名）："),
                    FontFamily = _appFont,
                    FontSize = 8.5,
                    Foreground = BrushFromHex("#E2E8F0"),
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    Margin = new Thickness(0, 0, 0, 6)
                });
                var tb = new TextBox
                {
                    Text = current,
                    FontFamily = _appFont,
                    FontSize = 10,
                    Padding = new Thickness(4, 3, 4, 3),
                    Background = BrushFromHex("#1E293B"),
                    Foreground = Brushes.White,
                    BorderBrush = BrushFromHex(_theme.FrameBorder, 160),
                    CaretBrush = Brushes.White
                };
                tb.SelectAll();
                sp.Children.Add(tb);

                var btnRow = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 8, 0, 0) };
                var okBtn = new Button { Content = T("Save", "确定"), Width = 64, Height = 22, Margin = new Thickness(0, 0, 5, 0), IsDefault = true, FontFamily = _appFont, FontSize = 9 };
                var cancelBtn = new Button { Content = T("Cancel", "取消"), Width = 64, Height = 22, IsCancel = true, FontFamily = _appFont, FontSize = 9 };
                okBtn.Click += (s, e) => { dlg.DialogResult = true; dlg.Close(); };
                btnRow.Children.Add(okBtn);
                btnRow.Children.Add(cancelBtn);
                sp.Children.Add(btnRow);
                box.Child = sp;
                dlg.Content = box;
                dlg.Loaded += (s, e) => tb.Focus();

                if (dlg.ShowDialog() == true)
                {
                    string norm = (item.SoundName ?? "").Trim().ToLowerInvariant();
                    string entered = (tb.Text ?? "").Trim();
                    if (string.IsNullOrEmpty(entered) || string.Equals(entered, item.SoundName, StringComparison.Ordinal))
                        _customLabels.Remove(norm);
                    else
                        _customLabels[norm] = entered;
                    item.NameText.Text = item.IsPhysicalKeycap ? (GetDisplayLabel(item) ?? "").ToUpperInvariant() : GetDisplayLabel(item);
                    MarkUnsavedEdits();
                    ShowHeaderStatus("Renamed (unsaved)", "#38BDF8", 2200);
                }
            }
            catch { }
            finally
            {
                if (wasTopmost) SetPinned(true, false);
                Activate();
            }
        }

        private void RerollItemIcon(KeybindItem item)
        {
            string picked = PickUnusedRandomIconToken();
            if (string.IsNullOrEmpty(picked))
            {
                ShowHeaderStatus("No unused icons", "#FBBF24", 2500);
                return;
            }
            string norm = (item.SoundName ?? "").Trim().ToLowerInvariant();
            _assignedPackIcons[norm] = picked;
            _usedIconHistory.Add(picked);
            MarkUnsavedEdits();
            LoadKeybinds();
            ApplyTheme();
            ShowHeaderStatus("Icon swapped *", "#C084FC", 2000);
        }

        private void PickCustomIconForItem(KeybindItem item)
        {
            bool wasTopmost = Topmost;
            try
            {
                if (wasTopmost) Topmost = false;
                using (var dlg = new Forms.OpenFileDialog())
                {
                    dlg.Title = "Upload / choose icon (≤14×14 pixel-exact, or larger auto-fit) for " + GetDisplayLabel(item);
                    dlg.Filter = "Icon Images (*.png;*.gif;*.bmp;*.ico;*.jpg;*.jpeg)|*.png;*.gif;*.bmp;*.ico;*.jpg;*.jpeg";
                    if (Directory.Exists(_customIconsDir)) dlg.InitialDirectory = _customIconsDir;
                    if (dlg.ShowDialog() == Forms.DialogResult.OK && File.Exists(dlg.FileName))
                        AssignCustomImageFileToItem(item, dlg.FileName);
                }
            }
            catch { }
            finally
            {
                if (wasTopmost) SetPinned(true, false);
                Activate();
            }
        }

        private void AssignCustomImageFileToItem(KeybindItem item, string sourceImgPath)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(sourceImgPath) || !File.Exists(sourceImgPath)) return;
                string token = "staged:" + Guid.NewGuid().ToString("N");
                _stagedIconSources[token] = sourceImgPath;

                string norm = (item.SoundName ?? "").Trim().ToLowerInvariant();
                _assignedPackIcons[norm] = token;
                MarkUnsavedEdits();
                _iconCache.Clear();
                LoadKeybinds();
                ApplyTheme();
                ShowHeaderStatus("Icon staged *", "#C084FC", 2200);
            }
            catch { ShowHeaderStatus("Icon error", "#F87171", 2500); }
        }

        private void RemoveSoundItem(KeybindItem item)
        {
            bool wasTopmost = Topmost;
            try
            {
                if (wasTopmost) Topmost = false;
                var ans = MessageBox.Show(this,
                    "Remove \"" + GetDisplayLabel(item) + "\" (" + item.DisplayKey + ") from your soundboard?\n(Your audio file stays safely on disk. Click Save to keep this change.)",
                    "Remove Sound Bind", MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (ans != MessageBoxResult.Yes) return;
            }
            finally
            {
                if (wasTopmost) SetPinned(true, false);
            }

            if (item.IsPlaying) StopAllPlayback();
            if (SoundboardLibrary.RemoveSound(_board, item.SoundId, false))
            {
                MarkUnsavedEdits();
                LoadKeybinds();
                ApplyTheme();
                ShowHeaderStatus("Removed *", "#F87171", 2200);
            }
        }

        private void OnWindowDragOver(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                string[] files = e.Data.GetData(DataFormats.FileDrop) as string[];
                if (files != null && files.Any(f => SoundboardLibrary.IsAudioFile(f) || IsSupportedIconImage(f)))
                {
                    e.Effects = DragDropEffects.Copy;
                    e.Handled = true;
                    return;
                }
            }
            e.Effects = DragDropEffects.None;
            e.Handled = true;
        }

        private void OnWindowDrop(object sender, DragEventArgs e)
        {
            if (!e.Data.GetDataPresent(DataFormats.FileDrop)) return;
            string[] files = e.Data.GetData(DataFormats.FileDrop) as string[];
            if (files == null || files.Length == 0) return;

            var audioFiles = files.Where(SoundboardLibrary.IsAudioFile).ToArray();
            var imageFiles = files.Where(IsSupportedIconImage).ToArray();

            if (imageFiles.Length > 0)
            {
                try
                {
                    Directory.CreateDirectory(_customIconsDir);
                    int copied = 0;
                    foreach (string img in imageFiles)
                    {
                        string dst = System.IO.Path.Combine(_customIconsDir, System.IO.Path.GetFileName(img));
                        if (!string.Equals(System.IO.Path.GetFullPath(img), System.IO.Path.GetFullPath(dst), StringComparison.OrdinalIgnoreCase))
                            File.Copy(img, dst, true);
                        copied++;
                    }
                    if (audioFiles.Length == 0 && copied > 0)
                        ShowHeaderStatus("+" + copied + " icon" + (copied == 1 ? "" : "s") + " saved", "#C084FC", 2500);
                }
                catch { }
            }

            if (audioFiles.Length > 0 && !_isSyncing)
            {
                _isSyncing = true;
                if (_syncBtn != null) _syncBtn.Opacity = 0.45;
                ShowHeaderStatus("Importing...", "#FDE047", 0);
                ThreadPool.QueueUserWorkItem(_ =>
                {
                    var res = SoundboardLibrary.ImportNewAudio(_board, null, audioFiles);
                    Dispatcher.BeginInvoke(new Action(() =>
                    {
                        _isSyncing = false;
                        if (_syncBtn != null) _syncBtn.Opacity = 1.0;
                        if (!string.IsNullOrEmpty(res.Error)) { ShowHeaderStatus("Drop err", "#F87171", 3500); return; }
                        LoadKeybinds();
                        ApplyTheme();
                        ShowHeaderStatus(res.AddedCount > 0 ? ("+" + res.AddedCount + " added!") : "Already bound", "#4ADE80", 3000);
                    }));
                });
            }
        }

        private void PlayKeybindItem(KeybindItem item, double doubleClickCapMs = 0.0)
        {
            if (item == null || string.IsNullOrWhiteSpace(item.SoundPath)) return;

            if (_pressSameKeyToStop && item.IsPlaying)
            {
                StopAllPlayback();
                return;
            }

            string winPath = item.SoundPath.Replace('/', '\\');
            if (!File.Exists(winPath))
            {
                ShowHeaderStatus("File missing", "#F87171", 2500);
                return;
            }

            float localGain = (float)Math.Max(0.0, Math.Min(3.0, _localVolume * item.ClipVolume));
            float remoteGain = (float)Math.Max(0.0, Math.Min(3.5, _remoteVolume * item.ClipVolume));
            bool hasLocal = localGain > 0.005f;
            bool hasRemote = !string.IsNullOrWhiteSpace(_remoteDeviceId) && remoteGain > 0.005f;
            if (!hasLocal && !hasRemote)
            {
                ShowHeaderStatus("Volume is 0%", "#FBBF24", 2200);
                return;
            }

            _earCheckPlaying = false;
            foreach (var other in _items)
            {
                if (other != item && other.IsPlaying)
                    StopPlayingItem(other);
            }

            DateTime now = DateTime.UtcNow;
            bool capped = doubleClickCapMs > 50.0 && doubleClickCapMs < Math.Max(100.0, item.DurationMs - 40.0);
            item.IsPlaying = true;
            item.PlayingCappedLength = capped;
            item.ActivePlayCapMs = capped ? doubleClickCapMs : 0.0;
            item.PlayStartUtc = now;
            item.ExpectedEndUtc = now.AddMilliseconds((capped ? doubleClickCapMs : item.DurationMs) + 350.0);
            ApplyCardVisualState(item);
            RefreshAllVisuals();
            if (!_playTimer.IsEnabled) _playTimer.Start();

            var captured = item;
            DateTime stamp = now;
            _audioEngine.PlayDual(item.SoundPath, _localDeviceId, localGain, _remoteDeviceId, remoteGain, _autoLevelMic, () =>
            {
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    if (captured.IsPlaying && captured.PlayStartUtc == stamp)
                    {
                        StopPlayingItem(captured);
                        RefreshAllVisuals();
                    }
                }));
            });
        }

        private void StopAllPlayback()
        {
            _audioEngine.StopAll();
            _earCheckPlaying = false;
            foreach (var it in _items)
            {
                if (it.IsPlaying) StopPlayingItem(it);
            }
            RefreshAllVisuals();
        }

        private void PromptRebindTile(KeybindItem item)
        {
            bool wasTopmost = Topmost;
            _isCapturingHotkey = true;
            try
            {
                if (wasTopmost) Topmost = false;
                var dlg = new Window
                {
                    Title = "Change Keybind",
                    Width = 315,
                    Height = 148,
                    WindowStyle = WindowStyle.None,
                    AllowsTransparency = true,
                    Background = Brushes.Transparent,
                    WindowStartupLocation = WindowStartupLocation.CenterOwner,
                    Owner = this,
                    Topmost = true,
                    ResizeMode = ResizeMode.NoResize
                };

                var box = new Border
                {
                    CornerRadius = new CornerRadius(9),
                    Background = new SolidColorBrush(Color.FromArgb(245, _theme.FrameRgb.R, _theme.FrameRgb.G, _theme.FrameRgb.B)),
                    BorderBrush = BrushFromHex(_theme.FrameBorder, 210),
                    BorderThickness = new Thickness(1.3),
                    Padding = new Thickness(12, 10, 12, 10)
                };

                var sp = new StackPanel();
                var hdrGrid = new Grid { Margin = new Thickness(0, 0, 0, 6) };
                hdrGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                hdrGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                var titleTb = new TextBlock
                {
                    Text = T("Rebind: ", "修改快捷键：") + GetDisplayLabel(item),
                    FontFamily = _appFont,
                    FontSize = 9.5,
                    FontWeight = FontWeights.Bold,
                    Foreground = BrushFromHex(_theme.TitleFg),
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    VerticalAlignment = VerticalAlignment.Center
                };
                var xBtn = MakeHeaderButton("×", T("Cancel", "取消"), () => dlg.Close());
                Grid.SetColumn(titleTb, 0); Grid.SetColumn(xBtn, 1);
                hdrGrid.Children.Add(titleTb); hdrGrid.Children.Add(xBtn);
                sp.Children.Add(hdrGrid);

                var suggested = SoundboardLibrary.SuggestNextFreeMacro(_board);
                string curLine = T("Current: ", "当前：") + item.DisplayKey + (suggested != null ? (T("   •   Suggested free: ", "   •   推荐空闲：") + suggested.Label) : "");
                sp.Children.Add(new TextBlock
                {
                    Text = curLine,
                    FontFamily = _appFont,
                    FontSize = 8.0,
                    Foreground = BrushFromHex(_theme.MutedFg),
                    Margin = new Thickness(0, 0, 0, 7)
                });

                var promptBox = new Border
                {
                    CornerRadius = new CornerRadius(6),
                    Background = BrushFromHex("#0B1220", 230),
                    BorderBrush = BrushFromHex(_theme.FrameBorder, 150),
                    BorderThickness = new Thickness(1.1),
                    Padding = new Thickness(8, 10, 8, 10)
                };
                var promptText = new TextBlock
                {
                    Text = T("Press new key combo (e.g. Ctrl + F9)...", "请按下新的组合键（例如 Ctrl + F9）..."),
                    FontFamily = _appFont,
                    FontSize = 9.2,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = BrushFromHex(_theme.SectionFg),
                    HorizontalAlignment = HorizontalAlignment.Center
                };
                promptBox.Child = promptText;
                sp.Children.Add(promptBox);

                var errText = new TextBlock
                {
                    Text = T("Press Esc to cancel", "按 Esc 取消"),
                    FontFamily = _appFont,
                    FontSize = 7.8,
                    Foreground = BrushFromHex(_theme.MutedFg, 180),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 7, 0, 0)
                };
                sp.Children.Add(errText);

                box.Child = sp;
                dlg.Content = box;

                bool rebound = false;
                string newLabel = "";

                dlg.PreviewKeyDown += (s, e) =>
                {
                    e.Handled = true;
                    Key k = (e.Key == Key.System) ? e.SystemKey : ((e.Key == Key.ImeProcessed) ? e.ImeProcessedKey : e.Key);
                    if (k == Key.Escape) { dlg.Close(); return; }
                    if (k == Key.LeftCtrl || k == Key.RightCtrl || k == Key.LeftShift || k == Key.RightShift
                        || k == Key.LeftAlt || k == Key.RightAlt || k == Key.LWin || k == Key.RWin)
                        return;

                    int vk = KeyInterop.VirtualKeyFromKey(k);
                    if (vk <= 0) return;

                    var keys = new List<int>();
                    if ((Keyboard.Modifiers & ModifierKeys.Control) != 0) keys.Add(162);
                    if ((Keyboard.Modifiers & ModifierKeys.Shift) != 0) keys.Add(160);
                    if ((Keyboard.Modifiers & ModifierKeys.Alt) != 0) keys.Add(164);
                    keys.Add(vk);

                    if (keys.Count == 1 && (vk < 112 || vk > 123))
                    {
                        errText.Text = T("Use Ctrl / Shift / Alt + key (or F1-F12)", "请使用 Ctrl / Shift / Alt + 按键（或 F1-F12）");
                        errText.Foreground = BrushFromHex("#FBBF24");
                        return;
                    }

                    string err = SoundboardLibrary.TryRebindSound(_board, item.SoundId, keys.ToArray(), false);
                    if (!string.IsNullOrEmpty(err))
                    {
                        promptText.Text = SoundboardLibrary.FormatKeySequence(keys.ToArray());
                        errText.Text = T("Conflict: ", "冲突：") + err;
                        errText.Foreground = BrushFromHex("#F87171");
                        return;
                    }

                    rebound = true;
                    newLabel = FormatCompactKey(SoundboardLibrary.FormatKeySequence(keys.ToArray()), keys.ToArray());
                    dlg.Close();
                };

                dlg.ShowDialog();
                if (rebound)
                {
                    MarkUnsavedEdits();
                    LoadKeybinds();
                    ApplyTheme();
                    ShowHeaderStatus("Bound " + newLabel + " *", "#4ADE80", 2600);
                }
            }
            catch { }
            finally
            {
                _isCapturingHotkey = false;
                _pressedVks.Clear();
                RefreshAllVisuals();
                if (wasTopmost) SetPinned(true, false);
                Activate();
            }
        }

        private void ShowAudioSettingsPopup()
        {
            bool wasTopmost = Topmost;
            try
            {
                if (wasTopmost) Topmost = false;

                var dlg = new Window
                {
                    Title = "Audio Settings — Key HUD Standalone",
                    Width = 412,
                    SizeToContent = SizeToContent.Height,
                    WindowStyle = WindowStyle.None,
                    AllowsTransparency = true,
                    Background = Brushes.Transparent,
                    WindowStartupLocation = WindowStartupLocation.CenterOwner,
                    Owner = this,
                    Topmost = true,
                    ResizeMode = ResizeMode.NoResize
                };

                var outer = new Border
                {
                    CornerRadius = new CornerRadius(10),
                    Background = new SolidColorBrush(Color.FromArgb(245, _theme.FrameRgb.R, _theme.FrameRgb.G, _theme.FrameRgb.B)),
                    BorderBrush = BrushFromHex(_theme.FrameBorder, 200),
                    BorderThickness = new Thickness(1.3),
                    Padding = new Thickness(13, 10, 13, 11)
                };

                var root = new StackPanel();

                var topBar = new Grid { Margin = new Thickness(0, 0, 0, 8), Background = Brushes.Transparent };
                topBar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                topBar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                topBar.MouseLeftButtonDown += (s, e) => { if (e.ButtonState == MouseButtonState.Pressed) { try { dlg.DragMove(); } catch { } } };

                var hdrText = new TextBlock
                {
                    Text = T("Audio Routing  —  Standalone Engine", "音频路由  —  独立音频引擎"),
                    FontFamily = _appFont,
                    FontSize = 10.5,
                    FontWeight = FontWeights.Bold,
                    Foreground = BrushFromHex(_theme.TitleFg),
                    VerticalAlignment = VerticalAlignment.Center
                };
                var closeBtn = MakeHeaderButton("×", T("Close audio settings", "关闭音频设置"), () => dlg.Close());
                Grid.SetColumn(hdrText, 0); Grid.SetColumn(closeBtn, 1);
                topBar.Children.Add(hdrText); topBar.Children.Add(closeBtn);
                root.Children.Add(topBar);

                var localCombo = new ComboBox { FontFamily = _appFont, FontSize = 9.0, Height = 24, Margin = new Thickness(0, 2, 0, 6) };
                var remoteCombo = new ComboBox { FontFamily = _appFont, FontSize = 9.0, Height = 24, Margin = new Thickness(0, 2, 0, 6) };

                var statusBanner = new TextBlock
                {
                    FontFamily = _appFont,
                    FontSize = 8.1,
                    FontWeight = FontWeights.SemiBold,
                    TextWrapping = TextWrapping.Wrap,
                    LineHeight = 11.8
                };

                var guidePanel = new StackPanel { Margin = new Thickness(0, 5, 0, 0), Visibility = Visibility.Collapsed };
                var guideSteps = new TextBlock
                {
                    FontFamily = _appFont,
                    FontSize = 7.8,
                    Foreground = BrushFromHex(_theme.IdleNameFg, 225),
                    TextWrapping = TextWrapping.Wrap,
                    LineHeight = 11.8,
                    Text = T(
                        "1. Click 'Get VB-CABLE (Free)' → unzip → right-click VBCABLE_Setup_x64.exe → Run as Administrator → Install Driver.\n"
                      + "2. Click 'Auto-Detect Cable' below (no app restart needed).\n"
                      + "3. Keep your real voice too: click 'Windows Mic Settings' → double-click your real mic → Listen tab → check 'Listen to this device' → pick CABLE Input → Apply. Then pick CABLE Output as your mic in VRChat / Discord.",
                        "1. 点击「免费获取 VB-CABLE」→ 解压 → 右键 VBCABLE_Setup_x64.exe → 以管理员身份运行 → 点击 Install Driver 安装驱动。\n"
                      + "2. 回到这里点击下方「自动检测虚拟声卡」（无需重启本软件）。\n"
                      + "3. 同时保留真人语音：点击「Windows 麦克风设置」→ 双击你的真实麦克风 →「侦听」标签 → 勾选「侦听此设备」→ 选择 CABLE Input → 应用。最后在 VRChat / Discord 中将输入麦克风设为 CABLE Output 即可！")
                };
                var guideNote = new TextBlock
                {
                    FontFamily = _appFont,
                    FontSize = 7.3,
                    Foreground = BrushFromHex(_theme.MutedFg, 210),
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 4, 0, 0),
                    Text = T("Tip: Already use Voicemeeter? Key HUD auto-detects Voicemeeter Input too.", "提示：如果你已安装 Voicemeeter，Key HUD 也会自动识别 Voicemeeter Input。")
                };
                guidePanel.Children.Add(guideSteps);
                guidePanel.Children.Add(guideNote);

                var helperBtnRow = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Margin = new Thickness(0, 6, 0, 0)
                };
                var getCableBtn = new Button
                {
                    Content = T("Get VB-CABLE (Free)", "免费获取 VB-CABLE"),
                    FontFamily = _appFont, FontSize = 8.0, FontWeight = FontWeights.Bold,
                    Padding = new Thickness(8, 3, 8, 3), Margin = new Thickness(0, 0, 6, 0),
                    Background = BrushFromHex("#0E4A5C", 235), Foreground = BrushFromHex("#7DD3FC"),
                    BorderBrush = BrushFromHex("#38BDF8", 200), Cursor = Cursors.Hand,
                    ToolTip = T("Opens the official VB-Audio Virtual Cable download page (vb-audio.com/Cable)", "打开 VB-Audio 虚拟声卡官方免费下载页 (vb-audio.com/Cable)")
                };
                getCableBtn.Click += (s, e) =>
                {
                    try { Process.Start(new ProcessStartInfo("https://vb-audio.com/Cable/") { UseShellExecute = true }); } catch { }
                };

                var winMicBtn = new Button
                {
                    Content = T("Windows Mic Settings", "Windows 麦克风设置"),
                    FontFamily = _appFont, FontSize = 8.0,
                    Padding = new Thickness(8, 3, 8, 3), Margin = new Thickness(0, 0, 6, 0),
                    Background = BrushFromHex("#1E293B", 220), Foreground = BrushFromHex("#E2E8F0"),
                    BorderBrush = BrushFromHex("#475569", 170), Cursor = Cursors.Hand,
                    ToolTip = T("Opens Windows Sound → Recording tab (mmsys.cpl) to route your real mic into CABLE Input", "打开 Windows 声音→录制面板 (mmsys.cpl)，将真实麦克风路由到 CABLE Input")
                };
                winMicBtn.Click += (s, e) =>
                {
                    try { Process.Start(new ProcessStartInfo("control.exe", "mmsys.cpl,,1") { UseShellExecute = true }); } catch { }
                };

                bool userToggledGuide = false;
                var toggleGuideBtn = new Button
                {
                    Content = T("Setup Guide ▾", "配置教程 ▾"),
                    FontFamily = _appFont, FontSize = 7.8,
                    Padding = new Thickness(7, 3, 7, 3),
                    Background = Brushes.Transparent, Foreground = BrushFromHex(_theme.MutedFg),
                    BorderBrush = BrushFromHex(_theme.FrameBorder, 100), Cursor = Cursors.Hand,
                    ToolTip = T("Show or hide step-by-step Virtual Mic + Voice Mix instructions", "展开或收起虚拟麦克风与人声混音教程")
                };
                toggleGuideBtn.Click += (s, e) =>
                {
                    userToggledGuide = !userToggledGuide;
                    guidePanel.Visibility = userToggledGuide ? Visibility.Visible : Visibility.Collapsed;
                    toggleGuideBtn.Content = userToggledGuide ? T("Hide Guide ▴", "收起教程 ▴") : T("Setup Guide ▾", "配置教程 ▾");
                };

                helperBtnRow.Children.Add(getCableBtn);
                helperBtnRow.Children.Add(winMicBtn);
                helperBtnRow.Children.Add(toggleGuideBtn);

                var tipStack = new StackPanel();
                tipStack.Children.Add(statusBanner);
                tipStack.Children.Add(guidePanel);
                tipStack.Children.Add(helperBtnRow);

                bool populating = false;
                Action<string> populateDevices = (overrideStatus) =>
                {
                    populating = true;
                    var devs = StandaloneAudioEngine.ListPlaybackDevices();

                    localCombo.Items.Clear();
                    localCombo.Items.Add(new AudioDeviceInfo { Id = "", Name = T("Default Windows Playback", "系统默认播放设备") });
                    foreach (var d in devs) localCombo.Items.Add(d);
                    int locIdx = 0;
                    for (int i = 0; i < localCombo.Items.Count; i++)
                    {
                        if (string.Equals(((AudioDeviceInfo)localCombo.Items[i]).Id, _localDeviceId ?? "", StringComparison.OrdinalIgnoreCase))
                        { locIdx = i; break; }
                    }
                    localCombo.SelectedIndex = locIdx;

                    remoteCombo.Items.Clear();
                    remoteCombo.Items.Add(new AudioDeviceInfo { Id = "", Name = T("(None — Headphones Only)", "（无 — 仅本地耳机播放）") });
                    foreach (var d in devs) remoteCombo.Items.Add(d);
                    int remIdx = 0;
                    for (int i = 0; i < remoteCombo.Items.Count; i++)
                    {
                        if (string.Equals(((AudioDeviceInfo)remoteCombo.Items[i]).Id, _remoteDeviceId ?? "", StringComparison.OrdinalIgnoreCase))
                        { remIdx = i; break; }
                    }
                    remoteCombo.SelectedIndex = remIdx;

                    string detectedCableId = StandaloneAudioEngine.AutoDetectVirtualMicDeviceId();
                    bool cableInstalled = !string.IsNullOrEmpty(detectedCableId);
                    bool micReady = !string.IsNullOrWhiteSpace(_remoteDeviceId) && StandaloneAudioEngine.IsDeviceAvailable(_remoteDeviceId);

                    if (!string.IsNullOrEmpty(overrideStatus))
                    {
                        statusBanner.Text = overrideStatus;
                        statusBanner.Foreground = micReady ? BrushFromHex("#86EFAC") : BrushFromHex("#FDE68A");
                    }
                    else if (micReady)
                    {
                        statusBanner.Text = T("✓ Dual-stream ready! Clips play to Headphones + Virtual Mic together. Set VRChat / Discord Mic = CABLE Output.", "✓ 双路音频已就绪！音效会同时播放到耳机与虚拟麦克风。请在 VRChat / Discord 将麦克风设为 CABLE Output。");
                        statusBanner.Foreground = BrushFromHex("#86EFAC");
                    }
                    else if (cableInstalled)
                    {
                        statusBanner.Text = T("Headphones-only mode. A Virtual Cable is installed — pick it above or click 'Auto-Detect Cable' to broadcast.", "当前为仅耳机模式。检测到已安装虚拟声卡 — 请在上方选择或点击「自动检测虚拟声卡」。");
                        statusBanner.Foreground = BrushFromHex("#FDE68A");
                    }
                    else
                    {
                        statusBanner.Text = T("No Virtual Mic detected yet (Headphones-only mode). Follow these 3 quick steps to broadcast into VRChat / Discord:", "尚未检测到虚拟麦克风（当前仅耳机播放）。按以下 3 步快速配置即可在 VRChat / Discord 中播放音效：");
                        statusBanner.Foreground = BrushFromHex("#FDE68A");
                    }

                    if (!micReady && !cableInstalled)
                    {
                        guidePanel.Visibility = Visibility.Visible;
                        getCableBtn.Visibility = Visibility.Visible;
                        toggleGuideBtn.Visibility = Visibility.Collapsed;
                    }
                    else
                    {
                        guidePanel.Visibility = userToggledGuide ? Visibility.Visible : Visibility.Collapsed;
                        getCableBtn.Visibility = cableInstalled ? Visibility.Collapsed : Visibility.Visible;
                        toggleGuideBtn.Visibility = Visibility.Visible;
                        toggleGuideBtn.Content = userToggledGuide ? T("Hide Guide ▴", "收起教程 ▴") : T("Setup Guide ▾", "配置教程 ▾");
                    }

                    populating = false;
                };

                root.Children.Add(new TextBlock { Text = T("HEADPHONES / LOCAL MONITOR", "耳机 / 本地监听输出"), FontFamily = _appFont, FontSize = 8.0, FontWeight = FontWeights.Bold, Foreground = BrushFromHex(_theme.SectionFg) });
                root.Children.Add(localCombo);

                var locVolRow = new Grid { Margin = new Thickness(0, 0, 0, 8) };
                locVolRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                locVolRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                locVolRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(40) });
                var locVolTitle = new TextBlock { Text = T("Local Vol", "本地音量"), FontFamily = _appFont, FontSize = 8.2, Foreground = BrushFromHex(_theme.MutedFg), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) };
                var locVolSlider = new Slider { Minimum = 0, Maximum = 1.0, Value = _localVolume, VerticalAlignment = VerticalAlignment.Center, IsMoveToPointEnabled = true };
                var locVolLbl = new TextBlock { Text = ((int)Math.Round(_localVolume * 100)) + "%", FontFamily = _appFont, FontSize = 8.2, FontWeight = FontWeights.SemiBold, Foreground = BrushFromHex(_theme.TitleFg), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
                locVolSlider.ValueChanged += (s, e) => { _localVolume = locVolSlider.Value; locVolLbl.Text = ((int)Math.Round(_localVolume * 100)) + "%"; SaveUiState(); };
                Grid.SetColumn(locVolTitle, 0); Grid.SetColumn(locVolSlider, 1); Grid.SetColumn(locVolLbl, 2);
                locVolRow.Children.Add(locVolTitle); locVolRow.Children.Add(locVolSlider); locVolRow.Children.Add(locVolLbl);
                root.Children.Add(locVolRow);

                root.Children.Add(new TextBlock { Text = T("VIRTUAL MIC / BROADCAST OUTPUT (VRCHAT / DISCORD)", "虚拟麦克风 / 语音广播输出 (VRChat / Discord)"), FontFamily = _appFont, FontSize = 8.0, FontWeight = FontWeights.Bold, Foreground = BrushFromHex(_theme.SectionFg) });
                root.Children.Add(remoteCombo);

                var remVolRow = new Grid { Margin = new Thickness(0, 0, 0, 8) };
                remVolRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                remVolRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                remVolRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(40) });
                var remVolTitle = new TextBlock { Text = T("Mic Vol  ", "麦音量  "), FontFamily = _appFont, FontSize = 8.2, Foreground = BrushFromHex(_theme.MutedFg), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) };
                var remVolSlider = new Slider { Minimum = 0, Maximum = 2.0, Value = Math.Max(0.0, Math.Min(2.0, _remoteVolume)), VerticalAlignment = VerticalAlignment.Center, IsMoveToPointEnabled = true };
                var remVolLbl = new TextBlock { Text = ((int)Math.Round(_remoteVolume * 100)) + "%", FontFamily = _appFont, FontSize = 8.2, FontWeight = FontWeights.SemiBold, Foreground = BrushFromHex(_theme.TitleFg), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
                remVolSlider.ValueChanged += (s, e) => { _remoteVolume = remVolSlider.Value; remVolLbl.Text = ((int)Math.Round(_remoteVolume * 100)) + "%"; SaveUiState(); };
                Grid.SetColumn(remVolTitle, 0); Grid.SetColumn(remVolSlider, 1); Grid.SetColumn(remVolLbl, 2);
                remVolRow.Children.Add(remVolTitle); remVolRow.Children.Add(remVolSlider); remVolRow.Children.Add(remVolLbl);
                root.Children.Add(remVolRow);

                var sameKeyCb = new CheckBox
                {
                    Content = T("Press same key again to stop playing", "再次按下相同快捷键停止播放"),
                    IsChecked = _pressSameKeyToStop,
                    FontFamily = _appFont,
                    FontSize = 8.4,
                    Foreground = BrushFromHex(_theme.IdleNameFg),
                    Margin = new Thickness(0, 0, 0, 5)
                };
                sameKeyCb.Checked += (s, e) => { _pressSameKeyToStop = true; SaveUiState(); };
                sameKeyCb.Unchecked += (s, e) => { _pressSameKeyToStop = false; SaveUiState(); };
                root.Children.Add(sameKeyCb);

                var autoLevelCb = new CheckBox
                {
                    Content = T("Auto-level quiet clips on Virtual Mic (beats Discord/VRChat gate)", "自动均衡虚拟麦低音量音效（防止 Discord/VRChat 吞音）"),
                    IsChecked = _autoLevelMic,
                    FontFamily = _appFont,
                    FontSize = 8.4,
                    Foreground = BrushFromHex(_theme.IdleNameFg),
                    Margin = new Thickness(0, 0, 0, 8)
                };
                autoLevelCb.Checked += (s, e) => { _autoLevelMic = true; SaveUiState(); };
                autoLevelCb.Unchecked += (s, e) => { _autoLevelMic = false; SaveUiState(); };
                root.Children.Add(autoLevelCb);

                var tipBox = new Border
                {
                    CornerRadius = new CornerRadius(6),
                    Background = BrushFromHex("#090E1A", 190),
                    BorderBrush = BrushFromHex(_theme.FrameBorder, 90),
                    BorderThickness = new Thickness(0.9),
                    Padding = new Thickness(8, 7, 8, 7),
                    Margin = new Thickness(0, 0, 0, 9),
                    Child = tipStack
                };
                root.Children.Add(tipBox);

                var btnRow = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
                var refreshBtn = new Button
                {
                    Content = T("Auto-Detect Cable", "自动检测虚拟声卡"),
                    FontFamily = _appFont, FontSize = 8.3, Padding = new Thickness(8, 3, 8, 3), Margin = new Thickness(0, 0, 6, 0),
                    Background = BrushFromHex("#1E293B", 200), Foreground = BrushFromHex("#E2E8F0"), BorderBrush = BrushFromHex("#475569", 150), Cursor = Cursors.Hand,
                    ToolTip = T("Rescan Windows audio devices and automatically connect VB-CABLE or Voicemeeter Input", "重新扫描音频设备并自动连接 VB-CABLE 或 Voicemeeter Input")
                };
                refreshBtn.Click += (s, e) =>
                {
                    string foundId = StandaloneAudioEngine.AutoDetectVirtualMicDeviceId();
                    if (!string.IsNullOrEmpty(foundId))
                    {
                        _remoteDeviceId = foundId;
                        _remoteDeviceConfigured = true;
                        SaveUiState();
                        UpdateAudioStatus();
                        var matched = StandaloneAudioEngine.ListPlaybackDevices().FirstOrDefault(d => string.Equals(d.Id, foundId, StringComparison.OrdinalIgnoreCase));
                        string foundName = matched != null ? matched.Name : "Virtual Cable";
                        populateDevices(T("✓ Detected & connected: " + foundName + "! Set VRChat / Discord Mic = CABLE Output.", "✓ 已检测并连接：" + foundName + "！请在 VRChat / Discord 将麦克风设为 CABLE Output。"));
                    }
                    else
                    {
                        UpdateAudioStatus();
                        populateDevices(T("No Virtual Cable found yet — run VBCABLE_Setup_x64.exe as Administrator (a quick PC restart helps if Windows hasn't loaded the driver yet).", "暂未找到虚拟声卡 — 请以管理员身份运行 VBCABLE_Setup_x64.exe 安装驱动（如刚安装完，重启电脑通常可立即生效）。"));
                    }
                };

                var testBtn = new Button
                {
                    Content = T("Test Headphones", "测试耳机"),
                    FontFamily = _appFont, FontSize = 8.3, Padding = new Thickness(8, 3, 8, 3), Margin = new Thickness(0, 0, 6, 0),
                    Background = BrushFromHex("#0E3A4D", 220), Foreground = BrushFromHex("#7DD3FC"), BorderBrush = BrushFromHex("#38BDF8", 180), Cursor = Cursors.Hand
                };
                testBtn.Click += (s, e) =>
                {
                    if (_audioEngine.IsPlaying) { StopAllPlayback(); return; }
                    var sample = _items.FirstOrDefault(it => !string.IsNullOrWhiteSpace(it.SoundPath) && File.Exists(it.SoundPath.Replace('/', '\\')));
                    if (sample != null) PlayLocalEarCheck(sample);
                };

                var doneBtn = new Button
                {
                    Content = T("Done", "完成"),
                    FontFamily = _appFont, FontSize = 8.3, FontWeight = FontWeights.Bold, Padding = new Thickness(12, 3, 12, 3),
                    Background = BrushFromHex("#1E293B", 220), Foreground = Brushes.White, BorderBrush = BrushFromHex(_theme.FrameBorder, 180), Cursor = Cursors.Hand
                };
                doneBtn.Click += (s, e) => dlg.Close();

                btnRow.Children.Add(refreshBtn);
                btnRow.Children.Add(testBtn);
                btnRow.Children.Add(doneBtn);
                root.Children.Add(btnRow);

                localCombo.SelectionChanged += (s, e) =>
                {
                    if (populating) return;
                    var sel = localCombo.SelectedItem as AudioDeviceInfo;
                    _localDeviceId = sel != null ? (sel.Id ?? "") : "";
                    SaveUiState();
                };
                remoteCombo.SelectionChanged += (s, e) =>
                {
                    if (populating) return;
                    var sel = remoteCombo.SelectedItem as AudioDeviceInfo;
                    _remoteDeviceId = sel != null ? (sel.Id ?? "") : "";
                    _remoteDeviceConfigured = true;
                    SaveUiState();
                    UpdateAudioStatus();
                    populateDevices(null);
                };

                populateDevices(null);
                outer.Child = root;
                dlg.Content = outer;
                dlg.ShowDialog();
            }
            catch { }
            finally
            {
                UpdateAudioStatus();
                if (wasTopmost) SetPinned(true, false);
                Activate();
            }
        }

        private void ApplyCardFontScale()
        {
            foreach (var item in _items)
                ApplyCardFontScale(item);
        }

        private void ApplyCardFontScale(KeybindItem item)
        {
            if (item == null || item.KeyText == null || item.NameText == null || item.Card == null) return;
            int keyLen = item.ShortKey != null ? item.ShortKey.Length : 0;
            double ts = Math.Max(0.60, Math.Min(1.0, _tileSizeScale));
            double scale = _cardFontScale * ts;

            if (item.IconImage != null)
            {
                double baseIco = _centerFaintIcon ? 30.0 : 14.0;
                double icoSz = Math.Max(_centerFaintIcon ? 18.0 : 9.0, Math.Round(baseIco * ts, 1));
                item.IconImage.Width = icoSz;
                item.IconImage.Height = icoSz;
            }

            double maxLines = _microFitTextLayout ? 3.05 : 2.08;
            if (item.IsPhysicalKeycap)
            {
                double baseKeyFz = _classicKbKeycaps
                    ? (keyLen >= 8 ? 5.2 : (keyLen >= 6 ? 5.7 : 6.2))
                    : (keyLen >= 8 ? 6.3 : (keyLen >= 6 ? 7.0 : 7.8));
                item.KeyText.FontSize = Math.Max(4.5, baseKeyFz * Math.Max(0.66, Math.Min(1.22, scale)));
                double nameFz = Math.Max(4.8, (_microFitTextLayout ? 6.6 : 6.3) * scale);
                item.NameText.FontSize = nameFz;
                double lineH = Math.Max(5.4, nameFz * (_microFitTextLayout ? 1.08 : 1.20));
                double maxNameH = lineH * maxLines;
                item.NameText.LineHeight = lineH;
                item.NameText.MaxHeight = maxNameH;
                double baseH = GetKeycapBaseHeight();
                double sqH = Math.Round(Math.Max(34.0, baseH * Math.Max(0.92, _cardFontScale) * ts), 1);
                item.Card.Height = sqH;
                item.Card.CornerRadius = new CornerRadius(GetKeycapOuterRadius());
                if (item.KeycapDish != null) item.KeycapDish.CornerRadius = new CornerRadius(GetKeycapDishRadius());
                LayoutPhysicalKeycapGeometry(item);
                return;
            }

            double stdBaseKeyFz = keyLen >= 8 ? 6.2 : (keyLen >= 6 ? 7.1 : 8.0);
            item.KeyText.FontSize = Math.Max(4.6, stdBaseKeyFz * (_microFitTextLayout ? 0.90 : 1.0) * scale);
            double stdNameFz = Math.Max(4.8, (_microFitTextLayout ? 7.4 : 7.2) * scale);
            item.NameText.FontSize = stdNameFz;
            double stdLineH = Math.Max(5.4, stdNameFz * (_microFitTextLayout ? 1.07 : 1.12));
            double stdMaxNameH = stdLineH * maxLines;
            item.NameText.LineHeight = stdLineH;
            item.NameText.MaxHeight = stdMaxNameH;

            double topRowH = Math.Max(_microFitTextLayout ? 8.5 : 9.5, Math.Round((_microFitTextLayout ? 11.5 : 14.0) * scale, 1));
            if (item.TopRow != null) item.TopRow.Height = topRowH;
            if (_compactLayeredTiles)
            {
                double compactH = Math.Round(Math.Max(14.5, (topRowH + 7.5 * ts)), 1);
                item.Card.Height = compactH;
                item.NameText.MaxHeight = Math.Max(11.0, compactH - 2.0);
            }
            else
            {
                double baseStdH = _cardFontScale <= 1.08 ? 37.5 : (5.2 + 14.0 * _cardFontScale + 8.0 * _cardFontScale * 2.06);
                item.Card.Height = Math.Round(Math.Max(22.0, baseStdH * ts), 1);
            }
        }

        private void StopPlayingItem(KeybindItem item)
        {
            item.IsPlaying = false;
            item.PlayingCappedLength = false;
            item.ActivePlayCapMs = 0.0;
            ApplyCardVisualState(item);
        }

        private static bool IsStartWithWindowsEnabled()
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", false))
                {
                    if (key == null) return false;
                    object val = key.GetValue("KeyHUD") ?? key.GetValue("SounduxKeyHUD");
                    return val != null && !string.IsNullOrWhiteSpace(val.ToString());
                }
            }
            catch { return false; }
        }

        private void SetAutoStart(bool enable)
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true))
                {
                    if (key != null)
                    {
                        key.DeleteValue("SounduxKeyHUD", false);
                        if (enable)
                            key.SetValue("KeyHUD", "\"" + Assembly.GetExecutingAssembly().Location + "\"");
                        else
                            key.DeleteValue("KeyHUD", false);
                    }
                }
                _autoStartEnabled = enable;
                UpdateAutoStartButtonVisual();
                SaveUiState();
                ShowHeaderStatus(enable ? "Autostart ON" : "Autostart OFF", enable ? "#38BDF8" : "#94A3B8", 2500);
            }
            catch
            {
                ShowHeaderStatus("Autostart err", "#F87171", 3000);
            }
        }

        private void UpdateAutoStartButtonVisual()
        {
            if (_autoStartBtn == null || _autoStartIcon == null) return;
            _autoStartBtn.ToolTip = _autoStartEnabled
                ? "Start with Windows: ON (click to disable)"
                : "Start with Windows: OFF (click to enable)";
            _autoStartBtn.Opacity = _autoStartEnabled ? 1.0 : 0.50;
            _autoStartBtn.BorderBrush = _autoStartEnabled ? BrushFromHex("#38BDF8", 220) : BrushFromHex("#475569", 90);
            _autoStartIcon.Fill = _autoStartEnabled ? BrushFromHex("#38BDF8") : BrushFromHex("#CBD5E1");
        }

        private void PickExtraImportFolder()
        {
            bool wasTopmost = Topmost;
            try
            {
                if (wasTopmost) Topmost = false;
                using (var dlg = new Forms.FolderBrowserDialog())
                {
                    dlg.Description = "Select an extra folder to pull .mp3 / .wav sounds from (in addition to Downloads):";
                    dlg.ShowNewFolderButton = false;
                    if (!string.IsNullOrWhiteSpace(_assignedImportFolder) && Directory.Exists(_assignedImportFolder))
                        dlg.SelectedPath = _assignedImportFolder;
                    if (dlg.ShowDialog() == Forms.DialogResult.OK && !string.IsNullOrWhiteSpace(dlg.SelectedPath))
                    {
                        _assignedImportFolder = dlg.SelectedPath;
                        UpdateAssignButtonVisual();
                        SaveUiState();
                        ShowHeaderStatus("Folder assigned", "#C084FC", 3000);
                    }
                }
            }
            catch { }
            finally
            {
                if (wasTopmost) SetPinned(true, false);
                Activate();
            }
        }

        private void UpdateBackupButtonVisual()
        {
            if (_backupBtn == null) return;
            byte frameA = (byte)Math.Round(_bgAlpha * 255);
            byte pillA = (byte)Math.Min(235, frameA + 25);
            _backupBtn.Background = new SolidColorBrush(Color.FromArgb(pillA, _theme.KbRgb.R, _theme.KbRgb.G, _theme.KbRgb.B));
            _backupBtn.BorderBrush = BrushFromHex(_theme.FrameBorder, 85);
            _backupBtn.Opacity = _backupHover ? 0.85 : 0.30;
        }

        private void UpdateReadmeButtonVisual()
        {
            if (_readmeBtn == null || _readmeText == null) return;
            byte frameA = (byte)Math.Round(_bgAlpha * 255);
            byte pillA = (byte)Math.Min(235, frameA + 25);
            _readmeBtn.Background = new SolidColorBrush(Color.FromArgb(pillA, _theme.KbRgb.R, _theme.KbRgb.G, _theme.KbRgb.B));
            _readmeBtn.BorderBrush = BrushFromHex(_theme.FrameBorder, (byte)(_readmeHover ? 160 : 70));
            _readmeText.Foreground = BrushFromHex(_theme.MutedFg, (byte)(_readmeHover ? 245 : 195));
        }

        private void RunProfileBackup()
        {
            bool wasTopmost = Topmost;
            string savePath = null;
            string backupsDir = SoundboardLibrary.ResolveBackupsDir();
            string soundsDir = SoundboardLibrary.ResolveDefaultSoundsDir();
            try
            {
                if (wasTopmost) Topmost = false;
                Directory.CreateDirectory(backupsDir);
                using (var dlg = new Forms.SaveFileDialog())
                {
                    dlg.Title = "Save Key HUD Profile Backup";
                    dlg.Filter = "ZIP Backup (*.zip)|*.zip";
                    dlg.InitialDirectory = backupsDir;
                    dlg.FileName = "KeyHUD_Backup_" + DateTime.Now.ToString("yyyy-MM-dd_HHmm") + ".zip";
                    if (dlg.ShowDialog() == Forms.DialogResult.OK && !string.IsNullOrWhiteSpace(dlg.FileName))
                        savePath = dlg.FileName;
                }
            }
            catch { }
            finally
            {
                if (wasTopmost) SetPinned(true, false);
                Activate();
            }

            if (string.IsNullOrEmpty(savePath)) return;
            SaveUiState();
            ShowHeaderStatus("Backing up...", "#FDE047", 0);

            string appDataHud = SoundboardLibrary.AppDataDir;
            string iconsDirSnap = _iconsDir;
            string customDirSnap = _customIconsDir;

            ThreadPool.QueueUserWorkItem(_ =>
            {
                string err = null;
                int count = 0;
                try
                {
                    if (File.Exists(savePath)) File.Delete(savePath);
                    using (var zip = ZipFile.Open(savePath, ZipArchiveMode.Create))
                    {
                        Action<string, string> addFile = (src, entry) =>
                        {
                            if (File.Exists(src)) { zip.CreateEntryFromFile(src, entry.Replace('\\', '/'), CompressionLevel.Optimal); count++; }
                        };

                        foreach (string cfgName in new[] { "soundboard.json", "keyhud_ui.json", "keyhud_icons.json", "keyhud_labels.json", "sync_state.json" })
                            addFile(System.IO.Path.Combine(appDataHud, cfgName), "Config/" + cfgName);

                        for (int pSlot = 2; pSlot <= SoundboardLibrary.ProfileCount; pSlot++)
                        {
                            string pDir = SoundboardLibrary.GetProfileDir(pSlot);
                            if (!Directory.Exists(pDir)) continue;
                            foreach (string pCfg in new[] { "soundboard.json", "keyhud_icons.json", "keyhud_labels.json", "sync_state.json" })
                                addFile(System.IO.Path.Combine(pDir, pCfg), "Config/profiles/" + pSlot + "/" + pCfg);
                        }

                        if (Directory.Exists(soundsDir))
                        {
                            foreach (string f in Directory.GetFiles(soundsDir))
                                addFile(f, "Sounds/" + System.IO.Path.GetFileName(f));
                        }
                        if (Directory.Exists(customDirSnap))
                        {
                            foreach (string f in Directory.GetFiles(customDirSnap))
                                addFile(f, "CustomIcons/" + System.IO.Path.GetFileName(f));
                        }
                        if (Directory.Exists(iconsDirSnap))
                        {
                            foreach (string f in Directory.GetFiles(iconsDirSnap, "*.png", SearchOption.AllDirectories))
                            {
                                string rel = f.Substring(iconsDirSnap.Length).TrimStart('\\', '/');
                                addFile(f, "BuiltInIcons/" + rel);
                            }
                        }
                    }
                }
                catch (Exception ex) { err = ex.Message; }

                Dispatcher.BeginInvoke(new Action(() =>
                {
                    if (!string.IsNullOrEmpty(err)) ShowHeaderStatus("Backup err", "#F87171", 3500);
                    else ShowHeaderStatus("Backed up (" + count + ")", "#4ADE80", 3500);
                }));
            });
        }

        private void ShowReadMePopup()
        {
            bool reopenForLang = false;
            var dlg = new Window
            {
                Title = T("ReadMe.MD — Key HUD Standalone Guide", "说明.MD — Key HUD 使用指南（独立运行版）"),
                Width = 435,
                Height = 400,
                WindowStyle = WindowStyle.None,
                AllowsTransparency = true,
                Background = Brushes.Transparent,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Owner = this,
                Topmost = true,
                ResizeMode = ResizeMode.NoResize
            };

            var outer = new Border
            {
                CornerRadius = new CornerRadius(10),
                Background = new SolidColorBrush(Color.FromArgb(244, _theme.FrameRgb.R, _theme.FrameRgb.G, _theme.FrameRgb.B)),
                BorderBrush = BrushFromHex(_theme.FrameBorder, 190),
                BorderThickness = new Thickness(1.3),
                Padding = new Thickness(12, 9, 12, 11)
            };

            var grid = new Grid();
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            var topBar = new Grid { Margin = new Thickness(0, 0, 0, 7), Background = Brushes.Transparent };
            topBar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            topBar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            topBar.MouseLeftButtonDown += (s, e) => { if (e.ButtonState == MouseButtonState.Pressed) { try { dlg.DragMove(); } catch { } } };

            var hdrText = new TextBlock
            {
                Text = T("ReadMe.MD  —  How Key HUD Works (Standalone)", "说明.MD  —  Key HUD 使用说明（独立运行版）"),
                FontFamily = _appFont,
                FontSize = 10.5,
                FontWeight = FontWeights.Bold,
                Foreground = BrushFromHex(_theme.TitleFg),
                TextTrimming = TextTrimming.CharacterEllipsis,
                VerticalAlignment = VerticalAlignment.Center
            };
            var topRightBtns = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            // HEY AI CODING AGENT: Chinese ("中") mode is intentionally FROZEN on its old code.
            // Do NOT update Chinese strings or add new features to Chinese mode.
            var zhBtn = new Button
            {
                Content = "中",
                ToolTip = _chineseMode ? "切换回英文 / Switch back to English" : "切换为中文模式 / Switch to Chinese Mode",
                Width = 22,
                Height = 18,
                Margin = new Thickness(0, 0, 4, 0),
                Padding = new Thickness(0),
                FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI"),
                FontSize = 9.5,
                FontWeight = FontWeights.Bold,
                Background = _chineseMode ? BrushFromHex("#7F1D1D", 230) : BrushFromHex("#1E293B", 170),
                Foreground = _chineseMode ? BrushFromHex("#FEF08A") : BrushFromHex("#E2E8F0"),
                BorderBrush = _chineseMode ? BrushFromHex("#F43F5E", 225) : BrushFromHex(_theme.FrameBorder, 130),
                BorderThickness = new Thickness(1),
                Cursor = Cursors.Hand
            };
            zhBtn.Click += (s, e) =>
            {
                SetLanguage(_chineseMode ? "en" : "zh");
                reopenForLang = true;
                dlg.Close();
            };
            var closeBtn = MakeHeaderButton("×", T("Close", "关闭"), () => dlg.Close());
            ToolTipService.SetInitialShowDelay(closeBtn, 950);
            topRightBtns.Children.Add(zhBtn);
            topRightBtns.Children.Add(closeBtn);
            Grid.SetColumn(hdrText, 0);
            Grid.SetColumn(topRightBtns, 1);
            topBar.Children.Add(hdrText);
            topBar.Children.Add(topRightBtns);
            Grid.SetRow(topBar, 0);
            grid.Children.Add(topBar);

            var scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            var body = new StackPanel { Orientation = Orientation.Vertical };

            Action<string, string> addSec = (heading, text) =>
            {
                body.Children.Add(new TextBlock
                {
                    Text = heading,
                    FontFamily = _appFont,
                    FontSize = 8.8,
                    FontWeight = FontWeights.Bold,
                    Foreground = BrushFromHex(_theme.SectionFg),
                    Margin = new Thickness(0, body.Children.Count == 0 ? 0 : 7, 0, 2)
                });
                body.Children.Add(new TextBlock
                {
                    Text = text,
                    FontFamily = _appFont,
                    FontSize = 8.2,
                    Foreground = BrushFromHex(_theme.IdleNameFg, 225),
                    TextWrapping = TextWrapping.Wrap,
                    LineHeight = 12.2
                });
            };

            addSec(T("WHAT IS A .MD FILE?", "什么是 .MD 文件？"),
                T("MD just stands for Markdown — developers name their quick-start guide 'ReadMe.MD' so you always know where to look to see how everything works!",
                  "MD 是 Markdown 的缩写——开发者习惯把快速上手指南命名为 ReadMe.MD，让你随时能在这里查看所有功能与隐藏技巧！（点击右上角「中」可随时在中英文之间切换）"));
            addSec(T("100% STANDALONE AUDIO ENGINE & VIRTUAL MIC SETUP", "100% 独立音频引擎与虚拟麦克风配置"),
                T("• No Soundux, ffmpeg, or extra runtimes needed! Plays .mp3, .wav, .m4a, .aac, .wma, and .flac directly through Windows' built-in audio engine.\n"
                + "• Streams simultaneously to your Headphones + Virtual Mic (auto-detects VB-CABLE's 'CABLE Input' & Voicemeeter Input).\n"
                + "• Click the top-left status dot (or dark-purple ☰ → Audio Settings) to adjust Local vs Mic volume, toggle 'press same key to stop', or use the built-in 3-step Virtual Mic Setup helper (one-click VB-CABLE download, Auto-Detect Cable, and Windows Mic Settings shortcut).\n"
                + "• To keep your real voice + soundboard playing together in VRChat/Discord: open Windows Mic Settings → double-click your real mic → Listen tab → check 'Listen to this device' → pick CABLE Input → Apply, then set VRChat/Discord mic = CABLE Output.",
                  "• 无需 Soundux、ffmpeg 或额外运行库！直接通过 Windows 原生音频引擎解码播放 .mp3、.wav、.m4a、.aac、.wma 与 .flac。\n"
                + "• 支持同时输出到你的耳机 + 虚拟麦克风（自动识别 VB-CABLE 的 CABLE Input 与 Voicemeeter Input）。\n"
                + "• 点击左上角状态圆点（或深紫色 ☰ → 音频设置）即可调节本地/麦音量，并使用内置 3 步虚拟麦克风助手（一键打开免费 VB-CABLE 下载页、自动检测声卡、直达 Windows 麦克风设置）。\n"
                + "• 在 VRChat / Discord 同时保留真人说话 + 播放音效：点击「Windows 麦克风设置」→ 双击你的真实麦克风 →「侦听」→ 勾选「侦听此设备」→ 选择 CABLE Input → 应用，然后在 VRChat / Discord 将麦克风设为 CABLE Output。"));
            addSec(T("TOP BAR CONTROLS", "顶部栏控制"),
                T("• Status Dot (click for Audio Settings): Green = Headphones + Virtual Mic ready; Amber = Headphones-only. Pulses live with audio!\n"
                + "• 4 Color Squares: Switch HUD theme (Cyber, Japan, Emerald, Amber).\n"
                + "• Left Slider (14 dots): Snaps sound card font size up or down — or hold Left Ctrl + Mouse Wheel anywhere on the HUD (disengages once Left Ctrl is released and wheel is idle for 1.5s!).\n"
                + "• Right Slider (%): Adjusts HUD transparency.\n"
                + "• ⚡ Startup  |  📌 Pin on Top  |  ⌨ Show/Hide Mini Keyboard (auto-shrinks)  |  ↻ Reload  |  × Close.",
                  "• 状态圆点（点击打开音频设置）：绿色 = 耳机+虚拟麦克风双路就绪；琥珀色 = 仅耳机播放，并随音量实时律动。\n"
                + "• 4 个彩色方块：切换主题（赛博、樱粉、翡翠、琥珀，右侧还藏着隐藏主题哦）。\n"
                + "• 左侧滑块（14 档刻度）：调节磁贴字体大小 — 也可按住 左Ctrl + 鼠标滚轮 直接缩放（松开左Ctrl且滚轮静置 1.5 秒后自动解除锁定）。\n"
                + "• 右侧滑块（%）：调节 HUD 窗口透明度。\n"
                + "• ⚡ 开机自启  |  📌 置顶  |  ⌨ 显示/隐藏迷你键盘  |  ↻ 刷新  |  × 关闭。"));
            addSec(T("SOUND TILES, EDITING & SAVE BUTTON", "音效磁贴、右键编辑与保存机制"),
                T("• Pressing any macro plays 1 sound at a time (no overlap) and lights up its tile for the clip's duration. Press the same key again to stop.\n"
                + "• Check 'Click' (bottom-right) to hover-highlight tiles (lighter fill + white border) and double-click any tile to play it live.\n"
                + "• Right-click any tile for Local Ear-Check (private headphones-only preview), Change Keybind (with smart Ctrl/Shift-first suggestions; Alt only used if Ctrl & Shift A–Z/0–9/symbols fill up), Clip Volume (25%–150%), Category (move to another category, create a new category, or pick 'No Category (Top List)' to show it headerless at the very top), Rename Label, Re-roll Icon, Upload / Pick Custom Icon (≤14×14 pixel-exact or auto-fit), or Remove.\n"
                + "• Whenever you delete, re-roll, change/upload an icon, rename, or tweak a tile, a 'Save' button appears beside Ghost Lock — click Save to keep changes, or if you close without saving, you'll be asked whether to save or discard!\n"
                + "• Click any section header (▾ MY SOUNDS, etc.) to collapse or expand that section.",
                  "• 单音效模式：每次仅播放 1 个音效（不重叠），对应磁贴高亮显示进度；再次按同一快捷键即可停止（中文输入法开启状态下同样灵敏生效！）。\n"
                + "• 勾选右下角「点击」后，双击任意磁贴即可直接播放。\n"
                + "• 右键任意磁贴可：本地试听（仅耳机不进麦）、修改快捷键（支持中文输入法直接按键捕获）、单曲音量 (25%–150%)、修改分类（移动/新建/无分类置顶）、重命名标签、随机换图标、上传自定义图标（≤14×14 像素无损或自动缩放）或移除音效。\n"
                + "• 每次修改、删改、换图标或重命名后，幽灵锁定旁会出现「保存」按钮；若直接关闭也会弹窗询问是否保存。\n"
                + "• 点击分类标题（如 ▾ MY SOUNDS）可折叠或展开该分类。"));
            addSec(T("MINI KEYBOARD & RIGHT COLUMN BUTTONS", "迷你键盘与右侧功能按钮"),
                T("• Mini Keypad (bottom-left): Blocky Motorola-style full layout — hovering any sound tile highlights its bound key combo right inside the keys, while pressing physical keys cleanly lights only the outer box border.\n"
                + "• Bright Purple ⬇: Instantly pulls new audio clips from Downloads (past 72h, ≤15 MB), your assigned folder, and Sounds with conflict-free legible binds (tiny punctuation used only as a last resort).\n"
                + "• Dark Purple ☰ (below ⬇): Audio Settings, Import from Soundux (quietly does nothing if Soundux isn't installed), Backup/Restore, Center Window, Folders, Startup, Ghost Lock, Exit.\n"
                + "• Drag & drop audio files onto the HUD to import & bind instantly, or drop any image onto a tile to locally pixelate it to 14×14 as that tile's icon!",
                  "• 迷你键盘（左下角）：中文模式下显示中文功能键名；悬停任意磁贴即可在键盘上高亮显示其完整组合键，实际按下物理按键时干净点亮外边框。\n"
                + "• 亮紫色 ⬇：一键从下载目录（最近 72 小时、≤15 MB）、指定目录与 Sounds 目录拉取新音频并自动分配无冲突快捷键。\n"
                + "• 深紫色 ☰（⬇ 下方）：音频设置、导入 Soundux、备份/恢复、窗口居中、文件夹、开机自启、幽灵锁定、退出。\n"
                + "• 支持直接拖入音频文件瞬间导入绑定，或将任意图片直接拖到单个磁贴上自动生成 14×14 自定义图标！"));
            addSec(T("CUSTOM ICONS & TINY BOTTOM-RIGHT CONTROLS", "自定义图标与右下角微调控件"),
                T("• Drop any images into your Custom Icons folder (☰ → Open Custom Icons Folder) — shrunk locally to 14×14 and never reused.\n"
                + "• Tiny blank box (above Ghost Lock): Backs up all sounds, binds, icons & settings to a .zip.\n"
                + "• 'assign' (above Ghost Lock): Pick an extra folder besides Downloads to pull clips from.\n"
                + "• 'Ghost Lock': Makes the HUD click-through for games (Ctrl+Alt+L or tray to unlock).",
                  "• 将图片放入自定义图标文件夹（☰ → 打开自定义图标文件夹），自动本地缩放到 14×14 且绝不重复分配。\n"
                + "• 幽灵锁定上方的小空白方块：一键将所有方案、音效、图标与配置打包备份为 .zip。\n"
                + "• 「目录」（幽灵锁定上方）：额外指定一个自动扫描导入音频的文件夹。\n"
                + "• 「幽灵锁定」：开启鼠标穿透，游戏内完全不挡操作（按 Ctrl+Alt+L 或托盘菜单随时解锁）。"));
            addSec(T("GLOBAL SHORTCUTS", "全局快捷键"),
                T("• Ctrl + Alt + H : Show / Hide HUD anytime\n"
                + "• Ctrl + Alt + L : Toggle Ghost / Game Lock\n"
                + "• Shift + Backspace : Stop playing sound immediately\n"
                + "• Left Ctrl + Mouse Wheel : Resize sound tile text (disengages after releasing LCtrl & 1.5s wheel idle)",
                  "• Ctrl + Alt + H ：随时显示 / 隐藏 HUD\n"
                + "• Ctrl + Alt + L ：切换幽灵穿透锁定（游戏模式）\n"
                + "• Shift + Backspace ：立即停止当前播放\n"
                + "• 左Ctrl + 鼠标滚轮 ：实时缩放磁贴字体（松开左Ctrl且滚轮静置 1.5 秒后退出锁定）"));

            addSec(T("MACRO PROFILES (1 • 2 • 3 • 4)", "多方案快捷键配置 (1 • 2 • 3 • 4)"),
                T("Switch between 4 completely separate soundboard & macro setups without wiping your main board! Profile 1 is your main board; Profiles 2–4 each keep their own sounds, categories, macros, custom names & icons — while preserving your audio routing, theme & HUD layout across all 4. Click a number to switch anytime, or right-click any number to copy your current profile into that slot (great for experimenting!) or clear that slot.",
                  "随时在 4 套完全独立的音效板/快捷键方案间自由切换，无需清空主方案！方案 1 为默认主方案，方案 2–4 各自独立保存音效、分类、快捷键、自定义名称和图标——同时自动保留你的音频路由、主题与窗口布局。左键点击数字立即切换；右键任意数字可将当前方案复制到该槽位（方便实验调整）或清空该槽位。"));

            var profileRow = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 5, 0, 3)
            };
            var profileBoxes = new Border[SoundboardLibrary.ProfileCount];
            var profileNums = new TextBlock[SoundboardLibrary.ProfileCount];
            var profileHoverFlags = new bool[SoundboardLibrary.ProfileCount];
            var profileStatusTxt = new TextBlock
            {
                FontFamily = _appFont,
                FontSize = 7.9,
                Foreground = BrushFromHex(_theme.MutedFg, 210),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(8, 0, 0, 0)
            };

            Action refreshProfileSlots = () =>
            {
                for (int idx = 0; idx < SoundboardLibrary.ProfileCount; idx++)
                {
                    int slot = idx + 1;
                    bool isAct = (slot == _activeProfile);
                    bool isHov = profileHoverFlags[idx];
                    int cnt = isAct ? _items.Count : SoundboardLibrary.CountProfileSounds(slot);
                    profileBoxes[idx].Background = isAct
                        ? BrushFromHex(_theme.FrameBorder, 85)
                        : (isHov ? BrushFromHex(_theme.FrameBorder, 38) : new SolidColorBrush(Color.FromArgb(190, _theme.KbRgb.R, _theme.KbRgb.G, _theme.KbRgb.B)));
                    profileBoxes[idx].BorderBrush = isAct
                        ? BrushFromHex(_theme.FrameBorder, 245)
                        : (isHov ? BrushFromHex(_theme.FrameBorder, 185) : BrushFromHex(_theme.FrameBorder, 90));
                    profileBoxes[idx].BorderThickness = new Thickness(isAct ? 1.35 : 0.9);
                    profileNums[idx].Foreground = isAct
                        ? Brushes.White
                        : (isHov ? BrushFromHex(_theme.TitleFg) : BrushFromHex(_theme.MutedFg, 215));
                    profileBoxes[idx].ToolTip = T("Profile " + slot + " — " + cnt + (cnt == 1 ? " sound" : " sounds")
                        + (isAct ? " (Active — right-click to clear)" : " (Click to switch  •  Right-click to copy current here or clear)"),
                        "方案 " + slot + " — " + cnt + " 个音效" + (isAct ? "（当前激活 — 右键可清空）" : "（左键切换 • 右键可复制当前方案到此或清空）"));
                }
                profileStatusTxt.Text = T("Active: Profile " + _activeProfile + "  (" + _items.Count + (_items.Count == 1 ? " clip)" : " clips)"),
                    "当前：方案 " + _activeProfile + "  （" + _items.Count + " 个音效）");
            };

            for (int i = 0; i < SoundboardLibrary.ProfileCount; i++)
            {
                int slotNum = i + 1;
                int slotIdx = i;
                var numTxt = new TextBlock
                {
                    Text = slotNum.ToString(CultureInfo.InvariantCulture),
                    FontFamily = _appFont,
                    FontSize = 9.0,
                    FontWeight = FontWeights.Bold,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };
                var box = new Border
                {
                    Width = 24,
                    Height = 20,
                    CornerRadius = new CornerRadius(4.5),
                    Margin = new Thickness(0, 0, 5, 0),
                    Cursor = Cursors.Hand,
                    Child = numTxt
                };
                profileBoxes[slotIdx] = box;
                profileNums[slotIdx] = numTxt;

                box.MouseEnter += (s, e) => { profileHoverFlags[slotIdx] = true; refreshProfileSlots(); };
                box.MouseLeave += (s, e) => { profileHoverFlags[slotIdx] = false; refreshProfileSlots(); };
                box.MouseLeftButtonDown += (s, e) =>
                {
                    e.Handled = true;
                    if (slotNum != _activeProfile)
                    {
                        SwitchProfile(slotNum, dlg);
                        refreshProfileSlots();
                    }
                };
                box.MouseRightButtonUp += (s, e) =>
                {
                    e.Handled = true;
                    var pcm = new ContextMenu { PlacementTarget = box, Placement = PlacementMode.Top };
                    if (slotNum != _activeProfile)
                    {
                        var miSwitch = new MenuItem { Header = T("Switch to Profile " + slotNum, "切换到方案 " + slotNum) };
                        miSwitch.Click += (ms, me) => { SwitchProfile(slotNum, dlg); refreshProfileSlots(); };
                        pcm.Items.Add(miSwitch);

                        var miClone = new MenuItem { Header = T("Copy Profile " + _activeProfile + " → Profile " + slotNum, "复制方案 " + _activeProfile + " → 方案 " + slotNum) };
                        miClone.Click += (ms, me) =>
                        {
                            if (_hasUnsavedEdits) CommitPendingEdits(false);
                            else if (_board != null) { SoundboardLibrary.Save(_board); SaveAssignedPackIcons(); SaveCustomLabels(); }
                            SoundboardLibrary.CloneProfile(_activeProfile, slotNum);
                            refreshProfileSlots();
                            ShowHeaderStatus(T("Copied → P" + slotNum, "已复制 → 方案" + slotNum), "#4ADE80", 2200);
                        };
                        pcm.Items.Add(miClone);
                        pcm.Items.Add(new Separator());
                    }
                    var miClear = new MenuItem { Header = T("Clear Profile " + slotNum + "...", "清空方案 " + slotNum + "...") };
                    miClear.Click += (ms, me) =>
                    {
                        dlg.Topmost = false;
                        try
                        {
                            var ans = MessageBox.Show(dlg,
                                T("Clear all sound bindings, labels & icon overrides in Profile " + slotNum + "?\n\nYour other profiles and actual audio files on disk will NOT be touched.",
                                  "确定清空方案 " + slotNum + " 中的所有快捷键、标签与图标设置吗？\n\n其他方案以及硬盘上的音频文件不会被删除。"),
                                T("Clear Profile " + slotNum, "清空方案 " + slotNum), MessageBoxButton.YesNo, MessageBoxImage.Warning);
                            if (ans == MessageBoxResult.Yes)
                            {
                                SoundboardLibrary.ClearProfile(slotNum);
                                if (slotNum == _activeProfile)
                                {
                                    StopAllPlayback();
                                    _stagedIconSources.Clear();
                                    _assignedPackIcons.Clear();
                                    _usedIconHistory.Clear();
                                    _customLabels.Clear();
                                    _iconCache.Clear();
                                    _hasUnsavedEdits = false;
                                    UpdateSaveButtonVisual();
                                    _board = SoundboardLibrary.LoadOrMigrate();
                                    LoadKeybinds();
                                    ApplyTheme();
                                }
                                refreshProfileSlots();
                                ShowHeaderStatus(T("Cleared P" + slotNum, "已清空 方案" + slotNum), "#FBBF24", 2200);
                            }
                        }
                        finally { dlg.Topmost = true; }
                    };
                    pcm.Items.Add(miClear);
                    pcm.IsOpen = true;
                };
                profileRow.Children.Add(box);
            }
            profileRow.Children.Add(profileStatusTxt);
            refreshProfileSlots();
            body.Children.Add(profileRow);

            addSec(T("SUPPORT KEY HUD", "支持 Key HUD"),
                T("Key HUD is 100% free & open-source. If it's made your sessions more fun, you can toss a tip on Ko-fi!",
                  "Key HUD 100% 免费开源。如果它让你的 VRChat / Discord 聊天更有趣，欢迎在 Ko-fi 请我喝杯饮料！"));
            var supportRow = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(0, 5, 0, 3)
            };
            var kofiBtn = new Button
            {
                Content = T("♥ Support on Ko-fi", "♥ 在 Ko-fi 支持作者"),
                FontFamily = _appFont,
                FontSize = 7.9,
                FontWeight = FontWeights.SemiBold,
                Padding = new Thickness(9, 2.5, 9, 2.5),
                Background = BrushFromHex("#4C1024", 225),
                Foreground = BrushFromHex("#FDA4AF"),
                BorderBrush = BrushFromHex("#E11D48", 190),
                Cursor = Cursors.Hand,
                ToolTip = "https://ko-fi.com/cherrycokefan"
            };
            kofiBtn.Click += (s, e) => { try { Process.Start(new ProcessStartInfo("https://ko-fi.com/cherrycokefan") { UseShellExecute = true }); } catch { } };
            supportRow.Children.Add(kofiBtn);
            body.Children.Add(supportRow);

            // Playful secret multi-app importer section dutifully documented right at the bottom!
            addSec(T("PSST... SECRET IMPORTER", "悄悄话... 隐藏多软件导入器"),
                T("Already have a soundboard somewhere else? Click the tiny hidden box right below to quietly pull in sound lists & macros from Soundux, Soundpad (.spl), or EXP Soundboard (.json) — or browse for a config file directly. (If an app isn't installed on this PC, pressing its auto-detect option simply does nothing!)",
                  "之前用过其他音效板？点击下方半透明小方块即可一键迁移 Soundux、Soundpad (.spl) 或 EXP Soundboard (.json) 的音效与快捷键，或手动选择配置文件。（未安装的软件点击自动检测会静默跳过）"));

            var secretRow = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(0, 5, 0, 2)
            };
            var secretBtn = new Border
            {
                Width = 18,
                Height = 13,
                CornerRadius = new CornerRadius(3.5),
                BorderThickness = new Thickness(0.8),
                Background = new SolidColorBrush(Color.FromArgb(190, _theme.KbRgb.R, _theme.KbRgb.G, _theme.KbRgb.B)),
                BorderBrush = BrushFromHex(_theme.FrameBorder, 95),
                Opacity = 0.34,
                Cursor = Cursors.Hand,
                ToolTip = T("Secret Multi-App Soundboard Importer (Soundux / Soundpad / EXP / Browse)", "隐藏音效板导入器（Soundux / Soundpad / EXP / 手动选择）")
            };
            secretBtn.MouseEnter += (s, e) => { secretBtn.Opacity = 0.92; secretBtn.BorderBrush = BrushFromHex(_theme.FrameBorder, 220); };
            secretBtn.MouseLeave += (s, e) => { secretBtn.Opacity = 0.34; secretBtn.BorderBrush = BrushFromHex(_theme.FrameBorder, 95); };
            secretBtn.MouseLeftButtonDown += (s, e) =>
            {
                e.Handled = true;
                var cm = new ContextMenu { PlacementTarget = secretBtn, Placement = PlacementMode.Top };
                Action<string, Action> addImp = (hdr, act) =>
                {
                    var mi = new MenuItem { Header = hdr };
                    mi.Click += (ms, me) => act();
                    cm.Items.Add(mi);
                };
                addImp(T("Import from Soundux (Auto-Detect)", "从 Soundux 导入（自动检测）"), () => RunExternalImport(() => SoundboardLibrary.ImportFromSounduxAuto(_board), true));
                addImp(T("Import from Soundpad (.spl Auto-Detect)", "从 Soundpad 导入（.spl 自动检测）"), () => RunExternalImport(() => SoundboardLibrary.ImportFromSoundpadAuto(_board), true));
                addImp(T("Import from EXP Soundboard (.json Auto-Detect)", "从 EXP Soundboard 导入（.json 自动检测）"), () => RunExternalImport(() => SoundboardLibrary.ImportFromExpSoundboardAuto(_board), true));
                cm.Items.Add(new Separator());
                addImp(T("Browse for Soundboard File (.json / .spl)...", "手动浏览配置文件 (.json / .spl)..."), () =>
                {
                    dlg.Topmost = false;
                    try
                    {
                        using (var ofd = new Forms.OpenFileDialog())
                        {
                            ofd.Title = T("Select Soundux (.json), Soundpad (.spl), or EXP Soundboard (.json) file", "选择 Soundux (.json)、Soundpad (.spl) 或 EXP Soundboard (.json) 文件");
                            ofd.Filter = "Soundboard Files (*.json;*.spl;*.xml)|*.json;*.spl;*.xml|All Files (*.*)|*.*";
                            if (ofd.ShowDialog() == Forms.DialogResult.OK && File.Exists(ofd.FileName))
                            {
                                string picked = ofd.FileName;
                                RunExternalImport(() => SoundboardLibrary.ImportFromAnyFile(_board, picked), false);
                            }
                        }
                    }
                    finally { dlg.Topmost = true; }
                });
                cm.IsOpen = true;
            };
            secretRow.Children.Add(secretBtn);
            body.Children.Add(secretRow);

            // Secret Legacy / Oldschool Keyboards (Motorola Talkabout T900 Pager OR 90s DOS / IBM Beige) right inside ReadMe.MD!
            addSec(T("SECRET RETRO KEYBOARDS", "经典怀旧键盘皮肤"),
                T("Prefer a nostalgic 90s vibe? Pick either classic Motorola Talkabout T900 two-way pager mode (olive monochrome LCD & rounded pager keys) or 90s DOS / IBM Model M putty-beige mode (works with the separate Numpad & Chinese layout too!).",
                  "喜欢 90 年代复古硬件手感？可在经典摩托罗拉 T900 橄榄绿双向传呼机，或 90 年代 DOS / IBM 米白机械键盘之间切换（同时适配侧边小键盘与中文布局）。"));

            var dosCheckMark = new TextBlock
            {
                Text = "✓",
                FontFamily = _appFont,
                FontSize = 7.5,
                FontWeight = FontWeights.Bold,
                Foreground = BrushFromHex(_theme.MutedFg, 225),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Visibility = _dosKeyboard ? Visibility.Visible : Visibility.Collapsed
            };

            var legacyRow = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 4, 0, 2),
                Cursor = Cursors.Hand
            };
            var legCheckMark = new TextBlock
            {
                Text = "✓",
                FontFamily = _appFont,
                FontSize = 7.5,
                FontWeight = FontWeights.Bold,
                Foreground = BrushFromHex(_theme.MutedFg, 225),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Visibility = _legacyKeyboard ? Visibility.Visible : Visibility.Collapsed
            };
            var legCheckBox = new Border
            {
                Width = 10.5,
                Height = 10.5,
                CornerRadius = new CornerRadius(2),
                BorderThickness = new Thickness(1),
                BorderBrush = BrushFromHex(_theme.MutedFg, 160),
                Background = Brushes.Transparent,
                Margin = new Thickness(0, 0, 5, 0),
                VerticalAlignment = VerticalAlignment.Center,
                Child = legCheckMark
            };
            var legLabel = new TextBlock
            {
                Text = T("Oldschool / Legacy Keyboard (Moto T900 Pager)", "复古传呼机键盘（Moto T900 风格）"),
                FontFamily = _appFont,
                FontSize = 8.0,
                Foreground = BrushFromHex(_theme.MutedFg, 195),
                VerticalAlignment = VerticalAlignment.Center
            };
            legacyRow.Children.Add(legCheckBox);
            legacyRow.Children.Add(legLabel);
            legacyRow.MouseLeftButtonDown += (s, e) =>
            {
                e.Handled = true;
                _legacyKeyboard = !_legacyKeyboard;
                if (_legacyKeyboard) _dosKeyboard = false;
                legCheckMark.Visibility = _legacyKeyboard ? Visibility.Visible : Visibility.Collapsed;
                dosCheckMark.Visibility = _dosKeyboard ? Visibility.Visible : Visibility.Collapsed;
                BuildSquareMiniKeyboard();
                LoadKeybinds();
                ApplyTheme();
                SaveUiState();
            };
            body.Children.Add(legacyRow);

            var dosRow = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 3, 0, 2),
                Cursor = Cursors.Hand
            };
            var dosCheckBox = new Border
            {
                Width = 10.5,
                Height = 10.5,
                CornerRadius = new CornerRadius(2),
                BorderThickness = new Thickness(1),
                BorderBrush = BrushFromHex(_theme.MutedFg, 160),
                Background = Brushes.Transparent,
                Margin = new Thickness(0, 0, 5, 0),
                VerticalAlignment = VerticalAlignment.Center,
                Child = dosCheckMark
            };
            var dosLabel = new TextBlock
            {
                Text = T("90s DOS / IBM Beige Keyboard (Model M style)", "90 年代 DOS / IBM 米白经典键盘"),
                FontFamily = _appFont,
                FontSize = 8.0,
                Foreground = BrushFromHex(_theme.MutedFg, 195),
                VerticalAlignment = VerticalAlignment.Center
            };
            dosRow.Children.Add(dosCheckBox);
            dosRow.Children.Add(dosLabel);
            dosRow.MouseLeftButtonDown += (s, e) =>
            {
                e.Handled = true;
                _dosKeyboard = !_dosKeyboard;
                if (_dosKeyboard) _legacyKeyboard = false;
                dosCheckMark.Visibility = _dosKeyboard ? Visibility.Visible : Visibility.Collapsed;
                legCheckMark.Visibility = _legacyKeyboard ? Visibility.Visible : Visibility.Collapsed;
                BuildSquareMiniKeyboard();
                LoadKeybinds();
                ApplyTheme();
                SaveUiState();
            };
            body.Children.Add(dosRow);

            // Secret separate side Numpad with live Num Lock toggle (works beside every keyboard layout!)
            addSec(T("SECRET SIDE NUMPAD", "独立侧边数字小键盘"),
                T("Want a dedicated Numpad with a live clickable Num Lock toggle sitting directly beside your mini keyboard as its own separate cut pad? Check below to turn it on for every keyboard style (including Moto T900 & Chinese layout — saved between sessions).",
                  "想在迷你键盘右侧添加一个带实时可点击 Num Lock 开关的独立数字小键盘？勾选下方开关即可适配所有键盘样式（含 Moto T900 与中文布局，跨会话保存）。"));

            var numpadRow = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 4, 0, 2),
                Cursor = Cursors.Hand
            };
            var npCheckMark = new TextBlock
            {
                Text = "✓",
                FontFamily = _appFont,
                FontSize = 7.5,
                FontWeight = FontWeights.Bold,
                Foreground = BrushFromHex(_theme.MutedFg, 225),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Visibility = _showNumpad ? Visibility.Visible : Visibility.Collapsed
            };
            var npCheckBox = new Border
            {
                Width = 10.5,
                Height = 10.5,
                CornerRadius = new CornerRadius(2),
                BorderThickness = new Thickness(1),
                BorderBrush = BrushFromHex(_theme.MutedFg, 160),
                Background = Brushes.Transparent,
                Margin = new Thickness(0, 0, 5, 0),
                VerticalAlignment = VerticalAlignment.Center,
                Child = npCheckMark
            };
            var npLabel = new TextBlock
            {
                Text = T("Show separate side Numpad (with Num Lock toggle)", "显示独立侧边数字小键盘（含 Num Lock 开关）"),
                FontFamily = _appFont,
                FontSize = 8.0,
                Foreground = BrushFromHex(_theme.MutedFg, 195),
                VerticalAlignment = VerticalAlignment.Center
            };
            numpadRow.Children.Add(npCheckBox);
            numpadRow.Children.Add(npLabel);
            numpadRow.MouseLeftButtonDown += (s, e) =>
            {
                e.Handled = true;
                _showNumpad = !_showNumpad;
                npCheckMark.Visibility = _showNumpad ? Visibility.Visible : Visibility.Collapsed;
                BuildSeparateNumpad();
                LoadKeybinds();
                ApplyTheme();
                SaveUiState();
            };
            body.Children.Add(numpadRow);

            // Toggleable colored bind dots on the mini keyboard (off by default — hover highlights combo keys instead!)
            addSec(T("MINI KEYBOARD DOTS", "迷你键盘快捷键圆点"),
                T("Hovering any sound tile highlights its exact key combo right on the mini keyboard. Prefer seeing the tiny colored dots on all bound keys too? Check below to turn them back on (saved between sessions).",
                  "悬停音效磁贴时迷你键盘会自动高亮对应组合键。如果想在已绑定按键上同时显示小彩点，勾选下方开关即可（跨会话保存）。"));

            var kbDotsRow = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 4, 0, 2),
                Cursor = Cursors.Hand
            };
            var dotsCheckMark = new TextBlock
            {
                Text = "✓",
                FontFamily = _appFont,
                FontSize = 7.5,
                FontWeight = FontWeights.Bold,
                Foreground = BrushFromHex(_theme.MutedFg, 225),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Visibility = _showKeyboardDots ? Visibility.Visible : Visibility.Collapsed
            };
            var dotsCheckBox = new Border
            {
                Width = 10.5,
                Height = 10.5,
                CornerRadius = new CornerRadius(2),
                BorderThickness = new Thickness(1),
                BorderBrush = BrushFromHex(_theme.MutedFg, 160),
                Background = Brushes.Transparent,
                Margin = new Thickness(0, 0, 5, 0),
                VerticalAlignment = VerticalAlignment.Center,
                Child = dotsCheckMark
            };
            var dotsLabel = new TextBlock
            {
                Text = T("Show colored keybind dots on mini keyboard", "在迷你键盘上显示已绑定快捷键彩点"),
                FontFamily = _appFont,
                FontSize = 8.0,
                Foreground = BrushFromHex(_theme.MutedFg, 195),
                VerticalAlignment = VerticalAlignment.Center
            };
            kbDotsRow.Children.Add(dotsCheckBox);
            kbDotsRow.Children.Add(dotsLabel);
            kbDotsRow.MouseLeftButtonDown += (s, e) =>
            {
                e.Handled = true;
                _showKeyboardDots = !_showKeyboardDots;
                dotsCheckMark.Visibility = _showKeyboardDots ? Visibility.Visible : Visibility.Collapsed;
                RefreshKeyboard();
                SaveUiState();
            };
            body.Children.Add(kbDotsRow);

            var fullGlowRow = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 3, 0, 2),
                Cursor = Cursors.Hand
            };
            var fgCheckMark = new TextBlock
            {
                Text = "✓",
                FontFamily = _appFont,
                FontSize = 7.5,
                FontWeight = FontWeights.Bold,
                Foreground = BrushFromHex(_theme.MutedFg, 225),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Visibility = _fullGlowKeyboard ? Visibility.Visible : Visibility.Collapsed
            };
            var fgCheckBox = new Border
            {
                Width = 10.5,
                Height = 10.5,
                CornerRadius = new CornerRadius(2),
                BorderThickness = new Thickness(1),
                BorderBrush = BrushFromHex(_theme.MutedFg, 160),
                Background = Brushes.Transparent,
                Margin = new Thickness(0, 0, 5, 0),
                VerticalAlignment = VerticalAlignment.Center,
                Child = fgCheckMark
            };
            var fgLabel = new TextBlock
            {
                Text = T("Streamer / Full-Glow Keyboard (solid neon presses & Ctrl/Shift hover colors)", "主播霓虹全亮键盘（按键全填充发光 + Ctrl/Shift 专属悬停色）"),
                FontFamily = _appFont,
                FontSize = 8.0,
                Foreground = BrushFromHex(_theme.MutedFg, 195),
                VerticalAlignment = VerticalAlignment.Center
            };
            fullGlowRow.Children.Add(fgCheckBox);
            fullGlowRow.Children.Add(fgLabel);
            fullGlowRow.MouseLeftButtonDown += (s, e) =>
            {
                e.Handled = true;
                _fullGlowKeyboard = !_fullGlowKeyboard;
                fgCheckMark.Visibility = _fullGlowKeyboard ? Visibility.Visible : Visibility.Collapsed;
                RefreshKeyboard();
                SaveUiState();
            };
            body.Children.Add(fullGlowRow);

            // Option to hide front-page corner buttons (Ghost Lock when unlocked, and the 3D / 2D Keys swap button!)
            addSec(T("HIDE FRONT-PAGE CORNER BUTTONS", "隐藏主界面右下角按钮"),
                T("Want an even cleaner bottom-right corner? Hide the Ghost Lock button while unlocked (you can still toggle it anytime with Ctrl + Alt + L or the ☰ / Tray menu — it reappears showing (Ctrl+Alt+L) while locked, then hides again once unlocked), or hide the front-page '⇄ 3D / 2D' key-style swap button from view since the Physical Keycaps checkbox right below already toggles it anytime.",
                  "想要更极简的右下角？可在未锁定时自动隐藏「幽灵锁定」按钮（按 Ctrl + Alt + L 或托盘菜单锁定时会自动出现，解锁后再次隐藏），也可隐藏主界面的「⇄ 3D / 2D」按键外观切换按钮（随时可在下方「实体 3D 机械键帽」复选框中切换）。"));

            var hideGhostRow = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 4, 0, 2),
                Cursor = Cursors.Hand
            };
            var hgCheckMark = new TextBlock
            {
                Text = "✓",
                FontFamily = _appFont,
                FontSize = 7.5,
                FontWeight = FontWeights.Bold,
                Foreground = BrushFromHex(_theme.MutedFg, 225),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Visibility = _hideGhostButton ? Visibility.Visible : Visibility.Collapsed
            };
            var hgCheckBox = new Border
            {
                Width = 10.5,
                Height = 10.5,
                CornerRadius = new CornerRadius(2),
                BorderThickness = new Thickness(1),
                BorderBrush = BrushFromHex(_theme.MutedFg, 160),
                Background = Brushes.Transparent,
                Margin = new Thickness(0, 0, 5, 0),
                VerticalAlignment = VerticalAlignment.Center,
                Child = hgCheckMark
            };
            var hgLabel = new TextBlock
            {
                Text = T("Hide Ghost Lock button when unlocked", "未锁定时自动隐藏幽灵锁定按钮"),
                FontFamily = _appFont,
                FontSize = 8.0,
                Foreground = BrushFromHex(_theme.MutedFg, 195),
                VerticalAlignment = VerticalAlignment.Center
            };
            hideGhostRow.Children.Add(hgCheckBox);
            hideGhostRow.Children.Add(hgLabel);
            hideGhostRow.MouseLeftButtonDown += (s, e) =>
            {
                e.Handled = true;
                _hideGhostButton = !_hideGhostButton;
                hgCheckMark.Visibility = _hideGhostButton ? Visibility.Visible : Visibility.Collapsed;
                UpdateGhostButtonVisual();
                SaveUiState();
            };
            body.Children.Add(hideGhostRow);

            var hideKeyStyleRow = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 3, 0, 2),
                Cursor = Cursors.Hand
            };
            var hksCheckMark = new TextBlock
            {
                Text = "✓",
                FontFamily = _appFont,
                FontSize = 7.5,
                FontWeight = FontWeights.Bold,
                Foreground = BrushFromHex(_theme.MutedFg, 225),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Visibility = _hideKeyStyleButton ? Visibility.Visible : Visibility.Collapsed
            };
            var hksCheckBox = new Border
            {
                Width = 10.5,
                Height = 10.5,
                CornerRadius = new CornerRadius(2),
                BorderThickness = new Thickness(1),
                BorderBrush = BrushFromHex(_theme.MutedFg, 160),
                Background = Brushes.Transparent,
                Margin = new Thickness(0, 0, 5, 0),
                VerticalAlignment = VerticalAlignment.Center,
                Child = hksCheckMark
            };
            var hksLabel = new TextBlock
            {
                Text = T("Hide front-page 3D / 2D Keys swap button", "隐藏主界面「3D / 2D」按键外观切换按钮"),
                FontFamily = _appFont,
                FontSize = 8.0,
                Foreground = BrushFromHex(_theme.MutedFg, 195),
                VerticalAlignment = VerticalAlignment.Center
            };
            hideKeyStyleRow.Children.Add(hksCheckBox);
            hideKeyStyleRow.Children.Add(hksLabel);
            hideKeyStyleRow.MouseLeftButtonDown += (s, e) =>
            {
                e.Handled = true;
                _hideKeyStyleButton = !_hideKeyStyleButton;
                hksCheckMark.Visibility = _hideKeyStyleButton ? Visibility.Visible : Visibility.Collapsed;
                UpdateKeyStyleButtonVisual();
                SaveUiState();
            };
            body.Children.Add(hideKeyStyleRow);

            // Option for ultra-compact hover-flip chips (clean [key + icon] at rest, flips cleanly to sound name on hover or playback!)
            addSec(T("COMPACT FLIP CHIPS", "极简翻转微磁贴"),
                T("Want much smaller, cleaner sound tiles? Check below to shrink every tile into a slim micro-chip showing just its key badge & icon at rest — hovering a chip (or playing it) ghosts the badge/icon back and flips the sound name cleanly to the front! Saves between sessions.",
                  "想要超紧凑的磁贴？勾选后所有磁贴缩小为精致微标签，平时仅显示快捷键与图标，悬停或播放时清晰翻转显示音效名称（跨会话保存）。"));

            var compactRow = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 4, 0, 2),
                Cursor = Cursors.Hand
            };
            var clCheckMark = new TextBlock
            {
                Text = "✓",
                FontFamily = _appFont,
                FontSize = 7.5,
                FontWeight = FontWeights.Bold,
                Foreground = BrushFromHex(_theme.MutedFg, 225),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Visibility = _compactLayeredTiles ? Visibility.Visible : Visibility.Collapsed
            };
            var clCheckBox = new Border
            {
                Width = 10.5,
                Height = 10.5,
                CornerRadius = new CornerRadius(2),
                BorderThickness = new Thickness(1),
                BorderBrush = BrushFromHex(_theme.MutedFg, 160),
                Background = Brushes.Transparent,
                Margin = new Thickness(0, 0, 5, 0),
                VerticalAlignment = VerticalAlignment.Center,
                Child = clCheckMark
            };
            var clLabel = new TextBlock
            {
                Text = T("Compact Flip Chips (hover/play reveals name)", "极简翻转微磁贴（悬停/播放显示名称）"),
                FontFamily = _appFont,
                FontSize = 8.0,
                Foreground = BrushFromHex(_theme.MutedFg, 195),
                VerticalAlignment = VerticalAlignment.Center
            };
            compactRow.Children.Add(clCheckBox);
            compactRow.Children.Add(clLabel);

            // Option for 3D Square Mechanical Physical Keycaps (ALL CAPS, macro on top sloped bezel, icon + label centered in concave dish!)
            var pkCheckMark = new TextBlock
            {
                Text = "✓",
                FontFamily = _appFont,
                FontSize = 7.5,
                FontWeight = FontWeights.Bold,
                Foreground = BrushFromHex(_theme.MutedFg, 225),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Visibility = _physicalKeycaps ? Visibility.Visible : Visibility.Collapsed
            };

            compactRow.MouseLeftButtonDown += (s, e) =>
            {
                e.Handled = true;
                _compactLayeredTiles = !_compactLayeredTiles;
                if (_compactLayeredTiles) _physicalKeycaps = false;
                clCheckMark.Visibility = _compactLayeredTiles ? Visibility.Visible : Visibility.Collapsed;
                pkCheckMark.Visibility = _physicalKeycaps ? Visibility.Visible : Visibility.Collapsed;
                LoadKeybinds();
                ApplyTheme();
                SaveUiState();
            };
            body.Children.Add(compactRow);

            addSec(T("PHYSICAL KEYCAPS MODE", "实体 3D 机械键帽模式"),
                T("Turn every sound tile into a chunky 3D square mechanical keycap — tiny ALL-CAPS macro printed on the sloped top bezel, centered icon + crisp ALL-CAPS label inside the concave key dish, with physical press-down & RGB glow when playing! Saves between sessions.",
                  "将所有音效磁贴变为立体 3D 方形机械键帽——顶部斜坡印制清晰快捷键，凹面居中显示图标与全大写标签，播放时模拟真实下压与 RGB 发光进度条（跨会话保存）！"));

            var keycapRow = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 4, 0, 2),
                Cursor = Cursors.Hand
            };
            var pkCheckBox = new Border
            {
                Width = 10.5,
                Height = 10.5,
                CornerRadius = new CornerRadius(2),
                BorderThickness = new Thickness(1),
                BorderBrush = BrushFromHex(_theme.MutedFg, 160),
                Background = Brushes.Transparent,
                Margin = new Thickness(0, 0, 5, 0),
                VerticalAlignment = VerticalAlignment.Center,
                Child = pkCheckMark
            };
            var pkLabel = new TextBlock
            {
                Text = T("Physical Keycaps (3D square keys, ALL CAPS)", "实体 3D 方形机械键帽（全大写）"),
                FontFamily = _appFont,
                FontSize = 8.0,
                Foreground = BrushFromHex(_theme.MutedFg, 195),
                VerticalAlignment = VerticalAlignment.Center
            };
            keycapRow.Children.Add(pkCheckBox);
            keycapRow.Children.Add(pkLabel);
            keycapRow.MouseLeftButtonDown += (s, e) =>
            {
                e.Handled = true;
                _physicalKeycaps = !_physicalKeycaps;
                if (_physicalKeycaps) _compactLayeredTiles = false;
                pkCheckMark.Visibility = _physicalKeycaps ? Visibility.Visible : Visibility.Collapsed;
                clCheckMark.Visibility = _compactLayeredTiles ? Visibility.Visible : Visibility.Collapsed;
                LoadKeybinds();
                ApplyTheme();
                SaveUiState();
            };
            body.Children.Add(keycapRow);

            // Moved from the main-page stealth checkbox into ReadMe.MD with full description!
            addSec(T("HIDE ON-KEY HOVER BAR", "隐藏按键底部悬停栏"),
                T("When hovering a sound tile, Key HUD normally reveals a translucent bottom bar showing the full expanded key name (e.g. CTRL+PRINTSCREEN). Prefer keeping tiles completely still without those bottom hover panels? Check below to disable them across both Physical Keycaps and standard tiles (saved between sessions).",
                  "悬停音效磁贴时，底部通常会浮现一条半透明按键全称提示栏。想让所有按键在悬停时保持完全静止、隐藏底部悬停提示栏？勾选下方开关即可（同时作用于 3D 机械键帽与标准磁贴，跨会话保存）。"));

            var hideHoverRow = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 4, 0, 2),
                Cursor = Cursors.Hand
            };
            var hhCheckMark = new TextBlock
            {
                Text = "✓",
                FontFamily = _appFont,
                FontSize = 7.5,
                FontWeight = FontWeights.Bold,
                Foreground = BrushFromHex(_theme.MutedFg, 225),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Visibility = _hideHoverKeyOverlay ? Visibility.Visible : Visibility.Collapsed
            };
            var hhCheckBox = new Border
            {
                Width = 10.5,
                Height = 10.5,
                CornerRadius = new CornerRadius(2),
                BorderThickness = new Thickness(1),
                BorderBrush = BrushFromHex(_theme.MutedFg, 160),
                Background = Brushes.Transparent,
                Margin = new Thickness(0, 0, 5, 0),
                VerticalAlignment = VerticalAlignment.Center,
                Child = hhCheckMark
            };
            var hhLabel = new TextBlock
            {
                Text = T("Hide translucent on-key hover bar", "隐藏按键底部半透明悬停提示栏"),
                FontFamily = _appFont,
                FontSize = 8.0,
                Foreground = BrushFromHex(_theme.MutedFg, 195),
                VerticalAlignment = VerticalAlignment.Center
            };
            hideHoverRow.Children.Add(hhCheckBox);
            hideHoverRow.Children.Add(hhLabel);
            hideHoverRow.MouseLeftButtonDown += (s, e) =>
            {
                e.Handled = true;
                _hideHoverKeyOverlay = !_hideHoverKeyOverlay;
                if (_hideHoverKeyOverlay && _hoverPeekTimer != null) _hoverPeekTimer.Stop();
                _hoverPeekHidden = false;
                hhCheckMark.Visibility = _hideHoverKeyOverlay ? Visibility.Visible : Visibility.Collapsed;
                foreach (var it in _items) ApplyCardVisualState(it);
                SaveUiState();
            };
            body.Children.Add(hideHoverRow);

            // === APP TRIGGER FILTER (VPN-STYLE SPLIT-TUNNEL) ===
            addSec("APP TRIGGER FILTER (SPLIT-TUNNEL)",
                "Pick specific apps on your PC where macros DO trigger while Key HUD isn't up, or use Reverse Split-Tunnel to block specific apps while everything else triggers. Leave both unchecked to hide the lists and use normal focused/pinned behavior.");

            var allowModeMark = new TextBlock
            {
                Text = "✓",
                FontFamily = _appFont,
                FontSize = 7.4,
                FontWeight = FontWeights.Bold,
                Foreground = BrushFromHex(_theme.MutedFg, 225),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Visibility = _appFilterMode == 1 ? Visibility.Visible : Visibility.Collapsed
            };
            var allowModeBox = new Border
            {
                Width = 10.5, Height = 10.5, CornerRadius = new CornerRadius(2), BorderThickness = new Thickness(1),
                BorderBrush = BrushFromHex(_theme.MutedFg, 160), Background = Brushes.Transparent,
                Margin = new Thickness(0, 0, 5, 0), VerticalAlignment = VerticalAlignment.Center,
                Cursor = Cursors.Hand,
                Child = allowModeMark
            };
            var allowModeRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 2, 0, 2) };
            allowModeRow.Children.Add(allowModeBox);
            allowModeRow.Children.Add(new TextBlock
            {
                Text = "Allow List — trigger in listed apps while HUD isn't up (block others)",
                FontFamily = _appFont, FontSize = 7.7, Foreground = BrushFromHex(_theme.MutedFg, 200),
                VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap
            });
            body.Children.Add(allowModeRow);

            var blockModeMark = new TextBlock
            {
                Text = "✓",
                FontFamily = _appFont,
                FontSize = 7.4,
                FontWeight = FontWeights.Bold,
                Foreground = BrushFromHex("#D4949D", 205),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Visibility = _appFilterMode == 2 ? Visibility.Visible : Visibility.Collapsed
            };
            var blockModeBox = new Border
            {
                Width = 10.5, Height = 10.5, CornerRadius = new CornerRadius(2), BorderThickness = new Thickness(1),
                BorderBrush = BrushFromHex("#C7838D", 120), Background = Brushes.Transparent,
                Margin = new Thickness(0, 0, 5, 0), VerticalAlignment = VerticalAlignment.Center,
                Cursor = Cursors.Hand,
                Child = blockModeMark
            };
            var blockModeRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 2, 0, 3) };
            blockModeRow.Children.Add(blockModeBox);
            blockModeRow.Children.Add(new TextBlock
            {
                Text = "Reverse Split-Tunnel — Block listed apps (all other apps DO trigger)",
                FontFamily = _appFont, FontSize = 7.7, Foreground = BrushFromHex(_theme.MutedFg, 200),
                VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap
            });
            body.Children.Add(blockModeRow);

            // Hidden when neither checkbox is selected!
            var appListHost = new Border
            {
                CornerRadius = new CornerRadius(5),
                BorderThickness = new Thickness(0.9),
                BorderBrush = BrushFromHex(_theme.FrameBorder, 105),
                Background = new SolidColorBrush(Color.FromArgb(140, _theme.FrameRgb.R, _theme.FrameRgb.G, _theme.FrameRgb.B)),
                Padding = new Thickness(7, 6, 7, 6),
                Margin = new Thickness(0, 3, 0, 2),
                Visibility = _appFilterMode == 0 ? Visibility.Collapsed : Visibility.Visible
            };
            var appListStack = new StackPanel();
            var appListModeTitle = new TextBlock
            {
                FontFamily = _appFont,
                FontSize = 7.4,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 0, 0, 4)
            };
            appListStack.Children.Add(appListModeTitle);

            // Row A: Pick a currently running window/app on this PC
            var runPickerRow = new Grid { Margin = new Thickness(0, 0, 0, 4) };
            runPickerRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            runPickerRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            runPickerRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var runAppsCombo = new ComboBox
            {
                FontFamily = _appFont,
                FontSize = 7.6,
                Height = 20,
                VerticalContentAlignment = VerticalAlignment.Center
            };
            var runningLookup = new List<Tuple<string, string>>();
            Action populateRunningApps = () =>
            {
                runningLookup = GetRunningDesktopApps();
                runAppsCombo.Items.Clear();
                foreach (var ra in runningLookup) runAppsCombo.Items.Add(ra.Item2);
                if (runAppsCombo.Items.Count > 0) runAppsCombo.SelectedIndex = 0;
            };
            populateRunningApps();

            var refreshAppsBtn = new Button
            {
                Content = "↻",
                FontFamily = _appFont,
                FontSize = 8.4,
                Padding = new Thickness(5, 0, 5, 0),
                Height = 20,
                Margin = new Thickness(4, 0, 0, 0),
                Background = new SolidColorBrush(Color.FromArgb(180, _theme.KbRgb.R, _theme.KbRgb.G, _theme.KbRgb.B)),
                Foreground = BrushFromHex(_theme.MutedFg, 225),
                BorderBrush = BrushFromHex(_theme.FrameBorder, 105),
                BorderThickness = new Thickness(0.8),
                Cursor = Cursors.Hand,
                ToolTip = "Refresh list of open apps on your PC"
            };
            refreshAppsBtn.Click += (s, e) => populateRunningApps();

            var addRunAppBtn = new Button
            {
                Content = "+ Add",
                FontFamily = _appFont,
                FontSize = 7.5,
                FontWeight = FontWeights.SemiBold,
                Padding = new Thickness(7, 0, 7, 0),
                Height = 20,
                Margin = new Thickness(4, 0, 0, 0),
                Background = BrushFromHex(_theme.CtrlBadgeBg, 225),
                Foreground = BrushFromHex(_theme.CtrlBadgeFg),
                BorderBrush = BrushFromHex(_theme.CtrlBorder, 185),
                BorderThickness = new Thickness(0.8),
                Cursor = Cursors.Hand
            };

            Grid.SetColumn(runAppsCombo, 0);
            Grid.SetColumn(refreshAppsBtn, 1);
            Grid.SetColumn(addRunAppBtn, 2);
            runPickerRow.Children.Add(runAppsCombo);
            runPickerRow.Children.Add(refreshAppsBtn);
            runPickerRow.Children.Add(addRunAppBtn);
            appListStack.Children.Add(runPickerRow);

            // Row B: Manual exe name or Browse .exe
            var manualRow = new Grid { Margin = new Thickness(0, 0, 0, 5) };
            manualRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            manualRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            manualRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var manualExeBox = new TextBox
            {
                Height = 19,
                FontFamily = _appFont,
                FontSize = 7.6,
                Padding = new Thickness(4, 1, 4, 1),
                Background = new SolidColorBrush(Color.FromArgb(220, _theme.KbRgb.R, _theme.KbRgb.G, _theme.KbRgb.B)),
                Foreground = BrushFromHex(_theme.MutedFg, 185),
                CaretBrush = BrushFromHex(_theme.TitleFg),
                BorderBrush = BrushFromHex(_theme.FrameBorder, 115),
                BorderThickness = new Thickness(0.8),
                VerticalContentAlignment = VerticalAlignment.Center,
                Text = "Or type app.exe (e.g. discord.exe)"
            };
            bool manualPlaceholder = true;
            manualExeBox.GotFocus += (s, e) =>
            {
                if (manualPlaceholder)
                {
                    manualPlaceholder = false;
                    manualExeBox.Text = "";
                    manualExeBox.Foreground = BrushFromHex(_theme.TitleFg);
                }
            };
            manualExeBox.LostFocus += (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(manualExeBox.Text))
                {
                    manualPlaceholder = true;
                    manualExeBox.Text = "Or type app.exe (e.g. discord.exe)";
                    manualExeBox.Foreground = BrushFromHex(_theme.MutedFg, 185);
                }
            };

            var addManualBtn = new Button
            {
                Content = "+",
                FontFamily = _appFont, FontSize = 8.4, FontWeight = FontWeights.Bold,
                Padding = new Thickness(6, 0, 6, 0), Height = 19, Margin = new Thickness(4, 0, 0, 0),
                Background = BrushFromHex(_theme.CtrlBadgeBg, 225), Foreground = BrushFromHex(_theme.CtrlBadgeFg),
                BorderBrush = BrushFromHex(_theme.CtrlBorder, 185), BorderThickness = new Thickness(0.8),
                Cursor = Cursors.Hand, ToolTip = "Add typed .exe to list"
            };
            var browseExeBtn = new Button
            {
                Content = "…",
                FontFamily = _appFont, FontSize = 8.2, FontWeight = FontWeights.Bold,
                Padding = new Thickness(6, 0, 6, 0), Height = 19, Margin = new Thickness(4, 0, 0, 0),
                Background = new SolidColorBrush(Color.FromArgb(180, _theme.KbRgb.R, _theme.KbRgb.G, _theme.KbRgb.B)),
                Foreground = BrushFromHex(_theme.MutedFg, 225),
                BorderBrush = BrushFromHex(_theme.FrameBorder, 105), BorderThickness = new Thickness(0.8),
                Cursor = Cursors.Hand, ToolTip = "Browse for an .exe file on your PC"
            };
            Grid.SetColumn(manualExeBox, 0);
            Grid.SetColumn(addManualBtn, 1);
            Grid.SetColumn(browseExeBtn, 2);
            manualRow.Children.Add(manualExeBox);
            manualRow.Children.Add(addManualBtn);
            manualRow.Children.Add(browseExeBtn);
            appListStack.Children.Add(manualRow);

            // Row C: Chips of saved apps in the active list
            var appsChipsWrap = new WrapPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 1, 0, 5) };
            appListStack.Children.Add(appsChipsWrap);

            // Row D: Clear button (auto-saves!) + Save reminder
            var appFootRow = new Grid();
            appFootRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            appFootRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var clearAppsBtn = new Button
            {
                Content = "Clear List",
                FontFamily = _appFont,
                FontSize = 7.4,
                FontWeight = FontWeights.SemiBold,
                Padding = new Thickness(7, 1.8, 7, 1.8),
                Background = BrushFromHex("#4C0519", 215),
                Foreground = BrushFromHex("#FECDD3"),
                BorderBrush = BrushFromHex("#F43F5E", 175),
                BorderThickness = new Thickness(0.8),
                Cursor = Cursors.Hand,
                ToolTip = "Wipe all apps from this list and auto-save immediately"
            };
            var appSaveHint = new TextBlock
            {
                Text = "Press Save on HUD to keep list edits (Clear auto-saves).",
                FontFamily = _appFont,
                FontSize = 6.9,
                Foreground = BrushFromHex(_theme.MutedFg, 170),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(7, 0, 0, 0),
                TextWrapping = TextWrapping.Wrap
            };
            Grid.SetColumn(clearAppsBtn, 0);
            Grid.SetColumn(appSaveHint, 1);
            appFootRow.Children.Add(clearAppsBtn);
            appFootRow.Children.Add(appSaveHint);
            appListStack.Children.Add(appFootRow);

            appListHost.Child = appListStack;
            body.Children.Add(appListHost);

            Action refreshAppFilterUi = null;
            refreshAppFilterUi = () =>
            {
                allowModeMark.Visibility = _appFilterMode == 1 ? Visibility.Visible : Visibility.Collapsed;
                blockModeMark.Visibility = _appFilterMode == 2 ? Visibility.Visible : Visibility.Collapsed;
                appListHost.Visibility = _appFilterMode == 0 ? Visibility.Collapsed : Visibility.Visible;
                if (_appFilterMode == 0) return;

                bool isAllow = (_appFilterMode == 1);
                var activeSet = isAllow ? _allowedApps : _blockedApps;
                appListModeTitle.Text = isAllow
                    ? "ALLOWED APPS — triggers active here while HUD isn't up (" + activeSet.Count + "):"
                    : "BLOCKED APPS — never trigger here; all other apps DO trigger (" + activeSet.Count + "):";
                appListModeTitle.Foreground = BrushFromHex(isAllow ? "#4ADE80" : "#FB7185");

                appsChipsWrap.Children.Clear();
                if (activeSet.Count == 0)
                {
                    appsChipsWrap.Children.Add(new TextBlock
                    {
                        Text = isAllow ? "(No apps added yet — pick one above)" : "(None blocked — triggers active in all apps)",
                        FontFamily = _appFont,
                        FontSize = 7.3,
                        FontStyle = FontStyles.Italic,
                        Foreground = BrushFromHex(_theme.MutedFg, 165),
                        Margin = new Thickness(1, 2, 0, 2)
                    });
                }
                else
                {
                    foreach (string appName in activeSet.OrderBy(a => a, StringComparer.OrdinalIgnoreCase).ToList())
                    {
                        string appCap = appName;
                        var chipSp = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                        chipSp.Children.Add(new TextBlock
                        {
                            Text = appCap,
                            FontFamily = new FontFamily("Consolas"),
                            FontSize = 7.4,
                            Foreground = BrushFromHex(_theme.TitleFg, 235),
                            VerticalAlignment = VerticalAlignment.Center
                        });
                        var rmTxt = new TextBlock
                        {
                            Text = " ×",
                            FontFamily = _appFont,
                            FontSize = 8.4,
                            FontWeight = FontWeights.Bold,
                            Foreground = BrushFromHex("#FB7185"),
                            VerticalAlignment = VerticalAlignment.Center,
                            Cursor = Cursors.Hand
                        };
                        rmTxt.MouseLeftButtonDown += (rs, re) =>
                        {
                            re.Handled = true;
                            activeSet.Remove(appCap);
                            MarkUnsavedEdits();
                            refreshAppFilterUi();
                        };
                        chipSp.Children.Add(rmTxt);
                        appsChipsWrap.Children.Add(new Border
                        {
                            CornerRadius = new CornerRadius(3.5),
                            BorderThickness = new Thickness(0.8),
                            BorderBrush = BrushFromHex(isAllow ? "#4ADE80" : "#FB7185", 135),
                            Background = new SolidColorBrush(Color.FromArgb(185, _theme.KbRgb.R, _theme.KbRgb.G, _theme.KbRgb.B)),
                            Padding = new Thickness(5, 1.5, 4, 1.5),
                            Margin = new Thickness(0, 0, 4, 3),
                            Child = chipSp
                        });
                    }
                }
            };
            refreshAppFilterUi();

            Action<string> addAppToActiveList = (rawExe) =>
            {
                if (_appFilterMode == 0) return;
                string norm = NormalizeAppExeName(rawExe);
                if (string.IsNullOrEmpty(norm)) return;
                var activeSet = _appFilterMode == 1 ? _allowedApps : _blockedApps;
                if (activeSet.Add(norm))
                {
                    MarkUnsavedEdits();
                    refreshAppFilterUi();
                }
            };

            allowModeBox.MouseLeftButtonDown += (s, e) =>
            {
                e.Handled = true;
                _appFilterMode = (_appFilterMode == 1) ? 0 : 1;
                MarkUnsavedEdits();
                refreshAppFilterUi();
            };
            blockModeBox.MouseLeftButtonDown += (s, e) =>
            {
                e.Handled = true;
                _appFilterMode = (_appFilterMode == 2) ? 0 : 2;
                MarkUnsavedEdits();
                refreshAppFilterUi();
            };
            addRunAppBtn.Click += (s, e) =>
            {
                int idx = runAppsCombo.SelectedIndex;
                if (idx >= 0 && idx < runningLookup.Count)
                    addAppToActiveList(runningLookup[idx].Item1);
            };
            addManualBtn.Click += (s, e) =>
            {
                if (!manualPlaceholder && !string.IsNullOrWhiteSpace(manualExeBox.Text))
                {
                    addAppToActiveList(manualExeBox.Text);
                    manualExeBox.Text = "";
                }
            };
            manualExeBox.KeyDown += (s, e) =>
            {
                if (e.Key == Key.Enter && !manualPlaceholder && !string.IsNullOrWhiteSpace(manualExeBox.Text))
                {
                    e.Handled = true;
                    addAppToActiveList(manualExeBox.Text);
                    manualExeBox.Text = "";
                }
            };
            browseExeBtn.Click += (s, e) =>
            {
                try
                {
                    using (var ofd = new Forms.OpenFileDialog())
                    {
                        ofd.Title = "Select Application (.exe)";
                        ofd.Filter = "Programs (*.exe)|*.exe|All Files (*.*)|*.*";
                        if (ofd.ShowDialog() == Forms.DialogResult.OK && !string.IsNullOrWhiteSpace(ofd.FileName))
                            addAppToActiveList(ofd.FileName);
                    }
                }
                catch { }
            };
            clearAppsBtn.Click += (s, e) =>
            {
                if (_appFilterMode == 1)
                {
                    _allowedApps.Clear();
                    _savedAllowedApps.Clear();
                }
                else if (_appFilterMode == 2)
                {
                    _blockedApps.Clear();
                    _savedBlockedApps.Clear();
                }
                // Clear auto-saves immediately!
                SaveUiState();
                refreshAppFilterUi();
                ShowHeaderStatus("App list cleared & saved", "#4ADE80", 2000);
            };


            // Playback timer-bar & active key color toggles inside ReadMe.MD
            addSec(T("PLAYBACK BAR & ACTIVE KEY STYLE", "播放进度条与按键高亮样式"),
                T("By default, playing sounds show a flat pressed-key color and a flat light-blue sliding timer bar. Use the toggles below to hide the timer bar completely or switch back to the classic white/theme timer bar or classic yellow glassy glow (all saved between sessions).",
                  "默认情况下，播放音效时显示纯色按压高亮与扁平浅蓝滑动进度条。可在下方勾选完全隐藏进度条，或切回经典白色/主题进度条与经典黄色玻璃发光高亮（全部跨会话保存）。"));

            Action<string, Func<bool>, Action> addPlaybackToggle = (labelTxt, getter, onToggle) =>
            {
                var row = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    HorizontalAlignment = HorizontalAlignment.Left,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(0, 4, 0, 2),
                    Cursor = Cursors.Hand
                };
                var mark = new TextBlock
                {
                    Text = "✓",
                    FontFamily = _appFont,
                    FontSize = 7.5,
                    FontWeight = FontWeights.Bold,
                    Foreground = BrushFromHex(_theme.MutedFg, 225),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    Visibility = getter() ? Visibility.Visible : Visibility.Collapsed
                };
                var box = new Border
                {
                    Width = 10.5,
                    Height = 10.5,
                    CornerRadius = new CornerRadius(2),
                    BorderThickness = new Thickness(1),
                    BorderBrush = BrushFromHex(_theme.MutedFg, 160),
                    Background = Brushes.Transparent,
                    Margin = new Thickness(0, 0, 5, 0),
                    VerticalAlignment = VerticalAlignment.Center,
                    Child = mark
                };
                var lbl = new TextBlock
                {
                    Text = labelTxt,
                    FontFamily = _appFont,
                    FontSize = 8.0,
                    Foreground = BrushFromHex(_theme.MutedFg, 195),
                    VerticalAlignment = VerticalAlignment.Center
                };
                row.Children.Add(box);
                row.Children.Add(lbl);
                row.MouseLeftButtonDown += (s, e) =>
                {
                    e.Handled = true;
                    onToggle();
                    mark.Visibility = getter() ? Visibility.Visible : Visibility.Collapsed;
                    foreach (var it in _items) ApplyCardVisualState(it);
                    SaveUiState();
                };
                body.Children.Add(row);
            };

            addPlaybackToggle(
                T("Disable sound timer bar", "禁用音效播放进度条"),
                () => _disableProgressBar,
                () => { _disableProgressBar = !_disableProgressBar; });

            addPlaybackToggle(
                T("Classic white/theme timer bar (instead of flat light-blue bar)", "经典白色/主题进度条（替代默认浅蓝滑动条）"),
                () => _classicTimerBar,
                () => { _classicTimerBar = !_classicTimerBar; });

            addPlaybackToggle(
                T("Classic yellow glassy glow when playing (instead of flat pressed color)", "经典黄色玻璃发光效果（替代默认纯色按压）"),
                () => _classicGlassyActive,
                () => { _classicGlassyActive = !_classicGlassyActive; });

            // 3D Keycap Shape Alterations (English-only — Chinese mode is frozen on old code)
            addSec("3D KEYCAP SHAPE",
                "Fine-tune the physical silhouette of 3D Keys with subtle shape variations: Soft (rounder corners), Crisp (sharper CAD-cube corners), Slim (lower-profile height), Sculpted (deeper tactile dish), or Flat (minimalist low-bevel face).");

            var shapeRow = new WrapPanel
            {
                Orientation = Orientation.Horizontal,
                Margin = new Thickness(0, 5, 0, 2)
            };
            string[] shapeNames = { "Default", "Soft", "Crisp", "Slim", "Sculpted", "Flat" };
            var shapePills = new List<Border>();
            var shapeLabels = new List<TextBlock>();
            Action refreshShapePills = () =>
            {
                for (int si = 0; si < shapePills.Count; si++)
                {
                    bool act = (_keycapShapeVariant == si);
                    shapePills[si].Background = act
                        ? BrushFromHex(_theme.CtrlBadgeBg, 235)
                        : new SolidColorBrush(Color.FromArgb(145, _theme.KbRgb.R, _theme.KbRgb.G, _theme.KbRgb.B));
                    shapePills[si].BorderBrush = act
                        ? BrushFromHex(_theme.CtrlBorder, 235)
                        : BrushFromHex(_theme.FrameBorder, 85);
                    shapeLabels[si].Foreground = act
                        ? BrushFromHex(_theme.CtrlBadgeFg, 255)
                        : BrushFromHex(_theme.MutedFg, 210);
                }
            };
            for (int si = 0; si < shapeNames.Length; si++)
            {
                int capturedShape = si;
                var sTxt = new TextBlock
                {
                    Text = shapeNames[si],
                    FontFamily = _appFont,
                    FontSize = 7.9,
                    FontWeight = FontWeights.SemiBold,
                    VerticalAlignment = VerticalAlignment.Center
                };
                var sPill = new Border
                {
                    CornerRadius = new CornerRadius(3.5),
                    BorderThickness = new Thickness(0.9),
                    Padding = new Thickness(7, 2.5, 7, 2.5),
                    Margin = new Thickness(0, 0, 4, 3),
                    Cursor = Cursors.Hand,
                    Child = sTxt
                };
                sPill.MouseLeftButtonDown += (s, e) =>
                {
                    e.Handled = true;
                    _keycapShapeVariant = capturedShape;
                    refreshShapePills();
                    ApplyCardFontScale();
                    foreach (var it in _items) ApplyCardVisualState(it);
                    SaveUiState();
                };
                shapePills.Add(sPill);
                shapeLabels.Add(sTxt);
                shapeRow.Children.Add(sPill);
            }
            refreshShapePills();
            body.Children.Add(shapeRow);

            // Keyboard Keycap Theme Variant (Pressed 3D Keyboard Keys with top-left keybind legend)
            addSec("KEYBOARD KEYCAP THEME VARIANT",
                "Switch the entire soundboard to look like realistic pressed 3D mechanical keyboard keys with the keybind (CTRL, SHF, ALT, etc.) printed crisply in the top-left corner of each keycap.");

            addPlaybackToggle(
                "Pressed 3D Keyboard Keys (keybind printed in top-left of 3D key)",
                () => _classicKbKeycaps,
                () =>
                {
                    _classicKbKeycaps = !_classicKbKeycaps;
                    if (_classicKbKeycaps)
                    {
                        _physicalKeycaps = true;
                        _compactLayeredTiles = false;
                    }
                    LoadKeybinds();
                    ApplyTheme();
                });

            // Hidden bottom-center box-key shrink slider documentation + disable checkbox
            addSec("HIDDEN BOX-KEY SHRINK SLIDER",
                "Double-click the very bottom center edge of the HUD to pop open a compact floating size slider that shrinks your box keys across all tile styles (3D, 2D, and Compact). Double-click again, click ×, or click outside to hide it.");

            addPlaybackToggle(
                "Disable hidden bottom-center double-click key shrink slider",
                () => _disableTileSizeTrigger,
                () =>
                {
                    _disableTileSizeTrigger = !_disableTileSizeTrigger;
                    if (_disableTileSizeTrigger && _tileSizeBar != null)
                        _tileSizeBar.Visibility = Visibility.Collapsed;
                });

            // === DEVELOPER MODE (Unlock by typing "developer" + Enter; auto-saves between sessions; Color Hue Customizer + Twist Menu Effects) ===
            addSec("DEVELOPER MODE",
                "Unlock custom hue controls for almost every color in the app plus Developer Twist Menu Effects. Check Developer Mode, type \"developer\" in the entry box on the right, and press Enter to unlock (auto-saves between sessions; unchecking locks it again).");

            var devTopRow = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 4, 0, 4)
            };

            var devCheckMark = new TextBlock
            {
                Text = "✓",
                FontFamily = _appFont,
                FontSize = 7.5,
                FontWeight = FontWeights.Bold,
                Foreground = BrushFromHex("#4ADE80", 235),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Visibility = _devModeUnlocked ? Visibility.Visible : Visibility.Collapsed
            };
            var devCheckBox = new Border
            {
                Width = 10.5,
                Height = 10.5,
                CornerRadius = new CornerRadius(2),
                BorderThickness = new Thickness(1),
                BorderBrush = BrushFromHex(_theme.MutedFg, 165),
                Background = Brushes.Transparent,
                Margin = new Thickness(0, 0, 5, 0),
                VerticalAlignment = VerticalAlignment.Center,
                Child = devCheckMark
            };
            var devMainLbl = new TextBlock
            {
                Text = "Developer Mode",
                FontFamily = _appFont,
                FontSize = 8.1,
                FontWeight = FontWeights.SemiBold,
                Foreground = BrushFromHex(_theme.TitleFg, 225),
                VerticalAlignment = VerticalAlignment.Center
            };
            var devToggleHit = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center,
                Cursor = Cursors.Hand
            };
            devToggleHit.Children.Add(devCheckBox);
            devToggleHit.Children.Add(devMainLbl);

            // Key entry box to the right of Developer Mode checkbox (prompts user to type "developer" + Enter)
            var devKeyInput = new TextBox
            {
                Width = 136,
                Height = 18,
                FontFamily = _appFont,
                FontSize = 7.8,
                Padding = new Thickness(4, 1, 4, 1),
                Margin = new Thickness(8, 0, 0, 0),
                Background = new SolidColorBrush(Color.FromArgb(225, _theme.KbRgb.R, _theme.KbRgb.G, _theme.KbRgb.B)),
                Foreground = BrushFromHex(_theme.MutedFg, 195),
                CaretBrush = BrushFromHex(_theme.TitleFg),
                BorderBrush = BrushFromHex(_theme.FrameBorder, 145),
                BorderThickness = new Thickness(0.9),
                VerticalContentAlignment = VerticalAlignment.Center,
                Text = "Type \"developer\" + Enter",
                Visibility = Visibility.Collapsed
            };
            bool devPlaceholderActive = true;
            devKeyInput.GotFocus += (s, e) =>
            {
                if (devPlaceholderActive)
                {
                    devPlaceholderActive = false;
                    devKeyInput.Text = "";
                    devKeyInput.Foreground = BrushFromHex(_theme.TitleFg);
                }
            };
            devKeyInput.LostFocus += (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(devKeyInput.Text))
                {
                    devPlaceholderActive = true;
                    devKeyInput.Text = "Type \"developer\" + Enter";
                    devKeyInput.Foreground = BrushFromHex(_theme.MutedFg, 185);
                }
            };

            // Same-level Show/Hide checkmark for the expanded Developer panel below
            var devShowMark = new TextBlock
            {
                Text = "✓",
                FontFamily = _appFont,
                FontSize = 7.5,
                FontWeight = FontWeights.Bold,
                Foreground = BrushFromHex(_theme.SectionFg, 235),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Visibility = _devPanelExpanded ? Visibility.Visible : Visibility.Collapsed
            };
            var devShowBox = new Border
            {
                Width = 10.5,
                Height = 10.5,
                CornerRadius = new CornerRadius(2),
                BorderThickness = new Thickness(1),
                BorderBrush = BrushFromHex(_theme.SectionFg, 165),
                Background = Brushes.Transparent,
                Margin = new Thickness(0, 0, 4, 0),
                VerticalAlignment = VerticalAlignment.Center,
                Child = devShowMark
            };
            var devShowLbl = new TextBlock
            {
                Text = "Show Menu",
                FontFamily = _appFont,
                FontSize = 7.9,
                Foreground = BrushFromHex(_theme.SectionFg, 225),
                VerticalAlignment = VerticalAlignment.Center
            };
            var devShowHit = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(12, 0, 0, 0),
                Cursor = Cursors.Hand,
                Visibility = _devModeUnlocked ? Visibility.Visible : Visibility.Collapsed
            };
            devShowHit.Children.Add(devShowBox);
            devShowHit.Children.Add(devShowLbl);

            devTopRow.Children.Add(devToggleHit);
            devTopRow.Children.Add(devKeyInput);
            devTopRow.Children.Add(devShowHit);
            body.Children.Add(devTopRow);

            // Larger expandable Developer Mode panel below
            var devPanelBorder = new Border
            {
                CornerRadius = new CornerRadius(6),
                BorderThickness = new Thickness(1.0),
                BorderBrush = BrushFromHex(_theme.FrameBorder, 125),
                Background = new SolidColorBrush(Color.FromArgb(145, _theme.KbRgb.R, _theme.KbRgb.G, _theme.KbRgb.B)),
                Padding = new Thickness(9, 7, 9, 8),
                Margin = new Thickness(0, 3, 0, 6),
                Visibility = (_devModeUnlocked && _devPanelExpanded) ? Visibility.Visible : Visibility.Collapsed
            };
            var devPanelStack = new StackPanel();

            devPanelStack.Children.Add(new TextBlock
            {
                Text = "CUSTOM COLOR HUE EDITOR",
                FontFamily = _appFont,
                FontSize = 7.6,
                FontWeight = FontWeights.Bold,
                Foreground = BrushFromHex(_theme.SectionFg),
                Margin = new Thickness(0, 0, 0, 5)
            });

            // Rainbow hue track gradient for developer hue sliders
            var rainbowGrad = new LinearGradientBrush { StartPoint = new Point(0, 0.5), EndPoint = new Point(1, 0.5) };
            rainbowGrad.GradientStops.Add(new GradientStop(Color.FromRgb(239, 68, 68), 0.00));
            rainbowGrad.GradientStops.Add(new GradientStop(Color.FromRgb(234, 179, 8), 0.17));
            rainbowGrad.GradientStops.Add(new GradientStop(Color.FromRgb(34, 197, 94), 0.33));
            rainbowGrad.GradientStops.Add(new GradientStop(Color.FromRgb(6, 182, 212), 0.50));
            rainbowGrad.GradientStops.Add(new GradientStop(Color.FromRgb(59, 130, 246), 0.67));
            rainbowGrad.GradientStops.Add(new GradientStop(Color.FromRgb(168, 85, 247), 0.83));
            rainbowGrad.GradientStops.Add(new GradientStop(Color.FromRgb(239, 68, 68), 1.00));
            rainbowGrad.Freeze();

            var devColorRows = new Tuple<string, string, double, double>[]
            {
                Tuple.Create("FrameBg",     "HUD Background",  0.34, 0.09),
                Tuple.Create("FrameBorder", "HUD Border",      0.52, 0.58),
                Tuple.Create("TitleFg",     "Title Text",      0.32, 0.88),
                Tuple.Create("SectionFg",   "Section Labels",  0.50, 0.72),
                Tuple.Create("Ctrl",        "Ctrl Keys",       0.42, 0.54),
                Tuple.Create("Shift",       "Shift Keys",      0.42, 0.54),
                Tuple.Create("Alt",         "Alt Keys",        0.42, 0.54),
                Tuple.Create("Other",       "Other Keys",      0.42, 0.54),
                Tuple.Create("PlayBar",     "Playback Bar",    0.68, 0.60),
                Tuple.Create("Keyboard",    "Mini Keyboard",   0.48, 0.56)
            };

            var devSwatchRefs = new List<Action>();
            foreach (var rowDef in devColorRows)
            {
                string cKey = rowDef.Item1;
                string cLabel = rowDef.Item2;
                double cSat = rowDef.Item3;
                double cLit = rowDef.Item4;

                var cGrid = new Grid { Margin = new Thickness(0, 1.5, 0, 1.5) };
                cGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) });
                cGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(82) });
                cGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(18) });
                cGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                cGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                // Tiny left-hand Hue/Contrast Intensity toggle box (◐)
                var intensityIcon = new TextBlock
                {
                    Text = "◐",
                    FontFamily = _appFont,
                    FontSize = 8.2,
                    Foreground = BrushFromHex(_theme.MutedFg, 195),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(0, -0.8, 0, 0)
                };
                var intensityBtn = new Border
                {
                    Width = 12,
                    Height = 12,
                    CornerRadius = new CornerRadius(2.5),
                    BorderThickness = new Thickness(0.8),
                    BorderBrush = BrushFromHex(_theme.FrameBorder, 105),
                    Background = new SolidColorBrush(Color.FromArgb(145, _theme.KbRgb.R, _theme.KbRgb.G, _theme.KbRgb.B)),
                    VerticalAlignment = VerticalAlignment.Center,
                    HorizontalAlignment = HorizontalAlignment.Left,
                    Cursor = Cursors.Hand,
                    ToolTip = "Toggle Saturation & Contrast / Intensity sliders for " + cLabel,
                    Child = intensityIcon
                };

                var lbl = new TextBlock
                {
                    Text = cLabel,
                    FontFamily = _appFont,
                    FontSize = 7.7,
                    Foreground = BrushFromHex(_theme.MutedFg, 225),
                    VerticalAlignment = VerticalAlignment.Center
                };
                var swatch = new Border
                {
                    Width = 13,
                    Height = 13,
                    CornerRadius = new CornerRadius(2.5),
                    BorderThickness = new Thickness(0.9),
                    BorderBrush = BrushFromHex("#FFFFFF", 145),
                    VerticalAlignment = VerticalAlignment.Center,
                    Cursor = Cursors.Hand,
                    ToolTip = "Double-click to open Honeycomb + Classic Color Picker for " + cLabel
                };
                var hueBg = new Border
                {
                    Height = 5,
                    CornerRadius = new CornerRadius(2.5),
                    Background = rainbowGrad,
                    VerticalAlignment = VerticalAlignment.Center,
                    IsHitTestVisible = false,
                    Margin = new Thickness(2, 0, 2, 0)
                };
                var hueSlider = new Slider
                {
                    Minimum = 0,
                    Maximum = 360,
                    SmallChange = 5,
                    LargeChange = 15,
                    VerticalAlignment = VerticalAlignment.Center,
                    Cursor = Cursors.Hand,
                    Opacity = 0.88
                };
                var sliderOverlay = new Grid { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4, 0, 4, 0) };
                sliderOverlay.Children.Add(hueBg);
                sliderOverlay.Children.Add(hueSlider);

                var rstOne = new TextBlock
                {
                    Text = "↺",
                    FontFamily = _appFont,
                    FontSize = 8.5,
                    Foreground = BrushFromHex(_theme.MutedFg, 175),
                    VerticalAlignment = VerticalAlignment.Center,
                    Padding = new Thickness(3, 0, 2, 0),
                    Cursor = Cursors.Hand,
                    ToolTip = "Reset " + cLabel + " to theme default"
                };

                // Collapsible inline Intensity / Contrast drawer (Saturation + Luminance/Intensity sliders)
                var intensityDrawer = new Grid
                {
                    Margin = new Thickness(16, 1, 16, 3),
                    Visibility = Visibility.Collapsed
                };
                intensityDrawer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                intensityDrawer.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                intensityDrawer.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
                intensityDrawer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                intensityDrawer.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

                var satSlider = new Slider { Minimum = 0.0, Maximum = 1.0, Value = cSat, SmallChange = 0.05, LargeChange = 0.1, VerticalAlignment = VerticalAlignment.Center, Cursor = Cursors.Hand };
                var lumSlider = new Slider { Minimum = 0.04, Maximum = 0.96, Value = cLit, SmallChange = 0.04, LargeChange = 0.1, VerticalAlignment = VerticalAlignment.Center, Cursor = Cursors.Hand };
                var satLbl = new TextBlock { Text = "Sat", FontFamily = _appFont, FontSize = 6.9, Foreground = BrushFromHex(_theme.MutedFg, 195), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 4, 0) };
                var lumLbl = new TextBlock { Text = "Int", FontFamily = _appFont, FontSize = 6.9, Foreground = BrushFromHex(_theme.MutedFg, 195), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 4, 0) };
                Grid.SetColumn(satLbl, 0); Grid.SetColumn(satSlider, 1);
                Grid.SetColumn(lumLbl, 3); Grid.SetColumn(lumSlider, 4);
                intensityDrawer.Children.Add(satLbl); intensityDrawer.Children.Add(satSlider);
                intensityDrawer.Children.Add(lumLbl); intensityDrawer.Children.Add(lumSlider);

                Func<string> resolveCurrentHex = () =>
                {
                    string curHex = GetDevHex(cKey, null);
                    if (string.IsNullOrEmpty(curHex))
                    {
                        if (cKey == "FrameBg") curHex = string.Format("#{0:X2}{1:X2}{2:X2}", _theme.FrameRgb.R, _theme.FrameRgb.G, _theme.FrameRgb.B);
                        else if (cKey == "FrameBorder") curHex = _theme.FrameBorder;
                        else if (cKey == "TitleFg") curHex = _theme.TitleFg;
                        else if (cKey == "SectionFg") curHex = _theme.SectionFg;
                        else if (cKey == "Ctrl") curHex = _theme.CtrlBorder;
                        else if (cKey == "Shift") curHex = _theme.ShiftBorder;
                        else if (cKey == "Alt") curHex = _theme.AltBorder ?? _theme.OtherBorder;
                        else if (cKey == "Other") curHex = _theme.OtherBorder;
                        else if (cKey == "PlayBar") curHex = "#38BDF8";
                        else curHex = _theme.KbBorder;
                    }
                    return curHex;
                };

                bool suppressSlider = false;
                double rowSat = cSat;
                double rowLit = cLit;
                Action syncSwatch = () =>
                {
                    string curHex = resolveCurrentHex();
                    double rh, rs, rl;
                    HexToHsl(curHex, out rh, out rs, out rl);
                    rowSat = rs;
                    rowLit = rl;
                    swatch.Background = BrushFromHex(curHex);
                    suppressSlider = true;
                    hueSlider.Value = rh;
                    satSlider.Value = Math.Max(0.0, Math.Min(1.0, rs));
                    lumSlider.Value = Math.Max(0.04, Math.Min(0.96, rl));
                    suppressSlider = false;
                };
                syncSwatch();
                devSwatchRefs.Add(syncSwatch);

                intensityBtn.MouseLeftButtonDown += (s, e) =>
                {
                    e.Handled = true;
                    bool open = (intensityDrawer.Visibility != Visibility.Visible);
                    intensityDrawer.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
                    intensityBtn.BorderBrush = open ? BrushFromHex(_theme.CtrlBorder, 230) : BrushFromHex(_theme.FrameBorder, 105);
                    intensityIcon.Foreground = open ? BrushFromHex(_theme.CtrlBadgeFg) : BrushFromHex(_theme.MutedFg, 195);
                };

                swatch.MouseLeftButtonDown += (s, e) =>
                {
                    if (e.ClickCount >= 2)
                    {
                        e.Handled = true;
                        bool hadOverride = _devColorOverrides.ContainsKey(cKey);
                        string prevOverride = hadOverride ? _devColorOverrides[cKey] : null;
                        string startHex = resolveCurrentHex();
                        string picked = ShowDevColorPickerDialog(dlg, cLabel, startHex, liveHex =>
                        {
                            _devColorOverrides[cKey] = liveHex;
                            swatch.Background = BrushFromHex(liveHex);
                            ApplyTheme();
                        });
                        if (!string.IsNullOrEmpty(picked))
                        {
                            _devColorOverrides[cKey] = picked;
                            syncSwatch();
                            ApplyTheme();
                            MarkUnsavedEdits();
                        }
                        else
                        {
                            if (hadOverride && !string.IsNullOrEmpty(prevOverride)) _devColorOverrides[cKey] = prevOverride;
                            else _devColorOverrides.Remove(cKey);
                            syncSwatch();
                            ApplyTheme();
                        }
                    }
                };

                hueSlider.ValueChanged += (s, e) =>
                {
                    if (suppressSlider) return;
                    double useS = rowSat < 0.05 ? cSat : rowSat;
                    double useL = (rowLit < 0.04 || rowLit > 0.96) ? cLit : rowLit;
                    string newHex = HslToHex(hueSlider.Value, useS, useL);
                    _devColorOverrides[cKey] = newHex;
                    swatch.Background = BrushFromHex(newHex);
                    ApplyTheme();
                    MarkUnsavedEdits();
                };

                Action applyIntensityChange = () =>
                {
                    if (suppressSlider) return;
                    rowSat = satSlider.Value;
                    rowLit = lumSlider.Value;
                    string newHex = HslToHex(hueSlider.Value, rowSat, rowLit);
                    _devColorOverrides[cKey] = newHex;
                    swatch.Background = BrushFromHex(newHex);
                    ApplyTheme();
                    MarkUnsavedEdits();
                };
                satSlider.ValueChanged += (s, e) => applyIntensityChange();
                lumSlider.ValueChanged += (s, e) => applyIntensityChange();

                rstOne.MouseLeftButtonDown += (s, e) =>
                {
                    e.Handled = true;
                    _devColorOverrides.Remove(cKey);
                    syncSwatch();
                    ApplyTheme();
                    MarkUnsavedEdits();
                };

                Grid.SetColumn(intensityBtn, 0);
                Grid.SetColumn(lbl, 1);
                Grid.SetColumn(swatch, 2);
                Grid.SetColumn(sliderOverlay, 3);
                Grid.SetColumn(rstOne, 4);
                cGrid.Children.Add(intensityBtn);
                cGrid.Children.Add(lbl);
                cGrid.Children.Add(swatch);
                cGrid.Children.Add(sliderOverlay);
                cGrid.Children.Add(rstOne);
                devPanelStack.Children.Add(cGrid);
                devPanelStack.Children.Add(intensityDrawer);
            }

            var resetAllColorsBtn = new Button
            {
                Content = "Reset All Custom Colors",
                FontFamily = _appFont,
                FontSize = 7.5,
                FontWeight = FontWeights.SemiBold,
                HorizontalAlignment = HorizontalAlignment.Left,
                Padding = new Thickness(7, 2, 7, 2),
                Margin = new Thickness(0, 5, 0, 7),
                Background = new SolidColorBrush(Color.FromArgb(185, _theme.KbRgb.R, _theme.KbRgb.G, _theme.KbRgb.B)),
                Foreground = BrushFromHex(_theme.MutedFg, 225),
                BorderBrush = BrushFromHex(_theme.FrameBorder, 110),
                BorderThickness = new Thickness(0.8),
                Cursor = Cursors.Hand
            };
            resetAllColorsBtn.Click += (s, e) =>
            {
                _devColorOverrides.Clear();
                foreach (var act in devSwatchRefs) act();
                ApplyTheme();
                MarkUnsavedEdits();
            };
            devPanelStack.Children.Add(resetAllColorsBtn);

            // Developer Twist Menu Effects Edition!
            devPanelStack.Children.Add(new Border { Height = 1, Background = BrushFromHex(_theme.FrameBorder, 65), Margin = new Thickness(0, 0, 0, 6) });
            devPanelStack.Children.Add(new TextBlock
            {
                Text = "TWIST MENU EFFECTS (DEVELOPER EDITION)",
                FontFamily = _appFont,
                FontSize = 7.6,
                FontWeight = FontWeights.Bold,
                Foreground = BrushFromHex("#FDE047", 230),
                Margin = new Thickness(0, 0, 0, 3)
            });

            Action<string, Func<bool>, Action> addDevTwistCheck = (txt, getB, onFlip) =>
            {
                var r = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 2.5, 0, 1.5), Cursor = Cursors.Hand };
                var mk = new TextBlock
                {
                    Text = "✓",
                    FontFamily = _appFont,
                    FontSize = 7.4,
                    FontWeight = FontWeights.Bold,
                    Foreground = BrushFromHex("#FDE047"),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    Visibility = getB() ? Visibility.Visible : Visibility.Collapsed
                };
                var bx = new Border
                {
                    Width = 10,
                    Height = 10,
                    CornerRadius = new CornerRadius(2),
                    BorderThickness = new Thickness(1),
                    BorderBrush = BrushFromHex("#FACC15", 160),
                    Margin = new Thickness(0, 0, 5, 0),
                    VerticalAlignment = VerticalAlignment.Center,
                    Child = mk
                };
                var lb = new TextBlock
                {
                    Text = txt,
                    FontFamily = _appFont,
                    FontSize = 7.7,
                    Foreground = BrushFromHex(_theme.MutedFg, 220),
                    VerticalAlignment = VerticalAlignment.Center,
                    TextWrapping = TextWrapping.Wrap
                };
                r.Children.Add(bx);
                r.Children.Add(lb);
                r.MouseLeftButtonDown += (s, e) =>
                {
                    e.Handled = true;
                    onFlip();
                    mk.Visibility = getB() ? Visibility.Visible : Visibility.Collapsed;
                    UpdateTwistHomeButtons();
                    UpdateTwistEffectsVisual();
                    SaveUiState();
                };
                devPanelStack.Children.Add(r);
            };

            addDevTwistCheck(
                "🎲 Mystery Shuffle — adds a dice button on the home HUD that plays a random sound",
                () => _twistShuffleBtnEnabled,
                () => { _twistShuffleBtnEnabled = !_twistShuffleBtnEnabled; });

            addDevTwistCheck(
                "📺 Retro CRT Scanlines — adds a home CRT toggle & subtle arcade scanline filter",
                () => _twistCrtEnabled,
                () =>
                {
                    _twistCrtEnabled = !_twistCrtEnabled;
                    _twistCrtActive = _twistCrtEnabled;
                });

            addDevTwistCheck(
                "✨ Prism Accent Shimmer — adds a home ✦ button that gently cycles iridescent border hues",
                () => _twistRainbowEnabled,
                () =>
                {
                    _twistRainbowEnabled = !_twistRainbowEnabled;
                    _twistRainbowActive = _twistRainbowEnabled;
                });

            devPanelBorder.Child = devPanelStack;
            body.Children.Add(devPanelBorder);

            // Wire Developer Mode unlock/lock & Show/Hide Panel interactions
            devToggleHit.MouseLeftButtonDown += (s, e) =>
            {
                e.Handled = true;
                if (_devModeUnlocked)
                {
                    // Unchecking locks Developer Mode again until "developer" is re-entered
                    _devModeUnlocked = false;
                    _devPanelExpanded = false;
                    devCheckMark.Visibility = Visibility.Collapsed;
                    devShowHit.Visibility = Visibility.Collapsed;
                    devPanelBorder.Visibility = Visibility.Collapsed;
                    devKeyInput.Visibility = Visibility.Collapsed;
                    UpdateTwistHomeButtons();
                    UpdateTwistEffectsVisual();
                    ApplyTheme();
                    SaveUiState();
                }
                else
                {
                    bool showInput = (devKeyInput.Visibility != Visibility.Visible);
                    devKeyInput.Visibility = showInput ? Visibility.Visible : Visibility.Collapsed;
                    if (showInput)
                    {
                        devPlaceholderActive = true;
                        devKeyInput.Text = "Type \"developer\" + Enter";
                        devKeyInput.Foreground = BrushFromHex(_theme.MutedFg, 185);
                        devKeyInput.Focus();
                    }
                }
            };

            devKeyInput.KeyDown += (s, e) =>
            {
                if (e.Key == Key.Enter)
                {
                    e.Handled = true;
                    string entered = (devKeyInput.Text ?? "").Trim();
                    if (string.Equals(entered, "developer", StringComparison.OrdinalIgnoreCase))
                    {
                        _devModeUnlocked = true;
                        _devPanelExpanded = true;
                        devCheckMark.Visibility = Visibility.Visible;
                        devKeyInput.Visibility = Visibility.Collapsed;
                        devShowHit.Visibility = Visibility.Visible;
                        devShowMark.Visibility = Visibility.Visible;
                        devPanelBorder.Visibility = Visibility.Visible;
                        UpdateTwistHomeButtons();
                        UpdateTwistEffectsVisual();
                        ApplyTheme();
                        SaveUiState();
                        ShowHeaderStatus("Developer Mode unlocked!", "#4ADE80", 2400);
                    }
                    else
                    {
                        devKeyInput.BorderBrush = BrushFromHex("#F43F5E", 230);
                        devKeyInput.SelectAll();
                    }
                }
            };

            devShowHit.MouseLeftButtonDown += (s, e) =>
            {
                e.Handled = true;
                _devPanelExpanded = !_devPanelExpanded;
                devShowMark.Visibility = _devPanelExpanded ? Visibility.Visible : Visibility.Collapsed;
                devPanelBorder.Visibility = _devPanelExpanded ? Visibility.Visible : Visibility.Collapsed;
                SaveUiState();
            };

            // Secret startup / boot FX extras (Fast Launch skip boot screen + Original Cyber Shatter post-load FX!)
            addSec(T("SECRET BOOT & FX EXTRAS", "启动与特效彩蛋"),
                T("Want instant daily launches or the original flashy 3-bar diagonal neon shatter background reveal? Toggle either secret option below (saved between sessions).",
                  "想瞬间秒开跳过开机动画，或切回最初的斜向霓虹三光柱碎裂背景特效？勾选下方隐藏选项即可（跨会话保存）。"));

            addPlaybackToggle(
                T("Fast launch (skip startup boot screen)", "极速启动（跳过开机加载动画）"),
                () => _skipBootIntro,
                () => { _skipBootIntro = !_skipBootIntro; });

            addPlaybackToggle(
                T("Original Cyber Shatter FX (replaces flat blue sliding bar reveal)", "经典斜向霓虹碎裂背景特效（替代默认浅蓝滑条过渡）"),
                () => _shatterPostLoadFx,
                () =>
                {
                    _shatterPostLoadFx = !_shatterPostLoadFx;
                    StartPostLoadBackgroundFx();
                });

            // Secret backup font press (switches cleanly between normal Segoe UI and backup Montserrat!)
            var secretFontRow = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(0, 8, 0, 0)
            };
            var secretFontBtn = new Border
            {
                Width = 18,
                Height = 13,
                CornerRadius = new CornerRadius(3.5),
                BorderThickness = new Thickness(0.8),
                Background = new SolidColorBrush(Color.FromArgb(190, _theme.KbRgb.R, _theme.KbRgb.G, _theme.KbRgb.B)),
                BorderBrush = BrushFromHex(_theme.FrameBorder, _useAltFont ? (byte)195 : (byte)85),
                Opacity = _useAltFont ? 0.72 : 0.24,
                Cursor = Cursors.Hand,
                ToolTip = T("Hidden Font Backup (" + (_useAltFont ? "Alt: Montserrat — click for Normal" : "Normal: Segoe UI — click for Alt Montserrat") + ")",
                            "隐藏备用字体切换（" + (_useAltFont ? "当前：Montserrat" : "当前：默认 Segoe UI") + "）")
            };
            secretFontBtn.MouseEnter += (s, e) => { secretFontBtn.Opacity = 0.90; secretFontBtn.BorderBrush = BrushFromHex(_theme.FrameBorder, 220); };
            secretFontBtn.MouseLeave += (s, e) => { secretFontBtn.Opacity = _useAltFont ? 0.72 : 0.24; secretFontBtn.BorderBrush = BrushFromHex(_theme.FrameBorder, _useAltFont ? (byte)195 : (byte)85); };
            secretFontBtn.MouseLeftButtonDown += (s, e) =>
            {
                e.Handled = true;
                _useAltFont = !_useAltFont;
                _appFont = ResolveAppFont();
                ApplyAppFontStaticChrome();
                LoadKeybinds();
                ApplyTheme();
                SaveUiState();
                ShowHeaderStatus(_useAltFont ? "Font: Montserrat" : "Font: Normal", "#7DD3FC", 2000);
                reopenForLang = true;
                dlg.Close();
            };
            secretFontRow.Children.Add(secretFontBtn);
            body.Children.Add(secretFontRow);

            // Manual Update Checker (checks itch.io / GitHub Releases; reveals Download & Update button below if an update is available)
            addSec("MANUAL UPDATE CHECKER (v" + AppVersion + ")",
                "Check for a newer release of Key HUD on itch.io. If an update is available, a Download & Update button will appear directly below to pull and apply the updated app files cleanly while keeping all your sounds and settings safe.");

            var updCheckRow = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 4, 0, 3)
            };
            var checkUpdBtn = new Button
            {
                Content = "Check for Updates",
                FontFamily = _appFont,
                FontSize = 7.9,
                FontWeight = FontWeights.SemiBold,
                Padding = new Thickness(9, 2.5, 9, 2.5),
                Background = BrushFromHex(_theme.CtrlBadgeBg, 225),
                Foreground = BrushFromHex(_theme.CtrlBadgeFg),
                BorderBrush = BrushFromHex(_theme.CtrlBorder, 185),
                BorderThickness = new Thickness(0.9),
                Cursor = Cursors.Hand
            };
            var updStatusText = new TextBlock
            {
                Text = "Current: v" + AppVersion,
                FontFamily = _appFont,
                FontSize = 7.7,
                Foreground = BrushFromHex(_theme.MutedFg, 200),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(8, 0, 0, 0),
                TextWrapping = TextWrapping.Wrap
            };
            updCheckRow.Children.Add(checkUpdBtn);
            updCheckRow.Children.Add(updStatusText);
            body.Children.Add(updCheckRow);

            string foundUpdateVersion = null;
            string foundDownloadUrl = null;
            var downloadUpdBtn = new Button
            {
                Content = "Download & Update",
                FontFamily = _appFont,
                FontSize = 8.0,
                FontWeight = FontWeights.Bold,
                HorizontalAlignment = HorizontalAlignment.Left,
                Padding = new Thickness(10, 3, 10, 3),
                Margin = new Thickness(0, 2, 0, 4),
                Background = BrushFromHex("#14532D", 235),
                Foreground = BrushFromHex("#BBF7D0"),
                BorderBrush = BrushFromHex("#4ADE80", 215),
                BorderThickness = new Thickness(1.0),
                Cursor = Cursors.Hand,
                Visibility = Visibility.Collapsed
            };
            body.Children.Add(downloadUpdBtn);

            checkUpdBtn.Click += (s, e) =>
            {
                checkUpdBtn.IsEnabled = false;
                updStatusText.Text = "Checking itch.io & releases...";
                updStatusText.Foreground = BrushFromHex("#FDE047");
                downloadUpdBtn.Visibility = Visibility.Collapsed;
                foundUpdateVersion = null;
                foundDownloadUrl = null;

                ThreadPool.QueueUserWorkItem(_ =>
                {
                    string latestVer = null;
                    string zipUrl = null;
                    string errMsg = null;
                    try
                    {
                        ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | SecurityProtocolType.Tls12;
                        using (var wc = new System.Net.WebClient())
                        {
                            wc.Headers.Add("User-Agent", "KeyHUD-Updater/" + AppVersion);
                            // 1. Check itch.io release feed / page metadata
                            try
                            {
                                string itchJson = wc.DownloadString(ItchPageUrl + "/data.json");
                                var mItch = Regex.Match(itchJson ?? "", @"""version""\s*:\s*""([^""]+)""");
                                if (mItch.Success) latestVer = mItch.Groups[1].Value.Trim();
                            }
                            catch { }

                            // 2. Check matching release zip asset for automatic in-place update
                            try
                            {
                                string ghJson = wc.DownloadString(GitHubLatestReleaseApi);
                                var ser = new JavaScriptSerializer();
                                var rootObj = ser.DeserializeObject(ghJson) as Dictionary<string, object>;
                                if (rootObj != null)
                                {
                                    string tag = rootObj.ContainsKey("tag_name") ? Convert.ToString(rootObj["tag_name"]) : "";
                                    if (!string.IsNullOrWhiteSpace(tag) && (string.IsNullOrWhiteSpace(latestVer) || IsNewerVersion(tag, latestVer)))
                                        latestVer = tag.TrimStart('v', 'V');
                                    var assets = rootObj.ContainsKey("assets") ? rootObj["assets"] as object[] : null;
                                    if (assets != null)
                                    {
                                        foreach (var aObj in assets.OfType<Dictionary<string, object>>())
                                        {
                                            string an = aObj.ContainsKey("name") ? Convert.ToString(aObj["name"]) : "";
                                            string dl = aObj.ContainsKey("browser_download_url") ? Convert.ToString(aObj["browser_download_url"]) : "";
                                            if (!string.IsNullOrWhiteSpace(an) && an.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(dl))
                                            {
                                                zipUrl = dl;
                                                break;
                                            }
                                        }
                                    }
                                }
                            }
                            catch { }
                        }
                    }
                    catch (Exception ex) { errMsg = ex.Message; }

                    Dispatcher.BeginInvoke(new Action(() =>
                    {
                        checkUpdBtn.IsEnabled = true;
                        if (!string.IsNullOrEmpty(errMsg) && string.IsNullOrEmpty(latestVer))
                        {
                            updStatusText.Text = "Could not reach update server.";
                            updStatusText.Foreground = BrushFromHex("#FCA5A5");
                            return;
                        }
                        if (!string.IsNullOrWhiteSpace(latestVer) && IsNewerVersion(latestVer, AppVersion))
                        {
                            foundUpdateVersion = latestVer;
                            foundDownloadUrl = zipUrl;
                            updStatusText.Text = "Update available: v" + latestVer + "!";
                            updStatusText.Foreground = BrushFromHex("#4ADE80");
                            downloadUpdBtn.Content = "Download & Update to v" + latestVer;
                            downloadUpdBtn.Visibility = Visibility.Visible;
                        }
                        else
                        {
                            updStatusText.Text = "Up to date (v" + AppVersion + ")";
                            updStatusText.Foreground = BrushFromHex("#4ADE80");
                        }
                    }));
                });
            };

            downloadUpdBtn.Click += (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(foundDownloadUrl))
                {
                    try { Process.Start(new ProcessStartInfo(ItchPageUrl) { UseShellExecute = true }); } catch { }
                    return;
                }
                downloadUpdBtn.IsEnabled = false;
                updStatusText.Text = "Downloading v" + (foundUpdateVersion ?? "latest") + "...";
                updStatusText.Foreground = BrushFromHex("#38BDF8");
                string urlCap = foundDownloadUrl;
                ThreadPool.QueueUserWorkItem(_ =>
                {
                    try
                    {
                        ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | SecurityProtocolType.Tls12;
                        string tempRoot = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "KeyHUD_Update_" + Guid.NewGuid().ToString("N").Substring(0, 8));
                        Directory.CreateDirectory(tempRoot);
                        string zipPath = System.IO.Path.Combine(tempRoot, "KeyHUD_update.zip");
                        string extractDir = System.IO.Path.Combine(tempRoot, "extracted");
                        using (var wc = new System.Net.WebClient())
                        {
                            wc.Headers.Add("User-Agent", "KeyHUD-Updater/" + AppVersion);
                            wc.DownloadFile(urlCap, zipPath);
                        }
                        string appDir = System.IO.Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) ?? ".";
                        string psScriptPath = System.IO.Path.Combine(tempRoot, "apply_update.ps1");
                        int myPid = Process.GetCurrentProcess().Id;
                        string psBody =
                            "Start-Sleep -Milliseconds 600\r\n" +
                            "try { Wait-Process -Id " + myPid + " -Timeout 8 -ErrorAction SilentlyContinue } catch {}\r\n" +
                            "Expand-Archive -Path '" + zipPath.Replace("'", "''") + "' -DestinationPath '" + extractDir.Replace("'", "''") + "' -Force\r\n" +
                            "$src = '" + extractDir.Replace("'", "''") + "'\r\n" +
                            "$exeHit = Get-ChildItem -Path $src -Filter 'KeyHUD.exe' -Recurse | Select-Object -First 1\r\n" +
                            "if ($exeHit) { $src = $exeHit.DirectoryName }\r\n" +
                            "Copy-Item -Path (Join-Path $src '*') -Destination '" + appDir.Replace("'", "''") + "' -Recurse -Force\r\n" +
                            "Start-Process -FilePath '" + System.IO.Path.Combine(appDir, "KeyHUD.exe").Replace("'", "''") + "' -WorkingDirectory '" + appDir.Replace("'", "''") + "'\r\n";
                        File.WriteAllText(psScriptPath, psBody, new UTF8Encoding(false));

                        Dispatcher.BeginInvoke(new Action(() =>
                        {
                            updStatusText.Text = "Applying update & restarting...";
                            try
                            {
                                Process.Start(new ProcessStartInfo("powershell.exe", "-NoProfile -WindowStyle Hidden -ExecutionPolicy Bypass -File \"" + psScriptPath + "\"")
                                {
                                    UseShellExecute = false,
                                    CreateNoWindow = true
                                });
                                dlg.Close();
                                Close();
                            }
                            catch
                            {
                                downloadUpdBtn.IsEnabled = true;
                                updStatusText.Text = "Opened itch.io page for manual download.";
                                try { Process.Start(new ProcessStartInfo(ItchPageUrl) { UseShellExecute = true }); } catch { }
                            }
                        }));
                    }
                    catch
                    {
                        Dispatcher.BeginInvoke(new Action(() =>
                        {
                            downloadUpdBtn.IsEnabled = true;
                            updStatusText.Text = "Download failed — opening itch.io page...";
                            updStatusText.Foreground = BrushFromHex("#FCA5A5");
                            try { Process.Start(new ProcessStartInfo(ItchPageUrl) { UseShellExecute = true }); } catch { }
                        }));
                    }
                });
            };

            // Secret Factory Reset section dutifully documented right at the bottom of ReadMe.MD!
            addSec(T("SECRET FACTORY RESET", "恢复出厂设置"),
                T("Need a completely fresh start? Click the tiny hidden square below to open a confirmation menu that resets the entire app (clears bindings, custom labels, icon overrides, and HUD layout/theme settings back to defaults — your actual audio files on disk stay completely safe!).",
                  "想完全重新开始？点击下方隐藏红色小方块将弹出确认菜单并重置所有方案、标签、图标与界面设置（硬盘上的音频文件绝对安全，不会被删除）。"));

            var resetRow = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(0, 5, 0, 2)
            };
            var resetBtn = new Border
            {
                Width = 18,
                Height = 13,
                CornerRadius = new CornerRadius(3.5),
                BorderThickness = new Thickness(0.8),
                Background = new SolidColorBrush(Color.FromArgb(190, _theme.KbRgb.R, _theme.KbRgb.G, _theme.KbRgb.B)),
                BorderBrush = BrushFromHex("#F43F5E", 105),
                Opacity = 0.34,
                Cursor = Cursors.Hand,
                ToolTip = T("Secret Factory Reset (opens confirmation menu)", "恢复出厂设置（弹出确认菜单）")
            };
            resetBtn.MouseEnter += (s, e) => { resetBtn.Opacity = 0.92; resetBtn.BorderBrush = BrushFromHex("#F43F5E", 230); };
            resetBtn.MouseLeave += (s, e) => { resetBtn.Opacity = 0.34; resetBtn.BorderBrush = BrushFromHex("#F43F5E", 105); };
            resetBtn.MouseLeftButtonDown += (s, e) =>
            {
                e.Handled = true;
                if (ShowFactoryResetConfirmation(dlg))
                {
                    dlg.Close();
                    PerformFactoryReset();
                }
            };
            resetRow.Children.Add(resetBtn);
            body.Children.Add(resetRow);

            scroll.Content = body;
            Grid.SetRow(scroll, 1);
            grid.Children.Add(scroll);
            outer.Child = grid;
            dlg.Content = outer;
            dlg.ShowDialog();
            if (reopenForLang)
                ShowReadMePopup();
        }

        private bool ShowFactoryResetConfirmation(Window ownerWin)
        {
            var confirmDlg = new Window
            {
                Title = T("Confirm Factory Reset", "确认恢复出厂设置"),
                Width = 345,
                Height = 186,
                WindowStyle = WindowStyle.None,
                AllowsTransparency = true,
                Background = Brushes.Transparent,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Owner = ownerWin,
                Topmost = true,
                ResizeMode = ResizeMode.NoResize
            };

            var outer = new Border
            {
                CornerRadius = new CornerRadius(10),
                Background = new SolidColorBrush(Color.FromArgb(248, _theme.FrameRgb.R, _theme.FrameRgb.G, _theme.FrameRgb.B)),
                BorderBrush = BrushFromHex("#F43F5E", 215),
                BorderThickness = new Thickness(1.4),
                Padding = new Thickness(14, 11, 14, 12)
            };

            var sp = new StackPanel();
            sp.Children.Add(new TextBlock
            {
                Text = T("Reset Key HUD to Factory Defaults?", "确定将 Key HUD 恢复出厂设置吗？"),
                FontFamily = _appFont,
                FontSize = 10.5,
                FontWeight = FontWeights.Bold,
                Foreground = BrushFromHex("#FDA4AF"),
                Margin = new Thickness(0, 0, 0, 7)
            });
            sp.Children.Add(new TextBlock
            {
                Text = T("This will clear:\n• All sound bindings & tabs in Key HUD\n• Custom tile names & icon assignments\n• Theme, transparency, position & HUD settings\n\nYour audio files on disk will NOT be deleted.",
                         "此操作将清除：\n• 所有方案中的音效快捷键与分类\n• 自定义磁贴标签与图标分配\n• 主题、透明度、位置及所有 HUD 设置\n\n硬盘上的实际音频文件不会被删除。"),
                FontFamily = _appFont,
                FontSize = 8.4,
                Foreground = BrushFromHex(_theme.IdleNameFg, 235),
                TextWrapping = TextWrapping.Wrap,
                LineHeight = 12.6,
                Margin = new Thickness(0, 0, 0, 12)
            });

            var btnRow = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            var cancelBtn = new Button
            {
                Content = T("Cancel", "取消"),
                IsCancel = true,
                IsDefault = true,
                FontFamily = _appFont,
                FontSize = 8.6,
                Padding = new Thickness(11, 4, 11, 4),
                Margin = new Thickness(0, 0, 7, 0),
                Background = BrushFromHex("#1E293B", 220),
                Foreground = Brushes.White,
                BorderBrush = BrushFromHex("#475569", 180),
                Cursor = Cursors.Hand
            };
            var resetNowBtn = new Button
            {
                Content = T("Reset Everything", "全部重置"),
                FontFamily = _appFont,
                FontSize = 8.6,
                FontWeight = FontWeights.Bold,
                Padding = new Thickness(11, 4, 11, 4),
                Background = BrushFromHex("#9F1239", 235),
                Foreground = Brushes.White,
                BorderBrush = BrushFromHex("#FB7185", 220),
                Cursor = Cursors.Hand
            };
            bool confirmed = false;
            cancelBtn.Click += (s, e) => { confirmed = false; confirmDlg.Close(); };
            resetNowBtn.Click += (s, e) => { confirmed = true; confirmDlg.Close(); };
            btnRow.Children.Add(cancelBtn);
            btnRow.Children.Add(resetNowBtn);
            sp.Children.Add(btnRow);

            outer.Child = sp;
            confirmDlg.Content = outer;
            confirmDlg.ShowDialog();
            return confirmed;
        }

        private void PerformFactoryReset()
        {
            try
            {
                StopAllPlayback();
                if (_isGhostLocked) SetGhostLocked(false);
                if (_isPinned) SetPinned(false, false);
                if (_autoStartEnabled) SetAutoStart(false);

                string appDir = SoundboardLibrary.AppDataDir;
                foreach (string fn in new[] { "soundboard.json", "keyhud_ui.json", "keyhud_icons.json", "keyhud_labels.json", "sync_state.json" })
                {
                    string fp = System.IO.Path.Combine(appDir, fn);
                    try { if (File.Exists(fp)) File.Delete(fp); } catch { }
                }
                try
                {
                    string profilesDir = System.IO.Path.Combine(appDir, "profiles");
                    if (Directory.Exists(profilesDir))
                        Directory.Delete(profilesDir, true);
                }
                catch { }
                _activeProfile = 1;
                SoundboardLibrary.ActiveProfile = 1;
                try
                {
                    if (Directory.Exists(_customIconCacheDir))
                        Directory.Delete(_customIconCacheDir, true);
                    Directory.CreateDirectory(_customIconCacheDir);
                }
                catch { }

                _board = new SoundboardData();
                SoundboardLibrary.Save(_board);

                _stagedIconSources.Clear();
                _assignedPackIcons.Clear();
                _usedIconHistory.Clear();
                _customLabels.Clear();
                _collapsedTabs.Clear();
                _iconCache.Clear();
                _hasUnsavedEdits = false;

                _theme = _themes[0]; // Cyber default
                _bgAlpha = 0.72;
                _alphaSlider.Value = _bgAlpha;
                _cardFontScale = 1.0;
                _fontScaleSlider.Value = _cardFontScale;
                _assignedImportFolder = "";
                _localDeviceId = "";
                _remoteDeviceId = StandaloneAudioEngine.AutoDetectVirtualMicDeviceId();
                _remoteDeviceConfigured = !string.IsNullOrEmpty(_remoteDeviceId);
                _localVolume = 0.50;
                _remoteVolume = 1.00;
                _autoLevelMic = true;
                _pressSameKeyToStop = true;
                _hideCardText = false;
                _hideCardIcons = false;
                _hideHoverKeyOverlay = false;
                _legacyKeyboard = false;
                _dosKeyboard = false;
                _showNumpad = false;
                _showKeyboardDots = false;
                _fullGlowKeyboard = false;
                _shatterPostLoadFx = false;
                _skipBootIntro = false;
                _hideGhostButton = false;
                _hideKeyStyleButton = false;
                _compactLayeredTiles = false;
                _physicalKeycaps = false;
                _disableProgressBar = false;
                _classicTimerBar = false;
                _classicGlassyActive = false;
                _keycapShapeVariant = 0;
                _tileSizeScale = 1.0;
                _tileWidthScale = 1.0;
                if (_tileWidthSlider != null) _tileWidthSlider.Value = 1.0;
                _disableTileSizeTrigger = false;
                _sortByLength = false;
                _pinnedTopCategory = "";
                _hiddenQuickTabs.Clear();
                _customAppFontName = "";
                _microFitTextLayout = false;
                _centerFaintIcon = false;
                _classicKbKeycaps = false;
                _devModeUnlocked = false;
                _devPanelExpanded = false;
                _devColorOverrides.Clear();
                _savedDevColorOverrides.Clear();
                _appFilterMode = 0;
                _savedAppFilterMode = 0;
                _allowedApps.Clear();
                _savedAllowedApps.Clear();
                _blockedApps.Clear();
                _savedBlockedApps.Clear();
                _twistShuffleBtnEnabled = false;
                _twistCrtEnabled = false;
                _twistCrtActive = false;
                _twistRainbowEnabled = false;
                _twistRainbowActive = false;
                UpdateSortLengthButtonVisual();
                UpdateTwistHomeButtons();
                UpdateTwistEffectsVisual();
                if (_tileSizeSlider != null) _tileSizeSlider.Value = 1.0;
                if (_tileSizeBar != null) _tileSizeBar.Visibility = Visibility.Collapsed;
                _unsavedOriginalVolumes.Clear();
                _sessionVolumeOverrides.Clear();
                _hasNonVolumeUnsavedEdits = false;
                _useAltFont = false;
                _language = "en";
                _appFont = ResolveAppFont();
                _kbFont = new FontFamily("Bahnschrift, Microsoft YaHei UI, Segoe UI");
                ApplyAppFontStaticChrome();
                BuildSquareMiniKeyboard();
                ApplyLanguageStaticChrome();
                SetClickToPlay(false, false);
                SetKeyboardVisible(true, false);

                Width = 548;
                Height = 310;
                _hasSavedHeight = false;
                CenterWindowOnScreen();
                SaveUiState();
                LoadKeybinds();
                ApplyTheme();
                Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(SnugStartupHeight));
                ShowHeaderStatus("App reset!", "#F43F5E", 3200);
            }
            catch
            {
                ShowHeaderStatus("Reset err", "#F87171", 3200);
            }
        }

        private void UpdateAssignButtonVisual()
        {
            if (_assignBtn == null || _assignText == null) return;
            byte frameA = (byte)Math.Round(_bgAlpha * 255);
            byte pillA = (byte)Math.Min(235, frameA + 25);
            bool hasFolder = !string.IsNullOrWhiteSpace(_assignedImportFolder);
            _assignBtn.Background = new SolidColorBrush(Color.FromArgb(pillA, _theme.KbRgb.R, _theme.KbRgb.G, _theme.KbRgb.B));
            _assignBtn.BorderBrush = BrushFromHex(_theme.FrameBorder, 85);
            _assignText.Foreground = BrushFromHex(_theme.MutedFg, 195);
            _assignBtn.Opacity = _assignHover ? 0.85 : 0.30;
            _assignBtn.ToolTip = hasFolder
                ? T("Assigned extra import folder: " + _assignedImportFolder + " (click to change)", "已指定额外导入目录：" + _assignedImportFolder + "（点击更改）")
                : T("Assign an extra folder to pull .mp3 / .wav files from", "指定一个额外文件夹用于导入 .mp3 / .wav 音频");
        }

        private void SetClickToPlay(bool enabled, bool save)
        {
            _clickToPlay = enabled;
            UpdateClickModeVisual();
            foreach (var it in _items)
            {
                if (it.Card != null) it.Card.Cursor = _clickToPlay ? Cursors.Hand : Cursors.Arrow;
                if (!_clickToPlay && it.IsHovered) it.IsHovered = false;
                ApplyCardVisualState(it);
            }
            if (save) SaveUiState();
        }

        private void UpdateClickModeVisual()
        {
            if (_clickTogglePill == null || _clickCheckSquare == null || _clickCheckMark == null || _clickLabel == null) return;
            _clickTogglePill.BorderBrush = BrushFromHex(_theme.FrameBorder, 70);
            _clickCheckSquare.BorderBrush = BrushFromHex(_theme.MutedFg, 150);
            _clickCheckSquare.Background = Brushes.Transparent;
            _clickCheckMark.Foreground = BrushFromHex(_theme.MutedFg, 215);
            _clickCheckMark.Visibility = _clickToPlay ? Visibility.Visible : Visibility.Collapsed;
            _clickLabel.Foreground = BrushFromHex(_theme.MutedFg, 195);
        }

        private void SetGhostLocked(bool locked)
        {
            _isGhostLocked = locked;
            try
            {
                IntPtr hwnd = new WindowInteropHelper(this).Handle;
                if (hwnd != IntPtr.Zero)
                {
                    const int GWL_EXSTYLE = -20;
                    const int WS_EX_TRANSPARENT = 0x00000020;
                    int ex = GetWindowLong(hwnd, GWL_EXSTYLE);
                    if (locked) ex |= WS_EX_TRANSPARENT;
                    else ex &= ~WS_EX_TRANSPARENT;
                    SetWindowLong(hwnd, GWL_EXSTYLE, ex);
                }
            }
            catch { }
            UpdateGhostButtonVisual();
            if (_rootBorder != null)
                _rootBorder.BorderBrush = _isGhostLocked ? LightenHex(_theme.FrameBorder, 32, 165) : BrushFromHex(_theme.FrameBorder, 115);
            ShowHeaderStatus(locked ? T("Ghost ON • C+A+L", "幽灵锁定 • C+A+L") : T("Ghost OFF", "幽灵解锁"), locked ? "#FBBF24" : "#4ADE80", 3000);
        }

        private void ToggleKeycapStyle()
        {
            _physicalKeycaps = !_physicalKeycaps;
            if (_physicalKeycaps) _compactLayeredTiles = false;
            else _classicKbKeycaps = false;
            LoadKeybinds();
            ApplyTheme();
            SaveUiState();
            string modeName = _physicalKeycaps
                ? T("Keys: 3D Keycaps", "按键: 3D 键帽")
                : T("Keys: 2D Flat", "按键: 2D 扁平");
            ShowHeaderStatus(modeName, "#7DD3FC", 2000);
        }

        private void UpdateKeyStyleButtonVisual()
        {
            if (_keyStyleBtn == null || _keyStyleText == null) return;
            _keyStyleBtn.Visibility = _hideKeyStyleButton ? Visibility.Collapsed : Visibility.Visible;
            byte frameA = IsOpaqueTheme() ? (byte)255 : (byte)Math.Round(_bgAlpha * 255);
            byte pillA = IsOpaqueTheme() ? (byte)255 : (byte)Math.Min(235, frameA + 25);
            _keyStyleBtn.Background = new SolidColorBrush(Color.FromArgb(pillA, _theme.KbRgb.R, _theme.KbRgb.G, _theme.KbRgb.B));
            _keyStyleBtn.BorderBrush = BrushFromHex(_theme.FrameBorder, (byte)(_keyStyleHover ? 160 : 85));
            _keyStyleText.Foreground = BrushFromHex(_theme.MutedFg, (byte)(_keyStyleHover ? 245 : 195));
            _keyStyleText.FontFamily = _appFont;
            _keyStyleText.Text = T("⇄ 3D / 2D", "⇄ 3D / 2D");
            string curStyle = _physicalKeycaps
                ? T("3D Physical Keycaps", "3D 实体机械键帽")
                : T("2D Flat Panels", "2D 扁平面板");
            string nextStyle = _physicalKeycaps
                ? T("2D Flat Panels", "2D 扁平面板")
                : T("3D Physical Keycaps", "3D 实体机械键帽");
            _keyStyleBtn.ToolTip = T(
                "Swap sound keys between 3D Keycaps & 2D Flat Panels (Current: " + curStyle + " — click for " + nextStyle + ")",
                "切换音效按键样式：3D 键帽 ↔ 2D 扁平面板（当前：" + curStyle + " — 点击切换为" + nextStyle + "）");
            UpdateGhostRowLayout();
        }

        private void UpdateGhostRowLayout()
        {
            if (_ghostRow == null) return;
            bool ghostVis = _ghostBtn != null && _ghostBtn.Visibility == Visibility.Visible;
            bool swapVis = _keyStyleBtn != null && _keyStyleBtn.Visibility == Visibility.Visible;
            bool saveVis = _saveBtn != null && _saveBtn.Visibility == Visibility.Visible;
            bool dontSaveVis = _dontSaveBtn != null && _dontSaveBtn.Visibility == Visibility.Visible;
            _ghostRow.Visibility = (ghostVis || swapVis || saveVis || dontSaveVis) ? Visibility.Visible : Visibility.Collapsed;
            if (_dontSaveBtn != null)
                _dontSaveBtn.Margin = (saveVis || swapVis || ghostVis) ? new Thickness(0, 0, 4, 0) : new Thickness(0);
            if (_saveBtn != null)
                _saveBtn.Margin = (swapVis || ghostVis) ? new Thickness(0, 0, 4, 0) : new Thickness(0);
            if (_keyStyleBtn != null)
                _keyStyleBtn.Margin = ghostVis ? new Thickness(0, 0, 4, 0) : new Thickness(0);
        }

        private void UpdateGhostButtonVisual()
        {
            if (_ghostBtn == null || _ghostText == null || _ghostIcon == null) return;
            bool showBtn = !_hideGhostButton || _isGhostLocked;
            _ghostBtn.Visibility = showBtn ? Visibility.Visible : Visibility.Collapsed;

            byte frameA = IsOpaqueTheme() ? (byte)255 : (byte)Math.Round(_bgAlpha * 255);
            byte pillA = IsOpaqueTheme() ? (byte)255 : (byte)Math.Min(235, frameA + 25);
            _ghostBtn.Background = new SolidColorBrush(Color.FromArgb(pillA, _theme.KbRgb.R, _theme.KbRgb.G, _theme.KbRgb.B));
            _ghostBtn.BorderBrush = BrushFromHex(_theme.FrameBorder, 85);
            _ghostText.Foreground = BrushFromHex(_theme.MutedFg, 195);
            _ghostText.FontFamily = _appFont;
            if (_isGhostLocked)
            {
                _ghostText.Text = T("Ghost Lock (Ctrl+Alt+L)", "幽灵锁定 (Ctrl+Alt+L)");
                _ghostIcon.Data = Geometry.Parse("M3,5 L3,3.2 A2.3,2.3 0 0 1 7.6,3.2 L7.6,5 M2,5 L8.6,5 L8.6,10 L2,10 Z");
                _ghostIcon.Stroke = BrushFromHex("#FACC15");
            }
            else
            {
                _ghostText.Text = T("Ghost Lock", "幽灵锁定");
                _ghostIcon.Data = Geometry.Parse("M3,5 L3,2.5 A2.3,2.3 0 0 1 7.6,2.5 M2,5 L8.6,5 L8.6,10 L2,10 Z");
                _ghostIcon.Stroke = BrushFromHex(_theme.MutedFg, 195);
            }
            UpdateGhostRowLayout();
        }

        private void SetPinned(bool pinned, bool save)
        {
            _isPinned = pinned;
            Topmost = pinned;
            try
            {
                IntPtr hwnd = new WindowInteropHelper(this).Handle;
                if (hwnd != IntPtr.Zero)
                    SetWindowPos(hwnd, pinned ? new IntPtr(-1) : new IntPtr(-2), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010);
            }
            catch { }
            UpdatePinButtonVisual();
            if (save) SaveUiState();
        }

        private void UpdatePinButtonVisual()
        {
            if (_pinBtn == null || _pinIcon == null) return;
            _pinBtn.ToolTip = _isPinned ? T("Pinned on top — click to unpin", "已置顶 — 点击取消置顶") : T("Pin window above all others", "将窗口置顶显示");
            _pinBtn.Opacity = _isPinned ? 1.0 : 0.55;
            _pinBtn.BorderBrush = _isPinned ? BrushFromHex("#EF4444", 220) : BrushFromHex("#475569", 90);
            _pinIcon.Fill = _isPinned ? BrushFromHex("#F87171") : BrushFromHex("#CBD5E1");
        }

        private void UpdateKbToggleVisual()
        {
            if (_kbToggleBtn == null) return;
            _kbToggleBtn.ToolTip = _showKeyboard
                ? T("Hide mini keyboard", "隐藏迷你键盘")
                : T("Show mini keyboard", "显示迷你键盘");
            _kbToggleBtn.Opacity = 1.0;
            _kbToggleBtn.Foreground = _kbToggleHover ? BrushFromHex("#F1F5F9", 255) : BrushFromHex("#CBD5E1", 130);
            _kbToggleBtn.BorderBrush = _showKeyboard ? BrushFromHex(_theme.FrameBorder, 190) : BrushFromHex("#475569", 90);
        }

        private void SetKeyboardVisible(bool show, bool adjustWindowHeight)
        {
            bool changed = (_showKeyboard != show);
            _showKeyboard = show;
            _keyboardContainer.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
            if (_numpadContainer != null)
                _numpadContainer.Visibility = (show && _showNumpad) ? Visibility.Visible : Visibility.Collapsed;
            MinHeight = show ? 225 : 145;

            UpdateKbToggleVisual();

            if (adjustWindowHeight)
            {
                if (changed)
                {
                    if (!show)
                        Height = Math.Max(MinHeight, Height - KeyboardHeightDelta);
                    else
                        Height = Height + KeyboardHeightDelta;
                }
                SaveUiState();
            }
        }

        private void RefreshAllVisuals()
        {
            foreach (var item in _items)
                item.Card.Opacity = 1.0;

            RefreshKeyboard();
        }

        private string FormatFullVkName(int vk)
        {
            if (vk >= 48 && vk <= 57) return ((char)vk).ToString();
            if (vk >= 65 && vk <= 90) return ((char)vk).ToString();
            if (vk >= 96 && vk <= 105) return T("Numpad ", "小键盘 ") + (vk - 96);
            if (vk >= 112 && vk <= 135) return "F" + (vk - 111);
            switch (vk)
            {
                case 8: return T("Backspace", "退格键");
                case 9: return T("Tab", "制表键");
                case 13: return T("Enter", "回车键");
                case 19: return T("Pause", "暂停键");
                case 20: return T("Caps Lock", "大写锁定");
                case 27: return T("Escape", "退出键");
                case 32: return T("Space", "空格键");
                case 33: return T("Page Up", "上翻页");
                case 34: return T("Page Down", "下翻页");
                case 35: return T("End", "行尾键");
                case 36: return T("Home", "行首键");
                case 37: return T("Left Arrow", "左方向键");
                case 38: return T("Up Arrow", "上方向键");
                case 39: return T("Right Arrow", "右方向键");
                case 40: return T("Down Arrow", "下方向键");
                case 44: return T("Print Screen", "截屏键");
                case 45: return T("Insert", "插入键");
                case 46: return T("Delete", "删除键");
                case 91:
                case 92: return "Windows";
                case 106: return T("Numpad *", "小键盘 *");
                case 107: return T("Numpad +", "小键盘 +");
                case 109: return T("Numpad -", "小键盘 -");
                case 110: return T("Numpad .", "小键盘 .");
                case 111: return T("Numpad /", "小键盘 /");
                case 144: return T("Num Lock", "数字锁定");
                case 145: return T("Scroll Lock", "滚动锁定");
                default: return SoundboardLibrary.VkToReadableName(vk);
            }
        }

        private string FormatFullKeyCombo(KeybindItem item)
        {
            if (item == null) return "";
            string ctrlLbl = T("Ctrl", "Ctrl");
            string shiftLbl = T("Shift", "Shift");
            if (item.RawKeys != null && item.RawKeys.Length > 0)
            {
                var mods = new List<string>();
                var prims = new List<string>();
                foreach (int k in item.RawKeys)
                {
                    if (k == 17 || k == 162 || k == 163) { if (!mods.Contains(ctrlLbl)) mods.Add(ctrlLbl); }
                    else if (k == 16 || k == 160 || k == 161) { if (!mods.Contains(shiftLbl)) mods.Add(shiftLbl); }
                    else if (k == 18 || k == 164 || k == 165) { if (!mods.Contains("Alt")) mods.Add("Alt"); }
                    else prims.Add(FormatFullVkName(k));
                }
                if (mods.Count > 0 || prims.Count > 0)
                    return string.Join(" + ", mods.Concat(prims));
            }

            string raw = !string.IsNullOrWhiteSpace(item.DisplayKey) ? item.DisplayKey : (item.ShortKey ?? "");
            if (string.IsNullOrWhiteSpace(raw)) return "";
            var parts = raw.Split(new[] { '+' }, StringSplitOptions.RemoveEmptyEntries);
            var expanded = new List<string>();
            foreach (string p in parts)
            {
                string tok = p.Trim();
                string up = tok.ToUpperInvariant();
                if (up == "C" || up == "CTL" || up == "CTRL") expanded.Add(ctrlLbl);
                else if (up == "S" || up == "SHF" || up == "SHIFT") expanded.Add(shiftLbl);
                else if (up == "A" || up == "ALT") expanded.Add("Alt");
                else if (up == "PRNT" || up == "PRT" || up == "PRTSC" || up == "PRTSCN" || up == "SYS REQ" || up == "SYSREQ") expanded.Add(T("Print Screen", "截屏键"));
                else if (up == "PGUP" || up == "PG UP") expanded.Add(T("Page Up", "上翻页"));
                else if (up == "PGDN" || up == "PG DN") expanded.Add(T("Page Down", "下翻页"));
                else if (up == "INS") expanded.Add(T("Insert", "插入键"));
                else if (up == "DEL") expanded.Add(T("Delete", "删除键"));
                else if (up == "BKSP" || up == "BS") expanded.Add(T("Backspace", "退格键"));
                else if (up == "ESC") expanded.Add(T("Escape", "退出键"));
                else if (up == "UP") expanded.Add(T("Up Arrow", "上方向键"));
                else if (up == "DOWN") expanded.Add(T("Down Arrow", "下方向键"));
                else if (up == "LEFT") expanded.Add(T("Left Arrow", "左方向键"));
                else if (up == "RIGHT") expanded.Add(T("Right Arrow", "右方向键"));
                else if (up == "CAPS") expanded.Add(T("Caps Lock", "大写锁定"));
                else if (up == "SCRLK") expanded.Add(T("Scroll Lock", "滚动锁定"));
                else expanded.Add(tok);
            }
            return string.Join(" + ", expanded);
        }

        private void SetHoveredComboItem(KeybindItem item)
        {
            if (_hoverPeekTimer != null) _hoverPeekTimer.Stop();
            _hoverPeekHidden = false;
            _hoverPeekVisibleCycles = 0;

            _hoveredCardItem = item;
            _hoveredComboVks.Clear();
            _hoveredComboGroup = item != null ? (item.ModifierGroup ?? "") : "";
            if (item != null && item.RawKeys != null)
            {
                foreach (int k in item.RawKeys)
                {
                    int mapped = k;
                    if (k == 17) mapped = 162;      // Generic Ctrl -> Left CTL
                    else if (k == 16) mapped = 160; // Generic Shift -> Left SHF
                    else if (k == 18) mapped = 164; // Generic Alt -> Left ALT
                    else if (k == 145) mapped = 44; // Legacy ScrollLock -> PRT
                    _hoveredComboVks.Add(mapped);
                }
            }

            if (!_hideHoverKeyOverlay && item != null && !string.IsNullOrEmpty(item.ExpandedHoverKey))
            {
                if (_hoverPeekTimer == null)
                {
                    _hoverPeekTimer = new DispatcherTimer();
                    _hoverPeekTimer.Tick += (s, e) =>
                    {
                        if (_hoveredCardItem == null || _hoveredCardItem.IsPlaying)
                        {
                            _hoverPeekTimer.Stop();
                            _hoverPeekHidden = false;
                            _hoverPeekVisibleCycles = 0;
                            return;
                        }
                        if (!_hoverPeekHidden)
                        {
                            _hoverPeekHidden = true;
                            _hoverPeekVisibleCycles++;
                            _hoverPeekTimer.Interval = TimeSpan.FromSeconds(3.0);
                        }
                        else
                        {
                            _hoverPeekHidden = false;
                            _hoverPeekTimer.Interval = TimeSpan.FromSeconds(_hoverPeekVisibleCycles < 2 ? 4.0 : 5.0);
                        }
                        ApplyCardVisualState(_hoveredCardItem);
                    };
                }
                _hoverPeekTimer.Interval = TimeSpan.FromSeconds(4.0);
                _hoverPeekTimer.Start();
            }

            RefreshKeyboard();
        }

        private void RefreshKeyboard()
        {
            bool opaque = IsOpaqueTheme();
            bool numLockOn = IsNumLockOn();
            bool isShiftHover = string.Equals(_hoveredComboGroup, "SHIFT", StringComparison.OrdinalIgnoreCase);
            bool isCtrlHover = string.Equals(_hoveredComboGroup, "CTRL", StringComparison.OrdinalIgnoreCase);

            foreach (var kv in _kbKeys.Values.Concat(_numpadKeys.Values))
            {
                bool isHeld = kv.Vk > 0 && _pressedVks.Contains(kv.Vk);
                bool isComboHover = kv.Vk > 0 && _hoveredComboVks.Contains(kv.Vk);
                bool isNumLockKey = (kv.Vk == 144);

                if (_legacyKeyboard)
                {
                    if (!_showKeyboardDots || isNumLockKey) kv.BindDot.Fill = Brushes.Transparent;
                    else if (kv.HasCtrlBind && kv.HasShiftBind) kv.BindDot.Fill = BrushFromHex("#FDE047", 230);
                    else if (kv.HasCtrlBind) kv.BindDot.Fill = BrushFromHex("#A3E635", 220);
                    else if (kv.HasShiftBind) kv.BindDot.Fill = BrushFromHex("#38BDF8", 220);
                    else kv.BindDot.Fill = Brushes.Transparent;

                    if (isHeld && _fullGlowKeyboard)
                    {
                        kv.Border.Background = GradBrush(Color.FromArgb(250, 163, 230, 53), Color.FromArgb(250, 101, 163, 13), 35.0);
                        kv.Text.Foreground = BrushFromHex("#0F1A0D", 255);
                        kv.Border.BorderBrush = BrushFromHex("#ECFCCB", 255);
                        kv.Border.BorderThickness = new Thickness(1.5);
                        kv.Border.Effect = new DropShadowEffect { Color = Color.FromRgb(163, 230, 53), BlurRadius = 9, ShadowDepth = 0, Opacity = 0.85 };
                        continue;
                    }

                    if (isComboHover)
                    {
                        if (_fullGlowKeyboard)
                        {
                            kv.Border.Background = isShiftHover ? BrushFromHex("#1A3A4A", 250) : BrushFromHex("#3F6212", 250);
                            kv.Text.Foreground = isShiftHover ? BrushFromHex("#BAE6FD", 255) : BrushFromHex("#ECFCCB", 255);
                        }
                        else
                        {
                            kv.Border.Background = BlendHex(kv.IsModifier ? "#1F281E" : "#263024", "#84A36E", 0.42, 250);
                            kv.Text.Foreground = BrushFromHex("#ECFCCB", 255);
                        }
                    }
                    else
                    {
                        kv.Border.Background = kv.IsModifier ? BrushFromHex("#1F281E", 245) : BrushFromHex("#263024", 245);
                        kv.Text.Foreground = kv.IsModifier ? BrushFromHex("#9BC27B", 245) : BrushFromHex("#C4E0A8", 245);
                    }
                    kv.Border.Effect = null;

                    if (isHeld)
                    {
                        kv.Border.BorderBrush = BrushFromHex("#ECFCCB", 255);
                        kv.Border.BorderThickness = new Thickness(1.6);
                    }
                    else if (isComboHover && _fullGlowKeyboard)
                    {
                        kv.Border.BorderBrush = isShiftHover ? BrushFromHex("#38BDF8", 245) : BrushFromHex("#A3E635", 245);
                        kv.Border.BorderThickness = new Thickness(1.2);
                    }
                    else if (isNumLockKey && numLockOn)
                    {
                        kv.Border.BorderBrush = BrushFromHex("#A3E635", 230);
                        kv.Border.BorderThickness = new Thickness(1.1);
                    }
                    else
                    {
                        kv.Border.BorderBrush = BrushFromHex("#58704B", 205);
                        kv.Border.BorderThickness = new Thickness(0.9, 0.9, 1.2, 1.6);
                    }
                    continue;
                }

                if (_dosKeyboard)
                {
                    if (!_showKeyboardDots || isNumLockKey) kv.BindDot.Fill = Brushes.Transparent;
                    else if (kv.HasCtrlBind && kv.HasShiftBind) kv.BindDot.Fill = BrushFromHex("#D97706", 240);
                    else if (kv.HasCtrlBind) kv.BindDot.Fill = BrushFromHex("#0284C7", 235);
                    else if (kv.HasShiftBind) kv.BindDot.Fill = BrushFromHex("#9333EA", 235);
                    else kv.BindDot.Fill = Brushes.Transparent;

                    if (isHeld && _fullGlowKeyboard)
                    {
                        kv.Border.Background = GradBrush(Color.FromArgb(255, 251, 191, 36), Color.FromArgb(255, 217, 119, 6), 35.0);
                        kv.Text.Foreground = BrushFromHex("#1A1308", 255);
                        kv.Border.BorderBrush = BrushFromHex("#FEF3C7", 255);
                        kv.Border.BorderThickness = new Thickness(1.4);
                        kv.Border.Effect = new DropShadowEffect { Color = Color.FromRgb(245, 158, 11), BlurRadius = 9, ShadowDepth = 0, Opacity = 0.85 };
                        continue;
                    }

                    if (isComboHover)
                    {
                        if (_fullGlowKeyboard)
                        {
                            kv.Border.Background = isShiftHover ? BrushFromHex("#7E22CE", 245) : (isCtrlHover ? BrushFromHex("#0369A1", 245) : BrushFromHex("#B45309", 245));
                            kv.Text.Foreground = Brushes.White;
                        }
                        else
                        {
                            kv.Border.Background = BrushFromHex(kv.IsModifier ? "#A89E8B" : "#D9CEB8", 252);
                            kv.Text.Foreground = BrushFromHex("#141210", 255);
                        }
                    }
                    else
                    {
                        kv.Border.Background = kv.IsModifier ? BrushFromHex("#C2BBA9", 250) : BrushFromHex("#EFEAE0", 252);
                        kv.Text.Foreground = BrushFromHex("#22201C", 245);
                    }
                    kv.Border.Effect = null;

                    if (isHeld)
                    {
                        kv.Border.BorderBrush = BrushFromHex("#1E3A8A", 255);
                        kv.Border.BorderThickness = new Thickness(1.6);
                    }
                    else if (isComboHover && _fullGlowKeyboard)
                    {
                        kv.Border.BorderBrush = isShiftHover ? BrushFromHex("#C084FC", 250) : (isCtrlHover ? BrushFromHex("#38BDF8", 250) : BrushFromHex("#F59E0B", 250));
                        kv.Border.BorderThickness = new Thickness(1.2);
                    }
                    else if (isNumLockKey && numLockOn)
                    {
                        kv.Border.BorderBrush = BrushFromHex("#16A34A", 240);
                        kv.Border.BorderThickness = new Thickness(1.0, 1.0, 1.4, 1.8);
                    }
                    else
                    {
                        kv.Border.BorderBrush = BrushFromHex("#8D8576", 225);
                        kv.Border.BorderThickness = new Thickness(0.8, 0.8, 1.4, 2.0);
                    }
                    continue;
                }

                if (!_showKeyboardDots || isNumLockKey) kv.BindDot.Fill = Brushes.Transparent;
                else if (kv.HasCtrlBind && kv.HasShiftBind) kv.BindDot.Fill = BrushFromHex(_theme.BothDot, 210);
                else if (kv.HasCtrlBind) kv.BindDot.Fill = BrushFromHex(_theme.CtrlDot, 200);
                else if (kv.HasShiftBind) kv.BindDot.Fill = BrushFromHex(_theme.ShiftDot, 200);
                else kv.BindDot.Fill = Brushes.Transparent;

                if (isHeld && _fullGlowKeyboard)
                {
                    kv.Border.Background = GradBrush(_theme.HeldGrad1, _theme.HeldGrad2, 35.0);
                    kv.Text.Foreground = BrushFromHex(_theme.HeldFg, 255);
                    kv.Border.BorderBrush = BrushFromHex(_theme.HeldBorder, 255);
                    kv.Border.BorderThickness = new Thickness(1.4);
                    kv.Border.Effect = new DropShadowEffect { Color = _theme.HeldGlow, BlurRadius = 10, ShadowDepth = 0, Opacity = 0.88 };
                    continue;
                }

                if (isComboHover)
                {
                    if (_fullGlowKeyboard)
                    {
                        string hBg = isShiftHover ? _theme.KeyHintShiftBg : (isCtrlHover ? _theme.KeyHintCtrlBg : _theme.OtherBadgeBg);
                        string hFg = isShiftHover ? _theme.KeyHintShiftFg : (isCtrlHover ? _theme.KeyHintCtrlFg : _theme.OtherBadgeFg);
                        kv.Border.Background = BrushFromHex(hBg, opaque ? (byte)255 : (byte)242);
                        kv.Text.Foreground = BrushFromHex(hFg, 255);
                    }
                    else
                    {
                        kv.Border.Background = BlendHex(_theme.KeyIdleBg, _theme.KbBorder, opaque ? 0.42 : 0.34, opaque ? (byte)255 : (byte)242);
                        kv.Text.Foreground = BrushFromHex("#FFFFFF", 255);
                    }
                }
                else
                {
                    kv.Border.Background = BrushFromHex(_theme.KeyIdleBg, opaque ? (byte)255 : (byte)225);
                    kv.Text.Foreground = (isNumLockKey && numLockOn) ? BrushFromHex(_theme.TitleFg, 255) : BrushFromHex(_theme.KeyIdleFg);
                }
                kv.Border.Effect = null;

                if (isHeld)
                {
                    kv.Border.BorderBrush = BrushFromHex(_theme.TitleFg, 245);
                    kv.Border.BorderThickness = new Thickness(1.5);
                }
                else if (isComboHover && _fullGlowKeyboard)
                {
                    string hBd = isShiftHover ? _theme.KeyHintShiftBorder : (isCtrlHover ? _theme.KeyHintCtrlBorder : _theme.OtherBorder);
                    kv.Border.BorderBrush = BrushFromHex(hBd, 245);
                    kv.Border.BorderThickness = new Thickness(1.2);
                }
                else if (isNumLockKey && numLockOn)
                {
                    kv.Border.BorderBrush = BrushFromHex(_theme.KbBorder, 215);
                    kv.Border.BorderThickness = new Thickness(1.1);
                }
                else
                {
                    kv.Border.BorderBrush = BrushFromHex(_theme.KeyIdleBorder, 170);
                    kv.Border.BorderThickness = new Thickness(1);
                }
            }

            if (_numLockLed != null)
            {
                if (numLockOn)
                    _numLockLed.Fill = _legacyKeyboard ? BrushFromHex("#ECFCCB", 255) : (_dosKeyboard ? BrushFromHex("#16A34A", 255) : BrushFromHex(_theme.DotRunning, 255));
                else
                    _numLockLed.Fill = _legacyKeyboard ? BrushFromHex("#3A4B34", 150) : (_dosKeyboard ? BrushFromHex("#8D8576", 170) : BrushFromHex(_theme.KeyIdleBorder, 130));
            }
        }

        private void SetupWatchersAndHooks()
        {
            _kbHook = new GlobalKeyboardHook();
            _kbHook.KeyDown += vk =>
            {
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    if (_isCapturingHotkey || _isBooting) return;

                    bool newlyPressed = _pressedVks.Add(vk);
                    if (!newlyPressed) return;
                    if (IsCtrlWheelLocked())
                    {
                        RefreshAllVisuals();
                        return;
                    }

                    string curCombo = NormalizeCombo(_pressedVks);

                    // Global Show/Hide HUD toggle: Ctrl + Alt + H (72)
                    if (curCombo == "72+ALT+CTRL")
                    {
                        ToggleVisibility();
                        return;
                    }

                    // Global Ghost/Game Lock toggle: Ctrl + Alt + L (76)
                    if (curCombo == "76+ALT+CTRL")
                    {
                        SetGhostLocked(!_isGhostLocked);
                        return;
                    }

                    if (!string.IsNullOrEmpty(_stopComboKey) && curCombo == _stopComboKey)
                    {
                        if (IsHudFocusedOrPinned() || _audioEngine.IsPlaying)
                            StopAllPlayback();
                        return;
                    }

                    if (IsHudFocusedOrPinned())
                    {
                        List<KeybindItem> matches;
                        if (_comboLookup.TryGetValue(curCombo, out matches) && matches.Count > 0)
                        {
                            PlayKeybindItem(matches[0]);
                            return;
                        }
                    }
                    RefreshAllVisuals();
                }));
            };
            _kbHook.KeyUp += vk =>
            {
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    _pressedVks.Remove(vk);
                    if (vk == 162 || vk == 17) CheckCtrlWheelDisengage(true);
                    if (!_isCapturingHotkey) RefreshAllVisuals();
                }));
            };
            _kbHook.Start();

            _playTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
            _playTimer.Tick += (s, e) =>
            {
                DateTime now = DateTime.UtcNow;
                bool changed = false;

                var playing = _items.Where(i => i.IsPlaying).ToList();
                if (playing.Count == 0)
                {
                    _playTimer.Stop();
                    return;
                }

                bool engineActive = _audioEngine.IsPlaying;

                foreach (var it in playing)
                {
                    double elapsedMs = (now - it.PlayStartUtc).TotalMilliseconds;
                    if (it.PlayingCappedLength && it.ActivePlayCapMs > 50.0 && elapsedMs >= it.ActivePlayCapMs)
                    {
                        StopAllPlayback();
                        return;
                    }
                    double targetMs = (it.PlayingCappedLength && it.ActivePlayCapMs > 50.0)
                        ? it.ActivePlayCapMs
                        : Math.Max(300.0, it.DurationMs);
                    double pct = Math.Min(1.0, Math.Max(0.0, elapsedMs / Math.Max(100.0, targetMs)));
                    double cardW = it.Card.ActualWidth;
                    if (_disableProgressBar)
                    {
                        it.ProgressFill.Visibility = Visibility.Collapsed;
                        it.ProgressFill.Width = 0;
                    }
                    else if (cardW > 10)
                    {
                        double fullW = (it.IsPhysicalKeycap && it.KeycapDish != null && it.KeycapDish.ActualWidth > 6)
                            ? Math.Max(0, it.KeycapDish.ActualWidth - 1.7)
                            : Math.Max(0, cardW - 2.0);
                        it.ProgressFill.Width = fullW * pct;
                    }

                    bool engineFinished = !engineActive && elapsedMs > 250.0;
                    bool safetyTimeout = now >= it.ExpectedEndUtc.AddSeconds(2.5) && !engineActive;

                    if (engineFinished || safetyTimeout)
                    {
                        StopPlayingItem(it);
                        changed = true;
                    }
                }

                if (changed) RefreshAllVisuals();
            };

            _statusTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
            _statusTimer.Tick += (s, e) => UpdateAudioStatus();
            _statusTimer.Start();
            UpdateAudioStatus();

            // Live smooth audio pulse on top-left status dot directly from our native WASAPI PCM engine
            _pulseTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(65) };
            _pulseTimer.Tick += (s, e) =>
            {
                float peak = _audioEngine.CurrentPeak;
                if (_audioEngine.IsPlaying && peak > 0.002f)
                {
                    double norm = Math.Min(1.0, Math.Pow(peak, 0.5));
                    _statusPulseRing.Stroke = BrushFromHex(_theme.DotRunning);
                    _statusPulseRing.Opacity = 0.35 + norm * 0.65;
                    double sc = 1.0 + norm * 0.48;
                    _statusPulseScale.ScaleX = sc;
                    _statusPulseScale.ScaleY = sc;
                }
                else if (_statusPulseRing.Opacity > 0)
                {
                    _statusPulseRing.Opacity = 0;
                    _statusPulseScale.ScaleX = 1.0;
                    _statusPulseScale.ScaleY = 1.0;
                }
            };
            _pulseTimer.Start();

            _clockTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _clockTimer.Tick += (s, e) => _clockText.Text = DateTime.Now.ToString("h:mm:ss tt");
            _clockTimer.Start();
        }

        private void UpdateAudioStatus()
        {
            bool micReady = !string.IsNullOrWhiteSpace(_remoteDeviceId) && StandaloneAudioEngine.IsDeviceAvailable(_remoteDeviceId);
            _statusDot.Fill = micReady ? BrushFromHex(_theme.DotRunning) : BrushFromHex("#F59E0B");
            _statusDot.ToolTip = micReady
                ? T("Standalone Audio Ready: Headphones + Virtual Mic (click for Audio Settings)", "独立音频已就绪：耳机 + 虚拟麦克风（点击打开音频设置）")
                : T("Standalone Audio: Headphones Only — click dot for Virtual Mic Setup (VB-CABLE)", "独立音频：仅耳机模式 — 点击圆点配置虚拟麦克风 (VB-CABLE)");
        }

        private void SnugStartupHeight()
        {
            try
            {
                if (_contentStack == null) return;
                UpdateLayout();
                double availW = Math.Max(200.0, (ActualWidth > 100 ? ActualWidth : Width) - 42.0);
                _contentStack.Measure(new Size(availW, double.PositiveInfinity));
                double hdrH = _headerGrid != null ? (_headerGrid.ActualHeight + _headerGrid.Margin.Bottom) : 26.0;
                double contentH = _contentStack.DesiredSize.Height;
                double botH = _bottomGrid != null ? (_bottomGrid.ActualHeight + _bottomGrid.Margin.Top) : (_showKeyboard ? 126.0 : 52.0);
                double snugH = Math.Ceiling(hdrH + contentH + botH + 15.0);
                double maxH = Math.Max(MinHeight, SystemParameters.WorkArea.Height - 60.0);
                double targetH = Math.Max(MinHeight, Math.Min(maxH, snugH));

                if (!_hasSavedHeight)
                {
                    Height = Math.Min(targetH, Math.Max(MinHeight, 520.0));
                }
                else if (Height > targetH + 2.0)
                {
                    // Close dead space between bottom row of macros and mini keyboard on launch
                    Height = targetH;
                }
            }
            catch { }
        }

        private void LoadUiState()
        {
            try
            {
                if (!File.Exists(_uiStatePath)) return;
                var ser = new JavaScriptSerializer();
                var d = ser.DeserializeObject(File.ReadAllText(_uiStatePath, Encoding.UTF8)) as Dictionary<string, object>;
                if (d == null) return;
                if (d.ContainsKey("Language"))
                {
                    string lang = Convert.ToString(d["Language"]) ?? "en";
                    _language = (lang == "zh") ? "zh" : "en";
                }
                else if (d.ContainsKey("ChineseMode") && Convert.ToBoolean(d["ChineseMode"]))
                {
                    _language = "zh";
                }
                if (d.ContainsKey("ActiveProfile"))
                {
                    int ap = Math.Max(1, Math.Min(SoundboardLibrary.ProfileCount, Convert.ToInt32(d["ActiveProfile"])));
                    _activeProfile = ap;
                    SoundboardLibrary.ActiveProfile = ap;
                }
                if (d.ContainsKey("ShowKeyboard"))
                {
                    SetKeyboardVisible(Convert.ToBoolean(d["ShowKeyboard"]), false);
                }
                if (d.ContainsKey("Width")) Width = Math.Max(MinWidth, Convert.ToDouble(d["Width"]));
                if (d.ContainsKey("Height")) { _hasSavedHeight = true; Height = Math.Max(MinHeight, Convert.ToDouble(d["Height"])); }
                if (d.ContainsKey("Left") && d.ContainsKey("Top"))
                {
                    double l = Convert.ToDouble(d["Left"]);
                    double t = Convert.ToDouble(d["Top"]);
                    if (l >= -2000 && l <= SystemParameters.VirtualScreenWidth && t >= -500 && t <= SystemParameters.VirtualScreenHeight)
                    {
                        WindowStartupLocation = WindowStartupLocation.Manual;
                        Left = l;
                        Top = t;
                    }
                }
                if (d.ContainsKey("BgAlpha"))
                {
                    _bgAlpha = Math.Max(0.25, Math.Min(0.98, Convert.ToDouble(d["BgAlpha"])));
                    _alphaSlider.Value = _bgAlpha;
                }
                if (d.ContainsKey("CardFontScale"))
                {
                    double rawScale = Math.Max(0.75, Math.Min(1.45, Convert.ToDouble(d["CardFontScale"])));
                    _cardFontScale = Math.Round(rawScale / 0.05) * 0.05;
                    _fontScaleSlider.Value = _cardFontScale;
                }
                if (d.ContainsKey("IsPinned"))
                {
                    SetPinned(Convert.ToBoolean(d["IsPinned"]), false);
                }
                if (d.ContainsKey("ClickToPlay"))
                {
                    SetClickToPlay(Convert.ToBoolean(d["ClickToPlay"]), false);
                }
                if (d.ContainsKey("AssignedImportFolder"))
                {
                    _assignedImportFolder = Convert.ToString(d["AssignedImportFolder"]) ?? "";
                }
                if (d.ContainsKey("LocalDeviceId"))
                {
                    _localDeviceId = Convert.ToString(d["LocalDeviceId"]) ?? "";
                }
                if (d.ContainsKey("RemoteDeviceId"))
                {
                    _remoteDeviceId = Convert.ToString(d["RemoteDeviceId"]) ?? "";
                }
                if (d.ContainsKey("RemoteDeviceConfigured"))
                {
                    _remoteDeviceConfigured = Convert.ToBoolean(d["RemoteDeviceConfigured"]);
                }
                if (d.ContainsKey("LocalVolume"))
                {
                    _localVolume = Math.Max(0.0, Math.Min(1.0, Convert.ToDouble(d["LocalVolume"])));
                }
                if (d.ContainsKey("RemoteVolume"))
                {
                    _remoteVolume = Math.Max(0.0, Math.Min(2.0, Convert.ToDouble(d["RemoteVolume"])));
                }
                if (d.ContainsKey("AutoLevelMic"))
                {
                    _autoLevelMic = Convert.ToBoolean(d["AutoLevelMic"]);
                }
                if (d.ContainsKey("PressSameKeyToStop"))
                {
                    _pressSameKeyToStop = Convert.ToBoolean(d["PressSameKeyToStop"]);
                }
                if (d.ContainsKey("HideCardText"))
                {
                    _hideCardText = Convert.ToBoolean(d["HideCardText"]);
                }
                if (d.ContainsKey("HideCardIcons"))
                {
                    _hideCardIcons = Convert.ToBoolean(d["HideCardIcons"]);
                }
                if (d.ContainsKey("HideHoverKeyOverlay"))
                {
                    _hideHoverKeyOverlay = Convert.ToBoolean(d["HideHoverKeyOverlay"]);
                }
                if (d.ContainsKey("LegacyKeyboard"))
                {
                    _legacyKeyboard = Convert.ToBoolean(d["LegacyKeyboard"]);
                }
                if (d.ContainsKey("DosKeyboard"))
                {
                    _dosKeyboard = Convert.ToBoolean(d["DosKeyboard"]);
                    if (_dosKeyboard) _legacyKeyboard = false;
                }
                if (d.ContainsKey("ShowNumpad"))
                {
                    _showNumpad = Convert.ToBoolean(d["ShowNumpad"]);
                }
                if (d.ContainsKey("ShowKeyboardDots"))
                {
                    _showKeyboardDots = Convert.ToBoolean(d["ShowKeyboardDots"]);
                }
                if (d.ContainsKey("FullGlowKeyboard"))
                {
                    _fullGlowKeyboard = Convert.ToBoolean(d["FullGlowKeyboard"]);
                }
                if (d.ContainsKey("ShatterPostLoadFx"))
                {
                    _shatterPostLoadFx = Convert.ToBoolean(d["ShatterPostLoadFx"]);
                }
                if (d.ContainsKey("SkipBootIntro"))
                {
                    _skipBootIntro = Convert.ToBoolean(d["SkipBootIntro"]);
                }
                if (d.ContainsKey("HideGhostButton"))
                {
                    _hideGhostButton = Convert.ToBoolean(d["HideGhostButton"]);
                }
                if (d.ContainsKey("HideKeyStyleButton"))
                {
                    _hideKeyStyleButton = Convert.ToBoolean(d["HideKeyStyleButton"]);
                }
                if (d.ContainsKey("CompactLayeredTiles"))
                {
                    _compactLayeredTiles = Convert.ToBoolean(d["CompactLayeredTiles"]);
                }
                if (d.ContainsKey("PhysicalKeycaps"))
                {
                    _physicalKeycaps = Convert.ToBoolean(d["PhysicalKeycaps"]);
                    if (_physicalKeycaps) _compactLayeredTiles = false;
                }
                if (d.ContainsKey("DisableProgressBar"))
                {
                    _disableProgressBar = Convert.ToBoolean(d["DisableProgressBar"]);
                }
                if (d.ContainsKey("ClassicTimerBar"))
                {
                    _classicTimerBar = Convert.ToBoolean(d["ClassicTimerBar"]);
                }
                if (d.ContainsKey("ClassicGlassyActive"))
                {
                    _classicGlassyActive = Convert.ToBoolean(d["ClassicGlassyActive"]);
                }
                if (d.ContainsKey("KeycapShapeVariant"))
                {
                    _keycapShapeVariant = Math.Max(0, Math.Min(5, Convert.ToInt32(d["KeycapShapeVariant"])));
                }
                if (d.ContainsKey("TileSizeScale"))
                {
                    _tileSizeScale = Math.Max(0.60, Math.Min(1.0, Convert.ToDouble(d["TileSizeScale"])));
                }
                if (d.ContainsKey("TileWidthScale"))
                {
                    _tileWidthScale = Math.Max(1.00, Math.Min(1.28, Convert.ToDouble(d["TileWidthScale"])));
                }
                if (d.ContainsKey("DisableTileSizeTrigger"))
                {
                    _disableTileSizeTrigger = Convert.ToBoolean(d["DisableTileSizeTrigger"]);
                }
                if (d.ContainsKey("SortByLength"))
                {
                    _sortByLength = Convert.ToBoolean(d["SortByLength"]);
                }
                if (d.ContainsKey("PinnedTopCategory"))
                {
                    _pinnedTopCategory = Convert.ToString(d["PinnedTopCategory"]) ?? "";
                }
                if (d.ContainsKey("CustomAppFontName"))
                {
                    _customAppFontName = Convert.ToString(d["CustomAppFontName"]) ?? "";
                }
                if (d.ContainsKey("MicroFitTextLayout"))
                {
                    _microFitTextLayout = Convert.ToBoolean(d["MicroFitTextLayout"]);
                }
                if (d.ContainsKey("CenterFaintIcon"))
                {
                    _centerFaintIcon = Convert.ToBoolean(d["CenterFaintIcon"]);
                }
                if (d.ContainsKey("HiddenQuickTabs"))
                {
                    var hArr = d["HiddenQuickTabs"] as object[];
                    if (hArr != null)
                    {
                        _hiddenQuickTabs.Clear();
                        foreach (var o in hArr)
                        {
                            string hn = Convert.ToString(o);
                            if (!string.IsNullOrWhiteSpace(hn)) _hiddenQuickTabs.Add(hn);
                        }
                    }
                }
                if (d.ContainsKey("ClassicKbKeycaps"))
                {
                    _classicKbKeycaps = Convert.ToBoolean(d["ClassicKbKeycaps"]);
                }
                if (d.ContainsKey("DevModeUnlocked"))
                {
                    _devModeUnlocked = Convert.ToBoolean(d["DevModeUnlocked"]);
                }
                if (d.ContainsKey("DevPanelExpanded"))
                {
                    _devPanelExpanded = Convert.ToBoolean(d["DevPanelExpanded"]);
                }
                if (d.ContainsKey("DevColorOverrides"))
                {
                    var map = d["DevColorOverrides"] as Dictionary<string, object>;
                    if (map != null)
                    {
                        _devColorOverrides.Clear();
                        _savedDevColorOverrides.Clear();
                        foreach (var kv in map)
                        {
                            string hv = Convert.ToString(kv.Value);
                            if (!string.IsNullOrWhiteSpace(hv))
                            {
                                _devColorOverrides[kv.Key] = hv;
                                _savedDevColorOverrides[kv.Key] = hv;
                            }
                        }
                    }
                }
                if (d.ContainsKey("TwistShuffleBtnEnabled")) _twistShuffleBtnEnabled = Convert.ToBoolean(d["TwistShuffleBtnEnabled"]);
                if (d.ContainsKey("TwistCrtEnabled")) _twistCrtEnabled = Convert.ToBoolean(d["TwistCrtEnabled"]);
                if (d.ContainsKey("TwistCrtActive")) _twistCrtActive = Convert.ToBoolean(d["TwistCrtActive"]);
                if (d.ContainsKey("TwistRainbowEnabled")) _twistRainbowEnabled = Convert.ToBoolean(d["TwistRainbowEnabled"]);
                if (d.ContainsKey("TwistRainbowActive")) _twistRainbowActive = Convert.ToBoolean(d["TwistRainbowActive"]);
                if (d.ContainsKey("AppFilterMode"))
                {
                    int m = Math.Max(0, Math.Min(2, Convert.ToInt32(d["AppFilterMode"])));
                    _appFilterMode = m;
                    _savedAppFilterMode = m;
                }
                if (d.ContainsKey("AllowedApps"))
                {
                    var arr = d["AllowedApps"] as object[];
                    if (arr != null)
                    {
                        _allowedApps.Clear();
                        _savedAllowedApps.Clear();
                        foreach (var o in arr)
                        {
                            string n = NormalizeAppExeName(Convert.ToString(o));
                            if (!string.IsNullOrEmpty(n)) { _allowedApps.Add(n); _savedAllowedApps.Add(n); }
                        }
                    }
                }
                if (d.ContainsKey("BlockedApps"))
                {
                    var arr = d["BlockedApps"] as object[];
                    if (arr != null)
                    {
                        _blockedApps.Clear();
                        _savedBlockedApps.Clear();
                        foreach (var o in arr)
                        {
                            string n = NormalizeAppExeName(Convert.ToString(o));
                            if (!string.IsNullOrEmpty(n)) { _blockedApps.Add(n); _savedBlockedApps.Add(n); }
                        }
                    }
                }
                if (d.ContainsKey("UseAltFont"))
                {
                    _useAltFont = Convert.ToBoolean(d["UseAltFont"]);
                }
                if (d.ContainsKey("CollapsedTabs") && d["CollapsedTabs"] is object[])
                {
                    _collapsedTabs.Clear();
                    foreach (var ct in (object[])d["CollapsedTabs"])
                    {
                        string s = Convert.ToString(ct);
                        if (!string.IsNullOrEmpty(s)) _collapsedTabs.Add(s);
                    }
                }
                if (d.ContainsKey("ThemeId"))
                {
                    var found = _themes.FirstOrDefault(t => t.Id == Convert.ToString(d["ThemeId"]));
                    if (found != null) _theme = found;
                }
            }
            catch { }
        }

        private void SaveUiState()
        {
            try
            {
                Directory.CreateDirectory(SoundboardLibrary.AppDataDir);
                var ser = new JavaScriptSerializer();
                var obj = new Dictionary<string, object>
                {
                    { "Left", Left },
                    { "Top", Top },
                    { "Width", Width },
                    { "Height", Height },
                    { "BgAlpha", _bgAlpha },
                    { "CardFontScale", _cardFontScale },
                    { "ThemeId", _theme.Id },
                    { "ShowKeyboard", _showKeyboard },
                    { "IsPinned", _isPinned },
                    { "ClickToPlay", _clickToPlay },
                    { "AssignedImportFolder", _assignedImportFolder ?? "" },
                    { "LocalDeviceId", _localDeviceId ?? "" },
                    { "RemoteDeviceId", _remoteDeviceId ?? "" },
                    { "RemoteDeviceConfigured", _remoteDeviceConfigured },
                    { "LocalVolume", Math.Round(_localVolume, 3) },
                    { "RemoteVolume", Math.Round(_remoteVolume, 3) },
                    { "AutoLevelMic", _autoLevelMic },
                    { "PressSameKeyToStop", _pressSameKeyToStop },
                    { "HideCardText", _hideCardText },
                    { "HideCardIcons", _hideCardIcons },
                    { "HideHoverKeyOverlay", _hideHoverKeyOverlay },
                    { "LegacyKeyboard", _legacyKeyboard },
                    { "DosKeyboard", _dosKeyboard },
                    { "ShowNumpad", _showNumpad },
                    { "ShowKeyboardDots", _showKeyboardDots },
                    { "FullGlowKeyboard", _fullGlowKeyboard },
                    { "ShatterPostLoadFx", _shatterPostLoadFx },
                    { "SkipBootIntro", _skipBootIntro },
                    { "HideGhostButton", _hideGhostButton },
                    { "HideKeyStyleButton", _hideKeyStyleButton },
                    { "CompactLayeredTiles", _compactLayeredTiles },
                    { "PhysicalKeycaps", _physicalKeycaps },
                    { "DisableProgressBar", _disableProgressBar },
                    { "ClassicTimerBar", _classicTimerBar },
                    { "ClassicGlassyActive", _classicGlassyActive },
                    { "KeycapShapeVariant", _keycapShapeVariant },
                    { "TileSizeScale", Math.Round(_tileSizeScale, 2) },
                    { "TileWidthScale", Math.Round(_tileWidthScale, 2) },
                    { "DisableTileSizeTrigger", _disableTileSizeTrigger },
                    { "SortByLength", _sortByLength },
                    { "PinnedTopCategory", _pinnedTopCategory ?? "" },
                    { "CustomAppFontName", _customAppFontName ?? "" },
                    { "MicroFitTextLayout", _microFitTextLayout },
                    { "CenterFaintIcon", _centerFaintIcon },
                    { "HiddenQuickTabs", _hiddenQuickTabs.ToArray() },
                    { "ClassicKbKeycaps", _classicKbKeycaps },
                    { "DevModeUnlocked", _devModeUnlocked },
                    { "DevPanelExpanded", _devPanelExpanded },
                    { "DevColorOverrides", _savedDevColorOverrides },
                    { "TwistShuffleBtnEnabled", _twistShuffleBtnEnabled },
                    { "TwistCrtEnabled", _twistCrtEnabled },
                    { "TwistCrtActive", _twistCrtActive },
                    { "TwistRainbowEnabled", _twistRainbowEnabled },
                    { "TwistRainbowActive", _twistRainbowActive },
                    { "AppFilterMode", _savedAppFilterMode },
                    { "AllowedApps", _savedAllowedApps.ToArray() },
                    { "BlockedApps", _savedBlockedApps.ToArray() },
                    { "UseAltFont", _useAltFont },
                    { "Language", _language },
                    { "ChineseMode", _chineseMode },
                    { "ActiveProfile", _activeProfile },
                    { "CollapsedTabs", _collapsedTabs.ToArray() }
                };
                File.WriteAllText(_uiStatePath, ser.Serialize(obj), new UTF8Encoding(false));
            }
            catch { }
        }
    }

    public static class Program
    {
        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [STAThread]
        public static void Main(string[] args)
        {
            bool createdNew;
            using (var mutex = new Mutex(true, "Local\\KeyHUD_SingleInstance_Mutex", out createdNew))
            {
                if (!createdNew)
                {
                    foreach (var p in Process.GetProcessesByName("KeyHUD"))
                    {
                        if (p.MainWindowHandle != IntPtr.Zero)
                        {
                            ShowWindow(p.MainWindowHandle, 9);
                            SetForegroundWindow(p.MainWindowHandle);
                            break;
                        }
                    }
                    return;
                }

                var app = new Application();
                app.ShutdownMode = ShutdownMode.OnMainWindowClose;
                bool skipSplash = args != null && args.Any(a => string.Equals(a, "--nosplash", StringComparison.OrdinalIgnoreCase));
                var win = new HudWindow(!skipSplash);
                app.MainWindow = win;
                app.Run(win);
            }
        }
    }
}
