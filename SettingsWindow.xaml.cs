using System;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace GhostPro
{
    public partial class SettingsWindow : Window
    {
        public bool ApplyToCalc { get; private set; } = true;
        public bool ApplyToViewer { get; private set; } = true;
        public bool ApplyToOverlay { get; private set; } = true;

        public SettingsWindow()
        {
            InitializeComponent();
            LoadCurrentSettings();
        }

        private void LoadCurrentSettings()
        {
            var s = AppSettings.Current;
            tbTextColor.Text = s.TextColor;
            tbBgColor.Text = s.BackgroundColor;
            tbSnowColor.Text = s.SnowColor;
            sliderOpacity.Value = s.WindowOpacity * 100;
            lblOpacity.Text = ((int)(s.WindowOpacity * 100)) + "%";

            UpdatePreview(PreviewTextColor, s.TextColor);
            UpdatePreview(PreviewBgColor, s.BackgroundColor);
            UpdatePreview(PreviewSnowColor, s.SnowColor);
        }

        private void TitleBar_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
                DragMove();
        }

        private void CloseBtn_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private static readonly Regex HexColorRegex = new Regex(@"^#([0-9A-Fa-f]{6}|[0-9A-Fa-f]{8})$");

        private void ColorTextChanged(object sender, TextChangedEventArgs e)
        {
            var tb = sender as TextBox;
            if (tb == null) return;

            string hex = tb.Text?.Trim();
            if (!HexColorRegex.IsMatch(hex ?? "")) return;

            if (tb == tbTextColor) UpdatePreview(PreviewTextColor, hex);
            else if (tb == tbBgColor) UpdatePreview(PreviewBgColor, hex);
            else if (tb == tbSnowColor) UpdatePreview(PreviewSnowColor, hex);
        }

        private void UpdatePreview(Border preview, string hex)
        {
            try
            {
                var color = (Color)ColorConverter.ConvertFromString(hex);
                preview.Background = new SolidColorBrush(color);
            }
            catch { }
        }

        private void SliderOpacity_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (lblOpacity != null)
                lblOpacity.Text = ((int)sliderOpacity.Value) + "%";
        }

        private void ApplyBtn_Click(object sender, RoutedEventArgs e)
        {
            var s = AppSettings.Current;

            string txtColor = tbTextColor.Text?.Trim();
            string bgColor = tbBgColor.Text?.Trim();
            string snowColor = tbSnowColor.Text?.Trim();

            if (!HexColorRegex.IsMatch(txtColor ?? ""))
            { ShowError("Text Color inválido. Use formato #RRGGBB"); return; }
            if (!HexColorRegex.IsMatch(bgColor ?? ""))
            { ShowError("Background Color inválido. Use formato #RRGGBB"); return; }
            if (!HexColorRegex.IsMatch(snowColor ?? ""))
            { ShowError("Snow Color inválido. Use formato #RRGGBB"); return; }

            s.TextColor = txtColor;
            s.BackgroundColor = bgColor;
            s.SnowColor = snowColor;
            s.WindowOpacity = sliderOpacity.Value / 100.0;

            ApplyToCalc = chkCalc.IsChecked == true;
            ApplyToViewer = chkViewer.IsChecked == true;
            ApplyToOverlay = chkOverlay.IsChecked == true;

            s.Save();
            AppSettings.RaiseSettingsChanged();

            DialogResult = true;
            Close();
        }

        private void ResetBtn_Click(object sender, RoutedEventArgs e)
        {
            tbTextColor.Text = AppSettings.DefaultTextColor;
            tbBgColor.Text = AppSettings.DefaultBackgroundColor;
            tbSnowColor.Text = AppSettings.DefaultSnowColor;
            sliderOpacity.Value = AppSettings.DefaultWindowOpacity * 100;

            UpdatePreview(PreviewTextColor, AppSettings.DefaultTextColor);
            UpdatePreview(PreviewBgColor, AppSettings.DefaultBackgroundColor);
            UpdatePreview(PreviewSnowColor, AppSettings.DefaultSnowColor);
        }

        private void ShowError(string msg)
        {
            MessageBox.Show(msg, "Settings", MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        private void PickColor_Click(object sender, RoutedEventArgs e)
        {
            var btn = sender as System.Windows.Controls.Button;
            if (btn == null || btn.Tag == null) return;

            string targetName = btn.Tag.ToString();
            var tb = this.FindName(targetName) as TextBox;
            if (tb == null) return;

            var dlg = new System.Windows.Forms.ColorDialog();
            dlg.FullOpen = true;

            try
            {
                var c = (Color)ColorConverter.ConvertFromString(tb.Text?.Trim());
                dlg.Color = System.Drawing.Color.FromArgb(c.R, c.G, c.B);
            }
            catch { }

            if (dlg.ShowDialog() == System.Windows.Forms.DialogResult.OK)
            {
                var picked = dlg.Color;
                tb.Text = string.Format("#{0:X2}{1:X2}{2:X2}", picked.R, picked.G, picked.B);
            }
        }
    }
}
