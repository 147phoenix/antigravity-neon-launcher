using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;

namespace AntigravityNeonWrite
{
    public class LauncherConfig
    {
        public string UserNameEn = "Explorer";
        public string UserNameZh = "旅人";
        public string GreetingEn = "";
        public string GreetingZhOverride = "";
        public string EndingTitleZh = "让灵感  挣脱重力";
        public string EndingSubtitleEn = "B E Y O N D   G R A V I T Y     B E Y O N D   L I M I T S";
        public string[] DayQuotes = new string[]
        {
            "新的灵感  正在苏醒",
            "每一个想法  都是一颗星",
            "重力有界  灵感无界",
            "未知之处  皆有可能",
            "星辰就绪  灵感启航",
            "今天也值得期待",
            "重力之外  皆是可能"
        };
        public string[] NightQuotes = new string[]
        {
            "夜色正好  灵感未眠",
            "每一个想法  都是一颗星",
            "重力之外  皆是可能"
        };

        public double SpeedScale = 1.0;
        public bool PreviewOnly = false;
        public bool EnableLogoInject = true;

        public string AntigravityExe = "";
        public string ProxyUrl = "";
        public string NodeExe = "";
        public int DebugPort = 19222;
        public string ExtraArgs = "";

        public static LauncherConfig Load(string baseDir)
        {
            LauncherConfig cfg = new LauncherConfig();
            string iniPath = System.IO.Path.Combine(baseDir, "config.ini");
            if (!File.Exists(iniPath)) return cfg;

            try
            {
                string[] lines = File.ReadAllLines(iniPath, Encoding.UTF8);
                foreach (string rawLine in lines)
                {
                    string line = rawLine.Trim();
                    if (line.Length == 0 || line.StartsWith("#") || line.StartsWith(";") || line.StartsWith("["))
                        continue;

                    int eq = line.IndexOf('=');
                    if (eq < 0) continue;

                    string key = line.Substring(0, eq).Trim().ToLowerInvariant();
                    string val = line.Substring(eq + 1).Trim();

                    switch (key)
                    {
                        case "user_name_en":
                            cfg.UserNameEn = val;
                            break;
                        case "user_name_zh":
                            cfg.UserNameZh = val;
                            break;
                        case "greeting_en":
                            cfg.GreetingEn = val;
                            break;
                        case "greeting_zh_override":
                            cfg.GreetingZhOverride = val;
                            break;
                        case "ending_title_zh":
                            if (val.Length > 0) cfg.EndingTitleZh = val;
                            break;
                        case "ending_subtitle_en":
                            cfg.EndingSubtitleEn = val;
                            break;
                        case "day_quotes":
                            string[] dq = SplitPipeList(val);
                            if (dq.Length > 0) cfg.DayQuotes = dq;
                            break;
                        case "night_quotes":
                            string[] nq = SplitPipeList(val);
                            if (nq.Length > 0) cfg.NightQuotes = nq;
                            break;
                        case "speed_scale":
                            double sc;
                            if (double.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out sc) && sc >= 0.3 && sc <= 3.0)
                                cfg.SpeedScale = sc;
                            break;
                        case "preview_only":
                            cfg.PreviewOnly = ParseBool(val, false);
                            break;
                        case "enable_logo_inject":
                            cfg.EnableLogoInject = ParseBool(val, true);
                            break;
                        case "antigravity_exe":
                            cfg.AntigravityExe = Environment.ExpandEnvironmentVariables(val.Trim('"'));
                            break;
                        case "proxy_url":
                            cfg.ProxyUrl = val.Trim('"');
                            break;
                        case "node_exe":
                            cfg.NodeExe = Environment.ExpandEnvironmentVariables(val.Trim('"'));
                            break;
                        case "debug_port":
                            int port;
                            if (int.TryParse(val, out port) && port > 0 && port < 65536)
                                cfg.DebugPort = port;
                            break;
                        case "extra_args":
                            cfg.ExtraArgs = val;
                            break;
                    }
                }
            }
            catch { }

            return cfg;
        }

        private static string[] SplitPipeList(string val)
        {
            if (string.IsNullOrEmpty(val)) return new string[0];
            string[] parts = val.Split('|');
            List<string> clean = new List<string>();
            foreach (string p in parts)
            {
                string t = p.Trim();
                if (t.Length > 0) clean.Add(t);
            }
            return clean.ToArray();
        }

        private static bool ParseBool(string val, bool fallback)
        {
            if (string.IsNullOrEmpty(val)) return fallback;
            string v = val.Trim().ToLowerInvariant();
            if (v == "true" || v == "1" || v == "yes" || v == "on") return true;
            if (v == "false" || v == "0" || v == "no" || v == "off") return false;
            return fallback;
        }

        public string ResolveAntigravityExe()
        {
            if (!string.IsNullOrEmpty(AntigravityExe) && File.Exists(AntigravityExe))
                return AntigravityExe;

            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            string programFilesX86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);

            string[] candidates = new string[]
            {
                System.IO.Path.Combine(localAppData, @"Programs\antigravity\Antigravity.exe"),
                System.IO.Path.Combine(localAppData, @"Programs\Antigravity\Antigravity.exe"),
                System.IO.Path.Combine(programFiles, @"Antigravity\Antigravity.exe"),
                System.IO.Path.Combine(programFilesX86, @"Antigravity\Antigravity.exe")
            };

            foreach (string c in candidates)
            {
                if (File.Exists(c)) return c;
            }

            return candidates[0];
        }

        public string ResolveNodeExe()
        {
            if (!string.IsNullOrEmpty(NodeExe) && File.Exists(NodeExe))
                return NodeExe;

            string pathEnv = Environment.GetEnvironmentVariable("PATH") ?? "";
            foreach (string dir in pathEnv.Split(';'))
            {
                string trimmed = dir.Trim().Trim('"');
                if (trimmed.Length == 0) continue;
                try
                {
                    string candidate = System.IO.Path.Combine(trimmed, "node.exe");
                    if (File.Exists(candidate)) return candidate;
                }
                catch { }
            }

            string programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string[] commonNodes = new string[]
            {
                System.IO.Path.Combine(programFiles, @"nodejs\node.exe"),
                System.IO.Path.Combine(localAppData, @"Programs\nodejs\node.exe"),
                @"D:\nodejs\node.exe",
                @"C:\nodejs\node.exe"
            };
            foreach (string c in commonNodes)
            {
                if (File.Exists(c)) return c;
            }

            return "node.exe";
        }
    }

    public class Program
    {
        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [STAThread]
        public static void Main(string[] args)
        {
            try { SetProcessDPIAware(); } catch { }

            LauncherConfig cfg = LauncherConfig.Load(AppDomain.CurrentDomain.BaseDirectory);

            foreach (string arg in args)
            {
                string a = arg.ToLowerInvariant();
                if (a == "--preview" || a == "-p") cfg.PreviewOnly = true;
                else if (a == "--fast" || a == "-f") cfg.SpeedScale = 0.85;
            }

            Application app = new Application();
            AntigravityUniverseWindow win = new AntigravityUniverseWindow(cfg);
            app.Run(win);
        }
    }

    public class AntigravityUniverseWindow : Window
    {
        private const double StageW = 1000.0;
        private const double StageH = 562.5;

        private readonly LauncherConfig _cfg;
        private readonly bool _previewOnly;
        private readonly double _speedScale;
        private readonly Stopwatch _clock = new Stopwatch();
        private readonly Random _rng = new Random();

        private bool _appLaunched = false;
        private volatile bool _clientReady = false;
        private double _skipStartSec = -1;
        private double _fadeOutStartSec = -1;

        private Grid _screenBackdrop;
        private Canvas _stageCanvas;

        // Flowing rainbow prism brushes
        private LinearGradientBrush _textAuroraBrush;
        private LinearGradientBrush _subAuroraBrush;
        private TranslateTransform _textGradFlowTransform;
        private TranslateTransform _subGradFlowTransform;

        // Act 01: "Hello <Name>" + animated Google 4-color curve underline
        private StackPanel _act1Panel;
        private TranslateTransform _act1Shift;
        private ScaleTransform _act1Scale;
        private System.Windows.Shapes.Path _act1Underline;

        // Act 02: Ma Shan Zheng calligraphy greeting + LXGW WenKai quote + 4 Google dots
        private StackPanel _act2Panel;
        private TranslateTransform _act2Shift;
        private ScaleTransform _act2Scale;
        private TextBlock _act2Quote;
        private StackPanel _act2Dots;

        // Act 03: GPU-accelerated StrokeDashOffset Google 4-color neon cursive "antigravity"
        private Canvas _inkLayer;
        private LinearGradientBrush _googleNeonBrush;
        private TranslateTransform _inkGradFlowTransform;
        private Ellipse _penTipOrb;
        private TranslateTransform _penTipMove;

        // Zero-layout-thrash TranslateTransform particles
        private class TrailMote
        {
            public Ellipse Dot;
            public TranslateTransform Move;
            public double HalfSize;
            public double Age;
            public double Dx;
            public double Dy;
        }
        private readonly List<TrailMote> _trailMotes = new List<TrailMote>();

        private class GatherMote
        {
            public Ellipse Dot;
            public TranslateTransform Move;
            public double HalfSize;
            public Point StartPos;
            public Point EndPos;
            public double Delay;
            public double Bend;
        }
        private readonly List<GatherMote> _gatherMotes = new List<GatherMote>();

        // Static pre-frozen Path geometries driven purely by StrokeDashOffset (zero per-frame allocations!)
        private class StrokeLayer
        {
            public List<Point> Points;
            public List<double> Dists;
            public double Length;
            public double VisualLength;
            public double StartDist;
            public System.Windows.Shapes.Path[] Paths;
            public double[] DashUnits;
        }
        private readonly List<StrokeLayer> _strokes = new List<StrokeLayer>();
        private double _totalVisualLen = 0;

        // Act 04: Hero Antigravity Nebula Arch Logo + Ending Title & Subtitle
        private Canvas _heroLogoHost;
        private TranslateTransform _heroLogoFloat;
        private ScaleTransform _heroLogoScale;
        private LinearGradientBrush _heroArchBrush;
        private RotateTransform _heroArchRot;

        private StackPanel _endingPanel;
        private TranslateTransform _endingShift;
        private ScaleTransform _endingScale;
        private TextBlock _endingSubText;

        [DllImport("user32.dll")]
        private static extern int GetWindowLong(IntPtr hwnd, int index);
        [DllImport("user32.dll")]
        private static extern int SetWindowLong(IntPtr hwnd, int index, int newStyle);
        private const int GWL_EXSTYLE = -20;
        private const int WS_EX_TRANSPARENT = 0x00000020;
        private const int WS_EX_TOOLWINDOW = 0x00000080;

        public AntigravityUniverseWindow(LauncherConfig cfg)
        {
            _cfg = cfg;
            _previewOnly = cfg.PreviewOnly;
            _speedScale = cfg.SpeedScale;

            Title = "Antigravity";
            WindowState = WindowState.Maximized;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            Topmost = true;
            ShowInTaskbar = false;
            ResizeMode = ResizeMode.NoResize;
            Cursor = Cursors.Arrow;

            TextOptions.SetTextFormattingMode(this, TextFormattingMode.Ideal);
            TextOptions.SetTextRenderingMode(this, TextRenderingMode.Grayscale);

            BuildScene();

            Loaded += OnLoaded;
            KeyDown += (s, e) =>
            {
                if (e.Key == Key.Escape || e.Key == Key.Space || e.Key == Key.Enter)
                    TriggerFastFade();
            };
            MouseLeftButtonDown += (s, e) =>
            {
                if (_clock.Elapsed.TotalSeconds > 0.35)
                    TriggerFastFade();
            };
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            IntPtr hwnd = new WindowInteropHelper(this).Handle;
            int exStyle = GetWindowLong(hwnd, GWL_EXSTYLE);
            SetWindowLong(hwnd, GWL_EXSTYLE, exStyle | WS_EX_TOOLWINDOW);
        }

        private void EnableClickThrough()
        {
            try
            {
                IntPtr hwnd = new WindowInteropHelper(this).Handle;
                int exStyle = GetWindowLong(hwnd, GWL_EXSTYLE);
                SetWindowLong(hwnd, GWL_EXSTYLE, exStyle | WS_EX_TRANSPARENT);
            }
            catch { }
        }

        private void TriggerFastFade()
        {
            if (_skipStartSec < 0)
            {
                LaunchAntigravityIfNeeded();
                EnableClickThrough();
                _skipStartSec = _clock.Elapsed.TotalSeconds;
            }
        }

        private static double DeterministicRng(int seed)
        {
            double n = Math.Sin(seed * 127.1 + 311.7) * 43758.5453;
            return n - Math.Floor(n);
        }

        private string BuildAct1Greeting()
        {
            if (!string.IsNullOrEmpty(_cfg.GreetingEn))
                return _cfg.GreetingEn;
            if (string.IsNullOrEmpty(_cfg.UserNameEn))
                return "Hello";
            return "Hello " + _cfg.UserNameEn;
        }

        private static string AppendZhName(string prefix, string nameZh)
        {
            if (string.IsNullOrEmpty(nameZh)) return prefix;
            return prefix + "  " + nameZh;
        }

        private void SelectCopy(out string greeting, out string quote)
        {
            int h = DateTime.Now.Hour;
            string nameZh = _cfg.UserNameZh ?? "";

            if (h < 5 || h >= 22)
            {
                greeting = AppendZhName("夜深了", nameZh);
                quote = _cfg.NightQuotes[_rng.Next(_cfg.NightQuotes.Length)];
            }
            else if (h < 11)
            {
                greeting = _rng.NextDouble() < 0.65 ? AppendZhName("早上好", nameZh) : AppendZhName("欢迎回来", nameZh);
                quote = PickDayQuote();
            }
            else if (h < 14)
            {
                greeting = _rng.NextDouble() < 0.55 ? AppendZhName("中午好", nameZh) : AppendZhName("欢迎回来", nameZh);
                quote = PickDayQuote();
            }
            else if (h < 18)
            {
                greeting = _rng.NextDouble() < 0.55 ? AppendZhName("下午好", nameZh) : AppendZhName("欢迎回来", nameZh);
                quote = PickDayQuote();
            }
            else
            {
                greeting = _rng.NextDouble() < 0.50 ? AppendZhName("晚上好", nameZh) : AppendZhName("欢迎回来", nameZh);
                quote = PickDayQuote();
            }

            if (!string.IsNullOrEmpty(_cfg.GreetingZhOverride))
            {
                greeting = _cfg.GreetingZhOverride;
            }
        }

        private string PickDayQuote()
        {
            return _cfg.DayQuotes[_rng.Next(_cfg.DayQuotes.Length)];
        }

        private void BuildScene()
        {
            string greeting, quote;
            SelectCopy(out greeting, out quote);

            FontFamily scriptEnFont = new FontFamily("Segoe Script, Gabriola, Georgia");
            FontFamily modernEnFont = new FontFamily("Century Gothic, Segoe UI Variable Display, Segoe UI");
            FontFamily mashanFont = new FontFamily("Microsoft YaHei UI");
            FontFamily wenkaiFont = new FontFamily("Microsoft YaHei UI");

            try
            {
                string fontDir = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "fonts");
                Uri fontBaseUri = new Uri(fontDir.TrimEnd('\\') + "\\", UriKind.Absolute);
                if (File.Exists(System.IO.Path.Combine(fontDir, "ma-shan-zheng.ttf")))
                {
                    mashanFont = new FontFamily(fontBaseUri, "./#Ma Shan Zheng");
                }
                if (File.Exists(System.IO.Path.Combine(fontDir, "LXGWWenKai-Light.ttf")))
                {
                    wenkaiFont = new FontFamily(fontBaseUri, "./#LXGW WenKai");
                }
            }
            catch { }

            RadialGradientBrush paperWhite = new RadialGradientBrush
            {
                Center = new Point(0.5, 0.43),
                GradientOrigin = new Point(0.5, 0.43),
                RadiusX = 0.78,
                RadiusY = 0.78
            };
            paperWhite.GradientStops.Add(new GradientStop(Color.FromRgb(255, 255, 255), 0.15));
            paperWhite.GradientStops.Add(new GradientStop(Color.FromRgb(246, 246, 250), 1.00));
            paperWhite.Freeze();

            _screenBackdrop = new Grid
            {
                Background = paperWhite,
                Opacity = 0.0
            };

            // Flowing rainbow brushes for all headlines
            _textGradFlowTransform = new TranslateTransform(0, 0);
            _textAuroraBrush = new LinearGradientBrush
            {
                StartPoint = new Point(0.0, 0.2),
                EndPoint = new Point(1.0, 0.8),
                SpreadMethod = GradientSpreadMethod.Reflect,
                RelativeTransform = _textGradFlowTransform
            };
            _textAuroraBrush.GradientStops.Add(new GradientStop(Color.FromRgb(234, 67, 53), 0.00));
            _textAuroraBrush.GradientStops.Add(new GradientStop(Color.FromRgb(251, 133, 24), 0.20));
            _textAuroraBrush.GradientStops.Add(new GradientStop(Color.FromRgb(245, 178, 12), 0.36));
            _textAuroraBrush.GradientStops.Add(new GradientStop(Color.FromRgb(46, 174, 92), 0.56));
            _textAuroraBrush.GradientStops.Add(new GradientStop(Color.FromRgb(28, 178, 218), 0.76));
            _textAuroraBrush.GradientStops.Add(new GradientStop(Color.FromRgb(66, 133, 244), 0.88));
            _textAuroraBrush.GradientStops.Add(new GradientStop(Color.FromRgb(147, 88, 247), 1.00));

            _subGradFlowTransform = new TranslateTransform(0, 0);
            _subAuroraBrush = new LinearGradientBrush
            {
                StartPoint = new Point(0.0, 0.5),
                EndPoint = new Point(1.0, 0.5),
                SpreadMethod = GradientSpreadMethod.Reflect,
                RelativeTransform = _subGradFlowTransform
            };
            _subAuroraBrush.GradientStops.Add(new GradientStop(Color.FromRgb(98, 128, 232), 0.00));
            _subAuroraBrush.GradientStops.Add(new GradientStop(Color.FromRgb(152, 108, 226), 0.50));
            _subAuroraBrush.GradientStops.Add(new GradientStop(Color.FromRgb(218, 104, 148), 1.00));

            DropShadowEffect softTitleGlow = new DropShadowEffect
            {
                Color = Color.FromRgb(124, 146, 245),
                BlurRadius = 12,
                ShadowDepth = 0,
                Opacity = 0.18
            };
            softTitleGlow.Freeze();

            _stageCanvas = new Canvas
            {
                Width = StageW,
                Height = StageH,
                Background = Brushes.Transparent,
                ClipToBounds = false
            };

            Viewbox vb = new Viewbox
            {
                Stretch = Stretch.Uniform,
                Child = _stageCanvas
            };
            _screenBackdrop.Children.Add(vb);

            // =========================================================================
            // ACT 01 · 初见: "Hello <UserNameEn>" + Animated Google 4-color Underline
            // =========================================================================
            _act1Panel = new StackPanel
            {
                Width = StageW,
                HorizontalAlignment = HorizontalAlignment.Center,
                Opacity = 0.0,
                RenderTransformOrigin = new Point(0.5, 0.5),
                CacheMode = new BitmapCache(2.0)
            };
            TransformGroup tg1 = new TransformGroup();
            _act1Scale = new ScaleTransform(1.0, 1.0);
            _act1Shift = new TranslateTransform(0, 0);
            tg1.Children.Add(_act1Scale);
            tg1.Children.Add(_act1Shift);
            _act1Panel.RenderTransform = tg1;

            TextBlock helloText = new TextBlock
            {
                Text = BuildAct1Greeting(),
                FontFamily = scriptEnFont,
                FontStyle = FontStyles.Italic,
                FontSize = 68,
                Foreground = _textAuroraBrush,
                TextAlignment = TextAlignment.Center,
                Padding = new Thickness(16, 4, 16, 4),
                Effect = softTitleGlow
            };

            LinearGradientBrush lineGrad = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0),
                EndPoint = new Point(1, 0)
            };
            lineGrad.GradientStops.Add(new GradientStop(Color.FromRgb(66, 133, 244), 0.00));
            lineGrad.GradientStops.Add(new GradientStop(Color.FromRgb(234, 67, 53), 0.34));
            lineGrad.GradientStops.Add(new GradientStop(Color.FromRgb(251, 188, 5), 0.65));
            lineGrad.GradientStops.Add(new GradientStop(Color.FromRgb(52, 168, 83), 1.00));
            lineGrad.Freeze();

            Geometry underGeom = Geometry.Parse("M 3,6 Q 108,0 217,5");
            underGeom.Freeze();

            _act1Underline = new System.Windows.Shapes.Path
            {
                Data = underGeom,
                Width = 220,
                Height = 10,
                Stroke = lineGrad,
                StrokeThickness = 2.2,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                StrokeDashArray = new DoubleCollection { 105, 105 },
                StrokeDashOffset = 105,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 6, 0, 0)
            };

            _act1Panel.Children.Add(helloText);
            _act1Panel.Children.Add(_act1Underline);
            Canvas.SetLeft(_act1Panel, 0);
            Canvas.SetTop(_act1Panel, 214);
            _stageCanvas.Children.Add(_act1Panel);

            // =========================================================================
            // ACT 02 · 苏醒: Ma Shan Zheng Greeting + LXGW WenKai Quote + 4 Google Dots
            // =========================================================================
            _act2Panel = new StackPanel
            {
                Width = StageW,
                HorizontalAlignment = HorizontalAlignment.Center,
                Opacity = 0.0,
                RenderTransformOrigin = new Point(0.5, 0.5),
                CacheMode = new BitmapCache(2.0)
            };
            TransformGroup tg2 = new TransformGroup();
            _act2Scale = new ScaleTransform(1.0, 1.0);
            _act2Shift = new TranslateTransform(0, 0);
            tg2.Children.Add(_act2Scale);
            tg2.Children.Add(_act2Shift);
            _act2Panel.RenderTransform = tg2;

            TextBlock greetText = new TextBlock
            {
                Text = greeting,
                FontFamily = mashanFont,
                FontSize = 64,
                Foreground = _textAuroraBrush,
                TextAlignment = TextAlignment.Center,
                Padding = new Thickness(20, 4, 20, 4),
                Effect = softTitleGlow
            };

            _act2Quote = new TextBlock
            {
                Text = SpaceOutSub(quote),
                FontFamily = wenkaiFont,
                FontSize = 19,
                FontWeight = FontWeights.Light,
                Foreground = _subAuroraBrush,
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 14, 0, 0),
                Opacity = 0.0
            };

            _act2Dots = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 22, 0, 0),
                Opacity = 0.0
            };
            Color[] dotCols = new Color[]
            {
                Color.FromRgb(66, 133, 244),
                Color.FromRgb(234, 67, 53),
                Color.FromRgb(251, 188, 5),
                Color.FromRgb(52, 168, 83)
            };
            for (int i = 0; i < 4; i++)
            {
                SolidColorBrush db = new SolidColorBrush(dotCols[i]);
                db.Freeze();
                _act2Dots.Children.Add(new Ellipse
                {
                    Width = 5.5,
                    Height = 5.5,
                    Fill = db,
                    Margin = new Thickness(4.5, 0, 4.5, 0)
                });
            }

            _act2Panel.Children.Add(greetText);
            _act2Panel.Children.Add(_act2Quote);
            _act2Panel.Children.Add(_act2Dots);
            Canvas.SetLeft(_act2Panel, 0);
            Canvas.SetTop(_act2Panel, 198);
            _stageCanvas.Children.Add(_act2Panel);

            // =========================================================================
            // ACT 03 · 绽放: GPU-Fast Multi-Layer Neon Handwriting (Zero BlurEffect Lag!)
            // =========================================================================
            BuildAct3InkAndParticles();

            // =========================================================================
            // ACT 04 · 启航: Nebula Arch Hero Logo + Ending Title & Subtitle
            // =========================================================================
            BuildAct4HeroLogoAndEnding(mashanFont, modernEnFont, softTitleGlow);

            Content = _screenBackdrop;
        }

        private Point MapInkToStage(Point inkPt)
        {
            double scale = 780.0 / 752.0;
            return new Point(
                110.0 + (inkPt.X - 58.0) * scale,
                281.25 + (inkPt.Y - 174.0) * scale
            );
        }

        private Point LocateOnInk(double fraction)
        {
            double d = Clamp01(fraction) * _totalVisualLen;
            StrokeLayer target = _strokes[_strokes.Count - 1];
            for (int i = 0; i < _strokes.Count; i++)
            {
                if (d <= _strokes[i].StartDist + _strokes[i].VisualLength)
                {
                    target = _strokes[i];
                    break;
                }
            }
            double localFrac = Clamp01((d - target.StartDist) / target.VisualLength);
            double dist = localFrac * target.Length;
            for (int i = 1; i < target.Dists.Count; i++)
            {
                if (target.Dists[i] >= dist)
                {
                    double prevD = target.Dists[i - 1];
                    double segD = Math.Max(0.0001, target.Dists[i] - prevD);
                    double r = (dist - prevD) / segD;
                    Point p0 = target.Points[i - 1];
                    Point p1 = target.Points[i];
                    return new Point(p0.X + (p1.X - p0.X) * r, p0.Y + (p1.Y - p0.Y) * r);
                }
            }
            return target.Points[target.Points.Count - 1];
        }

        private static StreamGeometry BuildFrozenGeometry(List<Point> pts)
        {
            StreamGeometry geom = new StreamGeometry();
            using (StreamGeometryContext ctx = geom.Open())
            {
                ctx.BeginFigure(pts[0], false, false);
                for (int i = 1; i < pts.Count; i++)
                {
                    ctx.LineTo(pts[i], true, true);
                }
            }
            geom.Freeze();
            return geom;
        }

        private void BuildAct3InkAndParticles()
        {
            _inkLayer = new Canvas
            {
                Width = StageW,
                Height = StageH,
                Background = Brushes.Transparent,
                Opacity = 0.0
            };

            _inkGradFlowTransform = new TranslateTransform(0, 0);
            _googleNeonBrush = new LinearGradientBrush
            {
                MappingMode = BrushMappingMode.Absolute,
                StartPoint = new Point(120, 250),
                EndPoint = new Point(880, 265),
                SpreadMethod = GradientSpreadMethod.Reflect,
                Transform = _inkGradFlowTransform
            };
            _googleNeonBrush.GradientStops.Add(new GradientStop(Color.FromRgb(234, 67, 53), 0.00));
            _googleNeonBrush.GradientStops.Add(new GradientStop(Color.FromRgb(251, 140, 30), 0.20));
            _googleNeonBrush.GradientStops.Add(new GradientStop(Color.FromRgb(251, 188, 5), 0.36));
            _googleNeonBrush.GradientStops.Add(new GradientStop(Color.FromRgb(52, 168, 83), 0.60));
            _googleNeonBrush.GradientStops.Add(new GradientStop(Color.FromRgb(34, 184, 207), 0.78));
            _googleNeonBrush.GradientStops.Add(new GradientStop(Color.FromRgb(66, 133, 244), 1.00));

            SolidColorBrush coreWhite = new SolidColorBrush(Color.FromArgb(205, 255, 255, 255));
            coreWhite.Freeze();

            double[][][] rawStrokes = new double[][][]
            {
                new double[][] {
                    new double[]{120, 142}, new double[]{105, 130}, new double[]{87, 136}, new double[]{78, 158},
                    new double[]{82, 181}, new double[]{99, 185}, new double[]{118, 166}, new double[]{126, 139},
                    new double[]{122, 179}, new double[]{131, 185}, new double[]{145, 168},
                    new double[]{152, 142}, new double[]{146, 183}, new double[]{154, 159}, new double[]{171, 138},
                    new double[]{187, 146}, new double[]{183, 179}, new double[]{194, 185}, new double[]{214, 164},
                    new double[]{234, 92}, new double[]{222, 164}, new double[]{226, 185}, new double[]{246, 178}, new double[]{266, 156},
                    new double[]{272, 142}, new double[]{266, 179}, new double[]{276, 185}, new double[]{296, 166}
                },
                new double[][] {
                    new double[]{344, 143}, new double[]{329, 133}, new double[]{310, 141}, new double[]{302, 164},
                    new double[]{310, 183}, new double[]{330, 176}, new double[]{346, 145},
                    new double[]{336, 218}, new double[]{320, 242}, new double[]{300, 242}, new double[]{296, 226},
                    new double[]{314, 200}, new double[]{354, 167},
                    new double[]{368, 140}, new double[]{376, 138}, new double[]{387, 144}, new double[]{385, 178},
                    new double[]{396, 185}, new double[]{418, 166},
                    new double[]{456, 143}, new double[]{442, 133}, new double[]{422, 143}, new double[]{416, 168},
                    new double[]{424, 184}, new double[]{444, 174}, new double[]{458, 143},
                    new double[]{454, 179}, new double[]{464, 185}, new double[]{484, 164},
                    new double[]{492, 142}, new double[]{502, 182}, new double[]{510, 185}, new double[]{533, 143}, new double[]{546, 156},
                    new double[]{558, 142}, new double[]{552, 179}, new double[]{562, 185}, new double[]{582, 164},
                    new double[]{602, 92}, new double[]{590, 164}, new double[]{594, 185}, new double[]{614, 179}, new double[]{634, 158},
                    new double[]{644, 142}, new double[]{638, 174}, new double[]{648, 185}, new double[]{668, 170}, new double[]{682, 142},
                    new double[]{672, 218}, new double[]{656, 244}, new double[]{636, 242}, new double[]{636, 224},
                    new double[]{664, 196}, new double[]{724, 169}, new double[]{786, 152}
                },
                new double[][] { new double[]{208, 121}, new double[]{232, 117}, new double[]{256, 114} },
                new double[][] { new double[]{276, 115}, new double[]{280, 113} },
                new double[][] { new double[]{562, 115}, new double[]{566, 113} },
                new double[][] { new double[]{578, 121}, new double[]{602, 117}, new double[]{626, 114} }
            };

            double[] layerWidths  = new double[] { 20.0, 13.0, 8.2, 5.2, 1.5 };
            double[] layerAlphas  = new double[] { 0.065, 0.12, 0.24, 0.96, 0.78 };

            foreach (double[][] raw in rawStrokes)
            {
                List<Point> sampledRaw = SampleCatmullRom(raw);
                List<Point> stagePts = new List<Point>(sampledRaw.Count);
                foreach (Point pt in sampledRaw) stagePts.Add(MapInkToStage(pt));

                List<double> dists = new List<double> { 0.0 };
                double len = 0.0;
                for (int i = 1; i < stagePts.Count; i++)
                {
                    double dx = stagePts[i].X - stagePts[i - 1].X;
                    double dy = stagePts[i].Y - stagePts[i - 1].Y;
                    len += Math.Sqrt(dx * dx + dy * dy);
                    dists.Add(len);
                }

                StreamGeometry frozenGeom = BuildFrozenGeometry(stagePts);
                double visualLen = Math.Max(len, 24.0);
                double startDist = _totalVisualLen;
                _totalVisualLen += visualLen;

                System.Windows.Shapes.Path[] paths = new System.Windows.Shapes.Path[layerWidths.Length];
                double[] dashUnits = new double[layerWidths.Length];

                for (int k = 0; k < layerWidths.Length; k++)
                {
                    double w = layerWidths[k];
                    double dashLen = (len / w) + 2.0;
                    dashUnits[k] = dashLen;

                    System.Windows.Shapes.Path p = new System.Windows.Shapes.Path
                    {
                        Data = frozenGeom,
                        Stroke = (k == layerWidths.Length - 1) ? (Brush)coreWhite : _googleNeonBrush,
                        StrokeThickness = w,
                        StrokeStartLineCap = PenLineCap.Round,
                        StrokeEndLineCap = PenLineCap.Round,
                        StrokeLineJoin = PenLineJoin.Round,
                        Opacity = layerAlphas[k],
                        StrokeDashArray = new DoubleCollection { dashLen, dashLen + 4.0 },
                        StrokeDashOffset = dashLen,
                        Visibility = Visibility.Hidden
                    };
                    paths[k] = p;
                    _inkLayer.Children.Add(p);
                }

                _strokes.Add(new StrokeLayer
                {
                    Points = stagePts,
                    Dists = dists,
                    Length = len,
                    VisualLength = visualLen,
                    StartDist = startDist,
                    Paths = paths,
                    DashUnits = dashUnits
                });
            }

            RadialGradientBrush tipBrush = new RadialGradientBrush();
            tipBrush.GradientStops.Add(new GradientStop(Color.FromArgb(255, 255, 255, 255), 0.0));
            tipBrush.GradientStops.Add(new GradientStop(Color.FromArgb(230, 169, 200, 255), 0.35));
            tipBrush.GradientStops.Add(new GradientStop(Color.FromArgb(0, 121, 167, 255), 1.0));
            tipBrush.Freeze();

            _penTipMove = new TranslateTransform(0, 0);
            _penTipOrb = new Ellipse
            {
                Width = 24,
                Height = 24,
                Fill = tipBrush,
                Opacity = 0.0,
                RenderTransform = _penTipMove
            };
            _inkLayer.Children.Add(_penTipOrb);
            _stageCanvas.Children.Add(_inkLayer);

            SolidColorBrush[] palette6 = new SolidColorBrush[]
            {
                new SolidColorBrush(Color.FromRgb(234, 67, 53)),
                new SolidColorBrush(Color.FromRgb(251, 188, 5)),
                new SolidColorBrush(Color.FromRgb(52, 168, 83)),
                new SolidColorBrush(Color.FromRgb(66, 133, 244)),
                new SolidColorBrush(Color.FromRgb(123, 97, 255)),
                new SolidColorBrush(Color.FromRgb(79, 172, 254))
            };
            foreach (SolidColorBrush b in palette6) b.Freeze();

            for (int i = 0; i < 26; i++)
            {
                double r = 1.3 + DeterministicRng(i + 5) * 1.6;
                TranslateTransform mv = new TranslateTransform(-100, -100);
                Ellipse dot = new Ellipse
                {
                    Width = r * 2.0,
                    Height = r * 2.0,
                    Fill = palette6[i % 4],
                    Opacity = 0.0,
                    RenderTransform = mv
                };
                _stageCanvas.Children.Add(dot);
                _trailMotes.Add(new TrailMote
                {
                    Dot = dot,
                    Move = mv,
                    HalfSize = r,
                    Age = 0.06 + i * 0.024,
                    Dx = (DeterministicRng(i + 8) - 0.5) * 32.0,
                    Dy = -12.0 - DeterministicRng(i + 11) * 26.0
                });
            }

            for (int i = 0; i < 55; i++)
            {
                Point startPos = LocateOnInk((i + 0.5) / 55.0);
                double u = (i % 37) / 36.0;

                double ax, ay;
                if (u < 0.25)
                {
                    double f = u / 0.25;
                    ax = Mix(-34.0, -18.0, f);
                    ay = Mix(36.0, 2.0, f);
                }
                else if (u > 0.75)
                {
                    double f = (u - 0.75) / 0.25;
                    ax = Mix(18.0, 34.0, f);
                    ay = Mix(2.0, 36.0, f);
                }
                else
                {
                    double a = Math.PI + ((u - 0.25) / 0.50) * Math.PI;
                    ax = 20.0 * Math.Cos(a);
                    ay = -8.0 + 26.0 * Math.Sin(a);
                }

                double r = 1.5 + DeterministicRng(i + 70) * 2.6;
                TranslateTransform mv = new TranslateTransform(-100, -100);
                Ellipse dot = new Ellipse
                {
                    Width = r * 2.0,
                    Height = r * 2.0,
                    Fill = palette6[i % 6],
                    Opacity = 0.0,
                    RenderTransform = mv
                };
                _stageCanvas.Children.Add(dot);

                _gatherMotes.Add(new GatherMote
                {
                    Dot = dot,
                    Move = mv,
                    HalfSize = r,
                    StartPos = startPos,
                    EndPos = new Point(500.0 + ax, 232.0 + ay),
                    Delay = DeterministicRng(i + 102) * 0.22,
                    Bend = (DeterministicRng(i + 43) - 0.5) * 135.0
                });
            }
        }

        private void BuildAct4HeroLogoAndEnding(FontFamily mashanFont, FontFamily modernEnFont, DropShadowEffect softTitleGlow)
        {
            const string ArchSvgData =
                "M 144.248,149.062 " +
                "C 151.748,154.688 162.998,150.938 152.685,140.625 " +
                "C 121.748,110.625 128.310,28.125 89.8727,28.125 " +
                "C 51.4352,28.125 57.9977,110.625 27.0602,140.625 " +
                "C 15.8102,151.875 27.9977,154.688 35.4977,149.062 " +
                "C 64.5602,129.375 62.6852,94.6875 89.8727,94.6875 " +
                "C 117.060,94.6875 115.185,129.375 144.248,149.062 Z";

            Geometry archGeom = Geometry.Parse(ArchSvgData);
            archGeom.Freeze();

            _heroArchRot = new RotateTransform(0, 0.5, 0.5);
            _heroArchBrush = new LinearGradientBrush
            {
                StartPoint = new Point(0.0, 0.0),
                EndPoint = new Point(1.0, 1.0),
                RelativeTransform = _heroArchRot
            };
            _heroArchBrush.GradientStops.Add(new GradientStop(Color.FromRgb(120, 217, 239), 0.00));
            _heroArchBrush.GradientStops.Add(new GradientStop(Color.FromRgb(114, 169, 244), 0.25));
            _heroArchBrush.GradientStops.Add(new GradientStop(Color.FromRgb(147, 132, 237), 0.52));
            _heroArchBrush.GradientStops.Add(new GradientStop(Color.FromRgb(173, 139, 217), 0.78));
            _heroArchBrush.GradientStops.Add(new GradientStop(Color.FromRgb(213, 140, 174), 1.00));

            DropShadowEffect archGlow = new DropShadowEffect
            {
                Color = Color.FromRgb(119, 105, 218),
                BlurRadius = 16,
                ShadowDepth = 2,
                Opacity = 0.30
            };
            archGlow.Freeze();

            _heroLogoHost = new Canvas
            {
                Width = 180,
                Height = 180,
                Opacity = 0.0
            };

            TransformGroup logoTg = new TransformGroup();
            _heroLogoScale = new ScaleTransform(0.56, 0.56, 90, 90);
            _heroLogoFloat = new TranslateTransform(0, 0);
            logoTg.Children.Add(_heroLogoScale);
            logoTg.Children.Add(_heroLogoFloat);
            _heroLogoHost.RenderTransform = logoTg;

            _heroLogoHost.Children.Add(new System.Windows.Shapes.Path
            {
                Data = archGeom,
                Fill = _heroArchBrush,
                Effect = archGlow
            });
            Canvas.SetLeft(_heroLogoHost, 500.0 - 90.0);
            Canvas.SetTop(_heroLogoHost, 224.0 - 90.0);
            _stageCanvas.Children.Add(_heroLogoHost);

            _endingPanel = new StackPanel
            {
                Width = StageW,
                HorizontalAlignment = HorizontalAlignment.Center,
                Opacity = 0.0,
                RenderTransformOrigin = new Point(0.5, 0.5),
                CacheMode = new BitmapCache(2.0)
            };
            TransformGroup tgEnd = new TransformGroup();
            _endingScale = new ScaleTransform(1.0, 1.0);
            _endingShift = new TranslateTransform(0, 0);
            tgEnd.Children.Add(_endingScale);
            tgEnd.Children.Add(_endingShift);
            _endingPanel.RenderTransform = tgEnd;

            TextBlock endZh = new TextBlock
            {
                Text = _cfg.EndingTitleZh,
                FontFamily = mashanFont,
                FontSize = 48,
                Foreground = _textAuroraBrush,
                TextAlignment = TextAlignment.Center,
                Padding = new Thickness(16, 4, 16, 4),
                Effect = softTitleGlow
            };

            _endingSubText = new TextBlock
            {
                Text = _cfg.EndingSubtitleEn,
                FontFamily = modernEnFont,
                FontSize = 12.5,
                Foreground = _subAuroraBrush,
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 10, 0, 0),
                Opacity = 0.0
            };

            _endingPanel.Children.Add(endZh);
            _endingPanel.Children.Add(_endingSubText);
            Canvas.SetLeft(_endingPanel, 0);
            Canvas.SetTop(_endingPanel, 304);
            _stageCanvas.Children.Add(_endingPanel);
        }

        private static List<Point> SampleCatmullRom(double[][] pts)
        {
            List<Point> result = new List<Point>();
            if (pts.Length == 2)
            {
                for (int i = 0; i <= 4; i++)
                {
                    double t = i / 4.0;
                    result.Add(new Point(
                        pts[0][0] + (pts[1][0] - pts[0][0]) * t,
                        pts[0][1] + (pts[1][1] - pts[0][1]) * t));
                }
                return result;
            }

            const int steps = 8;
            for (int i = 0; i < pts.Length - 1; i++)
            {
                double[] p0 = pts[Math.Max(0, i - 1)];
                double[] p1 = pts[i];
                double[] p2 = pts[i + 1];
                double[] p3 = pts[Math.Min(pts.Length - 1, i + 2)];

                for (int s = 0; s < steps; s++)
                {
                    double t = (double)s / steps;
                    double t2 = t * t;
                    double t3 = t2 * t;
                    double x = 0.5 * ((2.0 * p1[0]) + (-p0[0] + p2[0]) * t + (2.0 * p0[0] - 5.0 * p1[0] + 4.0 * p2[0] - p3[0]) * t2 + (-p0[0] + 3.0 * p1[0] - 3.0 * p2[0] + p3[0]) * t3);
                    double y = 0.5 * ((2.0 * p1[1]) + (-p0[1] + p2[1]) * t + (2.0 * p0[1] - 5.0 * p1[1] + 4.0 * p2[1] - p3[1]) * t2 + (-p0[1] + 3.0 * p1[1] - 3.0 * p2[1] + p3[1]) * t3);
                    result.Add(new Point(x, y));
                }
            }
            result.Add(new Point(pts[pts.Length - 1][0], pts[pts.Length - 1][1]));
            return result;
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            _clock.Start();
            CompositionTarget.Rendering += OnFrameRender;
        }

        private void OnFrameRender(object sender, EventArgs e)
        {
            double rawSec = _clock.Elapsed.TotalSeconds;

            if (rawSec >= 5.45 * _speedScale && !_appLaunched)
            {
                LaunchAntigravityIfNeeded();
            }

            if (_skipStartSec >= 0)
            {
                double skipP = Clamp01((rawSec - _skipStartSec) / 0.28);
                _screenBackdrop.Opacity = 1.0 - EaseInCubic(skipP);
                if (skipP >= 1.0)
                {
                    CompositionTarget.Rendering -= OnFrameRender;
                    Close();
                }
                return;
            }

            double t = rawSec / _speedScale;
            double screenIn = EaseOutCubic(Clamp01(t / 0.25));

            _textGradFlowTransform.X = Math.Sin(t * 0.80) * 0.26;
            _subGradFlowTransform.X = Math.Cos(t * 0.68) * 0.24;
            _inkGradFlowTransform.X = Math.Sin(t * 0.90) * 34.0;

            // ACT 01 · 初见 (0.04s — 1.38s)
            double a1In = EaseOutCubic(Range(t, 0.04, 0.42));
            double a1Out = EaseSmooth(Range(t, 1.05, 1.38));
            _act1Panel.Opacity = a1In * (1.0 - a1Out);
            _act1Shift.Y = 8.0 * (1.0 - a1In) - 5.0 * a1Out;
            double s1 = 0.985 + 0.015 * a1In + 0.025 * a1Out;
            _act1Scale.ScaleX = s1;
            _act1Scale.ScaleY = s1;
            _act1Underline.StrokeDashOffset = 105.0 * (1.0 - EaseSmooth(Range(t, 0.36, 1.04)));

            // ACT 02 · 苏醒 (1.24s — 2.76s)
            double a2In = EaseOutCubic(Range(t, 1.24, 1.62));
            double a2Out = EaseSmooth(Range(t, 2.42, 2.76));
            _act2Panel.Opacity = a2In * (1.0 - a2Out);
            _act2Shift.Y = 8.0 * (1.0 - a2In) - 5.0 * a2Out;
            double s2 = 0.985 + 0.015 * a2In + 0.025 * a2Out;
            _act2Scale.ScaleX = s2;
            _act2Scale.ScaleY = s2;
            _act2Quote.Opacity = EaseOutCubic(Range(t, 1.50, 2.00));
            _act2Dots.Opacity = EaseOutCubic(Range(t, 1.66, 2.16));

            // ACT 03 · 绽放 (2.62s — 5.82s)
            const double writeStart = 2.66;
            const double writeEnd   = 5.86;
            double writeP = EaseSmooth(Range(t, writeStart, writeEnd));
            double cursor = writeP * _totalVisualLen;

            double inkAlpha = EaseOutCubic(Range(t, 2.60, 2.86)) * (1.0 - EaseSmooth(Range(t, 6.02, 6.62)));
            _inkLayer.Opacity = inkAlpha;

            if (inkAlpha > 0.002)
            {
                for (int i = 0; i < _strokes.Count; i++)
                {
                    StrokeLayer sl = _strokes[i];
                    if (cursor <= sl.StartDist)
                    {
                        for (int k = 0; k < sl.Paths.Length; k++)
                        {
                            if (sl.Paths[k].Visibility != Visibility.Hidden)
                                sl.Paths[k].Visibility = Visibility.Hidden;
                        }
                        continue;
                    }

                    double frac = Clamp01((cursor - sl.StartDist) / sl.VisualLength);
                    for (int k = 0; k < sl.Paths.Length; k++)
                    {
                        System.Windows.Shapes.Path p = sl.Paths[k];
                        if (p.Visibility != Visibility.Visible) p.Visibility = Visibility.Visible;
                        p.StrokeDashOffset = sl.DashUnits[k] * (1.0 - frac);
                    }
                }

                if (t > writeStart + 0.02 && t < writeEnd)
                {
                    Point tip = LocateOnInk(writeP);
                    _penTipMove.X = tip.X - 12.0;
                    _penTipMove.Y = tip.Y - 12.0;
                    _penTipOrb.Opacity = EaseOutCubic(Range(t, writeStart + 0.02, writeStart + 0.24)) * (1.0 - Range(t, writeEnd - 0.16, writeEnd));
                }
                else
                {
                    _penTipOrb.Opacity = 0.0;
                }
            }

            for (int i = 0; i < _trailMotes.Count; i++)
            {
                TrailMote m = _trailMotes[i];
                double s = t - m.Age;
                if (s > writeStart + 0.02 && s < writeEnd && t < 6.30)
                {
                    double f = EaseSmooth(Range(s, writeStart, writeEnd));
                    Point pt = LocateOnInk(f);
                    double ageFrac = m.Age / 0.68;
                    m.Move.X = pt.X + m.Dx * ageFrac - m.HalfSize;
                    m.Move.Y = pt.Y + m.Dy * ageFrac - m.HalfSize;
                    m.Dot.Opacity = (1.0 - ageFrac) * 0.56 * (1.0 - EaseSmooth(Range(t, writeEnd, writeEnd + 0.45)));
                }
                else if (m.Dot.Opacity > 0.0)
                {
                    m.Dot.Opacity = 0.0;
                }
            }

            // TRANSITION · 55 Light Particles Gathering along Smooth Curved Arcs
            for (int i = 0; i < _gatherMotes.Count; i++)
            {
                GatherMote g = _gatherMotes[i];
                double gStart = 5.96 + g.Delay;
                double gEnd = 6.82 + g.Delay;
                if (t >= gStart - 0.10 && t <= 7.20)
                {
                    double p = EaseSmooth(Range(t, gStart, gEnd));
                    double arc = Math.Sin(p * Math.PI);
                    g.Move.X = Mix(g.StartPos.X, g.EndPos.X, p) - g.HalfSize;
                    g.Move.Y = Mix(g.StartPos.Y, g.EndPos.Y, p) + g.Bend * arc - g.HalfSize;
                    g.Dot.Opacity = EaseOutCubic(Range(t, gStart - 0.08, gStart + 0.22)) * (1.0 - EaseSmooth(Range(t, 6.66, 7.12))) * 0.78;
                }
                else if (g.Dot.Opacity > 0.0)
                {
                    g.Dot.Opacity = 0.0;
                }
            }

            // ACT 04 · 启航
            const double heroStart = 6.46;
            const double endTextStart = 6.60;
            const double minHoldEnd = 8.05;
            const double maxWaitEnd = 10.50;

            double heroIn = EaseOutCubic(Range(t, heroStart, heroStart + 0.52));
            double endIn = EaseOutCubic(Range(t, endTextStart, endTextStart + 0.48));
            double endSubIn = EaseOutCubic(Range(t, endTextStart + 0.20, endTextStart + 0.62));

            double heroTime = Math.Max(0.0, t - heroStart);
            double pulse = Math.Sin((heroTime / 5.6) * Math.PI * 2.0);
            _heroArchRot.Angle = ((heroTime / 14.0) * 360.0) % 360.0;

            if (_fadeOutStartSec < 0 && t >= minHoldEnd)
            {
                bool readyToFinish = _previewOnly || _clientReady || t >= maxWaitEnd;
                if (readyToFinish)
                {
                    _fadeOutStartSec = t;
                    EnableClickThrough();
                }
            }

            if (_fadeOutStartSec >= 0)
            {
                double outP = EaseInCubic(Clamp01((t - _fadeOutStartSec) / 0.68));
                double remain = 1.0 - outP;

                _heroLogoHost.Opacity = heroIn * remain;
                double hScale = 0.56 * (1.0 + 0.015 * pulse + 0.045 * outP);
                _heroLogoScale.ScaleX = hScale;
                _heroLogoScale.ScaleY = hScale;
                _heroLogoFloat.Y = -2.8 * pulse - 10.0 * outP;

                _endingPanel.Opacity = endIn * remain;
                _endingSubText.Opacity = endSubIn;
                double eScale = 1.0 + 0.04 * outP;
                _endingScale.ScaleX = eScale;
                _endingScale.ScaleY = eScale;
                _endingShift.Y = -8.0 * outP;

                _screenBackdrop.Opacity = screenIn * remain;

                if (outP >= 1.0)
                {
                    CompositionTarget.Rendering -= OnFrameRender;
                    Close();
                    return;
                }
            }
            else
            {
                _heroLogoHost.Opacity = heroIn;
                double hScale = 0.56 * (0.94 + 0.06 * heroIn) * (1.0 + 0.015 * pulse);
                _heroLogoScale.ScaleX = hScale;
                _heroLogoScale.ScaleY = hScale;
                _heroLogoFloat.Y = -2.8 * pulse;

                _endingPanel.Opacity = endIn;
                _endingSubText.Opacity = endSubIn;
                _endingShift.Y = 8.0 * (1.0 - endIn);
                _endingScale.ScaleX = 0.985 + 0.015 * endIn;
                _endingScale.ScaleY = 0.985 + 0.015 * endIn;

                _screenBackdrop.Opacity = screenIn;
            }
        }

        private void LaunchAntigravityIfNeeded()
        {
            if (_appLaunched) return;
            _appLaunched = true;

            if (_previewOnly)
            {
                _clientReady = true;
                return;
            }

            int debugPort = _cfg.DebugPort;

            try
            {
                string antigravityExe = _cfg.ResolveAntigravityExe();
                string antigravityDir = System.IO.Path.GetDirectoryName(antigravityExe);

                List<string> argList = new List<string>();
                if (!string.IsNullOrEmpty(_cfg.ProxyUrl))
                {
                    argList.Add("--proxy-server=" + _cfg.ProxyUrl);
                    argList.Add("--proxy-bypass-list=\"localhost;127.0.0.1;<local>\"");
                }
                argList.Add("--remote-debugging-port=" + debugPort);
                if (!string.IsNullOrEmpty(_cfg.ExtraArgs))
                {
                    argList.Add(_cfg.ExtraArgs);
                }

                ProcessStartInfo appPsi = new ProcessStartInfo
                {
                    FileName = antigravityExe,
                    Arguments = string.Join(" ", argList.ToArray()),
                    WorkingDirectory = (!string.IsNullOrEmpty(antigravityDir) && Directory.Exists(antigravityDir))
                        ? antigravityDir
                        : Environment.CurrentDirectory,
                    UseShellExecute = false
                };

                if (!string.IsNullOrEmpty(_cfg.ProxyUrl))
                {
                    appPsi.EnvironmentVariables["HTTP_PROXY"] = _cfg.ProxyUrl;
                    appPsi.EnvironmentVariables["HTTPS_PROXY"] = _cfg.ProxyUrl;
                    appPsi.EnvironmentVariables["NO_PROXY"] = "localhost,127.0.0.1,::1";
                }

                Process.Start(appPsi);
            }
            catch { }

            if (_cfg.EnableLogoInject)
            {
                try
                {
                    string nodeExe = _cfg.ResolveNodeExe();
                    string injectScript = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "inject-logo.mjs");

                    if (File.Exists(injectScript))
                    {
                        ProcessStartInfo nodePsi = new ProcessStartInfo
                        {
                            FileName = nodeExe,
                            Arguments = "\"" + injectScript + "\" --port=" + debugPort,
                            WorkingDirectory = AppDomain.CurrentDomain.BaseDirectory,
                            UseShellExecute = false,
                            CreateNoWindow = true,
                            WindowStyle = ProcessWindowStyle.Hidden
                        };
                        Process.Start(nodePsi);
                    }
                }
                catch { }
            }

            ThreadPool.QueueUserWorkItem(_ =>
            {
                for (int i = 0; i < 36; i++)
                {
                    try
                    {
                        HttpWebRequest req = (HttpWebRequest)WebRequest.Create("http://127.0.0.1:" + debugPort + "/json/list");
                        req.Timeout = 700;
                        req.Proxy = null;
                        using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                        using (StreamReader sr = new StreamReader(resp.GetResponseStream()))
                        {
                            string json = sr.ReadToEnd();
                            if (json.Contains("\"type\": \"page\"") || json.Contains("\"type\":\"page\""))
                            {
                                Thread.Sleep(550);
                                _clientReady = true;
                                return;
                            }
                        }
                    }
                    catch { }
                    Thread.Sleep(250);
                }
                _clientReady = true;
            });
        }

        private static string SpaceOutSub(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < s.Length; i++)
            {
                sb.Append(s[i]);
                if (i < s.Length - 1 && s[i] != ' ' && s[i + 1] != ' ')
                {
                    sb.Append('\u200A');
                }
            }
            return sb.ToString();
        }

        private static double Clamp01(double v) { return v < 0.0 ? 0.0 : (v > 1.0 ? 1.0 : v); }
        private static double Mix(double a, double b, double t) { return a + (b - a) * t; }
        private static double Range(double t, double a, double b) { return Clamp01((t - a) / (b - a)); }
        private static double EaseSmooth(double t) { t = Clamp01(t); return t * t * (3.0 - 2.0 * t); }
        private static double EaseOutCubic(double t) { t = Clamp01(t); double inv = 1.0 - t; return 1.0 - inv * inv * inv; }
        private static double EaseInCubic(double t) { t = Clamp01(t); return t * t * t; }
    }
}
