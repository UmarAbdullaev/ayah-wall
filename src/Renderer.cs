// Composes base image + verse card into a bitmap (used for preview and the real wallpaper).
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;

namespace AyahWall
{
    static class Renderer
    {
        static string cachedKey;
        static BitmapSource cachedImg;

        public static BitmapSource LoadBase(string path, int decodeWidth)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return null;
            string key = path + "|" + decodeWidth + "|" + File.GetLastWriteTimeUtc(path).Ticks;
            if (key == cachedKey) return cachedImg;
            try
            {
                var b = new BitmapImage();
                using (var fs = File.OpenRead(path))
                {
                    b.BeginInit();
                    b.CacheOption = BitmapCacheOption.OnLoad;
                    b.StreamSource = fs;
                    if (decodeWidth > 0) b.DecodePixelWidth = decodeWidth;
                    b.EndInit();
                }
                b.Freeze();
                cachedKey = key; cachedImg = b;
                return b;
            }
            catch { return null; }
        }

        public static Color ParseColor(string hex, Color fallback)
        {
            try { return (Color)ColorConverter.ConvertFromString(hex); } catch { return fallback; }
        }

        static Brush DefaultBackground()
        {
            var g = new RadialGradientBrush { GradientOrigin = new Point(0.75, 0.3), Center = new Point(0.7, 0.35), RadiusX = 1.1, RadiusY = 1.1 };
            g.GradientStops.Add(new GradientStop(Color.FromRgb(0x2A, 0x26, 0x20), 0));
            g.GradientStops.Add(new GradientStop(Color.FromRgb(0x14, 0x15, 0x18), 0.55));
            g.GradientStops.Add(new GradientStop(Color.FromRgb(0x0B, 0x0C, 0x0E), 1));
            return g;
        }

        public static BitmapSource Render(Settings s, Verse v, int W, int H, int bottomInset, BitmapSource baseImg)
        {
            var root = new Canvas { Width = W, Height = H };
            TextOptions.SetTextFormattingMode(root, TextFormattingMode.Ideal);
            TextOptions.SetTextRenderingMode(root, TextRenderingMode.Grayscale);

            Brush bg = baseImg != null ? (Brush)new ImageBrush(baseImg) { Stretch = Stretch.UniformToFill } : DefaultBackground();
            root.Children.Add(new Border { Width = W, Height = H, Background = bg });

            if (v != null && v.Ayat.Count > 0)
            {
                double u = H / 1080.0;
                double m = s.Margin * H;
                double maxW = Math.Max(200 * u, s.Width * W);
                double availH = H - bottomInset - 2 * m;

                Border card = null;
                double k = u;
                for (int i = 0; i < 10; i++)
                {
                    card = BuildCard(s, v, k);
                    card.Measure(new Size(maxW, double.PositiveInfinity));
                    if (card.DesiredSize.Height <= availH) break;
                    k *= 0.9; // auto-shrink long passages
                }
                double cw = Math.Min(card.DesiredSize.Width, maxW), ch = card.DesiredSize.Height;
                card.Width = cw;

                int col = s.Position % 3, row = s.Position / 3;
                double x = col == 0 ? m : col == 1 ? (W - cw) / 2 : W - m - cw;
                double y = row == 0 ? m : row == 1 ? (H - bottomInset - ch) / 2 : H - bottomInset - m - ch;
                Canvas.SetLeft(card, Math.Round(x));
                Canvas.SetTop(card, Math.Round(y));

                if (s.Style == "glass")
                {
                    var blur = RenderBlur(bg, Math.Max(32, W / 8), Math.Max(18, H / 8), 6);
                    card.Background = new ImageBrush(blur)
                    {
                        ViewboxUnits = BrushMappingMode.RelativeToBoundingBox,
                        Viewbox = new Rect(x / W, y / H, cw / W, ch / H),
                        Stretch = Stretch.Fill
                    };
                }
                root.Children.Add(card);
            }

            root.Measure(new Size(W, H));
            root.Arrange(new Rect(0, 0, W, H));
            root.UpdateLayout();
            var rtb = new RenderTargetBitmap(W, H, 96, 96, PixelFormats.Pbgra32);
            rtb.Render(root);
            rtb.Freeze();
            return rtb;
        }

        static BitmapSource RenderBlur(Brush bg, int w, int h, double radius)
        {
            var c = new Canvas { Width = w, Height = h, ClipToBounds = true };
            var b = new Border { Width = w + 4 * radius, Height = h + 4 * radius, Background = bg, Effect = new BlurEffect { Radius = radius, KernelType = KernelType.Gaussian } };
            Canvas.SetLeft(b, -2 * radius); Canvas.SetTop(b, -2 * radius);
            c.Children.Add(b);
            c.Measure(new Size(w, h)); c.Arrange(new Rect(0, 0, w, h)); c.UpdateLayout();
            var rtb = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
            rtb.Render(c);
            rtb.Freeze();
            return rtb;
        }

        static Border BuildCard(Settings s, Verse v, double k)
        {
            var fg = ParseColor(s.TextColor, Colors.White);
            var acc = ParseColor(s.AccentColor, Color.FromRgb(0xD8, 0xB6, 0x6A));
            bool darkText = (0.299 * fg.R + 0.587 * fg.G + 0.114 * fg.B) < 128;
            int col = s.Position % 3;
            var ta = col == 0 ? TextAlignment.Left : col == 1 ? TextAlignment.Center : TextAlignment.Right;
            var ha = col == 0 ? HorizontalAlignment.Left : col == 1 ? HorizontalAlignment.Center : HorizontalAlignment.Right;
            bool range = v.Ayat.Count > 1;
            double ls = s.LineSpacing; // 0 = lines touch, 1 = default, negative = overlap

            var stack = new StackPanel();
            Func<double, Thickness> gap = d => new Thickness(0, stack.Children.Count > 0 ? d : 0, 0, 0);

            if (s.ShowArabic)
            {
                double fs = 46 * k * s.ArabicSize;
                var tb = new TextBlock
                {
                    FlowDirection = FlowDirection.RightToLeft,
                    TextWrapping = TextWrapping.Wrap,
                    FontFamily = FontStore.Get(s.ArabicFont, true),
                    FontSize = fs,
                    Foreground = new SolidColorBrush(fg),
                    LineHeight = Math.Max(fs * 0.5, fs * (1 + 0.7 * ls)),
                    LineStackingStrategy = LineStackingStrategy.BlockLineHeight,
                    Padding = new Thickness(0, fs * 0.22, 0, 0), // headroom for high Quranic marks
                    // In RTL, Left/Right are mirrored: "Right" means visually left.
                    TextAlignment = ta == TextAlignment.Center ? TextAlignment.Center : ta == TextAlignment.Right ? TextAlignment.Left : TextAlignment.Right,
                };
                foreach (var a in v.Ayat)
                {
                    // Pause (waqf) marks come with a leading space; attach them to the word like a printed mushaf.
                    tb.Inlines.Add(new Run(System.Text.RegularExpressions.Regex.Replace(a.Ar, @"\s+([\u06D6-\u06DC])", "$1")));
                    if (range)
                        tb.Inlines.Add(new Run(" ﴿" + Quran.ArabicDigits(a.N) + "﴾ ") { Foreground = new SolidColorBrush(acc), FontSize = fs * 0.72 });
                }
                tb.Margin = gap(0);
                stack.Children.Add(tb);
            }

            bool hasLatin = (s.ShowTranslit && v.Ayat.Any(a => a.Tl != "")) || (s.ShowTranslation && v.Ayat.Any(a => a.Tr != ""));
            if (s.ShowDivider && s.ShowArabic && hasLatin)
            {
                stack.Children.Add(new Border
                {
                    Height = Math.Max(1, 1.5 * k), Width = 40 * k, Background = new SolidColorBrush(acc), Opacity = 0.75,
                    HorizontalAlignment = ha, Margin = new Thickness(0, 18 * k, 0, 2 * k)
                });
            }

            var textFont = FontStore.Get(s.TextFont, false);

            if (s.ShowTranslit && v.Ayat.Any(a => a.Tl != ""))
            {
                double fs = 18 * k * s.TextSize;
                var tb = new TextBlock
                {
                    TextWrapping = TextWrapping.Wrap, FontFamily = textFont, FontSize = fs, FontStyle = FontStyles.Italic,
                    Foreground = new SolidColorBrush(fg), Opacity = 0.7, TextAlignment = ta, LineHeight = Math.Max(fs * 0.5, fs * (1 + 0.45 * ls)),
                    Text = string.Join("  ", v.Ayat.Select(a => a.Tl))
                };
                tb.Margin = gap(14 * k);
                stack.Children.Add(tb);
            }

            if (s.ShowTranslation && v.Ayat.Any(a => a.Tr != ""))
            {
                double fs = 21 * k * s.TextSize;
                bool rtl = Quran.IsRtl(s.Translation);
                var tb = new TextBlock
                {
                    TextWrapping = TextWrapping.Wrap, FontFamily = textFont, FontSize = fs,
                    Foreground = new SolidColorBrush(fg), Opacity = 0.9, LineHeight = Math.Max(fs * 0.5, fs * (1 + 0.5 * ls)),
                    FlowDirection = rtl ? FlowDirection.RightToLeft : FlowDirection.LeftToRight,
                    TextAlignment = !rtl || ta == TextAlignment.Center ? ta : ta == TextAlignment.Right ? TextAlignment.Left : TextAlignment.Right,
                };
                bool first = true;
                foreach (var a in v.Ayat)
                {
                    if (!first) tb.Inlines.Add(new Run(" "));
                    if (range) tb.Inlines.Add(new Run(a.N + "  ") { Foreground = new SolidColorBrush(acc), FontSize = fs * 0.7, FontWeight = FontWeights.SemiBold, BaselineAlignment = BaselineAlignment.Superscript });
                    tb.Inlines.Add(new Run(a.Tr));
                    first = false;
                }
                tb.Margin = gap(14 * k);
                stack.Children.Add(tb);
            }

            if (s.ShowReference)
            {
                double fs = 14 * k * s.RefSize;
                var tb = new TextBlock
                {
                    FontFamily = textFont, FontSize = fs, FontWeight = FontWeights.SemiBold,
                    Foreground = new SolidColorBrush(acc), TextAlignment = ta,
                    Text = v.Surah + "  ·  " + v.Ref
                };
                tb.Margin = gap(18 * k);
                stack.Children.Add(tb);
            }

            var inner = new Border { Child = stack };
            var outer = new Border { Child = inner };
            double radius = 22 * k;

            if (s.Style == "none")
            {
                stack.Effect = new DropShadowEffect
                {
                    BlurRadius = 18 * k, ShadowDepth = 0, Opacity = 0.75,
                    Color = darkText ? Colors.White : Colors.Black
                };
                inner.Padding = new Thickness(8 * k);
            }
            else
            {
                double alpha = s.Style == "solid" ? Math.Min(1, s.Opacity + 0.45) : s.Opacity;
                var tint = darkText ? Color.FromArgb((byte)(alpha * 255), 250, 248, 244) : Color.FromArgb((byte)(alpha * 255), 10, 10, 12);
                inner.Background = new SolidColorBrush(tint);
                inner.BorderBrush = new SolidColorBrush(darkText ? Color.FromArgb(40, 0, 0, 0) : Color.FromArgb(34, 255, 255, 255));
                inner.BorderThickness = new Thickness(Math.Max(1, k));
                inner.CornerRadius = new CornerRadius(radius);
                inner.Padding = new Thickness(36 * k, 30 * k, 36 * k, 30 * k);
                outer.CornerRadius = new CornerRadius(radius);
            }
            return outer;
        }
    }
}
