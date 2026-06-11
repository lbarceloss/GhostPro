using System;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace SmartCalculator
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            InitComboBoxes();
        }

        private void InitComboBoxes()
        {
            // Club
            string[] clubNames = { "1W", "2W", "3W", "2I", "3I", "4I", "5I", "6I", "7I", "8I", "9I", "PW", "SW" };
            foreach (var name in clubNames)
                cmbClub.Items.Add(name);
            cmbClub.SelectedIndex = 0;

            // Shot
            string[] shotNames = { "Dunk", "Tomahawk", "Spike", "Cobra" };
            foreach (var name in shotNames)
                cmbShot.Items.Add(name);
            cmbShot.SelectedIndex = 0;

            // Power Shot
            string[] psNames = { "No Power Shot", "1 Power Shot", "2 Power Shot", "15y Power Shot" };
            foreach (var name in psNames)
                cmbPowerShot.Items.Add(name);
            cmbPowerShot.SelectedIndex = 0;
        }

        private double ParseInput(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return 0.0;
            if (double.TryParse(value, NumberStyles.Any, CultureInfo.InvariantCulture, out double result))
                return result;
            // Try with comma as decimal separator
            if (double.TryParse(value.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out double result2))
                return result2;
            return 0.0;
        }

        private void CalcMycella_Click(object sender, RoutedEventArgs e)
        {
            double shotDegree = ParseInput(tbMycDegree.Text);
            double alignDegree = ParseInput(tbMycAlignDeg.Text);
            double slopeBreak = ParseInput(tbMycSlopeBreak.Text);
            double resWidth = ParseInput(tbRelWidth.Text);
            double resHeight = ParseInput(tbRelHeight.Text);
            bool autoFit = cbAutoFit.IsChecked ?? true;

            double result = Calculator.CalcMycella(shotDegree, alignDegree, slopeBreak, resWidth, resHeight, autoFit);

            tbDegree.Text = shotDegree.ToString(CultureInfo.InvariantCulture);
            tbSlopeBreak.Text = result.ToString("F3", CultureInfo.InvariantCulture);
        }

        private void Calc_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                double power = ParseInput(tbPower.Text);
                double auxpartPwr = ParseInput(tbAuxpartPwr.Text);
                double cardPwr = ParseInput(tbCardPwr.Text);
                double mascotPwr = ParseInput(tbMascotPwr.Text);
                double cardPsPwr = ParseInput(tbCardPsPwr.Text);

                int clubIndex = cmbClub.SelectedIndex;
                ClubInfo clubInfo = ClubData.Clubs[clubIndex];

                int shotIndex = cmbShot.SelectedIndex;
                ShotType shot = (ShotType)shotIndex;

                int psIndex = cmbPowerShot.SelectedIndex;
                int powerShot = psIndex;

                double distance = ParseInput(tbDistance.Text);
                double height = ParseInput(tbHeight.Text);
                double wind = ParseInput(tbWind.Text);
                double degree = ParseInput(tbDegree.Text);
                double ground = ParseInput(tbGround.Text);
                double spin = ParseInput(tbSpin.Text);
                double curve = ParseInput(tbCurve.Text);

                // Parse slope break (can be a number or "x,y,z" vector)
                object slopeBreak = Calculator.ParseSlopeBreak(tbSlopeBreak.Text);

                // 100% ground default
                if (ground == 0.0)
                    ground = 100.0;

                // Build power player
                var powerPlayer = new PowerPlayer
                {
                    Pwr = power,
                    Options = new PowerOptions
                    {
                        Auxpart = auxpartPwr,
                        Mascot = mascotPwr,
                        Card = cardPwr,
                        PsAuxpart = 0,
                        PsMascot = 0,
                        PsCard = cardPsPwr
                    }
                };

                // First calculation
                var found = Calculator.FindPower(powerPlayer, clubInfo, shot, powerShot,
                    distance, height, wind, degree, ground, spin, curve, slopeBreak);

                var f = new System.Collections.Generic.List<FindPowerResult> { found };
                int indexF = 0;

                if (found.Power != -1)
                {
                    do
                    {
                        indexF++;
                        var prev = f[indexF - 1];

                        f.Add(Calculator.FindPower(powerPlayer, clubInfo, shot, powerShot,
                            distance, height, wind, degree, ground, spin, curve, slopeBreak,
                            Math.Atan2(prev.Desvio * 1.5, distance),
                            prev.Power));

                    } while (f[indexF].Power != -1 && f[indexF - 1].Power != -1 &&
                             Math.Abs(f[indexF - 1].Desvio - f[indexF].Desvio) >= 0.05);
                }

                if (f[indexF].Power != -1)
                {
                    var result = f[indexF];

                    double resWidth = ParseInput(tbRelWidth.Text);
                    double resHeight = ParseInput(tbRelHeight.Text);
                    double smartDevLimit = ParseInput(tbSmartDevLimit.Text);

                    double desvioByDeg = Calculator.DesvioByDegree(result.Desvio, distance);
                    double pbReal = result.Desvio / Calculator.YARDS_TO_PB * -1;
                    double pbDesvio = desvioByDeg / Calculator.YARDS_TO_PB;
                    string smartStr = Calculator.SmartDesvio(result.SmartData, smartDevLimit, resWidth, resHeight);

                    tbResult.Foreground = new SolidColorBrush(Colors.White);
                    tbResult.Text = $"{(result.Power * 100):F1}%, {(result.PowerRange * result.Power):F1}y, {pbDesvio:F2}pb Real({pbReal:F2}pb), Smart({smartStr})";
                }
                else
                {
                    tbResult.Foreground = new SolidColorBrush(Color.FromRgb(139, 0, 0));
                    tbResult.Text = "Não conseguiu calcular a tacada, não chega ou é muito fraco.";
                }
            }
            catch (Exception ex)
            {
                tbResult.Foreground = new SolidColorBrush(Colors.Red);
                tbResult.Text = $"Erro: {ex.Message}";
            }
        }
    }
}
