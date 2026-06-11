using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace GhostPro
{
    public partial class ViewerWindow : Window
    {
        public ViewerWindow()
        {
            InitializeComponent();
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                ApplySettings();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Falha ao carregar animação do Viewer: " + ex.Message);
            }
        }

        public void ApplySettings()
        {
            if (!Dispatcher.CheckAccess()) { Dispatcher.Invoke(ApplySettings); return; }
            try
            {
                var s = AppSettings.Current;
                var bgColor = (Color)ColorConverter.ConvertFromString(s.BackgroundColor);
                var snowColor = (Color)ColorConverter.ConvertFromString(s.SnowColor);

                MainBorder.Background = new SolidColorBrush(bgColor);
                SnowBg.SnowColor = snowColor;
                SnowBg.RefreshColors();
                this.Opacity = s.WindowOpacity;
            }
            catch { }
        }

        private void Window_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
                DragMove();
        }

        private void Grid_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
                DragMove();
        }

        private void MinimizeBtn_Click(object sender, MouseButtonEventArgs e)
        {
            this.WindowState = WindowState.Minimized;
            e.Handled = true;
        }

        private void CloseBtn_Click(object sender, MouseButtonEventArgs e)
        {
            this.Close();
            e.Handled = true;
        }

    }

    public class ClockwiseAngleConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            double a;
            if (!double.TryParse(value?.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out a))
            {
                a = 0.0;
            }

            a = ((360.0 - a) % 360.0 + 360.0) % 360.0;
            return Math.Round(a, 0);
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            double a;
            if (!double.TryParse(value?.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out a))
            {
                a = 0.0;
            }
            a = ((360.0 - a) % 360.0 + 360.0) % 360.0;
            return (a);
        }
    }
}
