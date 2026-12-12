// Settings, Quran data (fetch + cache), fonts, wallpaper helpers.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Media;
using Microsoft.Win32;

namespace AyahWall
{
    public class Settings
    {
        public List<string> Verses { get; set; }
        public string Current { get; set; }
        public bool Shuffle { get; set; }
        public int RotateMinutes { get; set; }

        public bool ShowArabic { get; set; }
        public bool ShowTranslation { get; set; }
        public bool ShowTranslit { get; set; }
        public bool ShowReference { get; set; }
        public bool ShowDivider { get; set; }
        public string Script { get; set; }
        public string Translation { get; set; }
        public string ArabicFont { get; set; }
        public string TextFont { get; set; }
        public double ArabicSize { get; set; }
        public double TextSize { get; set; }
        public double RefSize { get; set; }
        public double LineSpacing { get; set; }
        public string TextColor { get; set; }
        public string AccentColor { get; set; }

        public int Position { get; set; }       // 0..8, row-major 3x3
        public double Width { get; set; }       // max card width, fraction of screen width
        public double Margin { get; set; }      // edge margin, fraction of screen height
        public string Style { get; set; }       // glass | solid | none
        public double Opacity { get; set; }     // card tint strength

        public string BaseImage { get; set; }
        public string OriginalWallpaper { get; set; }
        public bool RunAtStartup { get; set; }

        public Settings()
        {
            Verses = new List<string> { "94:5-6", "2:286", "13:28", "39:53", "2:255", "65:2-3", "2:152" };
            Current = "94:5-6";
            Shuffle = true;
            RotateMinutes = 0;
            ShowArabic = true; ShowTranslation = true; ShowTranslit = false; ShowReference = true; ShowDivider = true;
            Script = "quran-uthmani"; Translation = "en.sahih";
            ArabicFont = ""; TextFont = "";
            ArabicSize = 1; TextSize = 1; RefSize = 1; LineSpacing = 1;
            TextColor = "#FFFFFF"; AccentColor = "#D8B66A";
            Position = 5; Width = 0.36; Margin = 0.07; Style = "glass"; Opacity = 0.35;
            BaseImage = ""; OriginalWallpaper = ""; RunAtStartup = true;
        }
    }

    public class Ref
    {
        public int S, A1, A2;
        public override string ToString() { return A1 == A2 ? S + ":" + A1 : S + ":" + A1 + "-" + A2; }
    }

    public class Ayah { public int N; public string Ar, Tr, Tl; }

    public class Verse
    {
        public Ref Ref;
        public string Surah;
        public List<Ayah> Ayat = new List<Ayah>();
    }

    static class Paths
    {
        public static readonly string Dir = Environment.GetEnvironmentVariable("AYAHWALL_DIR") ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ayah-wall");
        public static string SettingsFile { get { return Path.Combine(Dir, "settings.json"); } }
        public static string CacheFile { get { return Path.Combine(Dir, "cache.json"); } }
        public static string Fonts { get { return Path.Combine(Dir, "fonts"); } }
    }

    static class Store
    {
        static readonly JavaScriptSerializer J = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
        public static Settings S;

        public static void Load()
        {
            Directory.CreateDirectory(Paths.Dir);
            try { S = File.Exists(Paths.SettingsFile) ? J.Deserialize<Settings>(File.ReadAllText(Paths.SettingsFile, Encoding.UTF8)) : null; }
            catch { S = null; }
            if (S == null) S = new Settings();
            if (S.Verses == null) S.Verses = new List<string>();
        }

        public static void Save()
        {
            try { File.WriteAllText(Paths.SettingsFile, J.Serialize(S), Encoding.UTF8); } catch { }
        }

        public static string Serialize(object o) { return J.Serialize(o); }
        public static T Deserialize<T>(string s) { return J.Deserialize<T>(s); }
        public static object Parse(string s) { return J.DeserializeObject(s); }
    }

    static class Quran
    {
        public static readonly int[] Counts = {7,286,200,176,120,165,206,75,129,109,123,111,43,52,99,128,111,110,98,135,112,78,118,64,77,227,93,88,69,60,34,30,73,54,45,83,182,88,75,85,54,53,89,59,37,35,38,29,18,45,60,49,62,55,78,96,29,22,24,13,14,11,11,18,12,12,30,52,52,44,28,28,20,56,40,31,50,40,46,42,29,19,36,25,22,17,19,26,30,20,15,21,11,8,8,19,5,8,8,11,11,8,3,9,5,4,7,3,6,3,5,4,5,6};
        public const int MaxSpan = 15;

        static Dictionary<string, string> cache = new Dictionary<string, string>();

        public static readonly string[][] Scripts =
        {
            new[] { "quran-uthmani", "Uthmani (mushaf style)" },
            new[] { "quran-simple", "Simple, with tashkeel" },
            new[] { "quran-simple-clean", "Simple, no tashkeel" },
        };

        public static readonly string[][] Translations =
        {
            new[] { "en.sahih", "English · Saheeh International" },
            new[] { "en.pickthall", "English · Pickthall" },
            new[] { "en.yusufali", "English · Yusuf Ali" },
            new[] { "en.hilali", "English · Hilali & Khan" },
            new[] { "en.asad", "English · Muhammad Asad" },
            new[] { "ur.jalandhry", "Urdu · Jalandhry" },
            new[] { "ur.ahmedali", "Urdu · Ahmed Ali" },
            new[] { "fr.hamidullah", "French · Hamidullah" },
            new[] { "de.bubenheim", "German · Bubenheim & Elyas" },
            new[] { "es.cortes", "Spanish · Cortes" },
            new[] { "it.piccardo", "Italian · Piccardo" },
            new[] { "nl.keyzer", "Dutch · Keyzer" },
            new[] { "tr.diyanet", "Turkish · Diyanet" },
            new[] { "id.indonesian", "Indonesian · Kemenag" },
            new[] { "ms.basmeih", "Malay · Basmeih" },
            new[] { "ru.kuliev", "Russian · Kuliev" },
            new[] { "bn.bengali", "Bengali · Muhiuddin Khan" },
            new[] { "fa.makarem", "Persian · Makarem Shirazi" },
            new[] { "hi.hindi", "Hindi · Farooq Khan" },
            new[] { "zh.jian", "Chinese · Ma Jian" },
            new[] { "sq.ahmeti", "Albanian · Sherif Ahmeti" },
            new[] { "bs.korkut", "Bosnian · Korkut" },
        };

        public static bool IsRtl(string edition)
        {
            return edition.StartsWith("ur.") || edition.StartsWith("fa.") || edition.StartsWith("ar.");
        }

        public static void LoadCache()
        {
            try
            {
                if (File.Exists(Paths.CacheFile))
                    cache = Store.Deserialize<Dictionary<string, string>>(File.ReadAllText(Paths.CacheFile, Encoding.UTF8)) ?? new Dictionary<string, string>();
            }
            catch { cache = new Dictionary<string, string>(); }
        }

        static void SaveCache()
        {
            string json;
            lock (cache) json = Store.Serialize(cache);
            try { File.WriteAllText(Paths.CacheFile, json, Encoding.UTF8); } catch { }
        }

        /// Accepts "2:255", "2:255-257", "2 255", "112" (whole short surah).
        public static Ref Parse(string input)
        {
            if (string.IsNullOrWhiteSpace(input)) return null;
            var m = Regex.Match(input.Trim(), @"^(\d{1,3})(?:\s*[:.\s]\s*(\d{1,3})(?:\s*[-–]\s*(\d{1,3}))?)?$");
            if (!m.Success) return null;
            int s = int.Parse(m.Groups[1].Value);
            if (s < 1 || s > 114) return null;
            int n = Counts[s - 1];
            int a1, a2;
            if (!m.Groups[2].Success)
            {
                if (n > MaxSpan) return null; // whole surah only for short ones
                a1 = 1; a2 = n;
            }
            else
            {
                a1 = int.Parse(m.Groups[2].Value);
                a2 = m.Groups[3].Success ? int.Parse(m.Groups[3].Value) : a1;
            }
            if (a2 < a1) { int t = a1; a1 = a2; a2 = t; }
            if (a1 < 1 || a1 > n) return null;
            a2 = Math.Min(a2, n);
            a2 = Math.Min(a2, a1 + MaxSpan - 1);
            return new Ref { S = s, A1 = a1, A2 = a2 };
        }

        public static string Key(string ed, int s, int a) { return ed + "|" + s + ":" + a; }

        public static string SurahName(int s)
        {
            string v;
            lock (cache) return cache.TryGetValue("name|" + s, out v) ? v : "Surah " + s;
        }

        public static async Task<Verse> Get(Ref r, Settings st)
        {
            var eds = new List<string> { st.Script };
            if (st.ShowTranslation) eds.Add(st.Translation);
            if (st.ShowTranslit) eds.Add("en.transliteration");

            var jobs = new List<Task>();
            for (int a = r.A1; a <= r.A2; a++)
            {
                var missing = new List<string>();
                lock (cache)
                {
                    foreach (var e in eds) if (!cache.ContainsKey(Key(e, r.S, a))) missing.Add(e);
                    if (missing.Count == 0 && !cache.ContainsKey("name|" + r.S)) missing.Add(st.Script);
                }
                if (missing.Count > 0) jobs.Add(Fetch(r.S, a, missing));
            }
            if (jobs.Count > 0) { await Task.WhenAll(jobs); SaveCache(); }

            var v = new Verse { Ref = r, Surah = SurahName(r.S) };
            lock (cache)
            {
                for (int a = r.A1; a <= r.A2; a++)
                {
                    string ar, tr, tl;
                    cache.TryGetValue(Key(st.Script, r.S, a), out ar);
                    cache.TryGetValue(Key(st.Translation, r.S, a), out tr);
                    cache.TryGetValue(Key("en.transliteration", r.S, a), out tl);
                    v.Ayat.Add(new Ayah { N = a, Ar = ar ?? "", Tr = tr ?? "", Tl = tl ?? "" });
                }
            }
            return v;
        }

        static async Task Fetch(int s, int a, List<string> eds)
        {
            using (var wc = new WebClient())
            {
                wc.Encoding = Encoding.UTF8;
                wc.Headers[HttpRequestHeader.UserAgent] = "ayah-wall/1.0";
                string url = "https://api.alquran.cloud/v1/ayah/" + s + ":" + a + "/editions/" + string.Join(",", eds);
                string json = await wc.DownloadStringTaskAsync(url);
                var root = (Dictionary<string, object>)Store.Parse(json);
                foreach (var o in (System.Collections.IEnumerable)root["data"])
                {
                    var d = (Dictionary<string, object>)o;
                    var ed = (Dictionary<string, object>)d["edition"];
                    var su = (Dictionary<string, object>)d["surah"];
                    string id = (string)ed["identifier"];
                    string text = Clean((string)d["text"], s, a, id);
                    lock (cache)
                    {
                        cache[Key(id, s, a)] = text;
                        cache["name|" + s] = (string)su["englishName"];
                    }
                }
            }
        }

        static string Clean(string t, int s, int a, string ed)
        {
            t = (t ?? "").Replace("﻿", "").Trim();
            t = Regex.Replace(t, "<[^>]+>", "");
            // The API prefixes ayah 1 of most surahs with the basmala - drop it (keep for Al-Fatiha).
            if (ed.StartsWith("quran") && a == 1 && s != 1 && s != 9)
            {
                var w = t.Split(' ');
                if (w.Length > 4 && StripMarks(w[0]) == "بسم") t = string.Join(" ", w.Skip(4));
            }
            return t;
        }

        static string StripMarks(string w)
        {
            var sb = new StringBuilder();
            foreach (var c in w.Normalize(NormalizationForm.FormD))
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark && c != 'ـ') sb.Append(c);
            return sb.ToString();
        }

        public static string ArabicDigits(int n)
        {
            var sb = new StringBuilder();
            foreach (var c in n.ToString(CultureInfo.InvariantCulture)) sb.Append((char)('٠' + (c - '0')));
            return sb.ToString();
        }
    }

    static class FontStore
    {
        public static readonly string[][] Downloads =
        {
            new[] { "Amiri-Regular.ttf", "https://github.com/google/fonts/raw/main/ofl/amiri/Amiri-Regular.ttf" },
            new[] { "AmiriQuran-Regular.ttf", "https://github.com/google/fonts/raw/main/ofl/amiriquran/AmiriQuran-Regular.ttf" },
            new[] { "ScheherazadeNew-Regular.ttf", "https://github.com/google/fonts/raw/main/ofl/scheherazadenew/ScheherazadeNew-Regular.ttf" },
            new[] { "NotoNaskhArabic.ttf", "https://github.com/google/fonts/raw/main/ofl/notonaskharabic/NotoNaskhArabic%5Bwght%5D.ttf" },
            new[] { "ReemKufi.ttf", "https://github.com/google/fonts/raw/main/ofl/reemkufi/ReemKufi%5Bwght%5D.ttf" },
        };

        static readonly string[] ArabicPreferred = { "Amiri Quran", "Amiri", "Scheherazade New", "Noto Naskh Arabic", "Sakkal Majalla", "Traditional Arabic", "Arabic Typesetting", "Segoe UI" };
        static readonly string[] TextPreferred = { "Segoe UI Variable Display", "Segoe UI" };

        static Dictionary<string, FontFamily> custom = new Dictionary<string, FontFamily>(StringComparer.OrdinalIgnoreCase);
        static HashSet<string> system;

        public static void Load()
        {
            if (system == null)
                system = new HashSet<string>(Fonts.SystemFontFamilies.Select(f => f.Source), StringComparer.OrdinalIgnoreCase);
            custom.Clear();
            if (!Directory.Exists(Paths.Fonts)) return;
            try
            {
                foreach (var f in Fonts.GetFontFamilies(new Uri(Paths.Fonts + "\\")))
                {
                    string name = f.Source.Substring(f.Source.LastIndexOf('#') + 1);
                    if (!custom.ContainsKey(name)) custom[name] = f;
                }
            }
            catch { }
        }

        public static bool HasDownloaded { get { return custom.Count > 0; } }

        public static IEnumerable<string> Names(bool arabic)
        {
            var first = (arabic ? ArabicPreferred : TextPreferred).Where(Exists);
            var rest = custom.Keys.Concat(system).OrderBy(n => n);
            return first.Concat(rest).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        }

        static bool Exists(string n) { return custom.ContainsKey(n) || system.Contains(n); }

        public static string Resolve(string name, bool arabic)
        {
            if (!string.IsNullOrEmpty(name) && Exists(name)) return name;
            return (arabic ? ArabicPreferred : TextPreferred).First(Exists);
        }

        public static FontFamily Get(string name, bool arabic)
        {
            name = Resolve(name, arabic);
            FontFamily f;
            if (custom.TryGetValue(name, out f)) return f;
            return new FontFamily(name);
        }

        public static async Task DownloadAll()
        {
            Directory.CreateDirectory(Paths.Fonts);
            foreach (var d in Downloads)
            {
                string path = Path.Combine(Paths.Fonts, d[0]);
                if (File.Exists(path)) continue;
                using (var wc = new WebClient())
                {
                    wc.Headers[HttpRequestHeader.UserAgent] = "ayah-wall/1.0";
                    await wc.DownloadFileTaskAsync(d[1], path + ".part");
                }
                File.Move(path + ".part", path);
            }
            Load();
        }
    }

    static class Wall
    {
        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern bool SystemParametersInfo(int action, int param, string vparam, int winIni);

        public static string Current()
        {
            using (var k = Registry.CurrentUser.OpenSubKey(@"Control Panel\Desktop"))
                return k == null ? "" : (k.GetValue("WallPaper") as string ?? "");
        }

        public static void Set(string path, bool fill)
        {
            using (var k = Registry.CurrentUser.OpenSubKey(@"Control Panel\Desktop", true))
            {
                if (k != null && fill) { k.SetValue("WallpaperStyle", "10"); k.SetValue("TileWallpaper", "0"); }
            }
            SystemParametersInfo(0x0014, 0, path, 0x01 | 0x02);
        }

        static bool IsOurs(string p)
        {
            return !string.IsNullOrEmpty(p) && p.StartsWith(Paths.Dir, StringComparison.OrdinalIgnoreCase);
        }

        /// On first run, snapshot the user's current wallpaper as the base image.
        public static void EnsureBase(Settings s)
        {
            if (s.BaseImage == "none") return;
            if (!string.IsNullOrEmpty(s.BaseImage) && File.Exists(s.BaseImage)) return;
            string cur = Current();
            string src = null;
            if (!IsOurs(cur) && File.Exists(cur)) { s.OriginalWallpaper = cur; src = cur; }
            else if (!string.IsNullOrEmpty(s.OriginalWallpaper) && File.Exists(s.OriginalWallpaper)) src = s.OriginalWallpaper;
            else if (!IsOurs(cur))
            {
                string t = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"Microsoft\Windows\Themes\TranscodedWallpaper");
                if (File.Exists(t)) src = t;
            }
            if (src == null) { s.BaseImage = "none"; return; }
            string ext = Path.GetExtension(src);
            if (string.IsNullOrEmpty(ext)) ext = ".jpg";
            string dst = Path.Combine(Paths.Dir, "base" + ext);
            try { File.Copy(src, dst, true); s.BaseImage = dst; } catch { s.BaseImage = src; }
        }

        public static void SetStartup(bool on)
        {
            using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true))
            {
                if (k == null) return;
                if (on) k.SetValue("AyahWall", "\"" + System.Reflection.Assembly.GetExecutingAssembly().Location + "\" --startup");
                else if (k.GetValue("AyahWall") != null) k.DeleteValue("AyahWall");
            }
        }
    }
}
