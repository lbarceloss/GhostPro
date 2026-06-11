using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace GhostPro
{
    public partial class OverlayWindow : Window
    {
        private HwndSource _source;

        public OverlayWindow()
        {
            InitializeComponent();
        }

        private const int WM_NCHITTEST = 0x0084;
        private const int HTCLIENT = 1;
        private const int HTTRANSPARENT = -1;

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            var hwnd = new WindowInteropHelper(this).Handle;
            _source = HwndSource.FromHwnd(hwnd);
            _source.AddHook(WndProc);

            Left = 20;
            Top = 20;

            ApplySettings();
        }

        public void ApplySettings()
        {
            if (!Dispatcher.CheckAccess()) { Dispatcher.Invoke(ApplySettings); return; }
            try
            {
                var s = AppSettings.Current;
                var bgColor = (Color)ColorConverter.ConvertFromString(s.BackgroundColor);
                var snowColor = (Color)ColorConverter.ConvertFromString(s.SnowColor);

                MainBorder.Background = new SolidColorBrush(Color.FromArgb(0xD9, bgColor.R, bgColor.G, bgColor.B));
                SnowBg.SnowColor = snowColor;
                SnowBg.RefreshColors();
                this.Opacity = s.WindowOpacity;
            }
            catch { }
        }

        protected override void OnClosed(EventArgs e)
        {
            if (_source != null)
            {
                _source.RemoveHook(WndProc);
                _source = null;
            }
            base.OnClosed(e);
        }

        private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == WM_NCHITTEST)
            {
                int x = (short)((lParam.ToInt32()) & 0xFFFF);
                int y = (short)((lParam.ToInt32() >> 16) & 0xFFFF);

                Point p = PointFromScreen(new Point(x, y));

                if (DragHandle != null && DragHandle.IsVisible)
                {
                    Point tl = DragHandle.TranslatePoint(new Point(0, 0), this);
                    Rect r = new Rect(tl, new Size(DragHandle.ActualWidth, DragHandle.ActualHeight));

                    if (r.Contains(p))
                    {
                        handled = true;
                        return new IntPtr(HTCLIENT);
                    }
                }

                handled = true;
                return new IntPtr(HTTRANSPARENT);
            }

            return IntPtr.Zero;
        }

        private void DragHandle_MouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            try { DragMove(); } catch { }
        }

        private string _lastShotInfo = "";

        public void UpdateOverlay(double pb, string lastResult, string shotInfo = null)
        {
            if (!Dispatcher.CheckAccess())
            {
                Dispatcher.Invoke(() => UpdateOverlay(pb, lastResult, shotInfo));
                return;
            }

            pbTEXT.Text = pb.ToString(System.Globalization.CultureInfo.InvariantCulture);

            pbTEXT.Foreground = pb > 0
                ? Brushes.LimeGreen
                : (pb < 0 ? Brushes.Red : Brushes.White);

            if (!string.IsNullOrWhiteSpace(lastResult))
                resultTEXT.Text = lastResult;

            if (shotInfo != null)
                _lastShotInfo = shotInfo;

            shotInfoTEXT.Text = _lastShotInfo;
        }
    }
}
