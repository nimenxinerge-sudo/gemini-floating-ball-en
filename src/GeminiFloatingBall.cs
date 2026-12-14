using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace GeminiFloatingBall
{
    internal static class NativeMethods
    {
        public const int GWL_EXSTYLE = -20;
        public const int WS_EX_TOOLWINDOW = 0x00000080;
        public const int WS_EX_NOACTIVATE = 0x08000000;

        public static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        public static readonly IntPtr HWND_NOTOPMOST = new IntPtr(-2);

        public const uint SWP_NOSIZE = 0x0001;
        public const uint SWP_NOMOVE = 0x0002;
        public const uint SWP_NOACTIVATE = 0x0010;
        public const uint SWP_SHOWWINDOW = 0x0040;

        public const int SW_RESTORE = 9;

        public const int VK_LBUTTON = 0x01;
        public const int VK_RBUTTON = 0x02;
        public const int VK_MBUTTON = 0x04;
        public const byte VK_SHIFT = 0x10;
        public const byte VK_CONTROL = 0x11;
        public const byte VK_MENU = 0x12;
        public const int VK_ESCAPE = 0x1B;
        public const byte VK_LWIN = 0x5B;
        public const byte VK_C = 0x43;
        public const byte VK_S = 0x53;
        public const byte VK_V = 0x56;
        public const uint KEYEVENTF_KEYUP = 0x0002;

        [StructLayout(LayoutKind.Sequential)]
        public struct POINT { public int X; public int Y; }

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT { public int Left; public int Top; public int Right; public int Bottom; }

        public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [DllImport("user32.dll", SetLastError = true)] public static extern int GetWindowLong(IntPtr hWnd, int nIndex);
        [DllImport("user32.dll", SetLastError = true)] public static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);
        [DllImport("user32.dll")] public static extern bool GetCursorPos(out POINT lpPoint);
        [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);
        [DllImport("user32.dll", SetLastError = true)] public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);
        [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
        [DllImport("user32.dll")] public static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);
        [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr hWnd);
        [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr hWnd);
        [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr hWnd);
        [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint lpdwProcessId);
        [DllImport("user32.dll")] public static extern uint GetClipboardSequenceNumber();
        [DllImport("user32.dll")] public static extern short GetAsyncKeyState(int vKey);
        [DllImport("user32.dll")] public static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);

        public const uint JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE = 0x2000;

        [StructLayout(LayoutKind.Sequential)]
        public struct JOBOBJECT_BASIC_LIMIT_INFORMATION
        {
            public long PerProcessUserTimeLimit, PerJobUserTimeLimit;
            public uint LimitFlags;
            public UIntPtr MinimumWorkingSetSize, MaximumWorkingSetSize;
            public uint ActiveProcessLimit;
            public UIntPtr Affinity;
            public uint PriorityClass, SchedulingClass;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct IO_COUNTERS { public ulong r, w, o, rt, wt, ot; }

        [StructLayout(LayoutKind.Sequential)]
        public struct JOBOBJECT_EXTENDED_LIMIT_INFORMATION
        {
            public JOBOBJECT_BASIC_LIMIT_INFORMATION BasicLimitInformation;
            public IO_COUNTERS IoInfo;
            public UIntPtr ProcessMemoryLimit, JobMemoryLimit, PeakProcessMemoryUsed, PeakJobMemoryUsed;
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] public static extern IntPtr CreateJobObject(IntPtr lpJobAttributes, string lpName);
        [DllImport("kernel32.dll", SetLastError = true)] public static extern bool SetInformationJobObject(IntPtr hJob, int infoType, ref JOBOBJECT_EXTENDED_LIMIT_INFORMATION lpJobObjectInfo, uint cbJobObjectInfoLength);
        [DllImport("kernel32.dll", SetLastError = true)] public static extern bool AssignProcessToJobObject(IntPtr hJob, IntPtr hProcess);
        [DllImport("kernel32.dll", SetLastError = true)] public static extern bool CloseHandle(IntPtr hObject);

        public static void SendCombo(byte mod1, byte mod2, byte key)
        {
            if (mod1 != 0) { keybd_event(mod1, 0, 0, UIntPtr.Zero); Thread.Sleep(20); }
            if (mod2 != 0) { keybd_event(mod2, 0, 0, UIntPtr.Zero); Thread.Sleep(20); }
            keybd_event(key, 0, 0, UIntPtr.Zero);
            Thread.Sleep(30);
            keybd_event(key, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
            Thread.Sleep(20);
            if (mod2 != 0) { keybd_event(mod2, 0, KEYEVENTF_KEYUP, UIntPtr.Zero); Thread.Sleep(20); }
            if (mod1 != 0) { keybd_event(mod1, 0, KEYEVENTF_KEYUP, UIntPtr.Zero); }
        }
    }

    internal sealed class Gemini3DOrbitView : Grid
    {
        private const double TiltDeg = -24.0;
        private const double OrbitDurationMs = 800.0;
        private const double DockDurationMs = 380.0;
        private const double StartAngleDeg = 150.0;

        private readonly Grid _scaleRoot;
        private readonly ScaleTransform _scaleTransform;
        private readonly TranslateTransform _starLiftTransform;
        private readonly Canvas _layer1Back;
        private readonly Grid _layer2StarHost;
        private readonly Image _starImage;
        private readonly Image _starGlowImage;
        private readonly Canvas _layer3Front;
        private readonly Canvas _layer4Effects;

        private readonly double _size;
        private readonly double _cx;
        private readonly double _cy;

        private bool _renderHooked = false;
        private bool _orbitActive = false;
        private long _orbitStartTicks = 0;

        private double _dockProgress = 0.0;
        private double _dockTarget = 0.0;
        private double _dockFrom = 0.0;
        private bool _dockAnimActive = false;
        private long _dockStartTicks = 0;
        private bool _dockPulseActive = false;
        private long _dockPulseStartTicks = 0;
        private bool _dockPulsePlayed = false;
        private double _renderedDockEased = -1.0;
        private double _renderedDockPulse = -1.0;

        private double _currentScale = 1.0;
        private double _targetScale = 1.0;
        private double _currentHover = 0.0;
        private double _targetHover = 0.0;
        private long _lastFrameTicks = 0;
        private bool _isPressed = false;

        private readonly List<UIElement> _staticBackElems = new List<UIElement>();
        private readonly List<UIElement> _staticFrontElems = new List<UIElement>();
        private readonly List<UIElement> _dynamicElems = new List<UIElement>();

        public Gemini3DOrbitView(double size, BitmapSource starBitmap)
        {
            _size = size;
            _cx = size / 2.0;
            _cy = size / 2.0;

            Width = size;
            Height = size;
            Background = Brushes.Transparent;
            ClipToBounds = false;

            _scaleTransform = new ScaleTransform(1.0, 1.0);
            _scaleRoot = new Grid
            {
                Width = size,
                Height = size,
                RenderTransformOrigin = new Point(0.5, 0.5),
                RenderTransform = _scaleTransform,
                Background = Brushes.Transparent,
                ClipToBounds = false
            };

            _layer1Back = new Canvas { Width = size, Height = size, IsHitTestVisible = false, ClipToBounds = false };
            _starLiftTransform = new TranslateTransform(0.0, 0.0);
            _layer2StarHost = new Grid { Width = size, Height = size, IsHitTestVisible = false, ClipToBounds = false, RenderTransform = _starLiftTransform };
            double starRenderSize = size * 0.88;
            _starImage = new Image
            {
                Source = starBitmap,
                Width = starRenderSize,
                Height = starRenderSize,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            RenderOptions.SetBitmapScalingMode(_starImage, BitmapScalingMode.HighQuality);

            _starGlowImage = new Image
            {
                Source = starBitmap,
                Width = starRenderSize,
                Height = starRenderSize,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Opacity = 0.0
            };
            RenderOptions.SetBitmapScalingMode(_starGlowImage, BitmapScalingMode.HighQuality);
            _starGlowImage.Effect = new BlurEffect { Radius = Math.Max(3.0, size * 0.06) };

            _layer2StarHost.Children.Add(_starGlowImage);
            _layer2StarHost.Children.Add(_starImage);

            _layer3Front = new Canvas { Width = size, Height = size, IsHitTestVisible = false, ClipToBounds = false };
            _layer4Effects = new Canvas { Width = size, Height = size, IsHitTestVisible = false, ClipToBounds = false };

            _scaleRoot.Children.Add(_layer1Back);
            _scaleRoot.Children.Add(_layer2StarHost);
            _scaleRoot.Children.Add(_layer3Front);
            _scaleRoot.Children.Add(_layer4Effects);
            Children.Add(_scaleRoot);

            RenderStaticOrbitGeometry(0.0, 0.0);
        }

        private void GetDockGeometry(double d, out double tiltRad, out double ringCy, out double rx, out double ry, out double secAlpha, out double starOffsetY)
        {
            tiltRad = TiltDeg * (1.0 - d) * Math.PI / 180.0;
            ringCy = _cy + _size * 0.43 * d;
            rx = _size * (0.44 - 0.04 * d);
            ry = _size * (0.145 - 0.030 * d);
            secAlpha = Math.Max(0.0, 1.0 - d * 1.45);
            starOffsetY = -_size * 0.065 * d;
        }

        private Point OrbitPointAt(double deg, double rx, double ry, double ringCy, double tiltRad)
        {
            double rad = deg * Math.PI / 180.0;
            double x0 = rx * Math.Cos(rad);
            double y0 = ry * Math.Sin(rad);
            double cosT = Math.Cos(tiltRad);
            double sinT = Math.Sin(tiltRad);
            return new Point(_cx + x0 * cosT - y0 * sinT, ringCy + x0 * sinT + y0 * cosT);
        }

        private Point OrbitPoint(double deg, double rxScale, double ryScale)
        {
            double d = SolveCubicBezier(_dockProgress, 0.22, 1.0, 0.36, 1.0);
            double tiltRad, ringCy, rx, ry, secAlpha, starOffsetY;
            GetDockGeometry(d, out tiltRad, out ringCy, out rx, out ry, out secAlpha, out starOffsetY);
            return OrbitPointAt(deg, rx * rxScale, ry * ryScale, ringCy, tiltRad);
        }

        private static Color LerpColor(Color a, Color b, double t)
        {
            t = Math.Max(0.0, Math.Min(1.0, t));
            return Color.FromArgb(
                (byte)Math.Round(a.A + (b.A - a.A) * t),
                (byte)Math.Round(a.R + (b.R - a.R) * t),
                (byte)Math.Round(a.G + (b.G - a.G) * t),
                (byte)Math.Round(a.B + (b.B - a.B) * t));
        }

        private static Color OrbitPalette(double deg)
        {
            double norm = ((deg % 360.0) + 360.0) % 360.0 / 360.0;
            Color cyan = Color.FromRgb(0x22, 0xE8, 0xFF);
            Color blue = Color.FromRgb(0x3B, 0x82, 0xF6);
            Color magenta = Color.FromRgb(0xEC, 0x48, 0x99);
            Color violet = Color.FromRgb(0xA8, 0x55, 0xF7);
            if (norm < 0.25) return LerpColor(cyan, blue, norm / 0.25);
            if (norm < 0.50) return LerpColor(blue, violet, (norm - 0.25) / 0.25);
            if (norm < 0.75) return LerpColor(violet, magenta, (norm - 0.50) / 0.25);
            return LerpColor(magenta, cyan, (norm - 0.75) / 0.25);
        }

        private static System.Windows.Shapes.Path MakeArcSegment(Point p0, Point p1, Color strokeColor, double thickness, double opacity)
        {
            var geo = new StreamGeometry();
            using (var ctx = geo.Open()) { ctx.BeginFigure(p0, false, false); ctx.LineTo(p1, true, true); }
            geo.Freeze();
            var brush = new SolidColorBrush(Color.FromArgb((byte)Math.Round(opacity * 255), strokeColor.R, strokeColor.G, strokeColor.B));
            brush.Freeze();
            return new System.Windows.Shapes.Path
            {
                Data = geo, Stroke = brush, StrokeThickness = thickness,
                StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round
            };
        }

        private static System.Windows.Shapes.Path MakeContinuousArc(double startDeg, double endDeg, double yShift, Func<double, Point> ptFn, Brush stroke, double thickness)
        {
            var geo = new StreamGeometry();
            using (var ctx = geo.Open())
            {
                double step = 1.5;
                Point first = ptFn(startDeg); first.Y += yShift;
                ctx.BeginFigure(first, false, false);
                var pts = new List<Point>();
                for (double a = startDeg + step; a < endDeg; a += step)
                {
                    Point p = ptFn(a); p.Y += yShift; pts.Add(p);
                }
                Point last = ptFn(endDeg); last.Y += yShift; pts.Add(last);
                ctx.PolyLineTo(pts, true, true);
            }
            geo.Freeze();
            return new System.Windows.Shapes.Path
            {
                Data = geo, Stroke = stroke, StrokeThickness = thickness,
                StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round
            };
        }

        private void ClearStaticOrbitGeometry()
        {
            foreach (var el in _staticBackElems) _layer1Back.Children.Remove(el);
            foreach (var el in _staticFrontElems) _layer3Front.Children.Remove(el);
            _staticBackElems.Clear();
            _staticFrontElems.Clear();
        }

        private void AddStaticBack(UIElement el)
        {
            int idx = Math.Min(_staticBackElems.Count, _layer1Back.Children.Count);
            _layer1Back.Children.Insert(idx, el);
            _staticBackElems.Add(el);
        }

        private void AddStaticFront(UIElement el)
        {
            int idx = Math.Min(_staticFrontElems.Count, _layer3Front.Children.Count);
            _layer3Front.Children.Insert(idx, el);
            _staticFrontElems.Add(el);
        }

        private void RenderStaticOrbitGeometry(double d, double pulse)
        {
            if (Math.Abs(_renderedDockEased - d) < 0.0005 && Math.Abs(_renderedDockPulse - pulse) < 0.0005) return;
            _renderedDockEased = d;
            _renderedDockPulse = pulse;
            ClearStaticOrbitGeometry();

            double tiltRad, ringCy, rx, ry, secAlpha, starOffsetY;
            GetDockGeometry(d, out tiltRad, out ringCy, out rx, out ry, out secAlpha, out starOffsetY);
            _starLiftTransform.Y = starOffsetY;

            double baseThickness = Math.Max(1.0, _size * 0.015);
            double ringBoost = 1.0 + 0.32 * pulse;
            double backMul = 1.0 + 0.22 * d;
            Color cCyan = Color.FromRgb(0x22, 0xE8, 0xFF);
            Color cBlue = Color.FromRgb(0x3B, 0x82, 0xF6);
            Color cPurple = Color.FromRgb(0xA8, 0x55, 0xF7);
            Color cMagenta = Color.FromRgb(0xEC, 0x48, 0x99);

            if (d > 0.05 || pulse > 0.01)
            {
                double glowW = rx * 2.3, glowH = ry * 2.3;
                byte coreA = (byte)Math.Min(255, Math.Round((0.28 * d + 0.30 * pulse) * 255));
                byte midA = (byte)Math.Min(255, Math.Round((0.18 * d + 0.24 * pulse) * 255));
                var dockGlow = new Ellipse
                {
                    Width = glowW, Height = glowH,
                    Fill = new RadialGradientBrush
                    {
                        GradientStops = new GradientStopCollection
                        {
                            new GradientStop(Color.FromArgb(coreA, cPurple.R, cPurple.G, cPurple.B), 0.0),
                            new GradientStop(Color.FromArgb(midA, cCyan.R, cCyan.G, cCyan.B), 0.55),
                            new GradientStop(Color.FromArgb(0, cCyan.R, cCyan.G, cCyan.B), 1.0)
                        }
                    }
                };
                Canvas.SetLeft(dockGlow, _cx - glowW / 2.0);
                Canvas.SetTop(dockGlow, ringCy - glowH / 2.0);
                AddStaticBack(dockGlow);
            }

            var backGlowBrush = new LinearGradientBrush(new GradientStopCollection
            {
                new GradientStop(Color.FromArgb((byte)Math.Min(255, Math.Round(145 * backMul * ringBoost)), cCyan.R, cCyan.G, cCyan.B), 0.0),
                new GradientStop(Color.FromArgb((byte)Math.Min(255, Math.Round(135 * backMul * ringBoost)), cPurple.R, cPurple.G, cPurple.B), 0.5),
                new GradientStop(Color.FromArgb((byte)Math.Min(255, Math.Round(150 * backMul * ringBoost)), cMagenta.R, cMagenta.G, cMagenta.B), 1.0)
            }, new Point(1, 0), new Point(0, 1));
            backGlowBrush.Freeze();

            var backCoreBrush = new SolidColorBrush(Color.FromArgb((byte)Math.Min(255, Math.Round((125 + 56 * d) * ringBoost)), 255, 255, 255));
            backCoreBrush.Freeze();

            var backGlow = MakeContinuousArc(180.0, 360.0, 0.0, a => OrbitPointAt(a, rx, ry, ringCy, tiltRad), backGlowBrush, baseThickness * 2.6);
            backGlow.Effect = new BlurEffect { Radius = Math.Max(2.5, _size * 0.032) };
            AddStaticBack(backGlow);
            AddStaticBack(MakeContinuousArc(180.0, 360.0, 0.0, a => OrbitPointAt(a, rx, ry, ringCy, tiltRad), backGlowBrush, baseThickness * 1.1));
            AddStaticBack(MakeContinuousArc(180.0, 360.0, 0.0, a => OrbitPointAt(a, rx, ry, ringCy, tiltRad), backCoreBrush, baseThickness * 0.42));

            if (secAlpha > 0.02)
            {
                var secBrush = new LinearGradientBrush(new GradientStopCollection
                {
                    new GradientStop(Color.FromArgb((byte)Math.Round(130 * secAlpha), 0xFF, 0x8A, 0x00), 0.0),
                    new GradientStop(Color.FromArgb((byte)Math.Round(145 * secAlpha), cMagenta.R, cMagenta.G, cMagenta.B), 0.55),
                    new GradientStop(Color.FromArgb((byte)Math.Round(130 * secAlpha), cCyan.R, cCyan.G, cCyan.B), 1.0)
                }, new Point(0, 0), new Point(1, 1));
                secBrush.Freeze();
                var secCore = new SolidColorBrush(Color.FromArgb((byte)Math.Round(135 * secAlpha), 255, 255, 255));
                secCore.Freeze();
                double secShift = -_size * 0.062;
                var secGlow = MakeContinuousArc(235.0, 348.0, secShift, a => OrbitPointAt(a, rx * 0.85, ry * 0.78, ringCy, tiltRad), secBrush, baseThickness * 1.8);
                secGlow.Effect = new BlurEffect { Radius = Math.Max(2.0, _size * 0.025) };
                AddStaticBack(secGlow);
                AddStaticBack(MakeContinuousArc(235.0, 348.0, secShift, a => OrbitPointAt(a, rx * 0.85, ry * 0.78, ringCy, tiltRad), secCore, baseThickness * 0.35));
            }

            var frontGlowBrush = new LinearGradientBrush(new GradientStopCollection
            {
                new GradientStop(Color.FromArgb((byte)Math.Min(255, Math.Round(225 * ringBoost)), cCyan.R, cCyan.G, cCyan.B), 0.0),
                new GradientStop(Color.FromArgb((byte)Math.Min(255, Math.Round(215 * ringBoost)), cBlue.R, cBlue.G, cBlue.B), 0.42),
                new GradientStop(Color.FromArgb((byte)Math.Min(255, Math.Round(230 * ringBoost)), cMagenta.R, cMagenta.G, cMagenta.B), 1.0)
            }, new Point(1, 0), new Point(0, 1));
            frontGlowBrush.Freeze();

            var frontCoreBrush = new LinearGradientBrush(new GradientStopCollection
            {
                new GradientStop(Color.FromArgb((byte)Math.Min(255, Math.Round(180 * ringBoost)), 255, 255, 255), 0.0),
                new GradientStop(Color.FromArgb((byte)Math.Min(255, Math.Round(235 * ringBoost)), 255, 255, 255), 0.5),
                new GradientStop(Color.FromArgb((byte)Math.Min(255, Math.Round(180 * ringBoost)), 255, 255, 255), 1.0)
            }, new Point(1, 0), new Point(0, 1));
            frontCoreBrush.Freeze();

            var frontBlur = MakeContinuousArc(0.0, 180.0, 0.0, a => OrbitPointAt(a, rx, ry, ringCy, tiltRad), frontGlowBrush, baseThickness * (3.0 + 0.6 * pulse));
            frontBlur.Effect = new BlurEffect { Radius = Math.Max(3.0, _size * 0.036) };
            AddStaticFront(frontBlur);
            AddStaticFront(MakeContinuousArc(0.0, 180.0, 0.0, a => OrbitPointAt(a, rx, ry, ringCy, tiltRad), frontGlowBrush, baseThickness * 1.15));
            AddStaticFront(MakeContinuousArc(0.0, 180.0, 0.0, a => OrbitPointAt(a, rx, ry, ringCy, tiltRad), frontCoreBrush, baseThickness * (0.45 + 0.15 * pulse)));
        }

        private static double SolveCubicBezier(double t, double x1, double y1, double x2, double y2)
        {
            if (t <= 0.0) return 0.0;
            if (t >= 1.0) return 1.0;
            double u = t;
            for (int i = 0; i < 6; i++)
            {
                double inv = 1.0 - u;
                double x = 3.0 * inv * inv * u * x1 + 3.0 * inv * u * u * x2 + u * u * u;
                double dx = 3.0 * inv * inv * x1 + 6.0 * inv * u * (x2 - x1) + 3.0 * u * u * (1.0 - x2);
                if (Math.Abs(dx) < 1e-6) break;
                u = Math.Max(0.0, Math.Min(1.0, u - (x - t) / dx));
            }
            double iu = 1.0 - u;
            return 3.0 * iu * iu * u * y1 + 3.0 * iu * u * u * y2 + u * u * u;
        }

        public void SetHoverState(bool hovered)
        {
            _targetHover = hovered ? 1.0 : 0.0;
            if (!_isPressed) _targetScale = hovered ? 1.05 : 1.0;
            EnsureRenderLoop();
        }

        public void SetPressedState(bool pressed)
        {
            _isPressed = pressed;
            _targetScale = pressed ? 0.95 : (_targetHover > 0.5 ? 1.05 : 1.0);
            EnsureRenderLoop();
        }

        public void TriggerOrbit()
        {
            _orbitActive = true;
            _orbitStartTicks = Stopwatch.GetTimestamp();
            EnsureRenderLoop();
        }

        public void SetDockedBase(bool docked)
        {
            double next = docked ? 1.0 : 0.0;
            if (Math.Abs(_dockTarget - next) > 0.001 || Math.Abs(_dockProgress - next) > 0.005)
            {
                _dockTarget = next;
                _dockFrom = _dockProgress;
                _dockAnimActive = true;
                _dockStartTicks = Stopwatch.GetTimestamp();
                if (docked) _dockPulsePlayed = false;
                else _dockPulseActive = false;
                EnsureRenderLoop();
            }
        }

        public void DetachRenderLoop()
        {
            if (_renderHooked)
            {
                CompositionTarget.Rendering -= OnRenderFrame;
                _renderHooked = false;
            }
        }

        private void EnsureRenderLoop()
        {
            if (!_renderHooked)
            {
                _renderHooked = true;
                _lastFrameTicks = Stopwatch.GetTimestamp();
                CompositionTarget.Rendering += OnRenderFrame;
            }
        }

        private void StopRenderLoopIfIdle()
        {
            bool scaleDone = Math.Abs(_currentScale - _targetScale) < 0.001;
            bool hoverDone = Math.Abs(_currentHover - _targetHover) < 0.005;
            if (!_orbitActive && !_dockAnimActive && !_dockPulseActive && scaleDone && hoverDone && _renderHooked)
            {
                _currentScale = _targetScale;
                _currentHover = _targetHover;
                _scaleTransform.ScaleX = _currentScale;
                _scaleTransform.ScaleY = _currentScale;
                _starGlowImage.Opacity = _currentHover * 0.42;
                double d = SolveCubicBezier(_dockProgress, 0.22, 1.0, 0.36, 1.0);
                RenderStaticOrbitGeometry(d, 0.0);
                CompositionTarget.Rendering -= OnRenderFrame;
                _renderHooked = false;
            }
        }

        private void OnRenderFrame(object sender, EventArgs e)
        {
            long now = Stopwatch.GetTimestamp();
            double dtMs = (now - _lastFrameTicks) * 1000.0 / Stopwatch.Frequency;
            _lastFrameTicks = now;
            if (dtMs <= 0 || dtMs > 100) dtMs = 16.6;

            double smooth = 1.0 - Math.Exp(-dtMs / 42.0);
            _currentScale += (_targetScale - _currentScale) * smooth;
            _currentHover += (_targetHover - _currentHover) * smooth;
            _scaleTransform.ScaleX = _currentScale;
            _scaleTransform.ScaleY = _currentScale;
            _starGlowImage.Opacity = _currentHover * 0.42;

            if (_dockAnimActive)
            {
                double elapsedDockMs = (now - _dockStartTicks) * 1000.0 / Stopwatch.Frequency;
                double tDock = elapsedDockMs / DockDurationMs;
                if (tDock >= 1.0) { _dockProgress = _dockTarget; _dockAnimActive = false; }
                else { _dockProgress = _dockFrom + (_dockTarget - _dockFrom) * tDock; }
                if (_dockTarget > 0.5 && !_dockPulsePlayed && _dockProgress >= 0.55)
                {
                    _dockPulsePlayed = true; _dockPulseActive = true; _dockPulseStartTicks = now;
                }
            }

            double pulseEnv = 0.0;
            if (_dockPulseActive)
            {
                double elapsedPulseMs = (now - _dockPulseStartTicks) * 1000.0 / Stopwatch.Frequency;
                double pt = elapsedPulseMs / (DockDurationMs * 0.85);
                if (pt >= 1.0) _dockPulseActive = false;
                else pulseEnv = Math.Sin(Math.PI * pt);
            }

            double d = SolveCubicBezier(_dockProgress, 0.22, 1.0, 0.36, 1.0);
            RenderStaticOrbitGeometry(d, pulseEnv);

            if (_orbitActive)
            {
                double elapsedMs = (now - _orbitStartTicks) * 1000.0 / Stopwatch.Frequency;
                double rawT = elapsedMs / OrbitDurationMs;
                if (rawT >= 1.0) { _orbitActive = false; ClearDynamicVisuals(); }
                else { ApplyOrbitFrame(rawT); }
            }

            StopRenderLoopIfIdle();
        }

        public bool VerifyNoResidualAfterFullCycle()
        {
            for (int i = 1; i <= 60; i++) ApplyOrbitFrame(i / 61.0);
            ClearDynamicVisuals();
            for (int i = 1; i <= 30; i++) RenderAtDockProgress(i / 30.0, i > 18 ? 0.4 : 0.0);
            for (int i = 29; i >= 0; i--) RenderAtDockProgress(i / 30.0, 0.0);
            for (int i = 1; i <= 60; i++) ApplyOrbitFrame(i / 61.0);
            ClearDynamicVisuals();

            return _dynamicElems.Count == 0
                && _layer4Effects.Children.Count == 0
                && _layer1Back.Children.Count == _staticBackElems.Count
                && _layer3Front.Children.Count == _staticFrontElems.Count;
        }

        public void RenderAtDockProgress(double rawDock, double pulse)
        {
            _orbitActive = false; _dockAnimActive = false; _dockPulseActive = false;
            _dockProgress = Math.Max(0.0, Math.Min(1.0, rawDock));
            RenderStaticOrbitGeometry(SolveCubicBezier(_dockProgress, 0.22, 1.0, 0.36, 1.0), pulse);
        }

        private void AddDynamic(Canvas layer, UIElement elem)
        {
            layer.Children.Add(elem);
            _dynamicElems.Add(elem);
        }

        private void ClearDynamicVisuals()
        {
            foreach (var elem in _dynamicElems)
            {
                _layer1Back.Children.Remove(elem);
                _layer3Front.Children.Remove(elem);
                _layer4Effects.Children.Remove(elem);
            }
            _dynamicElems.Clear();
            _layer4Effects.Children.Clear();
        }

        private void ApplyOrbitFrame(double rawT)
        {
            ClearDynamicVisuals();
            if (rawT <= 0.0 || rawT >= 1.0) return;

            double eased = SolveCubicBezier(rawT, 0.35, 0.0, 0.25, 1.0);
            double envelope = Math.Sin(Math.PI * Math.Pow(rawT, 0.85));
            double headDeg = StartAngleDeg + 360.0 * eased;
            double trailSpan = 108.0, step = 3.0;
            double baseThickness = Math.Max(1.3, _size * 0.019);

            for (double offset = trailSpan; offset >= 0.0; offset -= step)
            {
                double a0 = headDeg - offset, a1 = headDeg - Math.Max(0.0, offset - step);
                double mid = (a0 + a1) * 0.5, frac = 1.0 - (offset / trailSpan);
                double intensity = Math.Pow(frac, 1.85) * envelope;
                if (intensity < 0.02) continue;

                Point p0 = OrbitPoint(a0, 1.0, 1.0), p1 = OrbitPoint(a1, 1.0, 1.0);
                Color col = OrbitPalette(mid);
                Canvas targetLayer = (Math.Sin(mid * Math.PI / 180.0) > 0.0) ? _layer3Front : _layer1Back;
                AddDynamic(targetLayer, MakeArcSegment(p0, p1, col, baseThickness * (2.0 + 2.8 * frac), Math.Min(1.0, intensity * 0.72)));
                AddDynamic(targetLayer, MakeArcSegment(p0, p1, Colors.White, baseThickness * (0.45 + 0.92 * frac), Math.Min(1.0, intensity * 0.96)));
            }

            Point headPt = OrbitPoint(headDeg, 1.0, 1.0);
            Color headColor = OrbitPalette(headDeg);
            bool headInFront = Math.Sin(headDeg * Math.PI / 180.0) > 0.0;
            double headDiameter = _size * (0.09 + 0.03 * envelope), headRadius = headDiameter * 0.5;
            double headAlpha = headInFront ? envelope : (envelope * 0.65);

            var halo = new Ellipse
            {
                Width = headDiameter, Height = headDiameter,
                Fill = new RadialGradientBrush
                {
                    GradientStops = new GradientStopCollection
                    {
                        new GradientStop(Color.FromArgb((byte)Math.Round(Math.Min(1.0, 0.96 * headAlpha) * 255), 255, 255, 255), 0.0),
                        new GradientStop(Color.FromArgb((byte)Math.Round(Math.Min(1.0, 0.76 * headAlpha) * 255), headColor.R, headColor.G, headColor.B), 0.42),
                        new GradientStop(Color.FromArgb(0, headColor.R, headColor.G, headColor.B), 1.0)
                    }
                }
            };
            Canvas.SetLeft(halo, headPt.X - headRadius);
            Canvas.SetTop(halo, headPt.Y - headRadius);

            if (headInFront) AddDynamic(_layer4Effects, halo);
            else AddDynamic(_layer1Back, halo);
        }
    }

    internal static class Program
    {
        private static Window _window;
        private static Grid _outerHost;
        private static Grid _rootGrid;
        private static Gemini3DOrbitView _orbitView;
        private static BitmapSource _starBitmap;
        private static MenuItem _smallModeMenuItem;
        private static IntPtr _lastExternalHwnd = IntPtr.Zero;
        private static bool _isMouseDown = false;
        private static bool _hasDragged = false;
        private static bool _smallTopmostMode = true;
        private static NativeMethods.POINT _startCursorPoint;
        private static double _startWinLeft = 0.0;
        private static double _startWinTop = 0.0;
        private static DispatcherTimer _activeTimer;
        private static DispatcherTimer _arrangeTimer;
        private static DispatcherTimer _menuDismissTimer;
        private static DispatcherTimer _edgeHideDelayTimer;
        private static DispatcherTimer _edgeAnimTimer;
        private static int _dockedEdge = 0; // -1 left, 1 right, 0 floating
        private static bool _isPeekedHidden = false;
        private static bool _isHovered = false;
        private static int _menuClosedAtTick = 0;
        private static bool _suppressNextLeftToggle = false;

        private const int SelectionStateMagic = 0x4742454E;
        private static Process _selectionProc;
        private static int _selectionPid = 0;
        private static IntPtr _selectionJob = IntPtr.Zero;
        private static bool _ownsInstance = false;
        private static bool _selectionStopping = false;
        private static EventWaitHandle _ballExitSignal;
        private static EventWaitHandle _configChangedSignal;
        private static DispatcherTimer _exitWatchTimer;

        private static void EnsureSelectionJob()
        {
            if (_selectionJob != IntPtr.Zero) return;
            IntPtr job = NativeMethods.CreateJobObject(IntPtr.Zero, null);
            if (job == IntPtr.Zero) return;
            var info = new NativeMethods.JOBOBJECT_EXTENDED_LIMIT_INFORMATION();
            info.BasicLimitInformation.LimitFlags = NativeMethods.JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE;
            if (!NativeMethods.SetInformationJobObject(job, 9, ref info, (uint)Marshal.SizeOf(typeof(NativeMethods.JOBOBJECT_EXTENDED_LIMIT_INFORMATION))))
            {
                NativeMethods.CloseHandle(job);
                return;
            }
            _selectionJob = job;
        }

        private static bool IsSelectionServiceAlive()
        {
            if (_selectionProc != null)
            {
                try { if (!_selectionProc.HasExited) return true; } catch { }
                try { _selectionProc.Dispose(); } catch { }
                _selectionProc = null; _selectionPid = 0;
            }
            try
            {
                EventWaitHandle paused;
                if (EventWaitHandle.TryOpenExisting(@"Local\GeminiBallEnSelectionPaused", out paused))
                {
                    paused.Dispose();
                    return true;
                }
            }
            catch { }
            return false;
        }

        private static bool TryAdoptExistingSelection()
        {
            for (int attempt = 0; attempt < 12; attempt++)
            {
                int servicePid = 0, magic = 0;
                try
                {
                    using (var mmf = MemoryMappedFile.OpenExisting(@"Local\GeminiBallEnSelectStateV1", MemoryMappedFileRights.ReadWrite))
                    using (var acc = mmf.CreateViewAccessor(0, 24, MemoryMappedFileAccess.ReadWrite))
                    {
                        magic = acc.ReadInt32(0);
                        servicePid = acc.ReadInt32(4);
                        if (magic == SelectionStateMagic && servicePid > 0)
                        {
                            bool exiting = false;
                            try
                            {
                                EventWaitHandle exitEv;
                                if (EventWaitHandle.TryOpenExisting(@"Local\GeminiBallEnSelectExit", out exitEv))
                                {
                                    using (exitEv) { exiting = exitEv.WaitOne(0); }
                                }
                            }
                            catch { }

                            if (exiting)
                            {
                                try
                                {
                                    using (var oldProc = Process.GetProcessById(servicePid)) { oldProc.WaitForExit(2000); }
                                }
                                catch { }
                                return false;
                            }

                            int curPid = Process.GetCurrentProcess().Id;
                            acc.Write(8, curPid);
                            Process proc = Process.GetProcessById(servicePid);
                            if (proc.HasExited) { proc.Dispose(); return false; }
                            _selectionPid = servicePid;
                            _selectionProc = proc;
                            if (_selectionJob != IntPtr.Zero)
                            {
                                try { NativeMethods.AssignProcessToJobObject(_selectionJob, proc.Handle); } catch { }
                            }
                            EventWaitHandle adoptEv;
                            if (EventWaitHandle.TryOpenExisting(@"Local\GeminiBallEnSelectAdopt", out adoptEv))
                            {
                                using (adoptEv) { adoptEv.Set(); }
                            }
                            return true;
                        }
                    }
                }
                catch { }
                Thread.Sleep(60);
            }
            return false;
        }

        private static bool EnsureSelectionService()
        {
            if (!_ownsInstance) return true;
            try
            {
                if (_selectionProc != null)
                {
                    try { if (!_selectionProc.HasExited) return true; } catch { }
                    try { _selectionProc.Dispose(); } catch { }
                    _selectionProc = null; _selectionPid = 0;
                }
                EnsureSelectionJob();
                bool first;
                using (var probe = new Mutex(false, @"Local\GeminiBallEnSelectPreviewV1", out first))
                {
                    if (!first && TryAdoptExistingSelection()) return true;
                }

                string dir = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "SelectionHelper");
                string exe = System.IO.Path.Combine(dir, "SelectionHelper.exe");
                if (!File.Exists(exe)) return false;

                int myPid = Process.GetCurrentProcess().Id;
                var info = new ProcessStartInfo(exe, "--background --owner-pid=" + myPid)
                {
                    WorkingDirectory = dir,
                    UseShellExecute = false
                };
                Process started = Process.Start(info);
                if (started != null)
                {
                    _selectionProc = started;
                    _selectionPid = started.Id;
                    if (_selectionJob != IntPtr.Zero)
                    {
                        try { NativeMethods.AssignProcessToJobObject(_selectionJob, started.Handle); } catch { }
                    }
                    return true;
                }
            }
            catch (Exception e) { MessageBox.Show(e.Message, "Failed to Start Selection Helper"); }
            return false;
        }

        private static void ToggleOrStartSelectionService()
        {
            try
            {
                if (!IsSelectionServiceAlive()) { EnsureSelectionService(); return; }
                EventWaitHandle signal;
                if (EventWaitHandle.TryOpenExisting(@"Local\GeminiBallEnSelectResume", out signal))
                {
                    using (signal) { signal.Set(); }
                    return;
                }
                EnsureSelectionService();
            }
            catch (Exception e) { MessageBox.Show(e.Message, "Failed to Toggle Selection Helper"); }
        }

        private static void StopSelectionService()
        {
            if (!_ownsInstance || _selectionStopping) return;
            _selectionStopping = true;
            try
            {
                EventWaitHandle exitEv;
                if (EventWaitHandle.TryOpenExisting(@"Local\GeminiBallEnSelectExit", out exitEv))
                {
                    using (exitEv) { exitEv.Set(); }
                }
            }
            catch { }

            if (_selectionProc != null)
            {
                try { if (!_selectionProc.HasExited) _selectionProc.WaitForExit(2500); } catch { }
                try { _selectionProc.Dispose(); } catch { }
                _selectionProc = null; _selectionPid = 0;
            }
            if (_selectionJob != IntPtr.Zero)
            {
                try { NativeMethods.CloseHandle(_selectionJob); } catch { }
                _selectionJob = IntPtr.Zero;
            }
        }

        private const string DefaultFollowTarget = "GeminiAppLauncher,Gemini";

        private static bool IsTargetProcessRunning(string targetSpec)
        {
            if (string.IsNullOrWhiteSpace(targetSpec)) return false;
            string[] names = targetSpec.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
            for (int n = 0; n < names.Length; n++)
            {
                string processName = names[n].Trim();
                if (string.IsNullOrEmpty(processName)) continue;
                Process[] procs = null;
                try
                {
                    procs = Process.GetProcessesByName(processName);
                    if (procs != null && procs.Length > 0) return true;
                }
                catch { }
                finally
                {
                    if (procs != null)
                    {
                        for (int i = 0; i < procs.Length; i++) { try { procs[i].Dispose(); } catch { } }
                    }
                }
            }
            return false;
        }

        private static bool IsBallMutexPresent()
        {
            try
            {
                Mutex m;
                if (Mutex.TryOpenExisting("Local\\GeminiBallEn_Exe_V1", out m)) { m.Dispose(); return true; }
            }
            catch { }
            return false;
        }

        private static void LaunchBallFromWatcher()
        {
            try
            {
                EventWaitHandle exitSig;
                if (EventWaitHandle.TryOpenExisting("Local\\GeminiBallEnExit", out exitSig))
                {
                    using (exitSig) { exitSig.Reset(); }
                }
            }
            catch { }

            try
            {
                string exePath = Process.GetCurrentProcess().MainModule.FileName;
                var psi = new ProcessStartInfo(exePath, "")
                {
                    WorkingDirectory = AppDomain.CurrentDomain.BaseDirectory,
                    UseShellExecute = false
                };
                using (Process p = Process.Start(psi)) { }
            }
            catch { }
        }

        private static void SignalBallExitFromWatcher()
        {
            try
            {
                EventWaitHandle exitSig;
                if (EventWaitHandle.TryOpenExisting("Local\\GeminiBallEnExit", out exitSig))
                {
                    using (exitSig) { exitSig.Set(); }
                }
            }
            catch { }
        }

        private static int RunFollowGeminiLoop(string targetName)
        {
            if (string.IsNullOrWhiteSpace(targetName)) targetName = DefaultFollowTarget;
            bool isDefault = string.Equals(targetName, DefaultFollowTarget, StringComparison.OrdinalIgnoreCase);
            string mutexName = isDefault ? "Local\\GeminiBallEn_Watcher_V1" : ("Local\\GeminiBallEn_Watcher_" + targetName);
            string stopEventName = isDefault ? "Local\\GeminiBallEnWatcherStop" : ("Local\\GeminiBallEnWatcherStop_" + targetName);

            bool created = false;
            Mutex watcherMutex = new Mutex(true, mutexName, out created);
            if (!created) { watcherMutex.Dispose(); return 0; }

            EventWaitHandle stopEvent = null;
            try
            {
                stopEvent = new EventWaitHandle(false, EventResetMode.ManualReset, stopEventName);
                stopEvent.Reset();

                bool wasRunning = false;
                int absentCount = 0;

                do
                {
                    bool running = IsTargetProcessRunning(targetName);
                    if (running)
                    {
                        absentCount = 0;
                        if (!wasRunning)
                        {
                            wasRunning = true;
                            if (!IsBallMutexPresent()) LaunchBallFromWatcher();
                        }
                    }
                    else if (wasRunning)
                    {
                        absentCount++;
                        if (absentCount >= 2)
                        {
                            wasRunning = false; absentCount = 0;
                            SignalBallExitFromWatcher();
                        }
                    }
                }
                while (!stopEvent.WaitOne(1000));
                return 0;
            }
            catch { return 1; }
            finally
            {
                if (stopEvent != null) try { stopEvent.Dispose(); } catch { }
                if (created) try { watcherMutex.ReleaseMutex(); } catch { }
                watcherMutex.Dispose();
            }
        }

        [STAThread]
        private static int Main(string[] args)
        {
            AppConfig.Init(args);
            if (args != null && args.Any(a => string.Equals(a, "--follow-gemini", StringComparison.OrdinalIgnoreCase)))
            {
                string target = DefaultFollowTarget;
                for (int i = 0; i < args.Length; i++)
                {
                    if (args[i].StartsWith("--follow-target=", StringComparison.OrdinalIgnoreCase)) target = args[i].Substring(16);
                    else if (string.Equals(args[i], "--follow-target", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length) target = args[i + 1];
                }
                return RunFollowGeminiLoop(target);
            }
            if (args != null && (args.Contains("--captions") || args.Contains("--captions-settings")))
            {
                LiveCaptions.RunStandalone(args.Contains("--captions-settings"));
                return 0;
            }
            if (args != null && args.Contains("--dashboard"))
            {
                InsightsDashboard.RunStandalone("usage");
                return 0;
            }
            if (args != null)
            {
                for (int i = 0; i < args.Length; i++)
                {
                    if (args[i].StartsWith("--render-ui-preview=", StringComparison.OrdinalIgnoreCase))
                        return RenderMenuUiPreviewAndExit(args[i].Substring(20));
                    if (args[i].StartsWith("--render-themes-preview=", StringComparison.OrdinalIgnoreCase))
                        return RenderThemesPreviewAndExit(args[i].Substring(24));
                    if (args[i].StartsWith("--render-captions-preview=", StringComparison.OrdinalIgnoreCase))
                        return LiveCaptions.RenderUiPreview(args[i].Substring(26));
                    if (args[i].StartsWith("--render-dashboard-preview=", StringComparison.OrdinalIgnoreCase))
                        return InsightsDashboard.RenderUiPreview(args[i].Substring(27));
                }
            }
            bool selfTest = args != null && args.Any(a => string.Equals(a, "--selftest", StringComparison.OrdinalIgnoreCase));

            bool mutexCreated = false;
            Mutex mutex = null;
            if (!selfTest)
            {
                mutex = new Mutex(true, "Local\\GeminiBallEn_Exe_V1", out mutexCreated);
                if (!mutexCreated) { mutex.Dispose(); return 0; }
                _ownsInstance = true;
            }

            try
            {
                _starBitmap = LoadEmbeddedStarBitmap();
                BuildUi();
                LoadPosition();
                ApplyAppearanceFromConfig(false);
                if (_smallModeMenuItem != null) _smallModeMenuItem.IsChecked = _smallTopmostMode;

                Application app = new Application();
                app.ShutdownMode = ShutdownMode.OnMainWindowClose;
                if (!selfTest)
                {
                    _ballExitSignal = new EventWaitHandle(false, EventResetMode.ManualReset, "Local\\GeminiBallEnExit");
                    _ballExitSignal.Reset();
                    _configChangedSignal = new EventWaitHandle(false, EventResetMode.AutoReset, AppConfig.ConfigChangedEventName);
                    _configChangedSignal.Reset();
                    _exitWatchTimer = new DispatcherTimer();
                    _exitWatchTimer.Interval = TimeSpan.FromMilliseconds(350);
                    _exitWatchTimer.Tick += delegate
                    {
                        if (_ballExitSignal != null && _ballExitSignal.WaitOne(0))
                        {
                            _exitWatchTimer.Stop();
                            _window.Close();
                            return;
                        }
                        if (_configChangedSignal != null && _configChangedSignal.WaitOne(0))
                        {
                            AppConfig.Reload();
                            ApplyAppearanceFromConfig(true);
                        }
                    };
                    _exitWatchTimer.Start();
                    _window.Closed += delegate { StopSelectionService(); };
                    app.SessionEnding += delegate { StopSelectionService(); };
                }

                if (selfTest)
                {
                    bool sourceReady = false;
                    _window.SourceInitialized += delegate { sourceReady = true; };
                    DispatcherTimer testTimer = new DispatcherTimer();
                    testTimer.Interval = TimeSpan.FromMilliseconds(380);
                    testTimer.Tick += delegate
                    {
                        testTimer.Stop();
                        bool menuWatchOk = false;
                        if (_rootGrid != null && _rootGrid.ContextMenu != null && !_rootGrid.ContextMenu.StaysOpen)
                        {
                            StartMenuDismissWatch(_rootGrid.ContextMenu);
                            StopMenuDismissWatch();
                            menuWatchOk = (_menuDismissTimer == null);
                        }
                        if (!sourceReady || _orbitView == null || !_orbitView.VerifyNoResidualAfterFullCycle() || !menuWatchOk)
                        {
                            Environment.ExitCode = 2;
                        }
                        else
                        {
                            Environment.ExitCode = 0;
                        }
                        _window.Close();
                    };
                    testTimer.Start();
                }

                if (!selfTest) EnsureSelectionService();
                app.Run(_window);
                return Environment.ExitCode;
            }
            catch { return 1; }
            finally
            {
                if (_exitWatchTimer != null) { try { _exitWatchTimer.Stop(); } catch { } _exitWatchTimer = null; }
                if (_ballExitSignal != null) { try { _ballExitSignal.Dispose(); } catch { } _ballExitSignal = null; }
                if (_configChangedSignal != null) { try { _configChangedSignal.Dispose(); } catch { } _configChangedSignal = null; }
                StopSelectionService();
                if (mutex != null)
                {
                    if (mutexCreated) try { mutex.ReleaseMutex(); } catch { }
                    mutex.Dispose();
                }
            }
        }

        private static Color ParseColor(string hex) { return (Color)ColorConverter.ConvertFromString(hex); }

        private static BitmapSource BuildFallbackStarBitmap()
        {
            const int sz = 256;
            var dv = new DrawingVisual();
            using (var dc = dv.RenderOpen())
            {
                var brush = new LinearGradientBrush
                {
                    StartPoint = new Point(0, 0), EndPoint = new Point(1, 1),
                    GradientStops = new GradientStopCollection
                    {
                        new GradientStop(ParseColor("#FF2E54"), 0.0),
                        new GradientStop(ParseColor("#FFD426"), 0.35),
                        new GradientStop(ParseColor("#22E56B"), 0.68),
                        new GradientStop(ParseColor("#2294FF"), 1.0)
                    }
                };
                double c = sz / 2.0, r = sz * 0.44;
                var geo = Geometry.Parse(string.Format(CultureInfo.InvariantCulture,
                    "M {0},{1} C {0},{2} {3},{4} {5},{4} C {3},{4} {0},{6} {0},{7} C {0},{6} {8},{4} {9},{4} C {8},{4} {0},{2} {0},{1} Z",
                    c, c - r, c - r * 0.22, c + r * 0.22, c, c + r, c + r * 0.22, c + r, c - r * 0.22, c - r));
                dc.DrawGeometry(brush, null, geo);
            }
            var rtb = new RenderTargetBitmap(sz, sz, 96, 96, PixelFormats.Pbgra32);
            rtb.Render(dv);
            rtb.Freeze();
            return rtb;
        }

        private static BitmapSource LoadEmbeddedStarBitmap()
        {
            try
            {
                var asm = Assembly.GetExecutingAssembly();
                using (Stream s = asm.GetManifestResourceStream("gemini_star_body.png"))
                {
                    if (s != null)
                    {
                        var bi = new BitmapImage();
                        bi.BeginInit(); bi.CacheOption = BitmapCacheOption.OnLoad; bi.StreamSource = s; bi.EndInit(); bi.Freeze();
                        return bi;
                    }
                }
            }
            catch { }
            return BuildFallbackStarBitmap();
        }

        private static string BuildBallToolTip()
        {
            return "Left-click: Toggle Gemini mini window (360° neon orbit effect)\n" +
                   "Right-click: Dock base & open menu, theme, captions, or dashboard\n" +
                   "Drag: Move floating orb";
        }

        private static void UpdateIdleOpacity()
        {
            if (_rootGrid == null) return;
            bool menuOpen = _rootGrid.ContextMenu != null && _rootGrid.ContextMenu.IsOpen;
            if (_isHovered || _isMouseDown || menuOpen)
            {
                _rootGrid.Opacity = 1.0;
            }
            else
            {
                _rootGrid.Opacity = Math.Max(0.4, Math.Min(1.0, AppConfig.IdleOpacity / 100.0));
            }
        }

        private static void ApplyAppearanceFromConfig(bool rebuildContextMenu)
        {
            int orbPx = AppConfig.GetOrbPixelSize();
            double boxPx = Math.Max(148.0, Math.Round(orbPx * 1.9));
            if (_window != null)
            {
                double oldCenterX = _window.Left + _window.Width / 2.0;
                double oldCenterY = _window.Top + _window.Height / 2.0;
                _window.Width = boxPx;
                _window.Height = boxPx;
                if (_window.IsLoaded)
                {
                    _window.Left = oldCenterX - boxPx / 2.0;
                    _window.Top = oldCenterY - boxPx / 2.0;
                    ClampWindowToVirtualScreen();
                }
            }
            if (_rootGrid != null)
            {
                _rootGrid.Width = orbPx;
                _rootGrid.Height = orbPx;
                if (_orbitView != null)
                {
                    _orbitView.DetachRenderLoop();
                    _rootGrid.Children.Remove(_orbitView);
                }
                _orbitView = new Gemini3DOrbitView(orbPx, _starBitmap ?? BuildFallbackStarBitmap());
                _rootGrid.Children.Add(_orbitView);
                if (rebuildContextMenu)
                {
                    _rootGrid.ContextMenu = BuildContextMenu();
                }
            }
            if (!AppConfig.EdgeAutoHide && _isPeekedHidden)
            {
                _isPeekedHidden = false;
                _dockedEdge = 0;
                ResetToBottomRight();
            }
            UpdateIdleOpacity();
        }

        private static void ClampWindowToVirtualScreen()
        {
            if (_window == null) return;
            double minL = SystemParameters.VirtualScreenLeft - _window.Width * 0.5;
            double minT = SystemParameters.VirtualScreenTop;
            double maxL = SystemParameters.VirtualScreenLeft + SystemParameters.VirtualScreenWidth - _window.Width * 0.5;
            double maxT = SystemParameters.VirtualScreenTop + SystemParameters.VirtualScreenHeight - _window.Height;
            if (_window.Left < minL) _window.Left = minL;
            if (_window.Top < minT) _window.Top = minT;
            if (_window.Left > maxL) _window.Left = maxL;
            if (_window.Top > maxT) _window.Top = maxT;
        }

        private static void GetCurrentWorkAreaDip(out double waLeft, out double waRight, out double waTop, out double waBottom)
        {
            PresentationSource src = PresentationSource.FromVisual(_window);
            double sx = (src != null && src.CompositionTarget != null) ? src.CompositionTarget.TransformToDevice.M11 : 1.0;
            double sy = (src != null && src.CompositionTarget != null) ? src.CompositionTarget.TransformToDevice.M22 : 1.0;
            if (sx <= 0.1) sx = 1.0; if (sy <= 0.1) sy = 1.0;
            int px = (int)Math.Round((_window.Left + _window.Width / 2.0) * sx);
            int py = (int)Math.Round((_window.Top + _window.Height / 2.0) * sy);
            var wa = System.Windows.Forms.Screen.FromPoint(new System.Drawing.Point(px, py)).WorkingArea;
            waLeft = wa.Left / sx;
            waRight = wa.Right / sx;
            waTop = wa.Top / sy;
            waBottom = wa.Bottom / sy;
        }

        private static void AnimateWindowLeft(double targetLeft)
        {
            if (_edgeAnimTimer != null) { _edgeAnimTimer.Stop(); _edgeAnimTimer = null; }
            if (_window == null) return;
            double startLeft = _window.Left;
            if (Math.Abs(targetLeft - startLeft) < 0.8) { _window.Left = targetLeft; return; }
            long startTick = Stopwatch.GetTimestamp();
            var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(15) };
            timer.Tick += delegate
            {
                double t = Math.Min(1.0, (Stopwatch.GetTimestamp() - startTick) * 1000.0 / Stopwatch.Frequency / 180.0);
                double eased = 1.0 - Math.Pow(1.0 - t, 3.0);
                _window.Left = startLeft + (targetLeft - startLeft) * eased;
                if (t >= 1.0) { timer.Stop(); if (_edgeAnimTimer == timer) _edgeAnimTimer = null; }
            };
            _edgeAnimTimer = timer;
            timer.Start();
        }

        private static void EvaluateEdgeSnapAfterDrag()
        {
            if (!AppConfig.EdgeAutoHide || _window == null) { _dockedEdge = 0; _isPeekedHidden = false; return; }
            double waL, waR;
            GetCurrentWorkAreaDip(out waL, out waR, out waTopUnused, out waBottomUnused);
            double orbPad = (_window.Width - AppConfig.GetOrbPixelSize()) / 2.0;
            double orbLeft = _window.Left + orbPad;
            double orbRight = orbLeft + AppConfig.GetOrbPixelSize();
            if (orbLeft <= waL + 24.0)
            {
                _dockedEdge = -1;
                _isPeekedHidden = false;
                AnimateWindowLeft(waL - orbPad + 4.0);
            }
            else if (orbRight >= waR - 24.0)
            {
                _dockedEdge = 1;
                _isPeekedHidden = false;
                AnimateWindowLeft(waR - _window.Width + orbPad - 4.0);
            }
            else
            {
                _dockedEdge = 0;
                _isPeekedHidden = false;
            }
        }
        private static double waTopUnused, waBottomUnused;

        private static void ScheduleEdgeAutoHide()
        {
            if (_edgeHideDelayTimer != null) { _edgeHideDelayTimer.Stop(); _edgeHideDelayTimer = null; }
            if (!AppConfig.EdgeAutoHide || _dockedEdge == 0 || _window == null) return;
            var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(420) };
            t.Tick += delegate
            {
                t.Stop();
                if (_edgeHideDelayTimer == t) _edgeHideDelayTimer = null;
                bool menuOpen = _rootGrid != null && _rootGrid.ContextMenu != null && _rootGrid.ContextMenu.IsOpen;
                if (!_isHovered && !_isMouseDown && !menuOpen && AppConfig.EdgeAutoHide && _dockedEdge != 0)
                {
                    double waL, waR, waT, waB;
                    GetCurrentWorkAreaDip(out waL, out waR, out waT, out waB);
                    int orbPx = AppConfig.GetOrbPixelSize();
                    double orbPad = (_window.Width - orbPx) / 2.0;
                    _isPeekedHidden = true;
                    double target = (_dockedEdge < 0)
                        ? (waL - orbPad - orbPx * 0.45)
                        : (waR - orbPad - orbPx * 0.55);
                    AnimateWindowLeft(target);
                }
            };
            _edgeHideDelayTimer = t;
            t.Start();
        }

        private static void RevealFromEdgeIfHidden()
        {
            if (_edgeHideDelayTimer != null) { _edgeHideDelayTimer.Stop(); _edgeHideDelayTimer = null; }
            if (!_isPeekedHidden || _dockedEdge == 0 || _window == null) return;
            _isPeekedHidden = false;
            double waL, waR, waT, waB;
            GetCurrentWorkAreaDip(out waL, out waR, out waT, out waB);
            double orbPad = (_window.Width - AppConfig.GetOrbPixelSize()) / 2.0;
            double target = (_dockedEdge < 0) ? (waL - orbPad + 4.0) : (waR - _window.Width + orbPad - 4.0);
            AnimateWindowLeft(target);
        }

        private static void BuildUi()
        {
            _window = new Window();
            _window.Title = "Gemini Floating Ball";
            int orbPx = AppConfig.GetOrbPixelSize();
            double boxPx = Math.Max(148.0, Math.Round(orbPx * 1.9));
            _window.Width = boxPx;
            _window.Height = boxPx;
            _window.WindowStyle = WindowStyle.None;
            _window.AllowsTransparency = true;
            _window.Background = Brushes.Transparent;
            _window.Topmost = true;
            _window.ShowInTaskbar = false;
            _window.ResizeMode = ResizeMode.NoResize;

            _window.SourceInitialized += delegate
            {
                IntPtr hwnd = new WindowInteropHelper(_window).Handle;
                int exStyle = NativeMethods.GetWindowLong(hwnd, NativeMethods.GWL_EXSTYLE);
                NativeMethods.SetWindowLong(hwnd, NativeMethods.GWL_EXSTYLE, exStyle | NativeMethods.WS_EX_TOOLWINDOW | NativeMethods.WS_EX_NOACTIVATE);
            };
            _window.Closed += delegate
            {
                StopMenuDismissWatch();
                if (_orbitView != null) _orbitView.DetachRenderLoop();
            };

            _outerHost = new Grid { Background = null, ClipToBounds = false };
            _rootGrid = new Grid
            {
                Width = orbPx, Height = orbPx,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Background = Brushes.Transparent,
                ClipToBounds = false,
                Opacity = 1.0,
                Cursor = Cursors.Hand,
                ToolTip = BuildBallToolTip()
            };

            _orbitView = new Gemini3DOrbitView(orbPx, _starBitmap ?? BuildFallbackStarBitmap());
            _rootGrid.Children.Add(_orbitView);

            ImageSource geminiIcon = ReadGeminiIcon();
            if (geminiIcon != null) _window.Icon = geminiIcon;

            _rootGrid.MouseEnter += delegate
            {
                _isHovered = true;
                RevealFromEdgeIfHidden();
                UpdateIdleOpacity();
                if (_orbitView != null) _orbitView.SetHoverState(true);
            };
            _rootGrid.MouseLeave += delegate
            {
                _isHovered = false;
                UpdateIdleOpacity();
                ScheduleEdgeAutoHide();
                if (_orbitView != null) { _orbitView.SetPressedState(false); _orbitView.SetHoverState(false); }
            };

            _rootGrid.MouseLeftButtonDown += OnMouseLeftButtonDown;
            _rootGrid.MouseMove += OnMouseMove;
            _rootGrid.MouseLeftButtonUp += OnMouseLeftButtonUp;
            _rootGrid.PreviewMouseRightButtonDown += delegate(object sender, MouseButtonEventArgs e)
            {
                if (_rootGrid.ContextMenu != null && _rootGrid.ContextMenu.IsOpen)
                {
                    _rootGrid.ContextMenu.IsOpen = false;
                    e.Handled = true;
                    return;
                }
                _lastExternalHwnd = NativeMethods.GetForegroundWindow();
            };

            _rootGrid.ContextMenu = BuildContextMenu();
            _outerHost.Children.Add(_rootGrid);
            _window.Content = _outerHost;
        }

        private static ImageSource ReadGeminiIcon()
        {
            try
            {
                string path = ResolveGeminiExe();
                if (string.IsNullOrEmpty(path)) return null;
                using (var icon = System.Drawing.Icon.ExtractAssociatedIcon(path))
                {
                    if (icon == null) return null;
                    var image = System.Windows.Interop.Imaging.CreateBitmapSourceFromHIcon(icon.Handle,
                        Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                    image.Freeze();
                    return image;
                }
            }
            catch { return null; }
        }

        private static void LaunchSelfTool(string arguments)
        {
            try
            {
                using (var child = Process.Start(new ProcessStartInfo
                {
                    FileName = Process.GetCurrentProcess().MainModule.FileName,
                    Arguments = arguments,
                    UseShellExecute = false
                })) { }
            }
            catch (Exception exception) { MessageBox.Show(exception.Message, "Unable to open window"); }
        }

        private static UIElement BuildMenuStarIcon()
        {
            var canvas = new Canvas { Width = 24, Height = 24 };
            var brush = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0), EndPoint = new Point(1, 1),
                GradientStops = new GradientStopCollection
                {
                    new GradientStop(ParseColor("#FF4B6E"), 0.0),
                    new GradientStop(ParseColor("#FFD426"), 0.32),
                    new GradientStop(ParseColor("#22E56B"), 0.65),
                    new GradientStop(ParseColor("#38BDF8"), 1.0)
                }
            };
            brush.Freeze();
            canvas.Children.Add(new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse("M 12,1 C 12,7.4 16.6,12 23,12 C 16.6,12 12,16.6 12,23 C 12,16.6 7.4,12 1,12 C 7.4,12 12,7.4 12,1 Z"),
                Fill = brush
            });
            return new Viewbox { Width = 17, Height = 17, Child = canvas };
        }

        private static UIElement BuildMenuStrokeIcon(string pathData, string strokeHex)
        {
            var brush = new SolidColorBrush(ParseColor(strokeHex));
            brush.Freeze();
            var canvas = new Canvas { Width = 24, Height = 24 };
            canvas.Children.Add(new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse(pathData),
                Stroke = brush,
                StrokeThickness = 1.85,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                StrokeLineJoin = PenLineJoin.Round
            });
            return new Viewbox { Width = 16, Height = 16, Child = canvas };
        }

        private static void GetThemeMenuColors(string themeId, out string glowStops, out string borderStops, out string bgStops,
            out string textFg, out string checkBg, out string checkBorder, out string hoverBg, out string hoverBorder,
            out string hoverFg, out string iconPrimary, out string iconAccent, out string exitFg, out string exitHoverBg, out string exitHoverFg)
        {
            if (themeId == "glacier")
            {
                glowStops = "<GradientStop Color=\"#22D3EE\" Offset=\"0.00\"/><GradientStop Color=\"#38BDF8\" Offset=\"0.35\"/><GradientStop Color=\"#60A5FA\" Offset=\"0.70\"/><GradientStop Color=\"#818CF8\" Offset=\"1.00\"/>";
                borderStops = glowStops;
                bgStops = "<GradientStop Color=\"#F00A1628\" Offset=\"0.0\"/><GradientStop Color=\"#F40F223D\" Offset=\"0.55\"/><GradientStop Color=\"#F20B192E\" Offset=\"1.0\"/>";
                textFg = "#E6EEF8"; checkBg = "#3422D3EE"; checkBorder = "#8838BDF8"; hoverBg = "#4822D3EE"; hoverBorder = "#CC38BDF8";
                hoverFg = "#FFFFFF"; iconPrimary = "#7DD3FC"; iconAccent = "#22D3EE"; exitFg = "#CBD5E1"; exitHoverBg = "#457F1D1D"; exitHoverFg = "#FCA5A5";
            }
            else if (themeId == "obsidian")
            {
                glowStops = "<GradientStop Color=\"#64748B\" Offset=\"0.00\"/><GradientStop Color=\"#94A3B8\" Offset=\"0.50\"/><GradientStop Color=\"#475569\" Offset=\"1.00\"/>";
                borderStops = glowStops;
                bgStops = "<GradientStop Color=\"#F213161B\" Offset=\"0.0\"/><GradientStop Color=\"#F41A1E25\" Offset=\"0.55\"/><GradientStop Color=\"#F215181F\" Offset=\"1.0\"/>";
                textFg = "#E2E8F0"; checkBg = "#3464748B"; checkBorder = "#8894A3B8"; hoverBg = "#4864748B"; hoverBorder = "#CC94A3B8";
                hoverFg = "#FFFFFF"; iconPrimary = "#CBD5E1"; iconAccent = "#94A3B8"; exitFg = "#94A3B8"; exitHoverBg = "#457F1D1D"; exitHoverFg = "#FCA5A5";
            }
            else if (themeId == "light")
            {
                glowStops = "<GradientStop Color=\"#38BDF8\" Offset=\"0.00\"/><GradientStop Color=\"#818CF8\" Offset=\"0.40\"/><GradientStop Color=\"#F472B6\" Offset=\"0.75\"/><GradientStop Color=\"#34D399\" Offset=\"1.00\"/>";
                borderStops = glowStops;
                bgStops = "<GradientStop Color=\"#F7F8FAFC\" Offset=\"0.0\"/><GradientStop Color=\"#F7ECF2F9\" Offset=\"0.55\"/><GradientStop Color=\"#F7F1F6FC\" Offset=\"1.0\"/>";
                textFg = "#0F172A"; checkBg = "#242563EB"; checkBorder = "#993B82F6"; hoverBg = "#342563EB"; hoverBorder = "#CC2563EB";
                hoverFg = "#0F172A"; iconPrimary = "#2563EB"; iconAccent = "#0284C7"; exitFg = "#475569"; exitHoverBg = "#35EF4444"; exitHoverFg = "#B91C1C";
            }
            else
            {
                glowStops = "<GradientStop Color=\"#FF4D6D\" Offset=\"0.00\"/><GradientStop Color=\"#FFB830\" Offset=\"0.22\"/><GradientStop Color=\"#34D399\" Offset=\"0.44\"/><GradientStop Color=\"#38BDF8\" Offset=\"0.68\"/><GradientStop Color=\"#A855F7\" Offset=\"0.86\"/><GradientStop Color=\"#EC4899\" Offset=\"1.00\"/>";
                borderStops = glowStops;
                bgStops = "<GradientStop Color=\"#F00E1422\" Offset=\"0.0\"/><GradientStop Color=\"#F4121B2D\" Offset=\"0.55\"/><GradientStop Color=\"#F20F1524\" Offset=\"1.0\"/>";
                textFg = "#E6EEF8"; checkBg = "#342563EB"; checkBorder = "#8838BDF8"; hoverBg = "#482563EB"; hoverBorder = "#CC38BDF8";
                hoverFg = "#FFFFFF"; iconPrimary = "#93C5FD"; iconAccent = "#38BDF8"; exitFg = "#CBD5E1"; exitHoverBg = "#457F1D1D"; exitHoverFg = "#FCA5A5";
            }
        }

        private static bool IsPointInsideMenuVisibleArea(ContextMenu menu, NativeMethods.POINT pt)
        {
            if (menu == null) return false;
            HwndSource src = PresentationSource.FromVisual(menu) as HwndSource;
            if (src == null || src.Handle == IntPtr.Zero) return true;
            NativeMethods.RECT rc;
            if (!NativeMethods.GetWindowRect(src.Handle, out rc)) return true;
            return pt.X >= rc.Left + 8 && pt.X <= rc.Right - 8 && pt.Y >= rc.Top + 8 && pt.Y <= rc.Bottom - 8;
        }

        private static void StopMenuDismissWatch()
        {
            if (_menuDismissTimer != null)
            {
                try { _menuDismissTimer.Stop(); } catch { }
                _menuDismissTimer = null;
            }
        }

        private static void StartMenuDismissWatch(ContextMenu menu)
        {
            StopMenuDismissWatch();
            if (menu == null) return;

            int openedTick = Environment.TickCount;
            IntPtr initFg = NativeMethods.GetForegroundWindow();
            IntPtr ballHwnd = (_window != null) ? new WindowInteropHelper(_window).Handle : IntPtr.Zero;

            bool prevL = (NativeMethods.GetAsyncKeyState(NativeMethods.VK_LBUTTON) & 0x8000) != 0;
            bool prevR = (NativeMethods.GetAsyncKeyState(NativeMethods.VK_RBUTTON) & 0x8000) != 0;
            bool prevM = (NativeMethods.GetAsyncKeyState(NativeMethods.VK_MBUTTON) & 0x8000) != 0;
            bool prevEsc = (NativeMethods.GetAsyncKeyState(NativeMethods.VK_ESCAPE) & 0x8000) != 0;

            DispatcherTimer timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(15) };
            timer.Tick += delegate
            {
                if (!menu.IsOpen) { StopMenuDismissWatch(); return; }

                short lState = NativeMethods.GetAsyncKeyState(NativeMethods.VK_LBUTTON);
                short rState = NativeMethods.GetAsyncKeyState(NativeMethods.VK_RBUTTON);
                short mState = NativeMethods.GetAsyncKeyState(NativeMethods.VK_MBUTTON);
                short escState = NativeMethods.GetAsyncKeyState(NativeMethods.VK_ESCAPE);

                bool lDown = (lState & 0x8000) != 0;
                bool rDown = (rState & 0x8000) != 0;
                bool mDown = (mState & 0x8000) != 0;
                bool escDown = (escState & 0x8000) != 0;

                int elapsed = unchecked(Environment.TickCount - openedTick);
                if (elapsed >= 80)
                {
                    if ((escDown && !prevEsc) || (!prevEsc && (escState & 0x0001) != 0)) { menu.IsOpen = false; return; }

                    IntPtr curFg = NativeMethods.GetForegroundWindow();
                    HwndSource src = PresentationSource.FromVisual(menu) as HwndSource;
                    IntPtr menuHwnd = (src != null) ? src.Handle : IntPtr.Zero;
                    if (curFg != IntPtr.Zero && curFg != initFg && curFg != menuHwnd && curFg != ballHwnd) { menu.IsOpen = false; return; }

                    bool anyNewClick = (lDown && !prevL) || (rDown && !prevR) || (mDown && !prevM)
                        || (!prevL && (lState & 0x0001) != 0) || (!prevM && (mState & 0x0001) != 0);
                    NativeMethods.POINT pt;
                    if (anyNewClick && NativeMethods.GetCursorPos(out pt) && !IsPointInsideMenuVisibleArea(menu, pt)) { menu.IsOpen = false; return; }

                    if (elapsed >= 180 && ((!lDown && prevL) || (!rDown && prevR))
                        && NativeMethods.GetCursorPos(out pt) && !IsPointInsideMenuVisibleArea(menu, pt)) { menu.IsOpen = false; return; }
                }
                prevL = lDown; prevR = rDown; prevM = mDown; prevEsc = escDown;
            };
            _menuDismissTimer = timer;
            timer.Start();
        }

        private static ContextMenu BuildContextMenu()
        {
            string themeId = AppConfig.ThemeId;
            string glowStops, borderStops, bgStops, textFg, checkBg, checkBorder, hoverBg, hoverBorder, hoverFg, iconPrimary, iconAccent, exitFg, exitHoverBg, exitHoverFg;
            GetThemeMenuColors(themeId, out glowStops, out borderStops, out bgStops, out textFg, out checkBg, out checkBorder, out hoverBg, out hoverBorder, out hoverFg, out iconPrimary, out iconAccent, out exitFg, out exitHoverBg, out exitHoverFg);

            ContextMenu menu = new ContextMenu
            {
                StaysOpen = false,
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Padding = new Thickness(0),
                HasDropShadow = false
            };

            string auraColor = (themeId == "obsidian") ? "#00000000" : "#38BDF8";
            string glowOpacity = (themeId == "obsidian") ? "0.28" : (themeId == "light" ? "0.45" : "0.78");
            menu.Template = (ControlTemplate)System.Windows.Markup.XamlReader.Parse(@"
                <ControlTemplate xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation"" xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml"" TargetType=""ContextMenu"">
                    <Grid Margin=""14"" SnapsToDevicePixels=""True"">
                        <Border CornerRadius=""15"" BorderThickness=""2.4"" Background=""Transparent"" Opacity=""" + glowOpacity + @""">
                            <Border.BorderBrush><LinearGradientBrush StartPoint=""0,0"" EndPoint=""1,1"">" + glowStops + @"</LinearGradientBrush></Border.BorderBrush>
                            <Border.Effect><BlurEffect Radius=""9""/></Border.Effect>
                        </Border>
                        <Border CornerRadius=""14"" BorderThickness=""1.5"" Padding=""7"" SnapsToDevicePixels=""True"">
                            <Border.Background><LinearGradientBrush StartPoint=""0,0"" EndPoint=""1,1"">" + bgStops + @"</LinearGradientBrush></Border.Background>
                            <Border.BorderBrush><LinearGradientBrush StartPoint=""0,0"" EndPoint=""1,1"">" + borderStops + @"</LinearGradientBrush></Border.BorderBrush>
                            <Border.Effect><DropShadowEffect Color=""#000000"" BlurRadius=""18"" ShadowDepth=""4"" Opacity=""0.45""/></Border.Effect>
                            <Grid>
                                <Border CornerRadius=""12"" IsHitTestVisible=""False"" Opacity=""0.18"">
                                    <Border.Background>
                                        <RadialGradientBrush Center=""0.82,0.88"" GradientOrigin=""0.82,0.88"" RadiusX=""0.75"" RadiusY=""0.65"">
                                            <GradientStop Color=""" + auraColor + @""" Offset=""0.0""/><GradientStop Color=""#00121B2D"" Offset=""1.0""/>
                                        </RadialGradientBrush>
                                    </Border.Background>
                                </Border>
                                <StackPanel IsItemsHost=""True"" KeyboardNavigation.DirectionalNavigation=""Cycle""/>
                            </Grid>
                        </Border>
                    </Grid>
                </ControlTemplate>");

            string checkColor = (themeId == "light") ? "#2563EB" : "#38BDF8";
            Style menuStyle = (Style)System.Windows.Markup.XamlReader.Parse(@"
                <Style xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation"" xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml"" TargetType=""MenuItem"">
                    <Setter Property=""Foreground"" Value=""" + textFg + @"""/>
                    <Setter Property=""FontFamily"" Value=""Segoe UI""/>
                    <Setter Property=""FontSize"" Value=""13""/>
                    <Setter Property=""MinWidth"" Value=""256""/>
                    <Setter Property=""Template"">
                        <Setter.Value>
                            <ControlTemplate TargetType=""MenuItem"">
                                <Border x:Name=""Row"" Padding=""11,7.5,11,7.5"" Margin=""0,1.5"" Background=""Transparent"" BorderBrush=""Transparent"" BorderThickness=""1"" CornerRadius=""9"" SnapsToDevicePixels=""True"">
                                    <DockPanel LastChildFill=""True"">
                                        <ContentPresenter ContentSource=""Icon"" DockPanel.Dock=""Left"" Width=""18"" Height=""18"" Margin=""0,0,10,0"" VerticalAlignment=""Center"" HorizontalAlignment=""Center""/>
                                        <TextBlock x:Name=""Check"" DockPanel.Dock=""Right"" Text=""✓"" Foreground=""" + checkColor + @""" FontSize=""13.5"" FontWeight=""Bold"" Margin=""12,0,2,0"" VerticalAlignment=""Center"" Visibility=""Collapsed""/>
                                        <ContentPresenter ContentSource=""Header"" RecognizesAccessKey=""True"" VerticalAlignment=""Center""/>
                                    </DockPanel>
                                </Border>
                                <ControlTemplate.Triggers>
                                    <Trigger Property=""IsChecked"" Value=""True"">
                                        <Setter TargetName=""Check"" Property=""Visibility"" Value=""Visible""/>
                                        <Setter TargetName=""Row"" Property=""Background"" Value=""" + checkBg + @"""/>
                                        <Setter TargetName=""Row"" Property=""BorderBrush"" Value=""" + checkBorder + @"""/>
                                    </Trigger>
                                    <Trigger Property=""IsHighlighted"" Value=""True"">
                                        <Setter TargetName=""Row"" Property=""Background"" Value=""" + hoverBg + @"""/>
                                        <Setter TargetName=""Row"" Property=""BorderBrush"" Value=""" + hoverBorder + @"""/>
                                        <Setter Property=""Foreground"" Value=""" + hoverFg + @"""/>
                                    </Trigger>
                                </ControlTemplate.Triggers>
                            </ControlTemplate>
                        </Setter.Value>
                    </Setter>
                </Style>");

            Style exitMenuStyle = (Style)System.Windows.Markup.XamlReader.Parse(@"
                <Style xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation"" xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml"" TargetType=""MenuItem"">
                    <Setter Property=""Foreground"" Value=""" + exitFg + @"""/>
                    <Setter Property=""FontFamily"" Value=""Segoe UI""/>
                    <Setter Property=""FontSize"" Value=""13""/>
                    <Setter Property=""MinWidth"" Value=""256""/>
                    <Setter Property=""Template"">
                        <Setter.Value>
                            <ControlTemplate TargetType=""MenuItem"">
                                <Border x:Name=""Row"" Padding=""11,7.5,11,7.5"" Margin=""0,1.5"" Background=""Transparent"" BorderBrush=""Transparent"" BorderThickness=""1"" CornerRadius=""9"" SnapsToDevicePixels=""True"">
                                    <DockPanel LastChildFill=""True"">
                                        <ContentPresenter ContentSource=""Icon"" DockPanel.Dock=""Left"" Width=""18"" Height=""18"" Margin=""0,0,10,0"" VerticalAlignment=""Center"" HorizontalAlignment=""Center""/>
                                        <ContentPresenter ContentSource=""Header"" RecognizesAccessKey=""True"" VerticalAlignment=""Center""/>
                                    </DockPanel>
                                </Border>
                                <ControlTemplate.Triggers>
                                    <Trigger Property=""IsHighlighted"" Value=""True"">
                                        <Setter TargetName=""Row"" Property=""Background"" Value=""" + exitHoverBg + @"""/>
                                        <Setter TargetName=""Row"" Property=""BorderBrush"" Value=""#99F87171""/>
                                        <Setter Property=""Foreground"" Value=""" + exitHoverFg + @"""/>
                                    </Trigger>
                                </ControlTemplate.Triggers>
                            </ControlTemplate>
                        </Setter.Value>
                    </Setter>
                </Style>");

            Style sepStyle = (Style)System.Windows.Markup.XamlReader.Parse(@"
                <Style xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation"" xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml"" TargetType=""Separator"">
                    <Setter Property=""Template"">
                        <Setter.Value>
                            <ControlTemplate TargetType=""Separator"">
                                <Border Height=""1"" Margin=""8,4,8,4"">
                                    <Border.Background>
                                        <LinearGradientBrush StartPoint=""0,0.5"" EndPoint=""1,0.5"">
                                            <GradientStop Color=""#0094A3B8"" Offset=""0.0""/><GradientStop Color=""#3A94A3B8"" Offset=""0.25""/>
                                            <GradientStop Color=""#3A94A3B8"" Offset=""0.75""/><GradientStop Color=""#0094A3B8"" Offset=""1.0""/>
                                        </LinearGradientBrush>
                                    </Border.Background>
                                </Border>
                            </ControlTemplate>
                        </Setter.Value>
                    </Setter>
                </Style>");

            MenuItem itemToggle = new MenuItem { Header = "Show / Hide Gemini", Icon = BuildMenuStarIcon() };
            itemToggle.Click += delegate { ToggleGeminiWindow(); };

            _smallModeMenuItem = new MenuItem
            {
                Header = "Always-on-top Mini Window",
                Icon = BuildMenuStrokeIcon("M 15,3 L 21,9 L 17,13 L 16,18 L 12,14 L 5,21 L 10,12 L 6,8 L 11,7 Z", iconAccent),
                IsCheckable = true,
                IsChecked = _smallTopmostMode
            };
            _smallModeMenuItem.Click += delegate
            {
                _smallTopmostMode = _smallModeMenuItem.IsChecked;
                SavePosition();
                IntPtr visibleHwnd = FindVisibleGeminiMainWindow();
                if (visibleHwnd != IntPtr.Zero) { ApplyWindowMode(visibleHwnd, true); NativeMethods.SetForegroundWindow(visibleHwnd); }
            };

            MenuItem itemShot = new MenuItem { Header = "Screenshot to Gemini", Icon = BuildMenuStrokeIcon("M 4,7 L 8,7 L 10,4.5 L 14,4.5 L 16,7 L 20,7 C 21.1,7 22,7.9 22,9 L 22,18 C 22,19.1 21.1,20 20,20 L 4,20 C 2.9,20 2,19.1 2,18 L 2,9 C 2,7.9 2.9,7 4,7 Z M 12,10 A 3.5,3.5 0 1 0 12.01,10 Z", iconPrimary) };
            itemShot.Click += delegate { StartScreenshotAsk(); };

            MenuItem selection = new MenuItem { Header = "Pause Selection Helper", Icon = BuildMenuStrokeIcon("M 9,5 L 9,19 M 15,5 L 15,19", iconPrimary) };
            selection.Click += delegate { ToggleOrStartSelectionService(); };

            MenuItem itemTranslate = new MenuItem { Header = "Translate Selection to Gemini", Icon = BuildMenuStrokeIcon("M 3,6 L 13,6 M 8,3 L 8,6 M 11,6 C 10,11 7,14.5 3.5,16.5 M 5.5,9.5 C 7,12 9.5,14 12,15.5 M 13.5,20 L 17,11 L 20.5,20 M 14.8,17 L 19.2,17", iconPrimary) };
            itemTranslate.Click += delegate { StartTextAsk("Translate the following text into natural " + AppConfig.GetTargetPromptName(AppConfig.TargetLang) + ":\r\n"); };

            MenuItem itemSummarize = new MenuItem { Header = "Summarize Selection to Gemini", Icon = BuildMenuStrokeIcon("M 6,3 L 15,3 L 19,7 L 19,21 L 6,21 Z M 14.5,3 L 14.5,7.5 L 19,7.5 M 9,12 L 16,12 M 9,15.5 L 16,15.5 M 9,19 L 13,19", iconPrimary) };
            itemSummarize.Click += delegate { StartTextAsk("Summarize the core points of the following text in concise " + AppConfig.GetTargetPromptName(AppConfig.TargetLang) + ":\r\n"); };

            MenuItem itemCaptions = new MenuItem { Header = "Live Bilingual Captions", Icon = BuildMenuStrokeIcon("M 4,10 L 4,14 M 8,6 L 8,18 M 12,3 L 12,21 M 16,7 L 16,17 M 20,10 L 20,14", iconAccent) };
            itemCaptions.Click += delegate { LaunchSelfTool("--captions"); };

            MenuItem itemSettings = new MenuItem { Header = "API, Model & Language", Icon = BuildMenuStrokeIcon("M 12,8.5 A 3.5,3.5 0 1 0 12.01,8.5 Z M 12,2.5 L 12,5 M 12,19 L 12,21.5 M 2.5,12 L 5,12 M 19,12 L 21.5,12 M 5.3,5.3 L 7.1,7.1 M 16.9,16.9 L 18.7,18.7 M 18.7,5.3 L 16.9,7.1 M 7.1,16.9 L 5.3,18.7", iconPrimary) };
            itemSettings.Click += delegate { LaunchSelfTool("--captions-settings"); };

            MenuItem itemDashboard = new MenuItem { Header = "Dashboard (Usage / Style)", Icon = BuildMenuStrokeIcon("M 4,19 L 20,19 M 7,16 L 7,11 M 12,16 L 12,6 M 17,16 L 17,9", iconAccent) };
            itemDashboard.Click += delegate { LaunchSelfTool("--dashboard"); };

            MenuItem itemTheme = new MenuItem { Header = "Theme: " + AppConfig.GetThemeDisplayName(), Icon = BuildMenuStrokeIcon("M 12,3 A 9,9 0 1 0 21,12 C 21,10.3 19.6,9 18,9 L 16,9 C 14.9,9 14,9.9 14,11 C 14,12.1 14.9,13 16,13 C 16.5,13 17,13.5 17,14 A 5,5 0 0 1 12,19", iconPrimary) };
            itemTheme.Click += delegate
            {
                menu.IsOpen = false;
                AppConfig.SetTheme(AppConfig.NextTheme());
                SavePosition();
                if (_rootGrid != null)
                {
                    _rootGrid.Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(delegate { ApplyAppearanceFromConfig(true); }));
                }
            };

            MenuItem itemReset = new MenuItem { Header = "Reset to Bottom-Right", Icon = BuildMenuStrokeIcon("M 12,6 A 6,6 0 1 0 12.01,6 Z M 12,2 L 12,5 M 12,19 L 12,22 M 2,12 L 5,12 M 19,12 L 22,12 M 12,10.8 A 1.2,1.2 0 1 0 12.01,10.8 Z", iconAccent) };
            itemReset.Click += delegate { ResetToBottomRight(); };

            MenuItem itemExit = new MenuItem { Header = "Quit Floating Ball", Icon = BuildMenuStrokeIcon("M 13,4 L 6,4 C 4.9,4 4,4.9 4,6 L 4,18 C 4,19.1 4.9,20 6,20 L 13,20 M 10,12 L 20,12 M 16.5,8.5 L 20,12 L 16.5,15.5", iconPrimary) };
            itemExit.Click += delegate { _window.Close(); };

            menu.Opened += delegate
            {
                RevealFromEdgeIfHidden();
                UpdateIdleOpacity();
                if (_orbitView != null) _orbitView.SetDockedBase(true);
                selection.Header = "Start Selection Helper";
                if (IsSelectionServiceAlive())
                {
                    EventWaitHandle paused;
                    if (EventWaitHandle.TryOpenExisting(@"Local\GeminiBallEnSelectionPaused", out paused))
                    {
                        using (paused) selection.Header = paused.WaitOne(0) ? "Resume Selection Helper" : "Pause Selection Helper";
                    }
                }
                StartMenuDismissWatch(menu);
            };
            menu.Closed += delegate
            {
                StopMenuDismissWatch();
                _menuClosedAtTick = Environment.TickCount;
                UpdateIdleOpacity();
                ScheduleEdgeAutoHide();
                if (_orbitView != null) _orbitView.SetDockedBase(false);
            };

            menu.Items.Add(itemToggle);
            menu.Items.Add(_smallModeMenuItem);
            menu.Items.Add(itemShot);
            menu.Items.Add(selection);
            menu.Items.Add(itemTranslate);
            menu.Items.Add(itemSummarize);
            menu.Items.Add(new Separator());
            menu.Items.Add(itemCaptions);
            menu.Items.Add(itemSettings);
            menu.Items.Add(itemDashboard);
            menu.Items.Add(itemTheme);
            menu.Items.Add(new Separator());
            menu.Items.Add(itemReset);
            menu.Items.Add(itemExit);

            foreach (MenuItem item in menu.Items.OfType<MenuItem>()) item.Style = (item == itemExit) ? exitMenuStyle : menuStyle;
            foreach (Separator sep in menu.Items.OfType<Separator>()) sep.Style = sepStyle;

            return menu;
        }

        private static UIElement BuildMenuPreviewCard(string themeId)
        {
            AppConfig.SetTheme(themeId);
            string glowStops, borderStops, bgStops, textFg, checkBg, checkBorder, hoverBg, hoverBorder, hoverFg, iconPrimary, iconAccent, exitFg, exitHoverBg, exitHoverFg;
            GetThemeMenuColors(themeId, out glowStops, out borderStops, out bgStops, out textFg, out checkBg, out checkBorder, out hoverBg, out hoverBorder, out hoverFg, out iconPrimary, out iconAccent, out exitFg, out exitHoverBg, out exitHoverFg);

            var menu = BuildContextMenu();
            var items = new List<object>();
            foreach (var it in menu.Items) items.Add(it);
            menu.Items.Clear();

            string glowOpacity = (themeId == "obsidian") ? "0.28" : (themeId == "light" ? "0.45" : "0.78");
            var shell = new Grid { Margin = new Thickness(14), VerticalAlignment = VerticalAlignment.Center };
            var glowBorder = new Border
            {
                CornerRadius = new CornerRadius(15), BorderThickness = new Thickness(2.4),
                BorderBrush = (Brush)System.Windows.Markup.XamlReader.Parse(@"<LinearGradientBrush xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation"" StartPoint=""0,0"" EndPoint=""1,1"">" + glowStops + "</LinearGradientBrush>"),
                Opacity = double.Parse(glowOpacity, CultureInfo.InvariantCulture),
                Effect = new BlurEffect { Radius = 9 }
            };
            var card = new Border
            {
                CornerRadius = new CornerRadius(14), BorderThickness = new Thickness(1.5), Padding = new Thickness(7),
                BorderBrush = (Brush)System.Windows.Markup.XamlReader.Parse(@"<LinearGradientBrush xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation"" StartPoint=""0,0"" EndPoint=""1,1"">" + borderStops + "</LinearGradientBrush>"),
                Background = (Brush)System.Windows.Markup.XamlReader.Parse(@"<LinearGradientBrush xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation"" StartPoint=""0,0"" EndPoint=""1,1"">" + bgStops + "</LinearGradientBrush>"),
                Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 18, ShadowDepth = 4, Opacity = 0.45 }
            };
            var sp = new StackPanel();
            foreach (var it in items)
            {
                if (it is MenuItem) sp.Children.Add((MenuItem)it);
                else if (it is Separator) sp.Children.Add((Separator)it);
            }
            card.Child = sp;
            shell.Children.Add(glowBorder);
            shell.Children.Add(card);
            return shell;
        }

        private static int RenderMenuUiPreviewAndExit(string outPath)
        {
            var bg = new Grid
            {
                Width = 372,
                Height = 620,
                Background = new LinearGradientBrush(ParseColor("#090D18"), ParseColor("#111A2E"), 35)
            };
            var host = new Grid { Margin = new Thickness(22, 18, 22, 18), VerticalAlignment = VerticalAlignment.Center };
            host.Children.Add(BuildMenuPreviewCard(AppConfig.ThemeId));
            bg.Children.Add(host);
            bg.Measure(new Size(372, 620));
            bg.Arrange(new Rect(0, 0, 372, 620));
            bg.UpdateLayout();

            var rtb = new RenderTargetBitmap(372, 620, 96, 96, PixelFormats.Pbgra32);
            rtb.Render(bg);
            var enc = new PngBitmapEncoder();
            enc.Frames.Add(BitmapFrame.Create(rtb));
            string dir = System.IO.Path.GetDirectoryName(outPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
            using (var fs = File.Open(outPath, FileMode.Create)) enc.Save(fs);
            return 0;
        }

        private static int RenderThemesPreviewAndExit(string outPath)
        {
            string savedTheme = AppConfig.ThemeId;
            string[] ids = new[] { "rainbow", "glacier", "obsidian", "light" };
            string[] labels = new[] { "1. Rainbow Neon", "2. Glacier Blue", "3. Obsidian Minimal", "4. Frosted Light" };

            var root = new Grid
            {
                Width = 1360,
                Height = 668,
                Background = new LinearGradientBrush(ParseColor("#090D18"), ParseColor("#151F33"), 25)
            };
            var row = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };

            for (int i = 0; i < ids.Length; i++)
            {
                var col = new StackPanel { Margin = new Thickness(8, 0, 8, 0) };
                col.Children.Add(new TextBlock
                {
                    Text = labels[i],
                    FontFamily = new FontFamily("Segoe UI"),
                    FontSize = 14,
                    FontWeight = FontWeights.Bold,
                    Foreground = new SolidColorBrush(ParseColor("#E2E8F0")),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 0, 0, 4)
                });
                col.Children.Add(BuildMenuPreviewCard(ids[i]));
                row.Children.Add(col);
            }
            AppConfig.SetTheme(savedTheme);

            root.Children.Add(row);
            root.Measure(new Size(1360, 668));
            root.Arrange(new Rect(0, 0, 1360, 668));
            root.UpdateLayout();

            var rtb = new RenderTargetBitmap(1360, 668, 96, 96, PixelFormats.Pbgra32);
            rtb.Render(root);
            var enc = new PngBitmapEncoder();
            enc.Frames.Add(BitmapFrame.Create(rtb));
            string dir = System.IO.Path.GetDirectoryName(outPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
            using (var fs = File.Open(outPath, FileMode.Create)) enc.Save(fs);
            return 0;
        }

        private static void OnMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            RevealFromEdgeIfHidden();
            if (_rootGrid.ContextMenu != null && _rootGrid.ContextMenu.IsOpen)
            {
                _rootGrid.ContextMenu.IsOpen = false;
                _suppressNextLeftToggle = true;
            }
            else if (unchecked(Environment.TickCount - _menuClosedAtTick) < 220)
            {
                _suppressNextLeftToggle = true;
            }
            else
            {
                _suppressNextLeftToggle = false;
            }

            _isMouseDown = true;
            _hasDragged = false;
            UpdateIdleOpacity();
            NativeMethods.GetCursorPos(out _startCursorPoint);
            _startWinLeft = _window.Left;
            _startWinTop = _window.Top;
            _rootGrid.CaptureMouse();
            if (_orbitView != null) _orbitView.SetPressedState(true);
            e.Handled = true;
        }

        private static void OnMouseMove(object sender, MouseEventArgs e)
        {
            if (!_isMouseDown) return;
            NativeMethods.POINT current;
            NativeMethods.GetCursorPos(out current);
            int dx = current.X - _startCursorPoint.X;
            int dy = current.Y - _startCursorPoint.Y;

            if (Math.Abs(dx) > 5 || Math.Abs(dy) > 5)
            {
                _hasDragged = true;
                Vector dipOffset = new Vector(dx, dy);
                PresentationSource source = PresentationSource.FromVisual(_window);
                if (source != null && source.CompositionTarget != null)
                {
                    dipOffset = source.CompositionTarget.TransformFromDevice.Transform(dipOffset);
                }
                _window.Left = _startWinLeft + dipOffset.X;
                _window.Top = _startWinTop + dipOffset.Y;
                ClampWindowToVirtualScreen();
            }
        }

        private static void OnMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (!_isMouseDown) return;
            _isMouseDown = false;
            _rootGrid.ReleaseMouseCapture();
            UpdateIdleOpacity();
            if (_orbitView != null) _orbitView.SetPressedState(false);

            if (_hasDragged)
            {
                _suppressNextLeftToggle = false;
                EvaluateEdgeSnapAfterDrag();
                SavePosition();
            }
            else if (_suppressNextLeftToggle)
            {
                _suppressNextLeftToggle = false;
            }
            else
            {
                if (_orbitView != null) _orbitView.TriggerOrbit();
                ToggleGeminiWindow();
            }
            e.Handled = true;
        }

        private static string ResolveGeminiExe()
        {
            string[] localRoots = new[]
            {
                Environment.GetEnvironmentVariable("LOCALAPPDATA"),
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "AppData", "Local")
            };
            for (int r = 0; r < localRoots.Length; r++)
            {
                string localAppData = localRoots[r];
                if (string.IsNullOrEmpty(localAppData)) continue;
                string baseDir = System.IO.Path.Combine(localAppData, "Google", "Gemini");
                if (!Directory.Exists(baseDir)) continue;
                try
                {
                    DirectoryInfo[] sorted = new DirectoryInfo(baseDir).GetDirectories("app-*").OrderByDescending(d => d.LastWriteTimeUtc).ToArray();
                    for (int i = 0; i < sorted.Length; i++)
                    {
                        string candidate = System.IO.Path.Combine(sorted[i].FullName, "Gemini.exe");
                        if (File.Exists(candidate)) return candidate;
                    }
                }
                catch { }
                string fallback = System.IO.Path.Combine(baseDir, "Gemini.exe");
                if (File.Exists(fallback)) return fallback;
            }
            return null;
        }

        private static bool IsGeminiProcessId(uint pid)
        {
            if (pid == 0) return false;
            try
            {
                using (Process proc = Process.GetProcessById((int)pid))
                {
                    return string.Equals(proc.ProcessName, "Gemini", StringComparison.OrdinalIgnoreCase);
                }
            }
            catch { return false; }
        }

        private static IntPtr FindVisibleGeminiMainWindow()
        {
            IntPtr found = IntPtr.Zero;
            NativeMethods.EnumWindows(delegate(IntPtr hWnd, IntPtr lParam)
            {
                if (!NativeMethods.IsWindowVisible(hWnd) || NativeMethods.IsIconic(hWnd)) return true;
                NativeMethods.RECT rect;
                if (!NativeMethods.GetWindowRect(hWnd, out rect)) return true;
                if (rect.Right - rect.Left < 300 || rect.Bottom - rect.Top < 350) return true;
                uint pid; NativeMethods.GetWindowThreadProcessId(hWnd, out pid);
                if (IsGeminiProcessId(pid)) { found = hWnd; return false; }
                return true;
            }, IntPtr.Zero);
            return found;
        }

        private static bool IsGeminiForegroundActive()
        {
            IntPtr fg = NativeMethods.GetForegroundWindow();
            if (fg == IntPtr.Zero || !NativeMethods.IsWindowVisible(fg) || NativeMethods.IsIconic(fg)) return false;
            uint pid; NativeMethods.GetWindowThreadProcessId(fg, out pid);
            return IsGeminiProcessId(pid);
        }

        private static void StartGemini(string arguments)
        {
            string exePath = ResolveGeminiExe();
            if (string.IsNullOrEmpty(exePath))
            {
                MessageBox.Show("Official Gemini desktop app not found. Install Google Gemini for Windows to use app integration.",
                    "Gemini Floating Ball", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            ProcessStartInfo psi = new ProcessStartInfo { FileName = exePath, Arguments = arguments ?? "", UseShellExecute = false };
            psi.EnvironmentVariables["GEMINI_ENABLE_MINICHAT"] = "false";
            try { Process.Start(psi); }
            catch (Exception ex) { MessageBox.Show("Failed to launch Gemini: " + ex.Message, "Gemini Floating Ball", MessageBoxButton.OK, MessageBoxImage.Error); }
        }

        private static void ToggleGeminiWindow()
        {
            if (_smallTopmostMode)
            {
                if (FindVisibleGeminiMainWindow() != IntPtr.Zero) { StopArrangeTimer(); StartGemini("--hide"); }
                else { ShowAndArrangeGemini(null); }
            }
            else
            {
                if (IsGeminiForegroundActive()) { StopArrangeTimer(); StartGemini("--hide"); }
                else { ShowAndArrangeGemini(null); }
            }
        }

        private static void StopArrangeTimer() { if (_arrangeTimer != null) { _arrangeTimer.Stop(); _arrangeTimer = null; } }

        private static void ApplyWindowMode(IntPtr geminiHwnd, bool forceResizeToDefault)
        {
            if (geminiHwnd == IntPtr.Zero) return;
            if (NativeMethods.IsIconic(geminiHwnd)) NativeMethods.ShowWindow(geminiHwnd, NativeMethods.SW_RESTORE);

            double scaleX = 1.0, scaleY = 1.0;
            PresentationSource source = PresentationSource.FromVisual(_window);
            if (source != null && source.CompositionTarget != null)
            {
                scaleX = source.CompositionTarget.TransformToDevice.M11;
                scaleY = source.CompositionTarget.TransformToDevice.M22;
                if (scaleX <= 0.1) scaleX = 1.0; if (scaleY <= 0.1) scaleY = 1.0;
            }

            IntPtr ballHwnd = new WindowInteropHelper(_window).Handle;
            NativeMethods.RECT ballRect;
            if (!NativeMethods.GetWindowRect(ballHwnd, out ballRect))
            {
                ballRect.Left = (int)Math.Round(_window.Left * scaleX);
                ballRect.Top = (int)Math.Round(_window.Top * scaleY);
                ballRect.Right = ballRect.Left + (int)Math.Round(_window.Width * scaleX);
                ballRect.Bottom = ballRect.Top + (int)Math.Round(_window.Height * scaleY);
            }

            System.Drawing.Rectangle workArea = System.Windows.Forms.Screen.FromPoint(new System.Drawing.Point(ballRect.Left, ballRect.Top)).WorkingArea;

            if (_smallTopmostMode)
            {
                int targetW = Math.Min((int)Math.Round(420 * scaleX), workArea.Width);
                int targetH = Math.Min((int)Math.Round(620 * scaleY), workArea.Height);
                NativeMethods.RECT gRect;
                int curW = NativeMethods.GetWindowRect(geminiHwnd, out gRect) ? (gRect.Right - gRect.Left) : (targetW + 999);
                if (forceResizeToDefault || curW > (int)Math.Round(620 * scaleX))
                {
                    int ballCenterX = (ballRect.Left + ballRect.Right) / 2;
                    int workCenterX = workArea.Left + workArea.Width / 2;
                    int x = (ballCenterX > workCenterX) ? (ballRect.Left - targetW - 10) : (ballRect.Right + 10);
                    int y = ballRect.Bottom - targetH;
                    x = Math.Max(workArea.Left, Math.Min(x, workArea.Right - targetW));
                    y = Math.Max(workArea.Top, Math.Min(y, workArea.Bottom - targetH));
                    NativeMethods.SetWindowPos(geminiHwnd, NativeMethods.HWND_TOPMOST, x, y, targetW, targetH, NativeMethods.SWP_SHOWWINDOW);
                }
                else
                {
                    NativeMethods.SetWindowPos(geminiHwnd, NativeMethods.HWND_TOPMOST, 0, 0, 0, 0, NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_SHOWWINDOW);
                }
            }
            else if (forceResizeToDefault)
            {
                int bigW = Math.Min((int)Math.Round(1050 * scaleX), workArea.Width);
                int bigH = Math.Min((int)Math.Round(760 * scaleY), workArea.Height);
                int cx = workArea.Left + Math.Max(0, (workArea.Width - bigW) / 2);
                int cy = workArea.Top + Math.Max(0, (workArea.Height - bigH) / 2);
                NativeMethods.SetWindowPos(geminiHwnd, NativeMethods.HWND_NOTOPMOST, cx, cy, bigW, bigH, NativeMethods.SWP_SHOWWINDOW);
            }
            else
            {
                NativeMethods.SetWindowPos(geminiHwnd, NativeMethods.HWND_NOTOPMOST, 0, 0, 0, 0, NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_SHOWWINDOW);
            }
        }

        private static void ShowAndArrangeGemini(Action onReadyAfterFocus)
        {
            StopArrangeTimer();
            StartGemini("");
            int attempts = 0;
            DispatcherTimer pollTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(150) };
            pollTimer.Tick += delegate
            {
                attempts++;
                IntPtr geminiHwnd = FindVisibleGeminiMainWindow();
                if (geminiHwnd != IntPtr.Zero)
                {
                    pollTimer.Stop();
                    if (_arrangeTimer == pollTimer) _arrangeTimer = null;
                    ApplyWindowMode(geminiHwnd, false);
                    NativeMethods.SetForegroundWindow(geminiHwnd);
                    if (onReadyAfterFocus != null) RunAfterDelay(550, onReadyAfterFocus);
                }
                else if (attempts >= 20)
                {
                    pollTimer.Stop();
                    if (_arrangeTimer == pollTimer) _arrangeTimer = null;
                }
            };
            _arrangeTimer = pollTimer;
            pollTimer.Start();
        }

        private static void StopActiveTimer() { if (_activeTimer != null) { _activeTimer.Stop(); _activeTimer = null; } }

        private static void RunAfterDelay(int ms, Action action)
        {
            StopActiveTimer();
            DispatcherTimer timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(ms) };
            timer.Tick += delegate { timer.Stop(); if (_activeTimer == timer) _activeTimer = null; action(); };
            _activeTimer = timer;
            timer.Start();
        }

        private static void StartScreenshotAsk()
        {
            StopActiveTimer();
            uint seqBefore = NativeMethods.GetClipboardSequenceNumber();
            NativeMethods.SendCombo(NativeMethods.VK_LWIN, NativeMethods.VK_SHIFT, NativeMethods.VK_S);

            int ticks = 0;
            DispatcherTimer pollTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(300) };
            pollTimer.Tick += delegate
            {
                ticks++;
                if (ticks > 67) { pollTimer.Stop(); if (_activeTimer == pollTimer) _activeTimer = null; return; }
                try
                {
                    if (NativeMethods.GetClipboardSequenceNumber() != seqBefore && Clipboard.ContainsImage())
                    {
                        pollTimer.Stop();
                        if (_activeTimer == pollTimer) _activeTimer = null;
                        ShowAndArrangeGemini(delegate { NativeMethods.SendCombo(NativeMethods.VK_CONTROL, 0, NativeMethods.VK_V); });
                    }
                }
                catch { }
            };
            _activeTimer = pollTimer;
            pollTimer.Start();
        }

        private static void StartTextAsk(string prefix)
        {
            StopActiveTimer();
            if (_lastExternalHwnd != IntPtr.Zero) NativeMethods.SetForegroundWindow(_lastExternalHwnd);
            RunAfterDelay(120, delegate
            {
                NativeMethods.SendCombo(NativeMethods.VK_CONTROL, 0, NativeMethods.VK_C);
                RunAfterDelay(180, delegate
                {
                    string clipText = "";
                    try { if (Clipboard.ContainsText()) clipText = Clipboard.GetText(); } catch { }
                    if (!string.IsNullOrWhiteSpace(clipText))
                    {
                        try { Clipboard.SetText(prefix + clipText); } catch { }
                        ShowAndArrangeGemini(delegate { NativeMethods.SendCombo(NativeMethods.VK_CONTROL, 0, NativeMethods.VK_V); });
                    }
                    else
                    {
                        ShowAndArrangeGemini(null);
                    }
                });
            });
        }

        private static void ResetToBottomRight()
        {
            _dockedEdge = 0; _isPeekedHidden = false;
            Rect wa = SystemParameters.WorkArea;
            _window.Left = Math.Max(20, wa.Right - _window.Width - 10);
            _window.Top = Math.Max(20, wa.Bottom - _window.Height - 100);
            SavePosition();
        }

        private static void LoadPosition()
        {
            Rect wa = SystemParameters.WorkArea;
            double left = Math.Max(20, wa.Right - _window.Width - 10);
            double top = Math.Max(20, wa.Bottom - _window.Height - 100);
            _smallTopmostMode = true;

            string cfgPath = AppConfig.ResolveConfigPath();
            if (File.Exists(cfgPath))
            {
                try
                {
                    string[] lines = File.ReadAllLines(cfgPath, Encoding.UTF8);
                    double parsedLeft = left, parsedTop = top;
                    bool hasLeft = false, hasTop = false;
                    for (int i = 0; i < lines.Length; i++)
                    {
                        string line = lines[i].Trim();
                        if (line.StartsWith("Left=", StringComparison.OrdinalIgnoreCase))
                        {
                            if (double.TryParse(line.Substring(5), NumberStyles.Float, CultureInfo.InvariantCulture, out parsedLeft)) hasLeft = true;
                        }
                        else if (line.StartsWith("Top=", StringComparison.OrdinalIgnoreCase))
                        {
                            if (double.TryParse(line.Substring(4), NumberStyles.Float, CultureInfo.InvariantCulture, out parsedTop)) hasTop = true;
                        }
                        else if (line.StartsWith("SmallTopmost=", StringComparison.OrdinalIgnoreCase))
                        {
                            _smallTopmostMode = !string.Equals(line.Substring(13).Trim(), "0", StringComparison.OrdinalIgnoreCase);
                        }
                    }
                    if (hasLeft && hasTop) { left = parsedLeft; top = parsedTop; }
                }
                catch { }
            }
            _window.Left = left;
            _window.Top = top;
            ClampWindowToVirtualScreen();
        }

        private static void SavePosition()
        {
            AppConfig.SaveSettings(_window != null ? (double?)_window.Left : null, _window != null ? (double?)_window.Top : null, _smallTopmostMode);
        }
    }
}
