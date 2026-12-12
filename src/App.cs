// Entry point, tray icon, rotation, and the settings window.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using SD = System.Drawing;
using WF = System.Windows.Forms;

namespace AyahWall
{
    static class Program
    {
        [DllImport("user32.dll")] static extern bool SetProcessDPIAware();

        public static Application App;
        public static MainWindow Win;
        public static WF.NotifyIcon Tray;
        public static Verse Current;
        public static event Action CurrentChanged;
        static DispatcherTimer rotator;
        static readonly Random Rng = new Random();

        [STAThread]
        static void Main(string[] args)
        {
            SetProcessDPIAware();
            System.Net.ServicePointManager.SecurityProtocol |= System.Net.SecurityProtocolType.Tls12;
            bool startup = args.Any(a => a == "--startup");
            if (args.Length >= 2 && args[0] == "--make-icon") { Icons.SaveIco(args[1]); return; }

            bool fresh;
            var mutex = new Mutex(true, "ayah-wall-single" + (Environment.GetEnvironmentVariable("AYAHWALL_DIR") != null ? "-alt" : ""), out fresh);
            var showEvt = new EventWaitHandle(false, EventResetMode.AutoReset, "ayah-wall-show");
            if (!fresh) { if (!startup) showEvt.Set(); return; }

            Store.Load();
            Quran.LoadCache();
            FontStore.Load();
            Wall.EnsureBase(Store.S);
            Store.Save();

            App = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            App.Resources.MergedDictionaries.Add((ResourceDictionary)XamlReader.Parse(Theme.Xaml));

            SetupTray();
            SetupRotation();

            var listener = new Thread(() => { while (true) { showEvt.WaitOne(); App.Dispatcher.BeginInvoke(new Action(ShowWindow)); } });
            listener.IsBackground = true;
            listener.Start();

            App.Startup += async (s, e) =>
            {
                if (startup)
                {
                    await NextAndApply();
                    if (Store.S.RotateMinutes <= 0) Quit();
                }
                else if (args.Length >= 2 && args[0] == "--snap")
                {
                    // Dev aid: save window + wallpaper renders to a folder, then exit. Never sets the wallpaper.
                    ShowWindow();
                    await LoadCurrent();
                    foreach (var t in new[] { "Verses", "Text", "Layout", "General" })
                    {
                        Win.SelectTab(t);
                        await Task.Delay(700);
                        SavePng(Win, Path.Combine(args[1], "ui-" + t + ".png"));
                    }
                    var b = WF.Screen.PrimaryScreen.Bounds;
                    var img = Renderer.Render(Store.S, Current, b.Width, b.Height, b.Bottom - WF.Screen.PrimaryScreen.WorkingArea.Bottom, Renderer.LoadBase(Store.S.BaseImage, 0));
                    var enc = new PngBitmapEncoder(); enc.Frames.Add(BitmapFrame.Create(img));
                    using (var fs = File.Create(Path.Combine(args[1], "wall.png"))) enc.Save(fs);
                    Quit();
                }
                else
                {
                    ShowWindow();
                    await LoadCurrent();
                }
            };
            App.Run();
            GC.KeepAlive(mutex);
        }

        static void SavePng(FrameworkElement el, string path)
        {
            var c = (FrameworkElement)((Window)el).Content;
            var rtb = new RenderTargetBitmap((int)c.ActualWidth, (int)c.ActualHeight, 96, 96, PixelFormats.Pbgra32);
            rtb.Render(c);
            var enc = new PngBitmapEncoder(); enc.Frames.Add(BitmapFrame.Create(rtb));
            using (var fs = File.Create(path)) enc.Save(fs);
        }

        public static void ShowWindow()
        {
            if (Win == null)
            {
                Win = new MainWindow();
                Win.Closed += (s, e) => { Win = null; if (Store.S.RotateMinutes <= 0) Quit(); };
            }
            Win.Show();
            if (Win.WindowState == WindowState.Minimized) Win.WindowState = WindowState.Normal;
            Win.Activate();
        }

        public static void Quit()
        {
            if (Tray != null) { Tray.Visible = false; Tray.Dispose(); }
            App.Shutdown();
        }

        static void SetupTray()
        {
            Tray = new WF.NotifyIcon { Icon = SD.Icon.FromHandle(Icons.Bitmap(32).GetHicon()), Text = "Ayah Wall", Visible = true };
            var menu = new WF.ContextMenuStrip();
            menu.Items.Add("Open", null, (s, e) => ShowWindow());
            menu.Items.Add("Next verse", null, async (s, e) => await NextAndApply());
            menu.Items.Add(new WF.ToolStripSeparator());
            menu.Items.Add("Exit", null, (s, e) => Quit());
            Tray.ContextMenuStrip = menu;
            Tray.MouseClick += (s, e) => { if (e.Button == WF.MouseButtons.Left) ShowWindow(); };
        }

        public static void SetupRotation()
        {
            if (rotator != null) rotator.Stop();
            if (Store.S.RotateMinutes <= 0) return;
            rotator = new DispatcherTimer { Interval = TimeSpan.FromMinutes(Store.S.RotateMinutes) };
            rotator.Tick += async (s, e) => await NextAndApply();
            rotator.Start();
        }

        public static List<string> Pool()
        {
            var p = Store.S.Verses.Where(v => Quran.Parse(v) != null).ToList();
            if (p.Count == 0) p.Add("94:5-6");
            return p;
        }

        public static void PickNext()
        {
            var pool = Pool();
            string cur = Store.S.Current;
            string next;
            if (Store.S.Shuffle && pool.Count > 1)
            {
                do next = pool[Rng.Next(pool.Count)]; while (next == cur);
            }
            else
            {
                int i = pool.IndexOf(cur);
                next = pool[(i + 1) % pool.Count];
            }
            Store.S.Current = next;
            Store.Save();
        }

        public static async Task<bool> LoadCurrent()
        {
            var r = Quran.Parse(Store.S.Current) ?? Quran.Parse(Pool()[0]);
            try
            {
                Current = await Quran.Get(r, Store.S);
                if (CurrentChanged != null) CurrentChanged();
                return true;
            }
            catch (Exception ex)
            {
                if (Win != null) Win.SetStatus("Couldn't load " + r + " (offline?) — " + ex.Message, true);
                return false;
            }
        }

        public static async Task NextAndApply()
        {
            PickNext();
            if (await LoadCurrent()) Apply();
        }

        public static void Apply()
        {
            var s = Store.S;
            var b = WF.Screen.PrimaryScreen.Bounds;
            int inset = b.Bottom - WF.Screen.PrimaryScreen.WorkingArea.Bottom;
            var img = Renderer.Render(s, Current, b.Width, b.Height, inset, Renderer.LoadBase(s.BaseImage, 0));
            string a = Path.Combine(Paths.Dir, "wallpaper-a.jpg"), bb = Path.Combine(Paths.Dir, "wallpaper-b.jpg");
            string target = Wall.Current().Equals(a, StringComparison.OrdinalIgnoreCase) ? bb : a;
            var enc = new JpegBitmapEncoder { QualityLevel = 96 };
            enc.Frames.Add(BitmapFrame.Create(img));
            using (var fs = File.Create(target)) enc.Save(fs);
            Wall.Set(target, true);
            try { Wall.SetStartup(s.RunAtStartup); } catch { }
        }
    }

    static class Icons
    {
        public static SD.Bitmap Bitmap(int n)
        {
            var bmp = new SD.Bitmap(n, n);
            using (var g = SD.Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SD.Drawing2D.SmoothingMode.AntiAlias;
                float r = n * 0.24f;
                using (var p = new SD.Drawing2D.GraphicsPath())
                {
                    p.AddArc(0, 0, r * 2, r * 2, 180, 90); p.AddArc(n - r * 2 - 1, 0, r * 2, r * 2, 270, 90);
                    p.AddArc(n - r * 2 - 1, n - r * 2 - 1, r * 2, r * 2, 0, 90); p.AddArc(0, n - r * 2 - 1, r * 2, r * 2, 90, 90);
                    p.CloseFigure();
                    using (var br = new SD.SolidBrush(SD.Color.FromArgb(0x17, 0x18, 0x1B))) g.FillPath(br, p);
                }
                // Rub el Hizb style eight-point star
                float c = n / 2f, R = n * 0.33f;
                using (var gold = new SD.SolidBrush(SD.Color.FromArgb(0xD8, 0xB6, 0x6A)))
                {
                    for (int sq = 0; sq < 2; sq++)
                    {
                        var pts = new SD.PointF[4];
                        for (int i = 0; i < 4; i++)
                        {
                            double ang = Math.PI / 4 * sq + Math.PI / 2 * i;
                            pts[i] = new SD.PointF(c + (float)(R * Math.Cos(ang)), c + (float)(R * Math.Sin(ang)));
                        }
                        g.FillPolygon(gold, pts);
                    }
                }
                using (var dark = new SD.SolidBrush(SD.Color.FromArgb(0x17, 0x18, 0x1B)))
                    g.FillEllipse(dark, c - n * 0.11f, c - n * 0.11f, n * 0.22f, n * 0.22f);
            }
            return bmp;
        }

        /// Writes a multi-size .ico (PNG-compressed entries) for embedding in the exe.
        public static void SaveIco(string path)
        {
            int[] sizes = { 16, 20, 24, 32, 40, 48, 64, 128, 256 };
            var pngs = new List<byte[]>();
            foreach (int n in sizes)
                using (var ms = new MemoryStream()) { Bitmap(n).Save(ms, SD.Imaging.ImageFormat.Png); pngs.Add(ms.ToArray()); }
            using (var fs = File.Create(path))
            using (var w = new BinaryWriter(fs))
            {
                w.Write((short)0); w.Write((short)1); w.Write((short)sizes.Length);
                int offset = 6 + 16 * sizes.Length;
                for (int i = 0; i < sizes.Length; i++)
                {
                    w.Write((byte)(sizes[i] >= 256 ? 0 : sizes[i])); w.Write((byte)(sizes[i] >= 256 ? 0 : sizes[i]));
                    w.Write((byte)0); w.Write((byte)0); w.Write((short)1); w.Write((short)32);
                    w.Write(pngs[i].Length); w.Write(offset);
                    offset += pngs[i].Length;
                }
                foreach (var p in pngs) w.Write(p);
            }
        }

        public static BitmapSource Wpf(int n)
        {
            using (var ms = new MemoryStream())
            {
                Bitmap(n).Save(ms, SD.Imaging.ImageFormat.Png);
                ms.Position = 0;
                var b = new BitmapImage();
                b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.StreamSource = ms; b.EndInit(); b.Freeze();
                return b;
            }
        }
    }

    public class MainWindow : Window
    {
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int attr, ref int val, int size);

        Settings S { get { return Store.S; } }
        readonly StackPanel content = new StackPanel();
        readonly ScrollViewer scroller;
        readonly Border preview = new Border();
        readonly Viewbox previewBox = new Viewbox { Stretch = Stretch.Uniform };
        readonly TextBlock status = new TextBlock();
        readonly TextBlock nowTitle = new TextBlock(), nowSub = new TextBlock();
        readonly DispatcherTimer debounce;
        string tab = "Verses";
        string libTheme = "All", libFilter = "";
        StackPanel libList;
        TextBlock poolCount;
        bool refetch;

        public MainWindow()
        {
            Title = "Ayah Wall";
            Width = 1120; Height = 720; MinWidth = 940; MinHeight = 580;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Background = Res("Bg");
            Icon = Icons.Wpf(64);
            UseLayoutRounding = true;
            TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
            SetValue(TextElement.FontFamilyProperty, new FontFamily("Segoe UI Variable Text, Segoe UI"));
            SetValue(TextElement.FontSizeProperty, 13.0);
            SetValue(TextElement.ForegroundProperty, Res("Fg"));
            SourceInitialized += (s, e) =>
            {
                var h = new WindowInteropHelper(this).Handle;
                int on = 1; DwmSetWindowAttribute(h, 20, ref on, 4);              // dark title bar
                int cap = 0x00121010; DwmSetWindowAttribute(h, 35, ref cap, 4);   // caption color = bg
                int round = 2; DwmSetWindowAttribute(h, 33, ref round, 4);        // rounded corners
            };

            debounce = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(140) };
            debounce.Tick += async (s, e) =>
            {
                debounce.Stop();
                if (refetch) { refetch = false; await Program.LoadCurrent(); }
                else RenderPreview();
            };

            var grid = new Grid { Background = Res("Bg") };
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(392) });
            grid.ColumnDefinitions.Add(new ColumnDefinition());

            // ---- Left: settings ----
            var left = new DockPanel { Background = Res("Panel") };
            var leftBorder = new Border { Child = left, BorderBrush = Res("Line"), BorderThickness = new Thickness(0, 0, 1, 0) };

            var header = new StackPanel { Margin = new Thickness(24, 22, 24, 14) };
            var titleRow = new StackPanel { Orientation = Orientation.Horizontal };
            titleRow.Children.Add(new Image { Source = Icons.Wpf(64), Width = 26, Height = 26, Margin = new Thickness(0, 0, 10, 0) });
            titleRow.Children.Add(new TextBlock { Text = "Ayah Wall", FontSize = 19, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, FontFamily = new FontFamily("Segoe UI Variable Display, Segoe UI") });
            header.Children.Add(titleRow);
            header.Children.Add(new TextBlock { Text = "Quran verses on your desktop", Foreground = Res("Muted"), Margin = new Thickness(36, 0, 0, 0), FontSize = 12 });
            DockPanel.SetDock(header, Dock.Top);
            left.Children.Add(header);

            var tabs = new UniformGrid { Rows = 1 };
            foreach (var t in new[] { "Verses", "Text", "Layout", "General" })
            {
                var rb = new RadioButton { Content = t, GroupName = "tabs", Style = St("Seg"), IsChecked = t == tab };
                string name = t;
                rb.Checked += (s, e) => { tab = name; BuildTab(); scroller.ScrollToTop(); };
                tabButtons.Add(rb);
                tabs.Children.Add(rb);
            }
            var tabsBox = new Border { Child = tabs, Background = Res("Field"), CornerRadius = new CornerRadius(9), Padding = new Thickness(3), Margin = new Thickness(24, 0, 24, 8) };
            DockPanel.SetDock(tabsBox, Dock.Top);
            left.Children.Add(tabsBox);

            scroller = new ScrollViewer { Content = content, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Padding = new Thickness(24, 0, 16, 24) };
            content.Margin = new Thickness(0, 0, 8, 0);
            left.Children.Add(scroller);
            grid.Children.Add(leftBorder);

            // ---- Right: preview ----
            var right = new Grid { Margin = new Thickness(32, 24, 32, 24) };
            Grid.SetColumn(right, 1);
            right.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            right.RowDefinitions.Add(new RowDefinition());
            right.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var top = new DockPanel { Margin = new Thickness(0, 0, 0, 14) };
            top.Children.Add(new TextBlock { Text = "PREVIEW", Foreground = Res("Muted"), FontSize = 11, FontWeight = FontWeights.SemiBold });
            status.Foreground = Res("Muted"); status.FontSize = 12; status.HorizontalAlignment = HorizontalAlignment.Right; status.TextTrimming = TextTrimming.CharacterEllipsis;
            top.Children.Add(status);
            right.Children.Add(top);

            preview.CornerRadius = new CornerRadius(16);
            preview.Effect = new DropShadowEffect { BlurRadius = 40, ShadowDepth = 8, Opacity = 0.5, Color = Colors.Black };
            previewBox.Child = preview;
            Grid.SetRow(previewBox, 1);
            right.Children.Add(previewBox);

            var bar = new Border { Background = Res("Panel"), BorderBrush = Res("Line"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(12), Padding = new Thickness(18, 12, 12, 12), Margin = new Thickness(0, 18, 0, 0) };
            Grid.SetRow(bar, 2);
            var barGrid = new Grid();
            barGrid.ColumnDefinitions.Add(new ColumnDefinition());
            barGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var now = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            nowTitle.FontWeight = FontWeights.SemiBold; nowTitle.FontSize = 14;
            nowSub.Foreground = Res("Muted"); nowSub.FontSize = 12; nowSub.TextTrimming = TextTrimming.CharacterEllipsis;
            now.Children.Add(nowTitle); now.Children.Add(nowSub);
            barGrid.Children.Add(now);

            var btns = new StackPanel { Orientation = Orientation.Horizontal };
            Grid.SetColumn(btns, 1);
            btns.Children.Add(Btn("＋ before", null, (s, e) => Extend(-1), "Add the previous ayah"));
            btns.Children.Add(Btn("＋ after", null, (s, e) => Extend(1), "Add the next ayah"));
            btns.Children.Add(Btn("Next  ↻", null, async (s, e) => { Program.PickNext(); await Program.LoadCurrent(); }, "Pick another verse from your list"));
            var apply = Btn("Set as wallpaper", "Primary", (s, e) => DoApply(), null);
            apply.Padding = new Thickness(16, 8, 16, 8);
            btns.Children.Add(apply);
            barGrid.Children.Add(btns);
            bar.Child = barGrid;
            right.Children.Add(bar);
            grid.Children.Add(right);

            Content = grid;
            BuildTab();
            Program.CurrentChanged += OnCurrent;
            Closed += (s, e) => Program.CurrentChanged -= OnCurrent;
            if (Program.Current != null) OnCurrent();
            else SetStatus("Loading verse…", false);
        }

        readonly List<RadioButton> tabButtons = new List<RadioButton>();
        public void SelectTab(string t) { foreach (var rb in tabButtons) if ((string)rb.Content == t) rb.IsChecked = true; }

        // ---------- helpers ----------
        static Brush Res(string k) { return (Brush)Application.Current.Resources[k]; }
        static Style St(string k) { return (Style)Application.Current.Resources[k]; }

        public void SetStatus(string t, bool err)
        {
            status.Text = t;
            status.Foreground = err ? new SolidColorBrush(Color.FromRgb(0xE8, 0x8A, 0x7A)) : Res("Muted");
        }

        Button Btn(string text, string style, RoutedEventHandler click, string tip)
        {
            var b = new Button { Content = text, Margin = new Thickness(6, 0, 0, 0) };
            if (style != null) b.Style = St(style);
            if (tip != null) b.ToolTip = tip;
            b.Click += click;
            return b;
        }

        void Changed(bool needFetch)
        {
            Store.Save();
            if (needFetch) refetch = true;
            debounce.Stop(); debounce.Start();
        }

        TextBlock H(string t)
        {
            return new TextBlock { Text = t.ToUpperInvariant(), Foreground = Res("Muted"), FontSize = 11, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 20, 0, 8) };
        }

        TextBlock Hint(string t)
        {
            return new TextBlock { Text = t, Foreground = Res("Muted"), FontSize = 12, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 6) };
        }

        CheckBox Switch(string label, bool val, Action<bool> set)
        {
            var c = new CheckBox { Content = label, IsChecked = val, Style = St("Switch") };
            c.Checked += (s, e) => set(true);
            c.Unchecked += (s, e) => set(false);
            return c;
        }

        ComboBox Combo(IEnumerable<string[]> items, string selected, Action<string> set, bool fontPreview)
        {
            var cb = new ComboBox { Margin = new Thickness(0, 4, 0, 6) };
            foreach (var it in items)
            {
                var ci = new ComboBoxItem { Content = it[1], Tag = it[0] };
                if (fontPreview) ci.FontFamily = FontStore.Get(it[0], false);
                cb.Items.Add(ci);
                if (it[0] == selected) cb.SelectedItem = ci;
            }
            if (cb.SelectedItem == null && cb.Items.Count > 0) cb.SelectedIndex = 0;
            cb.SelectionChanged += (s, e) => { var ci = cb.SelectedItem as ComboBoxItem; if (ci != null) set((string)ci.Tag); };
            return cb;
        }

        FrameworkElement SliderRow(string label, double min, double max, double val, Action<double> set, Func<double, string> fmt)
        {
            var g = new Grid { Margin = new Thickness(0, 4, 0, 4) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(100) });
            g.ColumnDefinitions.Add(new ColumnDefinition());
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(46) });
            g.Children.Add(new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center });
            var sl = new Slider { Minimum = min, Maximum = max, Value = val, VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(sl, 1);
            var vt = new TextBlock { Text = fmt(val), Foreground = Res("Muted"), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center, FontSize = 12 };
            Grid.SetColumn(vt, 2);
            sl.ValueChanged += (s, e) => { vt.Text = fmt(sl.Value); set(sl.Value); };
            g.Children.Add(sl); g.Children.Add(vt);
            return g;
        }

        static string Pct(double v) { return Math.Round(v * 100).ToString(CultureInfo.InvariantCulture) + "%"; }

        FrameworkElement Placeholder(TextBox tb, string hint)
        {
            var g = new Grid();
            var ph = new TextBlock { Text = hint, Foreground = Res("Muted"), IsHitTestVisible = false, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0) };
            tb.TextChanged += (s, e) => ph.Visibility = tb.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
            g.Children.Add(tb); g.Children.Add(ph);
            return g;
        }

        // ---------- tabs ----------
        void BuildTab()
        {
            content.Children.Clear();
            if (tab == "Verses") BuildVerses();
            else if (tab == "Text") BuildText();
            else if (tab == "Layout") BuildLayout();
            else BuildGeneral();
        }

        void BuildVerses()
        {
            var poolRow = new DockPanel { Margin = new Thickness(0, 16, 0, 4) };
            poolCount = new TextBlock { FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center };
            var clear = new Button { Content = "Clear all", Style = St("Ghost") };
            clear.Click += (s, e) => { S.Verses.Clear(); Changed(false); RefreshLib(); };
            DockPanel.SetDock(clear, Dock.Right);
            poolRow.Children.Add(clear);
            poolRow.Children.Add(poolCount);
            content.Children.Add(poolRow);
            content.Children.Add(Hint("Ticked verses rotate on sign-in (or on a timer — see General). Ranges show together."));

            content.Children.Add(H("Add your own"));
            var addRow = new Grid();
            addRow.ColumnDefinitions.Add(new ColumnDefinition());
            addRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var addBox = new TextBox();
            addRow.Children.Add(Placeholder(addBox, "e.g. 2:255  or  2:285-286"));
            var add = new Button { Content = "Add", Style = St("Primary"), Margin = new Thickness(8, 0, 0, 0) };
            Grid.SetColumn(add, 1);
            addRow.Children.Add(add);
            content.Children.Add(addRow);
            var addErr = Hint("");
            content.Children.Add(addErr);
            Action doAdd = async () =>
            {
                var r = Quran.Parse(addBox.Text);
                if (r == null) { addErr.Text = "Use surah:ayah or surah:from-to (max " + Quran.MaxSpan + " ayat)."; return; }
                string k = r.ToString();
                if (!S.Verses.Contains(k)) S.Verses.Insert(0, k);
                S.Current = k; addBox.Text = ""; addErr.Text = "";
                Changed(false); RefreshLib();
                await Program.LoadCurrent();
            };
            add.Click += (s, e) => doAdd();
            addBox.KeyDown += (s, e) => { if (e.Key == Key.Enter) doAdd(); };

            content.Children.Add(H("Library"));
            var search = new TextBox { Text = libFilter };
            search.TextChanged += (s, e) => { libFilter = search.Text; RefreshLib(); };
            content.Children.Add(Placeholder(search, "Search verses…"));
            var chips = new WrapPanel { Margin = new Thickness(0, 10, 0, 6) };
            foreach (var th in Library.Themes)
            {
                var rb = new RadioButton { Content = th, GroupName = "theme", Style = St("Chip"), IsChecked = th == libTheme };
                string name = th;
                rb.Checked += (s, e) => { libTheme = name; RefreshLib(); };
                chips.Children.Add(rb);
            }
            content.Children.Add(chips);

            var bulk = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(-8, 0, 0, 4) };
            var all = new Button { Content = "Tick all shown", Style = St("Ghost") };
            all.Click += (s, e) => { foreach (var it in Filtered()) if (!S.Verses.Contains(it[0])) S.Verses.Add(it[0]); Changed(false); RefreshLib(); };
            var none = new Button { Content = "Untick all shown", Style = St("Ghost") };
            none.Click += (s, e) => { foreach (var it in Filtered()) S.Verses.Remove(it[0]); Changed(false); RefreshLib(); };
            bulk.Children.Add(all); bulk.Children.Add(none);
            content.Children.Add(bulk);

            libList = new StackPanel();
            content.Children.Add(libList);
            RefreshLib();
        }

        IEnumerable<string[]> Filtered()
        {
            var custom = S.Verses.Where(v => !Library.Items.Any(i => i[0] == v)).Select(v => new[] { v, "Your verse", "Mine" });
            var items = (libTheme == "All" ? custom : Enumerable.Empty<string[]>()).Concat(Library.Items.Where(i => libTheme == "All" || i[2] == libTheme));
            if (!string.IsNullOrWhiteSpace(libFilter))
            {
                string f = libFilter.Trim().ToLowerInvariant();
                items = items.Where(i => i[0].StartsWith(f) || i[1].ToLowerInvariant().Contains(f) || i[2].ToLowerInvariant().Contains(f) || Quran.SurahName(int.Parse(i[0].Split(':')[0])).ToLowerInvariant().Contains(f));
            }
            return items.ToList();
        }

        void RefreshLib()
        {
            if (poolCount != null) poolCount.Text = S.Verses.Count + (S.Verses.Count == 1 ? " verse" : " verses") + " in rotation";
            if (libList == null || tab != "Verses") return;
            libList.Children.Clear();
            foreach (var it in Filtered())
            {
                string key = it[0];
                bool isCur = key == S.Current;
                var row = new Border { CornerRadius = new CornerRadius(8), Padding = new Thickness(10, 7, 10, 7), Margin = new Thickness(-10, 0, 0, 1), Background = isCur ? Res("Field") : Brushes.Transparent, Cursor = Cursors.Hand };
                var g = new Grid();
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(70) });
                g.ColumnDefinitions.Add(new ColumnDefinition());
                var tick = new CheckBox { Style = St("Tick"), IsChecked = S.Verses.Contains(key), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 12, 0) };
                tick.Checked += (s, e) => { if (!S.Verses.Contains(key)) S.Verses.Add(key); Changed(false); RefreshCount(); };
                tick.Unchecked += (s, e) => { S.Verses.Remove(key); Changed(false); if (it[2] == "Mine") RefreshLib(); else RefreshCount(); };
                g.Children.Add(tick);
                var refT = new TextBlock { Text = key, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, Foreground = isCur ? Res("Accent") : Res("Fg") };
                Grid.SetColumn(refT, 1); g.Children.Add(refT);
                var title = new TextBlock { Text = it[1], Foreground = isCur ? Res("Fg") : Res("Muted"), TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center };
                Grid.SetColumn(title, 2); g.Children.Add(title);
                row.Child = g;
                row.ToolTip = "Click to preview";
                row.MouseEnter += (s, e) => { if (key != S.Current) row.Background = new SolidColorBrush(Color.FromArgb(10, 255, 255, 255)); };
                row.MouseLeave += (s, e) => { if (key != S.Current) row.Background = Brushes.Transparent; };
                row.MouseLeftButtonUp += async (s, e) =>
                {
                    if (e.OriginalSource is FrameworkElement && IsInside((DependencyObject)e.OriginalSource, tick)) return;
                    S.Current = key; Store.Save(); RefreshLib();
                    await Program.LoadCurrent();
                };
                libList.Children.Add(row);
            }
        }

        static bool IsInside(DependencyObject d, DependencyObject parent)
        {
            while (d != null) { if (d == parent) return true; d = VisualTreeHelper.GetParent(d); }
            return false;
        }

        void RefreshCount() { if (poolCount != null) poolCount.Text = S.Verses.Count + (S.Verses.Count == 1 ? " verse" : " verses") + " in rotation"; }

        void BuildText()
        {
            content.Children.Add(H("Arabic"));
            content.Children.Add(Switch("Show Arabic", S.ShowArabic, v => { S.ShowArabic = v; Changed(true); }));
            content.Children.Add(Combo(Quran.Scripts, S.Script, v => { S.Script = v; Changed(true); }, false));
            var arFonts = FontStore.Names(true).Select(n => new[] { n, n }).ToList();
            content.Children.Add(Combo(arFonts, FontStore.Resolve(S.ArabicFont, true), v => { S.ArabicFont = v; Changed(false); }, true));
            content.Children.Add(SliderRow("Size", 0.5, 2.2, S.ArabicSize, v => { S.ArabicSize = v; Changed(false); }, Pct));
            if (!FontStore.HasDownloaded)
            {
                var dl = new Button { Content = "Get Quran fonts (Amiri, Scheherazade, Noto Naskh…)", HorizontalAlignment = HorizontalAlignment.Stretch, Margin = new Thickness(0, 6, 0, 0) };
                dl.Click += async (s, e) =>
                {
                    dl.IsEnabled = false; dl.Content = "Downloading fonts…";
                    try { await FontStore.DownloadAll(); if (string.IsNullOrEmpty(S.ArabicFont)) S.ArabicFont = "Amiri Quran"; Changed(false); BuildTab(); SetStatus("Fonts installed for Ayah Wall", false); }
                    catch (Exception ex) { dl.IsEnabled = true; dl.Content = "Retry font download"; SetStatus("Font download failed: " + ex.Message, true); }
                };
                content.Children.Add(dl);
                content.Children.Add(Hint("Free fonts from Google Fonts, stored only in Ayah Wall's folder. Windows has few good Arabic fonts by default."));
            }

            content.Children.Add(H("Translation"));
            content.Children.Add(Switch("Show translation", S.ShowTranslation, v => { S.ShowTranslation = v; Changed(true); }));
            content.Children.Add(Combo(Quran.Translations, S.Translation, v => { S.Translation = v; Changed(true); }, false));
            content.Children.Add(Switch("Show transliteration", S.ShowTranslit, v => { S.ShowTranslit = v; Changed(true); }));
            var txFonts = FontStore.Names(false).Select(n => new[] { n, n }).ToList();
            content.Children.Add(Combo(txFonts, FontStore.Resolve(S.TextFont, false), v => { S.TextFont = v; Changed(false); }, true));
            content.Children.Add(SliderRow("Size", 0.5, 2.2, S.TextSize, v => { S.TextSize = v; Changed(false); }, Pct));

            content.Children.Add(H("Reference"));
            content.Children.Add(Switch("Show surah & ayah", S.ShowReference, v => { S.ShowReference = v; Changed(false); }));
            content.Children.Add(SliderRow("Size", 0.5, 2.2, S.RefSize, v => { S.RefSize = v; Changed(false); }, Pct));

            content.Children.Add(H("Spacing & colour"));
            content.Children.Add(SliderRow("Line spacing", -0.5, 2, S.LineSpacing, v => { S.LineSpacing = v; Changed(false); }, v => v.ToString("0.00", CultureInfo.InvariantCulture)));
            content.Children.Add(Switch("Divider line under Arabic", S.ShowDivider, v => { S.ShowDivider = v; Changed(false); }));
            content.Children.Add(new TextBlock { Text = "Text", Margin = new Thickness(0, 8, 0, 6) });
            content.Children.Add(Swatches("text", new[] { "#FFFFFF", "#F4ECDD", "#E3E8EF", "#C9CED6", "#1A1A1A" }, S.TextColor, v => { S.TextColor = v; Changed(false); }));
            content.Children.Add(new TextBlock { Text = "Accent", Margin = new Thickness(0, 12, 0, 6) });
            content.Children.Add(Swatches("accent", new[] { "#D8B66A", "#8FD3C1", "#E8A0A0", "#A9B8FF", "#B8D88F", "#FFFFFF" }, S.AccentColor, v => { S.AccentColor = v; Changed(false); }));
        }

        WrapPanel Swatches(string group, string[] colors, string selected, Action<string> set)
        {
            var w = new WrapPanel();
            foreach (var c in colors)
            {
                var rb = new RadioButton { GroupName = group, Style = St("Swatch"), Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(c)), IsChecked = string.Equals(c, selected, StringComparison.OrdinalIgnoreCase), ToolTip = c };
                string v = c;
                rb.Checked += (s, e) => set(v);
                w.Children.Add(rb);
            }
            return w;
        }

        void BuildLayout()
        {
            content.Children.Add(H("Position"));
            var posRow = new Grid();
            posRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            posRow.ColumnDefinitions.Add(new ColumnDefinition());
            var screen = new Border { Width = 132, Height = 80, CornerRadius = new CornerRadius(8), BorderBrush = Res("Line"), BorderThickness = new Thickness(1), Background = Res("Field"), Padding = new Thickness(5) };
            var pg = new UniformGrid { Rows = 3, Columns = 3 };
            for (int i = 0; i < 9; i++)
            {
                int idx = i;
                var rb = new RadioButton { GroupName = "pos", Style = St("Pos"), IsChecked = S.Position == i };
                rb.Checked += (s, e) => { S.Position = idx; Changed(false); };
                pg.Children.Add(rb);
            }
            screen.Child = pg;
            posRow.Children.Add(screen);
            var ph = Hint("Pick where the verse sits. Bottom positions stay clear of the taskbar.");
            ph.Margin = new Thickness(16, 0, 0, 0); ph.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(ph, 1);
            posRow.Children.Add(ph);
            content.Children.Add(posRow);

            content.Children.Add(H("Size"));
            content.Children.Add(SliderRow("Max width", 0.18, 0.9, S.Width, v => { S.Width = v; Changed(false); }, Pct));
            content.Children.Add(SliderRow("Edge margin", 0, 0.25, S.Margin, v => { S.Margin = v; Changed(false); }, Pct));

            content.Children.Add(H("Card style"));
            var seg = new UniformGrid { Rows = 1 };
            foreach (var st in new[] { new[] { "glass", "Frosted" }, new[] { "solid", "Solid" }, new[] { "none", "Text only" } })
            {
                string key = st[0];
                var rb = new RadioButton { Content = st[1], GroupName = "style", Style = St("Seg"), IsChecked = S.Style == key };
                rb.Checked += (s, e) => { S.Style = key; Changed(false); };
                seg.Children.Add(rb);
            }
            content.Children.Add(new Border { Child = seg, Background = Res("Field"), CornerRadius = new CornerRadius(9), Padding = new Thickness(3), Margin = new Thickness(0, 0, 0, 8) });
            content.Children.Add(SliderRow("Card tint", 0, 0.8, S.Opacity, v => { S.Opacity = v; Changed(false); }, Pct));
        }

        void BuildGeneral()
        {
            content.Children.Add(H("Rotation"));
            content.Children.Add(new TextBlock { Text = "Change the verse" });
            var rot = new[] { new[] { "0", "Each time I sign in" }, new[] { "30", "Every 30 minutes" }, new[] { "60", "Every hour" }, new[] { "180", "Every 3 hours" }, new[] { "1440", "Every day" } };
            content.Children.Add(Combo(rot, S.RotateMinutes.ToString(CultureInfo.InvariantCulture), v => { S.RotateMinutes = int.Parse(v); Store.Save(); Program.SetupRotation(); }, false));
            content.Children.Add(Switch("Shuffle (otherwise go in order)", S.Shuffle, v => { S.Shuffle = v; Store.Save(); }));
            content.Children.Add(Switch("Start with Windows", S.RunAtStartup, v => { S.RunAtStartup = v; Store.Save(); try { Wall.SetStartup(v); } catch { } }));
            content.Children.Add(Hint("Timers keep Ayah Wall running in the tray. With \"Each time I sign in\" it sets a new verse and exits — nothing left running."));

            content.Children.Add(H("Background"));
            string baseName = string.IsNullOrEmpty(S.BaseImage) || S.BaseImage == "none" ? "Plain gradient" : Path.GetFileName(S.BaseImage);
            content.Children.Add(new TextBlock { Text = baseName, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, 0, 0, 8) });
            var bgBtns = new WrapPanel();
            var choose = new Button { Content = "Choose image…", Margin = new Thickness(0, 0, 6, 6) };
            choose.Click += (s, e) =>
            {
                var dlg = new Microsoft.Win32.OpenFileDialog { Filter = "Images|*.jpg;*.jpeg;*.png;*.bmp;*.webp|All files|*.*" };
                if (dlg.ShowDialog(this) == true) { S.BaseImage = dlg.FileName; Changed(false); BuildTab(); }
            };
            var useCur = new Button { Content = "Use current wallpaper", Margin = new Thickness(0, 0, 6, 6) };
            useCur.Click += (s, e) => { S.BaseImage = ""; Wall.EnsureBase(S); Changed(false); BuildTab(); };
            var plain = new Button { Content = "Plain gradient", Margin = new Thickness(0, 0, 6, 6) };
            plain.Click += (s, e) => { S.BaseImage = "none"; Changed(false); BuildTab(); };
            bgBtns.Children.Add(choose); bgBtns.Children.Add(useCur); bgBtns.Children.Add(plain);
            content.Children.Add(bgBtns);

            var restore = new Button { Content = "Restore original wallpaper", HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 6, 0, 0) };
            restore.Click += (s, e) =>
            {
                string o = S.OriginalWallpaper;
                if (string.IsNullOrEmpty(o) || !File.Exists(o)) o = S.BaseImage;
                if (!string.IsNullOrEmpty(o) && File.Exists(o)) { Wall.Set(o, false); SetStatus("Original wallpaper restored", false); }
                else SetStatus("Original wallpaper file not found", true);
            };
            content.Children.Add(restore);
            content.Children.Add(Hint("Your original image is never modified; Ayah Wall writes its own copy."));

            content.Children.Add(H("About"));
            var folder = new Button { Content = "Open data folder", HorizontalAlignment = HorizontalAlignment.Left };
            folder.Click += (s, e) => System.Diagnostics.Process.Start("explorer.exe", Paths.Dir);
            content.Children.Add(folder);
            content.Children.Add(Hint("Verse text from api.alquran.cloud, cached for offline use."));
        }

        // ---------- actions ----------
        void OnCurrent()
        {
            var v = Program.Current;
            if (v == null) return;
            nowTitle.Text = v.Surah + "  ·  " + v.Ref;
            var item = Library.Items.FirstOrDefault(i => i[0] == v.Ref.ToString());
            string tr = v.Ayat.Count > 0 ? v.Ayat[0].Tr : "";
            nowSub.Text = item != null ? item[1] : tr;
            SetStatus(S.Verses.Contains(v.Ref.ToString()) ? "In your rotation" : "Preview only — not in rotation", false);
            RenderPreview();
            RefreshLib();
        }

        void RenderPreview()
        {
            var b = WF.Screen.PrimaryScreen.Bounds;
            int inset = b.Bottom - WF.Screen.PrimaryScreen.WorkingArea.Bottom;
            int w = 1280, h = (int)Math.Round(1280.0 * b.Height / b.Width);
            double k = (double)w / b.Width;
            var img = Renderer.Render(S, Program.Current, w, h, (int)(inset * k), Renderer.LoadBase(S.BaseImage, w));
            preview.Width = w; preview.Height = h;
            preview.CornerRadius = new CornerRadius(14);
            preview.Background = new ImageBrush(img) { Stretch = Stretch.Fill };
        }

        async void Extend(int dir)
        {
            var r = Quran.Parse(S.Current);
            if (r == null) return;
            int n = Quran.Counts[r.S - 1];
            var nr = new Ref { S = r.S, A1 = r.A1, A2 = r.A2 };
            if (dir < 0) { if (nr.A1 <= 1) { SetStatus("Already at the first ayah", true); return; } nr.A1--; }
            else { if (nr.A2 >= n) { SetStatus("Already at the last ayah of the surah", true); return; } nr.A2++; }
            if (nr.A2 - nr.A1 + 1 > Quran.MaxSpan) { SetStatus("Max " + Quran.MaxSpan + " ayat per entry", true); return; }
            string oldKey = r.ToString(), newKey = nr.ToString();
            int i = S.Verses.IndexOf(oldKey);
            if (i >= 0) S.Verses[i] = newKey;
            S.Current = newKey;
            Store.Save();
            await Program.LoadCurrent();
        }

        void DoApply()
        {
            if (Program.Current == null) return;
            try
            {
                Mouse.OverrideCursor = Cursors.Wait;
                Program.Apply();
                SetStatus("Wallpaper set ✓", false);
            }
            catch (Exception ex) { SetStatus("Failed: " + ex.Message, true); }
            finally { Mouse.OverrideCursor = null; }
        }
    }
}
