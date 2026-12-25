using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Xml;

namespace KeyHUD
{
    public class SoundEntry
    {
        public int Id;
        public string Name;
        public string Path;
        public int[] Hotkeys;
        public string HotkeySequence;
        public double Volume = 1.0;
        public double DoubleClickLengthSec = 0.0; // 0 = full length; >0 = saved double-click duration cap in seconds
    }

    public class SoundTab
    {
        public int Id;
        public string Name;
        public string Path;
        public List<SoundEntry> Sounds = new List<SoundEntry>();
    }

    public class SoundboardData
    {
        public int NextSoundId = 1;
        public int[] StopHotkey = new[] { 160, 8 }; // Left Shift + Backspace
        public List<SoundTab> Tabs = new List<SoundTab>();
    }

    public class ImportSummary
    {
        public bool SourceFound;
        public int AddedCount;
        public int FixedConflicts;
        public int SkippedLarge;
        public string SourceLabel;
        public string Error;
    }

    public static class SoundboardLibrary
    {
        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        public class MacroCandidate
        {
            public int[] Keys;
            public uint WinMod;
            public uint Vk;
            public string Label;
        }

        public static readonly string AppDataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "KeyHUD");
        public static readonly string LegacyAppDataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SounduxKeyHUD");
        public static readonly string LegacySounduxDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Soundux");
        public static readonly string LegacySounduxConfig = Path.Combine(LegacySounduxDir, "config.json");
        public const int ProfileCount = 4;
        private static int _activeProfile = 1;
        public static int ActiveProfile
        {
            get { return _activeProfile; }
            set { _activeProfile = Math.Max(1, Math.Min(ProfileCount, value)); }
        }

        public static string GetProfileDir(int slot)
        {
            int clamped = Math.Max(1, Math.Min(ProfileCount, slot));
            return clamped == 1 ? AppDataDir : Path.Combine(AppDataDir, "profiles", clamped.ToString(CultureInfo.InvariantCulture));
        }

        public static string SoundboardPath { get { return Path.Combine(GetProfileDir(_activeProfile), "soundboard.json"); } }
        public static string SyncStatePath { get { return Path.Combine(GetProfileDir(_activeProfile), "sync_state.json"); } }

        public static int CountProfileSounds(int slot)
        {
            try
            {
                string sbPath = Path.Combine(GetProfileDir(slot), "soundboard.json");
                if (!File.Exists(sbPath)) return 0;
                var ser = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
                var root = ser.DeserializeObject(File.ReadAllText(sbPath, new UTF8Encoding(false))) as Dictionary<string, object>;
                if (root == null || !root.ContainsKey("tabs")) return 0;
                var tabsObj = root["tabs"] as object[];
                if (tabsObj == null) return 0;
                int total = 0;
                foreach (var tObj in tabsObj.OfType<Dictionary<string, object>>())
                {
                    var soundsObj = tObj.ContainsKey("sounds") ? tObj["sounds"] as object[] : null;
                    if (soundsObj != null) total += soundsObj.Length;
                }
                return total;
            }
            catch { return 0; }
        }

        public static void CloneProfile(int fromSlot, int toSlot)
        {
            int src = Math.Max(1, Math.Min(ProfileCount, fromSlot));
            int dst = Math.Max(1, Math.Min(ProfileCount, toSlot));
            if (src == dst) return;
            string srcDir = GetProfileDir(src);
            string dstDir = GetProfileDir(dst);
            Directory.CreateDirectory(dstDir);
            string[] files = { "soundboard.json", "keyhud_icons.json", "keyhud_labels.json", "sync_state.json" };
            foreach (string fn in files)
            {
                string sPath = Path.Combine(srcDir, fn);
                string dPath = Path.Combine(dstDir, fn);
                try
                {
                    if (File.Exists(sPath)) File.Copy(sPath, dPath, true);
                    else if (File.Exists(dPath)) File.Delete(dPath);
                }
                catch { }
            }
        }

        public static void ClearProfile(int slot)
        {
            string dir = GetProfileDir(slot);
            string[] files = { "soundboard.json", "keyhud_icons.json", "keyhud_labels.json", "sync_state.json" };
            foreach (string fn in files)
            {
                string fp = Path.Combine(dir, fn);
                try { if (File.Exists(fp)) File.Delete(fp); } catch { }
            }
        }

        public static string ResolveDefaultSoundsDir()
        {
            // Keep existing C:\sounds seamlessly on PCs that already have it; otherwise use portable Sounds\ beside exe
            if (Directory.Exists(@"C:\sounds")) return @"C:\sounds";
            string exeDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) ?? ".";
            string portable = Path.Combine(exeDir, "Sounds");
            try { Directory.CreateDirectory(portable); } catch { }
            return portable;
        }

        public static string ResolveCustomIconsDir()
        {
            string soundsDir = ResolveDefaultSoundsDir();
            string dir = Path.Combine(soundsDir, "Custom Icons");
            try { Directory.CreateDirectory(dir); } catch { }
            return dir;
        }

        public static string ResolveBackupsDir()
        {
            string soundsDir = ResolveDefaultSoundsDir();
            string dir = Path.Combine(soundsDir, "Backups");
            try { Directory.CreateDirectory(dir); } catch { }
            return dir;
        }

        public static bool IsAudioFile(string path)
        {
            string ext = Path.GetExtension(path);
            return string.Equals(ext, ".mp3", StringComparison.OrdinalIgnoreCase)
                || string.Equals(ext, ".wav", StringComparison.OrdinalIgnoreCase)
                || string.Equals(ext, ".m4a", StringComparison.OrdinalIgnoreCase)
                || string.Equals(ext, ".aac", StringComparison.OrdinalIgnoreCase)
                || string.Equals(ext, ".wma", StringComparison.OrdinalIgnoreCase)
                || string.Equals(ext, ".flac", StringComparison.OrdinalIgnoreCase);
        }

        public static bool IsWinHotkeyFree(uint mod, uint vk)
        {
            const int probeId = 0x5B47;
            bool ok = RegisterHotKey(IntPtr.Zero, probeId, mod | 0x4000u, vk);
            if (ok) { UnregisterHotKey(IntPtr.Zero, probeId); return true; }
            return false;
        }

        public static string NormCombo(IEnumerable<int> keys)
        {
            if (keys == null) return "";
            var set = new HashSet<string>();
            foreach (int k in keys)
            {
                if (k == 16 || k == 160 || k == 161) set.Add("SHIFT");
                else if (k == 17 || k == 162 || k == 163) set.Add("CTRL");
                else if (k == 18 || k == 164 || k == 165) set.Add("ALT");
                else set.Add(k.ToString(CultureInfo.InvariantCulture));
            }
            var list = set.ToList();
            list.Sort(StringComparer.Ordinal);
            return string.Join("+", list);
        }

        public static string FormatKeySequence(int[] keys)
        {
            if (keys == null || keys.Length == 0) return "";
            var mods = new List<string>();
            var prims = new List<string>();
            foreach (int k in keys)
            {
                if (k == 17 || k == 162 || k == 163) { if (!mods.Contains("Ctrl")) mods.Add("Ctrl"); }
                else if (k == 16 || k == 160 || k == 161) { if (!mods.Contains("Shift")) mods.Add("Shift"); }
                else if (k == 18 || k == 164 || k == 165) { if (!mods.Contains("Alt")) mods.Add("Alt"); }
                else prims.Add(VkToReadableName(k));
            }
            return string.Join(" + ", mods.Concat(prims));
        }

        public static string VkToReadableName(int vk)
        {
            if (vk >= 48 && vk <= 57) return ((char)vk).ToString();
            if (vk >= 65 && vk <= 90) return ((char)vk).ToString();
            if (vk >= 112 && vk <= 123) return "F" + (vk - 111);
            switch (vk)
            {
                case 8: return "Backspace";
                case 9: return "Tab";
                case 13: return "Enter";
                case 27: return "Esc";
                case 32: return "Space";
                case 33: return "Page Up";
                case 34: return "Page Down";
                case 35: return "End";
                case 36: return "Home";
                case 37: return "Left";
                case 38: return "Up";
                case 39: return "Right";
                case 40: return "Down";
                case 44: return "Print Screen";
                case 45: return "Insert";
                case 46: return "Delete";
                case 145: return "Scroll Lock";
                case 186: return ";";
                case 187: return "=";
                case 188: return ",";
                case 189: return "-";
                case 190: return ".";
                case 191: return "/";
                case 192: return "`";
                case 219: return "[";
                case 220: return "\\";
                case 221: return "]";
                case 222: return "'";
                default: return "Key" + vk;
            }
        }

        public static List<MacroCandidate> BuildMacroPool()
        {
            var pool = new List<MacroCandidate>();
            var added = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            Action<int, uint, int, string> add = (modVk, winMod, vk, label) =>
            {
                var keys = new[] { modVk, vk };
                string norm = NormCombo(keys);
                if (added.Add(norm))
                    pool.Add(new MacroCandidate { Keys = keys, WinMod = winMod, Vk = (uint)vk, Label = label });
            };

            var digits = new[] {
                Tuple.Create(49,"1"), Tuple.Create(50,"2"), Tuple.Create(51,"3"), Tuple.Create(52,"4"), Tuple.Create(53,"5"),
                Tuple.Create(54,"6"), Tuple.Create(55,"7"), Tuple.Create(56,"8"), Tuple.Create(57,"9"), Tuple.Create(48,"0")
            };
            var safeFn = new[] { Tuple.Create(120,"F9"), Tuple.Create(121,"F10"), Tuple.Create(122,"F11"), Tuple.Create(123,"F12") };
            var navSafe = new[] {
                Tuple.Create(45,"Insert"), Tuple.Create(33,"Page Up"), Tuple.Create(34,"Page Down"),
                Tuple.Create(44,"Print Screen"), Tuple.Create(36,"Home"), Tuple.Create(35,"End")
            };
            var ctrlSafeLetters = new[] {
                Tuple.Create(81,"Q"), Tuple.Create(85,"U"), Tuple.Create(69,"E"), Tuple.Create(73,"I"), Tuple.Create(79,"O"),
                Tuple.Create(71,"G"), Tuple.Create(74,"J"), Tuple.Create(75,"K"), Tuple.Create(66,"B"), Tuple.Create(77,"M")
            };
            var remainingLetters = new[] {
                Tuple.Create(68,"D"), Tuple.Create(72,"H"), Tuple.Create(76,"L"), Tuple.Create(78,"N"), Tuple.Create(80,"P"),
                Tuple.Create(82,"R"), Tuple.Create(84,"T"), Tuple.Create(89,"Y"), Tuple.Create(70,"F"), Tuple.Create(87,"W"),
                Tuple.Create(83,"S"), Tuple.Create(65,"A"), Tuple.Create(90,"Z"), Tuple.Create(88,"X"), Tuple.Create(67,"C"),
                Tuple.Create(86,"V")
            };
            var allLetters = ctrlSafeLetters.Concat(remainingLetters).ToArray();
            var arrows = new[] { Tuple.Create(38,"Up"), Tuple.Create(40,"Down"), Tuple.Create(37,"Left"), Tuple.Create(39,"Right") };
            var clearPunct = new[] { Tuple.Create(219,"["), Tuple.Create(221,"]"), Tuple.Create(191,"/"), Tuple.Create(220,"\\") };

            // NOTE: Small/hard-to-read punctuation keys (- = , . ; ' `) are placed after clear symbols.
            var lastResortTinyPunct = new[] {
                Tuple.Create(189,"-"), Tuple.Create(187,"="), Tuple.Create(188,","),
                Tuple.Create(190,"."), Tuple.Create(186,";"), Tuple.Create(222,"'"),
                Tuple.Create(192,"`")
            };

            // === TIER 1: CTRL & SHIFT (0-9, F9-F12, Nav, Arrows, A-Z, & symbols exhausted FIRST) ===
            foreach (var k in digits)              add(162, 2, k.Item1, "Ctrl + " + k.Item2);
            foreach (var k in safeFn)              add(160, 4, k.Item1, "Shift + " + k.Item2);
            foreach (var k in safeFn)              add(162, 2, k.Item1, "Ctrl + " + k.Item2);
            foreach (var k in navSafe)             add(160, 4, k.Item1, "Shift + " + k.Item2);
            foreach (var k in navSafe)             add(162, 2, k.Item1, "Ctrl + " + k.Item2);
            foreach (var k in ctrlSafeLetters)     add(162, 2, k.Item1, "Ctrl + " + k.Item2);
            foreach (var k in arrows)              add(162, 2, k.Item1, "Ctrl + " + k.Item2);
            foreach (var k in arrows)              add(160, 4, k.Item1, "Shift + " + k.Item2);
            foreach (var k in clearPunct)          add(162, 2, k.Item1, "Ctrl + " + k.Item2);
            foreach (var k in clearPunct)          add(160, 4, k.Item1, "Shift + " + k.Item2);
            foreach (var k in digits)              add(160, 4, k.Item1, "Shift + " + k.Item2);
            foreach (var k in remainingLetters)    add(162, 2, k.Item1, "Ctrl + " + k.Item2);
            foreach (var k in allLetters)          add(160, 4, k.Item1, "Shift + " + k.Item2);
            foreach (var k in lastResortTinyPunct) add(162, 2, k.Item1, "Ctrl + " + k.Item2);
            foreach (var k in lastResortTinyPunct) add(160, 4, k.Item1, "Shift + " + k.Item2);

            // === TIER 2: ALT FALLBACK (ONLY used after Ctrl & Shift A-Z, 0-9, and symbols are all taken) ===
            foreach (var k in digits)              add(164, 1, k.Item1, "Alt + " + k.Item2);
            foreach (var k in safeFn)              add(164, 1, k.Item1, "Alt + " + k.Item2);
            foreach (var k in navSafe)             add(164, 1, k.Item1, "Alt + " + k.Item2);
            foreach (var k in allLetters)          add(164, 1, k.Item1, "Alt + " + k.Item2);
            foreach (var k in arrows)              add(164, 1, k.Item1, "Alt + " + k.Item2);
            foreach (var k in clearPunct)          add(164, 1, k.Item1, "Alt + " + k.Item2);
            foreach (var k in lastResortTinyPunct) add(164, 1, k.Item1, "Alt + " + k.Item2);
            return pool;
        }

        public static MacroCandidate SuggestNextFreeMacro(SoundboardData data)
        {
            var pool = BuildMacroPool();
            var used = BuildUsedMacroSet(data);
            var probeCache = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
            return SelectFreeMacro(pool, used, probeCache);
        }

        private static HashSet<string> GetObsTakenCombos()
        {
            var taken = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string obsRoot = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"obs-studio\basic");
            if (!Directory.Exists(obsRoot)) return taken;

            var map = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase) {
                {"OBS_KEY_0",48},{"OBS_KEY_1",49},{"OBS_KEY_2",50},{"OBS_KEY_3",51},{"OBS_KEY_4",52},
                {"OBS_KEY_5",53},{"OBS_KEY_6",54},{"OBS_KEY_7",55},{"OBS_KEY_8",56},{"OBS_KEY_9",57},
                {"OBS_KEY_F9",120},{"OBS_KEY_F10",121},{"OBS_KEY_F11",122},{"OBS_KEY_F12",123},
                {"OBS_KEY_MINUS",189},{"OBS_KEY_EQUAL",187},{"OBS_KEY_BRACKETLEFT",219},{"OBS_KEY_BRACKETRIGHT",221},
                {"OBS_KEY_SEMICOLON",186},{"OBS_KEY_APOSTROPHE",222},{"OBS_KEY_COMMA",188},{"OBS_KEY_PERIOD",190},{"OBS_KEY_SLASH",191}
            };
            for (int c = 65; c <= 90; c++) map["OBS_KEY_" + (char)c] = c;

            try
            {
                foreach (string f in Directory.GetFiles(obsRoot, "*.*", SearchOption.AllDirectories))
                {
                    if (!f.EndsWith(".json", StringComparison.OrdinalIgnoreCase) && !f.EndsWith("basic.ini", StringComparison.OrdinalIgnoreCase)) continue;
                    string txt = File.ReadAllText(f, new UTF8Encoding(false));
                    foreach (Match m in Regex.Matches(txt, @"\{[^{}]*""key""\s*:\s*""(OBS_KEY_[A-Z0-9]+)""[^{}]*\}"))
                    {
                        int vk;
                        if (!map.TryGetValue(m.Groups[1].Value, out vk)) continue;
                        var parts = new List<int> { vk };
                        if (Regex.IsMatch(m.Value, @"""shift""\s*:\s*true")) parts.Add(160);
                        if (Regex.IsMatch(m.Value, @"""control""\s*:\s*true")) parts.Add(162);
                        if (Regex.IsMatch(m.Value, @"""alt""\s*:\s*true")) parts.Add(164);
                        string ck = NormCombo(parts);
                        if (!string.IsNullOrEmpty(ck)) taken.Add(ck);
                    }
                }
            }
            catch { }
            return taken;
        }

        public static MacroCandidate SelectFreeMacro(List<MacroCandidate> pool, HashSet<string> used, Dictionary<string, bool> probeCache)
        {
            foreach (var c in pool)
            {
                string ck = NormCombo(c.Keys);
                if (used.Contains(ck)) continue;
                bool free;
                if (!probeCache.TryGetValue(ck, out free))
                {
                    free = IsWinHotkeyFree(c.WinMod, c.Vk);
                    probeCache[ck] = free;
                    if (!free) used.Add(ck);
                }
                if (free) return c;
            }
            return null;
        }

        private static int[] ToIntArray(object obj)
        {
            var arr = obj as object[];
            if (arr == null) return new int[0];
            return arr.Select(x => Convert.ToInt32(x)).ToArray();
        }

        public static SoundboardData LoadOrMigrate()
        {
            string profDir = GetProfileDir(_activeProfile);
            Directory.CreateDirectory(profDir);
            string sbPath = SoundboardPath;

            if (_activeProfile == 1)
            {
                // One-time migration from earlier %APPDATA%\SounduxKeyHUD folder if present
                string legacySb = Path.Combine(LegacyAppDataDir, "soundboard.json");
                if (!File.Exists(sbPath) && File.Exists(legacySb))
                {
                    try { File.Copy(legacySb, sbPath, false); } catch { }
                }
            }
            if (!File.Exists(sbPath))
            {
                var fresh = new SoundboardData();
                // One-time seamless migration from Soundux ONLY for Profile 1
                if (_activeProfile == 1 && File.Exists(LegacySounduxConfig))
                {
                    ImportFromSounduxFile(fresh, LegacySounduxConfig);
                }
                else
                {
                    string defDir = ResolveDefaultSoundsDir();
                    fresh.Tabs.Add(new SoundTab { Id = 0, Name = "My Sounds", Path = defDir.Replace('\\', '/') });
                }
                if (_activeProfile == 1) Save(fresh);
                return fresh;
            }

            try
            {
                var utf8 = new UTF8Encoding(false);
                var ser = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
                var root = ser.DeserializeObject(File.ReadAllText(sbPath, utf8)) as Dictionary<string, object>;
                if (root == null) return new SoundboardData();

                var data = new SoundboardData();
                if (root.ContainsKey("nextSoundId")) data.NextSoundId = Math.Max(1, Convert.ToInt32(root["nextSoundId"]));
                if (root.ContainsKey("stopHotkey"))
                {
                    var sh = ToIntArray(root["stopHotkey"]);
                    if (sh.Length > 0) data.StopHotkey = sh;
                }
                var tabsObj = root.ContainsKey("tabs") ? root["tabs"] as object[] : null;
                if (tabsObj != null)
                {
                    foreach (var tObj in tabsObj.OfType<Dictionary<string, object>>())
                    {
                        var tab = new SoundTab
                        {
                            Id = tObj.ContainsKey("id") ? Convert.ToInt32(tObj["id"]) : data.Tabs.Count,
                            Name = tObj.ContainsKey("name") ? Convert.ToString(tObj["name"]) : "Sounds",
                            Path = tObj.ContainsKey("path") ? Convert.ToString(tObj["path"]).Replace('\\', '/') : ""
                        };
                        var sObjArr = tObj.ContainsKey("sounds") ? tObj["sounds"] as object[] : null;
                        if (sObjArr != null)
                        {
                            foreach (var sObj in sObjArr.OfType<Dictionary<string, object>>())
                            {
                                var se = new SoundEntry
                                {
                                    Id = sObj.ContainsKey("id") ? Convert.ToInt32(sObj["id"]) : data.NextSoundId++,
                                    Name = sObj.ContainsKey("name") ? Convert.ToString(sObj["name"]) : "Sound",
                                    Path = sObj.ContainsKey("path") ? Convert.ToString(sObj["path"]).Replace('\\', '/') : "",
                                    Hotkeys = sObj.ContainsKey("hotkeys") ? ToIntArray(sObj["hotkeys"]) : new int[0],
                                    HotkeySequence = sObj.ContainsKey("hotkeySequence") ? Convert.ToString(sObj["hotkeySequence"]) : "",
                                    Volume = sObj.ContainsKey("volume") ? Math.Max(0.0, Math.Min(3.0, Convert.ToDouble(sObj["volume"]))) : 1.0,
                                    DoubleClickLengthSec = sObj.ContainsKey("doubleClickLengthSec") ? Math.Max(0.0, Math.Min(600.0, Convert.ToDouble(sObj["doubleClickLengthSec"]))) : 0.0
                                };
                                if (se.Id >= data.NextSoundId) data.NextSoundId = se.Id + 1;
                                tab.Sounds.Add(se);
                            }
                        }
                        data.Tabs.Add(tab);
                    }
                }
                return data;
            }
            catch
            {
                return new SoundboardData();
            }
        }

        public static void Save(SoundboardData data)
        {
            Directory.CreateDirectory(AppDataDir);
            var utf8 = new UTF8Encoding(false);
            var obj = new Dictionary<string, object>
            {
                { "nextSoundId", data.NextSoundId },
                { "stopHotkey", (data.StopHotkey ?? new[] { 160, 8 }).Cast<object>().ToArray() },
                { "tabs", data.Tabs.Select(t => new Dictionary<string, object> {
                    { "id", t.Id },
                    { "name", t.Name },
                    { "path", (t.Path ?? "").Replace('\\', '/') },
                    { "sounds", t.Sounds.Select(s => new Dictionary<string, object> {
                        { "id", s.Id },
                        { "name", s.Name },
                        { "path", (s.Path ?? "").Replace('\\', '/') },
                        { "hotkeys", (s.Hotkeys ?? new int[0]).Cast<object>().ToArray() },
                        { "hotkeySequence", s.HotkeySequence ?? "" },
                        { "volume", Math.Round(s.Volume, 2) },
                        { "doubleClickLengthSec", Math.Round(Math.Max(0.0, s.DoubleClickLengthSec), 2) }
                    }).Cast<object>().ToArray() }
                }).Cast<object>().ToArray() }
            };
            Directory.CreateDirectory(GetProfileDir(_activeProfile));
            File.WriteAllText(SoundboardPath, SafeJsonWriter.Serialize(obj), utf8);
            WriteCheatSheet(data);
        }

        public static void WriteCheatSheet(SoundboardData data)
        {
            try
            {
                string targetDir = ResolveDefaultSoundsDir();
                string cheat = Path.Combine(targetDir, "KeyHUD-Macros.txt");
                var lines = new List<string>
                {
                    "Key HUD Active Macros (Updated " + DateTime.Now.ToString("yyyy-MM-dd HH:mm") + ")",
                    "Stop All Sounds : " + FormatKeySequence(data.StopHotkey) + "  |  Single-Sound Mode: ON",
                    "============================================================"
                };
                var ordered = data.Tabs
                    .OrderByDescending(t => string.IsNullOrWhiteSpace(t.Name))
                    .ThenByDescending(t => string.Equals(t.Name, "My Sounds", StringComparison.OrdinalIgnoreCase));
                foreach (var t in ordered)
                {
                    var bound = t.Sounds.Where(s => s.Hotkeys != null && s.Hotkeys.Length > 0)
                        .OrderBy(s => s.HotkeySequence, StringComparer.OrdinalIgnoreCase)
                        .ToList();
                    if (bound.Count == 0) continue;
                    lines.Add("");
                    lines.Add(string.IsNullOrWhiteSpace(t.Name) ? "[No Category]" : ("[" + t.Name + "]"));
                    foreach (var s in bound)
                        lines.Add(string.Format("  {0,-20} -> {1}", s.HotkeySequence, s.Name));
                }
                File.WriteAllLines(cheat, lines, new UTF8Encoding(false));
            }
            catch { }
        }

        private static HashSet<string> BuildUsedMacroSet(SoundboardData data, int excludeSoundId = -1)
        {
            var used = GetObsTakenCombos();
            if (data.StopHotkey != null && data.StopHotkey.Length > 0) used.Add(NormCombo(data.StopHotkey));
            foreach (var t in data.Tabs)
            {
                foreach (var s in t.Sounds)
                {
                    if (s.Id == excludeSoundId) continue;
                    if (s.Hotkeys != null && s.Hotkeys.Length > 0)
                    {
                        string ck = NormCombo(s.Hotkeys);
                        if (ck.Length > 0) used.Add(ck);
                    }
                }
            }
            return used;
        }

        public static SoundTab GetOrCreateTab(SoundboardData data, string tabName, string tabPath)
        {
            string normPath = (tabPath ?? "").Replace('\\', '/');
            var found = data.Tabs.FirstOrDefault(t =>
                (!string.IsNullOrEmpty(normPath) && string.Equals(t.Path, normPath, StringComparison.OrdinalIgnoreCase))
                || string.Equals(t.Name, tabName, StringComparison.OrdinalIgnoreCase));
            if (found != null) return found;
            int nextId = data.Tabs.Count > 0 ? data.Tabs.Max(t => t.Id) + 1 : 0;
            var nt = new SoundTab { Id = nextId, Name = tabName, Path = normPath };
            data.Tabs.Add(nt);
            return nt;
        }

        public static ImportSummary ImportNewAudio(SoundboardData data, string extraFolder = null, string[] explicitFiles = null)
        {
            var res = new ImportSummary { SourceFound = true, SourceLabel = "Downloads" };
            var utf8 = new UTF8Encoding(false);
            string downloadsDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
            string targetDir = ResolveDefaultSoundsDir();
            string targetDirUnix = targetDir.Replace('\\', '/');

            try
            {
                Directory.CreateDirectory(targetDir);
                var ser = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
                var pulledMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

                string[] syncSources = _activeProfile == 1
                    ? new[] { Path.Combine(LegacySounduxDir, "sync_state.json"), Path.Combine(LegacyAppDataDir, "sync_state.json"), SyncStatePath }
                    : new[] { SyncStatePath };
                foreach (string stPath in syncSources)
                {
                    if (!File.Exists(stPath)) continue;
                    try
                    {
                        var st = ser.DeserializeObject(File.ReadAllText(stPath, utf8)) as Dictionary<string, object>;
                        var pf = (st != null && st.ContainsKey("pulledFiles")) ? st["pulledFiles"] as Dictionary<string, object> : null;
                        if (pf != null) foreach (var kv in pf) pulledMap[kv.Key.ToLowerInvariant()] = Convert.ToString(kv.Value);
                    }
                    catch { }
                }

                var existingPaths = new Dictionary<string, SoundEntry>(StringComparer.OrdinalIgnoreCase);
                var existingNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var t in data.Tabs)
                {
                    foreach (var s in t.Sounds)
                    {
                        string p = (s.Path ?? "").Replace('\\', '/');
                        if (p.Length == 0) continue;
                        existingPaths[p] = s;
                        existingNames.Add(Path.GetFileName(p));
                    }
                }

                DateTime cutoff = DateTime.Now.AddHours(-72);
                const long maxBytes = 15L * 1024L * 1024L;
                var toImport = new List<Tuple<FileInfo, bool>>();
                var queued = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                if (explicitFiles != null && explicitFiles.Length > 0)
                {
                    foreach (string fp in explicitFiles)
                    {
                        if (string.IsNullOrWhiteSpace(fp) || !File.Exists(fp) || !IsAudioFile(fp)) continue;
                        var fi = new FileInfo(fp);
                        if (fi.Length <= 0 || queued.Contains(fi.Name)) continue;
                        bool inTarget = string.Equals(Path.GetDirectoryName(fi.FullName).TrimEnd('\\', '/'), targetDir.TrimEnd('\\', '/'), StringComparison.OrdinalIgnoreCase);
                        string unixP = targetDirUnix + "/" + fi.Name;
                        SoundEntry ex;
                        if (existingPaths.TryGetValue(unixP, out ex) && ex.Hotkeys != null && ex.Hotkeys.Length > 0) continue;
                        toImport.Add(Tuple.Create(fi, !inTarget));
                        queued.Add(fi.Name);
                    }
                }
                else
                {
                    if (Directory.Exists(downloadsDir))
                    {
                        foreach (var fi in new DirectoryInfo(downloadsDir).GetFiles()
                            .Where(f => IsAudioFile(f.FullName) && f.Length > 0 && (f.LastWriteTime >= cutoff || f.CreationTime >= cutoff))
                            .OrderBy(f => f.LastWriteTime))
                        {
                            string key = fi.Name.ToLowerInvariant();
                            if (pulledMap.ContainsKey(key) || existingNames.Contains(fi.Name)) continue;
                            if (fi.Length > maxBytes) { res.SkippedLarge++; continue; }
                            toImport.Add(Tuple.Create(fi, true));
                            queued.Add(fi.Name);
                        }
                    }

                    if (!string.IsNullOrWhiteSpace(extraFolder) && Directory.Exists(extraFolder)
                        && !string.Equals(extraFolder.TrimEnd('\\', '/'), targetDir.TrimEnd('\\', '/'), StringComparison.OrdinalIgnoreCase)
                        && !string.Equals(extraFolder.TrimEnd('\\', '/'), downloadsDir.TrimEnd('\\', '/'), StringComparison.OrdinalIgnoreCase))
                    {
                        foreach (var fi in new DirectoryInfo(extraFolder).GetFiles()
                            .Where(f => IsAudioFile(f.FullName) && f.Length > 0)
                            .OrderBy(f => f.LastWriteTime))
                        {
                            string key = fi.Name.ToLowerInvariant();
                            if (queued.Contains(fi.Name) || pulledMap.ContainsKey(key) || existingNames.Contains(fi.Name)) continue;
                            if (fi.Length > maxBytes) { res.SkippedLarge++; continue; }
                            toImport.Add(Tuple.Create(fi, true));
                            queued.Add(fi.Name);
                        }
                    }

                    foreach (var fi in new DirectoryInfo(targetDir).GetFiles()
                        .Where(f => IsAudioFile(f.FullName) && f.Length > 0)
                        .OrderBy(f => f.LastWriteTime))
                    {
                        if (queued.Contains(fi.Name)) continue;
                        string unixP = targetDirUnix + "/" + fi.Name;
                        SoundEntry ex;
                        if (existingPaths.TryGetValue(unixP, out ex) && ex.Hotkeys != null && ex.Hotkeys.Length > 0)
                        {
                            pulledMap[fi.Name.ToLowerInvariant()] = DateTime.UtcNow.ToString("o");
                            continue;
                        }
                        toImport.Add(Tuple.Create(fi, false));
                    }
                }

                if (toImport.Count == 0)
                {
                    var stOut = new Dictionary<string, object> { { "lastRunUtc", DateTime.UtcNow.ToString("o") }, { "pulledFiles", pulledMap } };
                    Directory.CreateDirectory(GetProfileDir(_activeProfile));
                    File.WriteAllText(SyncStatePath, SafeJsonWriter.Serialize(stOut), utf8);
                    return res;
                }

                var pool = BuildMacroPool();
                var used = BuildUsedMacroSet(data);
                var probeCache = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
                var myTab = GetOrCreateTab(data, "My Sounds", targetDirUnix);

                foreach (var item in toImport)
                {
                    string destPath = Path.Combine(targetDir, item.Item1.Name);
                    if (item.Item2) File.Copy(item.Item1.FullName, destPath, true);
                    string unixP = targetDirUnix + "/" + item.Item1.Name;
                    string baseName = Path.GetFileNameWithoutExtension(item.Item1.Name);

                    var chosen = SelectFreeMacro(pool, used, probeCache);
                    int[] hkArr = chosen != null ? chosen.Keys : new int[0];
                    string hkLbl = chosen != null ? chosen.Label : "";
                    if (chosen != null) used.Add(NormCombo(chosen.Keys));

                    var existing = myTab.Sounds.FirstOrDefault(s => string.Equals((s.Path ?? "").Replace('\\', '/'), unixP, StringComparison.OrdinalIgnoreCase));
                    if (existing != null)
                    {
                        existing.Hotkeys = hkArr;
                        existing.HotkeySequence = hkLbl;
                    }
                    else
                    {
                        myTab.Sounds.Add(new SoundEntry
                        {
                            Id = data.NextSoundId++,
                            Name = baseName,
                            Path = unixP,
                            Hotkeys = hkArr,
                            HotkeySequence = hkLbl,
                            Volume = 1.0
                        });
                    }
                    pulledMap[item.Item1.Name.ToLowerInvariant()] = DateTime.UtcNow.ToString("o");
                    res.AddedCount++;
                }

                Save(data);
                var stDone = new Dictionary<string, object> { { "lastRunUtc", DateTime.UtcNow.ToString("o") }, { "pulledFiles", pulledMap } };
                Directory.CreateDirectory(GetProfileDir(_activeProfile));
                File.WriteAllText(SyncStatePath, SafeJsonWriter.Serialize(stDone), utf8);
            }
            catch (Exception ex) { res.Error = ex.Message; }
            return res;
        }

        public static string TryRebindSound(SoundboardData data, int soundId, int[] newKeys, bool persist = true)
        {
            if (newKeys == null || newKeys.Length == 0) return "No keys pressed";
            string norm = NormCombo(newKeys);
            var used = BuildUsedMacroSet(data, soundId);
            if (used.Contains(norm)) return "Already used by another bind or OBS";

            // Probe live Windows RegisterHotKey if 2-key combo with modifier
            uint mod = 0, vk = 0;
            foreach (int k in newKeys)
            {
                if (k == 16 || k == 160 || k == 161) mod |= 4u;
                else if (k == 17 || k == 162 || k == 163) mod |= 2u;
                else if (k == 18 || k == 164 || k == 165) mod |= 1u;
                else vk = (uint)k;
            }
            if (mod > 0 && vk > 0 && !IsWinHotkeyFree(mod, vk))
                return "Taken by Windows or another running app";

            foreach (var t in data.Tabs)
            {
                var found = t.Sounds.FirstOrDefault(s => s.Id == soundId);
                if (found != null)
                {
                    found.Hotkeys = (int[])newKeys.Clone();
                    found.HotkeySequence = FormatKeySequence(newKeys);
                    if (persist) Save(data);
                    return null;
                }
            }
            return "Sound not found";
        }

        public static bool SetSoundVolume(SoundboardData data, int soundId, double volume, bool persist = true)
        {
            foreach (var t in data.Tabs)
            {
                var found = t.Sounds.FirstOrDefault(s => s.Id == soundId);
                if (found != null)
                {
                    found.Volume = Math.Max(0.0, Math.Min(3.0, volume));
                    if (persist) Save(data);
                    return true;
                }
            }
            return false;
        }

        public static bool SetSoundDoubleClickLength(SoundboardData data, int soundId, double seconds, bool persist = true)
        {
            foreach (var t in data.Tabs)
            {
                var found = t.Sounds.FirstOrDefault(s => s.Id == soundId);
                if (found != null)
                {
                    found.DoubleClickLengthSec = seconds <= 0.05 ? 0.0 : Math.Max(0.1, Math.Min(600.0, seconds));
                    if (persist) Save(data);
                    return true;
                }
            }
            return false;
        }

        public static bool RemoveSound(SoundboardData data, int soundId, bool persist = true)
        {
            foreach (var t in data.Tabs)
            {
                int before = t.Sounds.Count;
                t.Sounds.RemoveAll(s => s.Id == soundId);
                if (t.Sounds.Count != before)
                {
                    if (persist) Save(data);
                    return true;
                }
            }
            return false;
        }

        public static bool MoveSoundToCategory(SoundboardData data, int soundId, string targetCategoryName, bool persist = true)
        {
            if (data == null) return false;
            string target = (targetCategoryName ?? "").Trim();

            SoundTab srcTab = null;
            SoundEntry entry = null;
            foreach (var t in data.Tabs)
            {
                var found = t.Sounds.FirstOrDefault(s => s.Id == soundId);
                if (found != null)
                {
                    srcTab = t;
                    entry = found;
                    break;
                }
            }
            if (entry == null || srcTab == null) return false;

            string srcName = (srcTab.Name ?? "").Trim();
            if (string.Equals(srcName, target, StringComparison.OrdinalIgnoreCase)) return false;

            srcTab.Sounds.Remove(entry);

            SoundTab destTab = target.Length == 0
                ? data.Tabs.FirstOrDefault(t => string.IsNullOrWhiteSpace(t.Name))
                : data.Tabs.FirstOrDefault(t => string.Equals((t.Name ?? "").Trim(), target, StringComparison.OrdinalIgnoreCase));

            if (destTab == null)
            {
                int nextTabId = data.Tabs.Count > 0 ? data.Tabs.Max(t => t.Id) + 1 : 0;
                destTab = new SoundTab { Id = nextTabId, Name = target, Path = "" };
                if (target.Length == 0) data.Tabs.Insert(0, destTab);
                else data.Tabs.Add(destTab);
            }

            destTab.Sounds.Add(entry);

            // Clean up any tab left empty after moving its last item out
            if (srcTab.Sounds.Count == 0)
                data.Tabs.Remove(srcTab);

            if (persist) Save(data);
            return true;
        }

        // === MULTI-APP IMPORTERS (Soundux, Soundpad .spl, EXP Soundboard .json) ===

        public static ImportSummary ImportFromSounduxAuto(SoundboardData data)
        {
            if (!File.Exists(LegacySounduxConfig))
                return new ImportSummary { SourceFound = false, SourceLabel = "Soundux" };
            return ImportFromSounduxFile(data, LegacySounduxConfig);
        }

        public static ImportSummary ImportFromSounduxFile(SoundboardData data, string cfgPath)
        {
            var res = new ImportSummary { SourceFound = File.Exists(cfgPath), SourceLabel = "Soundux" };
            if (!res.SourceFound) return res;

            try
            {
                var utf8 = new UTF8Encoding(false);
                var ser = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
                var root = ser.DeserializeObject(File.ReadAllText(cfgPath, utf8)) as Dictionary<string, object>;
                if (root == null) return res;

                var settings = root.ContainsKey("settings") ? root["settings"] as Dictionary<string, object> : null;
                if (settings != null && settings.ContainsKey("stopHotkey") && data.Tabs.Count == 0)
                {
                    var sh = ToIntArray(settings["stopHotkey"]);
                    if (sh.Length > 0) data.StopHotkey = sh;
                }

                var dObj = root.ContainsKey("data") ? root["data"] as Dictionary<string, object> : null;
                var tabsArr = (dObj != null && dObj.ContainsKey("tabs")) ? dObj["tabs"] as object[] : null;
                if (tabsArr == null) return res;

                var existingPaths = new HashSet<string>(
                    data.Tabs.SelectMany(t => t.Sounds).Select(s => (s.Path ?? "").Replace('\\', '/')),
                    StringComparer.OrdinalIgnoreCase);

                var pool = BuildMacroPool();
                var used = BuildUsedMacroSet(data);
                var probeCache = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);

                foreach (var tObj in tabsArr.OfType<Dictionary<string, object>>())
                {
                    string tName = tObj.ContainsKey("name") ? Convert.ToString(tObj["name"]) : "Imported";
                    string tPath = tObj.ContainsKey("path") ? Convert.ToString(tObj["path"]).Replace('\\', '/') : "";
                    var sArr = tObj.ContainsKey("sounds") ? tObj["sounds"] as object[] : null;
                    if (sArr == null) continue;

                    var boundEntries = sArr.OfType<Dictionary<string, object>>()
                        .Where(s => s.ContainsKey("hotkeys") && ToIntArray(s["hotkeys"]).Length > 0)
                        .ToList();
                    if (boundEntries.Count == 0) continue;

                    var targetTab = GetOrCreateTab(data, tName, tPath);
                    foreach (var sObj in boundEntries)
                    {
                        string sp = Convert.ToString(sObj.ContainsKey("path") ? sObj["path"] : "").Replace('\\', '/');
                        if (string.IsNullOrWhiteSpace(sp) || existingPaths.Contains(sp)) continue;
                        if (!File.Exists(sp.Replace('/', '\\'))) continue;

                        string sName = sObj.ContainsKey("name") ? Convert.ToString(sObj["name"]) : Path.GetFileNameWithoutExtension(sp);
                        int[] hks = ToIntArray(sObj["hotkeys"]);
                        string seq = sObj.ContainsKey("hotkeySequence") ? Convert.ToString(sObj["hotkeySequence"]) : FormatKeySequence(hks);
                        if (!string.IsNullOrEmpty(seq)) seq = seq.Replace("Sys Req", "Print Screen");
                        string norm = NormCombo(hks);

                        if (string.IsNullOrEmpty(norm) || used.Contains(norm))
                        {
                            var chosen = SelectFreeMacro(pool, used, probeCache);
                            if (chosen != null)
                            {
                                hks = chosen.Keys;
                                seq = chosen.Label;
                                norm = NormCombo(hks);
                            }
                        }
                        if (!string.IsNullOrEmpty(norm)) used.Add(norm);

                        targetTab.Sounds.Add(new SoundEntry
                        {
                            Id = data.NextSoundId++,
                            Name = sName,
                            Path = sp,
                            Hotkeys = hks,
                            HotkeySequence = seq,
                            Volume = 1.0
                        });
                        existingPaths.Add(sp);
                        res.AddedCount++;
                    }
                }
                if (res.AddedCount > 0) Save(data);
            }
            catch (Exception ex) { res.Error = ex.Message; }
            return res;
        }

        public static ImportSummary ImportFromSoundpadAuto(SoundboardData data)
        {
            string[] candidates = {
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"Leppsoft\soundlist.spl"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), @"Soundpad\soundlist.spl"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Leppsoft\soundlist.spl")
            };
            string found = candidates.FirstOrDefault(File.Exists);
            if (string.IsNullOrEmpty(found))
                return new ImportSummary { SourceFound = false, SourceLabel = "Soundpad" };
            return ImportFromSoundpadFile(data, found);
        }

        public static ImportSummary ImportFromSoundpadFile(SoundboardData data, string splPath)
        {
            var res = new ImportSummary { SourceFound = File.Exists(splPath), SourceLabel = "Soundpad" };
            if (!res.SourceFound) return res;

            try
            {
                var doc = new XmlDocument();
                doc.Load(splPath);

                var existingPaths = new HashSet<string>(
                    data.Tabs.SelectMany(t => t.Sounds).Select(s => (s.Path ?? "").Replace('\\', '/')),
                    StringComparer.OrdinalIgnoreCase);

                var pool = BuildMacroPool();
                var used = BuildUsedMacroSet(data);
                var probeCache = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);

                var soundNodes = doc.SelectNodes("//Sound");
                if (soundNodes == null || soundNodes.Count == 0) return res;

                var targetTab = GetOrCreateTab(data, "Soundpad Imports", "");
                foreach (XmlNode node in soundNodes)
                {
                    if (node.Attributes == null) continue;
                    string url = node.Attributes["url"] != null ? node.Attributes["url"].Value : (node.Attributes["path"] != null ? node.Attributes["path"].Value : "");
                    if (string.IsNullOrWhiteSpace(url)) continue;
                    string winP = url.Replace('/', '\\');
                    if (!File.Exists(winP) || !IsAudioFile(winP)) continue;
                    string unixP = winP.Replace('\\', '/');
                    if (existingPaths.Contains(unixP)) continue;

                    string title = node.Attributes["title"] != null && !string.IsNullOrWhiteSpace(node.Attributes["title"].Value)
                        ? node.Attributes["title"].Value
                        : Path.GetFileNameWithoutExtension(winP);

                    var chosen = SelectFreeMacro(pool, used, probeCache);
                    if (chosen == null) break;
                    used.Add(NormCombo(chosen.Keys));

                    targetTab.Sounds.Add(new SoundEntry
                    {
                        Id = data.NextSoundId++,
                        Name = title,
                        Path = unixP,
                        Hotkeys = chosen.Keys,
                        HotkeySequence = chosen.Label,
                        Volume = 1.0
                    });
                    existingPaths.Add(unixP);
                    res.AddedCount++;
                }
                if (res.AddedCount > 0) Save(data);
            }
            catch (Exception ex) { res.Error = ex.Message; }
            return res;
        }

        public static ImportSummary ImportFromExpSoundboardAuto(SoundboardData data)
        {
            string[] dirs = {
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "EXP Soundboard"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "EXP Soundboard"),
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
            };
            string found = null;
            foreach (string d in dirs)
            {
                if (!Directory.Exists(d)) continue;
                try
                {
                    found = Directory.GetFiles(d, "*.json").FirstOrDefault(f =>
                    {
                        try
                        {
                            string head = File.ReadAllText(f, new UTF8Encoding(false));
                            return head.Contains("soundboardEntries") || head.Contains("activationKeys");
                        }
                        catch { return false; }
                    });
                    if (!string.IsNullOrEmpty(found)) break;
                }
                catch { }
            }
            if (string.IsNullOrEmpty(found))
                return new ImportSummary { SourceFound = false, SourceLabel = "EXP Soundboard" };
            return ImportFromExpFile(data, found);
        }

        public static ImportSummary ImportFromExpFile(SoundboardData data, string jsonPath)
        {
            var res = new ImportSummary { SourceFound = File.Exists(jsonPath), SourceLabel = "EXP Soundboard" };
            if (!res.SourceFound) return res;

            try
            {
                var ser = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
                object parsed = ser.DeserializeObject(File.ReadAllText(jsonPath, new UTF8Encoding(false)));
                object[] entries = null;
                if (parsed is object[]) entries = (object[])parsed;
                else if (parsed is Dictionary<string, object>)
                {
                    var d = (Dictionary<string, object>)parsed;
                    if (d.ContainsKey("soundboardEntries") && d["soundboardEntries"] is object[])
                        entries = (object[])d["soundboardEntries"];
                }
                if (entries == null) return res;

                var existingPaths = new HashSet<string>(
                    data.Tabs.SelectMany(t => t.Sounds).Select(s => (s.Path ?? "").Replace('\\', '/')),
                    StringComparer.OrdinalIgnoreCase);

                var pool = BuildMacroPool();
                var used = BuildUsedMacroSet(data);
                var probeCache = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
                var targetTab = GetOrCreateTab(data, "EXP Imports", "");

                foreach (var eObj in entries.OfType<Dictionary<string, object>>())
                {
                    string fp = eObj.ContainsKey("file") ? Convert.ToString(eObj["file"]) : (eObj.ContainsKey("path") ? Convert.ToString(eObj["path"]) : "");
                    if (string.IsNullOrWhiteSpace(fp)) continue;
                    string winP = fp.Replace('/', '\\');
                    if (!File.Exists(winP) || !IsAudioFile(winP)) continue;
                    string unixP = winP.Replace('\\', '/');
                    if (existingPaths.Contains(unixP)) continue;

                    var chosen = SelectFreeMacro(pool, used, probeCache);
                    if (chosen == null) break;
                    used.Add(NormCombo(chosen.Keys));

                    targetTab.Sounds.Add(new SoundEntry
                    {
                        Id = data.NextSoundId++,
                        Name = Path.GetFileNameWithoutExtension(winP),
                        Path = unixP,
                        Hotkeys = chosen.Keys,
                        HotkeySequence = chosen.Label,
                        Volume = 1.0
                    });
                    existingPaths.Add(unixP);
                    res.AddedCount++;
                }
                if (res.AddedCount > 0) Save(data);
            }
            catch (Exception ex) { res.Error = ex.Message; }
            return res;
        }

        public static ImportSummary ImportFromAnyFile(SoundboardData data, string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
                return new ImportSummary { SourceFound = false };

            if (filePath.EndsWith(".spl", StringComparison.OrdinalIgnoreCase) || filePath.EndsWith(".xml", StringComparison.OrdinalIgnoreCase))
                return ImportFromSoundpadFile(data, filePath);

            try
            {
                string txt = File.ReadAllText(filePath, new UTF8Encoding(false));
                if (txt.Contains("\"tabs\"") && txt.Contains("\"hotkeySequence\""))
                    return ImportFromSounduxFile(data, filePath);
                return ImportFromExpFile(data, filePath);
            }
            catch (Exception ex) { return new ImportSummary { SourceFound = true, Error = ex.Message }; }
        }
    }
}
